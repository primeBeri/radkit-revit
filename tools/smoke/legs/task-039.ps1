# TASK-039's leg: About shows the versions and offers Copy Diagnostics, which copies a report to the clipboard and saves it
# in the logs folder.
# Run: pwsh tools\smoke\Invoke-RadKitSmoke.ps1 -LegFile tools\smoke\legs\task-039.ps1
# Each leg: Id, Title, and Run { param($Paths, $Configuration, $Result) }; see task-162.ps1.
# The leg clicks the About button through UI Automation, then the TaskDialog's command link and Close button as Win32
# children (BM_CLICK). It replaces the clipboard's text, as Copy Diagnostics itself does.

if (-not ('RadKitSmoke039b' -as [type])) {
    Add-Type -TypeDefinition @'
using System; using System.Text; using System.Runtime.InteropServices;
public static class RadKitSmoke039b {
  delegate bool Callback(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumWindows(Callback cb, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr p, Callback cb, IntPtr l);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  static string Text(IntPtr h) { var s = new StringBuilder(1024); GetWindowText(h, s, 1024); return s.ToString(); }
  public static IntPtr Find(uint pid, string title) {
    IntPtr found = IntPtr.Zero;
    EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p);
      if (p == pid && IsWindowVisible(h) && Text(h) == title) { found = h; return false; } return true; }, IntPtr.Zero);
    return found; }
  public static string Titles(uint pid) {
    var all = new StringBuilder();
    EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p);
      if (p == pid && IsWindowVisible(h)) all.Append("[" + Text(h) + "] "); return true; }, IntPtr.Zero);
    return all.ToString(); }
  // A TaskDialog command link's text is its title, a line break, then its note: match the start.
  public static bool ClickButtonStarting(IntPtr h, string caption) {
    bool ok = false;
    EnumChildWindows(h, (c, l) => { if (Text(c).Replace("&", "").StartsWith(caption)) { PostMessage(c, 0x00F5, IntPtr.Zero, IntPtr.Zero); ok = true; return false; } return true; }, IntPtr.Zero);
    return ok; }
}
'@
}

$smoke039Jobs = [System.Collections.Generic.List[object]]::new()

function Wait-Smoke039Dialog([uint32]$ProcessId, [IntPtr]$Not = [IntPtr]::Zero, [int]$Seconds = 30) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) {
        $h = [RadKitSmoke039b]::Find($ProcessId, 'RAD·kit - RAD·kit') # Revit captions a TaskDialog '{title} - {title}'
        if ($h -ne [IntPtr]::Zero -and $h -ne $Not) { return $h }
        Start-Sleep -Milliseconds 300
    }
    throw "No RAD·kit dialog within $Seconds s. Visible windows: $([RadKitSmoke039b]::Titles($ProcessId))"
}

function Get-Smoke039Text([IntPtr]$Dialog) {
    $ae = [System.Windows.Automation.AutomationElement]
    ($ae::FromHandle($Dialog).FindAll([System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.PropertyCondition]::new($ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::Text)) |
        ForEach-Object { $_.Current.Name } | Where-Object { $_ }) -join ' | '
}

@(
    @{
        Id    = '039-1'
        Title = 'About shows the versions; Copy Diagnostics copies the report and saves it in the logs folder'
        Run   = {
            param($Paths, $Configuration, $Result)
            Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
            $ae = [System.Windows.Automation.AutomationElement]
            $session = $null
            $saved = $null
            try {
                $session = Start-SmokeRevit -Paths $Paths
                Add-SmokeCheck -Result $Result -Name 'Revit got ready' -Passed ($session.State -eq 'Ready') -Seen $session.State
                if ($session.State -ne 'Ready') { return }
                $revitPid = [uint32]$session.Process.Id
                $main = $ae::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children,
                    [System.Windows.Automation.PropertyCondition]::new($ae::ProcessIdProperty, $session.Process.Id)) |
                    Where-Object { $_.Current.Name -like 'Autodesk Revit*' } | Select-Object -First 1
                $buttons = { param($root) $root.FindAll([System.Windows.Automation.TreeScope]::Descendants,
                        [System.Windows.Automation.PropertyCondition]::new($ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)) }

                (& $buttons $main | Where-Object { $_.Current.Name -eq 'RAD·kit' } | Select-Object -First 1).
                    GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
                Start-Sleep -Seconds 2
                $about = & $buttons $main | Where-Object { $_.Current.Name -eq 'About' } | Select-Object -First 1
                if (-not $about) { throw "No About button." }
                $smoke039Jobs.Add((Start-ThreadJob -ArgumentList $about -ScriptBlock {
                            param($b) $b.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke() }))

                $dialog = Wait-Smoke039Dialog $revitPid; Start-Sleep -Seconds 1
                $aboutText = Get-Smoke039Text $dialog
                Add-SmokeCheck -Result $Result -Name 'About names the Revit and .NET versions' `
                    -Passed ($aboutText -match "Revit $($Paths.Year)" -and $aboutText -match '\.NET \d+\.') -Seen $aboutText
                $clicked = [RadKitSmoke039b]::ClickButtonStarting($dialog, 'Copy Diagnostics')
                Add-SmokeCheck -Result $Result -Name 'About offers Copy Diagnostics' -Passed $clicked -Seen "clicked: $clicked"
                if (-not $clicked) { [void][RadKitSmoke039b]::ClickButtonStarting($dialog, 'Close'); return }

                $outcome = Wait-Smoke039Dialog $revitPid -Not $dialog; Start-Sleep -Seconds 1
                $outcomeText = Get-Smoke039Text $outcome
                [void][RadKitSmoke039b]::ClickButtonStarting($outcome, 'Close'); Start-Sleep -Seconds 1
                Add-SmokeCheck -Result $Result -Name 'the report is on the clipboard and saved' `
                    -Passed ($outcomeText -match 'is on the clipboard' -and $outcomeText -match 'It is saved to') -Seen $outcomeText

                $saved = [regex]::Match($outcomeText, 'It is saved to (.+?\.txt)\.').Groups[1].Value
                $report = if ($saved -and (Test-Path -LiteralPath $saved)) { [IO.File]::ReadAllText($saved) } else { '' }
                $expected = @('Core: ', "Revit: $($Paths.Year)", "Revit year: $($Paths.Year)", 'Modules: ', 'command: ', 'link: ',
                    'availability: ', '== Recent unloads', '== Recent warnings and errors', '== Core updates')
                $missing = @($expected | Where-Object { -not $report.Contains($_) })
                Add-SmokeCheck -Result $Result -Name 'the saved report has every section' -Passed ($report -and $missing.Count -eq 0) `
                    -Seen $(if ($report) { "missing: $($missing -join ', ')" } else { "no file at '$saved'" })
                $logLine = [regex]::Match($report, "This Revit's log file: (.+)").Groups[1].Value.Trim()
                Add-SmokeCheck -Result $Result -Name "the report names this Revit's log file" `
                    -Passed ($logLine -match '\.log$' -and (Test-Path -LiteralPath $logLine)) -Seen $logLine
                $clipboard = Get-Clipboard -Raw
                Add-SmokeCheck -Result $Result -Name 'the clipboard holds the same report' -Passed ($report -and $clipboard -eq $report) `
                    -Seen "clipboard starts: $(if ($clipboard) { $clipboard.Substring(0, [Math]::Min(40, $clipboard.Length)) })"
            }
            finally {
                if ($session) {
                    Stop-SmokeRevit -Session $session
                    Add-SmokeCheck -Result $Result -Name 'Revit closed by CloseMainWindow' -Passed (-not $session.Killed) -Seen "killed: $($session.Killed)"
                }
                $smoke039Jobs | Remove-Job -Force -ErrorAction SilentlyContinue
                $smoke039Jobs.Clear()
                if ($saved -and (Test-Path -LiteralPath $saved)) { Remove-SmokeItem $saved }
            }
        }
    }
)
