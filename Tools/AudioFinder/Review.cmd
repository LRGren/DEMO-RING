@echo off
setlocal
"%~dp0..\..\.venv-audio\Scripts\python.exe" "%~dp0serve.py" %1 || pause
