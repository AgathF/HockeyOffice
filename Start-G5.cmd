@echo off
setlocal
set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-G5"
set "HOCKEY_OPENING31="
cd /d "%~dp0"
start "" "%~dp0HockeyOffice.exe"
