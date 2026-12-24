@echo off
setlocal
set "PSEXE=%LOCALAPPDATA%\Microsoft\WindowsApps\pwsh.exe"
if not exist "%PSEXE%" set "PSEXE=%ProgramFiles%\PowerShell\7\pwsh.exe"
if not exist "%PSEXE%" (
  echo PowerShell 7 was not found.
  pause
  exit /b 1
)
"%PSEXE%" -NoLogo -NoProfile -STA -WindowStyle Hidden -File "%~dp0G615UV-Manager.ps1" -LocalOnly
exit /b %ERRORLEVEL%
