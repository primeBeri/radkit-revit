---
id: TASK-350.12
title: >-
  pyRevit Tools for RAD·kit: audit against pyRevit, and list the fixes to offer
  back upstream
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-18T11:40:38Z'
updated_date: '2026-12-18T16:16:43Z'
labels:
  - pyrevit
  - docs
  - should-v1
milestone: m-24
dependencies: []
parent_task_id: TASK-350
priority: low
type: docs
ordinal: 41755
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner notes, 2026-12-18 (in 1.0 at the owner's choice): RAD·kit and pyRevit should be symbiotic. The port should say what it does differently and why, and the fixes we made to pyRevit's behaviour should go back to pyRevit where they help. The gap analysis (../radkit-module-pyrevit-tools docs/gap-analysis.md) already records many deviations per command, among them pyRevit faults: Data Schema Entities prints None for every field (DisplayUnitType, removed in Revit 2022); Fill Grids reads FillPatternId (removed in 2019); External Services compares GUIDs with names, so it marks none built-in and its per-server Builtin flag is always False; Revision Clouds never finds the revision number parameter; Sheets with Hidden Characters' pairing. Any upstream issue or PR on pyrevitlabs/pyRevit is a public post and needs the owner's OK on its wording first.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The gap analysis gives, per command, each deviation from pyRevit with its reason (a RAD·kit constraint, a Revit API change, or a pyRevit fault), checked against pyRevit's current develop source with the commit named
- [x] #2 An 'Offer upstream' list names each pyRevit fault found, with a minimal Revit-version-specific repro and the fix as ported, ready to post
- [ ] #3 Nothing is posted upstream without the owner's OK on the wording; each item the owner approves becomes an issue or PR, linked from the list
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Plan (self-approved under the owner's standing delegation): (1) reference: pyRevit develop at f0e5556 (2026-12-18), a local shallow clone read for reference only, nothing copied; (2) audit in three parallel read-only passes (Wipe's 17 commands; Spy's 4 including List Elements' 32 listings; Pick's 4 + Tab Coloring + its Settings part): for every gap-analysis deviation, check the claim about pyRevit against develop, classify the reason (RAD·kit constraint, Revit API change, pyRevit fault), and find deviations the doc misses by reading both sources side by side; (3) rewrite docs/gap-analysis.md in the module repo so every row names each deviation with its reason class and the audit commit, and add an 'Offer upstream' section: each pyRevit fault with the Revit versions affected, a minimal repro, and the fix as ported, worded ready to post, marked 'not posted: awaiting the owner's OK'; (4) any fault claim the source contradicts is corrected, not kept; (5) self-review of the doc against the code; module suite unchanged (docs only) but run once; AC#3 goes to MANUAL-CHECKS as the owner's wording approval, nothing posted. Branch feat/task-350.12-audit from feat/task-350.10-settings-window, local only.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Done in radkit-module-pyrevit-tools, branch feat/task-350.12-audit (from feat/task-350.10-settings-window; local commits only): 9e9be34 (the audit) and ec41bc5 (wording). Reference: pyRevit develop at f0e5556 (2026-12-18, merge of PR #4492), a local shallow clone read for reference only; nothing copied (quotes kept to a few words, as pyRevit is GPL-3).

Method: three read-only passes in parallel (Wipe; Spy with List Elements' 32 listings; Pick, Tab Coloring and its Settings part), each marking every claim of the gap analysis CONFIRMED, WRONG or OUTDATED against a cited pyRevit file and line, classing each difference, and reading the port beside pyRevit for differences the doc missed. I re-read the source for every headline finding (External Services' GUID-vs-name test, Revision Clouds' lookup, the central log's replace, the Wipe layout, the 'master' template rule, the per-filter delete, Deep Purge's workshared prompt, colorize_docs' default, the colour-keyed filter dict, Save's init_doc_colorizer, save_b not default): all held.

Result: docs/gap-analysis.md names, per command, each difference with one reason (RAD·kit, Revit API, pyRevit fault, Port choice). Corrected claims: pyRevit's Wipe layout lists AVF and External Services; All Constraints is not pyRevit's Wipe Attached Constraints (a different, selection-scoped tool); pyRevit's tab colouring is off by default too (the difference is that ours saves the button's state); Enter does not save in pyRevit either; pyRevit's last assembly section is every 'pyrevit'-named assembly; pyRevit's central-log start never fails; in a family, pyRevit's Unused Shared Parameters lists every entry. Three code comments repeating the old claims fixed. About 40 differences the doc missed are now listed. 'Offer upstream': 25 items (24 faults, one cosmetic batch), each with Revit versions, pyRevit file:line at f0e5556, a repro and the fix as ported; none posted, none yet run against pyRevit in Revit (each is reproduced before posting).

Module suite 343/343 on R26 after the comment fixes, 0 warnings, format clean (docs and comments only).

Found while (behaviour gaps, not fixed here): TASK-403 (Deep Purge's workshared check-out warning, which pyRevit added in #4492; Medium), TASK-404 (pyRevit's selection-scoped Wipe Attached Constraints not ported), TASK-405 (Unused Filters per-filter delete, the 'master' template rule, Empty Tags' Shift-click prompt), TASK-406 (Pick in a graphical column schedule); all m-24, should-v1. Also recorded in the doc, no task: pyRevit develop's agent tab highlight is invisible to our coexistence check (not in a pyRevit release yet). Learning capture: nothing passes the admission test. AC#3: MANUAL-CHECKS item 4; the task stays In Progress until the owner approves wording and the approved items are posted and linked.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The pyRevit Tools gap analysis is audited against pyRevit's develop at f0e5556. Every command's differences from pyRevit are listed with one reason each (a RAD·kit constraint, a Revit API change, a pyRevit fault, or a deliberate port choice), seven earlier claims about pyRevit are corrected, and about 40 differences the doc had missed are added. A new 'Offer upstream' section holds 25 pyRevit faults (one a cosmetic batch), each with the Revit versions, pyRevit's file and line, a repro and the fix as the port does it, ready to post once the owner approves the wording; none is posted. Four behaviour gaps the audit found are placed as TASK-403 to TASK-406, the first (Deep Purge's workshared warning) at Medium.
<!-- SECTION:FINAL_SUMMARY:END -->
