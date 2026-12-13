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

    The install refuses a repository that is not private: on a public one, anyone's pull request could run code on
    this machine. It also refuses when a runner folder here is registered to another repository. -Repo names the
    repository (owner/name); without it, the one gh reads from the current folder is used.

.EXAMPLE
    pwsh -File tools\ci\Install-SelfHostedRunner.ps1
.EXAMPLE
    pwsh -File tools\ci\Install-SelfHostedRunner.ps1 -Remove
.EXAMPLE
    pwsh -File tools\ci\Install-SelfHostedRunner.ps1 -Remove -Repo owner/archived-repo
#>
[CmdletBinding()]
param(
    # Runners run one job each, side by side; two suit a desktop that is also used for work.
    [ValidateRange(1, 4)] [int] $Count = 2,
    # A short root keeps the build's deepest paths well inside MAX_PATH.
    [string] $Root = 'C:\actions-runner',
    [switch] $Remove,
    # owner/name; defaults to the repository gh reads from the current folder.
    [string] $Repo
)

$ErrorActionPreference = 'Stop'
$Label = 'radkit'
$Variable = 'CI_RUNS_ON'

$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Run this from an elevated PowerShell 7: the runners are installed as Windows services.'
}

$repo = if ($Repo) { $Repo } else { gh repo view --json nameWithOwner --jq .nameWithOwner }
if ($LASTEXITCODE -or -not $repo) { throw 'gh could not read the repository: run this inside the clone, signed in to gh.' }

# Every runner folder here must be one of $repo's runners, matched by id: .runner's gitHubUrl keeps the repository's
# name from registration time, which a rename leaves stale (and another repository may since have taken it), so
# neither that URL nor config.cmd (which uses it) can be trusted. An install would otherwise skip a foreign runner and
# set CI_RUNS_ON to queue every job for a runner $repo does not have; a removal would orphan its registration.
$registered = @(gh api "repos/$repo/actions/runners" --jq '.runners[] | "\(.id) \(.name)"')
if ($LASTEXITCODE) { throw "Could not list $repo's runners: gh must be signed in as a repository admin." }
$local = foreach ($dir in Get-ChildItem $Root -Directory -Filter "$Label-local-*" -ErrorAction SilentlyContinue) {
    $runnerFile = Join-Path $dir.FullName '.runner'
    if (-not (Test-Path $runnerFile)) { continue }
    $runner = Get-Content $runnerFile -Raw | ConvertFrom-Json
    if ("$($runner.agentId) $($runner.agentName)" -notin $registered) {
        throw "$($dir.Name) (runner id $($runner.agentId)) is not one of $repo's runners: it belongs to another " +
              'repository. Run this with -Repo <that owner/name>. Nothing was changed.'
    }
    [pscustomobject]@{ Dir = $dir; Id = $runner.agentId }
}

if ($Remove) {
    gh variable delete $Variable --repo $repo
    if ($LASTEXITCODE) { Write-Warning "$Variable was not deleted (perhaps it was not set)." }
    foreach ($r in $local) {
        $serviceFile = Join-Path $r.Dir.FullName '.service'
        if (Test-Path $serviceFile) {
            $service = (Get-Content $serviceFile -Raw).Trim()
            Stop-Service $service -ErrorAction SilentlyContinue
            sc.exe delete $service | Out-Null
            if ($LASTEXITCODE) { throw "Could not delete the service $service." }
        }
        gh api -X DELETE "repos/$repo/actions/runners/$($r.Id)" | Out-Null
        if ($LASTEXITCODE) { throw "Could not unregister $($r.Dir.Name) from $repo; its service is already gone." }
        Remove-Item $r.Dir.FullName -Recurse -Force
        Write-Host "Removed $($r.Dir.Name)."
    }
    return
}

# Self-hosted runners on a public repository would run anyone's pull request on this machine.
$visibility = gh repo view $repo --json visibility --jq .visibility
if ($LASTEXITCODE) { throw "gh could not read $repo." }
if ($visibility -ne 'PRIVATE') {
    throw "$repo is $($visibility.ToLowerInvariant()), not private: self-hosted runners would run anyone's pull request on this machine. Nothing was changed."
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
