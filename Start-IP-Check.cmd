@echo off
setlocal
cd /d "%~dp0"
set "HOCKEY_HOME=%~dp0IP-Check-Private"
set "HOCKEY_G21_LOG=1"
set "HOCKEY_OPENING31="
if not exist "%HOCKEY_HOME%\temp" mkdir "%HOCKEY_HOME%\temp"
set "TEMP=%HOCKEY_HOME%\temp"
set "TMP=%TEMP%"
start "" /wait "%~dp0HockeyOffice.exe" --coop
exit /b %ERRORLEVEL%
