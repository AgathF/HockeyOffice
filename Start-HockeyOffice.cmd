@echo off
setlocal
set "HOCKEY_FINANCE_RC10="
cd /d "%~dp0"
set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-RC22"
set "HOCKEY_OPENING31="
set "HOCKEY_G21_LOG="
if /i "%~1"=="--check-rc22" (
    set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-RC22-Check"
    start "" /wait "%CD%\HockeyOffice.exe" --check-rc22
    exit /b
)
start "" "%CD%\HockeyOffice.exe"
