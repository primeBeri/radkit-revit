# TASK-351's leg (RC-83): a command reads the modifier keys its ribbon button was clicked with (Shift-click).
# Run: pwsh tools\smoke\Invoke-RadKitSmoke.ps1 -LegFile tools\smoke\legs\task-351.ps1
# Each leg: Id, Title, and Run { param($Paths, $Configuration, $Result) }; see task-162.ps1.
# It builds and deploys AlphaModule (not in the solution) for the year, whose Hello command logs the keys it sees, then
# clicks its buttons with real mouse and keyboard input: UI Automation's Invoke carries no keys. Revit has to be in the
# foreground for that input to reach it, so leave the machine alone while the leg runs; before each click it checks Revit
# is in front and skips the click (a failed check) if not. Alt isn't tried: releasing it puts Revit's ribbon into
# key-tip mode. Killing pwsh mid-click can leave Shift or Ctrl logically held: press and release it to clear it.

if (-not ('RadKitSmoke351' -as [type])) {
    Add-Type -TypeDefinition @'
using System; using System.Text; using System.Runtime.InteropServices;
public static class RadKitSmoke351 {
  delegate bool Callback(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumWindows(Callback cb, IntPtr l);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] static extern void mouse_event(uint f, int x, int y, uint d, UIntPtr e);
  [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint f, UIntPtr e);
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  static string Text(IntPtr h) { var s = new StringBuilder(1024); GetWindowText(h, s, 1024); return s.ToString(); }
  public static IntPtr Find(uint pid, string title) {
    IntPtr found = IntPtr.Zero;
    EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p);
      if (p == pid && IsWindowVisible(h) && Text(h) == title) { found = h; return false; } return true; }, IntPtr.Zero);
    return found; }
  public static uint ForegroundPid() { uint p; GetWindowThreadProcessId(GetForegroundWindow(), out p); return p; }
  public static void Close(IntPtr h) { PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero); }
  public static void Click(int x, int y) { SetCursorPos(x, y); mouse_event(2, 0, 0, 0, UIntPtr.Zero); mouse_event(4, 0, 0, 0, UIntPtr.Zero); }
  public static void KeyDown(byte vk) { keybd_event(vk, 0, 0, UIntPtr.Zero); }
  public static void KeyUp(byte vk) { keybd_event(vk, 0, 2, UIntPtr.Zero); }
  public static void Tap(byte vk) { KeyDown(vk); KeyUp(vk); }
}
'@
}

# Resolved here: inside a leg's Run block, $PSScriptRoot is the runner's folder (tools\smoke).
$smoke351Alpha = Join-Path $PSScriptRoot '..\..\..\src\modules\AlphaModule\AlphaModule.csproj'
$smoke351Keys = @{ Shift = [byte]0x10; Control = [byte]0x11 }
$smoke351Pattern = 'HelloCommand ran with modifier keys (.+)$'

function Find-Smoke351Element([int]$ProcessId, [string]$Name, [System.Windows.Automation.ControlType]$Type) {
    # From the desktop, not Revit's main window: a pulldown's items are in a popup window of their own.
    $ae = [System.Windows.Automation.AutomationElement]
    $conditions = @([System.Windows.Automation.PropertyCondition]::new($ae::ProcessIdProperty, $ProcessId))
    if ($Name) { $conditions += [System.Windows.Automation.PropertyCondition]::new($ae::NameProperty, $Name) }
    if ($Type) { $conditions += [System.Windows.Automation.PropertyCondition]::new($ae::ControlTypeProperty, $Type) }
    @($ae::RootElement.FindAll([System.Windows.Automation.TreeScope]::Descendants,
            [System.Windows.Automation.AndCondition]::new([System.Windows.Automation.Condition[]]$conditions)) |
        Where-Object { -not $_.Current.BoundingRectangle.IsEmpty })
}

function Wait-Smoke351([scriptblock]$Condition, [int]$Seconds = 20) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) { if (& $Condition) { return $true }; Start-Sleep -Milliseconds 200 }
    $false
}

function Get-Smoke351Lines($Session) {
    @(Get-SmokeSessionLog $Session | Where-Object { $_ -match $smoke351Pattern } |
            ForEach-Object { ([regex]::Match($_, $smoke351Pattern).Groups[1].Value).Trim().Trim('"') })
}

# Clicks (X, Y) with the keys held, if Revit is in the foreground. ReleaseAfterMs: let go of the keys that many ms after
# the click (0: at once, as a quick hand does) instead of holding them until the command's alert shows. Returns what
# happened: Skipped (Revit not in front), the alert shown or not, and the keys the command logged ('(no log line)').
function Invoke-Smoke351Click($Session, [double]$X, [double]$Y, [string[]]$Keys, [int]$ReleaseAfterMs = -1) {
    $revitPid = [uint32]$Session.Process.Id
    if ([RadKitSmoke351]::ForegroundPid() -ne $revitPid) {
        [void][RadKitSmoke351]::SetForegroundWindow($Session.Process.MainWindowHandle); Start-Sleep -Milliseconds 500
        if ([RadKitSmoke351]::ForegroundPid() -ne $revitPid) { return [pscustomobject]@{ Skipped = $true; Shown = $false; Keys = '(not clicked: Revit not in front)' } }
    }
    $before = (Get-Smoke351Lines $Session).Count
    try {
        foreach ($k in $Keys) { [RadKitSmoke351]::KeyDown($smoke351Keys[$k]); Start-Sleep -Milliseconds 50 }
        [RadKitSmoke351]::Click([int]$X, [int]$Y)
        if ($ReleaseAfterMs -ge 0) {
            if ($ReleaseAfterMs -gt 0) { Start-Sleep -Milliseconds $ReleaseAfterMs }
            foreach ($k in $Keys) { [RadKitSmoke351]::KeyUp($smoke351Keys[$k]) }
        }
        $shown = Wait-Smoke351 { ($script:alert351 = [RadKitSmoke351]::Find($revitPid, 'Alpha')) -ne [IntPtr]::Zero }
    }
    finally { foreach ($k in $Keys) { [RadKitSmoke351]::KeyUp($smoke351Keys[$k]) } }
    if ($shown) {
        [RadKitSmoke351]::Close($script:alert351)
        [void](Wait-Smoke351 { [RadKitSmoke351]::Find($revitPid, 'Alpha') -eq [IntPtr]::Zero } 10)
    }
    [void](Wait-SmokeLog -Session $Session -Pattern $smoke351Pattern -Count ($before + 1) -TimeoutSeconds 10)
    $lines = Get-Smoke351Lines $Session
    Start-Sleep -Milliseconds 500
    [pscustomobject]@{ Skipped = $false; Shown = $shown; Keys = $(if ($lines.Count -gt $before) { $lines[$before] } else { '(no log line)' }) }
}

function Add-Smoke351Case($Result, [string]$Name, [string]$Expect, $Outcome) {
    Add-SmokeCheck -Result $Result -Name "$Name`: the command ran and saw $Expect" `
        -Passed (-not $Outcome.Skipped -and $Outcome.Shown -and $Outcome.Keys -eq $Expect) -Seen "alert shown: $($Outcome.Shown), keys: $($Outcome.Keys)"
}

function Get-Smoke351Centre($Element, [double]$YFraction = 0.5) {
    $r = $Element.Current.BoundingRectangle
    @(($r.X + $r.Width / 2), ($r.Y + $r.Height * $YFraction))
}

@(
    @{
        Id    = '351-1'
        Title = 'A command reads the modifier keys of its click: push, pulldown and split items; first run, quick release, during Wall'
        Run   = {
            param($Paths, $Configuration, $Result)
            Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
            $build = & dotnet build $smoke351Alpha -c $Configuration -p:RestoreLockedMode=true -v q -nologo 2>&1
            Add-SmokeCheck -Result $Result -Name 'AlphaModule built and deployed' -Passed ($LASTEXITCODE -eq 0) `
                -Seen "exit $LASTEXITCODE $(($build | Select-String ' error ' | Select-Object -First 2) -join ' ')"
            if ($LASTEXITCODE -ne 0) { return }
            $session = $null
            try {
                $session = Start-SmokeRevit -Paths $Paths
                Add-SmokeCheck -Result $Result -Name 'Revit got ready' -Passed ($session.State -eq 'Ready') -Seen $session.State
                if ($session.State -ne 'Ready') { return }
                $id = $session.Process.Id
                [void][RadKitSmoke351]::SetForegroundWindow($session.Process.MainWindowHandle)
                Start-Sleep -Seconds 1
                $showTab = {
                    $tab = Find-Smoke351Element $id 'RAD·kit Test' | Select-Object -First 1
                    if ($tab) { $tab.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep -Seconds 2 }
                    [bool]$tab
                }
                if (-not (& $showTab)) { Add-SmokeCheck -Result $Result -Name "the 'RAD·kit Test' tab is found" -Passed $false -Seen 'not found'; return }
                $hello = Find-Smoke351Element $id "Hello`nAlpha" | Select-Object -First 1
                if (-not $hello) { Add-SmokeCheck -Result $Result -Name 'the Hello Alpha button is found' -Passed $false -Seen 'not found'; return }
                $x, $y = Get-Smoke351Centre $hello

                # The first click of the session resolves and loads the command; Shift is let go at once.
                Add-Smoke351Case $Result 'the first run, Shift let go at once' 'Shift' (Invoke-Smoke351Click $session $x $y @('Shift') 0)
                foreach ($case in @(
                        @{ Name = 'a plain click'; Keys = @(); Expect = 'None' }
                        @{ Name = 'a Shift-click'; Keys = @('Shift'); Expect = 'Shift' }
                        @{ Name = 'a Ctrl-click'; Keys = @('Control'); Expect = 'Control' }
                        @{ Name = 'a Shift+Ctrl click'; Keys = @('Shift', 'Control'); Expect = 'Control, Shift' })) {
                    Add-Smoke351Case $Result $case.Name $case.Expect (Invoke-Smoke351Click $session $x $y $case.Keys)
                }
                Add-Smoke351Case $Result 'a Shift-click let go at once' 'Shift' (Invoke-Smoke351Click $session $x $y @('Shift') 0)

                # During Revit's Wall command (WA): the click makes Revit end Wall first, which may read input meanwhile.
                foreach ($release in -1, 0) {
                    [RadKitSmoke351]::Tap(0x1B); [RadKitSmoke351]::Tap(0x1B); Start-Sleep -Milliseconds 500
                    [RadKitSmoke351]::Tap(0x57); [RadKitSmoke351]::Tap(0x41) # W, A
                    $wall = Wait-Smoke351 { (Find-Smoke351Element $id 'Modify | Place Wall').Count -gt 0 } 10
                    [void](& $showTab)
                    $label = if ($release -eq 0) { 'let go at once' } else { 'held' }
                    if (-not $wall) {
                        Add-SmokeCheck -Result $Result -Name "a Shift-click during Wall ($label)" -Passed $false -Seen 'Wall did not start (no Modify | Place Wall tab)'
                        continue
                    }
                    Add-Smoke351Case $Result "a Shift-click during Wall ($label)" 'Shift' (Invoke-Smoke351Click $session $x $y @('Shift') $release)
                }
                [RadKitSmoke351]::Tap(0x1B); [RadKitSmoke351]::Tap(0x1B); Start-Sleep -Milliseconds 500
                [void](& $showTab)

                # A pulldown's item: open More Tools2 with a plain click, then click Tool One in its popup.
                foreach ($keys in @(@('Shift'), @('Control'))) {
                    $expect = if ($keys -contains 'Shift') { 'Shift' } else { 'Control' }
                    $pulldown = Find-Smoke351Element $id "More`nTools2" | Select-Object -First 1
                    $item = $null
                    if ($pulldown) {
                        $px, $py = Get-Smoke351Centre $pulldown 0.8
                        [RadKitSmoke351]::Click([int]$px, [int]$py)
                        [void](Wait-Smoke351 { ($script:item351 = Find-Smoke351Element $id 'Tool One' | Select-Object -First 1) } 5)
                        $item = $script:item351
                    }
                    if (-not $item) {
                        Add-SmokeCheck -Result $Result -Name "a $expect-click on a pulldown item" -Passed $false -Seen "pulldown found: $([bool]$pulldown), item found: false"
                        continue
                    }
                    $ix, $iy = Get-Smoke351Centre $item
                    Add-Smoke351Case $Result "a $expect-click on a pulldown item (Tool One)" $expect (Invoke-Smoke351Click $session $ix $iy $keys)
                }

                # A split button: its face (the current item, Hello), then the same item from its drop-down.
                $split = @(Find-Smoke351Element $id $null ([System.Windows.Automation.ControlType]::SplitButton)) +
                @(Find-Smoke351Element $id 'Hello') | Sort-Object { $_.Current.BoundingRectangle.Height } -Descending | Select-Object -First 1
                if (-not $split) {
                    Add-SmokeCheck -Result $Result -Name 'the Split Demo button is found' -Passed $false `
                        -Seen "names: $((Find-Smoke351Element $id $null ([System.Windows.Automation.ControlType]::Button) | ForEach-Object { $_.Current.Name -replace "`n", '\n' }) -join ' | ')"
                }
                else {
                    $face = $split.Current.BoundingRectangle
                    $sx, $sy = Get-Smoke351Centre $split 0.3
                    Add-Smoke351Case $Result "a Shift-click on a split button's face" 'Shift' (Invoke-Smoke351Click $session $sx $sy @('Shift'))
                    [void](& $showTab)
                    $sx, $sy = Get-Smoke351Centre $split 0.85
                    [RadKitSmoke351]::Click([int]$sx, [int]$sy)
                    [void](Wait-Smoke351 { ($script:split351 = Find-Smoke351Element $id 'Hello' |
                                    Where-Object { $_.Current.BoundingRectangle -ne $face } | Select-Object -First 1) } 5)
                    if (-not $script:split351) {
                        Add-SmokeCheck -Result $Result -Name "a Shift-click on a split button's drop-down item" -Passed $false -Seen 'the drop-down item Hello was not found'
                    }
                    else {
                        $ix, $iy = Get-Smoke351Centre $script:split351
                        Add-Smoke351Case $Result "a Shift-click on a split button's drop-down item (Hello)" 'Shift' (Invoke-Smoke351Click $session $ix $iy @('Shift'))
                    }
                }
            }
            finally {
                foreach ($k in $smoke351Keys.Values) { [RadKitSmoke351]::KeyUp($k) }
                if ($session) {
                    [RadKitSmoke351]::Tap(0x1B)
                    Stop-SmokeRevit -Session $session
                    Add-SmokeCheck -Result $Result -Name 'Revit closed by CloseMainWindow' -Passed (-not $session.Killed) -Seen "killed: $($session.Killed)"
                }
            }
        }
    }
)
