# TASK-162's start-up update legs (restart-path rollback, one apply transaction, backup kept until Active).
# Leg 6, "Core startup complete" with every step succeeded, is checked on every start (Invoke-SmokeSession).
# Each leg: Id, Title, and Run { param($Paths, $Configuration, $Result) }. The runner dot-sources this file, so
# the variables below stay in scope for Run, and cleans up after each leg.

# The Happy fixture's id as Core's outcome lines quote it ("The update of '<id>' from X to Y was ...").
$happy = "'radkit\.test\.happy-fixture'"

# A panel only the installed (restored) version has: a resource link needs no command class in the fixture.
$restoredRibbon = @'
ribbon::
  - ::
    tab: "RAD·kit"
    panels::
      - ::
        name: "Smoke Restored"
        order: 950
        buttons::
          - ::
            type: "resource-link"
            name: "SmokeLink"
            text: "Smoke"
            tooltip: "TASK-217 smoke fixture"
            url: "https://example.com/"
'@

@(
    @{
        Id    = '162-1'
        Title = 'OnRevitStartup throws after a start-up update: rolled back, quarantined, nothing left'
        Run   = {
            param($Paths, $Configuration, $Result)
            $since = Get-Date
            Install-SmokeFixture -Paths $Paths -Configuration $Configuration -Fixture Happy -Version '1.0.0' | Out-Null
            Publish-SmokeStagedUpdate -Paths $Paths -Configuration $Configuration -Fixture Happy -Version '1.0.1' -Marker 'throw-on-startup' | Out-Null
            $run = Invoke-SmokeSession -Paths $Paths -Result $Result
            Test-SmokeLog -Result $Result -Log $run.Log -Name 'the update 1.0.0 -> 1.0.1 is rolled back' -Pattern "$happy from 1\.0\.0 to 1\.0\.1 was rolled back"
            $v = Get-InstalledSmokeVersion -Paths $Paths -Fixture Happy
            Add-SmokeCheck -Result $Result -Name 'version 1.0.0 is installed' -Passed ($v -eq '1.0.0') -Seen "installed: $v"
            $q = @(Get-SmokeQuarantine -Paths $Paths -Fixture Happy -Since $since)
            Add-SmokeCheck -Result $Result -Name 'the failed content is quarantined' -Passed ($q.Count -ge 1) -Seen "$($q.Count) quarantine entr(y/ies)"
            Test-SmokeNoLeftovers -Result $Result -Paths $Paths

        }
    }
    @{
        Id    = '162-2'
        Title = 'OnLoad throws after a start-up update: rolled back before the ribbon, which is built once'
        Run   = {
            param($Paths, $Configuration, $Result)
            Install-SmokeFixture -Paths $Paths -Configuration $Configuration -Fixture Happy -Version '1.0.3' | Out-Null
            # The Throwing fixture (OnLoad throws) staged as version 1.0.4 of the Happy fixture.
            Publish-SmokeStagedUpdate -Paths $Paths -Configuration $Configuration -Fixture Throwing -PoseAs Happy -Version '1.0.4' | Out-Null
            $run = Invoke-SmokeSession -Paths $Paths -Result $Result
            $rolledBack = "$happy from 1\.0\.3 to 1\.0\.4 was rolled back"
            Test-SmokeLog -Result $Result -Log $run.Log -Name 'the update 1.0.3 -> 1.0.4 is rolled back' -Pattern $rolledBack
            Test-SmokeLog -Result $Result -Log $run.Log -Name 'the restored 1.0.3 loads' -Pattern 'Module loaded: radkit\.test\.happy-fixture v1\.0\.3'
            Test-SmokeLog -Result $Result -Log $run.Log -Name 'the ribbon is built once' -Pattern 'RibbonBuilder\.BuildAll: ' -Count 1
            $rollbackAt = Get-SmokeLogIndex -Log $run.Log -Pattern $rolledBack
            $ribbonAt = Get-SmokeLogIndex -Log $run.Log -Pattern 'RibbonBuilder\.BuildAll: '
            Add-SmokeCheck -Result $Result -Name 'the rollback comes before the ribbon is built' `
                -Passed ($rollbackAt -ge 0 -and $ribbonAt -gt $rollbackAt) -Seen "rollback at line $rollbackAt, ribbon at line $ribbonAt"
            $v = Get-InstalledSmokeVersion -Paths $Paths -Fixture Happy
            Add-SmokeCheck -Result $Result -Name 'version 1.0.3 is installed' -Passed ($v -eq '1.0.3') -Seen "installed: $v"
            Test-SmokeNoLeftovers -Result $Result -Paths $Paths

        }
    }
    @{
        Id    = '162-3'
        Title = 'A good start-up update: applied, kept, its backup removed'
        Run   = {
            param($Paths, $Configuration, $Result)
            $since = Get-Date
            Install-SmokeFixture -Paths $Paths -Configuration $Configuration -Fixture Happy -Version '1.0.0' | Out-Null
            Publish-SmokeStagedUpdate -Paths $Paths -Configuration $Configuration -Fixture Happy -Version '1.0.3' | Out-Null
            $run = Invoke-SmokeSession -Paths $Paths -Result $Result
            Test-SmokeLog -Result $Result -Log $run.Log -Name 'the update 1.0.0 -> 1.0.3 is applied' -Pattern "$happy from 1\.0\.0 to 1\.0\.3 was applied"
            Test-SmokeLog -Result $Result -Log $run.Log -Name 'it is not rolled back' -Pattern "$happy.*was rolled back" -Absent
            $v = Get-InstalledSmokeVersion -Paths $Paths -Fixture Happy
            Add-SmokeCheck -Result $Result -Name 'version 1.0.3 is installed' -Passed ($v -eq '1.0.3') -Seen "installed: $v"
            $q = @(Get-SmokeQuarantine -Paths $Paths -Fixture Happy -Since $since)
            Add-SmokeCheck -Result $Result -Name 'nothing is quarantined' -Passed ($q.Count -eq 0) -Seen "$($q.Count) quarantine entr(y/ies)"
            Test-SmokeNoLeftovers -Result $Result -Paths $Paths

        }
    }
    @{
        Id    = '162-4'
        Title = 'Revit dies before the update is confirmed: the next start restores the previous version'
        Run   = {
            param($Paths, $Configuration, $Result)
            Install-SmokeFixture -Paths $Paths -Configuration $Configuration -Fixture Happy -Version '1.0.3' | Out-Null
            Publish-SmokeStagedUpdate -Paths $Paths -Configuration $Configuration -Fixture Happy -Version '1.0.4' -Marker 'fail-fast-on-startup' | Out-Null

            $crash = Start-SmokeRevit -Paths $Paths -ExpectCrash
            try {
                Add-SmokeCheck -Result $Result -Name "start 1: Revit ends in the fixture's FailFast" -Passed ($crash.State -eq 'Crashed') -Seen "state: $($crash.State)"
            }
            finally {
                Stop-SmokeRevit -Session $crash
                Stop-SmokeCrashReporter -Session $crash
                $crash.Notes | ForEach-Object { $Result.Notes.Add("start 1: $_") }
            }
            $files = Get-SmokeUpdateFiles -Paths $Paths -Fixture Happy
            Add-SmokeCheck -Result $Result -Name 'start 1: the journal and the backup are kept' `
                -Passed ([bool]$files.Journal -and $files.Backups.Count -gt 0) -Seen "journal: $([bool]$files.Journal), backups: $($files.Backups.Count)"

            $run = Invoke-SmokeSession -Paths $Paths -Result $Result -Label 'start 2'
            Test-SmokeLog -Result $Result -Log $run.Log -Name 'start 2: the unconfirmed update is rolled back' `
                -Pattern "$happy from 1\.0\.3 to 1\.0\.4 was rolled back \(Revit stopped before the update was confirmed\)"
            $v = Get-InstalledSmokeVersion -Paths $Paths -Fixture Happy
            Add-SmokeCheck -Result $Result -Name 'start 2: version 1.0.3 is restored' -Passed ($v -eq '1.0.3') -Seen "installed: $v"
            Test-SmokeNoLeftovers -Result $Result -Paths $Paths -Label 'start 2'

        }
    }
    @{
        Id    = '162-5'
        Title = 'The restored version has a panel the failed one lacked: the rollback builds it at once'
        Run   = {
            param($Paths, $Configuration, $Result)
            Install-SmokeFixture -Paths $Paths -Configuration $Configuration -Fixture Happy -Version '1.0.3' -Ribbon $restoredRibbon | Out-Null
            Publish-SmokeStagedUpdate -Paths $Paths -Configuration $Configuration -Fixture Happy -Version '1.0.4' -Marker 'throw-on-startup' | Out-Null

            # The rollback runs during OnStartup, when panels can still be created (TASK-310).
            $run1 = Invoke-SmokeSession -Paths $Paths -Result $Result -Label 'start 1' -ReadTab 'RAD·kit'
            Test-SmokeLog -Result $Result -Log $run1.Log -Name 'start 1: rolled back' `
                -Pattern "$happy from 1\.0\.3 to 1\.0\.4 was rolled back"
            Test-SmokeLog -Result $Result -Log $run1.Log -Name 'start 1: no restart is asked for' -Pattern 'appears only after a Revit restart' -Absent
            Add-SmokeCheck -Result $Result -Name 'start 1: the ribbon is readable (Core panel present)' -Passed (@($run1.Panels) -contains 'Core') -Seen "panels: $(@($run1.Panels) -join ', ')"
            Add-SmokeCheck -Result $Result -Name 'start 1: the restored panel is present' -Passed (@($run1.Panels) -contains 'Smoke Restored') -Seen "panels: $(@($run1.Panels) -join ', ')"

            $run2 = Invoke-SmokeSession -Paths $Paths -Result $Result -Label 'start 2' -ReadTab 'RAD·kit'
            Add-SmokeCheck -Result $Result -Name 'start 2: the restored panel is present' -Passed (@($run2.Panels) -contains 'Smoke Restored') -Seen "panels: $(@($run2.Panels) -join ', ')"
            $v = Get-InstalledSmokeVersion -Paths $Paths -Fixture Happy
            Add-SmokeCheck -Result $Result -Name 'version 1.0.3 is installed' -Passed ($v -eq '1.0.3') -Seen "installed: $v"
        }
    }
)
