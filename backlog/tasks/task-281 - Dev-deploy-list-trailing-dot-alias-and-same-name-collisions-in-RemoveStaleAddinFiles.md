---
id: TASK-281
title: >-
  Dev deploy list: trailing-dot alias and same-name collisions in
  RemoveStaleAddinFiles
status: To Do
assignee: []
created_date: '2026-12-10T13:27:28Z'
updated_date: '2026-12-16T03:45:59Z'
labels:
  - bug
  - post-v1
milestone: m-20
dependencies: []
priority: low
type: bug
ordinal: 94400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-117 (Pass 1, out of scope). (1) RemoveStaleAddinFiles' bare-name test ('%(Identity)' == '%(Filename)%(Extension)', Core csproj) may accept a trailing-dot or space alias as TASK-117's Bootstrap filter did (Windows resolves 'RadKit.addin.' to RadKit.addin); unverified, depends on MSBuild's Extension split. (2) The dev deploy may overwrite another add-in's same-named dependency in the shared Addins\{year}, then list it, so a later delete (dev deploy, or since TASK-117 the Bootstrap on a dev-deploy install) removes it. Dev installs only: the bundle's install folder is RAD·kit's alone.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 RemoveStaleAddinFiles never deletes through a trailing-dot, trailing-space or 8.3 alias (tested)
- [ ] #2 A file the dev deploy overwrote that it did not place first is not listed as RAD·kit's, or the hazard is documented in module-csproj/installation docs
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-10T13:33:35Z

---

Triage (TASK-117 wrap-up, Claude): dev installs only (the bundle's folder is RAD·kit's alone, and the Bootstrap now matches real entries), so post-v1 in Mop-up; ordinal in the 1.1 band.

---
<!-- COMMENTS:END -->
