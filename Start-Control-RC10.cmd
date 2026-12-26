@echo off
setlocal
cd /d "%~dp0"
set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-RC20-Performance-Control"
set "HOCKEY_FINANCE_RC10=1"
set "HOCKEY_OPENING31="
start "" "%CD%\HockeyOffice.exe"
