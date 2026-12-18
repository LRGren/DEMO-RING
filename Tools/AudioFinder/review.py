import html
from pathlib import Path

OUTPUT = Path(r"D:\Gamings\eldenring\unpack\content\sound\output")

def render(report,out):
    rows=shortlist(report,out)
    root=Path(report["library"])
    page=["""<!doctype html><html lang="zh"><meta charset="utf-8">
<title>音效匹配试听</title>
<style>
body{background:#101618;color:#ebeee9;font:16px system-ui;margin:auto;max-width:980px;padding:24px}
header{position:sticky;top:0;background:#101618;padding:12px 0;border-bottom:1px solid #48645d}
h1{font-size:22px;color:#90dfcb}button,a{cursor:pointer;color:#90dfcb;background:#203333;border:0;border-radius:6px;padding:8px;margin:4px;text-decoration:none}
details{padding:10px;border-bottom:1px solid #304244}summary{cursor:pointer}small{color:#bbccc7}audio{width:100%;height:36px}
input{background:#101618;border:1px solid #48645d;color:white;border-radius:6px;padding:8px;min-width:185px}
.row{display:flex;align-items:center;gap:6px;flex-wrap:wrap;border-top:1px solid #263738;padding:6px}
.desc{flex:1;min-width:200px}output{color:#ffc980;font-size:13px}button:disabled{opacity:.5}
.segment{background:#193331;padding:10px;margin:10px 0}.segment input[type=number]{min-width:0;width:88px}</style><header><h1>音效匹配试听</h1>
<audio id="player" controls src="reference.wav"></audio>
<small id="status">分数为波形相关度，需试听确认。点击每行展开候选。</small></header>"""]
    page.append(f'<p id="folder">导出到 {html.escape(str(OUTPUT))} · 自动保留扩展名，重名加序号</p>')
    page.append(f'<p>{html.escape(Path(report["input"]).name)} · {report["indexed"]} 个音源 · {len(report["events"])} 处候选 · 跳过 {len(report["errors"])} 个文件</p>')
    page.append(f'<button onclick="document.querySelectorAll(&quot;details.low&quot;).forEach(d=>d.hidden=!d.hidden)">显示或隐藏低于 0.5 的结果</button> 优先复核 {len(rows)} 个不同文件')
    for event in report["events"]:
        t=event["time"]
        first=event["candidates"][0]
        attr='' if first['score']>=.5 else 'class=low hidden'
        page.append(f'<details {attr}><summary>{t:07.3f} 秒　{first["score"]:.3f}　{html.escape(first["path"]+" "+first["label"])}</summary>')
        page.append(f"""<form class="segment">
<button type="button" onclick="playClip(this,{t})">听录像片段</button>
<label>从 <input type="number" name="start" required min="0" step="any" value="{max(0,t-.25):.4f}"></label>
<label>到 <input type="number" name="stop" required min="0" step="any" value="{t+1.6:.4f}"> 秒</label>
<input name="titleText" aria-label="片段名称" maxlength="120" placeholder="片段名称" value="录像_{t:.4f}">
<button type="submit">导出原视频音频 WAV</button><output aria-live="polite"></output></form>""")
        for c in event["candidates"]:
            url=html.escape((root/c["path"]).as_uri(),quote=True)
            desc=html.escape(" · ".join(filter(None,[c["path"],c["category"],c["label"]])))
            key=html.escape(c["path"],quote=True)
            page.append(f"""<div class="row" data-path="{key}">
<button data-url="{url}" onclick="playClip(this)">试听原文件</button>
<span class="desc">{c["score"]:.3f}　{desc}　<small>{c["time"]:.3f}s</small></span>
<input aria-label="导出文件名" maxlength="120" placeholder="新文件名（不含扩展名）">
<button class="save">改名导出</button><output aria-live="polite"></output></div>""")
        page.append('</details>')
    page.append("""<script>
const p=document.querySelector('audio'), info=document.querySelector('#status');
const local=location.protocol==='file:', groups=new Map();
if(local) document.querySelector('#folder').textContent='当前使用预览音轨，可调整时间试听。要从原视频导出，请双击本目录的 Open.cmd，或将报告文件夹拖到 Review.cmd。';
for(const row of document.querySelectorAll('.row')){
 const path=row.dataset.path, box=row.querySelector('input'), save=row.querySelector('.save');
 if(!groups.has(path)) groups.set(path,[]);
 const group=groups.get(path);
 group.push(row);
 if(local){box.hidden=save.hidden=true;continue}
 row.querySelector('[data-url]').dataset.url='/clip/'+encodeURIComponent(path);
 box.oninput=()=>group.forEach(r=>{r.querySelector('input').value=box.value});
 box.onkeydown=e=>{if(e.key==='Enter'&&!e.isComposing)save.click()};
 save.onclick=async()=>{
   const name=box.value.trim();
   if(!name){box.focus();row.querySelector('output').textContent='请填写新名字';return}
   const lock=v=>group.forEach(r=>{r.querySelector('.save').disabled=r.querySelector('input').disabled=v});
   lock(true);
   try{
     const resp=await fetch('/export',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({path,name})});
     const data=await resp.json();
     if(!resp.ok)throw Error(data.error);
     group.forEach(r=>r.querySelector('output').textContent='已导出 '+data.file);
   }catch(e){row.querySelector('output').textContent='导出失败 '+e.message}
   finally{lock(false)}
 };
}
let blob, generation=0;
for(const form of document.querySelectorAll('.segment')){
 if(local){
   form.querySelector('[name=titleText]').hidden=true;
   form.querySelector('[type=submit]').hidden=true;
   form.onsubmit=e=>{e.preventDefault();form.querySelector('button').click()};
   continue;
 }
 const [listen,save]=form.querySelectorAll('button'), result=form.querySelector('output');
 async function request(preview){
   if(!form.reportValidity())return;
   const {start,stop,titleText:name}=Object.fromEntries(new FormData(form));
   const id=preview?++generation:generation;
   listen.disabled=save.disabled=true;
   result.textContent=preview?'读取中…':'导出中…';
   try{
     const response=await fetch(preview?'/preview':'/segment',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({start,stop,name})});
     if(!response.ok)throw Error((await response.json()).error);
     if(preview){
       const audio=await response.blob();
       result.textContent='';
       if(id!==generation)return;
       if(blob)URL.revokeObjectURL(blob);
       p.pause();end=Infinity;
       p.src=blob=URL.createObjectURL(audio);
       info.textContent='原视频音轨 '+start+' – '+stop+' 秒';
       await p.play();
     }else result.textContent='已导出 '+(await response.json()).file;
   }catch(e){result.textContent=e.message}
   finally{listen.disabled=save.disabled=false}
 }
 listen.onclick=()=>request(true);
 form.onsubmit=e=>{e.preventDefault();request(false)};
}
let end=Infinity;
p.ontimeupdate=()=>{if(p.currentTime>=end){p.pause();end=Infinity}};
function playClip(btn,t){
generation++;
p.pause();end=Infinity;
p.src=btn.dataset.url||'reference.wav';
info.textContent=btn.dataset.url?btn.parentElement.textContent:'录像 '+t+' 秒';
if(t!==undefined){
 const form=btn.closest('form');
 const start=form.elements.namedItem('start').valueAsNumber;
 const stop=form.elements.namedItem('stop').valueAsNumber;
 if(!form.reportValidity()||!(stop>start)||stop-start>60){
   info.textContent='结束时间须晚于开始时间，单段最长 60 秒';return;
 }
 info.textContent='预览音轨 '+start+' – '+stop+' 秒';
 p.src='reference.wav#t='+start+','+stop;
 p.currentTime=start;end=stop;
}
p.play().catch(e=>info.textContent=e.message);
}
</script></html>""")
    (out/"index.html").write_text("\n".join(page),"utf8")

    if out.resolve().parent == Path(__file__).resolve().parent/"runs":
        (out/"Open.cmd").write_text('@echo off\n"%~dp0..\\..\\Review.cmd" "%~dp0."\n',encoding="ascii")

def shortlist(report,out):
    import json
    groups={}
    for e in report["events"]:
        c=e["candidates"][0]
        if c["score"]<0.5:
            continue
        row=groups.setdefault(c["path"],dict(path=c["path"],times=[],scores=[],suggested_name="",evidence="",status="pending"))
        row["times"].append(c["time"])
        row["scores"].append(c["score"])
    rows=sorted(groups.values(),key=lambda g:-max(g["scores"]))
    (out/"shortlist.json").write_text(json.dumps(rows,ensure_ascii=False,indent=2),"utf8")
    return rows

