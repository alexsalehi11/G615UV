#Requires -Version 7
[CmdletBinding()]
param([string]$ZigPath, [string]$Edk2Path, [string]$OutputDirectory)
$ErrorActionPreference='Stop'
if(!$ZigPath){$ZigPath=$env:G615_ZIG}
if(!$Edk2Path){$Edk2Path=$env:G615_EDK2}
if(!$ZigPath -or !$Edk2Path){
    . "$PSScriptRoot/../Tools.ps1"
    $cached=Get-G615BuildTools -ZigPath $ZigPath -Edk2Path $Edk2Path
    $ZigPath=$cached.ZigPath
    $Edk2Path=$cached.Edk2Path
}
if(!$OutputDirectory){$OutputDirectory=Join-Path (Split-Path -Parent $PSScriptRoot) 'Build'}
$headers=Join-Path $Edk2Path 'MdePkg\Include'
if(!(Test-Path -LiteralPath $ZigPath -PathType Leaf) -or !(Test-Path -LiteralPath "$headers\Uefi.h")){
 throw 'Select Zig 0.13 and EDK II stable 202502 with -ZigPath and -Edk2Path. No installation has been changed.'
}
if(([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){
    if((Get-FileHash -LiteralPath $ZigPath).Hash -ne '2E44AF5BBF7A72EF8CBDAE370284687C95D65A19AFFA469D2AD0364D905B8E84'){throw 'The compiler changed. Inspect the new toolchain and build it from an unelevated PowerShell window.'}
}
if(!(Test-Path -LiteralPath $OutputDirectory)){$null=New-Item -ItemType Directory -Path $OutputDirectory}
$name=Join-Path $OutputDirectory ('image-'+[Guid]::NewGuid().ToString('N')+'.efi')
$epoch=$env:SOURCE_DATE_EPOCH
try{
    # Avoid changing the PE timestamp and therefore its hash on every build.
    $env:SOURCE_DATE_EPOCH='1797206400'
    $argsCC=@('cc','-target','x86_64-uefi-msvc','-Os','-ffreestanding','-fno-stack-protector','-mno-red-zone','-nostdlib','-Wl,-e,EfiMain','-Wl,--subsystem,efi_application','-std=c11','-fshort-wchar','-Wall','-Wextra','-Werror','-Wno-unused-function','-I',$headers,'-I',"$headers\X64","$PSScriptRoot\uv.c",'-o',$name)
    $output=& $ZigPath @argsCC 2>&1
    if($LASTEXITCODE -ne 0){throw ('Build failed. '+($output -join [environment]::NewLine))}
    $bytes=[IO.File]::ReadAllBytes($name)
    if($bytes.Length -lt 512 -or [BitConverter]::ToUInt16($bytes,0) -ne 0x5a4d){throw 'Not a PE image.'}
    $pe=[BitConverter]::ToUInt32($bytes,0x3c)
    if($pe+96 -gt $bytes.Length -or [BitConverter]::ToUInt32($bytes,$pe) -ne 0x4550 -or [BitConverter]::ToUInt16($bytes,($pe+4)) -ne 0x8664 -or [BitConverter]::ToUInt16($bytes,($pe+92)) -ne 10){throw 'Unexpected PE architecture or subsystem.'}
    $sha=(Get-FileHash -LiteralPath $name).Hash
    $target=Join-Path $OutputDirectory ('uv-'+$sha.Substring(0,12)+'.efi')
    if(Test-Path -LiteralPath $target){
        if((Get-FileHash -LiteralPath $target).Hash -ne $sha){throw 'Existing image has a conflicting digest.'}
    }else{[IO.File]::Move($name,$target)}
    [pscustomobject]@{Path=$target;Hash=$sha;Bytes=$bytes.Length}
}finally{
    $env:SOURCE_DATE_EPOCH=$epoch
    if(Test-Path -LiteralPath $name){Remove-Item -LiteralPath $name}
}
