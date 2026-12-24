function Get-PackageHash([string]$Path){
    if([IO.File]::GetAttributes($Path) -band [IO.FileAttributes]::ReparsePoint){throw 'Redirected path.'}
    $stream=[IO.File]::OpenRead($Path)
    try{[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream))}
    finally{$stream.Dispose()}
}
# Update only the working copy. Never use this for the system partition.
function Update-LocalImage([string]$Folder,$Image){
    $master=Join-Path $Folder 'uv.efi'
    if((Get-PackageHash $Image.Path) -ne $Image.Hash){throw 'Build changed before staging.'}
    if([IO.File]::Exists($master) -and (Get-PackageHash $master) -eq $Image.Hash){return}
    $id=[guid]::NewGuid().ToString('N')
    $temp=Join-Path $Folder "uv-$id.tmp"
    [IO.File]::Copy($Image.Path,$temp,$false)
    try{
        if((Get-PackageHash $temp) -ne $Image.Hash){throw 'Local image copy failed verification.'}
        if([IO.File]::Exists($master)){
            $old=Get-PackageHash $master
            $recovery=[IO.Directory]::CreateDirectory((Join-Path $Folder 'Recovery'))
            if($recovery.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Redirected recovery directory.'}
            $backup=Join-Path $recovery.FullName ("uv-"+$old.Substring(0,12)+"-$id.efi.bak")
            [IO.File]::Replace($temp,$master,$backup)
            if((Get-PackageHash $backup) -ne $old){throw 'Previous image changed during replacement. Inspect Recovery.'}
            Write-Host "Previous local image saved to $backup"
        }else{
            [IO.File]::Move($temp,$master)
        }
        if((Get-PackageHash $master) -ne $Image.Hash){throw 'Local image verification failed.'}
    }finally{
        if([IO.File]::Exists($temp)){[IO.File]::Delete($temp)}
    }
}
function Install-G615Package([string]$Source,[string]$Root,[string[]]$Hashes){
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
