#Requires -Version 7.0
[CmdletBinding()]
param([switch]$LocalOnly,[switch]$LoadFunctions,[switch]$UseInstalled)
$ErrorActionPreference='Stop'
$script:HomeDir=$PSScriptRoot
if($UseInstalled -and $LocalOnly){throw 'Choose one mode.'}
$script:PreviewOnly=!$UseInstalled
$LocalOnly=$script:PreviewOnly
. "$PSScriptRoot\Manager\Portable.ps1"
$script:ProfileFile=Join-Path $script:HomeDir 'uv.cfg'
. "$PSScriptRoot\Manager\Profile.ps1"
. "$PSScriptRoot\Manager\Design.ps1"
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$script:BootTime=(Get-CimInstance Win32_OperatingSystem).LastBootUpTime
$script:Accent='#64E8C8';$script:Warm='#FFC277';$script:Quiet='#A6BBD0'
$script:Controls=@{}
$script:Local=$null;$script:Live=$null;$script:Receipt=$null
$script:Problem='';$script:LogNote='';$script:LiveHash='';$script:MasterHash=''
$script:Busy=$true;$script:Dirty=$false;$script:OverrideClose=$false
$script:Pending='';$script:NewBuild=$null;$script:Notification=''
$script:Wnd=$null;$script:Timing='Standard'
function Get-EditorValue([int]$i){
    $v=$script:Controls["Edit$i"].Text.Trim().Replace('−','-')
    if($v -cnotmatch '^-?[0-9]{1,3}$'){return $null}
    $num=[int]$v
    if($num -gt 0 -or $num -lt -255){return $null}
    return $num
}
function Get-EditorDraft{
    $arr=[int[]]::new(14)
    for($i=0;$i -lt 14;$i++){
        $n=Get-EditorValue $i
        if($null -eq $n){throw "Enter a whole offset from -255 to 0 mV for $($script:Labels[$i])."}
        $arr[$i]=$n
    }
    return [pscustomobject]@{Values=$arr;Timing=$script:Timing}
}
function Update-EditorStatus{
    $u=$script:Controls
    if($script:Busy -or !$script:Local){return}
    $invalid=0;$diff=0;$efiDiff=0
    for($i=0;$i -lt 14;$i++){
        $num=Get-EditorValue $i
        $valid=$null -ne $num
        $edited=$num -ne $script:Local.Values[$i]
        if(!$valid){$invalid++}
        if($edited){$diff++}
        if($script:Live -and $num -ne $script:Live.Values[$i]){$efiDiff++}
        $u["Field$i"].BorderBrush=if(!$valid){'#FF7381'}elseif($u["Edit$i"].IsKeyboardFocusWithin){'#55DCFF'}elseif($edited){$script:Warm}else{'#304157'}
        $u["Label$i"].Foreground=if(!$valid){'#FF8592'}elseif($edited){$script:Warm}else{'#DFEAF7'}
        $u["Live$i"].Foreground=if($valid -and $script:Live -and $num -ne $script:Live.Values[$i]){$script:Warm}else{'#ABBED4'}
        $u["Down$i"].IsEnabled=$valid -and $num -gt -255
        $u["Up$i"].IsEnabled=$valid -and $num -lt 0
    }
    $timerChanged=Test-DesignDurationEdit
    if($script:Timing -ne $script:Local.Timing -or $timerChanged){$diff++}
    if($script:Live -and ($script:Timing -ne $script:Live.Timing -or $timerChanged)){$efiDiff++}
    $script:Dirty=($diff -gt 0)
    $u.TimeDetail.Text=switch($script:Timing){
      'Instant' {'No added delay'}
      'Extended' {'4 seconds'}
      default {'1.65 seconds'}
    }
    $u.Save.IsEnabled=$script:Dirty -and !$invalid
    $u.Sync.IsEnabled=$null -ne $script:Live -and !$invalid -and !$script:ThemeIssue -and $script:LiveHash -eq $script:MasterHash -and ($efiDiff -or $script:Dirty -or $script:ThemePending -or $script:Live.Hash -ne $script:Local.Hash)
    $u.Reset.IsEnabled=$script:Dirty
    $u.Export.IsEnabled=!$invalid
    $u.Rebuild.IsEnabled=!!$script:Live -and !$script:Dirty
    $u.Notepad.IsEnabled=!$script:Dirty
    $u.SyncBadge.Background='#30271D';$u.SyncText.Foreground=$script:Warm
    if(!$script:Live){$u.SyncText.Text='PC only'}
    elseif($script:MasterHash -ne $script:LiveHash){$u.SyncText.Text='EFI build differs'}
    elseif($script:Local.Hash -ne $script:Live.Hash){$u.SyncText.Text='PC and EFI differ'}
    else{$u.SyncText.Text='PC + EFI in sync';$u.SyncText.Foreground=$script:Accent;$u.SyncBadge.Background='#12302F'}
    $u.Status.Foreground='#EBF4FF'
    $u.Hint.Text='Changes take effect on the next boot through Undervolt.'
    if($invalid){
        $u.Status.Foreground='#FF8592';$u.Status.Text='Check the red fields'
        $u.Hint.Text='Use a whole number between −255 and 0. Positive values are not allowed.'
    }elseif($script:Dirty){
        $u.Status.Foreground=$script:Warm
        $u.Status.Text=if($diff -eq 1){'1 unsaved change'}else{"$diff unsaved changes"}
        $u.Hint.Text='Save locally keeps the current boot profile. Sync updates both copies after review.'
    }elseif(!$script:Live){
        $u.Status.Text='Editing the local profile'
        $u.Hint.Text=$script:Problem
    }elseif($script:Local.Hash -ne $script:Live.Hash){
        $u.Status.Text='Saved on this PC only'
        $u.Hint.Text='Sync to EFI to use this profile at boot.'
    }elseif($script:LiveHash -ne $script:MasterHash){
        $u.Status.Text='Boot program versions differ';$u.Hint.Text='Use Tools to rebuild and confirm the upgrade before syncing.'
    }else{
        $u.Status.Text='Profile ready for the next boot'
        $u.Hint.Text='EFI shows saved offsets. Last boot shows CPU replies before Windows started.'
    }
    Update-DesignNote
    if(!$invalid -and !$script:Dirty -and $script:Notification){$u.Status.Text=$script:Notification}
    if(!$invalid -and !$script:Dirty -and $script:Live -and $script:ThemePending){
        $u.Status.Text='Local design pending'
        $u.Hint.Text='Select Sync to EFI, or open Customize to preview and apply your design.'
        $u.SyncText.Text='Theme pending'
        $u.SyncBadge.Background='#30271D';$u.SyncText.Foreground=$script:Warm
    }
}
function Update-EditorField([int]$Index,[int]$Number,[bool]$FromText=$false){
    if($script:Busy){return}
    $u=$script:Controls;$script:Busy=$true;$script:Notification=''
    try{
        $n=[math]::Min(0,[math]::Max(-255,$Number))
        $linked=if($Index -lt 8 -and $u.LinkP.IsChecked){0..7}
                elseif($Index -ge 8 -and $Index -lt 12 -and $u.LinkE.IsChecked){8..11}
                elseif($Index -gt 11 -and $u.LinkCache.IsChecked){12..13}
                else{$Index}
        foreach($k in $linked){
            if($k -ne $Index -or !$FromText){$u["Edit$k"].Text=[string]$n}
            $u["Slide$k"].Value=[double]$n
        }
    }finally{$script:Busy=$false}
    Update-EditorStatus
}
function Set-EditorDraft($Snapshot){
    $u=$script:Controls;$script:Busy=$true;$script:Notification=''
    try{
        foreach($n in 'P','E','Cache'){$u["Link$n"].IsChecked=$false}
        for($i=0;$i -lt 14;$i++){
           $v=$Snapshot.Values[$i]
           $u["Edit$i"].Text=[string]$v
           $u["Slide$i"].Value=[double]$v
        }
        $script:Timing=$Snapshot.Timing
        Restore-DesignDuration
        Set-TimerButtons
    }finally{$script:Busy=$false}
    Update-EditorStatus
}
function Show-EditorSnapshot{
    Get-BootDesignState
    $u=$script:Controls;$r=$script:Receipt
    $u.LoadEFI.IsEnabled=!!$script:Live
    $u.Previous.IsEnabled=Test-Path -LiteralPath (Join-Path $script:HomeDir 'Recovery\Previous-EFI.cfg')
    $u.PreviousPC.IsEnabled=Test-Path -LiteralPath (Join-Path $script:HomeDir 'Recovery\Previous-PC.cfg')
    $u.ReceiptTitle.Foreground=if($r -and $r.Verified -and $r.Fresh){$script:Accent}else{$script:Quiet}
    $u.ReceiptTitle.Text=if(!$r){'No boot report'}elseif(!$r.Verified){'Check boot report'}elseif(!$r.Fresh){'Earlier run  ·  14 / 14'}else{'✓   14 / 14 verified'}
    $u.ReceiptTime.Text=if($r){'v'+$r.Version+'   '+$r.Stamp.ToString('dd MMM, HH:mm:ss',[cultureinfo]::InvariantCulture)}else{'View status'}
    for($i=0;$i -lt 14;$i++){
        $key=$script:TargetKeys[$i]
        $u["Live$i"].Text=if($script:Live){[string]$script:Live.Values[$i]}else{'—'}
        $last=$u["Last$i"]
        $last.Text=if($r -and $r.Verified){$r.Reply[$key].ToString('F3',[cultureinfo]::InvariantCulture)}else{'—'}
        $last.Foreground=if(!$r -or !$r.Verified -or !$r.Fresh){$script:Quiet}elseif($script:Live -and $r.Requested[$key] -ne $script:Live.Values[$i]){$script:Warm}else{$script:Accent}
        $last.ToolTip=if($r -and $r.Verified){"CPU readback at $($r.Stamp). Requested $($r.Requested[$key]) mV."}else{'No verified boot sample'}
    }
    Set-EditorDraft $script:Local
}
function Close-G615Overlay {
    $u=$script:Controls
    $u.Layer.Visibility='Collapsed'
    $u.EditorArea.IsEnabled=$true
    $script:Pending=''
}
function Show-G615Message([string]$Title,[string]$Body,[string]$Info,[string]$Action='',[string]$Button='Close'){
    $u=$script:Controls
    $u.EditorArea.IsEnabled=$false;$u.MenuBox.Visibility='Collapsed'
    $u.DialogTitle.Text=$Title;$u.DialogBody.Text=$Body;$u.DialogText.Text=$Info
    $u.Cancel.Visibility=if($Action){'Visible'}else{'Collapsed'}
    $u.Confirm.Content=$Button
    $script:Pending=$Action
    $u.Dialog.Visibility='Visible';$u.Layer.Visibility='Visible'
    $u.DialogScroll.ScrollToTop()
    if($Action){[void]$u.Cancel.Focus()}else{[void]$u.Confirm.Focus()}
}
function Show-G615Menu([string]$Which){
    $u=$script:Controls
    $u.EditorArea.IsEnabled=$false
    $u.MenuBox.Visibility='Visible';$u.Dialog.Visibility='Collapsed'
    $u.ProfileMenu.Visibility=if($Which -eq 'Profiles'){'Visible'}else{'Collapsed'}
    $u.ToolMenu.Visibility=if($Which -eq 'Tools'){'Visible'}else{'Collapsed'}
    $u.MenuBox.Margin=if($Which -eq 'Profiles'){'0,60,197,0'}else{'0,60,104,0'}
    $u.Layer.Visibility='Visible'
    if($Which -eq 'Profiles'){[void]$u.Import.Focus()}else{[void]$u.ViewReport.Focus()}
}
function Show-G615Failure([string]$Reason){
    Show-G615Message 'Could not finish' 'Review the details below. Refresh to check the saved copies.' $Reason
}
function Show-G615Log {
    $r=$script:Receipt
    if(!$r){
        $why=if($script:LogNote){$script:LogNote}elseif($script:Problem){$script:Problem}else{'No G615UV receipt was found on this system partition.'}
        Show-G615Message 'Boot report' 'No verified readback is available.' $why
        return
    }
    $source=if($r.Fresh){'This boot'}else{'An earlier boot'}
    $text=$r.Text -replace '(\r?\n) +$', '$1'
    Show-G615Message 'CPU readback' "$source  ·  $($r.Stamp.ToString('yyyy-MM-dd HH:mm:ss'))  ·  G615UV v$($r.Version). Values reflect the firmware handoff." $text
}
function Show-G615Details{
    $u=$script:Controls
    $sync=if($script:Live){$script:Live.Hash}else{'Unavailable'}
    $info=@("PC   $script:ProfileFile","EFI  \EFI\G615UV\uv.cfg",'','Profile SHA-256',('PC   '+$script:Local.Hash),('EFI  '+$sync),'','Program SHA-256',('PC   '+$script:MasterHash),('EFI  '+$script:LiveHash),'',('Boot design  ·  '+$script:ThemeSummary),('EFI  '+$script:SkinHash),'',$script:Problem,$script:ThemeIssue)
    Show-G615Message 'Installation status' $u.SyncText.Text ($info -join [Environment]::NewLine)
}
function Show-G615Review{
    $draft=Get-EditorDraft
    if(!$script:Live){throw 'Reopen the manager as administrator for EFI access.'}
    $diff=@(Get-ProfileChanges $script:Live $draft)
    $pc=@(Get-ProfileChanges $script:Local $draft)
    $lines=[Collections.Generic.List[string]]::new()
    $timerChanged=Test-DesignDurationEdit
    if($timerChanged -or $script:ThemePending){
        $ms=$script:ThemeModel.Timing([G615Studio.Package]::Speed($draft.Timing))
        $durationLabel=$script:ThemeModel.DisplayMode($draft.Timing).Replace('Plus','+')
        $diff=@($diff|Where-Object {$_ -notmatch '^Boot display'})+@(('Boot display   {0}   ·   {1:0.##} s' -f $durationLabel,($ms/1000.0)))
    }
    if(!$diff.Count){$lines.Add('EFI offsets and timing already match the editor.')}
    else{$lines.Add('ACTIVE EFI   ->   NEXT BOOT');$lines.Add('');foreach($item in $diff){$lines.Add($item)}}
    $localCount=$pc.Count
    if($timerChanged -and $script:Timing -eq $script:Local.Timing){$localCount++}
    if($localCount){$lines.Add('');$lines.Add("Local changes to save   $localCount")}
    $lines.Add('');$lines.Add('Boot artwork will be matched to this profile. The EFI program stays unchanged.')
    Show-G615Message 'Review next boot' 'This saves the draft to your PC and EFI partition. An unstable offset can prevent startup. Use Windows Boot Manager to skip the profile.' ($lines -join [Environment]::NewLine) 'Write' 'Save and sync'
}
function Select-ManagerPreset([bool]$SaveAs){
    $path=Join-Path $script:HomeDir 'Profiles'
    if(![IO.Directory]::Exists($path)){[void][IO.Directory]::CreateDirectory($path)}
    if($SaveAs){
        $dialog=[Microsoft.Win32.SaveFileDialog]::new()
        $dialog.Title='Save an offset preset'
        $dialog.FileName='Profile '+(Get-Date -Format 'yyyy-MM-dd HHmm')
        $dialog.OverwritePrompt=$true
    }else{
        $dialog=[Microsoft.Win32.OpenFileDialog]::new()
        $dialog.Title='Open an offset preset'
        $dialog.CheckFileExists=$true
    }
    $dialog.Filter='G615UV profile (*.cfg)|*.cfg'
    $dialog.DefaultExt='.cfg';$dialog.InitialDirectory=$path
    if($dialog.ShowDialog($script:Wnd) -ne $true){return}
    $target=$dialog.FileName
    if([IO.Path]::GetExtension($target) -ine '.cfg'){throw 'Please select a .cfg file.'}
    if($SaveAs){
        if([IO.Path]::GetDirectoryName($target) -ine $path){throw 'Save presets in the Profiles folder to protect your active copies.'}
        $draft=Get-EditorDraft
        Save-ManagerFile $target (ConvertTo-ManagerBytes $draft.Values $draft.Timing) (Get-FileDigest $target)
        Show-G615Message 'Preset saved' 'The PC and EFI settings are unchanged.' $target
    }else{
        Set-EditorDraft (Get-ManagerProfile $target)
    }
}
function Invoke-ManagerAction([string]$Action){
    $u=$script:Controls
    try{
        if($Action -eq 'Confirm'){$Action=$script:Pending}
        Close-G615Overlay
        switch($Action){
            'Customize' {Show-BootDesigner}
            'Profiles' {Show-G615Menu 'Profiles'}
            'Tools' {Show-G615Menu 'Tools'}
            'Exit' {$script:Wnd.Close()}
            'Minimize' {$script:Wnd.WindowState='Minimized'}
            'Drop' {$script:OverrideClose=$true;$script:Wnd.Close()}
            'Refresh' {
                if($script:Dirty){Show-G615Message 'Reload saved settings?' 'Refreshing discards the current edits.' 'Both saved profiles will remain unchanged.' 'Reload' 'Reload'}
                else{Invoke-ManagerAction 'Reload'}
            }
            'Reload' {Get-ManagerSnapshot;Show-EditorSnapshot}
            'Reset' {Set-EditorDraft $script:Local}
            'Save' {
                Save-ManagerProfile (Get-EditorDraft) $false
                Get-ManagerSnapshot;Show-EditorSnapshot
                $script:Notification='Saved on this PC';Update-EditorStatus
            }
            'Sync' {Show-G615Review}
            'Write' {
                Save-ManagerProfile (Get-EditorDraft) $true
                Get-ManagerSnapshot;Show-EditorSnapshot
                if(!$script:Live -or $script:Local.Hash -ne $script:Live.Hash -or $script:ThemePending -or $script:ThemeIssue){throw 'Could not verify both copies and the boot design. Check installation status.'}
                $script:Notification='Saved and verified on PC and EFI';Update-EditorStatus
            }
            'BootLog' {Show-G615Log}
            'ViewReport' {Show-G615Log}
            'Details' {Show-G615Details}
            'LoadEFI' {Set-EditorDraft $script:Live}
            'Previous' {Set-EditorDraft (Get-ManagerProfile (Join-Path $script:HomeDir 'Recovery\Previous-EFI.cfg'))}
            'PreviousPC' {Set-EditorDraft (Get-ManagerProfile (Join-Path $script:HomeDir 'Recovery\Previous-PC.cfg'))}
            'Zero' {Set-EditorDraft ([pscustomobject]@{Values=[int[]]::new(14);Timing=$script:Timing})}
            'Import' {Select-ManagerPreset $false}
            'Export' {Select-ManagerPreset $true}
            'Folder' {Start-Process -FilePath "$env:WINDIR\explorer.exe" -ArgumentList @($script:HomeDir)}
            'Notepad' {
                Start-Process -FilePath "$env:WINDIR\System32\notepad.exe" -ArgumentList @($script:ProfileFile)
                $u.Hint.Text='After saving in Notepad, return here and refresh with F5.'
            }
            'Rebuild' {
                Show-G615Message 'Build from local source?' 'For program changes only. This does not update the boot program yet.' 'Build a new x64 UEFI application using the local Zig and EDK II toolchain. If its hash changes, the new file may need separate Secure Boot authorization. Your profile is preserved.' 'Build' 'Build image'
            }
            'Build' {
                $script:Wnd.Cursor='Wait'
                try{
                    $script:NewBuild=& (Join-Path $script:HomeDir 'src\Build.ps1')
                }finally{$script:Wnd.Cursor='Arrow'}
                if($script:NewBuild.Hash -eq $script:MasterHash -and $script:LiveHash -eq $script:MasterHash){
                    Show-G615Message 'No change to the program' 'The build matches the installed image. No EFI files were replaced.' $script:NewBuild.Hash
                }else{
                    $content=@('INSTALLED SHA-256',$script:LiveHash,'','NEW SHA-256',$script:NewBuild.Hash,'',$script:NewBuild.Path)
                    Show-G615Message 'Install the rebuilt program?' 'Only install a reviewed build. This changes the EFI executable and may require Secure Boot authorization. Your profile is untouched.' ($content -join [Environment]::NewLine) 'Install' 'Install build'
                }
            }
            'Install' {
                Publish-Rebuild $script:NewBuild
                Get-ManagerSnapshot;Show-EditorSnapshot
                if ($script:MasterHash -ne $script:NewBuild.Hash -or $script:MasterHash -ne $script:LiveHash){throw 'Post-install verification failed. Check the installation status.'}
                Show-G615Message 'New build verified' 'Both program copies match. Keep this SHA-256 for your records.' $script:MasterHash
            }
        }
    }catch{Show-G615Failure $_.Exception.Message}
}
function New-ManagerWindow{
    $xaml=[IO.File]::ReadAllText((Join-Path $script:HomeDir 'Manager\Interface.xaml'))
    $w=[Windows.Markup.XamlReader]::Parse($xaml)
    $script:Wnd=$w
    $ratio=[Math]::Min(1.0,[Math]::Min(([Windows.SystemParameters]::WorkArea.Width-16)/1140.0,([Windows.SystemParameters]::WorkArea.Height-16)/806.0))
    $w.Width=[Math]::Round(1140*$ratio)
    $w.Height=[Math]::Round(806*$ratio)
    $script:Controls=@{}
    foreach($m in [regex]::Matches($xaml,'x:Name="(\w+)"')){
        $name=$m.Groups[1].Value
        $element=$w.FindName($name)
        if($null -ne $element){$script:Controls[$name]=$element}
    }
    $u=$script:Controls
    $u.TitleBar.Add_MouseLeftButtonDown({param($from,$ev)
        if($ev.ChangedButton -eq 'Left' -and $ev.ButtonState -eq 'Pressed'){try{$script:Wnd.DragMove()}catch{}}
    })
    foreach($control in $u.Values){
        if($control -is [Windows.Controls.Button] -and $control.Name -notmatch '^(Down|Up)\d+$'){
           $control.Add_Click({param($b,$ev) Invoke-ManagerAction $b.Name})
        }
    }
    $u.Shade.Add_MouseLeftButtonDown({Close-G615Overlay})
    $w.Add_Closing({param($window,$eventArgs)
        if($script:Rendering){$eventArgs.Cancel=$true;return}
        if($script:Dirty -and !$script:OverrideClose){
            $eventArgs.Cancel=$true
            Show-G615Message 'Discard unsaved edits?' 'The editor has unsaved changes.' 'Your saved profiles will not be changed.' 'Drop' 'Discard and exit'
        }
    })
    $w.Add_PreviewKeyDown({param($window,$e)
        if($script:Rendering){$e.Handled=$true;return}
        $ui=$script:Controls
        if($ui.Layer.Visibility -eq 'Visible'){
            if($e.Key -eq 'Escape'){Close-G615Overlay;$e.Handled=$true}
            return
        }
        $ctrl=([Windows.Input.Keyboard]::Modifiers -band [Windows.Input.ModifierKeys]::Control) -ne 0
        if($e.Key -eq 'F5'){$e.Handled=$true;Invoke-ManagerAction 'Refresh'}
        elseif($ctrl -and $e.Key -eq 'S' -and $ui.Save.IsEnabled){$e.Handled=$true;Invoke-ManagerAction 'Save'}
        elseif($ctrl -and $e.Key -eq 'Return' -and $ui.Sync.IsEnabled){$e.Handled=$true;Invoke-ManagerAction 'Sync'}
    })
    foreach($timing in @('Instant','Standard','Extended','ExtendedPlus','ExtendedPlusPlus')){
        $u[$timing].Add_Checked({param($rb,$ev)
            if($script:Busy){return}
            if($script:ThemeModel){
                $script:Timing=$script:ThemeModel.ChooseDuration($rb.Name)
            }elseif($rb.Name -in $script:TimingChoices){
                $script:Timing=$rb.Name
            }else{
                Set-TimerButtons
                Show-G615Failure 'The boot designer must load before using the longer timings.'
                return
            }
            $script:Notification=''
            Update-EditorStatus
        })
    }
    for($i=0;$i -lt 14;$i++){
        $u["Slide$i"].Add_ValueChanged({param($slider,$ev)
            if(!$script:Busy){Update-EditorField ([int]$slider.Tag) ([int][math]::Round($slider.Value))}
        })
        $u["Edit$i"].Add_TextChanged({param($box,$ev)
            if($script:Busy){return}
            $ix=[int]$box.Tag
            $value=Get-EditorValue $ix
            if($null -eq $value){Update-EditorStatus}
            else{Update-EditorField $ix $value $true}
        })
        $u["Edit$i"].Add_GotKeyboardFocus({param($box,$ev)
            $box.SelectAll()
            if(!$script:Busy){Update-EditorStatus}
        })
        $u["Edit$i"].Add_PreviewMouseLeftButtonDown({param($box,$ev)
            if(!$box.IsKeyboardFocusWithin){$ev.Handled=$true;[void]$box.Focus();$box.SelectAll()}
        })
        $u["Edit$i"].Add_LostKeyboardFocus({param($box,$ev)
            if($script:Busy){return}
            $num=Get-EditorValue ([int]$box.Tag)
            if($null -ne $num -and $box.Text -cne [string]$num){
                $script:Busy=$true
                try{$box.Text=[string]$num}finally{$script:Busy=$false}
            }
            Update-EditorStatus
        })
        $u["Edit$i"].Add_PreviewKeyDown({param($box,$ev)
            if($ev.Key -notin 'Up','Down'){return}
            $num=Get-EditorValue ([int]$box.Tag)
            if($null -eq $num){return}
            $ev.Handled=$true
            $step=if([Windows.Input.Keyboard]::Modifiers -band [Windows.Input.ModifierKeys]::Shift){5}else{1}
            if($ev.Key -eq 'Down'){$step=-$step}
            Update-EditorField ([int]$box.Tag) ($num+$step)
            $box.SelectAll()
        })
        foreach($k in 'Up','Down'){
            $u["$k$i"].Add_Click({param($button,$ev)
                $idx=[int]$button.Tag
                $num=Get-EditorValue $idx
                if($null -eq $num){return}
                $delta=if([Windows.Input.Keyboard]::Modifiers -band [Windows.Input.ModifierKeys]::Shift){5}else{1}
                if($button.Name.StartsWith('Down')){$delta=-$delta}
                Update-EditorField $idx ($num+$delta)
            })
        }
    }
    return $w
}
if($LoadFunctions){return}
try{
    Initialize-LocalStudio $script:HomeDir
    if(!$LocalOnly -and !(Test-ManagerAdmin)){
        $pw=Join-Path $PSHOME 'pwsh.exe'
        try{
            Start-Process -FilePath $pw -WindowStyle Hidden -Verb RunAs -ArgumentList @('-NoProfile','-STA','-File',('"'+$PSCommandPath+'"'),'-UseInstalled') -ErrorAction Stop
            return
        }catch{$LocalOnly=$true;$script:PreviewOnly=$true}
    }
    $window=New-ManagerWindow
    if($LocalOnly){
        $script:Local=Get-ManagerProfile $script:ProfileFile
        $script:MasterHash=Get-FileDigest "$script:HomeDir\uv.efi"
        $script:Problem='Local preview. Changes stay on this PC.'
    }else{Get-ManagerSnapshot}
    Show-EditorSnapshot
    [void]$window.ShowDialog()
}catch{
    [void][Windows.MessageBox]::Show(($_.Exception.Message+[Environment]::NewLine+'Local profile: '+$script:ProfileFile),'G615UV Manager','OK','Error')
}
