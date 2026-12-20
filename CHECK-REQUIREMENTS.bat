@echo off
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0requirements.ps1" -CheckOnly
set "RC=%ERRORLEVEL%"
pause
exit /b %RC%
