@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "HOCKEY_OPENING31="
set "HOCKEY_HOME=%CD%\results\boot-%RANDOM%-%RANDOM%"
mkdir "%HOCKEY_HOME%" || exit /b 1
set "TEMP=%HOCKEY_HOME%"
set "TMP=%TEMP%"
"%CD%\LineKit32.exe" > "%HOCKEY_HOME%\offline.log" 2>&1
set "rc=%ERRORLEVEL%"
type "%HOCKEY_HOME%\offline.log"
echo Log: "%HOCKEY_HOME%\offline.log"
if /i not "%~1"=="--quiet" pause
exit /b %rc%
