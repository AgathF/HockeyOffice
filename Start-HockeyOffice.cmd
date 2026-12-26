@echo off
setlocal
set "HOCKEY_FINANCE_RC10="
cd /d "%~dp0"
set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042"
if exist "LocalPlayers\intake-076.txt" if exist "LocalPlayers\intake-076.jpg" set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-Tester"
set "HOCKEY_OPENING31="
set "HOCKEY_G21_LOG="
if /i "%~1"=="--check-042" (
    set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-Check"
    start "" /wait "%CD%\HockeyOffice.exe" --check-042
    exit /b
)
start "" "%CD%\HockeyOffice.exe"
