---
id: TASK-383
title: >-
  Smoke leg run35003: UIA clicks on the PyRevit Spy pulldown items no longer run
  their commands
status: Done
assignee:
  - '@claude'
created_date: '2026-12-17T11:27:01Z'
updated_date: '2026-12-18T02:12:40Z'
labels:
  - bug
  - smoke
  - should-v1
milestone: m-19
dependencies: []
priority: medium
type: bug
ordinal: 41940
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-375. The TASK-350.03 / TASK-382 UIA leg (Open-SpyItem: invoke the PyRevit Tools tab, expand Spy, Invoke 'Find All Loaded Assemblies' / 'List Elements') reports 'invoked' but no command is dispatched: no command log line, no dialog, on Revit 2025 and 2026. It worked at 02:43 on 2026-12-17 ('FindLoadedAssemblies: listed 434 assemblies'); the pyRevit modules were redeployed at 02:48. Same result with master's Core (cf3396f) deployed, so not a Core change. Suspect the leg's element choice (several elements named Spy) or the redeployed module's ribbon; needs a UIA dump of the expanded pulldown.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The cause of the leg's 'invoked' with no command is found and recorded, with a UIA dump
- [x] #2 The revit-manual-test-checklist skill says how a UIA leg runs a pulldown item, replacing the wrong 'UIA clicks do nothing'
- [x] #3 Invoking the item's Button runs the command through the ribbon on 2025, 2026 and 2027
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
Self-approved (overnight delegation). 1) UIA dump of the opened Spy pulldown on 2026 (diag129): the item name matches a ListItem (SelectionItem only), its Button (Invoke) and a Text; the leg's FindFirst took the ListItem and Select() does nothing. 2) Invoke the Button instead on every year and read the command's log line. 3) Replace the skill's sentence in step 4a; no other copy (grep). 4) Withdraw MANUAL-CHECKS item 1: the ribbon's own Invoke runs the command, so it is not a module or pulldown defect. Docs and backlog only: no build tier needed.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-375 wrap-up, 2026-12-17): Bug Fixes, medium. First check whether a real mouse click on Spy > List Elements runs the command; if it does not, this is a pyRevit-module or ribbon-pulldown defect and goes High. If it does, fix the leg's element choice (dump the UIA elements named Spy and the expanded pulldown).

2026-12-17 evening (Claude, during TASK-129):
- Cause of the leg's failure, read through UIA on 2026.5: the opened pulldown's items are a Text inside a Custom element with no Invoke, Toggle or SelectionItem pattern, so the leg's 'invoked' did nothing. The revit-manual-test-checklist skill already says so (step 4a).
- The leg's fix is PostCommand of the item's own ribbon id through rvt-mcp. It ran Find All Loaded Assemblies and List Elements ('Levels') through Core's proxy on 2025.5, 2026.5 and 2027.3, with correct Output. So the item's command binding is right.
- Still open, from the triage note: a real mouse click on RAD·kit › pyRevit for RAD·kit › Spy › List Elements, which is in MANUAL-CHECKS.
  - If the click runs the command, close this as a test-tooling issue. Nothing to change in RAD·kit; the leg uses PostCommand.
  - If it doesn't, this goes High.

2026-12-18 (Claude): UIA dump of the opened Spy pulldown on 2026.5 (diag129, first opening): the item's name matches a ListItem (cls ListBoxItem, SelectionItem/ScrollItem only), the Button inside it (Invoke) and a Text. The leg's Find-Named took the first, the ListItem, and Invoke-El fell back to SelectionItem.Select(), which does nothing: hence 'invoked' with no command. The 2026-12-17 note's 'no Invoke anywhere' was a menu opened for the second time in a session, which shows no buttons (tools/smoke/legs/task-349.ps1). Invoking the Button ran Find All Loaded Assemblies through the ribbon on 2025.5 (444 assemblies), 2026.5 (451) and 2027.3 (597), each with 'Command FindLoadedAssemblies completed'. So no module or pulldown defect: MANUAL-CHECKS item 1 withdrawn. The skill's step 4a sentence is replaced; the correction is in the skill's new HISTORY.md. Learning capture: that replacement is the capture (a smoke-leg author designs the wrong click before any test can catch it; no test can enforce a UIA choice).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-17T19:48:27Z

---

Placed 2026-12-17: should-v1, Bug Fixes, ordinal 41940. It concerns a smoke leg, not product code; smoke legs are how releases are checked.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A smoke-tooling bug, not a product one. The Spy UIA leg chose the pulldown item's ListItem by name and selected it, which runs nothing; the item's Button inside it, invoked, runs the command through the ribbon on 2025, 2026 and 2027. The revit-manual-test-checklist skill's step 4a now says so (it had said UIA clicks on pulldown items do nothing), with the story in the skill's new HISTORY.md; the owner's mouse check is withdrawn. Docs and backlog only. Also in this PR: DRAFT-002 triaged to TASK-391 (should-v1, RV1-G, 41980).
<!-- SECTION:FINAL_SUMMARY:END -->
