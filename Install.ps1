function Get-PackageHash([string]$Path){
    if([IO.File]::GetAttributes($Path) -band [IO.FileAttributes]::ReparsePoint){throw 'Redirected path.'}
    $stream=[IO.File]::OpenRead($Path)
    try{[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream))}
    finally{$stream.Dispose()}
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
