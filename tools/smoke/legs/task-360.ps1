# TASK-360's leg: Links › Open Logs Folder opens the logs folder in the file manager, on one year.
# Run: pwsh tools\smoke\Invoke-RadKitSmoke.ps1 -LegFile tools\smoke\legs\task-360.ps1 -Year 2026 (one leg, one Revit session)
# Each leg: Id, Title, and Run { param($Paths, $Configuration, $Result) }; see task-162.ps1.
# Uses task-349.ps1's session (config.huml held, the RAD·kit tab open). A menu's items can be invoked only at its first
# opening in a session (tools/smoke/README.md), so this leg is a session of its own. `explorer.exe <folder>` goes to
# whichever file manager the machine uses (Explorer, or a replacement file manager), so the window is any new
# top-level window titled after the folder, whatever its class; the leg closes it.

$null = . (Join-Path $PSScriptRoot 'task-349.ps1') # Invoke-Smoke349Session, Open-Smoke349Menu, Invoke-Smoke349Async

function Get-Smoke360FolderWindows {
    # Top-level windows titled after the logs folder ('Logs', or 'Logs - File Explorer'), from any process.
    $ae = [System.Windows.Automation.AutomationElement]
    @($ae::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, [System.Windows.Automation.Condition]::TrueCondition) |
            Where-Object { try { $_.Current.Name -like 'Logs*' } catch { $false } })
}

@(
    @{
        Id    = '360-1'
        Title = 'Links › Open Logs Folder opens the logs folder in the file manager'
        Run   = {
            param($Paths, $Configuration, $Result)
            Invoke-Smoke349Session $Paths $Result {
                param($Session, $Main, $RevitPid, $Result)
                $links = Open-Smoke349Menu $Main $Session.Process.Id 'Links'
                $before = @(Get-Smoke360FolderWindows | ForEach-Object { $_.Current.NativeWindowHandle })
                $logLines = @(Get-SmokeSessionLog $Session).Count
                Invoke-Smoke349Async ($links | Where-Object { $_.Current.Name -eq 'Open Logs Folder' } | Select-Object -First 1)

                $opened = @(); $window = $null
                $deadline = (Get-Date).AddSeconds(20)
                do {
                    Start-Sleep -Seconds 1
                    $opened = @(Get-SmokeSessionLog $Session | Select-Object -Skip $logLines) -match 'Folders: opened'
                    $window = Get-Smoke360FolderWindows | Where-Object { $_.Current.NativeWindowHandle -notin $before } | Select-Object -First 1
                } until (($opened.Count -gt 0 -and $window) -or (Get-Date) -gt $deadline)

                Add-SmokeCheck -Result $Result -Name "the log says the logs folder opened" `
                    -Passed ($opened.Count -gt 0 -and "$opened" -match '\\Logs') -Seen "$(($opened | ForEach-Object { $_.Trim() }) -join ' ')"
                $title = if ($window) { "$($window.Current.Name) ($($window.Current.ClassName))" } else { '(no new window titled Logs)' }
                Add-SmokeCheck -Result $Result -Name 'a new file-manager window shows the Logs folder' -Passed ($null -ne $window) -Seen $title
                if ($window) { $window.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close() }
            }
        }
    }
)
