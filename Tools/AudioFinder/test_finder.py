"""Run from this directory with python test_finder.py."""
import tempfile
from types import SimpleNamespace
import numpy as np
import soundfile as sf
from finder import scan,Path

with tempfile.TemporaryDirectory() as d:
    root=Path(d)
    lib=root/"音效"
    lib.mkdir()
    rng=np.random.default_rng(42)
    recording=rng.normal(0,.02,48000*3)
    for i in range(5):
        x=rng.normal(0,.1,12000)
        sf.write(lib/f"{i}.wav",x,48000)
        if i==3:
            recording[48000:60000]+=x
    sf.write(root/"test.wav",recording,48000)
    args=SimpleNamespace(library=lib,out=root/"out",video=root/"test.wav",threshold=.4,top=3,at=None)
    r=scan(args)
    assert len(r["events"])==1
    match=r["events"][0]["candidates"][0]
    assert match["path"]=="3.wav" and abs(match["time"]-1)<.01,match
    assert (args.out/"index.html").exists()
    print(match)
