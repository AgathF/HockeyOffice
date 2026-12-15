@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoProfile -File "%~dp0tools\BuildContractsV2.ps1"
if errorlevel 1 (
  echo Build or verification failed. See the error above.
  pause
  exit /b 1
)
start "" "%~dp0artifacts\windows"
