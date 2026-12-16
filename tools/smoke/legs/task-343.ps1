# TASK-343's leg: the Output & Log window rolls up to its title bar, and every path that brought a minimised one back
# (TASK-133) rolls it down: the ribbon button (activated), command output (Revit keeps the focus) and a failing command.
# Run: pwsh tools\smoke\Invoke-RadKitSmoke.ps1 -LegFile tools\smoke\legs\task-343.ps1
# UI Automation only (no real input): the roll-up is a toggle named "Roll up"; the window's height is read with
# GetWindowRect. It reuses task-133.ps1's helpers (window lookup, ribbon buttons, dialogs).

$null = . (Join-Path $PSScriptRoot 'task-133.ps1')

if (-not ('RadKitSmoke343' -as [type])) {
    Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices;
public static class RadKitSmoke343 {
  [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left, Top, Right, Bottom; }
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Rect r);
  [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
  // The window's height in device-independent pixels, as WPF sizes it.
  public static double Height(IntPtr h) { Rect r; GetWindowRect(h, out r); var dpi = GetDpiForWindow(h); return (r.Bottom - r.Top) * 96.0 / (dpi == 0 ? 96 : dpi); }
}
'@
}

function Set-Smoke343Rolled([IntPtr]$Window, [bool]$Up) {
    $ae = [System.Windows.Automation.AutomationElement]
    $toggle = $ae::FromHandle($Window).FindFirst([System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.PropertyCondition]::new($ae::NameProperty, 'Roll up'))
    if (-not $toggle) { throw "The Output window has no 'Roll up' toggle." }
    $pattern = $toggle.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern)
    $on = $pattern.Current.ToggleState -eq [System.Windows.Automation.ToggleState]::On
    if ($on -ne $Up) { $pattern.Toggle() }
}

# Rolled up: the 34 px title bar, with a little room for rounding.
function Test-Smoke343RolledUp([IntPtr]$Window) { [RadKitSmoke343]::Height($Window) -lt 40 }

@(
    @{
        Id    = '343-1'
        Title = 'The Output window rolls up to its title bar; the ribbon, output and a failure each roll it down'
        Run   = {
            param($Paths, $Configuration, $Result)
            Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
            $ae = [System.Windows.Automation.AutomationElement]
            $build = & dotnet build $smoke133Alpha -c $Configuration -p:RestoreLockedMode=true -v q -nologo 2>&1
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

                # 1. Open it from the ribbon and roll it up: only the title bar is left, where it was.
                & $tab 'RAD·kit'
                Invoke-Smoke133Button $main "Output`nLog"
                [void](Wait-Smoke133 { ($script:w343 = [RadKitSmoke133]::Find($revitPid, $smoke133Output)) -ne [IntPtr]::Zero })
                $window = $script:w343
                if ($window -eq [IntPtr]::Zero) { Add-SmokeCheck -Result $Result -Name 'the ribbon opens the Output window' -Passed $false -Seen 'no window'; return }
                Start-Sleep -Seconds 1
                $openHeight = [RadKitSmoke343]::Height($window)
                Set-Smoke343Rolled $window $true
                $rolled = Wait-Smoke133 { Test-Smoke343RolledUp $window } 5
                Add-SmokeCheck -Result $Result -Name 'Roll up leaves only the title bar' -Passed $rolled `
                    -Seen "height $([math]::Round($openHeight)) -> $([math]::Round([RadKitSmoke343]::Height($window)))"
                Set-Smoke343Rolled $window $false
                $down = Wait-Smoke133 { [math]::Abs([RadKitSmoke343]::Height($window) - $openHeight) -lt 2 } 5
                Add-SmokeCheck -Result $Result -Name 'Roll down brings back its height' -Passed $down `
                    -Seen "height now $([math]::Round([RadKitSmoke343]::Height($window))), was $([math]::Round($openHeight))"

                # 2. Rolled up, Revit focused, the ribbon button: rolled down and active.
                Set-Smoke343Rolled $window $true
                $rolled = Wait-Smoke133 { Test-Smoke343RolledUp $window } 5
                $main.SetFocus(); Start-Sleep -Seconds 1
                Invoke-Smoke133Button $main "Output`nLog"
                $back = Wait-Smoke133 { -not (Test-Smoke343RolledUp $window) }
                Start-Sleep -Seconds 1
                Add-SmokeCheck -Result $Result -Name 'rolled up, the ribbon button rolls it down and activates it' `
                    -Passed ($rolled -and $back -and [RadKitSmoke133]::GetForegroundWindow() -eq $window) `
                    -Seen "rolled up: $rolled, rolled down: $back, foreground: '$([RadKitSmoke133]::ForegroundTitle())'"

                # 3. Rolled up, a command that writes output: rolled down without taking the focus.
                Set-Smoke343Rolled $window $true
                $rolled = Wait-Smoke133 { Test-Smoke343RolledUp $window } 5
                & $tab 'RAD·kit Test'
                $main.SetFocus(); Start-Sleep -Seconds 1
                Invoke-Smoke133Button $main "Create`nDemo"
                $back = Wait-Smoke133 { -not (Test-Smoke343RolledUp $window) }
                Start-Sleep -Seconds 2
                $closed = [RadKitSmoke133]::CloseDialogs($revitPid)
                Add-SmokeCheck -Result $Result -Name 'rolled up, command output rolls it down without taking the focus' `
                    -Passed ($rolled -and $back -and [RadKitSmoke133]::GetForegroundWindow() -ne $window) `
                    -Seen "rolled up: $rolled, rolled down: $back, foreground: '$([RadKitSmoke133]::ForegroundTitle())'$(if ($closed) { ", closed: $closed" })"

                # 4. Rolled up, a failing command: rolled down for its traceback.
                Set-Smoke343Rolled $window $true
                $rolled = Wait-Smoke133 { Test-Smoke343RolledUp $window } 5
                $main.SetFocus(); Start-Sleep -Seconds 1
                Invoke-Smoke133Button $main "Throw`nTest"
                $back = Wait-Smoke133 { -not (Test-Smoke343RolledUp $window) }
                Start-Sleep -Seconds 2
                $closed = [RadKitSmoke133]::CloseDialogs($revitPid)
                Add-SmokeCheck -Result $Result -Name 'rolled up, a failing command rolls it down' -Passed ($rolled -and $back) `
                    -Seen "rolled up: $rolled, rolled down: $back, closed: '$closed'"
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
