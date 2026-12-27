---
id: TASK-047
title: Add a LICENSE file and reference it from the README
status: Done
assignee: []
created_date: '2026-06-23T21:13:00Z'
updated_date: '2026-12-07T09:13:36Z'
labels: []
milestone: m-7
dependencies: []
references:
  - README.md
  - CLAUDE.md
modified_files:
  - LICENSE
  - README.md
priority: low
ordinal: 49000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** RAD·kit is described as an open-source framework (CLAUDE.md, README), but the repository has **no `LICENSE` file**. Without one, the project is not actually licensed for use/distribution, and the README deliberately omits a License section (surfaced during TASK-028).

**Outcome:** A chosen open-source licence is committed as `LICENSE` at the repo root and referenced from `README.md`.

**Handoff context:** Licence choice is the maintainer's decision (e.g. MIT, Apache-2.0). Once chosen: add the `LICENSE` file, add a short "License" section to `README.md` linking it, and set any per-project SPDX/package metadata if desired. Background: TASK-028.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A LICENSE file with the chosen open-source licence exists at the repository root
- [x] #2 README.md has a License section that names the licence and links the LICENSE file
<!-- AC:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:13:36Z

---

P0b backlog rewrite (2026-12 audit): archived because its milestone, m-7 M-Docs, is retired (02 m-7 verdict and H-11; 06 §2 row 0a and §5). The task is Done; nothing replaces it.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Added an MIT `LICENSE` at the repo root — `Copyright (c) 2026 PrimeBeri` — and a "License" section to `README.md` (after Documentation) naming MIT and linking the file. Licence (MIT) and holder (PrimeBeri) were maintainer decisions. DoD #1 (rules), #2 (deferred debt), #3 (HUML) are all N/A for a docs/licence change.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
