---
id: TASK-074
title: >-
  Correct CLAUDE.md drift and reconcile Revit-version claims (QC-16, QC-17,
  QC-18)
status: Done
assignee: []
created_date: '2026-07-02 21:22'
updated_date: '2026-07-03 08:44'
labels:
  - route-to-v1
  - docs
milestone: m-14
dependencies: []
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
priority: medium
ordinal: 72000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Three actively-misleading doc drifts: (1) CLAUDE.md claims the SDK has "no Revit API dep" — the SDK references RevitAPI/RevitAPIUI and seven SDK files use Autodesk.Revit.* types; this feeds a wrong mental model (e.g. that hosted CI is trivial). (2) CLAUDE.md's testing section claims two skipped tests that no longer exist and under-lists the suites — point at docs/conventions/testing.md instead of duplicating it. (3) Version claims disagree: design spec says Revit 2025+, README/CLAUDE.md say 2026+, the build pins 2026 — reconcile with the RV1-D plan (2025+2026 at V1).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 CLAUDE.md describes the SDK accurately: references the Revit API for the command/output/UI contract types; only a subset is headless-safe (pointer to testing.md)
- [x] #2 CLAUDE.md testing section no longer claims skipped tests and defers detail to docs/conventions/testing.md
- [x] #3 Spec, README and CLAUDE.md agree on the supported Revit versions and note where the authoritative statement lives
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
CLAUDE.md: SDK line in Solution Structure + a full Architecture bullet now state the HintPath Revit references, the headless-safe-subset pointer (docs/conventions/testing.md) and the CI implication (waits on TASK-080). Testing section rewritten: "no skipped tests", defers detail to docs/conventions/testing.md + .claude/rules/testing.md; also fixed the stale "Huml.Net 0.2.0-alpha.1" (now points at Directory.Packages.props as the pin source, so it cannot drift again). Version reconciliation: one canonical statement in CLAUDE.md, README.md and a "Version status" callout in the design spec — RevitYear in Directory.Build.props is authoritative (2026 today), V1 = 2025+2026 via RV1-D. Deploy path in CLAUDE.md now says $(RevitYear) instead of hardcoded 2026.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
QC-16/17/18 closed: CLAUDE.md accurately describes the SDK's Revit API dependency and current test suites, and CLAUDE.md/README/design spec all carry one canonical Revit-version statement anchored on Directory.Build.props' RevitYear.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
