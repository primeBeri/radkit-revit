#Requires -Version 7.0
<#
.SYNOPSIS
    TASK-356: saves a ribbon tab as a PNG on one Revit year, in the light and/or dark theme, for a visual check of icons.
.DESCRIPTION
    Uses the deployed build: build and deploy the year first (dotnet build RadKit.Revit.sln -c "Release R26", and any
    sample module the check needs). For each theme it sets Revit.ini's theme, starts Revit on a scratch model, selects the
    tab through UI Automation and captures the window with PrintWindow: no real input, so it can run unattended. The
    user's Revit.ini is restored byte for byte after each Revit has exited, pass or fail; a killed run's is restored by
    the next smoke run. Close every Revit first. Exit code 1 when a theme's image was not saved, the tab is missing, or
    the image does not show the theme asked for.
.EXAMPLE
    pwsh tools\smoke\Save-RibbonImage.ps1 -Year 2026 -Tab 'RAD·kit Test' -OutDirectory $env:TEMP\ribbon
#>
param(
    [Parameter(Mandatory)][ValidateSet(2025, 2026, 2027)][int]$Year,
    [Parameter(Mandatory)][string]$Tab,
    [Parameter(Mandatory)][string]$OutDirectory,
    [ValidateSet('Light', 'Dark')][string[]]$Theme = @('Light', 'Dark'),
    [int]$Height = 230)
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'RadKitSmoke.psm1') -Force
New-Item -ItemType Directory -Force $OutDirectory | Out-Null
$failed = $false
foreach ($t in $Theme) {
    $file = Join-Path $OutDirectory "ribbon-$Year-$($t.ToLowerInvariant()).png"
    $shot = Save-SmokeRibbonImage -Paths (Get-SmokePaths -Year $Year) -Tab $Tab -Theme $t -Path $file -Height $Height
    $ok = $shot.Path -and $shot.Panels.Count -gt 0 -and $shot.Shown -eq $t
    if (-not $ok) { $failed = $true }
    "$(if ($ok) { 'OK  ' } else { 'FAIL' }) $Year $t`: state $($shot.State), shows $($shot.Shown), panels: $($shot.Panels -join ', '); $(if ($shot.Path) { $shot.Path } else { 'no image' })"
    $shot.Issues | ForEach-Object { "      $_" }
}
if ($failed) { exit 1 }
