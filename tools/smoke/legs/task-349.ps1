# TASK-349's leg: Core's redesigned panel (Output Log, Modules split button, Links pulldown, About), driven through
# Revit's UI on one year.
# Run: pwsh tools\smoke\Invoke-RadKitSmoke.ps1 -LegFile tools\smoke\legs\task-349.ps1 -Year 2026 (two legs, a Revit session each)
# Each leg: Id, Title, and Run { param($Paths, $Configuration, $Result) }; see task-162.ps1.
# The user's config.huml is held (Save-SmokeHeld) and replaced by one whose only source is an empty folder, with no
# start-up check, so Update all checks nothing outside the machine and says everything is up to date.
# Ribbon items are found by automation id, which Revit builds from the tab, panel and item names
# (CustomCtrl_%CustomCtrl_%RAD·kit%Core%Modules…); a menu's items are in a Popup window of Revit's, under its main window
# in the UIA tree on Revit 2026.5 (TASK-373), at the top level before.
# Reload all's confirmation and Update all's answer are closed with WM_CLOSE, which cancels; nothing is reloaded or installed.

$null = . (Join-Path $PSScriptRoot 'task-346.ps1') # Wait-Smoke346Window, Invoke-Smoke346Button, RadKitSmoke346
$smoke349Panel = 'CustomCtrl_%CustomCtrl_%RAD·kit%Core%'

function Find-Smoke349ById($Root, [string]$Pattern) {
    @($Root.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition) |
            Where-Object { $_.Current.AutomationId -match $Pattern })
}

function Open-Smoke349Menu($Main, [int]$ProcessId, [string]$Toggle) {
    # Opens a split button's or pulldown's menu and returns its items' buttons, from Revit's Popup window. Only a menu's
    # first opening in a session can be driven: opened again, it shows its items as list items with no button inside, and
    # neither selecting one nor invoking the first opening's buttons runs it (Revit 2026). Each leg opens a menu once.
    $ae = [System.Windows.Automation.AutomationElement]
    $arrow = Find-Smoke349ById $Main ('^' + [regex]::Escape($smoke349Panel + $Toggle) + '$') | Select-Object -First 1
    if (-not $arrow) { throw "No '$Toggle' menu button." }
    $pattern = $arrow.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern)
    # The toggle can stay On after a menu item ran and its menu closed: then it is toggled Off first, and On again.
    $state = { $arrow.GetCurrentPropertyValue([System.Windows.Automation.TogglePattern]::ToggleStateProperty) }
    if ((& $state) -eq [System.Windows.Automation.ToggleState]::On) { $pattern.Toggle(); Start-Sleep -Seconds 1 }
    $pattern.Toggle(); Start-Sleep -Seconds 2
    $menu = $Toggle -replace '_FlyoutButtonShowFlyout$', ''
    $items = @()
    for ($try = 1; $try -le 5 -and $items.Count -eq 0; $try++) {
        $popups = @($ae::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children,
                [System.Windows.Automation.PropertyCondition]::new($ae::ProcessIdProperty, $ProcessId))) + @($Main.FindAll(
                [System.Windows.Automation.TreeScope]::Children, [System.Windows.Automation.Condition]::TrueCondition)) |
            Where-Object { $_.Current.ClassName -eq 'Popup' }
        $items = @($popups | ForEach-Object { Find-Smoke349ById $_ ('%Core%' + $menu + '%[A-Za-z]+$') } |
                Where-Object { $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Button -and -not $_.Current.IsOffscreen })
        if ($items.Count -eq 0) { Start-Sleep -Seconds 1 }
    }
    if ($items.Count -eq 0) {
        $all = @($popups | ForEach-Object { Find-Smoke349ById $_ ('%Core%' + $menu + '%') })
        throw ("The '$menu' menu did not open (toggle state $(& $state); $(@($popups).Count) popup(s); " +
            "$($all.Count) element(s): $(($all | ForEach-Object { "$($_.Current.ControlType.ProgrammaticName)/$($_.Current.Name)/offscreen=$($_.Current.IsOffscreen)" }) -join '; '))")
    }
    $items
}

function Invoke-Smoke349Async($Element) {
    if (-not $Element) { throw 'no element to invoke' }
    $smoke346Jobs.Add((Start-ThreadJob -ArgumentList $Element -ScriptBlock {
                param($b)
                if ($b.GetCurrentPropertyValue([System.Windows.Automation.AutomationElement]::IsInvokePatternAvailableProperty)) {
                    $b.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
                }
                else { throw 'not invokable' } }))
}

function Invoke-Smoke349Session($Paths, $Result, [scriptblock]$Steps) {
    # Holds config.huml for an empty path source and no start-up check, starts Revit on a scratch model, opens the RAD·kit
    # tab, runs $Steps with ($Session, $Main, $RevitPid, $Result), and checks Core added every button.
    Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
    $ae = [System.Windows.Automation.AutomationElement]
    $work = Join-Path $env:TEMP "radkit-smoke-349-$($Paths.Year)-$([DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds())"
    $config = Join-Path $env:APPDATA 'RadKit\Revit\config.huml'
    $session = $null; $held = $false
    try {
        New-Item -ItemType Directory $work | Out-Null
        $held = Save-SmokeHeld -Path $config
        [IO.File]::WriteAllText($config, @"
%HUML v0.2.0
modules-directory: "%APPDATA%\\RadKit\\Revit\\{year}\\Modules"
log-to-file: true
log-directory: "%APPDATA%\\RadKit\\Revit\\Logs"
check-for-updates: false
sources::
  - ::
    type: "path"
    location: "$($work.Replace('\', '\\'))"
    name: "Smoke 349 store"
"@)
        $session = Start-SmokeRevit -Paths $Paths
        Add-SmokeCheck -Result $Result -Name 'Revit got ready' -Passed ($session.State -eq 'Ready') -Seen $session.State
        if ($session.State -ne 'Ready') { return }
        $main = $ae::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children,
            [System.Windows.Automation.PropertyCondition]::new($ae::ProcessIdProperty, $session.Process.Id)) |
            Where-Object { $_.Current.Name -like 'Autodesk Revit*' } | Select-Object -First 1
        Invoke-Smoke346Button $main 'RAD·kit'; Start-Sleep -Seconds 2
        & $Steps $session $main ([uint32]$session.Process.Id) $Result
        $problems = @(Get-SmokeSessionLog $session) -match 'Core ribbon:'
        Add-SmokeCheck -Result $Result -Name 'every Core button was added' -Passed ($problems.Count -eq 0) -Seen "$($problems.Count) 'Core ribbon:' warning(s)"
    }
    finally {
        if ($session) { Stop-SmokeRevit -Session $session; Remove-Item -LiteralPath $session.Model -Force -ErrorAction SilentlyContinue }
        $smoke346Jobs | Remove-Job -Force -ErrorAction SilentlyContinue; $smoke346Jobs.Clear()
        if ($held) { [void](Restore-SmokeHeld) }
        Remove-SmokeItem $work
    }
}

function Test-Smoke349Face($Main, [uint32]$RevitPid, $Result, [string]$After) {
    # The Modules face, after a menu item ran: still Module Management (IsSynchronizedWithCurrentItem = false).
    # The face's automation id names the item it runs; a synchronised face takes the last item run's. Only a face that
    # runs Module Management is clicked: another could be Reload all.
    $face = Find-Smoke349ById $Main ('%Core%Modules%[A-Za-z]+_FlyoutButtonExecute$') | Select-Object -First 1
    $faceItem = if ($face) { [regex]::Match($face.Current.AutomationId, '%([A-Za-z]+)_FlyoutButtonExecute$').Groups[1].Value } else { '(none)' }
    $management = $null
    if ($faceItem -eq 'ModuleManagement') {
        Invoke-Smoke349Async $face
        try { $management = Wait-Smoke346Window $RevitPid 'Module Management' -Seconds 30 } catch { }
    }
    Add-SmokeCheck -Result $Result -Name "after $After, the face still opens Module Management" `
        -Passed ($null -ne $management) -Seen "face runs '$faceItem'; window: $([bool]$management)"
    if ($management) { [RadKitSmoke346]::Close($management); Start-Sleep -Seconds 3 }
}

@(
    @{
        Id    = '349-1'
        Title = "Core's panel is Output Log, Modules, Links and About; Modules' menu; Reload all asks first; then the face still opens Module Management"
        Run   = {
            param($Paths, $Configuration, $Result)
            Invoke-Smoke349Session $Paths $Result {
                param($Session, $Main, $RevitPid, $Result)
                $items = (Find-Smoke349ById $Main ('^' + [regex]::Escape($smoke349Panel) + '([A-Za-z]+)_RibbonItemControl$') |
                        ForEach-Object { $_.Current.Name -replace '\s+', ' ' }) -join ', '
                Add-SmokeCheck -Result $Result -Name "Core's panel is Output Log, Modules, Links, About" `
                    -Passed ($items -eq 'Output Log, Modules, Links, About') -Seen $items

                $menu = Open-Smoke349Menu $Main $Session.Process.Id 'Modules_FlyoutButtonShowFlyout'
                $names = ($menu | ForEach-Object { $_.Current.Name }) -join ', '
                Add-SmokeCheck -Result $Result -Name "Modules' menu is Modules, Reload all, Update all…" `
                    -Passed ($names -eq 'Modules, Reload all, Update all…') -Seen $names

                # Reload all asks first; WM_CLOSE cancels, so nothing reloads.
                $before = @(Get-SmokeSessionLog $Session).Count
                Invoke-Smoke349Async ($menu | Where-Object { $_.Current.Name -eq 'Reload all' } | Select-Object -First 1)
                $confirm = $null
                try { $confirm = Wait-Smoke346Window $RevitPid 'Reload Modules' -Seconds 30 } catch { }
                Add-SmokeCheck -Result $Result -Name 'Reload all asks before it reloads' -Passed ($null -ne $confirm) -Seen "confirmation: $([bool]$confirm)"
                if ($confirm) { [RadKitSmoke346]::Close($confirm); Start-Sleep -Seconds 3 }
                $reloaded = @(Get-SmokeSessionLog $Session | Select-Object -Skip $before) -match 'unloaded'
                Add-SmokeCheck -Result $Result -Name 'cancelling it reloads nothing' -Passed ($reloaded.Count -eq 0) -Seen "$($reloaded.Count) unload line(s)"

                Test-Smoke349Face $Main $RevitPid $Result 'Reload all'
            }
        }
    }
    @{
        Id    = '349-2'
        Title = 'Update all answers from the sources, then the Modules face still opens Module Management; Links lists its seven items, and Help opens'
        Run   = {
            param($Paths, $Configuration, $Result)
            Invoke-Smoke349Session $Paths $Result {
                param($Session, $Main, $RevitPid, $Result)
                # The empty source has nothing: Update all says so.
                $menu = Open-Smoke349Menu $Main $Session.Process.Id 'Modules_FlyoutButtonShowFlyout'
                Invoke-Smoke349Async ($menu | Where-Object { $_.Current.Name -eq 'Update all…' } | Select-Object -First 1)
                $answer = $null
                try { $answer = Wait-Smoke346Window $RevitPid 'Update Modules' -Seconds 60; Start-Sleep -Seconds 2 } catch { }
                $said = if ($answer) { Get-Smoke346Text $answer } else { '' }
                Add-SmokeCheck -Result $Result -Name 'Update all checks the sources and says everything is up to date' `
                    -Passed ($said -match 'up to date') -Seen "'$said'"
                if ($answer -and -not [RadKitSmoke346]::ClickButton($answer, 'Close')) { [RadKitSmoke346]::Close($answer) }
                Start-Sleep -Seconds 3

                Test-Smoke349Face $Main $RevitPid $Result 'Update all'

                # Links lists its items, and one runs: the Help documentation opens in the default browser (a tab is left open).
                $links = Open-Smoke349Menu $Main $Session.Process.Id 'Links'
                $names = ($links | ForEach-Object { $_.Current.Name }) -join ', '
                $expected = 'RAD·kit Repo, RAD·kit Help Documentation, RAD·kit Developer Documentation, Report Bugs, Open Modules Folder, Open Logs Folder, About HUML'
                Add-SmokeCheck -Result $Result -Name 'Links lists the repo, the documentation, bug reports, the folders and HUML' `
                    -Passed ($names -eq $expected) -Seen $names
                $before = @(Get-SmokeSessionLog $Session).Count
                Invoke-Smoke349Async ($links | Where-Object { $_.Current.Name -eq 'RAD·kit Help Documentation' } | Select-Object -First 1)
                $deadline = (Get-Date).AddSeconds(20)
                do { Start-Sleep -Seconds 1; $opened = @(Get-SmokeSessionLog $Session | Select-Object -Skip $before) -match 'Links: opened' }
                until ($opened.Count -gt 0 -or (Get-Date) -gt $deadline)
                $failure = [RadKitSmoke346]::FindAll($RevitPid, 'External Command Failure', $false)
                foreach ($h in $failure) { [RadKitSmoke346]::Close($h) }
                Add-SmokeCheck -Result $Result -Name 'Links › RAD·kit Help Documentation runs and opens the Help section' `
                    -Passed ($opened.Count -gt 0 -and "$opened" -match 'radkit-revit/help/' -and @($failure).Count -eq 0) `
                    -Seen "$(($opened | ForEach-Object { $_.Trim() }) -join ' ') (failure dialogs: $(@($failure).Count))"
            }
        }
    }
)
