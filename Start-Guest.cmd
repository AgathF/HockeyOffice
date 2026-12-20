@echo off
setlocal
cd /d "%~dp0"
set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-RC5-Leagues-Guest"
set "HOCKEY_OPENING31="
set "HOCKEY_G21_LOG="
start "" "%CD%\HockeyOffice.exe" --guest
