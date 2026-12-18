---
id: TASK-350
title: 'pyRevit for RAD·kit: a bundled subset of pyRevit on the RAD·kit tab'
status: To Do
assignee: []
created_date: '2026-12-15T12:07:55Z'
updated_date: '2026-12-18T14:16:14Z'
labels:
  - pyrevit
  - must-v1
milestone: m-24
dependencies:
  - TASK-129
priority: medium
type: feature
ordinal: 41700
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner action and decision (2026-12-15): a subset of pyRevit, ported to RAD·kit, ships in the RAD·kit bundle as standard. It goes on the RAD·kit tab as one panel, "pyRevit for RAD·kit". The subset is kept small on purpose. It is a gap analysis of what RAD·kit's SDK and UI lack, and an easy way to translate tools in both directions.

The subset: every command in pyRevit's
- Project › Wipe;
- Selection › Pick;
- pyRevit › Spy;
- Toggles › Tab Colouring.

Owner decision on licence: **bundled, under its own licence.**
- The port is a derivative of pyRevit, so it is GPL v3. It stays a separate module in its own repository: `radkit-module-pyrevit-tools`, TASK-129. The Wipe commands are already there.
- RAD·kit Core stays MIT.
- The bundle carries both, so it becomes mixed-licence.

Sequencing: the module builds against the published RAD·kit SDK package (TASK-129). It can therefore be bundled from the first release candidate whose SDK it was built against.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Every subtask is Done, and the bundle installs the module with its panel "pyRevit Tools for RAD·kit" on the RAD·kit tab
- [ ] #2 A gap analysis in the module repository maps each ported pyRevit command to its RAD·kit version, and lists every gap found (SDK, UI, settings, ribbon), each with a task or draft
<!-- AC:END -->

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
From TASK-344 (2026-12-15): the Icon Helper now centres glyphs on Material's 24-unit grid. Regenerate the pyRevit family repository's icons with it (generate <names> --output <icons> --force) before they ship.

Owner decision (2026-12-17, working through the decision tasks together): Claude works on the port in the local radkit-module-pyrevit-tools repository, committing but never pushing. The owner creates the public GitHub repository when ready; Claude then adds the remote and pushes (TASK-129).
<!-- SECTION:NOTES:END -->
