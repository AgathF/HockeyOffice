@echo off
setlocal
set "HOCKEY_FINANCE_RC10="
cd /d "%~dp0"
set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-RC13-G43-Save"
set "HOCKEY_OPENING31="
set "HOCKEY_G21_LOG="
if /i "%~1"=="--check-rc13" (
    set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-RC13-Save-Check"
    start "" /wait "%CD%\HockeyOffice.exe" --check-rc13
    exit /b
)
start "" "%CD%\HockeyOffice.exe"
