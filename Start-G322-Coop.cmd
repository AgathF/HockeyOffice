@echo off
setlocal
cd /d "%~dp0"
set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-RC3-G322"
if not exist "%~dp0Skills343.gz" set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-RC3-G322-Guest"
set "HOCKEY_OPENING31="
set "HOCKEY_G21_LOG="
start "" "%~dp0HockeyOffice.exe" --coop
