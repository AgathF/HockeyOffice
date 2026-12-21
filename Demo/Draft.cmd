@echo off
setlocal
cd /d "%~dp0.."
set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-RC8-Pretest-DraftDemo"
set "HOCKEY_OPENING31="
set "HOCKEY_G21_LOG="
start "" "%CD%\HockeyOffice.exe" --draft84-demo
