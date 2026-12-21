@echo off
setlocal
cd /d "%~dp0.."
set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-042-RC10-Integration-GoalieDemo"
set "HOCKEY_OPENING31="
set "HOCKEY_G21_LOG="
start "" "%CD%\HockeyOffice.exe" --goalie322
