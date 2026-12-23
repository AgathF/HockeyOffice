@echo off
setlocal
set "HOCKEY_FINANCE_RC10="
cd /d "%~dp0"
set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-RC14-Integration"
set "HOCKEY_OPENING31="
set "HOCKEY_G21_LOG="
if /i "%~1"=="--check-rc14" (
    set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-RC14-Integration-Check"
    start "" /wait "%CD%\HockeyOffice.exe" --check-rc14
    exit /b
)
start "" "%CD%\HockeyOffice.exe"
