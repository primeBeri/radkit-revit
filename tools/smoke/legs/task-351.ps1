# TASK-351's leg (RC-82): a command reads the modifier keys its ribbon button was clicked with (Shift-click).
# Run: pwsh tools\smoke\Invoke-RadKitSmoke.ps1 -LegFile tools\smoke\legs\task-351.ps1
# Each leg: Id, Title, and Run { param($Paths, $Configuration, $Result) }; see task-162.ps1.
# It builds and deploys AlphaModule (not in the solution) for the year, whose Hello command logs the keys it sees, then
# clicks its buttons with real mouse and keyboard input: UI Automation's Invoke carries no keys. Revit has to be in the
# foreground for that input to reach it, so don't use the machine while the leg runs. Alt isn't tried: releasing it
# puts Revit's ribbon into key-tip mode.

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
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  static string Text(IntPtr h) { var s = new StringBuilder(1024); GetWindowText(h, s, 1024); return s.ToString(); }
  public static IntPtr Find(uint pid, string title) {
    IntPtr found = IntPtr.Zero;
    EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p);
      if (p == pid && IsWindowVisible(h) && Text(h) == title) { found = h; return false; } return true; }, IntPtr.Zero);
    return found; }
  public static void Close(IntPtr h) { PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero); }
  public static void Click(int x, int y) { SetCursorPos(x, y); mouse_event(2, 0, 0, 0, UIntPtr.Zero); mouse_event(4, 0, 0, 0, UIntPtr.Zero); }
  public static void KeyDown(byte vk) { keybd_event(vk, 0, 0, UIntPtr.Zero); }
  public static void KeyUp(byte vk) { keybd_event(vk, 0, 2, UIntPtr.Zero); }
}
'@
}

# Resolved here: inside a leg's Run block, $PSScriptRoot is the runner's folder (tools\smoke).
$smoke351Alpha = Join-Path $PSScriptRoot '..\..\..\src\modules\AlphaModule\AlphaModule.csproj'
$smoke351Keys = @{ Shift = [byte]0x10; Control = [byte]0x11 }

function Find-Smoke351Element([int]$ProcessId, [string]$Name) {
    # From the desktop, not Revit's main window: a pulldown's items are in a popup window of their own.
    $ae = [System.Windows.Automation.AutomationElement]
    $ae::RootElement.FindAll([System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.AndCondition]::new(
            [System.Windows.Automation.PropertyCondition]::new($ae::ProcessIdProperty, $ProcessId),
            [System.Windows.Automation.PropertyCondition]::new($ae::NameProperty, $Name))) |
        Where-Object { -not $_.Current.BoundingRectangle.IsEmpty } | Select-Object -First 1
}

function Wait-Smoke351([scriptblock]$Condition, [int]$Seconds = 20) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) { if (& $Condition) { return $true }; Start-Sleep -Milliseconds 200 }
    $false
}

# Clicks the element with the keys held. -QuickRelease lets go of them 100 ms after the click, as a quick hand does,
# instead of holding them until the command's alert shows. Returns whether the alert showed (and closes it).
function Invoke-Smoke351Click($Element, [uint32]$RevitPid, [string[]]$Keys, [switch]$QuickRelease) {
    $r = $Element.Current.BoundingRectangle
    foreach ($k in $Keys) { [RadKitSmoke351]::KeyDown($smoke351Keys[$k]); Start-Sleep -Milliseconds 50 }
    try {
        [RadKitSmoke351]::Click([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2))
        if ($QuickRelease) { Start-Sleep -Milliseconds 100; foreach ($k in $Keys) { [RadKitSmoke351]::KeyUp($smoke351Keys[$k]) } }
        $shown = Wait-Smoke351 { ($script:alert351 = [RadKitSmoke351]::Find($RevitPid, 'Alpha')) -ne [IntPtr]::Zero }
    }
    finally { foreach ($k in $Keys) { [RadKitSmoke351]::KeyUp($smoke351Keys[$k]) } }
    if ($shown) {
        [RadKitSmoke351]::Close($script:alert351)
        [void](Wait-Smoke351 { [RadKitSmoke351]::Find($RevitPid, 'Alpha') -eq [IntPtr]::Zero } 10)
    }
    Start-Sleep -Milliseconds 500
    $shown
}

@(
    @{
        Id    = '351-1'
        Title = 'A command reads the modifier keys of its click: plain, Shift, Ctrl, Shift+Ctrl, a quick Shift, a pulldown item'
        Run   = {
            param($Paths, $Configuration, $Result)
            Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
            $ae = [System.Windows.Automation.AutomationElement]
            $build = & dotnet build $smoke351Alpha -c $Configuration -p:RestoreLockedMode=true -v q -nologo 2>&1
            Add-SmokeCheck -Result $Result -Name 'AlphaModule built and deployed' -Passed ($LASTEXITCODE -eq 0) `
                -Seen "exit $LASTEXITCODE $(($build | Select-String ' error ' | Select-Object -First 2) -join ' ')"
            if ($LASTEXITCODE -ne 0) { return }
            $session = $null
            try {
                $session = Start-SmokeRevit -Paths $Paths
                Add-SmokeCheck -Result $Result -Name 'Revit got ready' -Passed ($session.State -eq 'Ready') -Seen $session.State
                if ($session.State -ne 'Ready') { return }
                $revitPid = [uint32]$session.Process.Id
                [void][RadKitSmoke351]::SetForegroundWindow($session.Process.MainWindowHandle)
                Start-Sleep -Seconds 1

                $tab = Find-Smoke351Element $session.Process.Id 'RAD·kit Test'
                if (-not $tab) { Add-SmokeCheck -Result $Result -Name "the 'RAD·kit Test' tab is found" -Passed $false -Seen 'not found'; return }
                $tab.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
                Start-Sleep -Seconds 2
                $hello = Find-Smoke351Element $session.Process.Id "Hello`nAlpha"
                if (-not $hello) { Add-SmokeCheck -Result $Result -Name 'the Hello Alpha button is found' -Passed $false -Seen 'not found'; return }

                $cases = @(
                    @{ Name = 'a plain click'; Keys = @(); Expect = 'None'; Quick = $false }
                    @{ Name = 'a Shift-click'; Keys = @('Shift'); Expect = 'Shift'; Quick = $false }
                    @{ Name = 'a Ctrl-click'; Keys = @('Control'); Expect = 'Control'; Quick = $false }
                    @{ Name = 'a Shift+Ctrl click'; Keys = @('Shift', 'Control'); Expect = 'Shift, Control'; Quick = $false }
                    @{ Name = 'a Shift-click let go 100 ms after the click'; Keys = @('Shift'); Expect = 'Shift'; Quick = $true }
                )
                $seen = 0
                foreach ($case in $cases) {
                    $shown = Invoke-Smoke351Click $hello $revitPid $case.Keys -QuickRelease:([bool]$case.Quick)
                    $seen++
                    [void](Wait-SmokeLog -Session $session -Pattern 'HelloCommand ran with modifier keys' -Count $seen -TimeoutSeconds 15)
                    $lines = @(Get-SmokeSessionLog $session | Where-Object { $_ -match 'HelloCommand ran with modifier keys (.+)$' } |
                            ForEach-Object { ($_ -replace '.*HelloCommand ran with modifier keys ', '').Trim().Trim('"') })
                    $got = if ($lines.Count -ge $seen) { $lines[$seen - 1] } else { '(no log line)' }
                    Add-SmokeCheck -Result $Result -Name "$($case.Name): the command ran and saw $($case.Expect)" `
                        -Passed ($shown -and $got -eq $case.Expect) -Seen "alert shown: $shown, keys: $got"
                }

                # A pulldown item: open More Tools2 with a plain click, then Shift-click Tool One in its popup.
                $pulldown = Find-Smoke351Element $session.Process.Id "More`nTools2"
                $item = $null
                if ($pulldown) {
                    $r = $pulldown.Current.BoundingRectangle
                    [RadKitSmoke351]::Click([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height * 0.8))
                    [void](Wait-Smoke351 { ($script:item351 = Find-Smoke351Element $session.Process.Id 'Tool One') } 5)
                    $item = $script:item351
                }
                if (-not $item) {
                    Add-SmokeCheck -Result $Result -Name 'a Shift-click on a pulldown item: the command saw Shift' -Passed $false `
                        -Seen "pulldown found: $([bool]$pulldown), item found: false"
                }
                else {
                    $shown = Invoke-Smoke351Click $item $revitPid @('Shift')
                    $seen++
                    [void](Wait-SmokeLog -Session $session -Pattern 'HelloCommand ran with modifier keys' -Count $seen -TimeoutSeconds 15)
                    $lines = @(Get-SmokeSessionLog $session | Where-Object { $_ -match 'HelloCommand ran with modifier keys' } |
                            ForEach-Object { ($_ -replace '.*HelloCommand ran with modifier keys ', '').Trim().Trim('"') })
                    $got = if ($lines.Count -ge $seen) { $lines[$seen - 1] } else { '(no log line)' }
                    Add-SmokeCheck -Result $Result -Name 'a Shift-click on a pulldown item: the command saw Shift' `
                        -Passed ($shown -and $got -eq 'Shift') -Seen "alert shown: $shown, keys: $got"
                }
            }
            finally {
                if ($session) {
                    foreach ($k in $smoke351Keys.Values) { [RadKitSmoke351]::KeyUp($k) }
                    Stop-SmokeRevit -Session $session
                    Add-SmokeCheck -Result $Result -Name 'Revit closed by CloseMainWindow' -Passed (-not $session.Killed) -Seen "killed: $($session.Killed)"
                }
            }
        }
    }
)
