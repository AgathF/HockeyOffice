@echo off
setlocal
set "HOCKEY_HOME=%LOCALAPPDATA%"
set "HOCKEY_OPENING31="
cd /d "%~dp0"
start "" "%~dp0HockeyOffice.exe" --g7-demo
