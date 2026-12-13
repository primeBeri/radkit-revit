<#
.SYNOPSIS
    TASK-128: no package a release would push is on nuget.org already. NuGet versions are immutable, and a git tag
    does not prove a version unpublished (0.9.1 reached nuget.org with no tag; the public repository starts with
    none), so release.yml checks the packages themselves before anything is tagged.

    Reads each .nupkg's id and version from its .nuspec and asks nuget.org's anonymous flat container. Exits 1 when
    any is published and -Publish is set; a dry run warns. A lookup that fails (not a 404) is an error either way:
    an unanswered question is not "unpublished".

.EXAMPLE
    pwsh tools/ci/Test-PackagesUnpublished.ps1 -PackageDirectory artifacts/packages -Publish
#>
param(
    [Parameter(Mandatory)] [string]$PackageDirectory,
    [string]$FlatContainer = 'https://api.nuget.org/v3-flatcontainer',
    [switch]$Publish
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem

$packages = @(Get-ChildItem -LiteralPath $PackageDirectory -Filter *.nupkg)
if ($packages.Count -eq 0) { Write-Host "::error::No .nupkg in $PackageDirectory."; exit 1 }

# A 404 below means "never published", so first prove the feed answers: a wrong or broken endpoint 404s every id.
try {
    $probe = @((Invoke-RestMethod -Uri "$FlatContainer/newtonsoft.json/index.json" -TimeoutSec 30).versions)
} catch { $probe = @() }
if ($probe.Count -eq 0) { Write-Host "::error::$FlatContainer did not list a package known to exist; cannot check."; exit 1 }

$published = @()
foreach ($package in $packages) {
    $zip = [IO.Compression.ZipFile]::OpenRead($package.FullName)
    try {
        $entry = $zip.Entries | Where-Object { $_.FullName -notmatch '/' -and $_.Name -like '*.nuspec' } | Select-Object -First 1
        if (-not $entry) { Write-Host "::error::$($package.Name) has no .nuspec at its root."; exit 1 }
        $reader = [IO.StreamReader]::new($entry.Open())
        try { [xml]$nuspec = $reader.ReadToEnd() } finally { $reader.Dispose() }
    } finally { $zip.Dispose() }
    $id = $nuspec.package.metadata.id
    $version = $nuspec.package.metadata.version
    $url = "$FlatContainer/$($id.ToLowerInvariant())/index.json"
    try {
        $versions = @((Invoke-RestMethod -Uri $url -TimeoutSec 30).versions)
    } catch {
        if ($_.Exception.Response.StatusCode.value__ -eq 404) { $versions = @() }   # never published at all
        else { Write-Host "::error::Could not ask nuget.org about $id ($url): $($_.Exception.Message)"; exit 1 }
    }
    if ($versions -contains $version.ToLowerInvariant()) { $published += "$id $version" }
    else { Write-Host "unpublished: $id $version" }
}

if ($published.Count -gt 0) {
    $message = "Already on nuget.org, whose versions are immutable: $($published -join ', '). Raise Version in Directory.Build.props."
    if ($Publish) { Write-Host "::error::$message"; exit 1 }
    Write-Host "::warning::$message A dry run goes on."
}
exit 0
