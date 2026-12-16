<#
.SYNOPSIS
    TASK-152: self-test of the CI guards. Each gate must pass its good fixture and fail each bad one, so a broken
    gate (one that always passes) is caught in CI rather than when a regression slips through.
#>
$ErrorActionPreference = 'Stop'
$fixtures = Join-Path $PSScriptRoot 'fixtures'
$work = Join-Path ([IO.Path]::GetTempPath()) "radkit-ci-guards-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $work | Out-Null
$failures = 0

function Write-Floor([string]$Name, [string]$Body) {
    $path = Join-Path $work $Name
    Set-Content -LiteralPath $path -Value "@{`n$Body`n}" -Encoding utf8
    $path
}

function Assert-Exit([string]$Case, [int]$Expected, [scriptblock]$Run) {
    $output = & $Run 2>&1 | Out-String
    $actual = $LASTEXITCODE
    if ($actual -eq $Expected) {
        Write-Host "PASS  $Case (exit $actual)"
    } else {
        $script:failures++
        Write-Host "::error::CI guard self-test '$Case' exited $actual, expected $Expected. Output: $output"
    }
}

try {
    $trxGate = Join-Path $PSScriptRoot 'Test-TrxGate.ps1'
    $floor2 = Write-Floor 'count2.psd1' '    2026 = 2'
    $floor3 = Write-Floor 'count3.psd1' '    2026 = 3'
    Assert-Exit 'TRX gate: all passed, at the floor' 0 { pwsh -NoProfile -File $trxGate -ResultsDirectory "$fixtures/trx-ok" -Year 2026 -FloorFile $floor2 }
    Assert-Exit 'TRX gate: below the floor' 1 { pwsh -NoProfile -File $trxGate -ResultsDirectory "$fixtures/trx-ok" -Year 2026 -FloorFile $floor3 }
    Assert-Exit 'TRX gate: a skipped test' 1 { pwsh -NoProfile -File $trxGate -ResultsDirectory "$fixtures/trx-skipped" -Year 2026 -FloorFile $floor2 }
    Assert-Exit 'TRX gate: no floor for the year' 1 { pwsh -NoProfile -File $trxGate -ResultsDirectory "$fixtures/trx-ok" -Year 2099 -FloorFile $floor2 }

    # TASK-354: the in-Revit report check. Each case asserts the exit code AND what it printed.
    $inRevit = Join-Path $PSScriptRoot 'Test-InRevitTrx.ps1'
    function Assert-InRevit([string]$Case, [int]$Expected, [string]$Pattern, [string[]]$GateArgs) {
        $output = pwsh -NoProfile -File $inRevit @GateArgs 2>&1 | Out-String
        if ($LASTEXITCODE -eq $Expected -and $output -match $Pattern) { Write-Host "PASS  In-Revit report: $Case (exit $LASTEXITCODE)" }
        else { $script:failures++; Write-Host "::error::CI guard self-test 'In-Revit report: $Case' exited $LASTEXITCODE, expected $Expected and output matching '$Pattern'. Output: $output" }
    }
    $intact = Join-Path $fixtures 'trx-intact/results.trx'
    Assert-InRevit 'an intact report' 0 'In-Revit report OK: 2 results, 2 distinct tests' @('-TrxPath', $intact)
    Assert-InRevit 'a report with a result listed twice' 1 '3 results but only 2 distinct tests.*Fixture\.InRevitTests\.AlsoPasses x2' @('-TrxPath', (Join-Path $fixtures 'trx-garbled/results.trx'))
    Assert-InRevit 'an expected test with no result' 1 '1 expected test\(s\) have no result: Fixture\.InRevitTests\.Third' @('-TrxPath', $intact, '-ExpectedTests', 'Fixture.InRevitTests.Passes,Fixture.InRevitTests.AlsoPasses,Fixture.InRevitTests.Third')
    Assert-InRevit 'every expected test has a result' 0 'In-Revit report OK' @('-TrxPath', $intact, '-ExpectedTests', 'Fixture.InRevitTests.Passes,Fixture.InRevitTests.AlsoPasses')
    Assert-InRevit 'a report with no result at all' 1 'holds no result at all.*No test is available in Fixture\.InRevitTests\.dll' @('-TrxPath', (Join-Path $fixtures 'trx-empty/results.trx'))
    Assert-InRevit 'no TRX' 1 'No TRX at' @('-TrxPath', (Join-Path $work 'missing.trx'))
    Assert-InRevit 'no test assembly' 1 'No test assembly at' @('-TrxPath', $intact, '-TestAssembly', (Join-Path $work 'missing.dll'))
    # The expected tests come from the built assembly's metadata (a [Test] in a doc comment must not count). CI builds
    # the in-Revit project with the solution before this runs; a local run without that build says so and moves on.
    $assembly = Get-ChildItem (Join-Path $PSScriptRoot '../../src/RadKit.Revit.SDK.IntegrationTests/bin') -Recurse -Filter 'RadKit.Revit.SDK.IntegrationTests.dll' -ErrorAction SilentlyContinue |
        Where-Object { $_.Directory.Name -eq 'net10.0-windows' } | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($assembly) {
        Assert-InRevit "the real assembly's tests, against a two-test report" 1 'expected test\(s\) have no result: .*RibbonIntegrationTests\.Reload_ANewPanel_IsBuiltOnItsOwn' @('-TrxPath', $intact, '-TestAssembly', $assembly.FullName)
    } else {
        Write-Host 'NOTE  In-Revit report: the in-Revit test assembly is not built here; its metadata case runs in CI'
    }

    $ratchet = Join-Path $PSScriptRoot 'Test-CoverageRatchet.ps1'
    $cobertura = Join-Path $fixtures 'coverage.cobertura.xml'
    $atFloor = Write-Floor 'cov-at.psd1' "    'RadKit.Revit.Core/Loader' = 50.0`n    'RadKit.Revit.Core/(root)' = 100.0"
    $inTolerance = Write-Floor 'cov-tol.psd1' "    'RadKit.Revit.Core/Loader' = 50.4"
    $dropped = Write-Floor 'cov-drop.psd1' "    'RadKit.Revit.Core/Loader' = 60.0"
    $gone = Write-Floor 'cov-gone.psd1' "    'RadKit.Revit.Core/Removed' = 10.0"
    Assert-Exit 'Coverage: at the floor (duplicate line counted once, obj/ and fixtures ignored)' 0 { pwsh -NoProfile -File $ratchet -CoberturaPath $cobertura -FloorFile $atFloor }
    Assert-Exit 'Coverage: within the tolerance' 0 { pwsh -NoProfile -File $ratchet -CoberturaPath $cobertura -FloorFile $inTolerance }
    Assert-Exit 'Coverage: a folder dropped' 1 { pwsh -NoProfile -File $ratchet -CoberturaPath $cobertura -FloorFile $dropped }
    Assert-Exit 'Coverage: a floored folder disappeared' 1 { pwsh -NoProfile -File $ratchet -CoberturaPath $cobertura -FloorFile $gone }

    $updated = Join-Path $work 'cov-updated.psd1'
    Assert-Exit 'Coverage: -Update writes floors' 0 { pwsh -NoProfile -File $ratchet -CoberturaPath $cobertura -FloorFile $updated -Update }
    $written = Import-PowerShellDataFile -LiteralPath $updated
    if ($written['RadKit.Revit.Core/Loader'] -ne 50.0 -or $written['RadKit.Revit.Core/(root)'] -ne 100.0 -or $written.Count -ne 2) {
        $failures++
        Write-Host "::error::CI guard self-test '-Update floors' wrote: $(($written.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }) -join ', ')"
    } else {
        Write-Host 'PASS  Coverage: -Update floors are Loader 50.0 and (root) 100.0, nothing else'
    }

    # TASK-128: the release guard. Each case asserts the exit code AND what it printed, so a case cannot pass by
    # failing (or succeeding) for another reason.
    $releaseInfo = Join-Path $PSScriptRoot 'Get-ReleaseInfo.ps1'
    $notesDir = New-Item -ItemType Directory -Path (Join-Path $work 'notes')
    $supported = '**Supported Revit versions:** Revit 2025.5 and later.'
    $links = 'See [CHANGELOG.md](https://example.test/CHANGELOG.md) and [SECURITY.md](https://example.test/SECURITY.md).'
    Set-Content -LiteralPath (Join-Path $notesDir '1.0.0.md') -Value "Notes.`n`n$supported`n`n$links" -Encoding utf8
    Set-Content -LiteralPath (Join-Path $notesDir '1.0.3.md') -Value "Notes.`n`n$supported" -Encoding utf8
    Set-Content -LiteralPath (Join-Path $notesDir '1.0.1.md') -Value "Notes without the paragraph." -Encoding utf8
    Set-Content -LiteralPath (Join-Path $notesDir '1.0.2.md') -Value "  `n`t " -Encoding utf8
    function Write-Props([string]$Version) {
        $path = Join-Path $work "props-$Version.props"
        Set-Content -LiteralPath $path -Value "<Project><PropertyGroup><Version>$Version</Version></PropertyGroup></Project>" -Encoding utf8
        $path
    }
    function Assert-Release([string]$Case, [int]$Expected, [string]$Pattern, [string]$Ref, [string]$Version, [switch]$Publish) {
        $props = Write-Props $Version
        $output = & { pwsh -NoProfile -File $releaseInfo -Ref $Ref -PropsPath $props -NotesDirectory $notesDir -Publish:$Publish } 2>&1 | Out-String
        if ($LASTEXITCODE -eq $Expected -and $output -match $Pattern) { Write-Host "PASS  Release guard: $Case" }
        else { $script:failures++; Write-Host "::error::CI guard self-test 'Release guard: $Case' exited $LASTEXITCODE, expected $Expected and output matching '$Pattern'. Output: $output" }
    }
    $master = 'refs/heads/master'
    Assert-Release 'a stable version from master' 0 '(?m)^tag=v1\.0\.0\r?$[\s\S]*^prerelease=false\r?$[\s\S]*^asset=RADkit\.bundle-1\.0\.0\.zip' $master 1.0.0 -Publish
    Assert-Release 'a release candidate is a prerelease' 0 '(?m)^prerelease=true\r?$' $master 1.0.0-rc.1
    Assert-Release 'a branch dispatch fails' 1 'from master only' 'refs/heads/feature' 1.0.0 -Publish
    Assert-Release 'a tag dispatch fails' 1 'from master only' 'refs/tags/v1.0.0' 1.0.0
    Assert-Release 'build metadata is not a release version' 1 'not a release version' $master '1.0.0+build.5'
    Assert-Release 'publishing without notes fails' 1 'No release notes for 1\.0\.0-rc\.1' $master 1.0.0-rc.1 -Publish
    Assert-Release 'a dry run without notes warns and goes on' 0 '::warning::No release notes' $master 1.0.0-rc.1
    Assert-Release 'publishing notes without the supported-versions paragraph fails' 1 'lack the \*\*Supported Revit versions' $master 1.0.1 -Publish
    Assert-Release 'publishing whitespace-only notes fails' 1 'No release notes for 1\.0\.2' $master 1.0.2 -Publish
    Assert-Release 'publishing notes that link neither CHANGELOG.md nor SECURITY.md fails (TASK-196)' 1 'link CHANGELOG\.md and SECURITY\.md' $master 1.0.3 -Publish
    Assert-Release 'a leading zero in a numeric prerelease identifier is not SemVer' 1 'not a release version' $master '1.0.0-rc.01'
    # The default notes folder, so the case holds wherever the runner keeps its temp folder (a hosted runner's is on
    # another drive than the workspace, where no relative path exists).
    $defaultNotes = & { pwsh -NoProfile -File $releaseInfo -Ref $master -PropsPath (Write-Props 9.9.9) } 2>&1 | Out-String
    if ($LASTEXITCODE -eq 0 -and $defaultNotes -match '(?m)^notes=docs/release/notes/9\.9\.9\.md\r?$') {
        Write-Host 'PASS  Release guard: the notes path is relative to the repository'
    } else {
        $failures++
        Write-Host "::error::CI guard self-test 'Release guard: the notes path is relative to the repository' exited $LASTEXITCODE. Output: $defaultNotes"
    }

    # TASK-131: the public-API version policy, on fixture Unshipped files (apostrophes, commas and semicolons
    # in the lines, as real signatures have).
    $probe = Join-Path $fixtures 'api-policy/Probe.proj'
    # Each case asserts the exit code AND which error it gave (or none), so a case can't pass by failing for
    # another reason.
    function Assert-ApiPolicy([string]$Case, [string]$Version, [string]$Baseline, [string]$Unshipped, [string]$Expect) {
        $output = dotnet msbuild $probe -nologo -clp:ForceNoAlign -t:RadKitCheckApiVersionPolicy "-p:Version=$Version" "-p:RadKitApiBaselineVersion=$Baseline" "-p:RadKitPublicApiUnshipped=$(Join-Path $fixtures "api-policy/$Unshipped")" 2>&1 | Out-String
        $errors = @([regex]::Matches($output, 'error[^:]*: ([^\r\n]*)') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)
        $ok = if ($Expect) { $LASTEXITCODE -eq 1 -and $errors.Count -eq 1 -and $errors[0] -match $Expect -and $output -match 'compatibility\.md' } else { $LASTEXITCODE -eq 0 }
        if ($ok) { Write-Host "PASS  API policy: $Case" }
        else { $script:failures++; Write-Host "::error::CI guard self-test 'API policy: $Case' exited $LASTEXITCODE with errors [$($errors -join ' | ')]; expected $(if ($Expect) { "one error matching '$Expect'" } else { 'success' })." }
    }
    $patch = 'is a patch release over'; $removal = 'removes or changes public API'
    Assert-ApiPolicy 'additions, Version not yet bumped (equals the baseline)' 1.0.0 1.0.0 adds.txt ''
    Assert-ApiPolicy 'nothing recorded, patch release' 1.0.1 1.0.0 none.txt ''
    Assert-ApiPolicy 'additions in a patch release' 1.0.1 1.0.0 adds.txt "Probe 1\.0\.1 $patch 1\.0\.0"
    Assert-ApiPolicy 'additions in a patch prerelease' 1.0.1-rc.1 1.0.0 adds.txt $patch
    Assert-ApiPolicy 'additions in a new minor' 1.1.0 1.0.0 adds.txt ''
    Assert-ApiPolicy 'a removal in a new minor' 1.1.0 1.0.0 removes.txt $removal
    Assert-ApiPolicy 'a removal in a new major prerelease' 2.0.0-rc.1 1.0.0 removes.txt ''
    Assert-ApiPolicy 'a removal in 0.x stays in major 0' 0.10.0 0.9.1 removes.txt $removal
    Assert-ApiPolicy 'Version below the baseline' 0.9.0 0.9.1 none.txt 'is below RadKitApiBaselineVersion'
    Assert-ApiPolicy 'Version below the baseline, across a minor' 0.9.1 1.0.0 none.txt 'is below RadKitApiBaselineVersion'
    Assert-ApiPolicy 'baseline not a release version' 1.0.0 next none.txt 'must be a stable release version'
    Assert-ApiPolicy 'baseline a prerelease' 1.0.0 1.0.0-rc.1 none.txt 'must be a stable release version'
    Assert-ApiPolicy 'Version not major.minor.patch' 1.0 0.9.1 none.txt 'must start major.minor.patch'
    Assert-ApiPolicy 'Unshipped file missing' 1.0.0 1.0.0 missing.txt 'is missing'
    Assert-ApiPolicy 'the next real step: 0.9.1 to 1.0.0 with additions' 1.0.0 0.9.1 adds.txt ''
    Assert-ApiPolicy 'the next real step: 0.9.1 to 1.0.0 with removals' 1.0.0 0.9.1 removes.txt ''
    Assert-ApiPolicy 'additions in a new major' 2.0.0 1.3.2 adds.txt ''
    Assert-ApiPolicy 'stale baseline: a patch over an unmoved baseline' 1.0.1 0.9.1 adds.txt 'older than the last release'
    Assert-ApiPolicy 'stale baseline: a minor over an unmoved baseline' 1.1.0 0.9.1 none.txt 'older than the last release'
    Assert-ApiPolicy 'a minor over a baseline in the same major' 1.2.0 1.0.0 adds.txt ''

    # TASK-323: the usage floor for unattended work, at the owner's examples (a Sunday 16:00 reset: at least 5% left
    # at Saturday 16:00, at least 20% at Wednesday 16:00). Each case asserts the exit code and which message it gave.
    $usageFloor = Join-Path $PSScriptRoot '..' 'Test-UsageFloor.ps1'
    $reset = [DateTimeOffset]::new(2026, 12, 13, 16, 0, 0, [TimeSpan]::Zero)
    $saturday = $reset.AddDays(-1); $wednesday = $reset.AddDays(-4)
    function Write-Meter([string]$Name, [double]$Used, [DateTimeOffset]$At, [DateTimeOffset]$Resets = $reset) {
        $path = Join-Path $work $Name
        Set-Content -LiteralPath $path -Encoding utf8 -Value (@{
                used_percentage = $Used; resets_at = $Resets.ToUnixTimeSeconds(); at = $At.ToUnixTimeSeconds() } | ConvertTo-Json)
        $path
    }
    function Assert-Usage([string]$Case, [int]$Expected, [string]$Pattern, [string]$Meter, [DateTimeOffset]$Now) {
        $output = & { pwsh -NoProfile -File $usageFloor -MeterFile $Meter -Now $Now.ToString('o') } 2>&1 | Out-String
        if ($LASTEXITCODE -eq $Expected -and $output -match $Pattern) { Write-Host "PASS  Usage floor: $Case" }
        else { $script:failures++; Write-Host "::error::CI guard self-test 'Usage floor: $Case' exited $LASTEXITCODE, expected $Expected matching '$Pattern'. Output: $output" }
    }
    Assert-Usage 'Saturday 16:00, 6% left over a 5% floor' 0 '^ok: .*floor 5\.0%' (Write-Meter sat-ok.json 94 $saturday) $saturday
    Assert-Usage 'Saturday 16:00, exactly at the 5% floor' 0 '^ok: ' (Write-Meter sat-at.json 95 $saturday) $saturday
    Assert-Usage 'Saturday 16:00, 4% left under a 5% floor' 1 '^stop: below the usage floor: .*floor 5\.0%' (Write-Meter sat-low.json 96 $saturday) $saturday
    Assert-Usage 'Wednesday 16:00, 21% left over a 20% floor' 0 '^ok: .*floor 20\.0%' (Write-Meter wed-ok.json 79 $wednesday) $wednesday
    Assert-Usage 'Wednesday 16:00, 19% left under a 20% floor' 1 '^stop: below the usage floor: .*floor 20\.0%' (Write-Meter wed-low.json 81 $wednesday) $wednesday
    Assert-Usage 'no reading' 1 '^stop: no usage reading' (Join-Path $work 'missing-meter.json') $wednesday
    Assert-Usage 'a reading older than 6 hours' 1 '^stop: the usage reading is 7\.0 hours old' (Write-Meter stale.json 10 $wednesday.AddHours(-7)) $wednesday
    Assert-Usage 'a reading from before the reset' 1 '^stop: the usage reading is from before the weekly reset' (Write-Meter old-week.json 10 $reset.AddHours(-1)) $reset.AddHours(1)
    $garbled = Join-Path $work 'garbled-meter.json'; Set-Content -LiteralPath $garbled -Value '{ not json'
    Assert-Usage 'an unreadable reading' 1 '^stop: the usage reading in .* cannot be read' $garbled $wednesday

    # TASK-356: the smoke helper's theme switch and theme reading. Revit.ini is UTF-16 LE with a BOM, and the user's
    # file must come back byte for byte. Each case imports the module in its own pwsh with TEMP in the work folder, so
    # its held items are not the real ones. Each asserts what the case printed.
    $smokeModule = Join-Path $PSScriptRoot '..' 'smoke' 'RadKitSmoke.psm1'
    function Assert-Smoke([string]$Case, [string]$Pattern, [scriptblock]$Body, [object[]]$Data = @()) {
        $dir = Join-Path $work "smoke-$([guid]::NewGuid().ToString('N'))"
        New-Item -ItemType Directory $dir | Out-Null
        $output = pwsh -NoProfile -Command $Body -args (@($smokeModule, $dir) + $Data) 2>&1 | Out-String
        if ($output -match $Pattern) { Write-Host "PASS  Smoke helper: $Case" }
        else { $script:failures++; Write-Host "::error::CI guard self-test 'Smoke helper: $Case' printed no match for '$Pattern'. Output: $output" }
    }
    $iniCase = {
        param($module, $dir, $original, $theme)
        $env:TEMP = $dir; Import-Module $module
        $ini = Join-Path $dir 'Revit.ini'
        [IO.File]::WriteAllText($ini, $original, [Text.Encoding]::Unicode)
        $before = [IO.File]::ReadAllBytes($ini)
        try { Set-SmokeRevitTheme -IniPath $ini -Theme $theme } catch { "error: $_" }
        $bytes = [IO.File]::ReadAllBytes($ini)
        "untouched=$([Linq.Enumerable]::SequenceEqual([byte[]]$before, [byte[]]$bytes)) held=$(@(Get-ChildItem (Join-Path $dir 'radkit-smoke-held') -Directory -ErrorAction SilentlyContinue).Count)"
        $text = [Text.Encoding]::Unicode.GetString($bytes, 2, $bytes.Length - 2)
        $frame = [regex]::Match($text, '(?ms)^\[AppFrame\][^\[]*')
        $follow = [regex]::Match($frame.Value, '(?m)^FollowSystemColorTheme=(\d)')
        "bom=$('{0:X2}{1:X2}' -f $bytes[0], $bytes[1]) frame=$([regex]::Match($frame.Value, '(?m)^Theme=(\d)').Groups[1].Value) follow=$(if ($follow.Success) { $follow.Groups[1].Value } else { 'none' }) colors=$([regex]::Match($text, '(?ms)^\[Colors\][^\[]*?^Theme=(\d)').Groups[1].Value)"
        [IO.File]::WriteAllText($ini, 'Revit rewrote it on exit', [Text.Encoding]::UTF8)
        [void](Restore-SmokeHeld)
        "restored=$([Linq.Enumerable]::SequenceEqual([byte[]]$before, [byte[]][IO.File]::ReadAllBytes($ini)))"
    }
    $ini2026 = "[Colors]`r`nTheme=7`r`n[AppFrame]`r`nFollowSystemColorTheme=1`r`nTheme=1`r`n[Other]`r`nX=1`r`n"
    $ini2025 = "[AppFrame]`r`nTheme=0`r`n"
    Assert-Smoke 'dark on a 2026 ini: [AppFrame] only, Windows theme off, UTF-16 kept, restored byte for byte' `
        '(?s)bom=FFFE frame=0 follow=0 colors=7.*restored=True' $iniCase $ini2026, Dark
    Assert-Smoke 'light on a 2025 ini: no FollowSystemColorTheme added' `
        '(?s)bom=FFFE frame=1 follow=none .*restored=True' $iniCase $ini2025, Light
    Assert-Smoke 'an ini without [AppFrame] Theme: refused, file untouched, nothing held' `
        '(?s)error: .*no \[AppFrame\] Theme.*untouched=True held=0' $iniCase "[Colors]`r`nTheme=7`r`n", Dark
    Assert-Smoke 'a ribbon image reads dark or light by its brightness' '(?s)dark=Dark.*light=Light' {
        param($module, $dir)
        Import-Module $module; Add-Type -AssemblyName System.Drawing
        foreach ($shade in @{ Name = 'dark'; Colour = [System.Drawing.Color]::FromArgb(59, 68, 83) }, @{ Name = 'light'; Colour = [System.Drawing.Color]::FromArgb(238, 238, 238) }) {
            $bmp = [System.Drawing.Bitmap]::new(64, 32)
            $g = [System.Drawing.Graphics]::FromImage($bmp); $g.Clear($shade.Colour); $g.Dispose()
            "$($shade.Name)=$(Get-SmokeImageTheme -Image $bmp)"
            $bmp.Dispose()
        }
    }
    # TASK-358: a log entry is a header line with its message on the next line (and any exception after it), so a
    # warning is reported with its message, not as a bare header.
    Assert-Smoke 'a session log''s warnings and errors are reported with their messages' `
        '(?s)<09:00:01\.000 \[WRN\] Icon file x\.png is missing>\r?\n<09:00:02\.000 \[ERR\] Failed to build button Ping>\r?\n<09:00:04\.000 \[FTL\] Start-up failed>\r?\n<09:00:05\.000 \[WRN\]>\r?\ncount=4' {
        param($module, $dir)
        Import-Module $module
        $lines = @(
            '09:00:00.000 [INF] [] [] [user:] [doc:]', '  Loading modules',
            '09:00:01.000 [WRN] [rad.alpha] [] [user:] [doc:]', '  Icon file x.png is missing',
            '09:00:02.000 [ERR] [] [] [user:] [doc:]', '  Failed to build button Ping', 'System.InvalidOperationException: Injected.', '   at X.Y()',
            '09:00:03.000 [DBG] [] [] [user:] [doc:]', '  [WRN] in a message is not a header',
            '09:00:04.000 [FTL] [] [] [user:] [doc:]', '  Start-up failed',
            '09:00:05.000 [WRN] [] [] [user:] [doc:]')
        $issues = @(Select-SmokeLogIssue -Line $lines)
        $issues | ForEach-Object { "<$_>" }
        "count=$($issues.Count)"
    }
} finally {
    Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
}

if ($failures -gt 0) { exit 1 }
Write-Host 'CI guard self-tests: all passed.'
exit 0
