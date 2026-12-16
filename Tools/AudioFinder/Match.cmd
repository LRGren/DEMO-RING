@echo off
setlocal
if "%~1"=="" (
  echo Drag one or more recordings onto this file.
  pause
  exit /b 1
)
set "py=%~dp0..\..\.venv-audio\Scripts\python.exe"
if not exist "%py%" (
  python -m venv "%~dp0..\..\.venv-audio" || goto fail
  "%py%" -m pip install -r "%~dp0requirements.txt" || goto fail
)
:next
if "%~1"=="" exit /b 0
set "out=%~dp0runs\%~n1-%RANDOM%-%RANDOM%"
"%py%" "%~dp0finder.py" "%~f1" --out "%out%" || goto fail
start "AudioFinder" "%py%" "%~dp0serve.py" "%out%" || goto fail
shift
goto next
:fail
pause
exit /b 1

