# TASK-207's start-up leg: a module whose OnLoad throws is released (or, when Revit pins it, kept tracked) without
# holding up start-up. Run: pwsh tools\smoke\Invoke-RadKitSmoke.ps1 -LegFile tools\smoke\legs\task-207.ps1
# Each leg: Id, Title, and Run { param($Paths, $Configuration, $Result) }; see task-162.ps1.

# The time of the log entry holding line Index: entries start "HH:mm:ss.fff [LVL]", their message lines follow.
function Get-Leg207Time([string[]]$Log, [int]$Index) {
    for ($i = $Index; $i -ge 0; $i--) {
        if ($Log[$i] -match '^(\d\d:\d\d:\d\d\.\d{3}) \[') { return [datetime]::ParseExact($Matches[1], 'HH:mm:ss.fff', $null) }
    }
    $null
}

@(
    @{
        Id    = '207-1'
        Title = 'OnLoad throws at start-up: Error, its ALC released or kept tracked, start-up completes'
        Run   = {
            param($Paths, $Configuration, $Result)
            Install-SmokeFixture -Paths $Paths -Configuration $Configuration -Fixture Throwing -Version '1.0.0' | Out-Null
            $run = Invoke-SmokeSession -Paths $Paths -Result $Result
            $threw = 'Module threw during OnLoad\(\)'
            Test-SmokeLog -Result $Result -Log $run.Log -Name 'its OnLoad failure is logged' -Pattern $threw -Count 1
            $released = 'Released the failed load of radkit\.test\.throwing-fixture'
            $kept = 'radkit\.test\.throwing-fixture''s failed load stays loaded'
            $releasedAt = Get-SmokeLogIndex -Log $run.Log -Pattern $released
            $keptAt = Get-SmokeLogIndex -Log $run.Log -Pattern $kept
            Add-SmokeCheck -Result $Result -Name 'its ALC is either released or kept tracked, once' `
                -Passed (($releasedAt -ge 0) -xor ($keptAt -ge 0)) -Seen "released line: $($releasedAt -ge 0), kept line: $($keptAt -ge 0)"
            $threwAt = Get-SmokeLogIndex -Log $run.Log -Pattern $threw
            $endAt = [Math]::Max($releasedAt, $keptAt)
            if ($threwAt -ge 0 -and $endAt -ge 0) {
                $ms = ((Get-Leg207Time $run.Log $endAt) - (Get-Leg207Time $run.Log $threwAt)).TotalMilliseconds
                $outcome = if ($releasedAt -ge 0) { 'released' } else { 'kept (pinned)' }
                $Result.Notes.Add("207-1: $outcome; the release took $ms ms of start-up (TASK-207 review M-3)")
            }
        }
    }
)
