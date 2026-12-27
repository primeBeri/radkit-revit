---
id: TASK-028
title: >-
  Write the module developer test runbook (unit + integration, Viewer-mode
  boundary)
status: Done
assignee:
  - primeBeri
created_date: '2026-06-21T21:06:00Z'
updated_date: '2026-12-13T00:35:57Z'
labels: []
milestone: m-11
dependencies: []
modified_files:
  - docs/conventions/testing.md
  - README.md
  - CLAUDE.md
  - docs/conventions/integration-testing.md
priority: medium
ordinal: 30000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** Developers and agents run integration tests on demand and need clear instructions plus the Revit Viewer boundary documented, so they know which tests run free locally and which genuinely need a full licence.

**Outcome:** A docs page covering how to run the headless unit suite and the ricaun integration suite locally, the Revit Viewer 2026 constraints, and the unit-vs-integration tiering.

**Estimate:** ~0.5 ideal-dev-day.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Doc explains how to run the headless unit suite and the ricaun integration suite locally
- [x] #2 Doc states the Revit Viewer 2026 constraints (model edits allowed; only save/sync blocked) and what needs a full licence
- [x] #3 Doc explains which tests belong at the unit tier versus the integration tier
- [x] #4 Doc is linked from the repo README or docs index
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
## Approach (approved 2026-06-23) — docs only

Full plan: `C:\Users\<user>\.claude\plans\plan-task-27-please-tender-ritchie.md`.

Much of AC #2 (viewer boundary) and the integration how-to already live in
`docs/conventions/integration-testing.md`. The gaps are a developer-facing entry runbook with the
headless how-to (AC #1) + a tier-decision framework (AC #3), and a README/docs index to link it (AC #4,
none exists today).

### Decisions (user)
- New overview runbook `docs/conventions/testing.md`; keep `integration-testing.md` as the linked in-Revit deep-dive.
- Create a root `README.md` as the AC #4 link target.

### Deliverables
1. **`docs/conventions/testing.md`** (new entry runbook): two-tier table; **when to write which** (rule: names a Revit type → integration, else unit; functional-core seam; cross-link `command-authoring.md` + `.claude/rules/testing.md`); run the headless suite (`pwsh tools/run-tests.ps1`); run the integration suite (`pwsh tools/run-integration-tests.ps1`, the one-time "Always Load" click, link to the deep-dive); Viewer 2026 boundary (edits allowed, only save/sync blocked → read-only; full licence only for save/sync); testing-your-own-module guidance.
2. **`README.md`** (root, new): overview, structure, build & deploy, Testing (links the runbook → satisfies AC #4), Documentation links + design spec. No invented License section (no LICENSE file exists).
3. **Link updates:** `CLAUDE.md` §Testing → point "Full runbook" at `testing.md`; `integration-testing.md` → one-line "part of the testing runbook" top note.

### Open items
- No `LICENSE` exists though the project is described as open-source — README omits a License section; a LICENSE could be a small M-Docs follow-up (decide at finalize, DoD #2).

### Verification
Docs-only: verify all relative markdown links resolve; confirm AC #1–#4; optionally `pwsh tools/run-tests.ps1` to confirm the documented headless command (75/75).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Built the docs. New docs/conventions/testing.md (entry runbook: two-tier table, unit-vs-integration decision framework, run both suites, Viewer 2026 boundary, test-your-own-module guidance). New root README.md (overview/structure/build/testing/docs) linking the runbook — satisfies AC #4. CLAUDE.md §Testing repointed to testing.md; integration-testing.md got a top note marking it the in-Revit deep-dive. All relative links verified to resolve; documented headless command confirmed (pwsh tools/run-tests.ps1 → 75/75). DoD #1: no new gotcha (already in .claude/rules/testing.md). DoD #3 N/A (no HUML). DoD #2 (LICENSE follow-up) + commit/merge pending user.

DoD #2 satisfied: LICENSE follow-up logged as TASK-047 (M-Docs). Marking Done.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## TASK-028 — Module developer test runbook + project README (M04, docs-only)

A developer-facing test runbook plus the repo's first root README.

### What changed
- **`docs/conventions/testing.md`** (new) — the entry-point runbook: the two-tier table; a
  **unit-vs-integration decision framework** (rule: names a Revit type → integration, else unit; split
  Revit-bound code into a Revit-free functional core to unit-test it); how to run the **headless** suite
  and the **integration** suite (incl. the one-time "Always Load" click); the **Revit Viewer 2026
  boundary** (in-memory edits allowed, only save/sync blocked → tests stay read-only; a full licence is
  needed only for save/sync paths); and module-author guidance.
- **`README.md`** (new, root) — project overview, solution structure, build & deploy, a Testing section
  linking the runbook (**satisfies AC #4**), and a Documentation index.
- **Link updates** — `CLAUDE.md` §Testing now points at `testing.md`; `integration-testing.md` gains a
  top note marking it the in-Revit deep-dive.

### Verification
All relative markdown links verified to resolve; the documented `pwsh tools/run-tests.ps1` confirmed
(75/75). ACs #1–#4 met.

### Note
The repo has no `LICENSE` despite being described as open-source — the README omits a License section
rather than invent one. Adding a LICENSE is a possible small follow-up.
<!-- SECTION:FINAL_SUMMARY:END -->
