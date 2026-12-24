@echo off
setlocal
title G615UV - Check current boot
set "PSEXE=%LOCALAPPDATA%\Microsoft\WindowsApps\pwsh.exe"
if not exist "%PSEXE%" set "PSEXE=%ProgramFiles%\PowerShell\7\pwsh.exe"
if not exist "%PSEXE%" set "PSEXE=%~dp0build\tools\powershell\pwsh.exe"
if not exist "%PSEXE%" (
  echo Run Setup.cmd first to get a portable copy of PowerShell 7.
  exit /b 1
)
"%PSEXE%" -NoLogo -NoProfile -NonInteractive -File "%~dp0Manager\Check-CurrentBoot.ps1"
set "RESULT=%ERRORLEVEL%"
echo(
if /i not "%~1"=="--check-and-exit" pause
exit /b %RESULT%
