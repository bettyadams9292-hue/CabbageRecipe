@echo off
setlocal
title Hard Graft - save my work to GitHub
cd /d "%~dp0"
set "GITBASH=%ProgramFiles%\Git\bin\bash.exe"
if not exist "%GITBASH%" set "GITBASH=%LOCALAPPDATA%\Programs\Git\bin\bash.exe"
if not exist "%GITBASH%" goto nogit
if not exist "Tools\Git\save-work.sh" goto nofile
echo.
echo   HARD GRAFT - SAVE MY WORK TO GITHUB
echo.
"%GITBASH%" Tools/Git/save-work.sh
echo.
pause
exit /b
:nogit
echo.
echo   Git for Windows can't be found on this PC. Nothing was changed.
pause
exit /b 1
:nofile
echo.
echo   Keep this file in the Hard Graft project folder and run it from there. Nothing was changed.
pause
exit /b 1
