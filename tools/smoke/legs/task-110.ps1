# TASK-110's legs (TASK-234): the release bundle installed per user, a missing config.huml rewritten with the
# year-scoped default while another year runs beside it, and developer-mode reload. These three change user files:
# each moves what it changes aside (Save-SmokeHeld) and puts it back (Restore-SmokeHeld), and every run restores
# anything a killed run left held. RC-10, RC-13 and RC-50.
# Run: pwsh tools\smoke\Invoke-RadKitSmoke.ps1 -LegFile tools\smoke\legs\task-110.ps1
# 110-A needs the bundle: pwsh tools\pack-bundle.ps1 first (it builds every year).
# Each leg: Id, Title, and Run { param($Paths, $Configuration, $Result) }; see task-162.ps1.

$legRepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$legConfig = Join-Path $env:APPDATA 'RadKit\Revit\config.huml'

@(
    @{
        Id    = '110-A'
        Title = 'The per-user bundle starts on its own: Core from the bundle, the year''s Modules scanned, the Core panel shown'
        Run   = {
            param($Paths, $Configuration, $Result)
            $bundle = Join-Path $legRepoRoot 'artifacts\bundle\RADkit.bundle'
            $installed = Join-Path $env:APPDATA 'Autodesk\ApplicationPlugins\RADkit.bundle'
            if (-not (Test-Path -LiteralPath (Join-Path $bundle 'PackageContents.xml'))) {
                Add-SmokeCheck -Result $Result -Name 'the bundle is built (pwsh tools\pack-bundle.ps1)' -Passed $false -Seen "no $bundle"
                return
            }
            if (Test-Path -LiteralPath $installed) {
                # Never moved: it is the user's own install. The leg needs the dev add-in alone beside its copy.
                Add-SmokeCheck -Result $Result -Name 'no RADkit.bundle is installed for this user already' -Passed $false -Seen $installed
                return
            }
            $held = Save-SmokeHeld -Path (Join-Path $Paths.Addins 'RadKit.addin')
            try {
                Copy-Item -LiteralPath $bundle -Destination $installed -Recurse
                $session = Start-SmokeRevit -Paths $Paths
                try {
                    $core = @($session.Process.Modules | Where-Object ModuleName -eq 'RadKit.Revit.Core.dll' | ForEach-Object FileName)
                    $panels = if ($session.State -eq 'Ready') { Get-SmokeRibbonPanel -Session $session -Tab 'RAD·kit' } else { $null }
                }
                finally { Stop-SmokeRevit -Session $session }
                $log = @(Get-SmokeSessionLog $session)
                $session.Notes | ForEach-Object { $Result.Notes.Add("bundle: $_") }
                Add-SmokeCheck -Result $Result -Name 'the dev add-in was held aside' -Passed $held -Seen (Join-Path $Paths.Addins 'RadKit.addin')
                Add-SmokeCheck -Result $Result -Name 'Revit got ready and closed by CloseMainWindow' `
                    -Passed ($session.State -eq 'Ready' -and -not $session.Killed) -Seen "state: $($session.State), killed: $($session.Killed)"
                Test-SmokeStartup -Result $Result -Log $log -Label 'bundle'
                $expected = "\ApplicationPlugins\RADkit.bundle\Contents\$($Paths.Year)\"
                Add-SmokeCheck -Result $Result -Name 'Core runs from the bundle''s folder for this year' `
                    -Passed ($core.Count -eq 1 -and $core[0].Contains($expected, [StringComparison]::OrdinalIgnoreCase)) -Seen ($core -join '; ')
                Test-SmokeLog -Result $Result -Log $log -Name 'the loader scans this year''s Modules folder' `
                    -Pattern "Loading modules from .*\\RadKit\\Revit\\$($Paths.Year)\\Modules"
                Add-SmokeCheck -Result $Result -Name 'the RAD·kit tab shows the Core panel' -Passed (@($panels) -contains 'Core') -Seen (@($panels) -join ', ')
            }
            finally {
                Remove-SmokeItem $installed
                [void](Restore-SmokeHeld)
            }
            Add-SmokeCheck -Result $Result -Name 'afterwards: the dev add-in is back, the bundle gone' `
                -Passed ((Test-Path -LiteralPath (Join-Path $Paths.Addins 'RadKit.addin')) -eq $held -and -not (Test-Path -LiteralPath $installed)) `
                -Seen "add-in: $(Test-Path -LiteralPath (Join-Path $Paths.Addins 'RadKit.addin')), bundle: $(Test-Path -LiteralPath $installed)"
        }
    }
    @{
        Id    = '110-B'
        Title = 'A missing config.huml is rewritten with the {year} default; another year beside it scans its own Modules into its own log'
        Run   = {
            param($Paths, $Configuration, $Result)
            $hash = if (Test-Path -LiteralPath $legConfig) { (Get-FileHash -LiteralPath $legConfig).Hash } else { $null }
            $otherYear = 2025, 2026, 2027 | Where-Object { $_ -ne $Paths.Year -and (Test-Path -LiteralPath (Get-SmokePaths -Year $_).Revit) } |
                Select-Object -First 1
            [void](Save-SmokeHeld -Path $legConfig)
            $first = $null; $second = $null
            try {
                $first = Start-SmokeRevit -Paths $Paths
                $written = if (Test-Path -LiteralPath $legConfig) { Get-Content -LiteralPath $legConfig -Raw } else { '' }
                if ($otherYear -and $first.State -eq 'Ready') {
                    # The other year runs whatever RAD·kit is deployed for it.
                    $second = Start-SmokeRevit -Paths (Get-SmokePaths -Year $otherYear) -AllowOtherRevit
                    $together = $second.State -eq 'Ready' -and -not $first.Process.HasExited
                }
            }
            finally {
                if ($second) { Stop-SmokeRevit -Session $second }
                if ($first) { Stop-SmokeRevit -Session $first }
                [void](Restore-SmokeHeld)
                if (-not $hash) { Remove-SmokeItem $legConfig } # there was none: drop the one Core wrote
            }
            $log = @(Get-SmokeSessionLog $first)
            Add-SmokeCheck -Result $Result -Name 'Revit got ready and closed by CloseMainWindow' `
                -Passed ($first.State -eq 'Ready' -and -not $first.Killed) -Seen "state: $($first.State), killed: $($first.Killed)"
            Test-SmokeStartup -Result $Result -Log $log -Label 'default config'
            Add-SmokeCheck -Result $Result -Name 'config.huml was rewritten with modules-directory holding {year}' `
                -Passed ($written -match 'modules-directory:\s*".*\{year\}.*"') -Seen (($written -split "`n" | Where-Object { $_ -match 'modules-directory' }) -join '')
            Test-SmokeLog -Result $Result -Log $log -Name 'the loader scans this year''s Modules folder' `
                -Pattern "Loading modules from .*\\RadKit\\Revit\\$($Paths.Year)\\Modules"
            if ($otherYear) {
                $other = @(Get-SmokeSessionLog $second)
                Add-SmokeCheck -Result $Result -Name "Revit $otherYear ran at the same time" -Passed ([bool]$together) -Seen "state: $($second.State)"
                Test-SmokeLog -Result $Result -Log $other -Name "Revit $otherYear scans its own Modules folder, in its own log" `
                    -Pattern "Loading modules from .*\\RadKit\\Revit\\$otherYear\\Modules"
                Test-SmokeLog -Result $Result -Log $log -Name "this year's log has no line of Revit $otherYear" -Pattern "\\RadKit\\Revit\\$otherYear\\" -Absent
            }
            else { $Result.Notes.Add('no other Revit year is installed: the side-by-side half was not run') }
            $after = if (Test-Path -LiteralPath $legConfig) { (Get-FileHash -LiteralPath $legConfig).Hash } else { $null }
            Add-SmokeCheck -Result $Result -Name 'afterwards: the user''s config.huml is as it was' -Passed ($after -eq $hash) -Seen "before $hash, after $after"
        }
    }
    @{
        Id    = '110-C'
        Title = 'Developer mode: rewriting a module''s DLL twice prompts, and each accepted prompt reloads it'
        Run   = {
            param($Paths, $Configuration, $Result)
            $hash = if (Test-Path -LiteralPath $legConfig) { (Get-FileHash -LiteralPath $legConfig).Hash } else { $null }
            $text = if ($hash) { Get-Content -LiteralPath $legConfig -Raw } else { '' }
            $text = if ($text -match '(?m)^developer-mode:') { $text -replace '(?m)^developer-mode:.*$', 'developer-mode: true' } else { $text.TrimEnd() + "`ndeveloper-mode: true`n" }
            [void](Save-SmokeHeld -Path $legConfig)
            $session = $null
            try {
                Set-Content -LiteralPath $legConfig -Value $text -Encoding utf8 -NoNewline
                $folder = Install-SmokeFixture -Paths $Paths -Configuration $Configuration -Fixture Happy -Version '1.0.0'
                $dll = Join-Path $folder 'HappyFixtureModule.dll'
                $session = Start-SmokeRevit -Paths $Paths
                $loaded = 'Module loaded: radkit\.test\.happy-fixture'
                $accepted = 0
                if ($session.State -eq 'Ready') {
                    foreach ($round in 1, 2) {
                        [IO.File]::WriteAllBytes($dll, [IO.File]::ReadAllBytes($dll)) # what a rebuild does to the watcher
                        if (Invoke-SmokeDevReload -Session $session) {
                            $accepted++
                            [void](Wait-SmokeLog -Session $session -Pattern $loaded -Count (1 + $round))
                        }
                    }
                }
            }
            finally {
                if ($session) { Stop-SmokeRevit -Session $session }
                [void](Restore-SmokeHeld)
                if (-not $hash) { Remove-SmokeItem $legConfig } # there was none: drop the one this leg wrote
            }
            $log = @(Get-SmokeSessionLog $session)
            Add-SmokeCheck -Result $Result -Name 'Revit got ready and closed by CloseMainWindow' `
                -Passed ($session.State -eq 'Ready' -and -not $session.Killed) -Seen "state: $($session.State), killed: $($session.Killed)"
            Test-SmokeStartup -Result $Result -Log $log -Label 'developer mode'
            Add-SmokeCheck -Result $Result -Name 'both rewrites prompted, and each prompt was accepted' -Passed ($accepted -eq 2) -Seen "$accepted of 2"
            Test-SmokeLog -Result $Result -Log $log -Name 'the module loaded three times (start-up and two reloads)' -Pattern $loaded -Count 3
            Test-SmokeLog -Result $Result -Log $log -Name 'every unload finished' -Pattern 'did not unload within timeout' -Absent
            $after = if (Test-Path -LiteralPath $legConfig) { (Get-FileHash -LiteralPath $legConfig).Hash } else { $null }
            Add-SmokeCheck -Result $Result -Name 'afterwards: the user''s config.huml is as it was' -Passed ($after -eq $hash) -Seen "before $hash, after $after"
        }
    }
)
