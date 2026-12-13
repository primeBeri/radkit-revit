#Requires -Version 7.0
<#
.SYNOPSIS
    Runs RAD·kit's scripted Revit smoke legs on each installed Revit year and prints PASS/FAIL per leg and year.

.DESCRIPTION
    For each year: builds and deploys that year's configuration (unless -SkipBuild), then for each leg arranges
    its state with the integration-test fixtures, starts Revit (clicking "Load Once" on the unsigned prompt),
    reads the session's log, the files and the ribbon (UI Automation), closes Revit and removes everything the
    leg made. Prints a Markdown table ready for the RC record (TASK-146), then each failed check and note.
    Close every Revit first (a leg needs Revit to itself). See tools\smoke\README.md.

.EXAMPLE
    pwsh tools\smoke\Invoke-RadKitSmoke.ps1                       # every leg on 2025, 2026 and 2027
.EXAMPLE
    pwsh tools\smoke\Invoke-RadKitSmoke.ps1 -Year 2026 -Leg 162-1,162-3 -SkipBuild
#>
param(
    [ValidateSet(2025, 2026, 2027)][int[]]$Year = @(2025, 2026, 2027),
    [string[]]$Leg = @('*'),
    [ValidateSet('Debug', 'Release')][string]$Flavour = 'Release',
    [switch]$SkipBuild,
    [string]$LegFile = (Join-Path $PSScriptRoot 'legs\task-162.ps1'),
    [string]$ReportPath)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'RadKitSmoke.psm1') -Force

# Dot-sourced: the leg file's own variables stay in scope for its Run blocks.
$allLegs = . $LegFile
$legs = @($allLegs | Where-Object { $id = $_.Id; $Leg | Where-Object { $id -like $_ } })
if ($legs.Count -eq 0) { throw "No leg in $LegFile matches '$($Leg -join ', ')'." }
$yearRow = @{ Id = 'year'; Title = 'Modules, Staging and quarantine as before the run' }

$results = [System.Collections.Generic.List[object]]::new()

# A run killed mid-leg may have left a user file held aside (TASK-234): put it back before anything else.
foreach ($restored in @(Restore-SmokeHeld)) { Write-Host "Restored $restored, held aside by an earlier run that did not finish" }
function Add-YearFailure($y, $check, $seen) {
    foreach ($l in $legs) {
        $r = New-SmokeResult -Leg $l.Id -Year $y
        Add-SmokeCheck -Result $r -Name $check -Passed $false -Seen $seen
        $results.Add($r)
    }
}

foreach ($y in $Year) {
    $paths = Get-SmokePaths -Year $y
    if (-not (Test-Path -LiteralPath $paths.Revit)) {
        foreach ($l in $legs) { $r = New-SmokeResult -Leg $l.Id -Year $y; $r.Notes.Add("Revit $y is not installed"); $results.Add($r) }
        continue
    }
    $configuration = Get-SmokeConfiguration -Year $y -Flavour $Flavour
    Write-Host "== Revit $y ($configuration)"
    try {
        if (-not $SkipBuild) { Invoke-SmokeBuild -Configuration $configuration }
        Assert-NoRevitRunning
        Assert-SmokeClean -Paths $paths
    }
    catch {
        Add-YearFailure $y 'year set-up (build, no Revit running, no fixture present)' $_.Exception.Message
        continue
    }
    $before = @(Get-SmokeFolderSnapshot -Paths $paths)

    foreach ($l in $legs) {
        Write-Host "   $($l.Id) $($l.Title)"
        $since = Get-Date
        $result = New-SmokeResult -Leg $l.Id -Year $y
        try {
            & $l.Run $paths $configuration $result
        }
        catch {
            Add-SmokeCheck -Result $result -Name 'the leg ran to its end' -Passed $false -Seen $_.Exception.Message
        }
        finally {
            # A leg that threw mid-session may leave its Revit open: end it before cleaning its files.
            foreach ($p in Get-Process Revit -ErrorAction SilentlyContinue) {
                try {
                    if ($p.StartTime -lt $since) { continue }
                    $result.Notes.Add("Revit pid $($p.Id) was still running after the leg; killed")
                    $p.Kill(); [void]$p.WaitForExit(30000)
                }
                catch { } # it ended on its own meanwhile
            }
            Clear-SmokeState -Paths $paths -Since $since
            $left = @(foreach ($name in Get-SmokeFixtureName) {
                    Get-SmokeInstalledDirectory -Paths $paths -Fixture $name
                    Get-SmokeUpdateLeftovers -Paths $paths -Fixture $name
                    Get-SmokeLoadMarkers -Paths $paths -Fixture $name
                    Get-SmokeQuarantine -Paths $paths -Fixture $name -Since $since | ForEach-Object FullName
                })
            Add-SmokeCheck -Result $result -Name 'cleanup: nothing of the leg is left' -Passed ($left.Count -eq 0) -Seen ($left -join '; ')
        }
        $failed = @($result.Checks | Where-Object { -not $_.Passed }).Count
        Write-Host ("      {0} ({1} check(s), {2} failed)" -f $(if ($failed) { 'FAIL' } else { 'PASS' }), $result.Checks.Count, $failed)
        $results.Add($result)
        if ($left.Count -gt 0) {
            # The next leg would arrange over what is left: stop this year, keep the report.
            $result.Notes.Add('cleanup left files behind: the remaining legs of this year were not run')
            break
        }
    }

    # Folders the run created and left empty (Staging, quarantine) go; then the year's folders must match.
    foreach ($folder in $paths.Quarantine, $paths.Staging) {
        if ($before -notcontains "$folder\" -and (Test-Path -LiteralPath $folder) -and -not (Get-ChildItem -LiteralPath $folder -Force)) {
            Remove-SmokeItem $folder
        }
    }
    $after = @(Get-SmokeFolderSnapshot -Paths $paths)
    $diff = @(Compare-Object $before $after | ForEach-Object { "$(if ($_.SideIndicator -eq '=>') { 'added' } else { 'gone' }): $($_.InputObject)" })
    $yearResult = New-SmokeResult -Leg $yearRow.Id -Year $y
    Add-SmokeCheck -Result $yearResult -Name 'Modules, Staging and quarantine hold what they held before' -Passed ($diff.Count -eq 0) -Seen ($diff -join '; ')
    $results.Add($yearResult)
}

# Every leg restores what it held; this is the backstop for one that could not.
foreach ($restored in @(Restore-SmokeHeld)) { Write-Warning "Restored $restored after the run: a leg left it held" }

# ----------------------------------------------------------------------------------------------- report
function Get-Verdict($r) {
    if (-not $r) { return 'not run' }
    if ($r.Checks.Count -eq 0) { return 'not run' }
    if ($r.Checks | Where-Object { -not $_.Passed }) { 'FAIL' } else { 'PASS' }
}
$lines = [System.Collections.Generic.List[string]]::new()
$lines.Add("RAD·kit smoke, $(Get-Date -Format 'yyyy-MM-dd HH:mm') ($Flavour, $(Split-Path $LegFile -Leaf))")
$lines.Add('')
$lines.Add('| Leg | ' + ($Year -join ' | ') + ' |')
$lines.Add('|---|' + (($Year | ForEach-Object { '---' }) -join '|') + '|')
foreach ($l in @($legs) + $yearRow) {
    $cells = foreach ($y in $Year) { Get-Verdict ($results | Where-Object { $_.Leg -eq $l.Id -and $_.Year -eq $y } | Select-Object -First 1) }
    $lines.Add("| $($l.Id) $($l.Title) | $($cells -join ' | ') |")
}
$problems = foreach ($r in $results) {
    foreach ($c in $r.Checks | Where-Object { -not $_.Passed }) { "- $($r.Year) $($r.Leg): $($c.Name) - seen: $($c.Seen)" }
    foreach ($n in $r.Notes) { "- $($r.Year) $($r.Leg): note: $n" }
}
if ($problems) { $lines.Add(''); $problems | ForEach-Object { $lines.Add($_) } }

$lines | ForEach-Object { Write-Output $_ }
if ($ReportPath) { $lines | Set-Content -Path $ReportPath -Encoding utf8 }
if ($results | Where-Object { (Get-Verdict $_) -eq 'FAIL' }) { exit 1 }
