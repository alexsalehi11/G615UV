#Requires -Version 7
$ErrorActionPreference='Stop'
$modes=(Get-Command "$PSScriptRoot/Setup.ps1").Parameters['Mode'].Attributes |
    Where-Object { $_ -is [Management.Automation.ValidateSetAttribute] }
if(($modes.ValidValues -join ',') -ne 'Preview,Build,PC'){throw 'Unexpected install destination'}
function Reject([scriptblock]$Action){
    try{& $Action}catch{return}
    throw 'Invalid target accepted'
}
. "$PSScriptRoot/Install.ps1"
$temp=[IO.Directory]::CreateTempSubdirectory('G615-').FullName
$src="$temp/source"
$names='uv.efi','uv.cfg','uv.skin'
[void][IO.Directory]::CreateDirectory($src)
$hashes=foreach($f in $names){
    [IO.File]::WriteAllText("$src/$f",$f)
    Get-PackageHash "$src/$f"
}
$image=[pscustomobject]@{Path="$src/uv.efi";Hash=$hashes[0]}
Update-LocalImage $temp $image
[IO.File]::WriteAllText("$temp/uv.efi",'previous')
$image.Hash=$hashes[1]
Reject {Update-LocalImage $temp $image}
if([IO.File]::ReadAllText("$temp/uv.efi") -ne 'previous'){throw 'Changed master on bad digest'}
$image.Hash=$hashes[0]
Update-LocalImage $temp $image
Update-LocalImage $temp $image
$copies=@(Get-ChildItem "$temp/Recovery" -Filter '*.efi.bak')
if($copies.Count -ne 1 -or [IO.File]::ReadAllText($copies[0].FullName) -ne 'previous' -or
    (Get-PackageHash "$temp/uv.efi") -ne $image.Hash){throw 'Local refresh or backup failed'}
'PASS: first build, digest mismatch, local update, backup and repeat build'
foreach($kind in 'Microsoft/Boot/bootmgfw.efi'){
    $root=Join-Path $temp ([guid]::NewGuid().ToString('N'))
    $loader="$root/EFI/$kind"
    [void][IO.Directory]::CreateDirectory((Split-Path $loader))
    [IO.File]::WriteAllText($loader,'existing')
    Install-G615Package $src $root $hashes
    Install-G615Package $src $root $hashes
    $cfg="$root/EFI/G615UV/uv.cfg"
    [IO.File]::WriteAllText($cfg,'custom')
    Reject {Install-G615Package $src $root $hashes}
    if([IO.File]::ReadAllText($cfg) -ne 'custom' -or [IO.File]::ReadAllText($loader) -ne 'existing'){throw 'Overwrite'}
}
'PASS: PC EFI layout, repeat installs and conflicting profiles'
