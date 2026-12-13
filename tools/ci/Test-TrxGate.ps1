<#
.SYNOPSIS
    TASK-152 AC#1: fails when the headless run skipped a test or ran fewer tests than the year's floor.
.DESCRIPTION
    Reads the single TRX in -ResultsDirectory (written by `dotnet test ... --report-xunit-trx`). Any result whose
    outcome is not Passed or Failed (xUnit writes a skipped test as NotExecuted) fails the gate: the suite allows no
    skipped tests (AGENTS.md). A total below the floor in test-count-floor.psd1 fails it too, which catches a test
    class that silently stopped being discovered. Failed tests are left to the test step itself.
    Exit code 0 = pass, 1 = fail; failures are written as GitHub ::error:: annotations.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ResultsDirectory,
    [Parameter(Mandatory)][int]$Year,
    [string]$FloorFile = (Join-Path $PSScriptRoot 'test-count-floor.psd1')
)
$ErrorActionPreference = 'Stop'

function Write-GateError([string]$Message) { Write-Host "::error::$Message" }

$trx = @(Get-ChildItem -Path $ResultsDirectory -Filter '*.trx' -Recurse -File)
if ($trx.Count -ne 1) {
    Write-GateError "Expected one TRX under '$ResultsDirectory', found $($trx.Count). Run the tests with --report-xunit-trx."
    exit 1
}

[xml]$doc = Get-Content -LiteralPath $trx[0].FullName -Raw
$ns = @{ t = 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010' }
$results = @(Select-Xml -Xml $doc -XPath '//t:Results/t:UnitTestResult' -Namespace $ns | ForEach-Object Node)

$floors = Import-PowerShellDataFile -LiteralPath $FloorFile
if (-not $floors.ContainsKey($Year)) {
    Write-GateError "No test-count floor for Revit $Year in $FloorFile. Add one (the count of a green run)."
    exit 1
}
$floor = [int]$floors[$Year]

$failed = $false
$notRun = @($results | Where-Object { $_.outcome -notin 'Passed', 'Failed' })
if ($notRun.Count -gt 0) {
    $failed = $true
    $names = ($notRun | Select-Object -First 10 | ForEach-Object { "$($_.testName) [$($_.outcome)]" }) -join '; '
    Write-GateError "$($notRun.Count) test(s) did not run (skipped or NotExecuted); the headless suite allows none: $names"
}

$total = $results.Count
if ($total -lt $floor) {
    $failed = $true
    Write-GateError ("Revit ${Year}: $total tests ran, below the floor of $floor. A test class may have stopped being " +
        "discovered. If tests were removed on purpose, lower the floor in tools/ci/test-count-floor.psd1 and say why in the PR.")
}

if ($failed) { exit 1 }
$note = if ($total -gt $floor) { " Raise the floor to $total in tools/ci/test-count-floor.psd1 when this merges." } else { '' }
Write-Host "Test-count gate OK for Revit ${Year}: $total tests ran, none skipped (floor $floor).$note"
exit 0
