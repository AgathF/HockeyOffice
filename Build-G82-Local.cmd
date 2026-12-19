@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoProfile -File "%~dp0tools\Pack-Nhl82.ps1" -LocalInputs
if errorlevel 1 (
  echo Build failed. See the error above.
  pause
  exit /b 1
)
echo Host and guest archives are in artifacts. Keep the host archive private.
start "" "%~dp0artifacts\windows\Start-G82.cmd"
