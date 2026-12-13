---
id: DRAFT-1
title: 'Module Store: browse and install from a curated catalogue (post-1.0)'
status: Draft
assignee: []
created_date: '2026-06-15T21:48:00Z'
updated_date: '2026-12-07T09:12:55Z'
labels:
  - framework
  - distribution
  - cli
milestone: m-6
dependencies: []
priority: low
ordinal: 7000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Post-1.0 placeholder. Likely a separate sub-project.

Already delivered: IModuleSource with path (local or UNC) and GitHub sources (TASK-091); the notify, download, stage, swap and reload update pipeline with in-session hot-swap (TASK-092/094/095).

Superseded by 1.0 work: `radkit new` → the module template (TASK-035, V1-21); `radkit deploy` → the SDK MSBuild target RadKitDeployModule; `radkit package` → the packaging target (V1-18); `radkit diagnostics` → Copy Diagnostics (V1-36); enterprise sources and policy → V1-19; first install → install from file (V1-17) and a plain catalogue list (V1-48); HTTP ZIP source → V1-20 (Post-v1 by decision-006; TASK-205).

Not superseded: `radkit validate` (a module.huml check). RADKIT000-003 check only the Revit year and API/SDK references; RADKIT004 (split from TASK-125) covers only min-core-version.

Residual post-1.0 scope: a browsing UI (descriptions, screenshots, categories); a curated remote catalogue index; trust-on-first-use rules for catalogue entries with no GUID; a build-time module.huml check (MSBuild target or CLI verb: assembly name, entry and command types, SemVer version, icon PNGs; returned here from N-43, 06 appendix A8) if load-time messages prove insufficient; seeding default modules for all users (PV-11); a `radkit` CLI only if a concrete need appears that the template and MSBuild targets do not meet.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 After 1.0, decide from V1-48 usage whether a Store UI is wanted, and record the decision.
- [ ] #2 If it is: the catalogue format, the identity and trust rules for first-seen modules, and the UI scope are written as tasks in m-6.
<!-- AC:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:55Z

---

P0b backlog rewrite (2026-12 audit): rescoped to the residual post-1.0 Store scope (H-16). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-006.

---
<!-- COMMENTS:END -->
