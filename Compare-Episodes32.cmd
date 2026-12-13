@echo off
setlocal
cd /d "%~dp0"
set "HOCKEY_OPENING31="
set "HOCKEY_HOME=%TEMP%\HockeyOffice-Episodes32-%RANDOM%-%RANDOM%"
"%~dp0HockeyOffice.exe" --episodes32
exit /b %errorlevel%
