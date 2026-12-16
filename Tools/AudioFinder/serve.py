"""Serve one local report and export copies of its listed audio sources."""
import subprocess, tempfile, wave, math
import json, mimetypes, re, shutil, sys, webbrowser
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import unquote
from review import render, OUTPUT

def export(src, name, folder):
    if not isinstance(name, str):
        raise ValueError("请输入文件名")
    name = name.strip()
    if name.lower().endswith(src.suffix.lower()):
        name = name[:-len(src.suffix)]
    if (not name or name.endswith((".", " ")) or len(name)>120
            or re.search(r'[<>:"/\\|?*\x00-\x1f]',name)
            or Path(name).suffix.lower() in {".ogg",".wav",".flac",".mp3"}):
        raise ValueError("请输入有效文件名，省略扩展名，最多 120 字")
    import os
    if os.path.isreserved(name) if hasattr(os.path,"isreserved") else Path(name).is_reserved():
        raise ValueError("请避开系统保留名")
    folder.mkdir(parents=True,exist_ok=True)
    with src.open("rb") as source:
        for n in range(1,10001):
            dest=folder/(name+("" if n==1 else f" ({n})")+src.suffix)
            try:
                target=dest.open("xb")
            except FileExistsError:
                continue
            try:
                with target:
                    shutil.copyfileobj(source,target)
            except OSError:
                dest.unlink(missing_ok=True)
                raise
            return dest
    raise ValueError("重名过多，请换一个名称")

def segment(video, req, folder):
    start, stop = float(req["start"]), float(req["stop"])
    if not (math.isfinite(start) and 0 <= start < stop and stop-start <= 60):
        raise ValueError("请检查起止时间，单段最长 60 秒")
    if not video.is_file():
        raise ValueError("找不到原录像，请检查路径")
    with tempfile.TemporaryDirectory() as tmp:
        clip = Path(tmp)/"segment.wav"
        cmd = ["ffmpeg","-nostdin","-v","error","-ss",str(start),"-i",str(video),
               "-t",str(stop-start),"-map","0:a:0","-c:a","pcm_s16le",str(clip)]
        try:
            subprocess.run(cmd, check=True, timeout=90, capture_output=True)
            with wave.open(str(clip)) as wav:
                if not wav.getnframes():
                    raise ValueError("起点超出音轨范围")
        except (subprocess.SubprocessError,wave.Error) as exc:
            raise ValueError("无法截取原视频音轨，请检查文件和时间范围") from exc
        if folder is None:
            return clip.read_bytes()
        return export(clip,req["name"],folder)

def make_server(out, folder=OUTPUT):
    report=json.loads((out/"results.json").read_text("utf8"))
    render(report,out)
    root=Path(report["library"]).resolve()
    paths={c["path"] for e in report["events"] for c in e["candidates"]}
    def source(key):
        if not isinstance(key,str) or key not in paths:
            raise ValueError("未知音源")
        src=(root/key).resolve()
        if not src.is_relative_to(root) or src.suffix.lower() not in {".ogg",".wav",".flac",".mp3"}:
            raise ValueError("无效音源")
        return src

    class Handler(BaseHTTPRequestHandler):
        def reply(self,data,kind="application/json",code=200):
            self.send_response(code)
            self.send_header("Content-Type",kind)
            self.send_header("Content-Length",str(len(data)))
            self.send_header("X-Frame-Options","DENY")
            self.send_header("Cache-Control","no-store")
            self.end_headers()
            self.wfile.write(data)

        def do_GET(self):
            if self.headers.get("Host")!=host:
                return self.send_error(403)
            try:
                if self.path.startswith("/clip/"):
                    file=source(unquote(self.path[6:]))
                else:
                    file=out/{"/":"index.html","/reference.wav":"reference.wav"}[self.path]
                self.reply(file.read_bytes(),mimetypes.guess_type(file.name)[0] or "application/octet-stream")
            except (KeyError,ValueError,OSError):
                self.send_error(404)

        def do_POST(self):
            if (self.path not in ("/export","/segment","/preview") or self.headers.get("Host")!=host
                    or self.headers.get("Origin")!="http://"+host
                    or self.headers.get("Content-Type")!="application/json"):
                return self.send_error(403)
            try:
                length=int(self.headers.get("Content-Length","0"))
                if not 0<length<=8192:
                    raise ValueError("无效请求")
                req=json.loads(self.rfile.read(length))
                if self.path=="/preview":
                    return self.reply(segment(Path(report["input"]),req,None),"audio/wav")
                if self.path=="/segment":
                    dest=segment(Path(report["input"]),req,folder)
                else:
                    dest=export(source(req["path"]),req["name"],folder)
                self.reply(json.dumps({"file":dest.name}).encode())
            except (ValueError,KeyError,TypeError,OSError) as exc:
                self.reply(json.dumps({"error":str(exc)}).encode(),code=400)

    server=ThreadingHTTPServer(("127.0.0.1",0),Handler)
    host="127.0.0.1:"+str(server.server_port)
    return server

if __name__=="__main__":
    # Default to the latest completed scan.
    out=Path(sys.argv[1]) if len(sys.argv)>1 else max(
        (Path(__file__).parent/"runs").glob("*/results.json"),key=lambda f:f.stat().st_mtime).parent
    with make_server(out) as server:
        url=f"http://127.0.0.1:{server.server_port}/"
        print("Keep this window open. Ctrl+C to stop.",url)
        webbrowser.open(url)
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            pass
