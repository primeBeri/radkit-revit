# Builds the RAD·kit ApplicationPlugins bundle — the per-user release artefact (MV-09, TASK-093).
#
#   RADkit.bundle/
#     PackageContents.xml            (per-year Components gated SeriesMin/SeriesMax)
#     Contents/2025/                 (Release R25 runtime output + RadKit.addin)
#     Contents/2026/                 (Release R26 runtime output + RadKit.addin)
#     Contents/2027/                 (Release R27 runtime output + RadKit.addin)
#
# Install = drop RADkit.bundle into %APPDATA%\Autodesk\ApplicationPlugins (per-user, no admin).
# Full install/uninstall/upgrade + enterprise guidance: docs/installation.md.
#
#   pwsh tools/pack-bundle.ps1                 # build every year, assemble, validate, zip
#   pwsh tools/pack-bundle.ps1 -SkipBuild      # re-assemble from existing Release outputs
#
# The build is deterministic (TASK-280): its DLLs, deployed to Addins\{year} by the post-build too, name their PDBs
# at /_/..., so a debugger finds the sources only after the next ordinary build.
#
# Signing composes automatically: when RadKitSigningThumbprint / RadKitSigningCertPath is set
# (property or env var), the per-year builds sign Core before this script copies it (TASK-046).
param(
    [int[]]$RevitYears = @(2025, 2026, 2027),
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent

# AppVersion comes from the single source of truth (docs/conventions/versioning.md).
$buildProps = [xml](Get-Content (Join-Path $repoRoot 'Directory.Build.props'))
$version = @($buildProps.Project.PropertyGroup.Version | Where-Object { $_ })[0].Trim()

$bundleRoot = Join-Path $repoRoot 'artifacts\bundle\RADkit.bundle'
if (Test-Path $bundleRoot) { Remove-Item $bundleRoot -Recurse -Force }

$componentsXml = ''
foreach ($year in $RevitYears) {
    $config = "Release R$($year - 2000)"
    if (-not $SkipBuild) {
        Write-Host "=== Build Revit $year ($config) ===" -ForegroundColor Cyan
        dotnet restore (Join-Path $repoRoot 'RadKit.Revit.sln') /p:RevitYear=$year --locked-mode
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
        # TASK-280: deterministic source paths (the git root maps to /_/), so no DLL names this machine's folders in its
        # debug directory; --no-incremental, so no DLL compiled before them is kept.
        dotnet build (Join-Path $repoRoot 'RadKit.Revit.sln') -c $config --no-restore --no-incremental -p:ContinuousIntegrationBuild=true
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }

    # Ask MSBuild for Core's output folder rather than hard-coding the target framework (decision-023
    # moved it; a stale bin\$config\net8.0-windows from an older build must never be picked up).
    $outDir = (dotnet msbuild (Join-Path $repoRoot 'src\RadKit.Revit.Core\RadKit.Revit.Core.csproj') -nologo "-p:Configuration=$config" -getProperty:TargetDir | Select-Object -Last 1).Trim()
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path (Join-Path $outDir 'RadKit.Revit.Core.dll'))) { throw "bundle: no Core build for $config at '$outDir'" }
    $destDir = Join-Path $bundleRoot "Contents\$year"
    New-Item -ItemType Directory -Force $destDir | Out-Null
    # Same runtime set as the dev copy (GenerateOwnedFileManifest's DeployRuntimeFiles): managed deps + deps/runtimeconfig json + manifest.
    Copy-Item (Join-Path $outDir '*.dll') $destDir
    Copy-Item (Join-Path $outDir '*.json') $destDir
    Copy-Item (Join-Path $outDir 'RadKit.addin') $destDir
    # TASK-117: the owned-file manifest, which a later Core update's Bootstrap reads to delete what that Core drops.
    Copy-Item (Join-Path $outDir 'RadKit.deployed-files.txt') $destDir

    $componentsXml += @"
  <Components Description="RAD-kit for Revit $year">
    <RuntimeRequirements OS="Win64" Platform="Revit" SeriesMin="R$year" SeriesMax="R$year" />
    <ComponentEntry AppName="RADkit" Version="$version" ModuleName="./Contents/$year/RadKit.addin" AppDescription="RAD-kit open-source Revit framework" LoadOnRevitStartup="True" />
  </Components>

"@
}

# ProductCode/UpgradeCode are FIXED — the bundle's stable identity across upgrades. Never regenerate.
$packageContents = @"
<?xml version="1.0" encoding="utf-8"?>
<ApplicationPackage SchemaVersion="1.0" AutodeskProduct="Revit" ProductType="Application"
    Name="RADkit" AppVersion="$version" Author="RAD-kit contributors"
    ProductCode="{5B936411-547E-476D-9CDC-DA054FD1734F}"
    UpgradeCode="{6DE0EFDC-7CBD-4251-B3D1-EFE2D7E392AE}">
  <CompanyDetails Name="RAD-kit contributors" Url="https://github.com/primeBeri/radkit-revit" />
$componentsXml</ApplicationPackage>
"@
Set-Content (Join-Path $bundleRoot 'PackageContents.xml') $packageContents -Encoding UTF8
# TASK-194: the MIT licence and the third-party notices travel with the binaries they cover.
$legalFiles = 'LICENSE', 'THIRD-PARTY-NOTICES.txt'
foreach ($legal in $legalFiles) {
    $src = Join-Path $repoRoot $legal
    if (Test-Path $src) { Copy-Item $src $bundleRoot }
}

# --- Validation: structure + per-year AssemblyRefs (the build.md PEReader trick). ---
# The floor per year as the RevitAPI AssemblyVersion of the floor build (TASK-147). The source of truth is
# docs/decisions/2026-12-09-minimum-point-release-per-year.md: change both together, as a release decision.
$RevitApiFloor = @{
    2025 = [version]'25.5.0.0'   # 2025.5
    2026 = [version]'26.5.0.0'   # 2026.5
    2027 = [version]'27.0.10.0'  # 2027's first update: Toolkit/Extensions 2027.0.0 reference it (Directory.Packages.props)
}
function Get-AssemblyRefVersion([string]$Path, [string]$Name) {
    $fs = [System.IO.File]::OpenRead($Path)
    try {
        $pe = [System.Reflection.PortableExecutable.PEReader]::new($fs)
        if (-not $pe.HasMetadata) { $pe.Dispose(); return $null }   # a native DLL: no assembly references
        $md = [System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
        try {
            # Read Version while the PEReader is alive: AssemblyReference reads lazily from its image.
            $md.AssemblyReferences | ForEach-Object { $md.GetAssemblyReference($_) } |
                Where-Object { $md.GetString($_.Name) -eq $Name } | Select-Object -First 1 | ForEach-Object { $_.Version }
        } finally { $pe.Dispose() }
    } finally { $fs.Dispose() }
}
# TASK-280: the PDB path in a DLL's CodeView debug entry, or $null when it has none.
function Get-CodeViewPath([string]$Path) {
    $fs = [System.IO.File]::OpenRead($Path)
    try {
        $pe = [System.Reflection.PortableExecutable.PEReader]::new($fs)
        try {
            $entry = $pe.ReadDebugDirectory() | Where-Object Type -eq ([System.Reflection.PortableExecutable.DebugDirectoryEntryType]::CodeView) | Select-Object -First 1
            if ($entry) { $pe.ReadCodeViewDebugDirectoryData($entry).Path } else { $null }
        } finally { $pe.Dispose() }
    } finally { $fs.Dispose() }
}
# TASK-280: the roots a file must not hold (this repository's folder, the user profile), each followed by a separator
# (C:\Users\user must not match C:\Users\username): as written, with forward slashes, JSON-escaped, in UTF-8
# and UTF-16, ignoring ASCII case. Returns the first root found, or $null. Mirrors RadKitFindMachinePaths in
# src/RadKit.Revit.SDK/build/RadKit.Revit.SDK.targets: edit both together.
function Find-MachinePath([string]$Path, [string[]]$Roots) {
    $text = [Text.Encoding]::Latin1.GetString([IO.File]::ReadAllBytes($Path))
    foreach ($root in $Roots | Where-Object { $_ } | ForEach-Object { $_.TrimEnd('\', '/') } | Where-Object Length -ge 4) {
        foreach ($form in "$root\", "$($root.Replace('\', '/'))/", "$($root.Replace('\', '\\'))\\") {
            foreach ($encoding in [Text.Encoding]::UTF8, [Text.Encoding]::Unicode) {
                # The file is read as Latin1 (one char per byte), so the needle is too: a non-ASCII root's bytes.
                $needle = [Text.Encoding]::Latin1.GetString($encoding.GetBytes($form))
                if ($text.IndexOf($needle, [StringComparison]::OrdinalIgnoreCase) -ge 0) { return $root }
            }
        }
    }
    $null
}
$failed = $false
foreach ($legal in $legalFiles) {
    if (-not (Test-Path (Join-Path $bundleRoot $legal))) {
        Write-Error "bundle: MISSING $legal at the bundle root (TASK-194)" -ErrorAction Continue; $failed = $true
    }
}
$noticesPath = Join-Path $bundleRoot 'THIRD-PARTY-NOTICES.txt'
$notices = if (Test-Path $noticesPath) { Get-Content $noticesPath -Raw } else { '' }
foreach ($year in $RevitYears) {
    $destDir = Join-Path $bundleRoot "Contents\$year"
    # Wpf.Ui.dll is load-bearing: the Default ALC resolves it beside Core for module theming
    # (its absence from output was a real fresh-install crash, found + fixed under TASK-093).
    # RadKit.Revit.Bootstrap.dll is the .addin ENTRY assembly since UP-06 (TASK-095) - a bundle
    # without it does not load at all.
    foreach ($required in 'RadKit.addin', 'RadKit.Revit.Bootstrap.dll', 'RadKit.Revit.Core.dll', 'RadKit.Revit.SDK.dll', 'Wpf.Ui.dll', 'RadKit.deployed-files.txt') {
        if (-not (Test-Path (Join-Path $destDir $required))) {
            Write-Error "bundle: MISSING $year/$required" -ErrorAction Continue; $failed = $true
        }
    }
    # TASK-117: the owned-file manifest lists exactly the payload. A file it misses is never deleted by a later update
    # that drops it; a name it lists that the payload lacks would be deleted from an install by the update after.
    $ownedList = Join-Path $destDir 'RadKit.deployed-files.txt'
    if (Test-Path $ownedList) {
        $listed = @(Get-Content $ownedList | Where-Object { $_ } | Sort-Object -Unique)
        $present = @(Get-ChildItem -LiteralPath $destDir -File | Where-Object Name -ne 'RadKit.deployed-files.txt' | ForEach-Object Name | Sort-Object -Unique)
        $diff = @(Compare-Object $listed $present)
        if ($diff.Count -gt 0) {
            $detail = ($diff | ForEach-Object { if ($_.SideIndicator -eq '<=') { "listed but absent: $($_.InputObject)" } else { "present but unlisted: $($_.InputObject)" } }) -join '; '
            Write-Error "bundle: Contents/$year/RadKit.deployed-files.txt does not match the payload ($detail)" -ErrorAction Continue; $failed = $true
        } else {
            Write-Host "bundle: Contents/$year OK — the owned-file manifest lists all $($present.Count) payload file(s)"
        }
    }
    # Every redistributed third-party assembly needs its licence in THIRD-PARTY-NOTICES.txt (TASK-194).
    foreach ($dll in Get-ChildItem -LiteralPath $destDir -Filter '*.dll' -File | Where-Object { $_.Name -notlike 'RadKit.*' }) {
        if ($notices -notmatch "(?m)^$([regex]::Escape($dll.Name))\s") {
            Write-Error "bundle: Contents/$year/$($dll.Name) is not listed in THIRD-PARTY-NOTICES.txt: add its package, licence and copyright before shipping it" -ErrorAction Continue
            $failed = $true
        }
    }
    foreach ($forbidden in 'RevitAPI.dll', 'RevitAPIUI.dll', 'AdWindows.dll') {
        if (Test-Path (Join-Path $destDir $forbidden)) {
            Write-Error "bundle: host assembly LEAKED into $year/: $forbidden (never-copy rule, build.md)" -ErrorAction Continue; $failed = $true
        }
    }
    # TASK-147: every shipped DLL's RevitAPI/RevitAPIUI reference must be this year's, and no newer than the year's
    # floor build: a reference above the loaded version binds only through Revit's own resolver, with no
    # recorded mechanism (TASK-109), so the version number is the floor RAD-kit can stand behind.
    $floor = $RevitApiFloor[$year]
    $checked = 0
    $yearFailed = $false
    foreach ($dll in Get-ChildItem -LiteralPath $destDir -Filter '*.dll' -File) {
        foreach ($api in 'RevitAPI', 'RevitAPIUI') {
            $ref = Get-AssemblyRefVersion $dll.FullName $api
            if (-not $ref) { continue }
            $checked++
            if ($ref.Major -ne $year - 2000) {
                Write-Error "bundle: Contents/$year/$($dll.Name) references $api $ref — expected $($year - 2000).x (year cross-contamination!)" -ErrorAction Continue
                $failed = $true; $yearFailed = $true
            } elseif ($ref -gt $floor) {
                Write-Error "bundle: Contents/$year/$($dll.Name) references $api $ref, above Revit $year's floor ($floor): it may not load on the floor build (docs/decisions/2026-12-09-minimum-point-release-per-year.md)" -ErrorAction Continue
                $failed = $true; $yearFailed = $true
            }
        }
    }
    if ($checked -eq 0) {
        Write-Error "bundle: Contents/$year has no DLL referencing RevitAPI — the floor check found nothing to check" -ErrorAction Continue
        $failed = $true
    } elseif (-not $yearFailed) {
        Write-Host "bundle: Contents/$year OK — $checked RevitAPI/RevitAPIUI reference(s), all $($year - 2000).x and at most $floor"
    }
    # TASK-280: nothing in the bundle names this machine's folders. RAD-kit's own DLLs must point at a mapped PDB path
    # (/_/...); every file is scanned for the repository's folder and the user profile.
    $machineFailed = $false
    foreach ($file in Get-ChildItem -LiteralPath $destDir -File) {
        if ($file.Name -like 'RadKit.*.dll') {
            $pdb = Get-CodeViewPath $file.FullName
            if ($pdb -and -not $pdb.StartsWith('/_/')) {
                Write-Error "bundle: Contents/$year/$($file.Name) names its PDB at a local path ($pdb): build with -p:ContinuousIntegrationBuild=true (pack-bundle.ps1 does, unless -SkipBuild)" -ErrorAction Continue
                $failed = $true; $machineFailed = $true
            }
        }
        $root = Find-MachinePath $file.FullName @($repoRoot, $env:USERPROFILE)
        if ($root) {
            Write-Error "bundle: Contents/$year/$($file.Name) holds this machine's path '$root'" -ErrorAction Continue
            $failed = $true; $machineFailed = $true
        }
    }
    if (-not $machineFailed) { Write-Host "bundle: Contents/$year OK — no file names this machine's folders" }
    # decision-023: the Bootstrap (the .addin entry, never self-updated) stays net8 on 2025/2026, so a host
    # below the .NET 10 floor still loads it and can say so (TASK-165); 2027's API packages are net10 only.
    $bootstrapDll = Join-Path $destDir 'RadKit.Revit.Bootstrap.dll'
    if (Test-Path $bootstrapDll) {
        $runtime = Get-AssemblyRefVersion $bootstrapDll 'System.Runtime'
        $expectedRuntime = if ($year -ge 2027) { 10 } else { 8 }
        if ($runtime.Major -ne $expectedRuntime) {
            Write-Error "bundle: Contents/$year Bootstrap targets .NET $($runtime.Major) — expected .NET $expectedRuntime (decision-023)" -ErrorAction Continue
            $failed = $true
        } else {
            Write-Host "bundle: Contents/$year OK — Bootstrap on System.Runtime $runtime"
        }
    }
}
if ($failed) { exit 1 }

$zipPath = Join-Path $repoRoot "artifacts\RADkit.bundle-$version.zip"
if (Test-Path $zipPath) { Remove-Item $zipPath }
Compress-Archive -Path $bundleRoot -DestinationPath $zipPath
Write-Host "bundle: created $zipPath" -ForegroundColor Green

# The years marker the release publishes beside the bundle (TASK-321): a GitHub check reads the years from its name
# (CoreBundleAssetName.TryParseYearsMarker), so a bundle without the running year is not downloaded to find out.
Get-ChildItem (Join-Path $repoRoot 'artifacts') -Filter "RADkit.bundle-$version-revit*.years" | Remove-Item
$markerName = "RADkit.bundle-$version-revit$(($RevitYears | Sort-Object) -join '-').years"
$markerPath = Join-Path $repoRoot "artifacts\$markerName"
Set-Content -Path $markerPath -Value (($RevitYears | Sort-Object) -join "`n") -NoNewline
Write-Host "bundle: created $markerPath" -ForegroundColor Green
