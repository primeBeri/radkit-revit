#Requires -Version 7
<#
.SYNOPSIS
    Installs this repository's self-hosted CI runners on this machine, or with -Remove takes them away (TASK-254).

.DESCRIPTION
    Run once, from an elevated PowerShell 7, inside a clone of the repository, with gh signed in as a repository
    admin. It:
      - downloads the latest actions/runner for win-x64 and checks its SHA-256 against the one its release notes
        publish;
      - registers -Count runners (labels self-hosted, radkit) as Windows services running as
        NT AUTHORITY\NETWORK SERVICE. That account has its own profile, so a CI build's deploys, which write under
        %APPDATA%, never reach this machine's Revit add-ins (ci.yml also gives each build a throwaway %APPDATA%);
      - sets the repository variable CI_RUNS_ON to ["self-hosted","radkit"], which sends every ci.yml job here.

    -Remove deletes the variable first, so CI goes back to GitHub-hosted runners, then unregisters the runners and
    deletes their folders. Running the install again skips runners that are already configured.

.EXAMPLE
    pwsh -File tools\ci\Install-SelfHostedRunner.ps1
.EXAMPLE
    pwsh -File tools\ci\Install-SelfHostedRunner.ps1 -Remove
#>
[CmdletBinding()]
param(
    # Runners run one job each, side by side; two suit a desktop that is also used for work.
    [ValidateRange(1, 4)] [int] $Count = 2,
    # A short root keeps the build's deepest paths well inside MAX_PATH.
    [string] $Root = 'C:\actions-runner',
    [switch] $Remove
)

$ErrorActionPreference = 'Stop'
$Label = 'radkit'
$Variable = 'CI_RUNS_ON'

$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Run this from an elevated PowerShell 7: the runners are installed as Windows services.'
}

$repo = gh repo view --json nameWithOwner --jq .nameWithOwner
if ($LASTEXITCODE -or -not $repo) { throw 'gh could not read the repository: run this inside the clone, signed in to gh.' }

if ($Remove) {
    gh variable delete $Variable --repo $repo
    if ($LASTEXITCODE) { Write-Warning "$Variable was not deleted (perhaps it was not set)." }
    $token = gh api -X POST "repos/$repo/actions/runners/remove-token" --jq .token
    if ($LASTEXITCODE) { throw 'Could not get a runner removal token.' }
    foreach ($dir in Get-ChildItem $Root -Directory -Filter "$Label-local-*" -ErrorAction SilentlyContinue) {
        & (Join-Path $dir.FullName 'config.cmd') remove --token $token
        if ($LASTEXITCODE) { throw "config.cmd remove failed for $($dir.Name)." }
        Remove-Item $dir.FullName -Recurse -Force
        Write-Host "Removed $($dir.Name)."
    }
    return
}

$release = gh api repos/actions/runner/releases/latest | ConvertFrom-Json
if ($LASTEXITCODE) { throw 'Could not read the latest actions/runner release.' }
$version = $release.tag_name.TrimStart('v')
$asset = "actions-runner-win-x64-$version.zip"
if ($release.body -notmatch '<!-- BEGIN SHA win-x64 -->([0-9a-f]{64})<!-- END SHA win-x64 -->') {
    throw "The $($release.tag_name) release notes publish no SHA-256 for win-x64; not installing an unchecked runner."
}
$expected = $Matches[1]

New-Item -ItemType Directory -Force $Root | Out-Null
$zip = Join-Path $Root $asset
if (-not (Test-Path $zip)) {
    Invoke-WebRequest -UseBasicParsing -OutFile $zip "https://github.com/actions/runner/releases/download/v$version/$asset"
}
$actual = (Get-FileHash $zip -Algorithm SHA256).Hash
if ($actual -ne $expected) {
    Remove-Item $zip
    throw "$asset has SHA-256 $actual, but its release notes publish $expected; deleted it."
}

foreach ($name in 1..$Count | ForEach-Object { "$Label-local-$_" }) {
    $dir = Join-Path $Root $name
    if (Test-Path (Join-Path $dir '.runner')) { Write-Host "$name is already configured; skipped."; continue }
    Expand-Archive $zip $dir -Force
    $token = gh api -X POST "repos/$repo/actions/runners/registration-token" --jq .token
    if ($LASTEXITCODE) { throw 'Could not get a runner registration token: gh must be signed in as a repository admin.' }
    & (Join-Path $dir 'config.cmd') --unattended --url "https://github.com/$repo" --token $token --name $name `
        --labels $Label --work _work --replace --runasservice --windowslogonaccount 'NT AUTHORITY\NETWORK SERVICE'
    if ($LASTEXITCODE) { throw "config.cmd failed for $name." }
}

gh variable set $Variable --repo $repo --body "[""self-hosted"",""$Label""]"
if ($LASTEXITCODE) { throw "Could not set $Variable." }
Write-Host "CI now runs on this machine. Runners:"
gh api "repos/$repo/actions/runners" --jq '.runners[] | "  \(.name): \(.status)"'
