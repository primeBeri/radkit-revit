<#
.SYNOPSIS
    TASK-131 AC#6: builds a fixture module the way an external repository does, against the RadKit.Revit.SDK package
    packed for one Revit year, and checks the module build plumbing's errors (RADKIT000-003) and warning (RADKIT004) on negative cases.
    TASK-182: it also packs the module's zip for that year and checks its name and entries, and RADKIT008-009.
    TASK-240: an in-Revit test project on the packed RadKit.Revit.SDK.Testing builds on its year's Revit API, and on
    another year's fails with RADKIT012.

.DESCRIPTION
    The fixture (tools/ci/fixtures/consumer-module) is copied outside the repository, so no Directory.Build.props,
    Directory.Packages.props or global.json of RAD·kit's applies. Its nuget.config maps RadKit.* to the packed feed
    only, and NUGET_PACKAGES points at a private folder, so the packed package can never be confused with nuget.org's
    copy of the same number (.claude/rules/build-release.md). Every case asserts its exit code and, for a negative,
    the one RADKIT code it expects, so a case can't pass by failing for another reason.

.EXAMPLE
    pwsh tools/pack-sdk.ps1 -RevitYears 2026 -Output artifacts/packages
    pwsh tools/ci/Test-ConsumerModule.ps1 -Year 2026 -PackageDirectory artifacts/packages
#>
param(
    [Parameter(Mandatory)][ValidateSet(2025, 2026, 2027)][int]$Year,
    [string]$PackageDirectory = (Join-Path (Split-Path $PSScriptRoot -Parent | Split-Path -Parent) 'artifacts/packages')
)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent | Split-Path -Parent
$feed = (Resolve-Path $PackageDirectory).Path

# The SDK package packed for this year, and the Revit API pins the repository builds that year with.
$sdk = @(Get-ChildItem $feed -Filter "RadKit.Revit.SDK.$Year.*.nupkg" | Where-Object Name -NotLike '*.Testing.*' | Where-Object Name -NotLike '*.snupkg')
if ($sdk.Count -ne 1) { throw "Test-ConsumerModule: expected one RadKit.Revit.SDK.$Year.*.nupkg in $feed, found $($sdk.Count). Pack it first (tools/pack-sdk.ps1 -RevitYears $Year)." }
$sdkVersion = $sdk[0].Name -replace '^RadKit\.Revit\.SDK\.' -replace '\.nupkg$'
$props = [xml](Get-Content (Join-Path $repoRoot 'Directory.Packages.props') -Raw)
function Get-RevitApiPin([int]$ForYear) {
    $group = $props.Project.ItemGroup | Where-Object { $_.Condition -eq "'`$(RevitYear)'=='$ForYear'" }
    ($group.PackageVersion | Where-Object Include -eq 'Nice3point.Revit.Api.RevitAPI').Version
}
$apiVersion = Get-RevitApiPin $Year
$otherYear = if ($Year -eq 2026) { 2025 } else { 2026 }
$otherApiVersion = Get-RevitApiPin $otherYear
Write-Host "Consumer module against RadKit.Revit.SDK $sdkVersion, Nice3point.Revit.Api $apiVersion (other year: $otherYear, $otherApiVersion)"

$work = Join-Path ([IO.Path]::GetTempPath()) "radkit-consumer-$Year-$([guid]::NewGuid().ToString('N'))"
$project = Join-Path $work 'module\ConsumerModule.csproj'
New-Item -ItemType Directory -Path $work | Out-Null
Copy-Item (Join-Path $PSScriptRoot 'fixtures/consumer-module') (Join-Path $work 'module') -Recurse
Copy-Item (Join-Path $PSScriptRoot 'fixtures/consumer-helper') (Join-Path $work 'consumer-helper') -Recurse
Copy-Item (Join-Path $PSScriptRoot 'fixtures/consumer-inrevit-tests') (Join-Path $work 'inrevit-tests') -Recurse
$testsProject = Join-Path $work 'inrevit-tests\ConsumerInRevitTests.csproj'
Set-Content -LiteralPath (Join-Path $work 'nuget.config') -Encoding utf8 -Value @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="packed" value="$feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="packed"><package pattern="RadKit.*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
"@
Add-Type -AssemblyName System.IO.Compression.FileSystem
$savedPackages = $env:NUGET_PACKAGES
$env:NUGET_PACKAGES = Join-Path $work 'packages'
$failures = 0

function Invoke-Case([string]$Case, [string]$Expect, [string[]]$Properties, [switch]$Warning, [string]$ProjectFile = $project) {
    $obj = Join-Path $work "obj-$($Case -replace '\W', '')"
    $arguments = @('build', $ProjectFile, '-nologo', '-clp:ForceNoAlign', '-c', 'Release',
        "-p:ConsumerSdkVersion=$sdkVersion", "-p:BaseIntermediateOutputPath=$obj\", "-p:OutputPath=$obj\bin\") + $Properties
    $output = & dotnet @arguments 2>&1 | Out-String
    $exit = $LASTEXITCODE
    $codes = @([regex]::Matches($output, 'error (RADKIT\d{3})') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)
    $warnings = @([regex]::Matches($output, 'warning (RADKIT\d{3})') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)
    # -Warning: the build succeeds, with exactly the expected RADKIT warning and no RADKIT error.
    $ok = if ($Warning) { $exit -eq 0 -and $codes.Count -eq 0 -and $warnings.Count -eq 1 -and $warnings[0] -eq $Expect }
          elseif ($Expect) { $exit -ne 0 -and $codes.Count -eq 1 -and $codes[0] -eq $Expect }
          else { $exit -eq 0 -and $warnings.Count -eq 0 }
    if ($ok) { Write-Host "PASS  $Case" }
    else {
        $script:failures++
        $errors = ([regex]::Matches($output, 'error [^\r\n]*') | Select-Object -First 5 | ForEach-Object Value) -join ' | '
        Write-Host "::error::Consumer module ($Year) '$Case' exited $exit with RADKIT errors [$($codes -join ', ')] and warnings [$($warnings -join ', ')]; expected $(if ($Warning) { "success with only warning $Expect" } elseif ($Expect) { "only $Expect" } else { 'success, no RADKIT warning' }). Errors: $errors"
    }
    $exit
}

try {
    $deploy = Join-Path $work 'Modules'
    $null = Invoke-Case 'builds and deploys' '' @("-p:ConsumerRevitApiVersion=$apiVersion", "-p:RadKitModulesDir=$deploy")
    $payload = Join-Path $deploy 'ConsumerModule'
    $files = @(Get-ChildItem $payload -File -Recurse -ErrorAction SilentlyContinue | ForEach-Object Name)
    $missing = @('ConsumerModule.dll', 'module.huml') | Where-Object { $_ -notin $files }
    $leaked = @($files | Where-Object { $_ -match '^(RadKit\.Revit\.SDK|RevitAPI|RevitAPIUI|Nice3point)' })
    if ($missing.Count -or $leaked.Count) {
        $failures++
        Write-Host "::error::Consumer module ($Year) payload in $payload is wrong. Missing: [$($missing -join ', ')]; contract assemblies that must stay out: [$($leaked -join ', ')]."
    } else { Write-Host "PASS  payload holds the module and its manifest, and no contract assembly ($($files -join ', '))" }

    # The restore must have taken the SDK from the packed feed, not from nuget.org's package of the same number.
    $metadata = Join-Path $env:NUGET_PACKAGES "radkit.revit.sdk/$($sdkVersion.ToLowerInvariant())/.nupkg.metadata"
    $source = if (Test-Path $metadata) { (Get-Content $metadata -Raw | ConvertFrom-Json).source } else { '(not restored)' }
    if ($source -ne $feed) {
        $failures++
        Write-Host "::error::Consumer module ($Year) restored RadKit.Revit.SDK $sdkVersion from '$source', not the packed feed '$feed'."
    } else { Write-Host "PASS  RadKit.Revit.SDK $sdkVersion came from the packed feed" }

    $noDeploy = '-p:RadKitDeployModule=false'
    $null = Invoke-Case 'RADKIT000: no Revit year' 'RADKIT000' @("-p:ConsumerRevitApiVersion=$apiVersion", '-p:RadKitSdkRevitYear=', $noDeploy)
    $null = Invoke-Case 'RADKIT001: no Revit API reference' 'RADKIT001' @('-p:ConsumerNoRevitApi=true', $noDeploy)
    $null = Invoke-Case "RADKIT002: the $otherYear Revit API" 'RADKIT002' @("-p:ConsumerRevitApiVersion=$otherApiVersion", $noDeploy)
    $null = Invoke-Case "RADKIT003: a $otherYear module on the $Year SDK" 'RADKIT003' @("-p:ConsumerRevitApiVersion=$otherApiVersion", "-p:RevitYear=$otherYear", $noDeploy)

    # RADKIT004 (TASK-188): a min-core-version below the packed SDK's major.minor warns, and the build still succeeds.
    $manifest = Join-Path $work 'module/module.huml'
    $saved = Get-Content $manifest -Raw
    Set-Content -LiteralPath $manifest -NoNewline -Value ($saved -replace '(?m)^min-core-version:.*$', 'min-core-version: "0.0.1"')
    try { $null = Invoke-Case 'RADKIT004: min-core-version below the SDK' 'RADKIT004' @("-p:ConsumerRevitApiVersion=$apiVersion", $noDeploy) -Warning }
    finally { Set-Content -LiteralPath $manifest -NoNewline -Value $saved }

    # TASK-182: the year's zip is named from module.huml (id 'consumer-module', not the AssemblyName) and holds exactly
    # the payload the deploy above mirrored.
    $packOut = Join-Path $work 'packed'
    $pack = @("-p:ConsumerRevitApiVersion=$apiVersion", '-p:RadKitPackModule=true', "-p:RadKitPackageOutputPath=$packOut", $noDeploy)
    $null = Invoke-Case 'packs its zip' '' $pack
    $zip = Join-Path $packOut "consumer-module-1.0.0-revit$Year.zip"
    if (-not (Test-Path $zip)) {
        $failures++
        $found = @(Get-ChildItem $packOut -ErrorAction SilentlyContinue | ForEach-Object Name) -join ', '
        Write-Host "::error::Consumer module ($Year) did not pack $zip. Found: [$found]."
    } else {
        $archive = [IO.Compression.ZipFile]::OpenRead($zip)
        try { $entries = @($archive.Entries | Where-Object Name | ForEach-Object { $_.FullName -replace '\\', '/' } | Sort-Object) }
        finally { $archive.Dispose() }
        $expected = @(Get-ChildItem $payload -File -Recurse | ForEach-Object { [IO.Path]::GetRelativePath($payload, $_.FullName) -replace '\\', '/' } | Sort-Object)
        if (Compare-Object $entries $expected) {
            $failures++
            Write-Host "::error::Consumer module ($Year) zip entries [$($entries -join ', ')] differ from the deploy payload [$($expected -join ', ')]."
        } else { Write-Host "PASS  $(Split-Path $zip -Leaf) holds exactly the deploy payload ($($entries -join ', '))" }
    }

    # TASK-240: an in-Revit test project's RevitAPI year must be its SDK.Testing package's year (RADKIT012): ricaun launches
    # the year of the RevitAPI reference, and the package carries its own year's references.
    $null = Invoke-Case 'in-Revit tests on their own year' '' @("-p:ConsumerRevitApiVersion=$apiVersion") -ProjectFile $testsProject
    $null = Invoke-Case "RADKIT012: in-Revit tests on the $otherYear Revit API" 'RADKIT012' `
        @("-p:ConsumerRevitApiVersion=$otherApiVersion") -ProjectFile $testsProject
    $null = Invoke-Case 'in-Revit tests: RadKitSkipRevitApiCheck skips RADKIT012' '' `
        @("-p:ConsumerRevitApiVersion=$otherApiVersion", '-p:RadKitSkipRevitApiCheck=true') -ProjectFile $testsProject

    # A private dependency built for this year goes into the zip with the .deps.json (AC#2); one built against another
    # year's Revit API fails the pack with RADKIT008 (the pack-bundle.ps1 check).
    function Build-Helper([string]$RevitApiVersion, [string]$Name) {
        $bin = Join-Path $work $Name
        # Deterministic, as module-csproj.md asks of a dependency built elsewhere (TASK-280): outside git, a PathMap
        # covering the work folder; otherwise the pack refuses its DLL (RADKIT011).
        $helperOutput = & dotnet build (Join-Path $work 'consumer-helper/ConsumerHelper.csproj') -nologo -c Release `
            "-p:ConsumerHelperRevitApiVersion=$RevitApiVersion" "-p:BaseIntermediateOutputPath=$bin-obj\" -o $bin `
            -p:ContinuousIntegrationBuild=true "-p:PathMap=$work\=/_/" 2>&1 | Out-String
        if ($LASTEXITCODE -ne 0) { throw "Test-ConsumerModule: the helper fixture did not build: $helperOutput" }
        Join-Path $bin 'ConsumerHelper.dll'
    }
    $sameYearHelper = Build-Helper $apiVersion 'helper-same'
    $withHelper = Join-Path $work 'packed-helper'
    $null = Invoke-Case 'packs a private dependency' '' @("-p:ConsumerRevitApiVersion=$apiVersion", '-p:RadKitPackModule=true',
        "-p:RadKitPackageOutputPath=$withHelper", "-p:ConsumerHelperPath=$sameYearHelper", $noDeploy)
    $helperZip = Join-Path $withHelper "consumer-module-1.0.0-revit$Year.zip"
    $helperEntries = if (Test-Path $helperZip) {
        $archive = [IO.Compression.ZipFile]::OpenRead($helperZip)
        try { @($archive.Entries | ForEach-Object FullName) } finally { $archive.Dispose() }
    } else { @() }
    if ('ConsumerHelper.dll' -notin $helperEntries -or 'ConsumerModule.deps.json' -notin $helperEntries) {
        $failures++
        Write-Host "::error::Consumer module ($Year) zip with a private dependency holds [$($helperEntries -join ', ')]; expected ConsumerHelper.dll and ConsumerModule.deps.json."
    } else { Write-Host "PASS  the zip carries the private dependency and the .deps.json ($($helperEntries -join ', '))" }

    $null = Invoke-Case "RADKIT008: a private dependency on the $otherYear Revit API" 'RADKIT008' `
        ($pack + "-p:ConsumerHelperPath=$(Build-Helper $otherApiVersion 'helper-other')")

    # RADKIT009: module.huml must name a zip that UpdateAssetName parses back to the same id and version.
    $badManifests = [ordered]@{
        'no version in module.huml'               = $saved -replace '(?m)^version:.*\r?\n', ''
        'a four-part version (1.0.0.0)'           = $saved -replace '(?m)^version:.*$', 'version: "1.0.0.0"'
        'a version that parses back wrong (1.0.0-rc-1)' = $saved -replace '(?m)^version:.*$', 'version: "1.0.0-rc-1"'
        "an id of '..'"                           = $saved -replace '(?m)^id:.*$', 'id: ".."'
    }
    foreach ($case in $badManifests.Keys) {
        Set-Content -LiteralPath $manifest -NoNewline -Value $badManifests[$case]
        try { $null = Invoke-Case "RADKIT009: $case" 'RADKIT009' $pack }
        finally { Set-Content -LiteralPath $manifest -NoNewline -Value $saved }
    }
} finally {
    $env:NUGET_PACKAGES = $savedPackages
    Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
}

if ($failures) { Write-Host "Consumer module ($Year): $failures case(s) failed."; exit 1 }
Write-Host "Consumer module ($Year): all cases passed."
