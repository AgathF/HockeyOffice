@echo off
setlocal
set "HOCKEY_FINANCE_RC10="
cd /d "%~dp0"
set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-RC12-Integration"
set "HOCKEY_OPENING31="
set "HOCKEY_G21_LOG="
start "" "%CD%\HockeyOffice.exe" --coop
