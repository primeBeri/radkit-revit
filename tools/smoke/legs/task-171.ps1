# TASK-171's start-up leg: a removal left pending (a file in the module's folder was open when Remove ran) finishes
# at the next start, before the scan, so the module never loads; the start after that deletes what was removed.
# Run: pwsh tools\smoke\Invoke-RadKitSmoke.ps1 -LegFile tools\smoke\legs\task-171.ps1
# Each leg: Id, Title, and Run { param($Paths, $Configuration, $Result) }; see task-162.ps1.
# The interactive half (Remove in Module Management) is driven through UI Automation, not here.

@(
    @{
        Id    = '171-1'
        Title = 'A pending removal finishes at start-up: the module never loads, its folder goes, the next start deletes it'
        Run   = {
            param($Paths, $Configuration, $Result)
            $guid = 'a0260000-0000-0000-0000-000000000001' # the Happy fixture
            $folder = Install-SmokeFixture -Paths $Paths -Configuration $Configuration -Fixture Happy -Version '1.0.0'
            $removed = Join-Path $Paths.Staging 'removed'
            $removedExisted = Test-Path -LiteralPath $removed
            $disabledList = Join-Path (Split-Path $Paths.Staging) 'disabled-modules.txt'
            $disabledBefore = if (Test-Path -LiteralPath $disabledList) { [IO.File]::ReadAllBytes($disabledList) } else { $null }
            try {
                # What Remove leaves when the folder is held: the marker naming the folder, and the GUID kept disabled.
                New-Item -ItemType Directory $removed -Force | Out-Null
                [IO.File]::WriteAllText((Join-Path $removed "$guid.pending"), (Split-Path $folder -Leaf))
                [IO.File]::AppendAllLines($disabledList, [string[]]@($guid))

                $run = Invoke-SmokeSession -Paths $Paths -Result $Result -Label 'finish'
                Test-SmokeLog -Result $Result -Log $run.Log -Name 'the pending removal is finished at start-up' `
                    -Pattern 'Finished 1 module removal\(s\) left from an earlier session' -Count 1
                Test-SmokeLog -Result $Result -Log $run.Log -Name 'the removed module never loads' `
                    -Pattern 'Module loaded: radkit\.test\.happy-fixture' -Absent
                Add-SmokeCheck -Result $Result -Name 'its folder left Modules' -Passed (-not (Test-Path -LiteralPath $folder)) -Seen $folder
                $marker = Test-Path -LiteralPath (Join-Path $removed "$guid.pending")
                Add-SmokeCheck -Result $Result -Name 'its marker is gone' -Passed (-not $marker) -Seen "marker present: $marker"
                $listed = (Test-Path -LiteralPath $disabledList) -and ([IO.File]::ReadAllText($disabledList) -match $guid)
                Add-SmokeCheck -Result $Result -Name 'it is off the disabled list' -Passed (-not $listed) -Seen "listed: $listed"
                $moved = @(Get-ChildItem -LiteralPath $removed -Directory -Filter ($guid.Replace('-', '') + '-*') -ErrorAction SilentlyContinue)
                Add-SmokeCheck -Result $Result -Name 'its folder waits in Staging\removed' -Passed ($moved.Count -eq 1) -Seen "$($moved.Count) folder(s)"

                Invoke-SmokeSession -Paths $Paths -Result $Result -Label 'prune' | Out-Null
                $left = @(Get-ChildItem -LiteralPath $removed -Force -ErrorAction SilentlyContinue)
                Add-SmokeCheck -Result $Result -Name 'the next start deletes it' -Passed ($left.Count -eq 0) -Seen (($left | ForEach-Object Name) -join '; ')
            }
            finally {
                if ($null -ne $disabledBefore) { [IO.File]::WriteAllBytes($disabledList, $disabledBefore) }
                elseif (Test-Path -LiteralPath $disabledList) { Remove-SmokeItem $disabledList }
                Get-ChildItem -LiteralPath $removed -Filter ($guid.Replace('-', '') + '-*') -Directory -ErrorAction SilentlyContinue |
                    ForEach-Object { Remove-SmokeItem $_.FullName }
                Remove-SmokeItem (Join-Path $removed "$guid.pending")
                if (-not $removedExisted -and (Test-Path -LiteralPath $removed) -and -not (Get-ChildItem -LiteralPath $removed -Force)) {
                    Remove-SmokeItem $removed
                }
            }
        }
    }
)
