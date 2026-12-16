@echo off
setlocal
set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-Scouting-v2"
set "HOCKEY_OPENING31="
cd /d "%~dp0"
if exist "%~dp0HockeyOffice.exe" (
  start "" "%~dp0HockeyOffice.exe"
) else (
  cd /d "%~dp0artifacts\windows" || exit /b 1
  start "" "%~dp0artifacts\windows\HockeyOffice.exe"
)
