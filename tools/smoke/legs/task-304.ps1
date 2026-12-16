# TASK-304's legs: a module whose module.huml did not parse at start-up (no GUID) is found by its folder once fixed. 304-1:
# developer mode reloads it when its DLL is rewritten. 304-2: its Module Management row offers Retry, which loads it and
# builds its ribbon panel, one never built this session.
# Run: pwsh tools\smoke\Invoke-RadKitSmoke.ps1 -LegFile tools\smoke\legs\task-304.ps1 -Year 2026
# Each leg: Id, Title, and Run { param($Paths, $Configuration, $Result) }; see task-162.ps1.
# config.huml is held for the leg (Save-SmokeHeld) with developer-mode: true and put back byte for byte, as 110-C does.

$leg304Config = Join-Path $env:APPDATA 'RadKit\Revit\config.huml'
$null = . (Join-Path $PSScriptRoot 'task-346.ps1') # Module Management's UI Automation helpers (Invoke-Smoke346Button, …)
$leg304Ribbon = @'
ribbon::
  - ::
    tab: "RAD·kit"
    panels::
      - ::
        name: "Smoke 304"
        order: 960
        buttons::
          - ::
            type: "resource-link"
            name: "Smoke304Link"
            text: "Smoke"
            tooltip: "TASK-304 smoke fixture"
            url: "https://example.com/"
'@

@(
    @{
        Id    = '304-1'
        Title = 'Developer mode: a module whose module.huml did not parse at start-up loads once it is fixed and its DLL rewritten'
        Run   = {
            param($Paths, $Configuration, $Result)
            $hash = if (Test-Path -LiteralPath $leg304Config) { (Get-FileHash -LiteralPath $leg304Config).Hash } else { $null }
            $text = if ($hash) { Get-Content -LiteralPath $leg304Config -Raw } else { '' }
            $text = if ($text -match '(?m)^developer-mode:') { $text -replace '(?m)^developer-mode:.*$', 'developer-mode: true' } else { $text.TrimEnd() + "`ndeveloper-mode: true`n" }
            [void](Save-SmokeHeld -Path $leg304Config)
            $session = $null
            $accepted = $false
            $huml = $null; $good = $null
            $loaded = 'Module loaded: radkit\.test\.happy-fixture'
            try {
                Set-Content -LiteralPath $leg304Config -Value $text -Encoding utf8 -NoNewline
                $folder = Install-SmokeFixture -Paths $Paths -Configuration $Configuration -Fixture Happy -Version '1.0.0'
                $huml = Join-Path $folder 'module.huml'
                $good = [IO.File]::ReadAllText($huml)
                [IO.File]::WriteAllText($huml, "%HUML v0.2.0`nguid: [`n") # no GUID can be read from it
                $dll = Join-Path $folder 'HappyFixtureModule.dll'
                $session = Start-SmokeRevit -Paths $Paths
                if ($session.State -eq 'Ready') {
                    [IO.File]::WriteAllText($huml, $good) # fixed
                    [IO.File]::WriteAllBytes($dll, [IO.File]::ReadAllBytes($dll)) # what a rebuild does to the watcher
                    $accepted = Invoke-SmokeDevReload -Session $session
                    if ($accepted) { [void](Wait-SmokeLog -Session $session -Pattern $loaded) }
                }
            }
            finally {
                if ($session) { Stop-SmokeRevit -Session $session }
                if ($good) { [IO.File]::WriteAllText($huml, $good) } # never leave a module.huml the clean-up can't read
                [void](Restore-SmokeHeld)
                if (-not $hash) { Remove-SmokeItem $leg304Config } # there was none: drop the one this leg wrote
            }
            $log = @(Get-SmokeSessionLog $session)
            Add-SmokeCheck -Result $Result -Name 'Revit got ready and closed by CloseMainWindow' `
                -Passed ($session.State -eq 'Ready' -and -not $session.Killed) -Seen "state: $($session.State), killed: $($session.Killed)"
            Test-SmokeStartup -Result $Result -Log $log -Label 'developer mode'
            Test-SmokeLog -Result $Result -Log $log -Name 'at start-up its module.huml did not parse' -Pattern 'Failed to parse module\.huml'
            Add-SmokeCheck -Result $Result -Name 'fixed and rebuilt, it raised the developer reload prompt, which was accepted' -Passed $accepted -Seen "accepted: $accepted"
            Test-SmokeLog -Result $Result -Log $log -Name 'and it loaded' -Pattern $loaded -Count 1
            $after = if (Test-Path -LiteralPath $leg304Config) { (Get-FileHash -LiteralPath $leg304Config).Hash } else { $null }
            Add-SmokeCheck -Result $Result -Name 'afterwards: the user''s config.huml is as it was' -Passed ($after -eq $hash) -Seen "before $hash, after $after"
        }
    }
    @{
        Id    = '304-2'
        Title = "A module whose module.huml did not parse at start-up: once fixed, its row's Retry loads it and builds its ribbon panel"
        Run   = {
            param($Paths, $Configuration, $Result)
            Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
            $ae = [System.Windows.Automation.AutomationElement]
            $session = $null; $huml = $null; $good = $null
            $loaded = 'Module loaded: radkit\.test\.happy-fixture'
            try {
                $folder = Install-SmokeFixture -Paths $Paths -Configuration $Configuration -Fixture Happy -Version '1.0.0' -Ribbon $leg304Ribbon
                $huml = Join-Path $folder 'module.huml'
                $good = [IO.File]::ReadAllText($huml)
                [IO.File]::WriteAllText($huml, "%HUML v0.2.0`nguid: [`n")
                $session = Start-SmokeRevit -Paths $Paths
                Add-SmokeCheck -Result $Result -Name 'Revit got ready' -Passed ($session.State -eq 'Ready') -Seen $session.State
                if ($session.State -ne 'Ready') { return }
                $before = @(Get-SmokeRibbonPanel -Session $session -Tab 'RAD·kit')
                Add-SmokeCheck -Result $Result -Name 'at start-up it has no panel' -Passed ('Smoke 304' -notin $before) -Seen ($before -join ', ')
                [IO.File]::WriteAllText($huml, $good) # fixed

                $revitPid = [uint32]$session.Process.Id
                $main = $ae::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children,
                    [System.Windows.Automation.PropertyCondition]::new($ae::ProcessIdProperty, $session.Process.Id)) |
                    Where-Object { $_.Current.Name -like 'Autodesk Revit*' } | Select-Object -First 1
                Invoke-Smoke346Button $main 'RAD·kit'; Start-Sleep -Seconds 2
                $management = $null
                for ($try = 1; $try -le 3 -and -not $management; $try++) {
                    Invoke-Smoke346Button $main 'Modules' -Async # the first click after start-up is at times lost
                    try { $management = Wait-Smoke346Window $revitPid 'Module Management' -Seconds 20 }
                    catch { if ($try -eq 3) { throw } }
                }
                Start-Sleep -Seconds 2
                $managementUi = $ae::FromHandle($management)
                $rows = Get-Smoke346Text $management
                Add-SmokeCheck -Result $Result -Name 'its row says module.huml no longer parses, fix it then press Retry' `
                    -Passed ($rows -match 'Fix it, then press Retry') -Seen $rows
                Invoke-Smoke346Button $managementUi 'Retry' -Async
                $hits = Wait-SmokeLog -Session $session -Pattern $loaded
                Add-SmokeCheck -Result $Result -Name 'Retry loaded it' -Passed ($hits -ge 1) -Seen "$hits load line(s)"
                Start-Sleep -Seconds 2
                $rows = Get-Smoke346Text $management
                Add-SmokeCheck -Result $Result -Name 'its row now names it' -Passed ($rows -match 'Happy Fixture Module') -Seen $rows
                [RadKitSmoke346]::Close($management); Start-Sleep -Seconds 2
                $after = @(Get-SmokeRibbonPanel -Session $session -Tab 'RAD·kit')
                Add-SmokeCheck -Result $Result -Name 'and its panel is on the ribbon' -Passed ('Smoke 304' -in $after) -Seen ($after -join ', ')
            }
            finally {
                if ($session) { Stop-SmokeRevit -Session $session }
                if ($good) { [IO.File]::WriteAllText($huml, $good) }
                $smoke346Jobs | Remove-Job -Force -ErrorAction SilentlyContinue
                $smoke346Jobs.Clear()
            }
            Test-SmokeLog -Result $Result -Log @(Get-SmokeSessionLog $session) -Name 'at start-up its module.huml did not parse' -Pattern 'Failed to parse module\.huml'
        }
    }
)
