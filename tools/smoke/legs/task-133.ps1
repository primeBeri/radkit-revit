# TASK-133's leg (RC-81): the Output & Log window has no Minimise button, and a minimised one always comes back.
# Run: pwsh tools\smoke\Invoke-RadKitSmoke.ps1 -LegFile tools\smoke\legs\task-133.ps1
# Each leg: Id, Title, and Run { param($Paths, $Configuration, $Result) }; see task-162.ps1.
# It builds and deploys AlphaModule (not in the solution) for the year, then drives Revit's ribbon through UI
# Automation. It minimises the window as Win+Down does, with ShowWindow(SW_MINIMIZE). Commands are invoked from a thread
# job, because a failing command's Revit error dialog is modal; the leg closes that dialog (#32770) with WM_CLOSE.

if (-not ('RadKitSmoke133' -as [type])) {
    Add-Type -TypeDefinition @'
using System; using System.Text; using System.Collections.Generic; using System.Runtime.InteropServices;
public static class RadKitSmoke133 {
  delegate bool Callback(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumWindows(Callback cb, IntPtr l);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  static string Text(IntPtr h) { var s = new StringBuilder(1024); GetWindowText(h, s, 1024); return s.ToString(); }
  static string Class(IntPtr h) { var s = new StringBuilder(256); GetClassName(h, s, 256); return s.ToString(); }
  public static IntPtr Find(uint pid, string title) {
    IntPtr found = IntPtr.Zero;
    EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p);
      if (p == pid && IsWindowVisible(h) && Text(h) == title) { found = h; return false; } return true; }, IntPtr.Zero);
    return found; }
  // Closes this process's visible standard dialogs (Revit's command-failure message); returns their titles.
  public static string CloseDialogs(uint pid) {
    var closed = new List<string>();
    EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p);
      if (p == pid && IsWindowVisible(h) && Class(h) == "#32770") { closed.Add(Text(h)); PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero); }
      return true; }, IntPtr.Zero);
    return string.Join(", ", closed); }
  public static string ForegroundTitle() { return Text(GetForegroundWindow()); }
  [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr p, Callback cb, IntPtr l);
  [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] static extern void mouse_event(uint f, int x, int y, uint d, UIntPtr e);
  public static void Click(int x, int y) { SetCursorPos(x, y); mouse_event(2, 0, 0, 0, UIntPtr.Zero); mouse_event(4, 0, 0, 0, UIntPtr.Zero); }
  // Answers Revit's save prompt at close: clicks a dialog button whose text starts with one of the prefixes.
  public static string AnswerDialogs(uint pid, string[] prefixes) {
    var clicked = new List<string>();
    EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p);
      if (p == pid && IsWindowVisible(h) && Class(h) == "#32770")
        EnumChildWindows(h, (c, l2) => { var t = Text(c).Replace("&", "");
          foreach (var x in prefixes) if (t.StartsWith(x)) { PostMessage(c, 0x00F5, IntPtr.Zero, IntPtr.Zero); clicked.Add(t); return false; }
          return true; }, IntPtr.Zero);
      return true; }, IntPtr.Zero);
    return string.Join(", ", clicked); }
}
'@
}

$smoke133Jobs = [System.Collections.Generic.List[object]]::new()
$smoke133Output = 'RAD·kit — Output & Log'
# Resolved here: inside a leg's Run block, $PSScriptRoot is the runner's folder (tools\smoke).
$smoke133Alpha = Join-Path $PSScriptRoot '..\..\..\src\modules\AlphaModule\AlphaModule.csproj'

function Invoke-Smoke133Button($Root, [string]$Name) {
    $ae = [System.Windows.Automation.AutomationElement]
    $button = $Root.FindAll([System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.PropertyCondition]::new($ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)) |
        Where-Object { $_.Current.Name -eq $Name } | Select-Object -First 1
    if (-not $button) { throw "No ribbon button named '$($Name -replace "`n", '\n')'." }
    $smoke133Jobs.Add((Start-ThreadJob -ArgumentList $button -ScriptBlock {
                param($b) $b.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke() }))
}

function Wait-Smoke133([scriptblock]$Condition, [int]$Seconds = 20) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) { if (& $Condition) { return $true }; Start-Sleep -Milliseconds 300 }
    $false
}

function Get-Smoke133CaptionTips([IntPtr]$Window) {
    $ae = [System.Windows.Automation.AutomationElement]
    @($ae::FromHandle($Window).FindAll([System.Windows.Automation.TreeScope]::Descendants,
            [System.Windows.Automation.PropertyCondition]::new($ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)) |
        ForEach-Object { if ($_.Current.HelpText) { $_.Current.HelpText } else { $_.Current.Name } } | Where-Object { $_ })
}

# The tab strip is hand-rolled (borders, not TabItems) and the inactive tab's content is out of the tree: the Log tab is
# the one showing a DataGrid.
function Get-Smoke133Tab([IntPtr]$Window) {
    $ae = [System.Windows.Automation.AutomationElement]
    $grid = $ae::FromHandle($Window).FindFirst([System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.PropertyCondition]::new($ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::DataGrid))
    if ($grid) { 'Log' } else { 'Output' }
}

function Select-Smoke133LogTab([IntPtr]$Window) {
    $ae = [System.Windows.Automation.AutomationElement]
    $header = $ae::FromHandle($Window).FindAll([System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.PropertyCondition]::new($ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::Text)) |
        Where-Object { $_.Current.Name -eq 'Log' } | Select-Object -First 1
    if (-not $header) { return }
    $r = $header.Current.BoundingRectangle
    [RadKitSmoke133]::Click([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2))
}

@(
    @{
        Id    = '133-1'
        Title = 'The Output window has no Minimise button; minimised (Win+Down), the ribbon, output and a failure each bring it back'
        Run   = {
            param($Paths, $Configuration, $Result)
            Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
            $ae = [System.Windows.Automation.AutomationElement]
            $build = & dotnet build $smoke133Alpha -c $Configuration `
                -p:RestoreLockedMode=true -v q -nologo 2>&1
            Add-SmokeCheck -Result $Result -Name 'AlphaModule built and deployed' -Passed ($LASTEXITCODE -eq 0) `
                -Seen "exit $LASTEXITCODE $(($build | Select-String ' error ' | Select-Object -First 2) -join ' ')"
            if ($LASTEXITCODE -ne 0) { return }
            $session = $null
            try {
                $session = Start-SmokeRevit -Paths $Paths
                Add-SmokeCheck -Result $Result -Name 'Revit got ready' -Passed ($session.State -eq 'Ready') -Seen $session.State
                if ($session.State -ne 'Ready') { return }
                $revitPid = [uint32]$session.Process.Id
                $main = $ae::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children,
                    [System.Windows.Automation.PropertyCondition]::new($ae::ProcessIdProperty, $session.Process.Id)) |
                    Where-Object { $_.Current.Name -like 'Autodesk Revit*' } | Select-Object -First 1
                $tab = { param($name) Invoke-Smoke133Button $main $name; Start-Sleep -Seconds 2 }

                # 1. Open it from the ribbon: no Minimise button.
                & $tab 'RAD·kit'
                Invoke-Smoke133Button $main "Output`nLog"
                $window = [IntPtr]::Zero
                [void](Wait-Smoke133 { ($script:w133 = [RadKitSmoke133]::Find($revitPid, $smoke133Output)) -ne [IntPtr]::Zero })
                $window = $script:w133
                if ($window -eq [IntPtr]::Zero) { Add-SmokeCheck -Result $Result -Name 'the ribbon opens the Output window' -Passed $false -Seen 'no window'; return }
                Start-Sleep -Seconds 1
                $tips = Get-Smoke133CaptionTips $window
                Add-SmokeCheck -Result $Result -Name 'the title bar has Close and Maximise, and no Minimise' `
                    -Passed (($tips -contains 'Close') -and ($tips -contains 'Maximise / Restore') -and -not ($tips -match 'Minimi')) -Seen ($tips -join ', ')

                # 2. Minimise (Win+Down), switch away and back, then the ribbon button: restored and active.
                [void][RadKitSmoke133]::ShowWindow($window, 6)
                $minimised = Wait-Smoke133 { [RadKitSmoke133]::IsIconic($window) } 5
                $main.SetFocus(); Start-Sleep -Seconds 1
                Invoke-Smoke133Button $main "Output`nLog"
                $back = Wait-Smoke133 { -not [RadKitSmoke133]::IsIconic($window) }
                Start-Sleep -Seconds 1
                Add-SmokeCheck -Result $Result -Name 'minimised, the ribbon button restores it and activates it' `
                    -Passed ($minimised -and $back -and [RadKitSmoke133]::GetForegroundWindow() -eq $window) `
                    -Seen "minimised: $minimised, restored: $back, foreground: '$([RadKitSmoke133]::ForegroundTitle())'"

                # 3. Minimise, give Revit the focus, run a command that writes output: restored without taking the focus.
                [void][RadKitSmoke133]::ShowWindow($window, 6)
                $minimised = Wait-Smoke133 { [RadKitSmoke133]::IsIconic($window) } 5
                & $tab 'RAD·kit Test'
                $main.SetFocus(); Start-Sleep -Seconds 1
                Invoke-Smoke133Button $main "Create`nDemo"
                $back = Wait-Smoke133 { -not [RadKitSmoke133]::IsIconic($window) }
                Start-Sleep -Seconds 2
                $closed = [RadKitSmoke133]::CloseDialogs($revitPid)
                Add-SmokeCheck -Result $Result -Name 'minimised, command output restores it without taking the focus' `
                    -Passed ($minimised -and $back -and [RadKitSmoke133]::GetForegroundWindow() -ne $window) `
                    -Seen "minimised: $minimised, restored: $back, foreground: '$([RadKitSmoke133]::ForegroundTitle())'$(if ($closed) { ", closed: $closed" })"

                # 4. Show the Log tab, minimise, run a failing command: restored on the Output tab, its traceback logged.
                Select-Smoke133LogTab $window
                $onLog = Wait-Smoke133 { (Get-Smoke133Tab $window) -eq 'Log' } 5
                [void][RadKitSmoke133]::ShowWindow($window, 6)
                $minimised = Wait-Smoke133 { [RadKitSmoke133]::IsIconic($window) } 5
                $main.SetFocus(); Start-Sleep -Seconds 1
                Invoke-Smoke133Button $main "Throw`nTest"
                $back = Wait-Smoke133 { -not [RadKitSmoke133]::IsIconic($window) }
                Start-Sleep -Seconds 2
                $closed = [RadKitSmoke133]::CloseDialogs($revitPid)
                Start-Sleep -Seconds 1
                $tabNow = Get-Smoke133Tab $window
                Add-SmokeCheck -Result $Result -Name 'minimised on the Log tab, a failing command restores it on the Output tab' `
                    -Passed ($onLog -and $minimised -and $back -and $tabNow -eq 'Output') `
                    -Seen "Log tab shown first: $onLog, minimised: $minimised, restored: $back, tab now: $tabNow, closed: '$closed'"
                Test-SmokeLog -Result $Result -Log (Get-SmokeSessionLog $session) -Name 'the failure is logged' -Pattern 'threw unhandled exception'
            }
            finally {
                if ($session) {
                    [void][RadKitSmoke133]::CloseDialogs([uint32]$session.Process.Id)
                    # Create Demo changed the scratch model: answer the save prompt with "don't save" while Revit closes.
                    $answer = Start-ThreadJob -ArgumentList ([uint32]$session.Process.Id) -ScriptBlock {
                        param($id)
                        $end = (Get-Date).AddSeconds(60)
                        while ((Get-Date) -lt $end) {
                            $a = [RadKitSmoke133]::AnswerDialogs($id, [string[]]@("Don't", 'Do not', 'No'))
                            if ($a) { return $a }
                            Start-Sleep -Milliseconds 500
                        }
                    }
                    Stop-SmokeRevit -Session $session
                    $answered = Receive-Job $answer -Wait -AutoRemoveJob
                    if ($answered) { $session.Notes.Add("save prompt answered: $answered") }
                    Add-SmokeCheck -Result $Result -Name 'Revit closed by CloseMainWindow' -Passed (-not $session.Killed) -Seen "killed: $($session.Killed)"
                }
                $smoke133Jobs | Remove-Job -Force -ErrorAction SilentlyContinue
                $smoke133Jobs.Clear()
            }
        }
    }
)
