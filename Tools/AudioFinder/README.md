# 本地音效匹配与 AI 交接

Windows 下把一段或多段录像拖到 Match.cmd。每段生成独立 runs 子目录，用浏览器本地打开 index.html 对比试听。需要 Python、FFmpeg 在 PATH 中。默认库为 D:\Gamings\eldenring\unpack\content\sound\音效。可换成任意 OGG、WAV、FLAC、MP3 文件夹。录像和音频输入均取第一条音轨。

## 给执行任务的 AI

在 Tools/AudioFinder 中运行以下 PowerShell。第一次在新电脑使用时先执行前两行。当前电脑已安装。

~~~powershell
python -m venv ..\..\.venv-audio
..\..\.venv-audio\Scripts\python.exe -m pip install -r requirements.txt
$py = '..\..\.venv-audio\Scripts\python.exe'
& $py finder.py "$HOME\Videos\Captures\UI.mp4" --out runs/UI-new
& $py finder.py "$HOME\Videos\Captures\UI.mp4" --out runs/spot --at 2.4 8.12 --top 10
~~~

1. 每批使用新输出目录，重复使用会覆盖报告。可用 --library 指定另一音效库。优先使用短录像，长录像按分钟拆分以控制内存。用 --threshold 0.18 降低自动检测门槛，误报也会增加。默认 0.25。
2. 读取 results.json 的 indexed 和 errors，记录跳过文件。events[].time 是录像秒数，candidates 按分数降序排列。path 相对 library，作为唯一键保留子目录。time 是候选起音位置，window 是实际参与匹配的秒数。label 和 category 来自原目录的已有标记。文件名不一定是游戏事件 ID。
3. 按首选 path 聚合重复出现的时间，对照录像操作和试听片段。只为有证据的操作建议名称。把建议另存为 annotations.json 数组，每项包含 path、times、suggested_name、evidence、status。status 初始为 pending，无法区分的候选保留备选。勿改写原库或把未核实的名字当作已确认。
4. 自动扫描按 50 毫秒分箱，峰间距至少 200 毫秒。漏检时用 --at 指定起音时间列表，在前后约 0.15 秒范围找候选，忽略阈值。指定时间即使没有匹配也会返回排名。
5. 结果包含录像里所有可匹配声音。UI 分类需结合画面确认。算法使用 12 kHz 单声道一阶差分、去静音后的首秒和 FFT 归一化互相关。score 为绝对相关系数，不能解释为概率。短声、混音、变调和重复素材可能误判。报告依赖原文件绝对路径与同目录 reference.wav。缓存按路径、大小、修改时间更新。运行 python test_finder.py 可验证带噪样本。
6. 先读 shortlist.json。它合并首选分数至少 0.5 的同路径记录，times 和 scores 逐项对应。可复制为 annotations.json 再补充。HTML 默认折叠隐藏低分记录，可点击按钮显示。

## 网页改名导出

双击 Review.cmd 打开最近一次完成的报告，或把含 results.json 的报告文件夹拖到 Review.cmd。Match.cmd 匹配后也会自动开启本机服务。使用期间保持命令窗口打开，结束时按 Ctrl+C。直接打开 index.html 可调整起止时间试听预览音轨。双击报告目录的 Open.cmd 可从原视频选段并导出。
展开时间点，在候选旁输入新文件名，回车或点击“改名导出”。原始文件按原格式复制到 D:\Gamings\eldenring\unpack\content\sound\output，重名自动加 (2)、(3) 等。页面中同一来源同步显示导出状态，刷新后状态清空，已导出文件保留。修改 review.py 的 OUTPUT 可更换目录。运行 python test_export.py 测试接口。

展开时间点可编辑原视频音轨起止秒数，点击“听录像片段”复核，再导出 WAV。默认从起音前 0.25 秒到起音后 1.6 秒，最长 60 秒，超出结尾时截到音轨末尾。保留录制时的混音。

