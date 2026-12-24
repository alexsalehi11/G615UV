#Requires -Version 7
#Requires -RunAsAdministrator
param([Parameter(Mandatory)][ValidatePattern('^[a-fA-F0-9]{64}$')]$Image,
      [Parameter(Mandatory)][ValidatePattern('^[a-fA-F0-9]{64}$')]$Config,
      [Parameter(Mandatory)][ValidatePattern('^[a-fA-F0-9]{64}$')]$Skin,
      [Parameter(Mandatory)][ValidatePattern('^[a-fA-F0-9]{64}$')]$Theme)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/Manager/Portable.ps1"
. "$PSScriptRoot/Install.ps1"
function Get-PCDestination {
    Assert-G615Target
    $parts=@(Get-Partition -ErrorAction Stop)
    $vol=Select-SystemVolume $parts $env:G615UV_ESP
    $part=$parts | Where-Object IsSystem
    $disk=Get-Disk -Number $part.DiskNumber
    $free=Get-G615FreeSpace $part $vol
    if($disk.BusType -in 'USB','SD','MMC' -or $disk.IsReadOnly -or $part.IsReadOnly -or
       ![IO.File]::Exists($vol+'EFI\Microsoft\Boot\bootmgfw.efi')){throw 'Cannot verify the Windows EFI partition.'}
    $need=$required
    if([IO.Directory]::Exists($vol+'EFI\G615UV')){
        $need=if((Get-PackageHash ($vol+'EFI\G615UV\uv.efi')) -eq $Image){0}else{[IO.FileInfo]::new("$source/uv.efi").Length}
    }
    if($need -and $free -lt ($need+64MB)){
        throw 'Insufficient space to retain 64 MiB free for system servicing.'
    }
    Write-Host "Windows EFI system partition on disk $($part.DiskNumber), partition $($part.PartitionNumber)"
    return $vol
}
try{
    $folder='Package-'+$Image.Substring(0,12)+'-'+$Config.Substring(0,12)+'-'+$Theme.Substring(0,12)
    $source=Join-Path $PSScriptRoot "Build/$folder/EFI/G615UV"
    $required=0
    foreach($name in 'uv.efi','uv.cfg','uv.skin'){$required+=[IO.FileInfo]::new("$source/$name").Length}
    $vol=Get-PCDestination
    Write-Host 'Upgrades back up a recognized EFI image and preserve settings. New images may require Secure Boot enrollment.'
    Write-Host "Copy only EFI\G615UV (image SHA256 $Image). No boot entry or security changes."
    if((Read-Host 'Confirm you have recovery access. Type INSTALL PC') -cne 'INSTALL PC'){throw 'Cancelled.'}
    if((Get-PCDestination) -ne $vol){throw 'System partition changed.'}
    Install-G615Package $source $vol @($Image,$Config,$Skin) -Upgrade
}catch{Write-Warning $_.Exception.Message;[void](Read-Host 'Press Enter to close');exit 1}
