#Requires -Version 7
# Prints where RAD·kit stands against docs/roadmap.md: the current phase, the work in progress (and what is
# paused), the tasks waiting for the owner's answer, the next placed tasks, the draft inbox, the unplaced tasks, the
# Must work left per milestone, the V1-31 bug bar (TASK-149), and the drift measures since a date. Read-only: it runs only `backlog … list` and `backlog … view` (TASK-144).
#
#   pwsh tools/roadmap-status.ps1                     # the default window starts at the r0 baseline
#   pwsh tools/roadmap-status.ps1 -Since 2027-01-15   # drift since the last gate
#   pwsh tools/roadmap-status.ps1 -Top 25             # longer lists
[CmdletBinding()]
param(
    # How many rows to show in each list.
    [ValidateRange(1, 500)][int]$Top = 10,
    # Start of the drift window (UTC date): Done tasks last updated on or after it count as finished in it.
    [datetime]$Since = '2026-12-07'   # PR #27 merged: the drift controls went live
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Ordinal bands, kept in step with docs/roadmap.md › Phases and gates. Any other ordinal means "not placed".
$Bands = @(
    @{ Name = 'P0a'; Lo = 10000; Hi = 14999 }
    @{ Name = 'P0b'; Lo = 15000; Hi = 19999 }
    @{ Name = 'P1';  Lo = 20000; Hi = 29999 }
    @{ Name = 'P2';  Lo = 30000; Hi = 39999 }
    @{ Name = 'P3';  Lo = 40000; Hi = 49999 }
    @{ Name = 'P4';  Lo = 50000; Hi = 59999 }
    @{ Name = '1.1+'; Lo = 90000; Hi = 99999 }
)
$TierLabels = @('must-v1', 'should-v1', 'post-v1')
$BacklogSchema = 3                  # the JSON format of the Backlog.md version pinned in AGENTS.md
$UnplannedMarker = 'Found while:'   # the first line of every draft created by the capture rule

function Get-Phase([object]$Ordinal) {
    if ($null -eq $Ordinal) { return $null }
    foreach ($band in $Bands) {
        if ($Ordinal -ge $band.Lo -and $Ordinal -le $band.Hi) { return $band.Name }
    }
    return $null
}

function Get-Tier([object]$Item) {
    # The leading comma stops PowerShell unrolling a one- or zero-element array into a scalar or $null.
    return , @($Item.labels | Where-Object { $_ -in $TierLabels })
}

# A task is placed when it has exactly one tier label AND an ordinal in a band. The pre-roadmap ordinals
# (4000-137000, creation order) overlap the bands, so an ordinal alone proves nothing.
function Get-Placement([object]$Item) {
    if ((Get-Tier $Item).Count -ne 1) { return $null }
    return Get-Phase $Item.ordinal
}

function Invoke-BacklogJson([string[]]$CliArgs) {
    $raw = & backlog @CliArgs --json
    if ($LASTEXITCODE -ne 0) { throw "backlog $($CliArgs -join ' ') --json failed (exit $LASTEXITCODE)" }
    $json = ($raw | Out-String) | ConvertFrom-Json
    if ($json.schemaVersion -ne $BacklogSchema) {
        throw "backlog $($CliArgs -join ' ') returned JSON schema $($json.schemaVersion), and this script reads $BacklogSchema. Install the version pinned in AGENTS.md (Task Management), or update this script with the pin."
    }
    return $json
}

# ConvertFrom-Json already turns ISO-8601 strings into DateTime; never round-trip those through a
# culture-formatted string. Backlog timestamps are UTC.
function ConvertTo-Utc([object]$Value) {
    if ($null -eq $Value) { return $null }
    if ($Value -is [datetime]) {
        $utc = if ($Value.Kind -eq [DateTimeKind]::Local) { $Value.ToUniversalTime() } else { [datetime]::SpecifyKind($Value, [DateTimeKind]::Utc) }
        return [DateTimeOffset]::new($utc)
    }
    return [DateTimeOffset]::Parse([string]$Value, [Globalization.CultureInfo]::InvariantCulture,
        [Globalization.DateTimeStyles]::AssumeUniversal)
}

function Format-Day([object]$Value) {
    $utc = ConvertTo-Utc $Value
    return $utc ? $utc.ToString('yyyy-MM-dd') : '----------'
}

function Format-Title([string]$Title, [int]$Width = 64) {
    if ($Title.Length -le $Width) { return $Title }
    return $Title.Substring(0, $Width - 1) + '…'
}

function Write-Section([string]$Heading) {
    Write-Host ''
    Write-Host $Heading -ForegroundColor Cyan
}

$previousEncoding = [Console]::OutputEncoding
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8   # backlog prints UTF-8 (titles use — and ·)
Push-Location (Join-Path $PSScriptRoot '..')               # backlog finds the project from the current directory
try {
    $tasks = @((Invoke-BacklogJson @('task', 'list')).tasks)
    $drafts = @((Invoke-BacklogJson @('draft', 'list')).drafts)

    $milestoneTitles = @{}
    foreach ($line in (& backlog milestone list --plain)) {
        if ($line -match '^\s+(m-\d+):\s+(.+?)\s+\(\d+/\d+ done\)\s*$') { $milestoneTitles[$Matches[1]] = $Matches[2] }
    }
    function Get-MilestoneName([object]$Id) {
        if ($null -eq $Id) { return '(none)' }
        if ($milestoneTitles.ContainsKey($Id)) { return "$Id $($milestoneTitles[$Id])" }
        return [string]$Id
    }

    $open = @($tasks | Where-Object { $_.status -ne 'Done' })

    # --- Header -------------------------------------------------------------------------------------------
    $roadmapLine = Select-String -Path 'docs/roadmap.md' -Pattern '^\*\*Revision:\*\*' | Select-Object -First 1
    Write-Host ("RAD·kit roadmap status · {0:yyyy-MM-dd HH:mm} UTC" -f [DateTimeOffset]::UtcNow) -ForegroundColor White
    if ($roadmapLine) { Write-Host ($roadmapLine.Line -replace '\*\*', '') }
    Write-Host ("Open tasks: {0} · drafts: {1} · ordinal bands and rules: docs/roadmap.md" -f $open.Count, $drafts.Count)

    # --- In progress and paused ---------------------------------------------------------------------------
    $inProgress = @($open | Where-Object { $_.status -eq 'In Progress' } | Sort-Object ordinal)
    Write-Section "In progress ($($inProgress.Count)) · at most two per stream: the current task and one paused"
    if ($inProgress.Count -eq 0) { Write-Host '  (none)' }
    foreach ($t in $inProgress) {
        $comments = @((Invoke-BacklogJson @('task', 'view', $t.id)).task.comments)
        $last = if ($comments.Count -gt 0) { $comments[-1] } else { $null }
        $state = if ($last -and $last.body -match '^\s*Paused for') { 'PAUSED' } else { 'active' }
        $phase = Get-Placement $t
        Write-Host ("  {0,-9} {1,-7} {2,-9} {3}" -f $t.id, $state, ($phase ? $phase : 'unplaced'), (Format-Title $t.title))
        if ($state -eq 'PAUSED') {
            Write-Host ("            {0} ({1})" -f ($last.body -split "`n")[0].Trim(), (Format-Day $last.createdAt)) -ForegroundColor Yellow
        }
    }
    foreach ($group in ($inProgress | Group-Object milestone | Where-Object Count -gt 2)) {
        Write-Host ("  ! {0} has {1} tasks In Progress: check the limit for each of its streams" -f (Get-MilestoneName $group.Name), $group.Count) -ForegroundColor Yellow
    }

    # --- Waiting for the owner ----------------------------------------------------------------------------
    $asked = @($open | Where-Object { $_.needsFeedback } | Sort-Object ordinal)
    Write-Section "Waiting for the owner's answer: $($asked.Count) task(s)"
    if ($asked.Count -eq 0) { Write-Host '  (none)' }
    foreach ($t in $asked) { Write-Host ("  {0,-9} {1,-11} {2}" -f $t.id, $t.status, (Format-Title $t.title)) }

    # --- Next placed and ready ----------------------------------------------------------------------------
    $placed = @($open | Where-Object { Get-Placement $_ })
    $ready = @($placed | Where-Object { $_.status -eq 'To Do' -and $_.isReady } | Sort-Object ordinal)
    Write-Section "Next: placed, unblocked To Do tasks, lowest ordinal first ($($ready.Count) ready of $($placed.Count) placed)"
    if ($placed.Count -eq 0) { Write-Host '  (none placed yet: the P0b rewrite and r1 place the tasks in their bands)' }
    elseif ($ready.Count -eq 0) { Write-Host '  (no placed task is ready: the rest are in progress or blocked by a dependency)' }
    foreach ($t in ($ready | Select-Object -First $Top)) {
        Write-Host ("  {0,6} {1,-5} {2,-9} {3,-9} {4,-5} {5}" -f $t.ordinal, (Get-Phase $t.ordinal), (Get-Tier $t)[0], $t.id, $t.milestone, (Format-Title $t.title 56))
    }
    if ($ready.Count -gt 0) {
        Write-Host '  Next in each milestone:'
        foreach ($group in ($ready | Group-Object milestone | Sort-Object { $_.Group[0].ordinal })) {
            $first = $group.Group[0]   # $ready is already in ordinal order
            Write-Host ("    {0,-44} {1,-9} {2}" -f (Format-Title (Get-MilestoneName $group.Name) 44), $first.id, (Format-Title $first.title 48))
        }
    }

    # --- Draft inbox --------------------------------------------------------------------------------------
    $inbox = @($drafts | Where-Object { $null -eq $_.milestone } | Sort-Object createdAt)
    $legacyDrafts = @($drafts | Where-Object { $null -ne $_.milestone })
    Write-Section "Draft inbox: $($inbox.Count) waiting for triage (no milestone) · $($legacyDrafts.Count) older draft(s) already carry a milestone"
    if ($inbox.Count -eq 0) { Write-Host '  (empty)' }
    foreach ($d in ($inbox | Select-Object -First $Top)) {
        Write-Host ("  {0,-9} {1} {2}" -f $d.id, (Format-Day $d.createdAt), (Format-Title $d.title))
    }
    if ($inbox.Count -gt $Top) { Write-Host "  … and $($inbox.Count - $Top) more (backlog draft list --plain)" }

    # --- Unplaced and mislabelled -------------------------------------------------------------------------
    $multiTier = @($open | Where-Object { (Get-Tier $_).Count -gt 1 })
    $unplaced = @($open | Where-Object { -not (Get-Placement $_) } | Sort-Object ordinal)
    Write-Section "Unplaced open tasks: $($unplaced.Count) (not exactly one tier label, or an ordinal outside the bands)"
    if ($unplaced.Count -eq 0) { Write-Host '  (none)' }
    foreach ($t in ($unplaced | Select-Object -First $Top)) {
        $tier = (Get-Tier $t) -join '+'
        Write-Host ("  {0,-9} ord {1,-7} {2,-10} {3,-5} {4}" -f $t.id, $t.ordinal, ($tier ? $tier : '-'), $t.milestone, (Format-Title $t.title 52))
    }
    if ($unplaced.Count -gt $Top) { Write-Host "  … and $($unplaced.Count - $Top) more (-Top to see them)" }
    foreach ($t in $multiTier) { Write-Host "  ! $($t.id) carries more than one tier label: $((Get-Tier $t) -join ', ')" -ForegroundColor Yellow }

    # --- Must work left -----------------------------------------------------------------------------------
    $mustOpen = @($open | Where-Object { (Get-Tier $_) -contains 'must-v1' })
    Write-Section "Must work left: $($mustOpen.Count) open must-v1 task(s)"
    if ($mustOpen.Count -eq 0) { Write-Host '  (no task carries must-v1 yet: P0b applies the tier labels)' }
    foreach ($group in ($mustOpen | Group-Object milestone | Sort-Object Name)) {
        $doing = @($group.Group | Where-Object { $_.status -eq 'In Progress' }).Count
        Write-Host ("  {0,-48} {1,3} open ({2} in progress)" -f (Format-Title (Get-MilestoneName $group.Name) 48), $group.Count, $doing)
    }

    # --- Bug bar (V1-31) -----------------------------------------------------------------------------------
    # V1-31: no open High-priority or data-loss bug at 1.0. The saved query is `backlog task list --type bug`,
    # complete only while every bug is typed `bug`, so a `bug` label without the type is flagged here.
    $bugs = @($open | Where-Object { $_.type -eq 'bug' -or $_.labels -contains 'bug' } | Sort-Object ordinal)
    $barred = @($bugs | Where-Object { $_.priority -eq 'high' -or $_.labels -contains 'data-loss' })
    Write-Section "Bug bar (V1-31): $($bugs.Count) open bug(s) · $($barred.Count) High or data-loss, which must be 0 at the RC"
    Write-Host '  Query: backlog task list --type bug --exclude-status Done --plain'
    if ($bugs.Count -gt 0) {
        $byTier = foreach ($tier in $TierLabels) { "{0} {1}" -f @($bugs | Where-Object { (Get-Tier $_) -contains $tier }).Count, $tier }
        Write-Host "  By tier: $($byTier -join ' · ')"
    }
    foreach ($t in ($barred | Select-Object -First $Top)) {
        $flag = if ($t.labels -contains 'data-loss') { 'data-loss' } else { $t.priority }
        Write-Host ("  {0,-9} {1,-9} {2,-11} {3,-5} {4}" -f $t.id, $flag, $t.status, $t.milestone, (Format-Title $t.title 52))
    }
    if ($barred.Count -gt $Top) { Write-Host "  … and $($barred.Count - $Top) more (-Top to see them)" }
    foreach ($t in $bugs) {
        if ($t.type -ne 'bug') { Write-Host "  ! $($t.id) is labelled bug but not typed bug, so the query misses it: backlog task edit $($t.id) --type bug" -ForegroundColor Yellow }
        if ((Get-Tier $t).Count -ne 1) { Write-Host "  ! $($t.id) is a bug without exactly one tier label" -ForegroundColor Yellow }
        if (-not $t.priority) { Write-Host "  ! $($t.id) is a bug without a priority: V1-31 counts the High ones" -ForegroundColor Yellow }
    }

    # --- Drift --------------------------------------------------------------------------------------------
    $sinceUtc = [DateTimeOffset]::new($Since.Date, [TimeSpan]::Zero)
    $finished = @($tasks | Where-Object {
            $_.status -eq 'Done' -and $null -ne $_.updatedAt -and (ConvertTo-Utc $_.updatedAt) -ge $sinceUtc
        })
    $unplanned = @($finished | Where-Object {
            $description = (Invoke-BacklogJson @('task', 'view', $_.id)).task.description
            $description -and $description.Contains($UnplannedMarker)
        })
    $plannedCount = $finished.Count - $unplanned.Count
    $share = if ($finished.Count -gt 0) { [math]::Round(100.0 * $unplanned.Count / $finished.Count) } else { 0 }
    Write-Section ("Drift since {0:yyyy-MM-dd}: tasks Done and last updated since then; unplanned = description has '{1}'" -f $Since, $UnplannedMarker)
    Write-Host ("  Planned finished: {0} · unplanned finished: {1} · unplanned share: {2} % · drafts waiting: {3} · must-v1 left: {4}" -f $plannedCount, $unplanned.Count, $share, $inbox.Count, $mustOpen.Count)
    if ($share -gt 20) { Write-Host '  ! The unplanned share is above 20 %: discuss it at the next gate' -ForegroundColor Yellow }
    Write-Host '  Record these at a gate before the tidy archives Done tasks: archived tasks drop out of the count.'
}
finally {
    Pop-Location
    [Console]::OutputEncoding = $previousEncoding
}
