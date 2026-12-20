@echo off
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0install-all.ps1"
set "RC=%ERRORLEVEL%"
if not "%RC%"=="0" echo Installation failed. Read the error above.
pause
exit /b %RC%
