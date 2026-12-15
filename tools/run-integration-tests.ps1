# Runs the RAD·kit INTEGRATION suite (in-Revit, NUnit + ricaun.RevitTest) and prints a concise
# pass/fail summary. This LAUNCHES a local Revit — it is slow (Revit cold start) and is kept
# separate from the fast headless unit loop (tools/run-tests.ps1).
#
# -Configuration "Debug R25" / "Debug R27" target Revit 2025 / 2027 (TASK-110, TASK-155): the ricaun adapter launches the Revit
# whose version matches the test assembly's RevitAPI reference, which follows the configuration's
# package pin (.claude/rules/build.md, "Integration harness year"). Default Debug = 2026.
# The sample model (src/RadKit.Revit.SDK.Testing/build/samples/) is the year's own save where there is one
# (sample-2026.rvt, sample-2027.rvt), else the 2025-format sample.rvt, which newer years upgrade in memory on every open (TASK-332).
#
# Viewer mode (no licence checkout) is enforced by the run settings SDK.Testing supplies
# (build/RadKit.InRevit.runsettings), which RadKitInRevitTests=true applies via <RunSettingsFilePath>: it
# sets RICAUN_REVITTEST_CONSOLE_PROCESS_ARGUMENTS=/viewer on the test-host environment, and the ricaun
# console appends "/viewer" to Revit's launch command. Revit 2027 has no Viewer mode and ignores the switch, so a
# 2027 run takes a licence and could save: the suite stays read-only (TASK-258). To run against a licensed Revit, set
# RunSettingsFilePath in the project to a settings file without that variable (see its header).

# KNOWN LIMITATION — manual click on first launch: RAD·kit ships UNSIGNED, so Revit 2025+ shows a
# modal "Security - Unsigned Add-In" dialog at startup. Click "Load Once" to proceed, never
# "Always Load", which is a lasting trust change; a Core rebuild changes the DLL anyway, so the
# prompt recurs each run. An unattended run clicks it with the user32 helper described in the
# revit-manual-test-checklist skill (Running it yourself, step 3), run beside this script.
#
# Each run writes a TRX to artifacts\integration\ (git-ignored) named after the configuration, the Revit
# year and the exact Revit build it ran on, e.g. integration-R25-2025-25.5.10.17-20261209T031500.trx, and
# prints that build: the RC record (TASK-110 AC#7, AC#12) needs both.
# It then checks the TRX reports each test exactly once (tools\ci\Test-InRevitTrx.ps1, TASK-354) and exits 1 if not:
# read that line before the counters.
param([string]$Configuration = 'Debug')
$proj = Join-Path $PSScriptRoot '..\src\RadKit.Revit.SDK.IntegrationTests\RadKit.Revit.SDK.IntegrationTests.csproj'

# The Revit the run launches is the configuration's RevitYear (ricaun follows the RevitAPI reference); ask
# MSBuild rather than re-deriving it, so a plain "Debug" follows Directory.Build.props' dev default.
$year = (dotnet msbuild $proj -getProperty:RevitYear "-p:Configuration=$Configuration" 2>$null | Select-Object -Last 1).Trim()
$revitExe = "C:\Program Files\Autodesk\Revit $year\Revit.exe"
$revitBuild = if (Test-Path -LiteralPath $revitExe) { (Get-Item -LiteralPath $revitExe).VersionInfo.FileVersion } else { 'not-installed' }
$resultsDir = Join-Path $PSScriptRoot '..\artifacts\integration'
New-Item -ItemType Directory -Force $resultsDir | Out-Null
$configTag = ($Configuration -replace '^\w+\s*', '') -replace '\W', ''
$trxName = "integration-$(if ($configTag) { $configTag } else { $Configuration })-$year-$revitBuild-$(Get-Date -Format 'yyyyMMddTHHmmss').trx"
# verbosity=detailed so per-test failure messages/stack traces are present in $output — the old
# minimal output hid them, so an all-tests-"Timeout 10 minutes" run (the unsigned-add-in trust
# prompt sitting unclicked — see header) printed nothing actionable.
# TASK-138: the root global.json selects Microsoft.Testing.Platform; ricaun.RevitTest is a VSTest
# adapter. The nested src/RadKit.Revit.SDK.IntegrationTests/global.json selects VSTest, and dotnet
# test reads global.json from the CURRENT DIRECTORY — so run from inside that folder.
Push-Location (Split-Path $proj)
try {
    $output = dotnet test $proj -c $Configuration --nologo --logger 'console;verbosity=detailed' `
        --logger "trx;LogFileName=$trxName" --results-directory $resultsDir 2>&1
    $testExit = $LASTEXITCODE
} finally { Pop-Location }
Write-Host "=== Integration Test Result ==="
Write-Host "Configuration: $Configuration · Revit $year build $revitBuild"
Write-Host "TRX: $(Join-Path (Resolve-Path $resultsDir) $trxName)"
# Pattern note: the detailed console logger emits "Passed <TestName> [time]" per test and a
# "Test Run Successful. / Total tests: N / Passed: N" trailer — NOT the headless runner's
# "Passed!" one-liner. The old filter missed both, so a fully green run printed (almost)
# nothing: only tests whose NAMES contain "Error" leaked through via the 'error' pattern.
$output | Select-String -Pattern 'Passed\s|Failed\s|Skipped\s|Passed!|Failed!|error|Timeout|Stack Trace|Error Message|Test Run|Total tests'
if ($output -match 'Timeout 10 minutes') {
    Write-Host ''
    Write-Host 'ALL-TESTS-TIMEOUT SIGNATURE: Revit was almost certainly blocked on the unsigned-add-in'
    Write-Host '"Security - Unsigned Add-In" dialog — re-run and click "Load Once" when Revit opens.'
}
# TASK-354: on Revit 2025 the adapter sometimes reports copies of one result in place of others, and the counters
# count the copies, so a failure can vanish. Check that each of the assembly's tests is reported exactly once.
$trxPath = Join-Path $resultsDir $trxName
$assembly = Join-Path (Split-Path $proj) "bin\$Configuration\net10.0-windows\RadKit.Revit.SDK.IntegrationTests.dll"
Write-Host ''
pwsh -NoProfile -File (Join-Path $PSScriptRoot 'ci\Test-InRevitTrx.ps1') -TrxPath $trxPath -TestAssembly $assembly
$reportExit = $LASTEXITCODE
if ($null -eq $testExit -or $testExit -ne 0) { exit ($testExit ?? 1) }
if ($reportExit -ne 0) { exit 1 }
