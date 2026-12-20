@echo off
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0install-all.ps1" -ReuseBuild
set "RC=%ERRORLEVEL%"
pause
exit /b %RC%
