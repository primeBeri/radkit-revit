<#
.SYNOPSIS
    TASK-035 AC#9: packs RadKit.Revit.Templates with the SDK packages of the same version, instantiates the templates
    outside the repository, and restores, builds, tests and packs what they generate for every Revit year.

.DESCRIPTION
    Everything is packed at an unpublished prerelease ({Version}-tpl.{stamp}), so nothing can come from nuget.org's
    packages of the same name. The run is isolated three ways (the Test-ConsumerModule.ps1 pattern):
      - a private DOTNET_CLI_HOME, so the template install never touches the user's template cache (and, with
        DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false, the SDK's first run never adds that folder to the user's PATH);
      - a private NUGET_PACKAGES, so no package is taken from, or left in, the user's global packages folder;
      - a nuget.config above the generated repositories that maps RadKit.* to the packed feed only.
    It generates:
      - family:     radkit-family with the defaults, plus a sub-module (radkit-submodule) for the last year only;
      - standalone: radkit-family --standalone --wpf --licence GPL-3.0 --revit-tests false, without 2026 if it can;
      - guards:     a bad --module-id from each template, and a family without -n, whose builds must fail;
      - agents:     a family whose AGENTS.md commands are all run as written (TASK-183);
      - release:    release.yml's find and pack steps for a tag, and its refusals (TASK-261).
    It checks the files the options decide (licence, RevitTests, the default year in the docs, no tokens left). For
    each good repository and year, from inside the repository: a restore that writes the lockfiles, a locked restore,
    a Release build with no warnings and the headless tests; then the generated ci.yml's pack step for each year,
    asserting the exact {id}-{version}-revit{year}.zip set, and the format check. Last, that the SDK came from the
    packed feed. Each check prints PASS or a ::error:: line; the script exits 1 if any failed.

.EXAMPLE
    pwsh tools/ci/Test-ModuleTemplate.ps1                    # every year
    pwsh tools/ci/Test-ModuleTemplate.ps1 -Years 2026 -Keep  # one year; keep the work folder to look at
#>
param(
    [ValidateSet(2025, 2026, 2027)][int[]]$Years = @(2025, 2026, 2027),
    [string]$Work = (Join-Path ([IO.Path]::GetTempPath()) "radkit-template-$([guid]::NewGuid().ToString('N').Substring(0, 8))"),
    [switch]$Keep
)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent | Split-Path -Parent
$baseVersion = ([xml](Get-Content (Join-Path $repoRoot 'Directory.Build.props') -Raw)).Project.PropertyGroup.Version |
    Where-Object { $_ } | Select-Object -First 1
$version = "$($baseVersion -replace '-.*$')-tpl.$([DateTimeOffset]::UtcNow.ToString('yyMMddHHmmss'))"
$feed = Join-Path $work 'feed'
New-Item -ItemType Directory -Path $feed -Force | Out-Null
$failures = 0

function Write-Pass([string]$What) { Write-Host "PASS  $What" }
function Write-Fail([string]$What) { $script:failures++; Write-Host "::error::Module template: $What" }

# Runs dotnet, returns its output; the exit code is in $LASTEXITCODE. Output goes to the log only on failure.
function Invoke-Dotnet([string[]]$Arguments) {
    $output = & dotnet @Arguments 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0) { Write-Host $output }
    $output
}

function Invoke-Step([string]$What, [string[]]$Arguments) {
    $output = Invoke-Dotnet $Arguments
    if ($LASTEXITCODE -ne 0) { Write-Fail "$What exited $LASTEXITCODE"; return $false }
    if ($output -match '(?m)^.*\bwarning [A-Z]+\d+') { Write-Fail "$What has warnings: $($Matches[0].Trim())"; return $false }
    Write-Pass $What
    $true
}

# Runs dotnet and stops the run if it fails: for the setup steps every check depends on.
function Invoke-Required([string]$What, [string[]]$Arguments) {
    $null = Invoke-Dotnet $Arguments
    if ($LASTEXITCODE -ne 0) { throw "Test-ModuleTemplate: $What failed." }
}

function Test-Content([string]$What, [bool]$Ok) { if ($Ok) { Write-Pass $What } else { Write-Fail $What } }

# TASK-280: a generated repository is built outside git, where only the SDK's project-folder mapping applies.
. (Join-Path $PSScriptRoot 'MachinePaths.ps1')
function Test-ZipsMapped([string]$What, [string]$Folder) {
    $zips = @(Get-ChildItem $Folder -Filter *.zip -ErrorAction SilentlyContinue)
    $problems = @($zips | ForEach-Object { Get-ZipMachinePathProblem $_.FullName })
    Test-Content "$What`: no DLL or PDB in $($zips.Count) zip(s) names this machine's folders$(if ($problems) { " ($($problems[0]))" })" ($zips.Count -gt 0 -and -not $problems)
}

function Get-YearArgs([int[]]$Of) { @($Of | ForEach-Object { '--years'; "$_" }) }

function Get-Indent([string]$Line) { $Line.Length - $Line.TrimStart().Length }

# The run block of the generated workflow's "Pack the modules" step, as CI runs it.
# The run block of a named step in one of a generated repository's workflows.
function Get-WorkflowStep([string]$RepoDir, [string]$Workflow, [string]$Step) {
    $lines = @(Get-Content (Join-Path $RepoDir ".github\workflows\$Workflow"))
    $found = $lines | Select-String -Pattern ('^\s*- name: ' + [regex]::Escape($Step) + '\s*$') | Select-Object -First 1
    if (-not $found) { throw "Test-ModuleTemplate: no '$Step' step in $RepoDir's $Workflow." }
    $at = $found.LineNumber - 1
    while ($at -lt $lines.Count -and $lines[$at] -notmatch '^\s*run: \|\s*$') { $at++ }
    if ($at -ge $lines.Count - 1) { throw "Test-ModuleTemplate: the '$Step' step in $RepoDir's $Workflow has no run block." }
    $indent = Get-Indent $lines[$at + 1]
    $body = for ($i = $at + 1; $i -lt $lines.Count -and ($lines[$i] -eq '' -or (Get-Indent $lines[$i]) -ge $indent); $i++) {
        $lines[$i].Substring([Math]::Min($indent, $lines[$i].Length))
    }
    $body -join "`n"
}

# Runs a workflow step's script in a child pwsh with the given environment variables; returns its exit and output.
function Invoke-WorkflowScript([string]$Script, [hashtable]$Environment) {
    $saved = @{}
    foreach ($name in $Environment.Keys) { $saved[$name] = [Environment]::GetEnvironmentVariable($name); [Environment]::SetEnvironmentVariable($name, $Environment[$name]) }
    try {
        $output = & pwsh -NoProfile -Command $Script 2>&1 | Out-String
        [pscustomobject]@{ Exit = $LASTEXITCODE; Output = $output }
    }
    finally { foreach ($name in $saved.Keys) { [Environment]::SetEnvironmentVariable($name, $saved[$name]) } }
}

# release.yml's find step for a tag and year: its exit, output and GITHUB_OUTPUT values.
function Invoke-FindStep([string]$Script, [string]$Tag, [int]$Year) {
    $outputs = Join-Path $work "github-output-$([guid]::NewGuid().ToString('N')).txt"
    $result = Invoke-WorkflowScript $Script @{ TAG = $Tag; YEAR = "$Year"; GITHUB_OUTPUT = $outputs }
    $values = @{}
    if (Test-Path $outputs) { foreach ($line in Get-Content $outputs) { $name, $value = $line -split '=', 2; $values[$name] = $value } }
    $result | Add-Member -NotePropertyName Values -NotePropertyValue $values -PassThru
}

# The ```powershell blocks of a markdown file, each as one script.
function Get-PowerShellBlocks([string]$Path) {
    $blocks = @(); $current = $null
    foreach ($line in Get-Content $Path) {
        if ($null -eq $current) { if ($line -match '^```powershell\s*$') { $current = [System.Collections.Generic.List[string]]::new() } }
        elseif ($line -match '^```\s*$') { $blocks += , ($current -join "`n"); $current = $null }
        else { $current.Add($line) }
    }
    $blocks
}

Write-Host "Module template test: version $version, years $($Years -join ', '), work folder $work"

# --- Pack, from the repository, at the prerelease version. The repository itself is never edited. ---
$sdkProjects = @('src\RadKit.Revit.SDK\RadKit.Revit.SDK.csproj', 'src\RadKit.Revit.SDK.Testing\RadKit.Revit.SDK.Testing.csproj')
foreach ($year in $Years) {
    foreach ($project in $sdkProjects) {
        $path = Join-Path $repoRoot $project
        Invoke-Required "locked restore of $project for $year" @('restore', $path, "-p:RevitYear=$year", '--locked-mode')
        Invoke-Required "pack of $project for $year" @('pack', $path, '-c', "Release R$($year - 2000)", '--no-restore', '-o', $feed, "-p:Version=$version")
    }
}
$templateProject = Join-Path $repoRoot 'src\RadKit.Revit.Templates\RadKit.Revit.Templates.csproj'
Invoke-Required 'locked restore of the template project' @('restore', $templateProject, '--locked-mode')
Invoke-Required 'pack of the template project' @('pack', $templateProject, '-c', 'Release', '--no-restore', '-o', $feed, "-p:Version=$version")
Write-Pass "packed the SDK, SDK.Testing ($($Years -join ', ')) and the templates at $version"

$saved = @{ DOTNET_CLI_HOME = $env:DOTNET_CLI_HOME; NUGET_PACKAGES = $env:NUGET_PACKAGES; MSBUILDDISABLENODEREUSE = $env:MSBUILDDISABLENODEREUSE
           DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = $env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH }
$env:DOTNET_CLI_HOME = Join-Path $work 'cli-home'
# A fresh DOTNET_CLI_HOME re-runs the SDK's first-run step, which on Windows appends {DOTNET_CLI_HOME}\.dotnet\tools
# to the user's PATH for good: one stale entry per run, in the registry, after the work folder is gone.
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
$env:NUGET_PACKAGES = Join-Path $work 'packages'
# No MSBuild node outlives its build: a reused node keeps the task DLLs it loaded from the private packages folder
# (xunit.v3.msbuildtasks.dll, Microsoft.Testing.Platform.MSBuild.dll) open, and the next run on the runner then
# cannot extract them ("Access to the path is denied").
$env:MSBUILDDISABLENODEREUSE = '1'
try {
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
    Invoke-Required 'dotnet new install' @('new', 'install', (Join-Path $feed "RadKit.Revit.Templates.$version.nupkg"))

    # --- Generate. ---
    $family = Join-Path $work 'radkit-module-survey'
    $standalone = Join-Path $work 'radkit-module-tidy'
    $bad = Join-Path $work 'radkit-module-bad'
    $noName = Join-Path $work 'radkit-module-noname'
    $last = $Years[-1]
    # The standalone repository leaves 2026 out when it can, so its default year is not the template's own.
    $standaloneYears = @($Years | Where-Object { $_ -ne 2026 }); if (-not $standaloneYears) { $standaloneYears = $Years }
    $standaloneConfig = if (2026 -in $standaloneYears) { 'R26' } elseif (2025 -in $standaloneYears) { 'R25' } else { 'R27' }
    $generate = @(
        @{ What = 'radkit-family (defaults)'; Args = @('new', 'radkit-family', '-n', 'Survey', '--org', 'Acme', '-o', $family) + (Get-YearArgs $Years) },
        @{ What = "radkit-submodule (Export, $last only) in the family"; Args = @('new', 'radkit-submodule', '-n', 'Export', '--org', 'Acme', '--family', 'Survey', '-o', $family) + (Get-YearArgs $last) },
        @{ What = "radkit-family --standalone --wpf --licence GPL-3.0 --revit-tests false ($($standaloneYears -join ', '))"
           Args = @('new', 'radkit-family', '-n', 'Tidy', '--org', 'Acme', '--standalone', '--wpf', '--licence', 'GPL-3.0', '--revit-tests', 'false', '-o', $standalone) + (Get-YearArgs $standaloneYears) },
        @{ What = "radkit-family --module-id '..' --licence none"; Args = @('new', 'radkit-family', '-n', 'Bad', '--org', 'Acme', '--module-id', '..', '--licence', 'none', '-o', $bad) + (Get-YearArgs $Years) },
        @{ What = "radkit-submodule --module-id 'a/b'"; Args = @('new', 'radkit-submodule', '-n', 'Worse', '--org', 'Acme', '--family', 'Bad', '--module-id', 'a/b', '-o', $bad) + (Get-YearArgs $Years) },
        @{ What = 'radkit-family without -n (the folder name is not an identifier)'; Args = @('new', 'radkit-family', '--org', 'Acme', '-o', $noName) + (Get-YearArgs $Years) }
    )
    foreach ($g in $generate) {
        $null = Invoke-Dotnet $g.Args
        if ($LASTEXITCODE -ne 0) { Write-Fail "dotnet new $($g.What) exited $LASTEXITCODE" } else { Write-Pass "dotnet new $($g.What)" }
    }

    # --- Content the options decide. ---
    $license = Join-Path $standalone 'LICENSE'
    Test-Content 'standalone: LICENSE is the GPL-3.0 text' ((Test-Path $license) -and (Get-Content $license -Raw) -match 'GNU GENERAL PUBLIC LICENSE')
    Test-Content 'standalone: no LICENSE.GPL-3.0 left beside it' (-not (Test-Path (Join-Path $standalone 'LICENSE.GPL-3.0')))
    Test-Content 'standalone: --revit-tests false leaves no RevitTests project or .slnx entry' (
        -not (Get-ChildItem $standalone -Directory -Filter *.RevitTests) -and -not (Select-String -Path (Join-Path $standalone '*.slnx') -Pattern 'RevitTests' -Quiet))
    Test-Content "standalone: README and AGENTS.md build and test $standaloneConfig, its default year" (
        (Select-String -Path (Join-Path $standalone 'README.md') -SimpleMatch "-c `"Debug $standaloneConfig`"" -Quiet) -and
        (Select-String -Path (Join-Path $standalone 'AGENTS.md') -SimpleMatch "-c `"Release $standaloneConfig`"" -Quiet))
    $familyYearArgs = (Get-YearArgs $Years) -join ' '
    Test-Content "family: README and AGENTS.md add a sub-module with the repository's years ($familyYearArgs)" (
        (Select-String -Path (Join-Path $family 'README.md') -SimpleMatch "--family Survey $familyYearArgs" -Quiet) -and
        (Select-String -Path (Join-Path $family 'AGENTS.md') -SimpleMatch "--family Survey $familyYearArgs" -Quiet))
    Test-Content 'bad: --licence none leaves no LICENSE' (-not (Test-Path (Join-Path $bad 'LICENSE*')))
    Test-Content 'family and standalone: no template token left in any generated file' (
        @(Get-ChildItem $family, $standalone -Recurse -File -Exclude *.png | Select-String -CaseSensitive -Pattern 'RADKIT_[A-Z_]+|Template(Author|Module|Family|Sub|Display|Tab)').Count -eq 0)

    $repos = @(
        @{ Name = 'family'; Dir = $family; Years = $Years; Modules = [ordered]@{ 'acme.survey.main' = $Years; 'acme.survey.export' = @($last) } },
        @{ Name = 'standalone'; Dir = $standalone; Years = $standaloneYears; Modules = [ordered]@{ 'acme.tidy' = $standaloneYears } }
    )
    foreach ($repo in $repos) {
        $solution = (Get-ChildItem $repo.Dir -Filter *.slnx | Select-Object -First 1).FullName
        if (-not $solution) { Write-Fail "$($repo.Name): no .slnx generated"; continue }
        # From inside the repository, as a user runs it: its global.json selects the SDK and the test runner.
        Push-Location $repo.Dir
        try {
            foreach ($year in $repo.Years) {
                $config = "Release R$($year - 2000)"
                $null = Invoke-Step "$($repo.Name) $year`: restore (writes the lockfiles)" @('restore', $solution, "-p:RevitYear=$year")
                $ok = Invoke-Step "$($repo.Name) $year`: locked restore" @('restore', $solution, "-p:RevitYear=$year", '--locked-mode')
                if ($ok) { $ok = Invoke-Step "$($repo.Name) $year`: build $config, no warnings" @('build', $solution, '-c', $config, '--no-restore', '-p:RadKitDeployModule=false') }
                if ($ok) {
                    foreach ($tests in Get-ChildItem $repo.Dir -Recurse -Filter *.Tests.csproj) {
                        $null = Invoke-Step "$($repo.Name) $year`: $($tests.BaseName)" @('test', '--project', $tests.FullName, '-c', $config, '--no-build', '--hangdump', '--hangdump-timeout', '2m')
                    }
                }
            }

            $pack = Get-WorkflowStep $repo.Dir 'ci.yml' 'Pack the modules'
            foreach ($year in $repo.Years) {
                $output = & pwsh -NoProfile -Command ($pack -replace '\$\{\{ matrix\.year \}\}', "$year") 2>&1 | Out-String
                if ($LASTEXITCODE -ne 0) { Write-Host $output; Write-Fail "$($repo.Name) $year`: the generated CI pack step exited $LASTEXITCODE" }
                else { Write-Pass "$($repo.Name) $year`: the generated CI pack step" }
            }
            $expected = @(foreach ($id in $repo.Modules.Keys) { foreach ($year in $repo.Modules[$id]) { "$id-0.1.0-revit$year.zip" } })
            $actual = @(Get-ChildItem (Join-Path $repo.Dir 'artifacts\modules') -Filter *.zip -ErrorAction SilentlyContinue | ForEach-Object Name)
            if (Compare-Object $expected $actual) { Write-Fail "$($repo.Name): expected zips [$($expected -join ', ')]; found [$($actual -join ', ')]" }
            else { Write-Pass "$($repo.Name): zips $($expected -join ', ')" }
            Test-ZipsMapped $repo.Name (Join-Path $repo.Dir 'artifacts\modules')

            # TASK-261: release.yml's find and pack steps, for the repository's last module (the family's Export
            # supports only the last year, so the others are skipped), then the find step's refusals.
            $find = Get-WorkflowStep $repo.Dir 'release.yml' 'Find the module'
            $packOne = Get-WorkflowStep $repo.Dir 'release.yml' 'Pack the module'
            $releaseId = @($repo.Modules.Keys)[-1]
            foreach ($year in $repo.Years) {
                $found = Invoke-FindStep $find "$releaseId/v0.1.0" $year
                $shouldPack = $year -in $repo.Modules[$releaseId]
                if ($found.Exit -ne 0) { Write-Host $found.Output; Write-Fail "$($repo.Name) $year`: release.yml found no module for $releaseId/v0.1.0"; continue }
                if ($found.Values['pack'] -ne "$shouldPack".ToLowerInvariant()) { Write-Fail "$($repo.Name) $year`: release.yml's pack output is '$($found.Values['pack'])', expected $shouldPack"; continue }
                if (-not $shouldPack) { Write-Pass "$($repo.Name) $year`: release.yml skips $releaseId (not in its range)"; continue }
                $packed = Invoke-WorkflowScript $packOne @{ PROJECT = $found.Values['project']; YEAR = "$year" }
                if ($packed.Exit -ne 0) { Write-Host $packed.Output; Write-Fail "$($repo.Name) $year`: release.yml's pack step exited $($packed.Exit)" }
                else { Write-Pass "$($repo.Name) $year`: release.yml packs $releaseId" }
            }
            $expected = @(foreach ($year in $repo.Modules[$releaseId]) { "$releaseId-0.1.0-revit$year.zip" })
            $actual = @(Get-ChildItem (Join-Path $repo.Dir 'artifacts\release') -Filter *.zip -ErrorAction SilentlyContinue | ForEach-Object Name)
            if (Compare-Object $expected $actual) { Write-Fail "$($repo.Name): release.yml: expected zips [$($expected -join ', ')]; found [$($actual -join ', ')]" }
            else { Write-Pass "$($repo.Name): release.yml zips $($expected -join ', ')" }
            Test-ZipsMapped "$($repo.Name): release.yml" (Join-Path $repo.Dir 'artifacts\release')
            if ($repo.Name -eq 'family') {
                $refusals = [ordered]@{
                    'acme.survey.main/1.0'    = 'is not {id}/v{version}'
                    'acme.nothing/v0.1.0'     = '0 module.huml files have id'
                    'acme.survey.main/v9.9.9' = 'is version 9.9.9, but'
                }
                foreach ($tag in $refusals.Keys) {
                    $refused = Invoke-FindStep $find $tag $repo.Years[0]
                    Test-Content "release.yml refuses tag $tag ('$($refusals[$tag])')" ($refused.Exit -ne 0 -and $refused.Output.Contains($refusals[$tag]))
                }
            }

            $null = Invoke-Step "$($repo.Name): dotnet format --verify-no-changes" @('format', $solution, '--verify-no-changes', '--no-restore')
        }
        finally { Pop-Location }
    }

    # TASK-183 AC#2: every powershell block of a fresh repository's AGENTS.md, as written, from the repository root, in
    # order. A native command that exits non-zero fails its block; only the block marked "# Needs Revit" is skipped.
    $agentsRepo = Join-Path $work 'radkit-module-agents'
    if (Invoke-Step 'radkit-family for the AGENTS.md command check' (@('new', 'radkit-family', '-n', 'Survey', '--org', 'Acme', '-o', $agentsRepo) + (Get-YearArgs $Years))) {
        $blocks = @(Get-PowerShellBlocks (Join-Path $agentsRepo 'AGENTS.md'))
        Test-Content "AGENTS.md lists its commands ($($blocks.Count) powershell blocks)" ($blocks.Count -ge 6)
        Push-Location $agentsRepo
        try {
            for ($b = 0; $b -lt $blocks.Count; $b++) {
                $first = ($blocks[$b] -split "`n" | Where-Object { $_.Trim() } | Select-Object -First 1).Trim()
                $what = "AGENTS.md block $($b + 1) ($first)"
                if ($first -like '# Needs Revit*') { Write-Host "SKIP  $what"; continue }
                $script = "`$ErrorActionPreference = 'Stop'; `$PSNativeCommandUseErrorActionPreference = `$true`n$($blocks[$b])"
                $output = & pwsh -NoProfile -Command $script 2>&1 | Out-String
                if ($LASTEXITCODE -ne 0) { Write-Host $output; Write-Fail "$what exited $LASTEXITCODE" } else { Write-Pass $what }
            }
        }
        finally { Pop-Location }
    }

    # Bad values: generation succeeds (dotnet new can't refuse a value), and the module project's build fails with
    # the message the guard in the csproj gives.
    $year = $Years[0]
    $guards = @(
        @{ What = "bad id '..' (radkit-family)"; Dir = $bad; Project = 'Acme.Modules.Bad.Main'; Message = "module.huml's id is not a plain name" },
        @{ What = "bad id 'a/b' (radkit-submodule)"; Dir = $bad; Project = 'Acme.Modules.Bad.Worse'; Message = "module.huml's id is not a plain name" },
        @{ What = 'names that are not identifiers'; Dir = $noName; Project = 'Acme.Modules.radkit-module-noname.Main'; Message = 'names that are not C# identifiers' }
    )
    foreach ($guard in $guards) {
        $project = Join-Path $guard.Dir "$($guard.Project)\$($guard.Project).csproj"
        if (-not (Test-Path $project)) { Write-Fail "$($guard.What): $project was not generated"; continue }
        Push-Location $guard.Dir
        try {
            $null = Invoke-Dotnet @('restore', $project, "-p:RevitYear=$year")
            $output = & dotnet build $project -c "Release R$($year - 2000)" --no-restore -p:RadKitDeployModule=false 2>&1 | Out-String
        }
        finally { Pop-Location }
        if ($LASTEXITCODE -ne 0 -and $output.Contains($guard.Message)) { Write-Pass "$($guard.What): the build fails with the guard's message" }
        else { Write-Host $output; Write-Fail "$($guard.What): expected the build to fail with '$($guard.Message)'; it exited $LASTEXITCODE" }
    }

    # The SDK must have come from the packed feed.
    foreach ($year in $Years) {
        $metadata = Join-Path $env:NUGET_PACKAGES "radkit.revit.sdk/$year.$version/.nupkg.metadata"
        $source = if (Test-Path $metadata) { (Get-Content $metadata -Raw | ConvertFrom-Json).source } else { '(not restored)' }
        if ($source -eq $feed) { Write-Pass "RadKit.Revit.SDK $year.$version came from the packed feed" }
        else { Write-Fail "RadKit.Revit.SDK $year.$version came from '$source', not the packed feed '$feed'" }
    }
}
catch {
    Write-Fail "stopped: $_"
}
finally {
    foreach ($name in $saved.Keys) {
        if ($null -eq $saved[$name]) { Remove-Item "env:$name" -ErrorAction SilentlyContinue } else { Set-Item "env:$name" $saved[$name] }
    }
    if (-not $Keep -and $failures -eq 0) { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue }
    elseif (Test-Path $work) { Write-Host "Work folder kept: $work" }
}

if ($failures) { Write-Host "$failures module template check(s) failed."; exit 1 }
Write-Host 'Module template: every check passed.'
