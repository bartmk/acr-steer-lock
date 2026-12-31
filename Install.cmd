@echo off
rem Double-click to install. "Install.cmd -CheckOnly" only checks and changes nothing.
setlocal
rem started from PowerShell 7, Windows PowerShell would load the wrong modules
set "PSModulePath="
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1" %*
echo.
pause
