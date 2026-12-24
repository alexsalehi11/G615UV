@echo off
setlocal EnableExtensions DisableDelayedExpansion
set "PSEXE=%ProgramFiles%\PowerShell\7\pwsh.exe"
if exist "%PSEXE%" goto run
set "PSEXE=%LOCALAPPDATA%\Microsoft\WindowsApps\pwsh.exe"
if exist "%PSEXE%" goto run
set "PSEXE=%~dp0build\tools\powershell\pwsh.exe"
if exist "%PSEXE%" goto run
where pwsh.exe >nul 2>nul
if errorlevel 1 (
  echo Run Setup.cmd first to get a portable copy of PowerShell 7.
  pause
  exit /b 1
)
set "PSEXE=pwsh.exe"
:run
"%PSEXE%" -NoLogo -NoProfile -STA -WindowStyle Hidden -File "%~dp0G615UV-Manager.ps1" -LocalOnly
exit /b %ERRORLEVEL%
