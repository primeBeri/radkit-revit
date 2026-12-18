#Requires -Version 7.0
# RAD·kit scripted Revit smoke (TASK-217): arrange a leg's state, run Revit, read what happened, clean up.
# Used by Invoke-RadKitSmoke.ps1 and the leg files in legs\. PowerShell 7+ on Windows, a local Revit per year.
#
# Safety: every leg works only with the integration-test fixtures (their own GUIDs) in the real per-year
# Modules and Staging folders. A run refuses to start if those GUIDs are already there or any Revit is running,
# and removes everything of its own when each leg ends (Clear-SmokeState), whether the leg passed or not.
# A leg that must change a user file (TASK-110's legs: the add-in manifest, config.huml) moves it aside with
# Save-SmokeHeld and puts it back with Restore-SmokeHeld; every run restores anything a killed run left held.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path

# The fixtures a leg may install or stage (src\RadKit.Revit.SDK.IntegrationTests\Fixtures).
$script:Fixtures = @{
    Happy    = @{ Dir = 'HappyFixtureModule'; Guid = 'a0260000-0000-0000-0000-000000000001'; Id = 'radkit.test.happy-fixture' }
    Throwing = @{ Dir = 'ThrowingFixtureModule'; Guid = 'a0260000-0000-0000-0000-000000000002'; Id = 'radkit.test.throwing-fixture' }
}

# What this run created outside the fixtures' own folders (scratch models), removed by Clear-SmokeState.
$script:Scratch = [System.Collections.Generic.List[string]]::new()

# User files a leg moved aside (TASK-234): one folder per item, holding the item and the path it came from.
$script:HeldRoot = Join-Path $env:TEMP 'radkit-smoke-held'

# ------------------------------------------------------------------------------------------- paths

function Get-SmokePaths {
    <# The per-year folders a leg reads and writes. #>
    param([Parameter(Mandatory)][int]$Year)
    $base = Join-Path $env:APPDATA "RadKit\Revit\$Year"
    [pscustomobject]@{
        Year       = $Year
        Revit      = "C:\Program Files\Autodesk\Revit $Year\Revit.exe"
        Addins     = Join-Path $env:APPDATA "Autodesk\Revit\Addins\$Year"
        Modules    = Join-Path $base 'Modules'
        Staging    = Join-Path $base 'Staging'
        Quarantine = Join-Path $base 'Staging\quarantine'
        Logs       = Join-Path $env:APPDATA 'RadKit\Revit\Logs'
        Journals   = Join-Path $env:LOCALAPPDATA "Autodesk\Revit\Autodesk Revit $Year\Journals"
        # Core's crash-on-load markers, '{guid:N}-{pid}' (TASK-178): local, not roaming.
        LoadMarkers = Join-Path $env:LOCALAPPDATA "RadKit\Revit\$Year\Loading"
    }
}

function Get-SmokeConfiguration {
    <# The build configuration for a year: "Release R26", "Debug R25", ... #>
    param([Parameter(Mandatory)][int]$Year, [ValidateSet('Debug', 'Release')][string]$Flavour = 'Release')
    "$Flavour R$($Year - 2000)"
}

function Get-SmokeFixtureName {
    <# The fixtures a leg may use: Happy, Throwing. #>
    @($script:Fixtures.Keys)
}

# ------------------------------------------------------------------------------------------- build

function Invoke-SmokeBuild {
    <# Builds the solution for one year (locked restore), which also deploys Core to that year's Addins folder. #>
    param([Parameter(Mandatory)][string]$Configuration)
    Assert-NoRevitRunning
    $output = & dotnet build (Join-Path $script:RepoRoot 'RadKit.Revit.sln') -c $Configuration -p:RestoreLockedMode=true -v q -nologo 2>&1
    if ($LASTEXITCODE -ne 0) {
        $errors = $output | Select-String ' error ' | Select-Object -First 5
        throw "Build of '$Configuration' failed:`n$($errors -join "`n")"
    }
}

function Assert-NoRevitRunning {
    <# Another Revit of the leg's year would share its log file and Modules folder, and any Revit's windows could answer the leg's UI lookups. #>
    $running = @(Get-Process Revit -ErrorAction SilentlyContinue)
    if ($running.Count -gt 0) {
        throw "Revit is running (pid $($running.Id -join ', ')): close every Revit first; a leg needs Revit to itself."
    }
}

# ------------------------------------------------------------------------------------------- arrange

function Get-SmokeFixtureSource {
    param([Parameter(Mandatory)][string]$Fixture, [Parameter(Mandatory)][string]$Configuration)
    $dir = $script:Fixtures[$Fixture].Dir
    $path = Join-Path $script:RepoRoot "src\RadKit.Revit.SDK.IntegrationTests\bin\$Configuration\net10.0-windows\Fixtures\$dir"
    if (-not (Test-Path -LiteralPath (Join-Path $path 'module.huml'))) {
        throw "Fixture '$Fixture' is not built for '$Configuration' ($path): build the solution first."
    }
    $path
}

function Copy-SmokeFixture {
    <#
    Copies a fixture to Destination and edits its module.huml: Version, and optionally posing as another fixture
    (its GUID and id, keeping this fixture's entry type), and Ribbon text appended. Markers are empty files beside
    the DLL (HappyFixture: throw-on-startup, fail-fast-on-startup).
    #>
    param(
        [Parameter(Mandatory)][string]$Fixture,
        [Parameter(Mandatory)][string]$Configuration,
        [Parameter(Mandatory)][string]$Destination,
        [Parameter(Mandatory)][string]$Version,
        [string]$PoseAs,
        [string]$Ribbon,
        [string[]]$Marker = @())
    if (Test-Path -LiteralPath $Destination) { throw "'$Destination' already exists." }
    Copy-Item -LiteralPath (Get-SmokeFixtureSource -Fixture $Fixture -Configuration $Configuration) $Destination -Recurse
    $huml = Join-Path $Destination 'module.huml'
    $text = [IO.File]::ReadAllText($huml)
    $text = [regex]::Replace($text, '(?m)^version: ".*"', "version: `"$Version`"")
    if ($PoseAs) {
        $as = $script:Fixtures[$PoseAs]
        $text = [regex]::Replace($text, '(?m)^guid: ".*"', "guid: `"$($as.Guid)`"")
        $text = [regex]::Replace($text, '(?m)^id: ".*"', "id: `"$($as.Id)`"")
    }
    if ($Ribbon) { $text = $text.TrimEnd() + "`n`n" + $Ribbon.Trim() + "`n" }
    [IO.File]::WriteAllText($huml, $text)
    foreach ($m in $Marker) { New-Item -ItemType File (Join-Path $Destination $m) | Out-Null }
    $Destination
}

function Install-SmokeFixture {
    <# Installs a fixture into the year's Modules folder as directory 'smoke-<fixture dir>'. #>
    param(
        [Parameter(Mandatory)]$Paths, [Parameter(Mandatory)][string]$Configuration,
        [Parameter(Mandatory)][string]$Fixture, [Parameter(Mandatory)][string]$Version,
        [string]$Ribbon, [string[]]$Marker = @())
    $dest = Join-Path $Paths.Modules ("smoke-" + $script:Fixtures[$Fixture].Dir)
    Copy-SmokeFixture -Fixture $Fixture -Configuration $Configuration -Destination $dest -Version $Version `
        -Ribbon $Ribbon -Marker $Marker
}

function Publish-SmokeStagedUpdate {
    <# Stages an update in Staging\{guid}, as the updater would: Core applies it at the next start. #>
    param(
        [Parameter(Mandatory)]$Paths, [Parameter(Mandatory)][string]$Configuration,
        [Parameter(Mandatory)][string]$Fixture, [Parameter(Mandatory)][string]$Version,
        [string]$PoseAs, [string]$Ribbon, [string[]]$Marker = @())
    $guid = $script:Fixtures[$(if ($PoseAs) { $PoseAs } else { $Fixture })].Guid
    New-Item -ItemType Directory $Paths.Staging -Force | Out-Null
    Copy-SmokeFixture -Fixture $Fixture -Configuration $Configuration -Destination (Join-Path $Paths.Staging $guid) `
        -Version $Version -PoseAs $PoseAs -Ribbon $Ribbon -Marker $Marker
}

function Get-SmokeInstalledDirectory {
    <# The installed directories whose module.huml declares a fixture's GUID (normally one, or none). #>
    param([Parameter(Mandatory)]$Paths, [Parameter(Mandatory)][string]$Fixture)
    $guid = $script:Fixtures[$Fixture].Guid
    foreach ($dir in Get-ChildItem -LiteralPath $Paths.Modules -Directory -ErrorAction SilentlyContinue) {
        $huml = Join-Path $dir.FullName 'module.huml'
        if ((Test-Path -LiteralPath $huml) -and ([IO.File]::ReadAllText($huml) -match "(?m)^guid: `"$guid`"")) { $dir.FullName }
    }
}

function Get-InstalledSmokeVersion {
    <# The version in the installed module.huml of a fixture, or nothing when it is not installed. #>
    param([Parameter(Mandatory)]$Paths, [Parameter(Mandatory)][string]$Fixture)
    foreach ($dir in Get-SmokeInstalledDirectory -Paths $Paths -Fixture $Fixture) {
        return ([regex]::Match([IO.File]::ReadAllText((Join-Path $dir 'module.huml')), '(?m)^version: "(.*)"')).Groups[1].Value
    }
}

function Get-SmokeUpdateFiles {
    <#
    A fixture's in-flight update files in Staging and Modules: the staged copy, journal, backups, temp and incoming copies.
    Consumed sources ('.tmp-consumed-*', '.radkit-consumed-*') carry a random GUID, not the fixture's: the year row's
    name comparison catches one a run leaves. -Guid names a module that is not a fixture (BetaModule in leg 312-1).
    #>
    param([Parameter(Mandatory)]$Paths, [string]$Fixture, [string]$Guid)
    $guid = if ($Guid) { $Guid } else { $script:Fixtures[$Fixture].Guid }
    if (-not $guid) { throw 'Get-SmokeUpdateFiles needs -Fixture or -Guid.' }
    $n = $guid.Replace('-', '')
    $existing = { param($p) if (Test-Path -LiteralPath $p) { $p } }
    [pscustomobject]@{
        Staged   = & $existing (Join-Path $Paths.Staging $guid)
        Journal  = & $existing (Join-Path $Paths.Staging "$guid.journal")
        Backups  = @(Get-ChildItem -LiteralPath $Paths.Staging -Filter "$n.backup-*" -ErrorAction SilentlyContinue | ForEach-Object FullName)
        Temp     = @(Get-ChildItem -LiteralPath $Paths.Staging -Filter ".tmp-$n*" -Force -ErrorAction SilentlyContinue | ForEach-Object FullName)
        Incoming = @(Get-ChildItem -LiteralPath $Paths.Modules -Filter ".radkit-incoming-$n" -Force -ErrorAction SilentlyContinue | ForEach-Object FullName)
    }
}

function Get-SmokeUpdateLeftovers {
    <# Every in-flight update file of a fixture (or of the module -Guid names) still on disk (quarantine apart), as one list of paths. #>
    param([Parameter(Mandatory)]$Paths, [string]$Fixture, [string]$Guid)
    $f = Get-SmokeUpdateFiles -Paths $Paths -Fixture $Fixture -Guid $Guid
    @($f.Staged, $f.Journal) + $f.Backups + $f.Temp + $f.Incoming | Where-Object { $_ }
}

function Get-SmokeLoadMarkers {
    <#
    A fixture's crash-on-load markers (TASK-330). A leg that ends Revit inside a fixture's OnLoad or OnRevitStartup
    (162-4) leaves one, and only that version's returned call clears it, so the next leg's load of that version would
    be refused as having crashed Revit.
    #>
    param([Parameter(Mandatory)]$Paths, [Parameter(Mandatory)][string]$Fixture)
    if (-not (Test-Path -LiteralPath $Paths.LoadMarkers)) { return }
    $prefix = ([guid]$script:Fixtures[$Fixture].Guid).ToString('N') + '-'
    Get-ChildItem -LiteralPath $Paths.LoadMarkers -File -Filter "$prefix*" -ErrorAction SilentlyContinue | ForEach-Object FullName
}

function Get-SmokeQuarantine {
    <#
    Quarantine entries of a fixture made at or after Since. Core names them '{guid:N}-{unix ms}' when it quarantines,
    so the name, not a file-system timestamp (a moved directory keeps its creation time), says when.
    #>
    param([Parameter(Mandatory)]$Paths, [Parameter(Mandatory)][string]$Fixture, [Parameter(Mandatory)][datetime]$Since)
    $n = $script:Fixtures[$Fixture].Guid.Replace('-', '')
    $sinceMs = ([DateTimeOffset]$Since).ToUnixTimeMilliseconds() - 2000
    @(Get-ChildItem -LiteralPath $Paths.Quarantine -Directory -Filter "$n-*" -ErrorAction SilentlyContinue |
        Where-Object { $ms = 0L; [long]::TryParse($_.Name.Substring($n.Length + 1), [ref]$ms) -and $ms -ge $sinceMs })
}

function Assert-SmokeClean {
    <# Refuses to run over state that is not this run's: a fixture GUID already installed, staged or marked as loading. #>
    param([Parameter(Mandatory)]$Paths)
    foreach ($name in $script:Fixtures.Keys) {
        $found = @(Get-SmokeInstalledDirectory -Paths $Paths -Fixture $name) + @(Get-SmokeUpdateLeftovers -Paths $Paths -Fixture $name) +
            @(Get-SmokeLoadMarkers -Paths $Paths -Fixture $name)
        if ($found.Count -gt 0) { throw "Revit $($Paths.Year): the $name fixture is already present ($($found -join '; ')). Remove it, then run again." }
    }
}

function Remove-SmokeItem {
    <# Best-effort delete with one retry (a file can stay held a moment after Revit ends). What stays is reported by the cleanup check. #>
    param([Parameter(Mandatory)][string]$Path)
    for ($try = 1; $try -le 2; $try++) {
        try {
            if (Test-Path -LiteralPath $Path) { Remove-Item -LiteralPath $Path -Recurse -Force }
            return
        }
        catch { Start-Sleep -Seconds 1 }
    }
}

function Clear-SmokeState {
    <# Removes everything a leg made: installed fixtures, in-flight update files, load markers, quarantine entries since Since, scratch models. #>
    param([Parameter(Mandatory)]$Paths, [Parameter(Mandatory)][datetime]$Since)
    foreach ($name in $script:Fixtures.Keys) {
        Get-SmokeInstalledDirectory -Paths $Paths -Fixture $name | ForEach-Object { Remove-SmokeItem $_ }
        Get-SmokeUpdateLeftovers -Paths $Paths -Fixture $name | ForEach-Object { Remove-SmokeItem $_ }
        Get-SmokeLoadMarkers -Paths $Paths -Fixture $name | ForEach-Object { Remove-SmokeItem $_ }
        Get-SmokeQuarantine -Paths $Paths -Fixture $name -Since $Since | ForEach-Object { Remove-SmokeItem $_.FullName }
    }
    foreach ($path in $script:Scratch) {
        # The model and what Revit writes beside it (backups such as name.0001.rvt).
        Get-ChildItem -LiteralPath (Split-Path $path) -Filter ([IO.Path]::GetFileNameWithoutExtension($path) + '*') -ErrorAction SilentlyContinue |
            ForEach-Object { Remove-SmokeItem $_.FullName }
    }
    $script:Scratch.Clear()
}

function Save-SmokeHeld {
    <#
    Moves a user file or folder aside for the length of a leg (the add-in manifest, config.huml), recording where it
    came from, so Restore-SmokeHeld can put it back even after a run that was killed. False when there is nothing there.
    #>
    param([Parameter(Mandatory)][string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) { return $false }
    $slot = Join-Path $script:HeldRoot ([guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory $slot -Force | Out-Null
    Set-Content -LiteralPath (Join-Path $slot 'origin.txt') -Value $Path -Encoding utf8
    Move-Item -LiteralPath $Path -Destination (Join-Path $slot 'item')
    $true
}

function Restore-SmokeHeld {
    <#
    Puts every held item back where it came from, replacing what a leg wrote there meanwhile (Core rewrites a missing
    config.huml, for one). Returns the paths it restored. A slot it cannot read is left for a person, and named.
    #>
    if (-not (Test-Path -LiteralPath $script:HeldRoot)) { return }
    foreach ($slot in Get-ChildItem -LiteralPath $script:HeldRoot -Directory) {
        $originFile = Join-Path $slot.FullName 'origin.txt'
        $item = Join-Path $slot.FullName 'item'
        if (-not (Test-Path -LiteralPath $originFile) -or -not (Test-Path -LiteralPath $item)) {
            Write-Warning "Held item in $($slot.FullName) is incomplete: restore it by hand."
            continue
        }
        $origin = (Get-Content -LiteralPath $originFile -Raw).Trim()
        if (Test-Path -LiteralPath $origin) { Remove-Item -LiteralPath $origin -Recurse -Force }
        New-Item -ItemType Directory (Split-Path $origin) -Force | Out-Null
        Move-Item -LiteralPath $item -Destination $origin
        Remove-Item -LiteralPath $slot.FullName -Recurse -Force
        $origin
    }
    if (-not (Get-ChildItem -LiteralPath $script:HeldRoot -Force)) { Remove-Item -LiteralPath $script:HeldRoot -Force }
}

function Get-SmokeFolderSnapshot {
    <# The entry names in a year's Modules, Staging and quarantine folders, to compare before and after a run. #>
    param([Parameter(Mandatory)]$Paths)
    foreach ($folder in $Paths.Modules, $Paths.Staging, $Paths.Quarantine) {
        if (Test-Path -LiteralPath $folder) {
            "$folder\"
            Get-ChildItem -LiteralPath $folder -Force -ErrorAction SilentlyContinue | ForEach-Object { Join-Path $folder $_.Name }
        }
    }
}

# ------------------------------------------------------------------------------------------- run Revit

if (-not ('RadKitSmokePrompt' -as [type])) {
    # Clicks "Load Once" on Revit's "Security - Unsigned Add-In" prompt (a dev build is unsigned). Never
    # "Always Load": that is a lasting trust change on this machine.
    Add-Type -TypeDefinition @'
using System; using System.Text; using System.Runtime.InteropServices;
public static class RadKitSmokePrompt {
  delegate bool EnumProc(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr p, EnumProc cb, IntPtr l);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  static string Title(IntPtr h) { var s = new StringBuilder(256); GetWindowText(h, s, 256); return s.ToString(); }
  // Posts TDM_CLICK_BUTTON to this process's visible TaskDialog whose caption contains titlePart: command links are
  // not UIA buttons, and Revit prefixes the caption with the add-in's name (TASK-110).
  public static bool ClickTaskDialog(uint pid, string titlePart, int buttonId) {
    bool done = false;
    EnumWindows((h, l) => {
      uint p; GetWindowThreadProcessId(h, out p);
      if (p == pid && IsWindowVisible(h) && Title(h).Contains(titlePart)) {
        PostMessage(h, 0x0466, (IntPtr)buttonId, IntPtr.Zero); done = true; return false; }
      return true; }, IntPtr.Zero);
    return done;
  }
  // Posts WM_MOUSEMOVE to Revit's main window: its ExternalEvents (the developer reload) run only after window input.
  public static void Nudge(uint pid) {
    EnumWindows((h, l) => {
      uint p; GetWindowThreadProcessId(h, out p);
      if (p == pid && IsWindowVisible(h) && Title(h).StartsWith("Autodesk Revit")) PostMessage(h, 0x0200, IntPtr.Zero, IntPtr.Zero);
      return true; }, IntPtr.Zero);
  }
  public static int LoadOnce(uint pid) {
    int clicks = 0;
    EnumWindows((h, l) => {
      uint p; GetWindowThreadProcessId(h, out p);
      var title = new StringBuilder(256); GetWindowText(h, title, 256);
      if (p == pid && title.ToString().StartsWith("Security - Unsigned Add-In")) {
        EnumChildWindows(h, (c, l2) => {
          var text = new StringBuilder(256); GetWindowText(c, text, 256);
          if (text.ToString() == "Load Once") { SendMessage(c, 0x00F5, IntPtr.Zero, IntPtr.Zero); clicks++; return false; }
          return true; }, IntPtr.Zero);
      }
      return true; }, IntPtr.Zero);
    return clicks;
  }
}
'@
}

function Start-SmokeRevit {
    <#
    Starts Revit on a scratch copy of the fixture model and waits for this session's 'Core startup complete' and the
    model's window ('Ready'), or for Revit to end ('Exited'; with -ExpectCrash, 'Crashed' when it was the fixture's
    FailFast), or for the timeout ('Timeout'). Returns the session.
    #>
    param([Parameter(Mandatory)]$Paths, [int]$TimeoutSeconds = 300, [switch]$ExpectCrash, [switch]$AllowOtherRevit)
    # -AllowOtherRevit: only a side-by-side leg (TASK-110 leg B), whose other Revit is another year with its own log.
    if (-not $AllowOtherRevit) { Assert-NoRevitRunning }
    $model = Join-Path $env:TEMP "radkit-smoke-$($Paths.Year)-$([DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()).rvt"
    Copy-Item -LiteralPath (Join-Path $script:RepoRoot 'src\RadKit.Revit.SDK.Testing\build\samples\sample.rvt') $model
    $script:Scratch.Add($model)

    $startLines = @{}
    Get-ChildItem -LiteralPath $Paths.Logs -Filter "radkit-$($Paths.Year)-*.log" -ErrorAction SilentlyContinue |
        ForEach-Object { $startLines[$_.FullName] = @(Get-Content -LiteralPath $_.FullName).Count }
    $session = [pscustomobject]@{
        Paths = $Paths; Model = $model; Started = Get-Date; StartLines = $startLines
        Process = $null; State = 'Starting'; Killed = $false; Notes = [System.Collections.Generic.List[string]]::new()
    }
    $session.Process = Start-Process $Paths.Revit -ArgumentList "`"$model`"" -PassThru

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $modelTitle = [IO.Path]::GetFileName($model)
    $nextCrashCheck = Get-Date
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 700
        [void][RadKitSmokePrompt]::LoadOnce([uint32]$session.Process.Id)
        if ($ExpectCrash -and (Get-Date) -ge $nextCrashCheck) {
            $nextCrashCheck = (Get-Date).AddSeconds(3)
            if (Test-SmokeFailFast -Since $session.Started) {
                # Windows Error Reporting keeps a FailFast process alive: the event is the signal, then end it.
                Start-Sleep -Seconds 5
                Stop-SmokeCrashReporter -Session $session
                if (-not $session.Process.HasExited) { $session.Process.Kill(); [void]$session.Process.WaitForExit(30000) }
                $session.State = 'Crashed'
                break
            }
        }
        if ($session.Process.HasExited) {
            $session.State = if ($ExpectCrash -and (Test-SmokeFailFast -Since $session.Started)) { 'Crashed' } else { 'Exited' }
            break
        }
        $session.Process.Refresh()
        if ((Get-SmokeSessionLog $session) -match 'Core startup complete' -and $session.Process.MainWindowTitle -like "*$modelTitle*") {
            Start-Sleep -Seconds 2 # let the first idle pass (start-up update commits, deferred start-up calls)
            $session.State = 'Ready'
            break
        }
    }
    if ($session.State -eq 'Starting') { $session.State = 'Timeout' }
    $session
}

function Get-SmokeSessionLog {
    <#
    The RAD·kit log lines this session wrote: the new lines of its year's log files (radkit-{year}-*.log, TASK-231)
    since the session started.
    #>
    param([Parameter(Mandatory)]$Session)
    foreach ($file in Get-ChildItem -LiteralPath $Session.Paths.Logs -Filter "radkit-$($Session.Paths.Year)-*.log" -ErrorAction SilentlyContinue) {
        if ($file.LastWriteTime -lt $Session.Started.AddSeconds(-1)) { continue }
        $skip = if ($Session.StartLines.ContainsKey($file.FullName)) { $Session.StartLines[$file.FullName] } else { 0 }
        Get-Content -LiteralPath $file.FullName | Select-Object -Skip $skip
    }
}

function Select-SmokeLogIssue {
    <#
    The warnings, errors and fatal entries among log lines, one string each: time, level and message. RAD·kit writes an
    entry as a header line ('09:03:00.950 [ERR] [module] [command] [user:] [doc:]') with the message on the next line and
    any exception after it, so a header alone says nothing (TASK-358).
    #>
    param([AllowEmptyCollection()][string[]]$Line = @())
    $header = '^(\d\d:\d\d:\d\d\.\d{3}) \[([A-Z]{3})\]'
    for ($i = 0; $i -lt $Line.Count; $i++) {
        $match = [regex]::Match($Line[$i], $header)
        if (-not $match.Success -or $match.Groups[2].Value -notin 'WRN', 'ERR', 'FTL') { continue }
        $message = if ($i + 1 -lt $Line.Count -and $Line[$i + 1] -notmatch $header) { $Line[$i + 1].Trim() } else { '' }
        "$($match.Groups[1].Value) [$($match.Groups[2].Value)] $message".TrimEnd()
    }
}

function Test-SmokeFailFast {
    <# True when the Application event log has the HappyFixture's FailFast since Since (.NET Runtime, event 1025). #>
    param([Parameter(Mandatory)][datetime]$Since)
    $events = Get-WinEvent -FilterHashtable @{ LogName = 'Application'; ProviderName = '.NET Runtime'; Id = 1025; StartTime = $Since } -ErrorAction SilentlyContinue
    [bool]($events | Where-Object { $_.Message -match 'Revit\.exe' -and $_.Message -match 'fail-fast-on-startup marker' })
}

function Stop-SmokeCrashReporter {
    <# Ends the crash-report processes for this session's Revit: WerFault by its target PID, Autodesk CER started since the session. #>
    param([Parameter(Mandatory)]$Session)
    $revitPid = $Session.Process.Id
    Get-CimInstance Win32_Process -Filter "Name = 'WerFault.exe'" -ErrorAction SilentlyContinue |
        Where-Object { $_.CommandLine -match "-p $revitPid(\s|$)" } |
        ForEach-Object { try { Stop-Process -Id $_.ProcessId -Force } catch { } }
    Get-Process senddmp, CER -ErrorAction SilentlyContinue |
        Where-Object { try { $_.StartTime -ge $Session.Started } catch { $false } } |
        ForEach-Object { try { $_.Kill() } catch { } }
}

function Stop-SmokeRevit {
    <# Closes Revit as a user would (CloseMainWindow); on a timeout, notes the journal tail, kills it and marks the session Killed. #>
    param([Parameter(Mandatory)]$Session, [int]$TimeoutSeconds = 90)
    $p = $Session.Process
    if ($p.HasExited) { return }
    [void]$p.CloseMainWindow()
    if ($p.WaitForExit($TimeoutSeconds * 1000)) { return }
    $journal = Get-ChildItem -LiteralPath $Session.Paths.Journals -Filter 'journal.*.txt' -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime | Select-Object -Last 1
    $tail = if ($journal) { (Get-Content -LiteralPath $journal.FullName -Tail 8) -join ' | ' } else { 'no journal' }
    $Session.Notes.Add("Revit did not close in $TimeoutSeconds s and was killed; journal tail: $tail")
    $Session.Killed = $true
    $p.Kill()
    [void]$p.WaitForExit(30000)
}

function Invoke-SmokeDevReload {
    <#
    Waits for this session's developer-reload prompt, nudging Revit with input meanwhile, and accepts it (CommandLink1,
    1001: reload). True when it was accepted within the timeout.
    #>
    param([Parameter(Mandatory)]$Session, [int]$TimeoutSeconds = 60)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        [RadKitSmokePrompt]::Nudge([uint32]$Session.Process.Id)
        if ([RadKitSmokePrompt]::ClickTaskDialog([uint32]$Session.Process.Id, 'Developer Reload', 1001)) { return $true }
        Start-Sleep -Milliseconds 500
    }
    $false
}

function Wait-SmokeLog {
    <# Waits until this session's log has at least Count lines matching Pattern, nudging Revit meanwhile. Returns how many it has. #>
    param([Parameter(Mandatory)]$Session, [Parameter(Mandatory)][string]$Pattern, [int]$Count = 1, [int]$TimeoutSeconds = 60)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        $hits = @(Get-SmokeSessionLog $Session | Where-Object { $_ -match $Pattern }).Count
        if ($hits -ge $Count) { return $hits }
        [RadKitSmokePrompt]::Nudge([uint32]$Session.Process.Id)
        Start-Sleep -Milliseconds 700
    } while ((Get-Date) -lt $deadline)
    $hits
}

function Invoke-SmokeSession {
    <#
    One ordinary Revit start: run it, optionally read a ribbon tab's panels while it is open, close it. Adds the
    session's checks to Result: Revit got ready and closed by CloseMainWindow, and every start-up step succeeded
    (TASK-162 leg 6). Returns the session, its log lines and the panels ($null when not read or the tab is missing).
    #>
    param([Parameter(Mandatory)]$Paths, [Parameter(Mandatory)]$Result, [string]$Label = 'start', [string]$ReadTab)
    $session = Start-SmokeRevit -Paths $Paths
    $panels = $null
    try {
        if ($ReadTab -and $session.State -eq 'Ready') { $panels = Get-SmokeRibbonPanel -Session $session -Tab $ReadTab }
    }
    finally { Stop-SmokeRevit -Session $session }
    $log = @(Get-SmokeSessionLog $session)
    $session.Notes | ForEach-Object { $Result.Notes.Add("$Label`: $_") }
    Add-SmokeCheck -Result $Result -Name "$Label`: Revit got ready and closed by CloseMainWindow" `
        -Passed ($session.State -eq 'Ready' -and -not $session.Killed) -Seen "state: $($session.State), killed: $($session.Killed)"
    Test-SmokeStartup -Result $Result -Log $log -Label $Label
    [pscustomobject]@{ Session = $session; Log = $log; Panels = $panels }
}

# ------------------------------------------------------------------------------------------- read the ribbon

function Get-SmokeRibbonPanel {
    <#
    The panel names of a ribbon tab, read through UI Automation from Revit's main window (no write, no rvt-mcp):
    select the tab by invoking its Button, then each panel is the element whose AutomationId is
    'CustomCtrl_%{tab}%{panel}' (an item: 'CustomCtrl_%CustomCtrl_%{tab}%{panel}%{item}', where {item} is Core's proxy
    slot, e.g. 'RadKit.Revit.Core.Commands.RadKitProxy_0006', or '{guid}_Pulldown_{panel}_{name}' for a pulldown, never
    the manifest's button name: match items by their Name, the button text). The ribbon is in the UIA
    tree only with a model open, which Start-SmokeRevit ensures. Returns $null when the tab is not there.
    #>
    param([Parameter(Mandatory)]$Session, [Parameter(Mandatory)][string]$Tab)
    Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
    $ae = [System.Windows.Automation.AutomationElement]
    $scope = [System.Windows.Automation.TreeScope]
    # Revit's frame by its title: Process.MainWindowHandle is at times a short-lived untitled window on 2027 (TASK-250).
    $window = $ae::RootElement.FindAll($scope::Children,
        [System.Windows.Automation.PropertyCondition]::new($ae::ProcessIdProperty, $Session.Process.Id)) |
        Where-Object { $_.Current.Name -like 'Autodesk Revit*' } | Select-Object -First 1
    if (-not $window) { return $null }
    $tabButton = $window.FindFirst($scope::Descendants, [System.Windows.Automation.AndCondition]::new(
            [System.Windows.Automation.PropertyCondition]::new($ae::NameProperty, $Tab),
            [System.Windows.Automation.PropertyCondition]::new($ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)))
    if (-not $tabButton) { return $null }
    $tabButton.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Milliseconds 1500
    $prefix = "CustomCtrl_%$Tab%"
    $names = foreach ($e in $window.FindAll($scope::Descendants, [System.Windows.Automation.Condition]::TrueCondition)) {
        try { $id = $e.Current.AutomationId } catch { continue } # an element gone since the walk began
        if ($id -and $id.StartsWith($prefix, [StringComparison]::Ordinal) -and $id.IndexOf('%', $prefix.Length) -lt 0) { $id.Substring($prefix.Length) }
    }
    @($names | Select-Object -Unique)
}

# ------------------------------------------------------------------------------------------- theme and ribbon image

function Get-SmokeRevitIni {
    <# Revit's own settings file for a year, which holds the UI theme ([AppFrame] Theme=). #>
    param([Parameter(Mandatory)][int]$Year)
    Join-Path $env:APPDATA "Autodesk\Revit\Autodesk Revit $Year\Revit.ini"
}

function Set-SmokeRevitTheme {
    <#
    Sets Revit's UI theme for its next start (TASK-356): [AppFrame] Theme=1 is light, 0 dark, and
    FollowSystemColorTheme=0 where the year has it (2026 on), or Windows' theme would win. The user's Revit.ini is held
    aside (Save-SmokeHeld) and a changed copy written in the file's own encoding: it is UTF-16 LE with a BOM, which
    Set-Content would change. Restore-SmokeHeld puts the user's file back byte for byte; call it once Revit has exited,
    because Revit rewrites the file on exit. An ini without an [AppFrame] Theme line is refused and left alone.
    #>
    param([Parameter(Mandatory)][string]$IniPath, [Parameter(Mandatory)][ValidateSet('Light', 'Dark')][string]$Theme)
    if (-not (Test-Path -LiteralPath $IniPath)) { throw "No Revit.ini at '$IniPath': start this Revit once by hand first." }
    $reader = [IO.StreamReader]::new($IniPath, $true)
    try { $text = $reader.ReadToEnd(); $encoding = $reader.CurrentEncoding } finally { $reader.Dispose() }

    $frame = [regex]::Match($text, '(?ms)^\[AppFrame\][^\[]*')
    if (-not ($frame.Success -and $frame.Value -match '(?m)^Theme=\d+')) {
        throw "Revit.ini at '$IniPath' has no [AppFrame] Theme line: choose a theme in this Revit once by hand first."
    }
    $value = if ($Theme -eq 'Light') { 1 } else { 0 }
    $section = $frame.Value -replace '(?m)^Theme=\d+', "Theme=$value" -replace '(?m)^FollowSystemColorTheme=\d+', 'FollowSystemColorTheme=0'
    $changed = $text.Substring(0, $frame.Index) + $section + $text.Substring($frame.Index + $frame.Length)

    [void](Save-SmokeHeld -Path $IniPath)
    [IO.File]::WriteAllText($IniPath, $changed, $encoding)
}

function Get-SmokeImageTheme {
    <# 'Dark' or 'Light' by an image's mean brightness (sampled on an 8 px grid): what a ribbon capture shows. #>
    param([Parameter(Mandatory)][System.Drawing.Bitmap]$Image)
    $sum = 0.0; $n = 0
    for ($y = 0; $y -lt $Image.Height; $y += 8) {
        for ($x = 0; $x -lt $Image.Width; $x += 8) { $sum += $Image.GetPixel($x, $y).GetBrightness(); $n++ }
    }
    if ($sum / [Math]::Max(1, $n) -lt 0.5) { 'Dark' } else { 'Light' }
}

if (-not ('RadKitSmokeShot' -as [type])) {
    # Only the user32 calls are compiled: in PowerShell 7 a C# Graphics.GetHdc needs System.Private.Windows.*
    # references, so the bitmap work stays in PowerShell.
    Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices;
public static class RadKitSmokeShot {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint flags);
}
'@
}

function Save-SmokeRibbonImage {
    <#
    Saves a ribbon tab as a PNG, on one year in one theme (TASK-356), for a visual check of icons. Sets the theme,
    starts Revit on a scratch model, selects the tab through UI Automation, captures the main window with PrintWindow
    (PW_RENDERFULLCONTENT; no real input, so it can run unattended) and keeps the top Height pixels, the ribbon. Closes
    Revit, then restores the user's Revit.ini, pass or fail. Returns the session state, the tab's panels (none: the tab
    is missing), the theme the image shows, and the session's RAD·kit warnings and errors.
    #>
    param(
        [Parameter(Mandatory)]$Paths,
        [Parameter(Mandatory)][string]$Tab,
        [Parameter(Mandatory)][ValidateSet('Light', 'Dark')][string]$Theme,
        [Parameter(Mandatory)][string]$Path,
        [int]$Height = 230)
    Add-Type -AssemblyName System.Drawing
    Assert-NoRevitRunning
    $restored = @(Restore-SmokeHeld)
    if ($restored) { Write-Warning "Restored what an earlier run left held: $($restored -join ', ')" }
    $session = $null
    $result = [pscustomobject]@{ State = 'NotStarted'; Panels = @(); Shown = $null; Issues = @(); Path = $null }
    try {
        Set-SmokeRevitTheme -IniPath (Get-SmokeRevitIni -Year $Paths.Year) -Theme $Theme
        $session = Start-SmokeRevit -Paths $Paths
        $result.State = $session.State
        if ($session.State -ne 'Ready') { return $result }
        $result.Panels = @(Get-SmokeRibbonPanel -Session $session -Tab $Tab | Where-Object { $_ }) # $null: the tab is missing
        Start-Sleep -Seconds 2 # let the selected tab's icons paint
        # Revit's frame by its title: Process.MainWindowHandle is at times a short-lived untitled window on 2027 (TASK-250).
        $ae = [System.Windows.Automation.AutomationElement]
        $frame = $ae::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children,
            [System.Windows.Automation.PropertyCondition]::new($ae::ProcessIdProperty, $session.Process.Id)) |
            Where-Object { $_.Current.Name -like 'Autodesk Revit*' } | Select-Object -First 1
        if (-not $frame) { $result.State = 'NoWindow'; return $result }
        $hwnd = [IntPtr]$frame.Current.NativeWindowHandle
        $rect = [RadKitSmokeShot+RECT]::new()
        [void][RadKitSmokeShot]::GetWindowRect($hwnd, [ref]$rect)
        $full = [System.Drawing.Bitmap]::new($rect.Right - $rect.Left, $rect.Bottom - $rect.Top)
        try {
            $graphics = [System.Drawing.Graphics]::FromImage($full)
            $dc = $graphics.GetHdc()
            try { [void][RadKitSmokeShot]::PrintWindow($hwnd, $dc, 2) }
            finally { $graphics.ReleaseHdc($dc); $graphics.Dispose() }
            $ribbon = $full.Clone([System.Drawing.Rectangle]::new(0, 0, $full.Width, [Math]::Min($full.Height, $Height)), $full.PixelFormat)
            try {
                $result.Shown = Get-SmokeImageTheme -Image $ribbon
                $ribbon.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
                $result.Path = $Path
            }
            finally { $ribbon.Dispose() }
        }
        finally { $full.Dispose() }
    }
    finally {
        if ($session) {
            Stop-SmokeRevit -Session $session
            $result.Issues = @(Select-SmokeLogIssue -Line @(Get-SmokeSessionLog $session))
            Remove-Item -LiteralPath $session.Model -Force -ErrorAction SilentlyContinue
        }
        # After Revit has gone: it rewrites Revit.ini on exit.
        [void](Restore-SmokeHeld)
    }
    $result
}

# ------------------------------------------------------------------------------------------- assert

function New-SmokeResult {
    <# A leg's result for one year: a list of checks, each passed or failed with what was seen. #>
    param([Parameter(Mandatory)][string]$Leg, [Parameter(Mandatory)][int]$Year)
    [pscustomobject]@{ Leg = $Leg; Year = $Year; Checks = [System.Collections.Generic.List[object]]::new(); Notes = [System.Collections.Generic.List[string]]::new() }
}

function Add-SmokeCheck {
    param([Parameter(Mandatory)]$Result, [Parameter(Mandatory)][string]$Name, [Parameter(Mandatory)][bool]$Passed, [string]$Seen = '')
    $Result.Checks.Add([pscustomobject]@{ Name = $Name; Passed = $Passed; Seen = $Seen })
}

function Test-SmokeLog {
    <# Checks that the session log has (or, with -Absent, lacks) a line matching Pattern; -Count checks how many. #>
    param([Parameter(Mandatory)]$Result, [Parameter(Mandatory)][AllowEmptyCollection()][string[]]$Log,
        [Parameter(Mandatory)][string]$Name, [Parameter(Mandatory)][string]$Pattern, [switch]$Absent, [int]$Count = -1)
    $hits = @($Log | Where-Object { $_ -match $Pattern })
    $passed = if ($Absent) { $hits.Count -eq 0 } elseif ($Count -ge 0) { $hits.Count -eq $Count } else { $hits.Count -gt 0 }
    $seen = if ($hits.Count -gt 0) { "$($hits.Count) line(s); first: $($hits[0].Trim())" } else { 'no matching line' }
    Add-SmokeCheck -Result $Result -Name $Name -Passed $passed -Seen $seen
}

function Test-SmokeNoLeftovers {
    <# Checks that no staged copy, journal, backup, temp or incoming copy of the fixture is left. #>
    param([Parameter(Mandatory)]$Result, [Parameter(Mandatory)]$Paths, [string]$Fixture = 'Happy', [string]$Label)
    $left = @(Get-SmokeUpdateLeftovers -Paths $Paths -Fixture $Fixture)
    $name = $(if ($Label) { "$Label`: " } else { '' }) + 'no staged copy, journal or backup is left'
    Add-SmokeCheck -Result $Result -Name $name -Passed ($left.Count -eq 0) -Seen ($left -join '; ')
}

function Get-SmokeLogIndex {
    <# The index of the first log line matching Pattern, or -1: for checks on the order of two events. #>
    param([Parameter(Mandatory)][AllowEmptyCollection()][string[]]$Log, [Parameter(Mandatory)][string]$Pattern)
    for ($i = 0; $i -lt $Log.Count; $i++) { if ($Log[$i] -match $Pattern) { return $i } }
    -1
}

function Test-SmokeStartup {
    <# TASK-162 leg 6, on every start: Core reports every start-up step succeeded. #>
    param([Parameter(Mandatory)]$Result, [Parameter(Mandatory)][AllowEmptyCollection()][string[]]$Log, [string]$Label = 'start')
    Test-SmokeLog -Result $Result -Log $Log -Name "$Label`: Core startup complete, every step succeeded" -Pattern 'Core startup complete: \d+ steps succeeded'
}

Export-ModuleMember -Function *
