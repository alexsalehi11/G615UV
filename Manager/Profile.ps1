# G615UV Manager 4 - stock PowerShell 7 and Windows desktop libraries.
# Signed millivolts in the editor, unsigned magnitudes in the firmware file.
$script:TargetKeys=[string[]]@('P0','P1','P2','P3','P4','P5','P6','P7','E0','E1','E2','E3','PCACHE','ECACHE')
$script:TimingChoices=[string[]]@('Instant','Standard','Extended')
$script:Labels=[string[]]@('P-core 0','P-core 1','P-core 2','P-core 3','P-core 4','P-core 5','P-core 6','P-core 7','E-cluster 0','E-cluster 1','E-cluster 2','E-cluster 3','P-cache','E-cache')
function Test-ManagerAdmin {
    return ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}
function Get-ManagerEsp {
    if($script:PreviewOnly){throw 'Offline preview cannot access the system partition.'}
    if(!(Test-ManagerAdmin)){throw 'Administrator access is required to read the EFI partition.'}
    return Get-InstalledG615Path
}
function Get-FileDigest([string]$Path){
    if(![IO.File]::Exists($Path)){return ''}
    $stream=[IO.File]::Open($Path,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::Read)
    try{return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream))}finally{$stream.Dispose()}
}
function Read-ManagerValues([byte[]]$Bytes){
    if(!$Bytes -or $Bytes.Length -gt 4096){throw 'The profile must contain 1 to 4096 bytes.'}
    $offset=0
    if($Bytes.Length -ge 3 -and $Bytes[0] -eq 239 -and $Bytes[1] -eq 187 -and $Bytes[2] -eq 191){$offset=3}
    $str=[Text.UTF8Encoding]::new($false,$true).GetString($Bytes,$offset,$Bytes.Length-$offset)
    if($str -cmatch '[^\x09\x0a\x0d\x20-\x7e]'){throw 'Use plain ASCII text for the firmware profile.'}
    $table=@{};$timing='Standard';$hasTiming=$false
    foreach($line in ($str -split '\r\n|\r|\n')){
        if($line -cmatch '^# Display=(Instant|Standard|Extended)$'){
            if($hasTiming){throw 'Repeated display setting.'}
            $timing=$Matches[1];$hasTiming=$true;continue
        }
        if($line -match '^\s*(#|$)'){continue}
        if($line -cnotmatch '^\s*(P[0-7]|E[0-3]|PCACHE|ECACHE)\s*=\s*([0-9]{1,3})\s*$'){throw 'Invalid profile entry. Use uppercase target names and whole magnitudes from 0 to 255.'}
        $key=$Matches[1];$value=[int]$Matches[2]
        if($table.ContainsKey($key) -or $value -gt 255){throw "Duplicate or invalid entry for $key."}
        $table[$key]=-$value
    }
    if($table.Count -ne 14){throw 'Missing target. All 14 offsets are required.'}
    [pscustomobject]@{Values=[int[]]@($script:TargetKeys|ForEach-Object {$table[$_]});Timing=$timing;Text=$str;Hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($Bytes))}
}
function Get-ManagerProfile([string]$Path){
    if(![IO.File]::Exists($Path) -or [IO.FileInfo]::new($Path).Length -gt 4096){throw "Missing or oversized profile at $Path"}
    return Read-ManagerValues ([IO.File]::ReadAllBytes($Path))
}
function ConvertTo-ManagerBytes([int[]]$Values,[string]$Timing,[string]$Template=''){
    if($Values.Count -ne 14 -or $Timing -cnotin $script:TimingChoices){throw 'Incomplete profile.'}
    for($i=0;$i -lt 14;$i++){if($Values[$i] -lt -255 -or $Values[$i] -gt 0){throw 'Offsets must be in the range -255 through 0 mV.'}}
    $lines=[Collections.Generic.List[string]]::new()
    if($Template){
        foreach($t in ($Template -split '\r\n|\r|\n')){
            if($t -cmatch '^# Display='){continue}
            if($t -match '^# G615UV per-boot offsets, mV'){continue}
            if($t -match '^# Applied by uv\.efi:'){continue}
            if($t -cmatch '^# G615UV [34] /'){continue}
            if($t -match '^\s*#'){$lines.Add($t)}
        }
    }
    $lines.Insert(0,'# G615UV 4 / Offsets in mV. Firmware treats each number as a negative magnitude.')
    $lines.Insert(1,"# Display=$Timing")
    for($i=0;$i -lt 14;$i++){$lines.Add($script:TargetKeys[$i]+'='+(-$Values[$i]))}
    $bytes=[Text.Encoding]::ASCII.GetBytes(($lines -join "`r`n")+"`r`n")
    $recheck=Read-ManagerValues $bytes
    if(($recheck.Values -join ',') -cne ($Values -join ',') -or $recheck.Timing -cne $Timing){throw 'Profile round trip failed.'}
    return ,$bytes
}
function Get-ProfileChanges($Old,$New){
    if(!$Old -or !$New){return @('No comparison available')}
    for($i=0;$i -lt 14;$i++){
        $v=$New.Values[$i];$before=$Old.Values[$i]
        if($v -ne $before){'{0,-13} {1,4}  ->  {2,4} mV' -f $script:Labels[$i],$before,$v}
    }
    if($Old.Timing -ne $New.Timing){"Boot display   $($Old.Timing) -> $($New.Timing)"}
}
function Read-BootSummary([string]$Path,[datetime]$Boot){
    if(![IO.File]::Exists($Path)){return $null}
    $f=[IO.FileInfo]::new($Path)
    if($f.Length -ne 2048){throw 'Unexpected boot log size.'}
    $body=[IO.File]::ReadAllText($Path,[Text.Encoding]::ASCII).Trim()
    if($body -cnotmatch '^G615UV ([234]) \| ([^\r\n]+)'){throw 'Not a G615UV boot receipt.'}
    $ver=$Matches[1];$head=$Matches[2]
    $when=$f.LastWriteTime
    $age=($Boot-$when).TotalSeconds
    $confirmed=$head -ceq 'Verified 14/14 - starting Windows' -and $body -cmatch 'Matched at verify stage 14/14, 32/32 logical CPUs'
    $reply=@{};$config=@{}
    foreach($line in ($body -split '\r?\n')){
        if($line -cmatch '^([A-Z0-9]+)\s+(\d+)\s+(-?\d+)\s+([0-9A-F]{8})\s+([0-9A-F]{8})\s+([0-9A-F]{8})\s+(-?[\d.]+)\s+match\s*$'){
            $id=$Matches[1];$request=[int]$Matches[3]
            $mv=([Convert]::ToInt32($Matches[6],16) -shr 21)*1000.0/1024
            if($id -cnotin $script:TargetKeys -or $reply.ContainsKey($id) -or $Matches[5] -ne $Matches[6] -or [math]::Abs($request-$mv) -gt 0.5 -or $request -lt -255 -or $request -gt 0){$confirmed=$false;continue}
            $reply[$id]=$mv;$config[$id]=$request
        }
    }
    $ok=$confirmed -and $reply.Count -eq 14
    [pscustomobject]@{Version=$ver;Stamp=$when;Fresh=($age -ge -5 -and $age -lt 90);Verified=$ok;Reply=$reply;Requested=$config;Text=$body;Title=$head}
}
function Save-ManagerFile([string]$Path,[byte[]]$Data,[string]$Expected){
    # A staging file on the same filesystem prevents a truncated live profile.
    # Concurrent edits abort this save. Do not mount a drive letter.
    $parent=[IO.Path]::GetDirectoryName($Path)
    if(![IO.Directory]::Exists($parent) -or ([IO.File]::GetAttributes($parent) -band [IO.FileAttributes]::ReparsePoint)){throw 'Unsafe or unavailable destination.'}
    if([IO.File]::Exists($Path) -and ([IO.File]::GetAttributes($Path) -band [IO.FileAttributes]::ReparsePoint)){throw 'Refusing to replace a link.'}
    $hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($Data))
    if((Get-FileDigest $Path) -ne $Expected){throw 'This file changed outside the editor. Refresh and try again.'}
    if($hash -eq $Expected){return}
    $next=[IO.Path]::Combine($parent,'g615-'+[guid]::NewGuid().ToString('N')+'.tmp')
    $opened=$false
    try{
        $s=[IO.File]::Open($next,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
        $opened=$true
        try{$s.Write($Data,0,$Data.Length);$s.Flush($true)}finally{$s.Dispose()}
        if((Get-FileDigest $next) -ne $hash){throw 'Staged file verification failed.'}
        if((Get-FileDigest $Path) -ne $Expected){throw 'The file was modified while saving. Refresh before continuing.'}
        [IO.File]::Move($next,$Path,($Expected -ne ''))
        if((Get-FileDigest $Path) -ne $hash){throw 'Saved file could not be verified.'}
    }finally{
        if($opened -and [IO.File]::Exists($next)){Remove-Item -LiteralPath $next -ErrorAction SilentlyContinue}
    }
}
function Save-ManagerProfile($Draft,[bool]$Deploy){
    $pc=Get-ManagerProfile $script:ProfileFile
    if($pc.Hash -ne $script:Local.Hash){throw 'The local profile changed on disk. Refresh before saving.'}
    $changes=@(Get-ProfileChanges $pc $Draft)
    $timerEdit=Test-DesignDurationEdit
    if($timerEdit -and $script:ThemeIssue){throw 'Fix the boot design before saving its timing.'}
    if($timerEdit -and ($pc.Values -join ',') -eq ($Draft.Values -join ',') -and
       (!$Deploy -or ($script:Live -and ($script:Live.Values -join ',') -eq ($Draft.Values -join ',')))){
        # Reuse the designer's atomic publication for timing-only edits.
        # This also preserves line endings and comments in both uv.cfg files.
        $art=$null
        if($Deploy){$art=New-ProfileGraphics $Draft}
        Write-BootDesign $script:ThemeModel $art $Deploy $Draft.Timing
        return
    }
    $bytes=if($changes.Count){ConvertTo-ManagerBytes $Draft.Values $Draft.Timing $pc.Text}else{,([IO.File]::ReadAllBytes($script:ProfileFile))}
    $next=Read-ManagerValues $bytes
    if(!$Deploy -and !$changes.Count -and !$timerEdit){return}
    $undo=Join-Path $script:HomeDir 'Recovery'
    if(![IO.Directory]::Exists($undo)){[void][IO.Directory]::CreateDirectory($undo)}
    if($Deploy){
        $esp=Get-ManagerEsp
        $remote=$esp+'\uv.cfg'
        $active=Get-ManagerProfile $remote
        if(!$script:Live -or $active.Hash -ne $script:Live.Hash){throw 'EFI profile changed. Refresh before syncing.'}
        if($script:LiveHash -ne (Get-FileDigest ($esp+'\uv.efi'))){throw 'The EFI image changed. Refresh before syncing.'}
        Assert-StudioImage $esp
        $skinPath=$esp+'\uv.skin'
        $prevSkin=if($script:SkinHash){,([IO.File]::ReadAllBytes($skinPath))}else{$null}
        $repaint=$timerEdit -or $script:ThemePending -or @(Get-ProfileChanges $active $next).Count -or !$prevSkin
        if($repaint){
            $graphic=New-ProfileGraphics $next
            $afterPaint=[G615Studio.Package]::Hash($graphic)
            Assert-StudioImage $esp
        }
        if($active.Hash -ne $next.Hash){
            $previousPath=Join-Path $undo 'Previous-EFI.cfg'
            Save-ManagerFile $previousPath ([IO.File]::ReadAllBytes($remote)) (Get-FileDigest $previousPath)
        }
    }
    # Combined voltage and timer edits are published as one transaction.
    $edits=[Collections.Generic.List[object]]::new()
    function Add-ProfileEdit([string]$path,[byte[]]$content,[string]$expected){
        if((Get-FileDigest $path) -ne $expected){throw 'Concurrent change detected. Refresh the manager.'}
        $desired=Get-FileDigestBytes $content
        if($desired -eq $expected){return}
        $prior=$null
        if($expected){
            $prior=[IO.File]::ReadAllBytes($path)
            if((Get-FileDigestBytes $prior) -ne $expected){throw 'A file changed during preparation.'}
        }
        $edits.Add([pscustomobject]@{Path=$path;Before=$expected;After=$desired;Original=$prior;Content=$content})
    }
    function Get-FileDigestBytes([byte[]]$data){
        return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($data))
    }
    if($timerEdit){
        $designFile=Join-Path (Get-ThemeRoot) 'Current.json'
        $script:ThemeModel.Validate()
        if($script:ThemeFileHash){
           $designBackup=Join-Path $undo 'Previous.g615theme'
           Add-ProfileEdit $designBackup ([IO.File]::ReadAllBytes($designFile)) (Get-FileDigest $designBackup)
        }
        Add-ProfileEdit $designFile ([Text.UTF8Encoding]::new($false).GetBytes($script:ThemeModel.Json())) $script:ThemeFileHash
    }
    if($changes.Count){
        $prev=Join-Path $undo 'Previous-PC.cfg'
        Add-ProfileEdit $prev ([IO.File]::ReadAllBytes($script:ProfileFile)) (Get-FileDigest $prev)
        Add-ProfileEdit $script:ProfileFile $bytes $pc.Hash
    }
    if($Deploy){
        if($repaint){Add-ProfileEdit $skinPath $graphic $script:SkinHash}
        Add-ProfileEdit $remote $bytes $active.Hash
        Assert-StudioImage $esp
    }
    $completed=0
    try{
        foreach($edit in $edits){
            $completed++
            Save-ManagerFile $edit.Path $edit.Content $edit.Before
        }
        if((Get-FileDigest $script:ProfileFile) -ne $next.Hash){throw 'Saved profile could not be verified.'}
        if($Deploy){
            if((Get-FileDigest $remote) -ne $next.Hash){throw 'The two profiles did not match after sync.'}
            if($repaint -and (Get-FileDigest $skinPath) -ne $afterPaint){throw 'The boot artwork changed concurrently. Refresh before syncing again.'}
            if((Get-FileDigest ($esp+'\uv.efi')) -ne $script:LiveHash){throw 'The boot image changed separately. Refresh before continuing.'}
        }
    }catch{
        $why=$_.Exception.Message
        for($i=$completed-1;$i -ge 0;$i--){
            $edit=$edits[$i]
            if((Get-FileDigest $edit.Path) -ne $edit.After){continue}
            if($edit.Before){Save-ManagerFile $edit.Path $edit.Original $edit.After}
            elseif($edit.Path -in @($designBackup,$designFile,$skinPath,$prev)){Remove-Item -LiteralPath $edit.Path}
        }
        throw $why
    }
}
function Get-ManagerSnapshot {
    $script:Local=Get-ManagerProfile $script:ProfileFile
    $script:MasterHash=Get-FileDigest (Join-Path $script:HomeDir 'uv.efi')
    $script:Live=$null;$script:Receipt=$null;$script:LiveHash='';$script:Problem='';$script:LogNote=''
    if($script:PreviewOnly){$script:Problem='Local preview. Changes stay on this PC.';return}
    try{
        $esp=Get-ManagerEsp
        $candidate=Get-ManagerProfile ($esp+'\uv.cfg')
        $hash=Get-FileDigest ($esp+'\uv.efi')
        if(!$hash -or !$script:MasterHash -or ($hash -ne $script:MasterHash -and !(Test-G615PreviousImage $hash))){
            throw 'EFI image differs from the local build. Sync is unavailable.'
        }
        $script:LiveHash=$hash
        $script:Live=$candidate
        try{$script:Receipt=Read-BootSummary ($esp+'\uv-last.txt') $script:BootTime}
        catch{$script:LogNote=$_.Exception.Message}
    }catch{$script:Problem=$_.Exception.Message}
}
function Get-CandidateImage([string]$Path){
    $blob=[IO.File]::ReadAllBytes($Path)
    if($blob.Length -lt 512 -or $blob.Length -gt 4194304 -or [BitConverter]::ToUInt16($blob,0) -ne 0x5a4d){throw 'Bad file header.'}
    $pe=[BitConverter]::ToUInt32($blob,0x3c)
    if($pe+96 -gt $blob.Length -or [BitConverter]::ToUInt32($blob,$pe) -ne 0x4550 -or [BitConverter]::ToUInt16($blob,($pe+4)) -ne 0x8664 -or [BitConverter]::ToUInt16($blob,($pe+92)) -ne 10){throw 'Not an x64 EFI application.'}
    return ,$blob
}
function Publish-Rebuild($Built){
    $pc=Join-Path $script:HomeDir 'uv.efi'
    $fw=(Get-ManagerEsp)+'\uv.efi'
    $bytes=Get-CandidateImage $Built.Path
    if([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)) -ne $Built.Hash){throw 'The build changed.'}
    if((Get-FileDigest $pc) -ne $script:MasterHash -or (Get-FileDigest $fw) -ne $script:LiveHash -or ($script:MasterHash -ne $script:LiveHash -and !(Test-G615PreviousImage $script:LiveHash))){throw 'Firmware copies differ or changed since refresh. No image was published.'}
    if($Built.Hash -eq $script:MasterHash -and $Built.Hash -eq $script:LiveHash){return}
    $restore=Join-Path $script:HomeDir ('Recovery\EFI-'+[guid]::NewGuid().ToString('N')+'.efi.bak')
    $prior=Get-CandidateImage $fw
    if(([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($prior))) -ne $script:LiveHash){throw 'Installed image changed.'}
    Save-ManagerFile $restore $prior ''
    $backup=Join-Path $script:HomeDir 'Recovery\Previous-build.efi.bak'
    $old=Get-CandidateImage $pc
    Save-ManagerFile $backup $old (Get-FileDigest $backup)
    Save-ManagerFile $pc $bytes $script:MasterHash
    try{Save-ManagerFile $fw $bytes $script:LiveHash}
    catch{
        if((Get-FileDigest $pc) -eq $Built.Hash -and (Get-FileDigest $fw) -eq $script:LiveHash){Save-ManagerFile $pc $old $Built.Hash}
        throw
    }
}
