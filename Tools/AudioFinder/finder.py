"""Offline template search. All times are seconds on the input timeline."""
import argparse, csv, hashlib, json, math, subprocess
from pathlib import Path
import numpy as np
import soundfile as sf
from scipy import signal, fft

SR = 12000
BASE = Path(__file__).resolve().parent
LIB = Path(r"D:\Gamings\eldenring\unpack\content\sound\音效")

def template(path, cache):
    st = path.stat()
    key = hashlib.sha256(f"v1:{path}:{st.st_size}:{st.st_mtime_ns}".encode()).hexdigest()
    dest = cache / (key + ".npy")
    if dest.exists():
        return np.load(dest)
    audio, rate = sf.read(path, dtype="float32", always_2d=True)
    g = math.gcd(rate, SR)
    x = signal.resample_poly(audio.mean(1), SR//g, rate//g)
    x = np.diff(x)
    active = np.flatnonzero(abs(x) > max(1e-8, abs(x).max()*.04))
    if not len(active):
        raise ValueError("silent")
    x = x[active[0]:active[-1]+1]
    if len(x) < 240:
        raise ValueError("under 20ms")
    np.save(dest, x)
    return x

def labels(root):
    tags = root / "音效标记.json"
    data = json.loads(tags.read_text("utf-8-sig"))["data"] if tags.exists() else {}
    names = {}
    txt = root / "sound id.txt"
    if txt.exists():
        for line in txt.read_text("utf-8-sig").splitlines():
            parts = line.split(None, 1)
            if len(parts)==2:
                names[parts[0]]=parts[1]
    return data, names

def scan(args):
    root, out = args.library.resolve(), args.out.resolve()
    if not root.is_dir() or out.is_relative_to(root):
        raise ValueError("Check library path. Output must be outside library.")
    out.mkdir(parents=True, exist_ok=True)
    cache = BASE / "cache"
    cache.mkdir(exist_ok=True)
    tags, names = labels(root)
    cmd = ["ffmpeg","-v","error","-i",str(args.video),"-map","0:a:0","-ac","1","-ar",str(SR),"-f","f32le","-"]
    raw = np.frombuffer(subprocess.check_output(cmd), dtype="<f4")
    y = np.diff(raw)
    if len(y)<600 or not np.any(y):
        raise ValueError("Input silent or too short")
    size = fft.next_fast_len(len(y)+SR,real=True)
    spectrum = fft.rfft(y,size)
    energy = np.r_[0.,np.cumsum(y*y,dtype=float)]
    # Retain the best point per 50 ms bin for each source.
    bins = len(y)//600+1
    scores, times, files, errors = [], [], [], []
    for p in sorted(root.rglob("*")):
        if p.suffix.lower() not in (".ogg",".wav",".flac",".mp3") or not p.is_file():
            continue
        rel = p.relative_to(root).as_posix()
        try:
            x = template(p,cache)[:min(SR,len(y))]
        except Exception as e:
            errors.append([rel,str(e)])
            continue
        n = len(x)
        corr = fft.irfft(spectrum * fft.rfft(x[::-1],size),size)[n-1:len(y)]
        norm = np.sqrt(np.maximum(energy[n:]-energy[:-n],1e-12)*np.dot(x,x))
        s = np.minimum(abs(corr)/norm,1)
        s[norm < norm.max()*0.001]=0
        blocks = np.pad(s,(0,bins*600-len(s))).reshape(bins,600)
        idx = blocks.argmax(1)
        scores.append(blocks[np.arange(bins),idx])
        times.append((idx+600*np.arange(bins))/SR)
        tag = tags.get(rel,{})
        files.append(dict(path=rel,label=tag.get("n") or names.get(p.stem,""),category=tag.get("c",""),window=round(n/SR,3)))
    if not files:
        raise ValueError(f"No usable files: {errors[:3]}")
    scores, times = np.array(scores), np.array(times)
    best = scores.max(0)
    peaks = signal.find_peaks(np.r_[0,best,0],height=args.threshold,distance=4)[0]-1
    if args.at:
        centers = args.at
    else:
        centers = [times[scores[:,i].argmax(),i] for i in peaks]
    events = []
    for center in centers:
        if not 0<=center<len(raw)/SR:
            raise ValueError(f"Outside recording: {center}")
        a,b = max(0,int(center*20)-3),int(center*20)+4
        col = scores[:,a:b].argmax(1)+a
        rank = scores[np.arange(len(files)),col]
        candidates = [dict(**files[j],score=round(float(rank[j]),4),time=round(float(times[j,col[j]]),4))
                      for j in np.argsort(-rank)[:args.top]]
        events.append(dict(time=round(float(center),4),candidates=candidates))
    report = dict(input=str(args.video.resolve()),library=str(root),indexed=len(files),errors=errors,
                  threshold=args.threshold,events=events)
    (out/"results.json").write_text(json.dumps(report,ensure_ascii=False,indent=2),"utf8")
    with (out/"results.csv").open("w",encoding="utf-8-sig",newline="") as f:
        writer=csv.writer(f)
        writer.writerow(["event","rank","time","score","path","label","category","window"])
        for event in events:
            for i,c in enumerate(event["candidates"],1):
                writer.writerow([event["time"],i,*[c[k] for k in ("time","score","path","label","category","window")]])
    sf.write(out/"reference.wav",raw,SR)
    print(f"{len(files)} indexed, {len(errors)} skipped, {len(events)} events -> {out}")
    from review import render
    render(report,out)
    return report

if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("video",type=Path)
    parser.add_argument("--library",type=Path,default=LIB)
    parser.add_argument("--out",type=Path,required=True)
    parser.add_argument("--threshold",type=float,default=.25)
    parser.add_argument("--top",type=int,default=5)
    parser.add_argument("--at",type=float,nargs="+")
    args=parser.parse_args()
    if args.top<1 or not 0<args.threshold<=1:
        parser.error("top >= 1 and 0 < threshold <= 1 required")
    scan(args)

