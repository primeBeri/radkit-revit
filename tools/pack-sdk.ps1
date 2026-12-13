# Packs (and optionally publishes) the RAD·kit NuGet packages (MV-10, TASK-034):
#   RadKit.Revit.SDK + RadKit.Revit.SDK.Testing, one pair per Revit year, and RadKit.Revit.Templates (TASK-035), once:
#   one template package serves every year, so its version is the plain {Version}.
# PackageVersion = {RevitYear}.{Version} (e.g. 2026.0.9.0) — scheme documented in
# docs/conventions/versioning.md.
#
#   pwsh tools/pack-sdk.ps1                       # pack 2025, 2026 + 2027 into artifacts/packages
#   pwsh tools/pack-sdk.ps1 -RevitYears 2026      # one year only
#   pwsh tools/pack-sdk.ps1 -Publish              # pack + push to nuget.org
#                                                 # (API key from NUGET_API_KEY env var)
#
# The release path is the "Release" GitHub Actions workflow (.github/workflows/release.yml, TASK-128), which checks,
# tags and then pushes with nuget.org Trusted Publishing (OIDC — no stored API key). -Publish here is the CLI
# fallback (for example, finishing a release whose push failed), run from a checkout of the release's tag.
param(
    [int[]]$RevitYears = @(2025, 2026, 2027),
    [string]$Output,
    [switch]$Publish,
    [string]$Source = 'https://api.nuget.org/v3/index.json'
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
if (-not $Output) { $Output = Join-Path $repoRoot 'artifacts\packages' }

$projects = @(
    (Join-Path $repoRoot 'src\RadKit.Revit.SDK\RadKit.Revit.SDK.csproj'),
    (Join-Path $repoRoot 'src\RadKit.Revit.SDK.Testing\RadKit.Revit.SDK.Testing.csproj')
)

foreach ($year in $RevitYears) {
    $config = "Release R$($year - 2000)"
    Write-Host "=== Pack Revit $year ($config) ===" -ForegroundColor Cyan
    foreach ($proj in $projects) {
        dotnet restore $proj /p:RevitYear=$year --locked-mode
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
        dotnet pack $proj -c $config --no-restore -o $Output
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
}

# The dotnet new templates: year-independent, packed once. They write {Version} into the generated repository's SDK
# reference, so they are always published with the SDK packages of the same version. Their default --years is every
# year: with -RevitYears for fewer, a generated repository restores SDK packages this run did not pack.
$template = Join-Path $repoRoot 'src\RadKit.Revit.Templates\RadKit.Revit.Templates.csproj'
Write-Host '=== Pack the module templates (every year) ===' -ForegroundColor Cyan
if (@($RevitYears).Count -lt 3) { Write-Warning "The templates default to every Revit year; only $($RevitYears -join ', ') of the SDK packages were packed." }
dotnet restore $template --locked-mode
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet pack $template -c Release --no-restore -o $Output
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Get-ChildItem $Output -Filter *.nupkg | ForEach-Object { Write-Host "packed: $($_.Name)" }

if ($Publish) {
    if (-not $env:NUGET_API_KEY) { throw 'pack-sdk: -Publish requires the NUGET_API_KEY environment variable.' }
    foreach ($pkg in Get-ChildItem $Output -Filter *.nupkg) {
        # --skip-duplicate makes re-runs idempotent (an already-published version is not an error).
        dotnet nuget push $pkg.FullName --source $Source --api-key $env:NUGET_API_KEY --skip-duplicate
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
}
