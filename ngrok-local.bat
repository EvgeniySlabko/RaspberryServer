@echo off
setlocal
cd /d "%~dp0RaspberryServer"
ngrok-win.exe http 5028
pause
