#Requires -Version 7
[CmdletBinding()]
param([string]$ZigPath,[string]$Edk2Path,[switch]$Download,[switch]$NonInteractive,[ValidateSet('Preview','Build')][string]$Mode='Preview',[switch]$NoLaunch)
$ErrorActionPreference='Stop'
if([Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){
    throw 'Run setup as a standard user. Setup never requires elevation.'
}
. "$PSScriptRoot/Tools.ps1"
& {
    . "$PSScriptRoot/G615UV-Manager.ps1" -LoadFunctions -LocalOnly
    Initialize-LocalStudio $PSScriptRoot
    $null=Get-ManagerProfile $script:ProfileFile
    Initialize-BootDesigner
    $null=[G615Studio.Design]::Read("$PSScriptRoot/Themes/Current.json")
}
Write-Host 'Local editor and profile ready. Existing files have been preserved.'
if(!$NonInteractive -and !$PSBoundParameters.ContainsKey('Mode')){
    if((Read-Host 'Enter for the preview editor, or B to build a local firmware package') -eq 'B'){$Mode='Build'}
}
if($Mode -eq 'Build'){
    . "$PSScriptRoot/Manager/Portable.ps1"
    Assert-G615Target
    if(!$NonInteractive -and !$Download -and (!$ZigPath -or !$Edk2Path)){
        $Download=(Read-Host 'Allow checksum-verified Zig and EDK II downloads if missing? [Y/N]') -eq 'Y'
    }
    $tools=Get-G615BuildTools -ZigPath $ZigPath -Edk2Path $Edk2Path -Download:$Download
    $image=& "$PSScriptRoot/src/Build.ps1" @tools
    $master=Join-Path $PSScriptRoot 'uv.efi'
    if(![IO.File]::Exists($master)){[IO.File]::Copy($image.Path,$master,$false)}
    if((Get-FileHash -LiteralPath $master).Hash -ne $image.Hash){throw 'An existing local image differs. It has been preserved. Use a fresh checkout for a clean build.'}
    $cfg=Join-Path $PSScriptRoot 'uv.cfg'
    $configHash=(Get-FileHash -LiteralPath $cfg).Hash
    $themePath=Join-Path $PSScriptRoot 'Themes/Current.json'
    $themeHash=(Get-FileHash -LiteralPath $themePath).Hash
    $stage=Join-Path $PSScriptRoot ('Build/Package-'+$image.Hash.Substring(0,12)+'-'+$configHash.Substring(0,12)+'-'+$themeHash.Substring(0,12))
    $out=Join-Path $stage 'EFI/G615UV'
    [void][IO.Directory]::CreateDirectory($out)
    foreach($file in 'uv.efi','uv.cfg'){
        $src=Join-Path $PSScriptRoot $file
        $dest=Join-Path $out $file
        if(![IO.File]::Exists($dest)){[IO.File]::Copy($src,$dest,$false)}
        $expected=if($file -eq 'uv.efi'){$image.Hash}else{$configHash}
        if((Get-FileHash -LiteralPath $dest).Hash -ne $expected){throw 'Staged copy differs.'}
    }
    & {
        . "$PSScriptRoot/G615UV-Manager.ps1" -LoadFunctions -LocalOnly
        Initialize-BootDesigner
        $values=Get-ManagerProfile (Join-Path $out 'uv.cfg')
        $theme=[G615Studio.Design]::Read($themePath)
        if((Get-FileDigest $themePath) -ne $themeHash){throw 'Theme changed during staging.'}
        $art=Join-Path $out 'uv.skin'
        if(![IO.File]::Exists($art)){
            Write-Host 'Rendering boot artwork...'
            $data=[G615Studio.Package]::Create($theme,$values.Values,$values.Timing,$null)
            if(![G615Studio.Package]::Matches($data,$theme,$values.Values,$values.Timing)){throw 'Failed to verify rendered theme.'}
            Save-ManagerFile $art $data ''
        }
        if(![G615Studio.Package]::Matches([IO.File]::ReadAllBytes($art),$theme,$values.Values,$values.Timing)){throw 'Mismatched staged theme.'}
    }
    Write-Host "Verified local package: $stage"
    Write-Host 'No EFI partition or boot entry was changed. Keep Windows Boot Manager available.'
}
if(!$NoLaunch -and !$NonInteractive){ & "$PSScriptRoot/G615UV-Manager.ps1" -LocalOnly }
