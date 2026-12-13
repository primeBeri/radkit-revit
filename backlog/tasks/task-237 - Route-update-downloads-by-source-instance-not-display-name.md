---
id: TASK-237
title: Route update downloads by source instance, not display name
status: Done
assignee:
  - '@claude'
created_date: '2026-12-09T04:12:22Z'
updated_date: '2026-12-10T01:12:52Z'
labels:
  - should-v1
milestone: m-4
dependencies:
  - TASK-160
priority: medium
type: bug
ordinal: 30350
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Split from TASK-177 (N-21 AC#2) on 2026-12-09, because it follows N-05 (TASK-160), which restructures the same apply loop (D-17). Downloads are routed by display name (`UpdateModulesCommand.cs:146,177`), so two sources with the same `name:` collide. TASK-177 gives a start-up warning for duplicate names in the meantime.

- **Tier:** should-v1 (bug) · V1-31, V1-15 · Size S · Phase P2 · Owner legs: none
- **Depends on:** TASK-160
- **Source:** 06 §3 N-21 AC#2
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Downloads are routed by source instance, not display name, so two sources of different types with the same `name:` each download from themselves (headless)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Entries carry the IModuleSource that listed them (Source, stamped by UpdateCatalogue.CheckAsync); UpdateDownloads.Open routes module and Core downloads through it; UpdateModulesFlow drops both Name== lookups. Headless test first: a path and a GitHub source both named 'Shared', each entry downloads its own bytes.
2. Re-place TASK-261 at 30650 (after must-v1 TASK-183).
3. Standard verification; update leg in Revit on every installed year.
4. Inline self-review (updater.md, updater-sources.md).
5. Learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Evidence: UpdateDownloadsTests (a GitHub source with a fake handler and a path source, both named 'Shared', GitHub first) seen failing (entries had no Source), then passing; each module entry and Core bundle downloads its own source's bytes. Revit leg on 2025/2026/2027 (13/13 each): config with a github-repo source 'Shared' listed first (no such repository, its listing fails) and the path source 'Shared'; Update Modules updated acme.survey.main 0.1.0 to 0.1.1 from the path source. Before the fix that download went to the first source named 'Shared', the GitHub one. Standard verification 962 per year, 0 warnings, format clean. Inline self-review against updater.md/updater-sources.md: Updates layer Revit-free, sync-over-async unchanged, listing still only via CheckAsync, nothing relies on entry equality. Learning: one updater-sources.md line (download only through UpdateDownloads.Open), history in .claude/history/rules/updater.md. Docs: none needed (no user-visible change beyond the fix).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Update Modules downloaded each update from the first configured source with the entry's display name, so two sources sharing a name: (for example a GitHub repo and a file share) sent every download to the first. UpdateCatalogue.CheckAsync now stamps each module entry and Core bundle with the IModuleSource that listed it, and the new UpdateDownloads.Open downloads through that instance; Update Modules uses it for Core and modules, and its apply loop no longer takes the source list. SourceName stays for display.

Verification: UpdateDownloadsTests (red, then green); standard verification on 2025/2026/2027 (962 tests each, 0 warnings, format clean); in Revit on all three years, an update from a path source named like a failing github-repo source listed before it: Updated, 13/13 per year. Rule: updater-sources.md, download only through UpdateDownloads.Open. Also re-placed TASK-261 at 30650, after must-v1 TASK-183.
<!-- SECTION:FINAL_SUMMARY:END -->
