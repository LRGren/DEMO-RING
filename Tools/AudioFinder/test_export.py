import json, tempfile, threading
from pathlib import Path
from urllib.request import Request, urlopen
from urllib.error import HTTPError
from urllib.parse import quote
from serve import make_server

with tempfile.TemporaryDirectory() as tmp:
    base=Path(tmp)
    src=base/"中文.ogg"
    src.write_bytes(b"audio")
    report=dict(library=tmp,input="test.mp4",indexed=1,errors=[],events=[
        dict(time=1,candidates=[dict(path=src.name,label="",category="",score=.9,time=1)])])
    (base/"results.json").write_text(json.dumps(report),"utf8")
    with make_server(base,base/"output") as server:
        threading.Thread(target=server.serve_forever,daemon=True).start()
        url=f"http://127.0.0.1:{server.server_port}"
        def send(name,path=src.name,origin=url):
            body=json.dumps(dict(name=name,path=path)).encode()
            req=Request(url+"/export",body,{"Origin":origin,"Content-Type":"application/json"})
            with urlopen(req) as response:
                return json.load(response)["file"]
        try:
            assert "改名导出" in urlopen(url).read().decode()
            assert urlopen(url+"/clip/"+quote(src.name)).read()==b"audio"
            assert send("菜单确认")=="菜单确认.ogg"
            assert send("菜单确认.ogg")=="菜单确认 (2).ogg"
            assert (base/"output/菜单确认.ogg").read_bytes()==src.read_bytes()
            for args in [("../test",),("CON",),("x","unknown"),("x",src.name,"http://example.org")]:
                try:
                    send(*args)
                    raise AssertionError(args)
                except HTTPError as exc:
                    assert exc.code in (400,403)
        finally:
            server.shutdown()
print("PASS")
