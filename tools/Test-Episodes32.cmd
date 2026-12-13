@echo off
setlocal
cd /d "%~dp0"
set "HOCKEY_HOME=%CD%\results-%RANDOM%-%RANDOM%"
mkdir "%HOCKEY_HOME%" || exit /b 1
set "TEMP=%HOCKEY_HOME%"
set "TMP=%HOCKEY_HOME%"
set "HOCKEY_OPENING31="
EpisodeChecks32.exe "%HOCKEY_HOME%" --seeds > "%HOCKEY_HOME%\checks.txt" 2>&1
set "code=%ERRORLEVEL%"
type "%HOCKEY_HOME%\checks.txt"
exit /b %code%
