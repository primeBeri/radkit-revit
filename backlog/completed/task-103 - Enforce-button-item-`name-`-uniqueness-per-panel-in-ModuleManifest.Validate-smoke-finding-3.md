---
id: TASK-103
title: >-
  Enforce button/item `name:` uniqueness per panel in ModuleManifest.Validate
  (smoke finding #3)
status: Done
assignee: []
created_date: '2026-07-04 11:10'
labels:
  - route-to-v1
  - bug
  - validation
  - huml-schema
milestone: m-15
dependencies: []
references:
  - src/RadKit.Revit.SDK/ModuleManifest.cs
  - src/RadKit.Revit.SDK.Tests/ModuleManifestValidationTests.cs
priority: high
ordinal: 101000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
RV1-B re-verify finding (doc-002). Duplicate `name:` values within a panel were unenforced and failed late with confusing errors: the proxy-slot key is (module, panel-name, item-name), so duplicates silently DEDUPE onto one slot — cross-wiring two buttons to whichever command registered last — and crash stack builds at startup with Revit's "The name already exists: RadKitProxy_0011" (the user's restart error).

Fix (delivered on the RV1-B branch): ModuleManifest.Validate() (the FATAL tier, not ValidateRibbon's soft per-element tier — ambiguous identity is a dispatch-correctness hazard) rejects any duplicate non-blank name within a panel across top-level buttons, stacked children (including a stacked pulldown's items) and dropdown items. Panels are keyed by NAME across tabs (the slot key has no tab component). Markers (separator/slideout) exempt. Module lands in Error state with a message naming the duplicate and the panel. 6 new headless tests in ModuleManifestValidationTests.
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [ ] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [ ] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
