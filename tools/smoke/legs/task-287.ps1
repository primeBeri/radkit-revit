# TASK-287's leg: a rollback that cannot finish at start-up (a file in the module's folder is held open) leaves its
# journal open, and the module must not load: its folder may still hold the unconfirmed new version. Once the file is
# released, the next start finishes the rollback and the previous version loads.
# Run: pwsh tools\smoke\Invoke-RadKitSmoke.ps1 -LegFile tools\smoke\legs\task-287.ps1
# Each leg: Id, Title, and Run { param($Paths, $Configuration, $Result) }; see task-162.ps1.

@(
    @{
        Id    = '287-1'
        Title = 'A rollback still open keeps the module out (Error); once the file is released the next start restores the previous version'
        Run   = {
            param($Paths, $Configuration, $Result)
            $guid = 'a0260000-0000-0000-0000-000000000001' # the Happy fixture
            $since = Get-Date
            # What a start-up update that failed leaves: the new version (1.0.1) in place, the previous one (1.0.0) as
            # the backup, and the journal at rolling-back. Staged content is gone (the swap consumed it).
            $folder = Install-SmokeFixture -Paths $Paths -Configuration $Configuration -Fixture Happy -Version '1.0.1'
            New-Item -ItemType Directory $Paths.Staging -Force | Out-Null
            $backup = Join-Path $Paths.Staging ($guid.Replace('-', '') + '.backup-1')
            Copy-SmokeFixture -Fixture Happy -Configuration $Configuration -Destination $backup -Version '1.0.0'
            $journal = Join-Path $Paths.Staging "$guid.journal"
            [IO.File]::WriteAllLines($journal, [string[]]@(
                    "guid=$guid", 'id=radkit.test.happy-fixture', "target=$folder", "backup=$backup",
                    "staged=$(Join-Path $Paths.Staging $guid)", 'had-previous=true', 'from-version=1.0.0', 'to-version=1.0.1',
                    'step=begin', 'step=backup-done', 'step=swap-done', 'step=rolling-back'))

            # Held as Explorer's preview would hold it: readable by Revit, but the folder cannot be moved.
            $hold = [IO.File]::Open((Join-Path $folder 'module.huml'), 'Open', 'Read', 'Read')
            try {
                $run = Invoke-SmokeSession -Paths $Paths -Result $Result -Label 'held'
            }
            finally {
                $hold.Dispose()
            }
            Test-SmokeLog -Result $Result -Log $run.Log -Name 'held: the rollback cannot finish and keeps its journal' `
                -Pattern 'Rollback of radkit\.test\.happy-fixture could not finish; the journal is kept'
            Test-SmokeLog -Result $Result -Log $run.Log -Name 'held: the module is kept out with the rollback message' `
                -Pattern 'Failed to load module at .*smoke-HappyFixtureModule: Its update is being rolled back' -Count 1
            Test-SmokeLog -Result $Result -Log $run.Log -Name 'held: the unconfirmed version never loads' `
                -Pattern 'Module loaded: radkit\.test\.happy-fixture' -Absent
            Add-SmokeCheck -Result $Result -Name 'held: the journal is still there' -Passed (Test-Path -LiteralPath $journal) -Seen $journal

            $run = Invoke-SmokeSession -Paths $Paths -Result $Result -Label 'released'
            Test-SmokeLog -Result $Result -Log $run.Log -Name 'released: the rollback finishes' `
                -Pattern 'from 1\.0\.0 to 1\.0\.1 was rolled back'
            Test-SmokeLog -Result $Result -Log $run.Log -Name 'released: the previous version loads' `
                -Pattern 'Module loaded: radkit\.test\.happy-fixture' -Count 1
            $v = Get-InstalledSmokeVersion -Paths $Paths -Fixture Happy
            Add-SmokeCheck -Result $Result -Name 'released: version 1.0.0 is installed' -Passed ($v -eq '1.0.0') -Seen "installed: $v"
            $q = @(Get-SmokeQuarantine -Paths $Paths -Fixture Happy -Since $since)
            Add-SmokeCheck -Result $Result -Name 'released: 1.0.1 is quarantined' -Passed ($q.Count -eq 1) -Seen "$($q.Count) quarantine entr(y/ies)"
            Test-SmokeNoLeftovers -Result $Result -Paths $Paths -Label 'released'
        }
    }
)
