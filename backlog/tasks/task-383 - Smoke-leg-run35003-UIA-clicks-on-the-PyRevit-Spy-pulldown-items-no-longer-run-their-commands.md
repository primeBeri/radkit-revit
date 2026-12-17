---
id: TASK-383
title: >-
  Smoke leg run35003: UIA clicks on the PyRevit Spy pulldown items no longer run
  their commands
status: To Do
assignee: []
created_date: '2026-12-17T11:27:01Z'
updated_date: '2026-12-17T22:48:13Z'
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

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-375 wrap-up, 2026-12-17): Bug Fixes, medium. First check whether a real mouse click on Spy > List Elements runs the command; if it does not, this is a pyRevit-module or ribbon-pulldown defect and goes High. If it does, fix the leg's element choice (dump the UIA elements named Spy and the expanded pulldown).

2026-12-17 evening (Claude, during TASK-129):
- Cause of the leg's failure, read through UIA on 2026.5: the opened pulldown's items are a Text inside a Custom element with no Invoke, Toggle or SelectionItem pattern, so the leg's 'invoked' did nothing. The revit-manual-test-checklist skill already says so (step 4a).
- The leg's fix is PostCommand of the item's own ribbon id through rvt-mcp. It ran Find All Loaded Assemblies and List Elements ('Levels') through Core's proxy on 2025.5, 2026.5 and 2027.3, with correct Output. So the item's command binding is right.
- Still open, from the triage note: a real mouse click on RAD·kit › pyRevit for RAD·kit › Spy › List Elements, which is in MANUAL-CHECKS.
  - If the click runs the command, close this as a test-tooling issue. Nothing to change in RAD·kit; the leg uses PostCommand.
  - If it doesn't, this goes High.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-17T19:48:27Z

---

Placed 2026-12-17: should-v1, Bug Fixes, ordinal 41940. It concerns a smoke leg, not product code; smoke legs are how releases are checked.

---
<!-- COMMENTS:END -->
