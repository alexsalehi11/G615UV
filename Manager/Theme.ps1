#Requires -Version 7.0
<#
.SYNOPSIS
Render a G615UV design for review, or explicitly apply a theme to this PC and EFI.
.DESCRIPTION
No switches creates a preview only. Use a copy of Current.json as -DesignPath.
-Apply needs administrator rights and only writes design data for the active profile.
#>
[CmdletBinding()]
param(
    [string]$DesignPath,
    [ValidateRange(0,29)][int]$Stage=21,
    [string]$PreviewPath,
    [switch]$Apply
)
$ErrorActionPreference='Stop'
$location=Split-Path -Parent $PSScriptRoot
$manager=Join-Path $location 'G615UV-Manager.ps1'
if([Threading.Thread]::CurrentThread.ApartmentState -ne 'STA'){throw 'Launch with pwsh -STA.'}
. $manager -LoadFunctions -UseInstalled:$Apply
Initialize-LocalStudio $location
Initialize-BootDesigner
if(!$DesignPath){$DesignPath=Join-Path $location 'Themes\Current.json'}
if(!(Test-Path -LiteralPath $DesignPath -PathType Leaf)){throw 'Select an existing JSON or .g615theme design.'}
$designFile=(Resolve-Path -LiteralPath $DesignPath).ProviderPath
if([IO.Path]::GetExtension($designFile) -notin '.json','.g615theme'){throw 'Only a local theme document can be rendered.'}
$chosen=[G615Studio.Design]::Read($designFile)
if($Apply){
    if(!(Test-ManagerAdmin)){throw 'Administrator access is required to apply a theme.'}
    Get-ManagerSnapshot
    Get-BootDesignState
    if(!$script:Live -or $script:LiveHash -ne $script:MasterHash){throw 'Could not verify the active program and profile.'}
    $active=$script:Live
}else{$active=Get-ManagerProfile $script:ProfileFile}
if(!$Apply -or $PreviewPath){
    if(!$PreviewPath){$PreviewPath=Join-Path $location ('BuildPreview-'+[guid]::NewGuid().ToString('N').Substring(0,10)+'.png')}
    $dest=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($PreviewPath)
    if([IO.Path]::GetExtension($dest) -ine '.png' -or (Test-Path -LiteralPath $dest)){throw 'Choose a new PNG filename.'}
    $artist=[G615Studio.Artist]::new($chosen,$active.Values,$chosen.Width)
    $bitmap=$artist.Frame($Stage)
    $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $file=[IO.File]::Open($dest,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
    try{$encoder.Save($file)}finally{$file.Dispose()}
    "Preview created at $dest"
}
if($Apply){
    $efiBefore=$script:LiveHash
    $voltageBefore=$active.Hash
    $payload=[G615Studio.Package]::Create($chosen,$active.Values,$active.Timing,$null)
    Write-BootDesign $chosen $payload $true
    Get-ManagerSnapshot
    Get-BootDesignState
    if($script:ThemeIssue -or $script:ThemePending -or $script:LiveHash -ne $efiBefore -or $script:Live.Hash -ne $voltageBefore){throw 'Final verification failed. Open the manager to inspect status.'}
    "Theme saved. Program and voltage profile unchanged."
    "EFI SHA-256    $script:LiveHash"
    "Theme SHA-256  $script:SkinHash"
}
