<#
.SYNOPSIS
    TASK-323: may unattended agent work start a new task? Prints ok or stop and exits 0 or 1.
.DESCRIPTION
    The owner's rule: the weekly Claude allowance left must not drop below 5% per day left before the reset (with a
    Sunday 16:00 reset, at least 5% at Saturday 16:00 and 20% at Wednesday 16:00; the floor falls linearly between).

    The reading comes from the meter file that the owner's Claude Code status line writes from its stdin JSON
    (`rate_limits.seven_day.used_percentage`, 0-100, and `rate_limits.seven_day.resets_at`, Unix seconds; see
    code.claude.com/docs/en/statusline). The file holds:
        { "used_percentage": 41.2, "resets_at": 1738857600, "at": 1738425600 }
    where `at` is when the status line saved it (Unix seconds).

    Stop also when there is no reading, the reading is older than -MaxAgeHours, or its reset time has passed: the
    check must never let work start on a guess. It only gates the start of a new task; it never blocks a session.
.EXAMPLE
    pwsh tools/Test-UsageFloor.ps1
#>
[CmdletBinding()]
param(
    [string]$MeterFile = (Join-Path $HOME '.claude/budget/meter.json'),
    [DateTimeOffset]$Now = [DateTimeOffset]::UtcNow,
    [double]$FloorPerDay = 5,
    [double]$MaxAgeHours = 6
)
$ErrorActionPreference = 'Stop'

function Stop-Work([string]$Reason) {
    Write-Output "stop: $Reason"
    exit 1
}

if (-not (Test-Path -LiteralPath $MeterFile)) {
    Stop-Work "no usage reading at $MeterFile (the status line writes it after Claude's first reply in a session)"
}
try {
    $meter = Get-Content -LiteralPath $MeterFile -Raw | ConvertFrom-Json
    $used = [double]$meter.used_percentage
    $resets = [DateTimeOffset]::FromUnixTimeSeconds([long]$meter.resets_at)
    $at = [DateTimeOffset]::FromUnixTimeSeconds([long]$meter.at)
} catch {
    Stop-Work "the usage reading in $MeterFile cannot be read: $($_.Exception.Message)"
}

$age = $Now - $at
if ($age.TotalHours -gt $MaxAgeHours) {
    Stop-Work ("the usage reading is {0:N1} hours old (limit {1} h)" -f $age.TotalHours, $MaxAgeHours)
}
if ($Now -ge $resets) {
    Stop-Work "the usage reading is from before the weekly reset at $($resets.ToLocalTime().ToString('yyyy-MM-dd HH:mm'))"
}

$daysLeft = ($resets - $Now).TotalDays
$floor = $FloorPerDay * $daysLeft
$remaining = 100 - $used
$summary = 'used {0:N1}%, remaining {1:N1}%, floor {2:N1}% ({3:N2} days to the reset at {4})' -f `
    $used, $remaining, $floor, $daysLeft, $resets.ToLocalTime().ToString('ddd yyyy-MM-dd HH:mm')

if ($remaining -lt $floor) {
    Stop-Work "below the usage floor: $summary"
}
Write-Output "ok: $summary"
exit 0
