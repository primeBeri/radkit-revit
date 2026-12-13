<#
.SYNOPSIS
    TASK-128: what release.yml would publish, and whether it may. Reads Version from Directory.Build.props (the one
    source of truth, docs/conventions/versioning.md) and writes version, tag, prerelease, asset and notes to
    $GITHUB_OUTPUT when it is set.

    Exits 1 when the dispatch is not from master, or when Version is not a release version (MAJOR.MINOR.PATCH with an
    optional SemVer prerelease suffix; no build metadata, which a tag cannot carry cleanly). For a publishing run it
    also exits 1 when the release notes file is missing, empty, or lacks the supported-versions paragraph (TASK-147,
    docs/decisions/2026-12-09-minimum-point-release-per-year.md); a dry run only warns about the notes.

    `notes` is written relative to the repository root, so every job resolves it in its own checkout.

.EXAMPLE
    pwsh tools/ci/Get-ReleaseInfo.ps1 -Ref refs/heads/master
#>
param(
    [Parameter(Mandatory)] [string]$Ref,
    [string]$PropsPath = (Join-Path $PSScriptRoot '../../Directory.Build.props'),
    [string]$NotesDirectory = (Join-Path $PSScriptRoot '../../docs/release/notes'),
    [switch]$Publish
)
$ErrorActionPreference = 'Stop'

function Stop-Release([string]$Message) {
    Write-Host "::error::$Message"
    exit 1
}

if ($Ref -ne 'refs/heads/master') {
    Stop-Release "A release is dispatched from master only; this run is on '$Ref'. Nothing was packed or published."
}

[xml]$props = Get-Content -LiteralPath $PropsPath -Raw
$version = @($props.Project.PropertyGroup.Version | Where-Object { $_ })[0]
$version = "$version".Trim()
$identifier = '(0|[1-9]\d*|\d*[A-Za-z-][0-9A-Za-z-]*)'   # SemVer: a numeric prerelease identifier has no leading zero
if ($version -notmatch "^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(-$identifier(\.$identifier)*)?`$") {
    Stop-Release "Version '$version' in $PropsPath is not a release version (MAJOR.MINOR.PATCH[-prerelease])."
}

$prerelease = $version.Contains('-')
$notes = Join-Path $NotesDirectory "$version.md"
$text = if (Test-Path -LiteralPath $notes) { Get-Content -LiteralPath $notes -Raw } else { '' }
$problem = if ($text -notmatch '\S') { "No release notes for $version : write $notes" }
           elseif ($text -notmatch [regex]::Escape('**Supported Revit versions:**')) {
               "The release notes $notes lack the **Supported Revit versions:** paragraph" }
           elseif ($text -notmatch 'CHANGELOG\.md' -or $text -notmatch 'SECURITY\.md') {
               "The release notes $notes must link CHANGELOG.md and SECURITY.md (TASK-196)" }
if ($problem) {
    $message = "$problem (docs/release/notes/README.md)."
    if ($Publish) { Stop-Release $message }
    Write-Host "::warning::$message A dry run goes on without them."
}
$repoRoot = Join-Path $PSScriptRoot '../..'
$notesRelative = [IO.Path]::GetRelativePath($repoRoot, $notes).Replace('\', '/')

$info = [ordered]@{
    version    = $version
    tag        = "v$version"
    prerelease = $prerelease.ToString().ToLowerInvariant()
    asset      = "RADkit.bundle-$version.zip"
    notes      = $notesRelative
}
foreach ($pair in $info.GetEnumerator()) {
    Write-Host "$($pair.Key)=$($pair.Value)"
    if ($env:GITHUB_OUTPUT) { "$($pair.Key)=$($pair.Value)" | Add-Content -LiteralPath $env:GITHUB_OUTPUT -Encoding utf8 }
}
exit 0
