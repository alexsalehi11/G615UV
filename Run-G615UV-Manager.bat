@echo off
setlocal
set "PSEXE=%LOCALAPPDATA%\Microsoft\WindowsApps\pwsh.exe"
if not exist "%PSEXE%" set "PSEXE=%ProgramFiles%\PowerShell\7\pwsh.exe"
if not exist "%PSEXE%" set "PSEXE=%~dp0build\tools\powershell\pwsh.exe"
if not exist "%PSEXE%" (
  echo Run Setup.cmd first to get a portable copy of PowerShell 7.
  pause
  exit /b 1
)
"%PSEXE%" -NoLogo -NoProfile -STA -WindowStyle Hidden -File "%~dp0G615UV-Manager.ps1" -LocalOnly
exit /b %ERRORLEVEL%
