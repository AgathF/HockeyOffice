@echo off
setlocal
cd /d "%~dp0"
set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-RC11-Data"
set "HOCKEY_OPENING31="
set "HOCKEY_G21_LOG="
if /i "%~1"=="--check-rc11" (
    set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-RC11-Check"
    start "" /wait "%CD%\HockeyOffice.exe" --check-rc11
    exit /b
)
start "" "%CD%\HockeyOffice.exe"
