# TASK-346's leg: Module Management's Update all and Reload all, driven through Revit's UI on one year.
# Run: pwsh tools\smoke\Invoke-RadKitSmoke.ps1 -LegFile tools\smoke\legs\task-346.ps1 -Year 2026
# Each leg: Id, Title, and Run { param($Paths, $Configuration, $Result) }; see task-162.ps1.
# The user's config.huml is held for the leg (Save-SmokeHeld) and replaced by one whose only source is an empty folder
# of the leg's own, with no start-up check. With the folder empty, Update all says everything is up to date and opens no
# Updates window. A Beta zip one patch above the installed Beta then goes into the folder: Update all opens the Updates
# window with Beta ticked, and the leg cancels it, so nothing is installed. Reload all asks first (its Reload Modules link
# is clicked), unloads every module and loads them again (the log's 'unloaded' and 'Module loaded:' lines); Module Management stays open and lists the modules again.
# While each dialog is up, the top bar is greyed out, and it is enabled again once it closes (TASK-368).
# Windows are closed with a Win32 WM_CLOSE, not through UI Automation, as task-312.ps1 does.

if (-not ('RadKitSmoke346' -as [type])) {
    Add-Type -TypeDefinition @'
using System; using System.Text; using System.Runtime.InteropServices;
public static class RadKitSmoke346 {
  delegate bool Callback(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumWindows(Callback cb, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr p, Callback cb, IntPtr l);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  public static string Text(IntPtr h) { var s = new StringBuilder(512); GetWindowText(h, s, 512); return s.ToString(); }
  // The visible top-level windows of a process whose title contains titlePart (exact: equals it).
  public static IntPtr[] FindAll(uint pid, string titlePart, bool exact) {
    var found = new System.Collections.Generic.List<IntPtr>();
    EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p);
      var t = Text(h);
      if (p == pid && IsWindowVisible(h) && (exact ? t == titlePart : t.Contains(titlePart))) found.Add(h); return true; }, IntPtr.Zero);
    return found.ToArray(); }
  public static void Close(IntPtr h) { PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero); }
  public static bool ClickButton(IntPtr h, string caption) {
    bool ok = false;
    EnumChildWindows(h, (c, l) => { if (Text(c).Replace("&", "").StartsWith(caption)) { PostMessage(c, 0x00F5, IntPtr.Zero, IntPtr.Zero); ok = true; return false; } return true; }, IntPtr.Zero);
    return ok; }
}
'@
}

$smoke346Jobs = [System.Collections.Generic.List[object]]::new() # the leg's own thread jobs, removed at its end
$smoke346Repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path # dot-sourced: the Run block sees it

function Wait-Smoke346Window([uint32]$ProcessId, [string]$Title, [switch]$Exact, [int]$Seconds = 60, [IntPtr[]]$Except = @()) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) {
        $h = [RadKitSmoke346]::FindAll($ProcessId, $Title, $Exact.IsPresent) | Where-Object { $_ -notin $Except } | Select-Object -First 1
        if ($h) { return $h }
        Start-Sleep -Milliseconds 300
    }
    throw "No window titled '$Title' within $Seconds s."
}

function Get-Smoke346Elements($Window, $Type) {
    $ae = [System.Windows.Automation.AutomationElement]
    @($ae::FromHandle($Window).FindAll([System.Windows.Automation.TreeScope]::Descendants,
            [System.Windows.Automation.PropertyCondition]::new($ae::ControlTypeProperty, $Type)))
}

function Get-Smoke346Text($Window) {
    (Get-Smoke346Elements $Window ([System.Windows.Automation.ControlType]::Text) | ForEach-Object { $_.Current.Name } |
        Where-Object { $_ }) -join ' | '
}

function Invoke-Smoke346Button($Root, [string]$Name, [switch]$Async) {
    # Async: a button that opens a modal window does not return from Invoke until the window closes.
    $ae = [System.Windows.Automation.AutomationElement]
    $button = $Root.FindAll([System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.PropertyCondition]::new($ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)) |
        Where-Object { ($_.Current.Name -replace '\s+', ' ') -like $Name -and $_.GetCurrentPropertyValue($ae::IsInvokePatternAvailableProperty) } |
        Select-Object -First 1 # a split button's arrow shares its face's name (TASK-349); only the face can be invoked
    if (-not $button) { throw "No '$Name' button." }
    if ($Async) {
        $smoke346Jobs.Add((Start-ThreadJob -ArgumentList $button -ScriptBlock {
                    param($b) $b.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke() }))
    }
    else { $button.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke() }
}

function Get-Smoke346Enabled($Root) {
    # TASK-368: whether the top bar's Sort by name and Reload all can be clicked, as 'Sort by name=True, Reload all=True'.
    $ae = [System.Windows.Automation.AutomationElement]
    $buttons = @($Root.FindAll([System.Windows.Automation.TreeScope]::Descendants,
            [System.Windows.Automation.PropertyCondition]::new($ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)))
    @('Sort by name', 'Reload all' | ForEach-Object {
            $name = $_
            $b = $buttons | Where-Object { ($_.Current.Name -replace '\s+', ' ') -eq $name } | Select-Object -First 1
            "$name=$(if ($b) { $b.Current.IsEnabled } else { 'missing' })"
        }) -join ', '
}

@(
    @{
        Id    = '346-1'
        Title = "Module Management's Update all says when nothing is offered, opens Update Modules with every offer ticked, and Reload all reloads every module"
        Run   = {
            param($Paths, $Configuration, $Result)
            Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
            $ae = [System.Windows.Automation.AutomationElement]
            $repo = $smoke346Repo

            # Beta is a sample module, outside the solution: build and deploy it for this year.
            $out = & dotnet build (Join-Path $repo 'src\modules\BetaModule') -c $Configuration -p:RestoreLockedMode=true -v q -nologo 2>&1
            if ($LASTEXITCODE -ne 0) { throw "BetaModule build failed: $(($out | Select-String ' error ' | Select-Object -First 3) -join '; ')" }

            $betaDir = Join-Path $Paths.Modules 'BetaModule'
            $huml = [IO.File]::ReadAllText((Join-Path $betaDir 'module.huml'))
            $version = [regex]::Match($huml, '(?m)^version:\s*"([^"]+)"').Groups[1].Value
            $guid = [regex]::Match($huml, '(?m)^guid:\s*"([^"]+)"').Groups[1].Value
            $id = [regex]::Match($huml, '(?m)^id:\s*"([^"]+)"').Groups[1].Value
            if ($version -notmatch '^\d+\.\d+\.\d+$' -or $guid -notmatch '^[0-9a-fA-F-]{36}$' -or -not $id) {
                throw "Beta's module.huml has no plain x.y.z version, GUID or id (version '$version', guid '$guid', id '$id')."
            }
            $parts = $version.Split('.'); $next = "$($parts[0]).$($parts[1]).$([int]$parts[2] + 1)"
            $work = Join-Path $env:TEMP "radkit-smoke-346-$($Paths.Year)-$([DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds())"
            $store = Join-Path $work 'store'; $zipSource = Join-Path $work 'zip'
            $config = Join-Path $env:APPDATA 'RadKit\Revit\config.huml'
            $modulesBefore = @(Get-ChildItem $Paths.Modules -Name)
            $session = $null; $held = $false; $configHash = ''
            try {
                New-Item -ItemType Directory $store, $zipSource | Out-Null
                Copy-Item "$betaDir\*" $zipSource -Recurse
                [IO.File]::WriteAllText((Join-Path $zipSource 'module.huml'), ($huml -replace '(?m)^version:\s*"[^"]+"', "version: `"$next`""))

                $configHash = if (Test-Path -LiteralPath $config) { (Get-FileHash -LiteralPath $config).Hash } else { '' }
                $held = Save-SmokeHeld -Path $config
                $storeHuml = $store.Replace('\', '\\')
                [IO.File]::WriteAllText($config, @"
%HUML v0.2.0
modules-directory: "%APPDATA%\\RadKit\\Revit\\{year}\\Modules"
log-to-file: true
log-directory: "%APPDATA%\\RadKit\\Revit\\Logs"
check-for-updates: false
sources::
  - ::
    type: "path"
    location: "$storeHuml"
    name: "Smoke 346 store"
"@)

                $session = Start-SmokeRevit -Paths $Paths
                Add-SmokeCheck -Result $Result -Name 'Revit got ready' -Passed ($session.State -eq 'Ready') -Seen $session.State
                if ($session.State -ne 'Ready') { return }
                $revitPid = [uint32]$session.Process.Id
                $main = $ae::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children,
                    [System.Windows.Automation.PropertyCondition]::new($ae::ProcessIdProperty, $session.Process.Id)) |
                    Where-Object { $_.Current.Name -like 'Autodesk Revit*' } | Select-Object -First 1

                # 1. Module Management, from the RAD·kit tab.
                Invoke-Smoke346Button $main 'RAD·kit'; Start-Sleep -Seconds 2
                $management = $null
                for ($try = 1; $try -le 3 -and -not $management; $try++) {
                    # The first click after a dialog closes is at times lost; the button is clicked again.
                    Invoke-Smoke346Button $main 'Modules' -Async
                    try { $management = Wait-Smoke346Window $revitPid 'Module Management' -Seconds 20 }
                    catch { if ($try -eq 3) { throw } }
                }
                Start-Sleep -Seconds 2
                $managementUi = $ae::FromHandle($management)

                # 2. Update all with nothing offered: a dialog says so; no Updates window opens.
                Invoke-Smoke346Button $managementUi 'Update all*' -Async
                $dialog = Wait-Smoke346Window $revitPid 'Update Modules' -Seconds 60; Start-Sleep -Seconds 2
                $text = Get-Smoke346Text $dialog
                $boxes = @(Get-Smoke346Elements $dialog ([System.Windows.Automation.ControlType]::CheckBox)).Count
                Add-SmokeCheck -Result $Result -Name 'nothing offered: Update all says everything is up to date, and opens no Updates window' `
                    -Passed ($text -match 'up to date' -and $boxes -eq 0) -Seen "$text (check boxes: $boxes)"
                $enabled = Get-Smoke346Enabled $managementUi
                Add-SmokeCheck -Result $Result -Name "while its dialog is up, the top bar is greyed out (TASK-368)" `
                    -Passed ($enabled -eq 'Sort by name=False, Reload all=False') -Seen $enabled
                if (-not [RadKitSmoke346]::ClickButton($dialog, 'Close')) { [RadKitSmoke346]::Close($dialog) }
                Start-Sleep -Seconds 2
                $enabled = Get-Smoke346Enabled $managementUi
                Add-SmokeCheck -Result $Result -Name 'once it closes, the top bar is enabled again (TASK-368)' `
                    -Passed ($enabled -eq 'Sort by name=True, Reload all=True') -Seen $enabled

                # 3. Beta one patch up on the source: Update all opens the Updates window with Beta ticked. Cancel it.
                Compress-Archive -Path "$zipSource\*" -DestinationPath (Join-Path $store "$id-$next-revit$($Paths.Year).zip")
                Invoke-Smoke346Button $managementUi 'Update all*' -Async
                $updates = Wait-Smoke346Window $revitPid 'Update Modules' -Exact -Seconds 60; Start-Sleep -Seconds 2
                $ticks = @(Get-Smoke346Elements $updates ([System.Windows.Automation.ControlType]::CheckBox) | ForEach-Object {
                        "$($_.Current.Name)=$($_.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern).Current.ToggleState)" })
                $text = Get-Smoke346Text $updates
                Add-SmokeCheck -Result $Result -Name "Update all opens Update Modules with every offer ticked (Beta $next)" `
                    -Passed ($ticks.Count -ge 1 -and ($ticks -match "^$([regex]::Escape($id))=On$") -and -not ($ticks -match '=Off$')) -Seen ($ticks -join ', ')
                [RadKitSmoke346]::Close($updates); Start-Sleep -Seconds 3
                $stillOpen = @([RadKitSmoke346]::FindAll($revitPid, 'Update Modules', $true)).Count
                Add-SmokeCheck -Result $Result -Name 'Cancel closes it' -Passed ($stillOpen -eq 0) -Seen "open: $stillOpen"
                $installed = [regex]::Match([IO.File]::ReadAllText((Join-Path $betaDir 'module.huml')), '(?m)^version:\s*"([^"]+)"').Groups[1].Value
                $staged = @(Get-SmokeUpdateLeftovers -Paths $Paths -Guid $guid)
                Add-SmokeCheck -Result $Result -Name 'nothing was installed or staged' -Passed ($installed -eq $version -and $staged.Count -eq 0) `
                    -Seen "installed $installed; staged: $($staged -join '; ')"

                # 4. Reload all: the confirmation, its Reload Modules link, every module unloaded and loaded again.
                $logBefore = @(Get-SmokeSessionLog $session).Count
                Invoke-Smoke346Button $managementUi 'Reload all' -Async
                $confirm = Wait-Smoke346Window $revitPid 'Reload Modules' -Seconds 30 -Except @($management); Start-Sleep -Seconds 2
                $confirmText = Get-Smoke346Text $confirm
                Add-SmokeCheck -Result $Result -Name 'Reload all asks to save first' -Passed ($confirmText -match 'Save and synchronise') -Seen $confirmText
                $enabled = Get-Smoke346Enabled $managementUi
                Add-SmokeCheck -Result $Result -Name 'while it asks, the top bar is greyed out (TASK-368)' `
                    -Passed ($enabled -eq 'Sort by name=False, Reload all=False') -Seen $enabled
                $clicked = [RadKitSmoke346]::ClickButton($confirm, 'Reload Modules')
                if (-not $clicked) {
                    $link = Get-Smoke346Elements $confirm ([System.Windows.Automation.ControlType]::Button) |
                        Where-Object { $_.Current.Name -like 'Reload Modules*' } | Select-Object -First 1
                    if ($link) { $link.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke(); $clicked = $true }
                }
                Add-SmokeCheck -Result $Result -Name 'its Reload Modules link was clicked' -Passed $clicked -Seen "clicked: $clicked"
                $deadline = (Get-Date).AddSeconds(60)
                do {
                    Start-Sleep -Seconds 2
                    $newLines = @(Get-SmokeSessionLog $session | Select-Object -Skip $logBefore)
                } until (($newLines -match "Module loaded: $([regex]::Escape($id)) ").Count -ge 1 -or (Get-Date) -gt $deadline)
                Start-Sleep -Seconds 3
                $newLines = @(Get-SmokeSessionLog $session | Select-Object -Skip $logBefore)
                Add-SmokeCheck -Result $Result -Name 'every module was unloaded and loaded again' `
                    -Passed (($newLines -match 'AlphaModule unloaded') -and ($newLines -match 'BetaModule unloaded') -and
                        ($newLines -match 'Module loaded: alpha-module ') -and ($newLines -match 'Module loaded: beta-module ')) `
                    -Seen "$((@($newLines -match ' unloaded|Module loaded: ') | ForEach-Object { $_.Trim() }) -join ' / ')"
                $rows = Get-Smoke346Text $management
                Add-SmokeCheck -Result $Result -Name 'Module Management is still open and lists Alpha and Beta again' `
                    -Passed ($rows -match 'Alpha Module' -and $rows -match 'Beta Module') -Seen $rows
                $enabled = Get-Smoke346Enabled $managementUi
                Add-SmokeCheck -Result $Result -Name 'and its top bar is enabled again (TASK-368)' `
                    -Passed ($enabled -eq 'Sort by name=True, Reload all=True') -Seen $enabled
                [RadKitSmoke346]::Close($management); Start-Sleep -Seconds 2
            }
            finally {
                if ($session) {
                    Stop-SmokeRevit -Session $session
                    Add-SmokeCheck -Result $Result -Name 'Revit closed by CloseMainWindow' -Passed (-not $session.Killed) -Seen "killed: $($session.Killed)"
                }
                $smoke346Jobs | Remove-Job -Force -ErrorAction SilentlyContinue
                $smoke346Jobs.Clear()
                $restored = @(Restore-SmokeHeld)
                $after = if (Test-Path -LiteralPath $config) { (Get-FileHash -LiteralPath $config).Hash } else { '' }
                Add-SmokeCheck -Result $Result -Name "the user's config.huml is back, byte for byte" `
                    -Passed ((-not $held -or ($restored -contains $config)) -and $after -eq $configHash) -Seen "restored: $($restored -join ', '); hash same: $($after -eq $configHash)"
                Get-SmokeUpdateLeftovers -Paths $Paths -Guid $guid | ForEach-Object { Remove-SmokeItem $_ }
                $extra = @(Get-ChildItem $Paths.Modules -Name | Where-Object { $_ -notin $modulesBefore })
                Add-SmokeCheck -Result $Result -Name 'nothing new left in Modules' -Passed ($extra.Count -eq 0) -Seen ($extra -join ', ')
                Remove-SmokeItem $work
            }
        }
    }
)
