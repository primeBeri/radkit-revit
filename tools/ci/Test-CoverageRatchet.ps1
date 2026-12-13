<#
.SYNOPSIS
    TASK-152 AC#3: fails when line coverage of any source folder drops below its recorded floor.
.DESCRIPTION
    Reads a cobertura report (`dotnet test ... --coverage --coverage-output-format cobertura`). Lines are grouped
    by folder: src/<project>/<top folder>, or src/<project>/(root) for files at the project root. Only the shipped
    projects count (RadKit.Revit.Core, .SDK, .SDK.Testing, .Bootstrap); generated files under obj/ and test fixtures
    are ignored. A line counts as covered when any class that maps it has a hit.

    A folder below its floor by more than -Tolerance percentage points fails. So does a folder with a floor that no
    longer appears (renamed or removed: update the floors). A new folder without a floor is reported, not failed.
    -Update rewrites coverage-floor.psd1 from the report (each floor rounded down to 0.1): run it on CI's coverage
    artifact, not a local run, because a few tests take machine-dependent paths.
    Exit code 0 = pass, 1 = fail; failures are written as GitHub ::error:: annotations.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$CoberturaPath,
    [string]$FloorFile = (Join-Path $PSScriptRoot 'coverage-floor.psd1'),
    [double]$Tolerance = 0.5,
    [switch]$Update
)
$ErrorActionPreference = 'Stop'

function Write-GateError([string]$Message) { Write-Host "::error::$Message" }

[xml]$doc = Get-Content -LiteralPath $CoberturaPath -Raw
$pathPattern = '(?i)[\\/]src[\\/](RadKit\.Revit\.(?:Core|SDK|SDK\.Testing|Bootstrap))[\\/](.+)$'

# file -> (line number -> covered?)
$files = @{}
foreach ($class in $doc.SelectNodes('//class')) {
    $m = [regex]::Match($class.filename, $pathPattern)
    if (-not $m.Success) { continue }
    $rest = $m.Groups[2].Value -replace '\\', '/'
    if ($rest -match '^(obj|bin)/') { continue }
    $file = "$($m.Groups[1].Value)/$rest"
    if (-not $files.ContainsKey($file)) { $files[$file] = @{} }
    foreach ($line in $class.SelectNodes('lines/line')) {
        $n = [int]$line.number
        $files[$file][$n] = [bool]$files[$file][$n] -or ([int]$line.hits -gt 0)
    }
}

# folder -> covered / valid
$folders = @{}
foreach ($file in $files.Keys) {
    $parts = $file.Split('/')
    $folder = if ($parts.Count -gt 2) { "$($parts[0])/$($parts[1])" } else { "$($parts[0])/(root)" }
    if (-not $folders.ContainsKey($folder)) { $folders[$folder] = [pscustomobject]@{ Covered = 0; Valid = 0 } }
    $folders[$folder].Valid += $files[$file].Count
    $folders[$folder].Covered += @($files[$file].Values | Where-Object { $_ }).Count
}
if ($folders.Count -eq 0) {
    Write-GateError "No RAD·kit source lines found in '$CoberturaPath'. Was the run made with --coverage?"
    exit 1
}
$percent = @{}
foreach ($f in $folders.Keys) {
    $v = $folders[$f]
    $percent[$f] = if ($v.Valid -eq 0) { 100.0 } else { 100.0 * $v.Covered / $v.Valid }
}

if ($Update) {
    $lines = @(
        '# TASK-152 AC#3: per-folder line-coverage floors, in percent (tools/ci/Test-CoverageRatchet.ps1).',
        '# Generated with -Update from a CI coverage artifact; raise floors by regenerating, never by hand-editing down.',
        '@{'
    )
    foreach ($f in ($percent.Keys | Sort-Object)) {
        $floor = [math]::Floor($percent[$f] * 10) / 10
        $lines += "    '$f' = $($floor.ToString('0.0', [cultureinfo]::InvariantCulture))"
    }
    $lines += '}'
    Set-Content -LiteralPath $FloorFile -Value $lines -Encoding utf8
    Write-Host "Wrote $($percent.Count) folder floors to $FloorFile."
    exit 0
}

$floors = Import-PowerShellDataFile -LiteralPath $FloorFile
$failed = $false
foreach ($f in ($floors.Keys | Sort-Object)) {
    if (-not $percent.ContainsKey($f)) {
        $failed = $true
        Write-GateError "Coverage folder '$f' has a floor but no lines in this run (renamed or removed?). Regenerate the floors with -Update."
        continue
    }
    $now = $percent[$f]
    $floor = [double]$floors[$f]
    if ($now -lt $floor - $Tolerance) {
        $failed = $true
        Write-GateError ("Line coverage of '$f' dropped to {0:0.0}% (floor {1:0.0}%, tolerance {2} pp). Add tests for the new or changed code in that folder. If the code is in-Revit only (it names Revit types, so the headless tier can't run it), cover it with an in-Revit test and mark the type [ExcludeFromCodeCoverage(Justification = ...)] naming that test. Never lower the floor by hand." -f $now, $floor, $Tolerance)
    }
}
foreach ($f in ($percent.Keys | Where-Object { -not $floors.ContainsKey($_) } | Sort-Object)) {
    Write-Host ("New coverage folder '$f' ({0:0.0}%) has no floor yet; add it with -Update." -f $percent[$f])
}

if ($failed) { exit 1 }
Write-Host "Coverage ratchet OK: $($floors.Count) folders at or above their floors (tolerance $Tolerance pp)."
exit 0
