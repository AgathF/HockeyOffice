@echo off
setlocal
cd /d "%~dp0"
if not exist "scratch" mkdir "scratch"
set "TEMP=%~dp0scratch"
set "TMP=%TEMP%"
set "HOCKEY_HOME=%TEMP%"
echo HockeyOffice G2 - localhost TCP 127.0.0.1 only. Test takes about 45 seconds.
HockeyCheck.exe tcp tcp.csv > tcp.log 2>&1
set "rc=%ERRORLEVEL%"
type tcp.log
echo.
echo Exit code %rc%. Results saved to tcp.log and tcp.csv.
pause
exit /b %rc%
