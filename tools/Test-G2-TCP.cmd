@echo off
setlocal
cd /d "%~dp0"
if not exist "scratch" mkdir "scratch"
set "TEMP=%~dp0scratch"
set "TMP=%TEMP%"
set "HOCKEY_HOME=%TEMP%"
echo HockeyOffice 0.41.6 - localhost TCP 127.0.0.1 only. Test takes about 45 seconds.
>check.log echo Not run. Waiting for all TCP observations.
HockeyCheck.exe tcp tcp.csv > tcp.log 2>&1
set "rc=%ERRORLEVEL%"
type tcp.log
if not "%rc%"=="0" goto done
powershell.exe -NoProfile -File "%~dp0CheckG2Log.ps1" -Csv "%~dp0tcp.csv" -Transport tcp > check.log 2>&1
set "rc=%ERRORLEVEL%"
type check.log
:done
>exit-code.txt echo %rc%
echo.
echo Exit code %rc%. Results saved to tcp.log and tcp.csv.
if /i not "%~1"=="--no-pause" pause
exit /b %rc%
