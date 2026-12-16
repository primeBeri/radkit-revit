<#
.SYNOPSIS
    TASK-182 AC#1-3: the one command, `dotnet build <module> -t:RadKitPack`, packs AlphaModule for every Revit year.

.DESCRIPTION
    Runs RadKitPack on src/modules/AlphaModule with a locked restore, then checks the output: exactly one zip per year,
    named {id}-{version}-revit{year}.zip from module.huml; each holds AlphaModule.dll and module.huml and no assembly
    Core's Default ALC serves; and each DLL references that year's RevitAPI major. CI uploads the zips (the RC module,
    D-15). Needs every year's Revit reference packages, so it runs in the bundle job, which builds every year.

.EXAMPLE
    pwsh tools/ci/Test-ModulePack.ps1
#>
param([string]$Output = (Join-Path (Split-Path $PSScriptRoot -Parent | Split-Path -Parent) 'artifacts/module-packages'))
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent | Split-Path -Parent
$project = Join-Path $repoRoot 'src/modules/AlphaModule/AlphaModule.csproj'
$manifest = Get-Content (Join-Path $repoRoot 'src/modules/AlphaModule/module.huml') -Raw
$id = [regex]::Match($manifest, '(?m)^id:\s*"([^"]+)"').Groups[1].Value
$version = [regex]::Match($manifest, '(?m)^version:\s*"([^"]+)"').Groups[1].Value
$years = 2025, 2026, 2027
. (Join-Path $PSScriptRoot 'MachinePaths.ps1')

# One build: its exit code, log, first errors and RADKIT codes.
function Invoke-Build([string]$Project, [string[]]$Arguments) {
    $log = & dotnet build $Project -nologo -clp:ForceNoAlign @Arguments 2>&1 | Out-String
    [pscustomobject]@{ Exit = $LASTEXITCODE; Log = $log
        Errors = ([regex]::Matches($log, 'error [^\r\n]*') | Select-Object -First 5 | ForEach-Object Value) -join ' | '
        Codes  = @([regex]::Matches($log, 'error (RADKIT\d{3})') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique) }
}
# The output folder is quoted inside the argument: MSBuild splits -p: values on , and ;.
function Invoke-Pack([string]$To, [string[]]$Extra) {
    Invoke-Build $project (@('-t:RadKitPack', '-p:RestoreLockedMode=true', "-p:RadKitPackageOutputPath=`"$To`"") + $Extra)
}
# Only the zips this script writes are removed: -Output may be any folder.
Get-ChildItem $Output -Filter '*.zip' -File -ErrorAction SilentlyContinue | Remove-Item
$run = Invoke-Pack $Output @()
if ($run.Exit -ne 0) { Write-Host "::error::RadKitPack on AlphaModule exited $($run.Exit). Errors: $($run.Errors)"; exit 1 }

Add-Type -AssemblyName System.IO.Compression.FileSystem
$failures = 0
$expectedNames = $years | ForEach-Object { "$id-$version-revit$_.zip" }
$actualNames = @(Get-ChildItem $Output -File | ForEach-Object Name | Sort-Object)
if (Compare-Object $actualNames $expectedNames) {
    Write-Host "::error::RadKitPack wrote [$($actualNames -join ', ')]; expected [$($expectedNames -join ', ')] (id and version from module.huml)."
    exit 1
}
foreach ($year in $years) {
    $zip = Join-Path $Output "$id-$version-revit$year.zip"
    $archive = [IO.Compression.ZipFile]::OpenRead($zip)
    try {
        $entries = @($archive.Entries | ForEach-Object FullName)
        $leaked = @($entries | Where-Object { $_ -match '(^|/)(RadKit\.Revit\.SDK|RevitAPI|RevitAPIUI|AdWindows|Nice3point|Wpf\.Ui)[^/]*\.dll$' })
        $missing = @('AlphaModule.dll', 'module.huml') | Where-Object { $_ -notin $entries }
        $majors = foreach ($entry in $archive.Entries | Where-Object { $_.FullName -like '*.dll' }) {
            $buffer = [IO.MemoryStream]::new()
            $stream = $entry.Open(); try { $stream.CopyTo($buffer) } finally { $stream.Dispose() }
            $buffer.Position = 0
            $pe = [System.Reflection.PortableExecutable.PEReader]::new($buffer)
            try {
                if (-not $pe.HasMetadata) { continue }
                $md = [System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
                $md.AssemblyReferences | ForEach-Object { $md.GetAssemblyReference($_) } |
                    Where-Object { $md.GetString($_.Name) -in 'RevitAPI', 'RevitAPIUI' } | ForEach-Object { "$($entry.FullName):$($md.GetString($_.Name))=$($_.Version.Major)" }
            } finally { $pe.Dispose() }
        }
    } finally { $archive.Dispose() }
    $wrong = @($majors | Where-Object { $_ -notmatch "=$($year - 2000)$" })
    if ($missing.Count -or $leaked.Count -or $wrong.Count -or -not $majors) {
        $failures++
        Write-Host "::error::$(Split-Path $zip -Leaf): missing [$($missing -join ', ')], contract assemblies [$($leaked -join ', ')], RevitAPI majors [$($majors -join ', ')] (expected $($year - 2000))."
    } else { Write-Host "PASS  $(Split-Path $zip -Leaf): $($entries.Count) entries, RevitAPI [$($majors -join ', ')]" }
    # TASK-280: no DLL or PDB in the zip names this machine's folders.
    $machine = @(Get-ZipMachinePathProblem $zip)
    if ($machine.Count) { $failures++; Write-Host "::error::$(Split-Path $zip -Leaf): $($machine -join '; ')" }
    else { Write-Host "PASS  $(Split-Path $zip -Leaf): every DLL's PDB path and every PDB document is mapped (/_/)" }
}

# An output folder with a comma, a space and an ampersand reaches each year's build whole: MSBuild splits -p: values on
# , and ;, and Exec runs its command through cmd, where & ends a command.
$odd = Join-Path ([IO.Path]::GetTempPath()) "radkit pack, R&D $([guid]::NewGuid().ToString('N'))"
try {
    $run = Invoke-Pack $odd @('-p:RadKitPackYears=2026')
    if ($run.Exit -ne 0 -or -not (Test-Path (Join-Path $odd "$id-$version-revit2026.zip"))) {
        $failures++
        Write-Host "::error::RadKitPack into '$odd' exited $($run.Exit) without its zip. Errors: $($run.Errors)"
    } else { Write-Host "PASS  an output folder with a comma, a space and an ampersand ('$odd')" }
} finally { Remove-Item -LiteralPath $odd -Recurse -Force -ErrorAction SilentlyContinue }

# TASK-249: RadKitPackReleaseNotes given to RadKitPack reaches each year's build (through the environment, as the output
# folder does), so the zip gets its sidecar with the notes. The notes sit in a folder with a comma and an ampersand.
$notesDir = Join-Path ([IO.Path]::GetTempPath()) "radkit notes, R&D $([guid]::NewGuid().ToString('N'))"
try {
    New-Item -ItemType Directory $notesDir | Out-Null
    $notes = Join-Path $notesDir 'notes.md'
    Set-Content -LiteralPath $notes 'Packed with "notes".'
    $out = Join-Path $notesDir 'out'
    $run = Invoke-Pack $out @('-p:RadKitPackYears=2026', "-p:RadKitPackReleaseNotes=`"$notes`"")
    $sidecar = Join-Path $out "$id-$version-revit2026.huml"
    $text = if (Test-Path -LiteralPath $sidecar) { Get-Content -LiteralPath $sidecar -Raw } else { '' }
    if ($run.Exit -ne 0 -or $text -notmatch '(?m)^release-notes: "Packed with \\"notes\\"\."$' -or $text -notmatch "(?m)^id: `"$([regex]::Escape($id))`"$") {
        $failures++
        Write-Host "::error::RadKitPack with RadKitPackReleaseNotes exited $($run.Exit); its sidecar holds [$text]. Errors: $($run.Errors)"
    } else { Write-Host 'PASS  RadKitPackReleaseNotes reaches the year''s build: the zip has its sidecar, with the notes' }
} finally { Remove-Item -LiteralPath $notesDir -Recurse -Force -ErrorAction SilentlyContinue }

# RADKIT010: no year is left once the manifest's range (min-revit-version 2025) is applied.
$run = Invoke-Pack (Join-Path ([IO.Path]::GetTempPath()) 'radkit-pack-none') @('-p:RadKitPackYears=2024')
if ($run.Exit -eq 0 -or ($run.Codes -join ',') -ne 'RADKIT010') {
    $failures++
    Write-Host "::error::RadKitPack with RadKitPackYears=2024 exited $($run.Exit) with [$($run.Codes -join ', ')]; expected only RADKIT010."
} else { Write-Host 'PASS  RADKIT010: years outside the manifest range are not packed' }

# RADKIT011 (TASK-280): a year's pack whose paths are not mapped fails and names the file. Globals beat the targets'
# deterministic settings; RadKitPack's outer -p: would not reach the year's build, so this one is built directly.
$leak = Invoke-Build $project @('-c', 'Release', '-p:RevitYear=2026', '-p:RadKitPackModule=true', '-p:RadKitDeployModule=false',
    '-p:RestoreLockedMode=true', '-p:ContinuousIntegrationBuild=false', '-p:DeterministicSourcePaths=false', '-p:PathMap=Q:\nowhere=/x/',
    "-p:RadKitPackageOutputPath=`"$(Join-Path ([IO.Path]::GetTempPath()) 'radkit-pack-leak')`"")
if ($leak.Exit -eq 0 -or ($leak.Codes -join ',') -ne 'RADKIT011' -or $leak.Log -notmatch 'AlphaModule\.dll') {
    $failures++
    Write-Host "::error::A pack with unmapped paths exited $($leak.Exit) with [$($leak.Codes -join ', ')]; expected only RADKIT011, naming AlphaModule.dll."
} else { Write-Host 'PASS  RADKIT011: a pack whose DLL names this machine''s folders fails, naming the file' }
# TASK-318 (owner decision B): a payload file that came from a NuGet package and holds this machine's path is a RADKIT011
# warning naming the package (its author cannot rebuild it); the module's own file stays the error. The check runs on
# crafted payload items in a bare project that imports only the SDK's targets.
$probe = Join-Path ([IO.Path]::GetTempPath()) "radkit-011-$([guid]::NewGuid().ToString('N').Substring(0, 8))"
New-Item -ItemType Directory $probe | Out-Null
try {
    $machineText = "built in $env:USERPROFILE\src\vendor\Thing.cs"
    Set-Content (Join-Path $probe 'Vendor.dll') $machineText
    Set-Content (Join-Path $probe 'Own.dll') $machineText
    $targets = Join-Path $repoRoot 'src/RadKit.Revit.SDK/build/RadKit.Revit.SDK.targets'
    @"
<Project>
  <Import Project="$targets" />
  <ItemGroup>
    <RadKitModulePayload Include="Vendor.dll" NuGetPackageId="Acme.Vendor" NuGetPackageVersion="1.2.3" />
    <RadKitModulePayload Include="Own.dll" />
  </ItemGroup>
</Project>
"@ | Set-Content (Join-Path $probe 'probe.proj')
    $log = & dotnet msbuild (Join-Path $probe 'probe.proj') -nologo -clp:ForceNoAlign -t:_RadKitCheckMachinePaths `
        -p:AssemblyName=Probe -p:RadKitModuleRevitYear=2026 2>&1 | Out-String
    $warning = [regex]::Match($log, 'warning RADKIT011[^\r\n]*').Value
    $error011 = [regex]::Match($log, 'error RADKIT011[^\r\n]*').Value
    if ($LASTEXITCODE -eq 0 -or $warning -notmatch 'Vendor\.dll' -or $warning -notmatch 'Acme\.Vendor 1\.2\.3' -or $warning -match 'Own\.dll' -or
        $error011 -notmatch 'Own\.dll' -or $error011 -match 'Vendor\.dll') {
        $failures++
        Write-Host "::error::RADKIT011 on a package's file and an own file: expected a warning naming Vendor.dll and Acme.Vendor 1.2.3, and an error naming only Own.dll. Got exit $LASTEXITCODE, warning [$warning], error [$error011]. $([regex]::Match($log, 'error [^\r\n]*').Value)"
    } else { Write-Host 'PASS  RADKIT011: a package''s file is a warning naming the package; the module''s own file is the error' }
} finally { Remove-Item -LiteralPath $probe -Recurse -Force -ErrorAction SilentlyContinue }

# The leak build left a DLL with local paths in obj: the next pack's zip is clean. (Its different PathMap already forces a
# recompile; RadKitPack's --no-incremental is what makes that certain for any earlier build.)
$run = Invoke-Pack $Output @('-p:RadKitPackYears=2026')
$machine = @(Get-ZipMachinePathProblem (Join-Path $Output "$id-$version-revit2026.zip"))
if ($run.Exit -ne 0 -or $machine.Count) {
    $failures++
    Write-Host "::error::RadKitPack after a build with local paths exited $($run.Exit); $($machine -join '; ')"
} else { Write-Host 'PASS  RadKitPack after a build with local paths: the zip is clean (no DLL kept from that build)' }

# TASK-280: a copy of AlphaModule in a folder whose name holds , and = (the compiler's /pathmap separators) and a %...% pair
# (TASK-319: cmd expanded it when the year's build was started through Exec, so the child found no project), with a helper
# project that does not import RAD-kit's targets (its own empty Directory.Build.*): the pack builds, the helper's DLL and
# PDB travel in the zip, and every path in it is mapped. The helper is reached only by the child's global
# ContinuousIntegrationBuild, and the copy's PathMap entry must escape , and = or the compiler stops (CS8101).
$copy = Join-Path $repoRoot "src/modules/AlphaPack, R=D 100%PATH% $([guid]::NewGuid().ToString('N').Substring(0, 8))"
$helperOut = Join-Path ([IO.Path]::GetTempPath()) "radkit-pack-helper-$([guid]::NewGuid().ToString('N').Substring(0, 8))"
try {
    New-Item -ItemType Directory -Path (Join-Path $copy 'Helper') -Force | Out-Null
    Get-ChildItem (Split-Path $project) -Exclude bin, obj, 'packages.*.lock.json' | Copy-Item -Destination $copy -Recurse
    foreach ($empty in 'Directory.Build.props', 'Directory.Build.targets') { Set-Content (Join-Path $copy "Helper/$empty") '<Project />' }
    Set-Content (Join-Path $copy 'Helper/Helper.csproj') '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0-windows</TargetFramework><AssemblyName>AlphaPackHelper</AssemblyName></PropertyGroup></Project>'
    Set-Content (Join-Path $copy 'Helper/Helper.cs') 'namespace AlphaPackHelper; public static class Answer { public static int Value => 42; }'
    $copyProject = Join-Path $copy 'AlphaModule.csproj'
    (Get-Content $copyProject -Raw).Replace('</Project>', '  <ItemGroup><Compile Remove="Helper\**" /><None Remove="Helper\**" /><ProjectReference Include="Helper\Helper.csproj" /></ItemGroup>' + "`n</Project>") |
        Set-Content $copyProject
    # No lockfiles: the helper reference changes them, so this restore writes its own.
    $run = Invoke-Build $copyProject @('-t:RadKitPack', '-p:RadKitPackYears=2026', "-p:RadKitPackageOutputPath=`"$helperOut`"")
    $zip = Join-Path $helperOut "$id-$version-revit2026.zip"
    $entries = @(); $machine = @()
    if (Test-Path $zip) {
        $archive = [IO.Compression.ZipFile]::OpenRead($zip)
        try { $entries = @($archive.Entries.FullName) } finally { $archive.Dispose() }
        $machine = @(Get-ZipMachinePathProblem $zip)
    }
    if ($run.Exit -ne 0 -or 'AlphaPackHelper.dll' -notin $entries -or 'AlphaPackHelper.pdb' -notin $entries -or $machine.Count) {
        $failures++
        Write-Host "::error::RadKitPack in '$copy' with a helper project: exit $($run.Exit), entries [$($entries -join ', ')], $($machine -join '; ') $($run.Errors)"
    } else { Write-Host 'PASS  a module folder with , = and %PATH% and a helper project: packed, the helper''s DLL and PDB mapped (/_/)' }
} finally {
    Remove-Item -LiteralPath $copy, $helperOut -Recurse -Force -ErrorAction SilentlyContinue
}

if ($failures) { exit 1 }
Write-Host "RadKitPack: AlphaModule packed and checked for $($years -join ', ')."
