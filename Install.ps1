function Get-PackageHash([string]$Path){
    if([IO.File]::GetAttributes($Path) -band [IO.FileAttributes]::ReparsePoint){throw 'Redirected path.'}
    $stream=[IO.File]::OpenRead($Path)
    try{[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream))}
    finally{$stream.Dispose()}
}
# Keep backups on the PC, including when the destination uses FAT32.
function Update-LocalImage([string]$Folder,$Image,[string]$Expected,[string]$BackupRoot=$Folder){
    $master=[IO.Path]::Combine($Folder,'uv.efi')
    if((Get-PackageHash $Image.Path) -ne $Image.Hash){throw 'Build changed before staging.'}
    if([IO.File]::Exists($master) -and (Get-PackageHash $master) -eq $Image.Hash){return}
    $id=[guid]::NewGuid().ToString('N')
    $temp=[IO.Path]::Combine($Folder,"uv-$id.tmp")
    [IO.File]::Copy($Image.Path,$temp,$false)
    try{
        if((Get-PackageHash $temp) -ne $Image.Hash){throw 'Local image copy failed verification.'}
        if([IO.File]::Exists($master)){
            $old=Get-PackageHash $master
            $recovery=[IO.Directory]::CreateDirectory((Join-Path $BackupRoot 'Recovery'))
            if($recovery.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Redirected recovery directory.'}
            $backup=Join-Path $recovery.FullName ("uv-"+$old.Substring(0,12)+"-$id.efi.bak")
            if($Expected -and $old -ne $Expected){throw 'Installed image changed.'}
            [IO.File]::Copy($master,$backup,$false)
            if((Get-PackageHash $backup) -ne $old){throw 'Previous image changed during replacement. Inspect Recovery.'}
            if((Get-PackageHash $master) -ne $old){throw 'Image changed before replacement.'}
            [IO.File]::Move($temp,$master,$true)
            Write-Host "Previous image saved to $backup"
        }else{
            if($Expected){throw 'Installed image disappeared.'}
            [IO.File]::Move($temp,$master)
        }
        if((Get-PackageHash $master) -ne $Image.Hash){throw 'Local image verification failed.'}
    }finally{
        if([IO.File]::Exists($temp)){[IO.File]::Delete($temp)}
    }
}
function Install-G615Package([string]$Source,[string]$Root,[string[]]$Hashes,[switch]$Upgrade,[string]$BackupRoot=$PSScriptRoot){
    $names='uv.efi','uv.cfg','uv.skin'
    if($Hashes.Count -ne 3){throw 'Three digests required.'}
    $efi=[IO.Path]::Combine($Root,'EFI')
    $dest=[IO.Path]::Combine($efi,'G615UV')
    foreach($dir in $Root,$efi,$dest,$Source){
        if([IO.Directory]::Exists($dir) -and ([IO.File]::GetAttributes($dir) -band [IO.FileAttributes]::ReparsePoint)){throw 'Redirected folder.'}
    }
    function Confirm-Package([string]$Folder){
        foreach($i in 0..2){
            $path=[IO.Path]::Combine($Folder,$names[$i])
            if(![IO.File]::Exists($path) -or (Get-PackageHash $path) -ne $Hashes[$i]){
                throw "Missing or different $($names[$i]). Existing installation preserved."
            }
        }
    }
    Confirm-Package $Source
    if([IO.Directory]::Exists($dest)){
        if($Upgrade){
            $current=[IO.Path]::Combine($dest,'uv.efi')
            $prior=Get-PackageHash $current
            if($prior -ne $Hashes[0] -and !(Test-G615PreviousImage $prior)){
                throw 'Unknown or signed EFI image. Existing files were preserved.'
            }
            $cfg=[IO.Path]::Combine($dest,'uv.cfg')
            if(![IO.File]::Exists($cfg) -or ([IO.File]::GetAttributes($cfg) -band [IO.FileAttributes]::ReparsePoint)){
                throw 'Missing or redirected installed profile.'
            }
            if($prior -ne $Hashes[0]){
                $replacement=[IO.Path]::Combine($Source,'uv.efi')
                Update-LocalImage $dest ([pscustomobject]@{Path=$replacement;Hash=$Hashes[0]}) -Expected $prior -BackupRoot $BackupRoot
            }
            Write-Host 'EFI program verified. Existing profile and artwork retained.'
            return
        }
        Confirm-Package $dest
        Write-Host 'Already installed. All three files match.'
        return
    }
    $temp=[IO.Path]::Combine($efi,('G615UV-stage-'+[guid]::NewGuid().ToString('N')))
    [void][IO.Directory]::CreateDirectory($temp)
    try{
        foreach($name in $names){
            [IO.File]::Copy([IO.Path]::Combine($Source,$name),[IO.Path]::Combine($temp,$name),$false)
        }
        Confirm-Package $temp
        [IO.Directory]::Move($temp,$dest)
        Confirm-Package $dest
    }finally{
        if([IO.Directory]::Exists($temp)){
            foreach($name in $names){[IO.File]::Delete([IO.Path]::Combine($temp,$name))}
            [IO.Directory]::Delete($temp,$false)
        }
    }
    Write-Host 'Verified EFI\G615UV. No boot entry was created.'
}
