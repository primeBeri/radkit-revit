<#
.SYNOPSIS
    Builds the documentation site (TASK-348) as CI does, or serves it for preview.
.DESCRIPTION
    Installs the hash-locked generator (tools/docs/requirements.txt) into artifacts/docs-venv the first time, and again
    whenever the lock changes, then runs Zensical on mkdocs.yml. The build is strict: a link to a page or an anchor that
    does not exist fails it, as it fails the PR. The site goes to artifacts/docs-site.
.PARAMETER Serve
    Serve the site on http://localhost:8000 and rebuild on each change, instead of building once.
.EXAMPLE
    pwsh tools/docs/Build-Docs.ps1
.EXAMPLE
    pwsh tools/docs/Build-Docs.ps1 -Serve
#>
[CmdletBinding()]
param([switch]$Serve)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$lock = Join-Path $PSScriptRoot 'requirements.txt'
$venv = Join-Path $repo 'artifacts\docs-venv'
$python = Join-Path $venv 'Scripts\python.exe'
$stamp = Join-Path $venv 'requirements.sha256'
$lockHash = (Get-FileHash -LiteralPath $lock).Hash

if (-not (Test-Path -LiteralPath $python) -or -not (Test-Path -LiteralPath $stamp) -or (Get-Content -LiteralPath $stamp) -ne $lockHash) {
    if (-not (Test-Path -LiteralPath $python)) {
        & python -m venv $venv
        if ($LASTEXITCODE -ne 0) { throw "python -m venv failed: Python 3.10 or later must be on the PATH." }
    }
    & $python -m pip install --quiet --disable-pip-version-check --require-hashes -r $lock
    if ($LASTEXITCODE -ne 0) { throw 'Installing the documentation tools from the lock failed.' }
    Set-Content -LiteralPath $stamp -Value $lockHash
}

Push-Location $repo
try {
    $zensical = Join-Path $venv 'Scripts\zensical.exe'
    if ($Serve) { & $zensical serve }
    else {
        & $zensical build --clean
        if ($LASTEXITCODE -ne 0) { throw "The documentation build failed (exit $LASTEXITCODE): read the warnings above." }
        Write-Host "Built to $(Join-Path $repo 'artifacts\docs-site')"
    }
}
finally { Pop-Location }
