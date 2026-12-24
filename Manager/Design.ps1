# Only runs in the desktop manager. Theme sources are inert JSON, never XAML or code.
$script:ThemeModel=$null
$script:ThemePending=$false
$script:ThemeIssue=''
$script:ThemeFileHash=''
$script:SkinHash=''
$script:ThemeSummary=''
$script:Rendering=$false
function Initialize-BootDesigner{
    if('G615Studio.Design' -as [type]){return}
    $path=Join-Path $script:HomeDir 'Manager'
    Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase,System.Xaml
    $references=@(Get-ChildItem -LiteralPath "$PSHOME\ref" -File -Filter '*.dll'|Where-Object Name -ne 'WindowsBase.dll'|ForEach-Object FullName)
    $references+=@("PresentationCore.dll","PresentationFramework.dll","WindowsBase.dll","System.Xaml.dll")|ForEach-Object { Join-Path $PSHOME $_ }
    $source=[IO.File]::ReadAllText("$path\Studio.cs")+[Environment]::NewLine+[IO.File]::ReadAllText("$path\StudioEditor.cs")+[Environment]::NewLine+[IO.File]::ReadAllText("$path\StudioExtras.cs")+[Environment]::NewLine+[IO.File]::ReadAllText("$path\StudioEclipse.cs")+[Environment]::NewLine+[IO.File]::ReadAllText("$path\Totality.cs")
    Add-Type -TypeDefinition $source -ReferencedAssemblies $references -IgnoreWarnings -WarningAction SilentlyContinue
}
function Get-ThemeRoot {
    $folder=Join-Path $script:HomeDir 'Themes'
    if(![IO.Directory]::Exists($folder)){[void][IO.Directory]::CreateDirectory($folder)}
    if([IO.File]::GetAttributes($folder) -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected theme directory redirection.'}
    return $folder
}
# Extended+ and Extended++ are aliases for existing custom timings.
# Preserve the original design and timing while the user edits a draft.
$script:SavedTimerType='Follow manager'
$script:SavedTimerMs=4000
function Test-DesignDurationEdit{
    return ($null -ne $script:ThemeModel -and
       ($script:ThemeModel.ProfileTime -ne $script:SavedTimerType -or
        ($script:ThemeModel.ProfileTime -eq 'Custom' -and $script:ThemeModel.WaitMs -ne $script:SavedTimerMs)))
}
function Restore-DesignDuration{
    if($script:ThemeModel){
        $script:ThemeModel.ProfileTime=$script:SavedTimerType
        $script:ThemeModel.WaitMs=$script:SavedTimerMs
    }
}
function Set-TimerButtons{
    $priorBusy=$script:Busy
    try{
        $script:Busy=$true
        $mode=if($script:ThemeModel){$script:ThemeModel.DisplayMode($script:Timing)}else{$script:Timing}
        foreach($key in @('Instant','Standard','Extended','ExtendedPlus','ExtendedPlusPlus')){
            $script:Controls[$key].IsChecked=($mode -eq $key)
        }
    }finally{$script:Busy=$priorBusy}
}
function Get-BootDesignState{
    $script:ThemePending=$false;$script:ThemeIssue='';$script:SkinHash='';$script:ThemeModel=$null;$script:ThemeFileHash=''
    $script:ThemeSummary='Local design'
    try{
        Initialize-BootDesigner
        $local=Join-Path (Get-ThemeRoot) 'Current.json'
        $script:ThemeFileHash=Get-FileDigest $local
        $script:ThemeModel=[G615Studio.Design]::Read($local)
        $script:SavedTimerType=$script:ThemeModel.ProfileTime
        $script:SavedTimerMs=$script:ThemeModel.WaitMs
        if(!$script:Live){return}
        $esp=Get-ManagerEsp
        $skin=$esp+'\uv.skin'
        if(![IO.File]::Exists($skin)){$script:ThemePending=$true;$script:ThemeSummary='No boot artwork installed';return}
        $meta=[IO.FileInfo]::new($skin)
        if($meta.Length -gt 33554432 -or ($meta.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'The EFI theme file has an unexpected size or type.'}
        $file=[IO.File]::ReadAllBytes($skin)
        $script:SkinHash=[G615Studio.Package]::Hash($file)
        $script:ThemePending=$true
        try{
            if([G615Studio.Package]::Matches($file,$script:ThemeModel,$script:Live.Values,$script:Live.Timing)){$script:ThemePending=$false}
        }catch{$script:ThemeSummary='Rebuild the theme with Apply to boot';return}
        $script:ThemeSummary=if($script:ThemePending){'Design differs from EFI'}else{'Design in sync'}
    }catch{
        $script:ThemeIssue=$_.Exception.Message
        if(('G615Studio.Design' -as [type]) -and !$script:ThemeModel){$script:ThemeModel=[G615Studio.Design]::new()}
        $script:ThemeSummary='Design needs attention'
    }
}
function Update-DesignNote {
    $ui=$script:Controls
    if(!$script:ThemeModel){$ui.DesignNote.Text='Designer unavailable';$ui.DesignNote.ToolTip=$script:ThemeIssue;return}
    $d=$script:ThemeModel
    if($script:Wnd){
        $image=$script:Wnd.FindName('EclipseEmblem')
        $stock=$script:Wnd.FindName('ManagerEmblem')
        if($image -and $stock){
            if($d.WordmarkStyle -eq 'Eclipse'){
                if($image.Tag -ne ($d.Colors['LogoA']+$d.Colors['LogoB']+$d.Glow+$d.Light)){
                    $image.Source=[G615Studio.EclipseIcon]::Create($d)
                    $image.Tag=$d.Colors['LogoA']+$d.Colors['LogoB']+$d.Glow+$d.Light
                }
                $image.Visibility='Visible';$stock.Visibility='Collapsed'
            }else{$image.Visibility='Collapsed';$stock.Visibility='Visible'}
        }
    }
    $ui.DesignNote.Text=$d.Name+'  ·  '+$script:ThemeSummary
    $ui.DesignNote.ToolTip=if($script:ThemeIssue){$script:ThemeIssue}else{'Edit colors, layout, labels, fonts, artwork and animation.'}
    $ui.DesignNote.Foreground=if($script:ThemeIssue -or $script:ThemePending){$script:Warm}else{$script:Quiet}
    $ui.SwatchA.Fill=$d.Colors['ProgressA'];$ui.SwatchB.Fill=$d.Colors['P'];$ui.SwatchC.Fill=$d.Colors['ProgressB']
    if($d.ProfileTime -eq 'Custom' -and $script:Timing -ne 'Instant'){
        $ui.TimeDetail.Text=if($d.WaitMs -in 6000,8000){('{0:0} seconds' -f ($d.WaitMs/1000.0))}else{('{0:0.##} s custom' -f ($d.WaitMs/1000.0))}
    }
}
function Assert-StudioImage([string]$Esp){
    $img=Get-FileDigest ($Esp+'\uv.efi')
    if(!$img -or $img -ne $script:LiveHash -or $img -ne $script:MasterHash){throw 'The EFI image has changed. Refresh and check the installed version.'}
    if((Get-FileDigest ($Esp+'\uv.cfg')) -ne $script:Live.Hash){throw 'The EFI voltage profile changed. Refresh before applying a theme.'}
    if((Get-FileDigest ($Esp+'\uv.skin')) -ne $script:SkinHash){throw 'The boot artwork changed outside the editor. Refresh first.'}
}
# The designer changes only the display directive. Preserve byte order,
# line endings, comments and all 14 magnitudes in each profile separately.
function New-DisplayTimingBytes([byte[]]$Original,[string]$Timing){
    if($Timing -cnotin $script:TimingChoices){throw 'Unknown display duration.'}
    $old=Read-ManagerValues $Original
    if($old.Timing -ceq $Timing){return ,$Original}
    $text=$old.Text
    $directive='(?m)(?<![^\r\n])# Display=(Instant|Standard|Extended)(?=\r|\n|\z)'
    if([regex]::IsMatch($text,$directive)){$text=[regex]::Replace($text,$directive,('# Display='+$Timing))}
    else{$text='# Display='+$Timing+[Environment]::NewLine+$text}
    if($Original.Length -ge 3 -and $Original[0] -eq 239 -and $Original[1] -eq 187 -and $Original[2] -eq 191){$text=[char]0xfeff+$text}
    $outBytes=[Text.UTF8Encoding]::new($false).GetBytes($text)
    $check=Read-ManagerValues $outBytes
    if($check.Timing -cne $Timing -or ($old.Values -join ',') -cne ($check.Values -join ',')){throw 'Display edit changed a voltage or timing value unexpectedly.'}
    return ,$outBytes
}
function Write-BootDesign($Theme,[byte[]]$Image,[bool]$Publish,[string]$DesiredTiming=''){
    if($DesiredTiming -and $DesiredTiming -cnotin $script:TimingChoices){throw 'Invalid playback mode.'}
    $dpath=Join-Path (Get-ThemeRoot) 'Current.json'
    $Theme.Validate()
    if((Get-FileDigest $dpath) -ne $script:ThemeFileHash){throw 'Local design changed outside the editor. Refresh before saving.'}
    $next=[Text.UTF8Encoding]::new($false).GetBytes($Theme.Json())
    $newHash=[G615Studio.Package]::Hash($next)
    $original=$null
    if($script:ThemeFileHash){
        $original=[IO.File]::ReadAllBytes($dpath)
        if($original.Length -gt 28000000){throw 'Unexpected local design file size.'}
    }
    if($Publish){
        if(!$script:Live -or !$Image){throw 'Open the manager with administrator access to apply a design.'}
        $esp=Get-ManagerEsp
        Assert-StudioImage $esp
        $renderTiming=if($DesiredTiming){$DesiredTiming}else{$script:Live.Timing}
        if(![G615Studio.Package]::Matches($Image,$Theme,$script:Live.Values,$renderTiming)){throw 'The rendered artwork does not match the active profile and duration.'}
        $dest=$esp+'\uv.skin'
    }
    $pending=[Collections.Generic.List[object]]::new()
    $committing=[Collections.Generic.List[object]]::new()
    function Add-DesignChange([string]$Path,[byte[]]$Data,[string]$Before){
        if((Get-FileDigest $Path) -ne $Before){throw 'An external change was detected. Refresh before applying.'}
        $after=[G615Studio.Package]::Hash($Data)
        if($after -eq $Before){return}
        $old=$null
        if($Before){
            $old=[IO.File]::ReadAllBytes($Path)
            if([G615Studio.Package]::Hash($old) -ne $Before){throw 'A file changed during preparation.'}
        }
        $pending.Add([pscustomobject]@{Path=$Path;Data=$Data;Before=$Before;After=$after;Old=$old})
    }
    if($original -and $newHash -ne $script:ThemeFileHash){
        $prev=Join-Path $script:HomeDir 'Recovery\Previous.g615theme'
        Add-DesignChange $prev $original (Get-FileDigest $prev)
    }
    $expectedLive=if($Publish){$script:Live.Hash}else{''}
    $wantLive=$null
    if($DesiredTiming){
        if(!$script:Local -or (Get-FileDigest $script:ProfileFile) -ne $script:Local.Hash){throw 'The PC profile changed. Refresh before changing timing.'}
        if($script:Local.Timing -cne $DesiredTiming){
            $pcBefore=[IO.File]::ReadAllBytes($script:ProfileFile)
            $pcNext=New-DisplayTimingBytes $pcBefore $DesiredTiming
            $backup=Join-Path $script:HomeDir 'Recovery\Previous-PC.cfg'
            Add-DesignChange $backup $pcBefore (Get-FileDigest $backup)
            Add-DesignChange $script:ProfileFile $pcNext $script:Local.Hash
        }
        if($Publish -and $script:Live.Timing -cne $DesiredTiming){
            $liveBefore=[IO.File]::ReadAllBytes($esp+'\uv.cfg')
            $wantLive=New-DisplayTimingBytes $liveBefore $DesiredTiming
            $expectedLive=[G615Studio.Package]::Hash($wantLive)
            $backup=Join-Path $script:HomeDir 'Recovery\Previous-EFI.cfg'
            Add-DesignChange $backup $liveBefore (Get-FileDigest $backup)
        }
    }
    Add-DesignChange $dpath $next $script:ThemeFileHash
    if($Publish){
        Add-DesignChange $dest $Image $script:SkinHash
        if($wantLive){Add-DesignChange ($esp+'\uv.cfg') $wantLive $script:Live.Hash}
        Assert-StudioImage $esp
    }
    try{
        foreach($item in $pending){
            $committing.Add($item)
            Save-ManagerFile $item.Path $item.Data $item.Before
        }
        if((Get-FileDigest $dpath) -ne $newHash){throw 'The saved design changed unexpectedly.'}
        if($DesiredTiming -and (Get-ManagerProfile $script:ProfileFile).Timing -cne $DesiredTiming){throw 'Local timer verification failed.'}
        if($Publish){
            if((Get-FileDigest $dest) -ne [G615Studio.Package]::Hash($Image)){throw 'Cannot verify saved boot artwork.'}
            if((Get-FileDigest ($esp+'\uv.efi')) -ne $script:LiveHash -or (Get-FileDigest ($esp+'\uv.cfg')) -ne $expectedLive){throw 'An external edit occurred during theme publication. Refresh.'}
        }
    }catch{
        $errorText=$_.Exception.Message
        $failedRestore=[Collections.Generic.List[string]]::new()
        for($i=$committing.Count-1;$i -ge 0;$i--){
            $item=$committing[$i]
            try{
                $current=Get-FileDigest $item.Path
                if($current -eq $item.Before){continue}
                if($current -ne $item.After){throw 'External change'}
                if($item.Before){Save-ManagerFile $item.Path $item.Old $item.After}
                elseif($item.Path -in @($dpath,$dest,(Join-Path $script:HomeDir 'Recovery\Previous.g615theme'),(Join-Path $script:HomeDir 'Recovery\Previous-PC.cfg'),(Join-Path $script:HomeDir 'Recovery\Previous-EFI.cfg'))){
                    Remove-Item -LiteralPath $item.Path -ErrorAction Stop
                }
                if((Get-FileDigest $item.Path) -ne $item.Before){throw 'Restoration failed.'}
            }catch{$failedRestore.Add([IO.Path]::GetFileName($item.Path))}
        }
        if($failedRestore.Count){$errorText+=' Check these files before trying again: '+($failedRestore -join ', ')}
        throw $errorText
    }
}
function Show-BootDesigner {
    Initialize-BootDesigner
    if(!$script:ThemeModel){throw 'Cannot load this design. '+$script:ThemeIssue}
    $active=if($script:Live){$script:Live}else{$script:Local}
    $connected=!!$script:Live -and $script:LiveHash -eq $script:MasterHash
    $draftTime=if($script:Timing){$script:Timing}else{$active.Timing}
    $timeDraft=(Test-DesignDurationEdit) -or ($draftTime -ne $active.Timing)
    $info=if($timeDraft){'Timer preview'}else{$script:ThemeSummary}
    $ed=[G615Studio.StudioEditor]::new($script:HomeDir,$script:ThemeModel,$active.Values,$draftTime,$connected,$info)
    $ed.Window.Owner=$script:Wnd
    [void]$ed.Window.ShowDialog()
    if(!$ed.Outcome){return}
    $publish=($ed.Outcome -eq 'Apply')
    try{
        $duration=if($ed.TimingChanged -or $timeDraft -or $ed.Timing -ne $script:Local.Timing){$ed.Timing}else{''}
        Write-BootDesign $ed.Theme $ed.Built $publish $duration
        if($duration){
            $script:Timing=$duration
        }
    }finally{
        if($duration){
            if($script:Live){Get-ManagerSnapshot}else{$script:Local=Get-ManagerProfile $script:ProfileFile}
        }
        Get-BootDesignState
        Set-TimerButtons
        Update-EditorStatus
    }
    if($publish -and ($script:ThemeIssue -or $script:ThemePending)){throw 'The boot design could not be verified. Check the EFI status.'}
    $script:Notification=if($publish){'Boot design synced  ·  EFI program unchanged'}else{'Boot design saved on this PC'}
    Update-EditorStatus
    if($script:Dirty){$script:Controls.Hint.Text='Design saved. Unsaved voltage edits are still in the editor.'}
}
function New-ProfileGraphics($NewProfile){
    Initialize-BootDesigner
    if(!$script:ThemeModel -or $script:ThemeIssue){throw 'Open Customize and save a valid theme first. '+$script:ThemeIssue}
    $json=Join-Path (Get-ThemeRoot) 'Current.json'
    if((Get-FileDigest $json) -ne $script:ThemeFileHash){throw 'Design changed outside the manager. Refresh before syncing.'}
    $script:Rendering=$true
    $win=$script:Wnd
    if($win){
        $win.Cursor='Wait'
        $script:Controls.EditorArea.IsEnabled=$false
        $script:Controls.Status.Text='Rendering boot artwork…'
        $script:Controls.Hint.Text='The design is being matched to the new profile.'
    }
    try{
        $task=[G615Studio.StudioEditor]::CompileAsync([G615Studio.Design]::FromJson($script:ThemeModel.Json()),$NewProfile.Values,$NewProfile.Timing,$null)
        while(!$task.IsCompleted){
            if($win){
                $win.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Background)
            }
            Start-Sleep -Milliseconds 35
        }
        $bytes=$task.GetAwaiter().GetResult()
        if(![G615Studio.Package]::Matches($bytes,$script:ThemeModel,$NewProfile.Values,$NewProfile.Timing)){throw 'Boot image failed validation.'}
        return ,$bytes
    }finally{
        $script:Rendering=$false
        if($win){$script:Controls.EditorArea.IsEnabled=$true;$win.Cursor='Arrow';Update-EditorStatus}
    }
}
