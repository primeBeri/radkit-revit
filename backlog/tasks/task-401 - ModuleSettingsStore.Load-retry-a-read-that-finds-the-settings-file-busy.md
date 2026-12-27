---
id: TASK-401
title: 'ModuleSettingsStore.Load: retry a read that finds the settings file busy'
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-18T15:46:06Z'
updated_date: '2026-12-27T20:43:00Z'
field_updated_at:
  status: '2026-12-27T20:39:14.863Z'
  assignee: '2026-12-27T20:39:14.863Z'
  content: '2026-12-27T20:43:00.258Z'
labels:
  - should-v1
milestone: m-19
dependencies: []
modified_files:
  - src/RadKit.Revit.Core/Services/ModuleSettingsStore.cs
  - src/RadKit.Revit.SDK.Tests/ModuleSettingsStoreTests.cs
  - docs/conventions/module-settings.md
priority: low
type: bug
ordinal: 41780
workflow_history:
  - at: '2026-12-27T20:39:14Z'
    from: To Do
    status: In Progress
  - at: '2026-12-27T20:43:00Z'
    checked: {ac: [1], dod: [2, 3, 4, 5]}
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-350.10 (Production Readiness Pass 1, M2). ModuleSettingsStore.Save waits out a busy file (WhileTheFileIsBusy for KeepOtherKeys, MoveIntoPlace), but Load reads once and falls back to the defaults on any IOException/UnauthorizedAccessException. Low risk: Load opens with FileShare.ReadWrite|Delete and writers replace the file by an atomic move, so another Revit session saving cannot fail the read; only an outside program holding the file exclusively (antivirus scan, a sync client) can. Then the module runs on defaults, and the next Save of that settings class writes those defaults over the owner's values. Fix: wrap Load's ReadText in WhileTheFileIsBusy too (same sharing-violation filter). Headless-testable with a FileStream held FileShare.None for ~300 ms.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 ModuleSettingsStore.Load waits out a file held exclusively by another process (the same busy filter and delay as Save) before falling back to the defaults; a headless test holds the file FileShare.None briefly and Load returns the saved values
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Red: ModuleSettingsStoreTests (headless) - a FileStream holds settings.huml with FileShare.None while Load runs, then is released; Load must return the saved values with no warning. A second test pins the fallback: a file held throughout still gives the defaults with a warning, and Load does not throw. Rule file: testing.md.
2. Green: in ModuleSettingsStore.Load, wrap ReadText in WhileTheFileIsBusy (same filter and delay as Save). Update the comments that say only another Revit session is waited out, and docs/conventions/module-settings.md if it describes the read.
3. Verify: the whole headless suite, dotnet format, then CI for every year. No smoke leg: the path is Revit-free and fully covered headless. No high-risk surface, so the final diff is self-reviewed.

Decision: access denied is retried for reads too. A file being replaced can briefly report it, and the criterion asks for the same filter as Save. Cost: a permanently denied file delays each Load by about 2 s, as it already delays Save.
<!-- SECTION:PLAN:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A module's saved settings are no longer replaced by defaults because another program held the settings file for a moment.

**Cause:** `ModuleSettingsStore.Load` read the file once and fell back to the defaults if a virus scan or a sync client had it open. The module's next save then wrote those defaults over the user's values. `Save` already waited for a busy file; `Load` did not.

**Change:** `Load` now reads through `WhileTheFileIsBusy`, with the same filter and delay as `Save`. The module settings guide describes the wait.

**Tests:** two headless tests. A file held briefly loads the saved values with no warning (seen failing first: 800 instead of 2). A file held throughout still gives the defaults with a warning.

**Trade-off:** a file that stays locked or denied now delays each `GetSettings` call by about two seconds on the calling thread, as it already delayed a save. A missing file still returns at once.

**Remaining limit:** if the file stays busy beyond that wait, the defaults are still returned, and a later save can still write them.

No public SDK change. No Revit smoke leg: the path is Revit-free and covered headless.
<!-- SECTION:FINAL_SUMMARY:END -->
