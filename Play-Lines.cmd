@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "HOCKEY_OPENING31="
set "HOCKEY_HOME=%LOCALAPPDATA%\HockeyOffice-Lines-0416"
set "TEMP=%HOCKEY_HOME%\Temp"
set "TMP=%TEMP%"
if not exist "%TMP%\" mkdir "%TMP%"
if not exist "%TMP%\" exit /b 1
start "" "%~dp0HockeyOffice.exe"
endlocal
