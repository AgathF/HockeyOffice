@echo off
setlocal
cd /d "%~dp0"
set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-RC3-G85-International-DraftDemo"
set "HOCKEY_OPENING31="
set "HOCKEY_G21_LOG="
start "" "%~dp0HockeyOffice.exe" --draft84-demo
