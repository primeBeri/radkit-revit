# Runs the RAD·kit test suite and prints a concise pass/fail summary.
# No Revit install required — Revit API references are NuGet reference assemblies (TASK-080).
# Optional: -Configuration "Debug R25" runs the suite against the Revit 2025 package surface
# (MV-02, TASK-089); default Debug targets the current RevitYear (2026).
param([string]$Configuration = 'Debug')
$proj = Join-Path $PSScriptRoot '..\src\RadKit.Revit.SDK.Tests\RadKit.Revit.SDK.Tests.csproj'
# TASK-138: xunit.v3 on Microsoft.Testing.Platform (root global.json selects MTP) — MTP-mode syntax
# (--project; MTP options directly, no '--'). --hangdump: a test that wedges (e.g. an ALC that never
# collects) writes a dump under TestResults and the run exits 7 instead of hanging the loop.
# dotnet test reads global.json from the CURRENT DIRECTORY, so run from the repo root whatever the caller's cwd.
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $output = dotnet test --project $proj -c $Configuration --hangdump --hangdump-timeout 2m 2>&1
    $testExit = $LASTEXITCODE
} finally { Pop-Location }
$result = $output | Select-String -Pattern 'Passed!|Failed!|failed|error|total:|succeeded:|skipped:|hang'
Write-Host "=== Test Result ==="
$result
if ($null -eq $testExit -or $testExit -ne 0) { exit ($testExit ?? 1) }
