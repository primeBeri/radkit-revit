# TASK-312's leg: a module that has shown its window can still be updated in session. BetaModule builds its window
# from a plain Window (the rule module authors get, option C); a module-defined Window subclass would keep it loaded
# until Revit restarts, and the update would say so (option B, headless-tested in ModuleLifecycleTests).
# Run: pwsh tools\smoke\Invoke-RadKitSmoke.ps1 -LegFile tools\smoke\legs\task-312.ps1
# Each leg: Id, Title, and Run { param($Paths, $Configuration, $Result) }; see task-162.ps1.
# The leg drives Revit's UI: the Info Panel button, Module Management and its Add from zip file picker. It clicks Beta's
# Refresh button with a posted Enter (its default button) and closes the window with a Win32 WM_CLOSE, never through UI
# Automation, whose peers can keep a window's objects alive. Beta's window has a Click and a Loaded handler and binds two
# rows to an INotifyPropertyChanged view model on purpose: the leg proves module handlers (TASK-325) and that form of
# binding (TASK-327) let the module unload.
# Beta is built from this checkout first, so the leg restores that build, not whatever was deployed before it.

if (-not ('RadKitSmoke312' -as [type])) {
    Add-Type -TypeDefinition @'
using System; using System.Text; using System.Runtime.InteropServices;
public static class RadKitSmoke312 {
  delegate bool Callback(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumWindows(Callback cb, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr p, Callback cb, IntPtr l);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] static extern IntPtr GetDlgItem(IntPtr h, int id);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr after, string cls, string title);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, string l);
  static string Text(IntPtr h) { var s = new StringBuilder(512); GetWindowText(h, s, 512); return s.ToString(); }
  public static IntPtr Find(uint pid, string titlePart) {
    IntPtr found = IntPtr.Zero;
    EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p);
      if (p == pid && IsWindowVisible(h) && Text(h).Contains(titlePart)) { found = h; return false; } return true; }, IntPtr.Zero);
    return found; }
  public static void Close(IntPtr h) { PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero); }
  // WM_KEYDOWN / WM_KEYUP of Return: WPF clicks the window's default button.
  public static void PressEnter(IntPtr h) {
    PostMessage(h, 0x0100, (IntPtr)0x0D, (IntPtr)0x001C0001);
    PostMessage(h, 0x0101, (IntPtr)0x0D, unchecked((IntPtr)(int)0xC01C0001)); }
  public static bool ClickButton(IntPtr h, string caption) {
    bool ok = false;
    EnumChildWindows(h, (c, l) => { if (Text(c).Replace("&", "") == caption) { PostMessage(c, 0x00F5, IntPtr.Zero, IntPtr.Zero); ok = true; return false; } return true; }, IntPtr.Zero);
    return ok; }
  // The Windows Open dialog: its file-name box (control 1148 > ComboBox > Edit), then Open (IDOK).
  public static string OpenFile(IntPtr dialog, string path) {
    var ex = GetDlgItem(dialog, 1148); if (ex == IntPtr.Zero) return "no file-name box";
    var cb = FindWindowEx(ex, IntPtr.Zero, "ComboBox", null); if (cb == IntPtr.Zero) return "no ComboBox";
    var ed = FindWindowEx(cb, IntPtr.Zero, "Edit", null); if (ed == IntPtr.Zero) return "no Edit";
    SendMessage(ed, 0x000C, IntPtr.Zero, path);
    var ok = GetDlgItem(dialog, 1); if (ok == IntPtr.Zero) return "no Open button";
    PostMessage(ok, 0x00F5, IntPtr.Zero, IntPtr.Zero); return null; }
}
'@
}

$smoke312Jobs = [System.Collections.Generic.List[object]]::new() # the leg's own thread jobs, removed at its end
$smoke312Repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path # dot-sourced: the Run block sees it

function Wait-Smoke312Window([uint32]$ProcessId, [string]$TitlePart, [int]$Seconds = 60) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) {
        $h = [RadKitSmoke312]::Find($ProcessId, $TitlePart)
        if ($h -ne [IntPtr]::Zero) { return $h }
        Start-Sleep -Milliseconds 300
    }
    throw "No window titled '…$TitlePart…' within $Seconds s."
}

function Invoke-Smoke312Button($Root, [string]$Name, [switch]$Async) {
    # Async: a button that opens a modal window does not return from Invoke until the window closes.
    $ae = [System.Windows.Automation.AutomationElement]
    $button = $Root.FindAll([System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.PropertyCondition]::new($ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)) |
        Where-Object { ($_.Current.Name -replace '\s+', ' ') -like $Name -and $_.GetCurrentPropertyValue($ae::IsInvokePatternAvailableProperty) } |
        Select-Object -First 1 # a split button's arrow shares its face's name (TASK-349); only the face can be invoked
    if (-not $button) { throw "No '$Name' button." }
    if ($Async) {
        $smoke312Jobs.Add((Start-ThreadJob -ArgumentList $button -ScriptBlock {
                    param($b) $b.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke() }))
    }
    else { $button.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke() }
}

function Invoke-Smoke312MenuItem($Root, [string]$Name, [int]$Seconds = 20) {
    # An open WPF ContextMenu is not a top-level UI Automation element: its popup sits under the window that owns it, so
    # only that window is searched (TASK-366). The menu opens once the Add click is processed, so it is polled.
    # The item's Click runs after the menu closes, so Invoke returns at once; another thread keeps the leg safe if it does not.
    $ae = [System.Windows.Automation.AutomationElement]
    $items = [System.Windows.Automation.PropertyCondition]::new($ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::MenuItem)
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) {
        $item = $Root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $items) |
            Where-Object { $_.Current.Name -like $Name } | Select-Object -First 1
        if ($item) {
            $smoke312Jobs.Add((Start-ThreadJob -ArgumentList $item -ScriptBlock {
                        param($i) $i.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke() }))
            return
        }
        Start-Sleep -Milliseconds 300
    }
    throw "No '$Name' menu item within $Seconds s."
}

@(
    @{
        Id    = '312-1'
        Title = "A module that showed its window (a plain Window) is updated in session by Add from zip file"
        Run   = {
            param($Paths, $Configuration, $Result)
            Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
            $ae = [System.Windows.Automation.AutomationElement]
            $repo = $smoke312Repo

            # Beta is a sample module, outside the solution: build and deploy it for this year.
            $out = & dotnet build (Join-Path $repo 'src\modules\BetaModule') -c $Configuration -p:RestoreLockedMode=true -v q -nologo 2>&1
            if ($LASTEXITCODE -ne 0) { throw "BetaModule build failed: $(($out | Select-String ' error ' | Select-Object -First 3) -join '; ')" }

            $betaDir = Join-Path $Paths.Modules 'BetaModule'
            $huml = [IO.File]::ReadAllText((Join-Path $betaDir 'module.huml'))
            $version = [regex]::Match($huml, '(?m)^version:\s*"([^"]+)"').Groups[1].Value
            $guid = [regex]::Match($huml, '(?m)^guid:\s*"([^"]+)"').Groups[1].Value
            if ($version -notmatch '^\d+\.\d+\.\d+$' -or $guid -notmatch '^[0-9a-fA-F-]{36}$') {
                throw "Beta's module.huml has no plain x.y.z version or no GUID (version '$version', guid '$guid')."
            }
            $parts = $version.Split('.'); $next = "$($parts[0]).$($parts[1]).$([int]$parts[2] + 1)"
            $work = Join-Path $env:TEMP "radkit-smoke-312-$($Paths.Year)-$([DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds())"
            $backup = Join-Path $work 'installed'; $zipSource = Join-Path $work 'zip'; $zip = Join-Path $work "beta-$next.zip"
            $n = $guid.Replace('-', '')
            $started = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds() - 2000
            $modulesBefore = @(Get-ChildItem $Paths.Modules -Name)
            $session = $null
            try {
                New-Item -ItemType Directory $work | Out-Null
                Copy-Item $betaDir $backup -Recurse
                Copy-Item $betaDir $zipSource -Recurse
                [IO.File]::WriteAllText((Join-Path $zipSource 'module.huml'), ($huml -replace '(?m)^version:\s*"[^"]+"', "version: `"$next`""))
                Compress-Archive -Path "$zipSource\*" -DestinationPath $zip

                $session = Start-SmokeRevit -Paths $Paths
                Add-SmokeCheck -Result $Result -Name 'Revit got ready' -Passed ($session.State -eq 'Ready') -Seen $session.State
                if ($session.State -ne 'Ready') { return }
                $revitPid = [uint32]$session.Process.Id
                $main = $ae::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children,
                    [System.Windows.Automation.PropertyCondition]::new($ae::ProcessIdProperty, $session.Process.Id)) |
                    Where-Object { $_.Current.Name -like 'Autodesk Revit*' } | Select-Object -First 1

                # 1. Show Beta's window, click Refresh (its Click handler updates the bound view model), then close it.
                Invoke-Smoke312Button $main 'RAD·kit Test'; Start-Sleep -Seconds 2
                Invoke-Smoke312Button $main 'Info Panel' -Async
                $window = Wait-Smoke312Window $revitPid 'Beta Module Info' 30
                Start-Sleep -Seconds 2
                [RadKitSmoke312]::PressEnter($window); Start-Sleep -Seconds 2
                [RadKitSmoke312]::Close($window); Start-Sleep -Seconds 2
                $closed = [RadKitSmoke312]::Find($revitPid, 'Beta Module Info') -eq [IntPtr]::Zero
                Add-SmokeCheck -Result $Result -Name "Beta's window was shown and closed" -Passed $closed -Seen "closed: $closed"

                # 2. Module Management › Add › Add from zip file… with Beta $next (TASK-366: one Add button with a menu).
                Invoke-Smoke312Button $main 'RAD·kit'; Start-Sleep -Seconds 2
                $managementWindow = [IntPtr]::Zero
                for ($try = 1; $try -le 3 -and $managementWindow -eq [IntPtr]::Zero; $try++) {
                    # The first click after a dialog closes is at times lost; the button is clicked again.
                    Invoke-Smoke312Button $main 'Modules' -Async
                    try { $managementWindow = Wait-Smoke312Window $revitPid 'Module Management' 20 }
                    catch { if ($try -eq 3) { throw } }
                }
                Start-Sleep -Seconds 2
                Invoke-Smoke312Button ($ae::FromHandle($managementWindow)) 'Add'
                Invoke-Smoke312MenuItem ($ae::FromHandle($managementWindow)) 'Add from zip file*'
                $picker = Wait-Smoke312Window $revitPid 'Install a RAD' 30; Start-Sleep -Seconds 1
                $why = [RadKitSmoke312]::OpenFile($picker, $zip)
                if ($why) { throw "Open dialog: $why" }
                $outcome = Wait-Smoke312Window $revitPid 'Add from zip file' 120; Start-Sleep -Seconds 2
                $text = ($ae::FromHandle($outcome).FindAll([System.Windows.Automation.TreeScope]::Descendants,
                        [System.Windows.Automation.PropertyCondition]::new($ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::Text)) |
                    ForEach-Object { $_.Current.Name } | Where-Object { $_ }) -join ' | '
                [void][RadKitSmoke312]::ClickButton($outcome, 'Close'); Start-Sleep -Seconds 2
                [RadKitSmoke312]::Close($managementWindow); Start-Sleep -Seconds 2

                Add-SmokeCheck -Result $Result -Name "the update applied in session" -Passed ($text -match "updated to $([regex]::Escape($next))") -Seen $text
                $log = @(Get-SmokeSessionLog $session)
                Test-SmokeLog -Result $Result -Log $log -Name 'the log says it was updated' -Pattern "UpdateModule: 'beta-module' updated to $([regex]::Escape($next))" -Count 1
                # Loaded refreshes once, the click a second time: the handler ran, and the bound Count row shows 2, so
                # the binding to the module view model worked (TASK-327).
                Test-SmokeLog -Result $Result -Log $log -Name "Beta's Click handler ran and its binding updated" -Pattern 'Beta info window refreshed 2 time\(s\); the bound Count row shows "?2"?' -Count 1
                Test-SmokeLog -Result $Result -Log $log -Name 'its unload did not time out' -Pattern 'ALC for module beta-module did not unload' -Absent
            }
            finally {
                if ($session) {
                    Stop-SmokeRevit -Session $session
                    Add-SmokeCheck -Result $Result -Name 'Revit closed by CloseMainWindow' -Passed (-not $session.Killed) -Seen "killed: $($session.Killed)"
                }
                $manifest = Join-Path $betaDir 'module.huml'
                $installed = if (Test-Path -LiteralPath $manifest) {
                    [regex]::Match([IO.File]::ReadAllText($manifest), '(?m)^version:\s*"([^"]+)"').Groups[1].Value
                } else { '(no module.huml)' }
                Add-SmokeCheck -Result $Result -Name "Beta $next is installed" -Passed ($installed -eq $next) -Seen $installed
                $smoke312Jobs | Remove-Job -Force -ErrorAction SilentlyContinue
                $smoke312Jobs.Clear()

                # Put Beta back as it was, and leave none of its update's files for the next real start to act on.
                if (Test-Path -LiteralPath (Join-Path $backup 'module.huml')) {
                    Remove-SmokeItem $betaDir
                    if (Test-Path -LiteralPath $betaDir) {
                        Add-SmokeCheck -Result $Result -Name "Beta's folder restored" -Passed $false -Seen "$betaDir could not be removed"
                    }
                    else { Copy-Item $backup $betaDir -Recurse }
                }
                Get-SmokeUpdateLeftovers -Paths $Paths -Guid $guid | ForEach-Object { Remove-SmokeItem $_ }
                $left = @(Get-SmokeUpdateLeftovers -Paths $Paths -Guid $guid)
                $quarantined = @(Get-ChildItem -LiteralPath $Paths.Quarantine -Directory -Filter "$n-*" -ErrorAction SilentlyContinue |
                        Where-Object { $ms = 0L; [long]::TryParse($_.Name.Substring($n.Length + 1), [ref]$ms) -and $ms -ge $started })
                $quarantined | ForEach-Object { Remove-SmokeItem $_.FullName }
                Add-SmokeCheck -Result $Result -Name "none of Beta's update files left, nothing quarantined" `
                    -Passed ($left.Count -eq 0 -and $quarantined.Count -eq 0) -Seen ((@($left) + @($quarantined | ForEach-Object Name)) -join '; ')
                $extra = @(Get-ChildItem $Paths.Modules -Name | Where-Object { $_ -notin $modulesBefore })
                Add-SmokeCheck -Result $Result -Name 'nothing new left in Modules' -Passed ($extra.Count -eq 0) -Seen ($extra -join ', ')
                Remove-SmokeItem $work
            }
        }
    }
)
