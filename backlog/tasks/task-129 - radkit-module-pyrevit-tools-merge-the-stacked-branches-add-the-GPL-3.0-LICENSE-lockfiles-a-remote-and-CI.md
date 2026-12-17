---
id: TASK-129
title: >-
  radkit-module-pyrevit-tools: merge the stacked branches, add the GPL-3.0
  LICENSE, lockfiles, a remote and CI
status: In Progress
assignee:
  - '@claude'
created_date: '2026-11-08T20:35:00Z'
updated_date: '2026-12-17T19:48:43Z'
labels:
  - dx
  - module-family
  - should-v1
milestone: m-20
dependencies:
  - TASK-035
  - TASK-148
references:
  - ../radkit-module-pyrevit-tools
priority: low
type: chore
ordinal: 34200
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Sibling repo state on 2026-12-06 (read-only check): master is at 0329261. The TASK-121 plumbing (bcfd50d, 8e11925), the M2.5/M2.6 Wipe UX (e9e0124), the min-core-version change (c7d781d) and the TASK-130/140 fixes (b972ecc, 8a832a3, f6ed32f) sit on stacked local branches that were never merged, and there is no remote. README.md:14 links a LICENSE that does not exist, although the Wipe commands are derived from GPL-3.0 pyRevit (README.md:7-11). There is no packages.*.lock.json (RAD·kit uses NuGetLockFilePath = packages.$(RevitYear).lock.json) and no CI. The LICENSE must exist before the repo is published or used as the GitHub-channel test module (V1-16, V1-30).

Should-v1 as the module template's first dogfood (06 CR-06). Its release joins the public test repository if it is ready, but no Must leg waits on it: AlphaModule's per-year zips are the default GitHub-channel module (06 D-15).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 fix/task-130-140-wipe-constraints, which contains chore/task-121-radkit-module-plumbing and feat/module-ux-m2.5-m2.6, is merged to master and the merged branches are deleted.
- [x] #2 LICENSE (full GPL-3.0 text) is present and linked from README.md.
- [ ] #3 Per-year lockfiles are committed, and a locked restore works for every supported Revit year.
- [ ] #4 A remote exists; CI builds the Release configuration of every supported Revit year and runs dotnet format --verify-no-changes on RadKit.Module.PyRevitTools.sln.
- [ ] #5 The sibling repository moves onto the module template (TASK-035) as its first dogfood (05 A-14).
- [x] #6 README.md:14 and :25 are corrected (05 A-14).
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-13 (sibling repo, local only, no remote): AC#1 master fast-forwarded 0329261 -> f6ed32f (the three stacked branches were linear) and the merged branches deleted with -d. AC#2 + AC#6: 06f11d2 adds LICENSE (the full GPL v3 text, from the template's LICENSE.GPL-3.0) and fixes README.md:25 (.NET 8 -> .NET 10 SDK, as global.json pins); README.md:14's LICENSE link now resolves. 06f11d2 is authored with the noreply address; the nine earlier commits carry the owner's real address, so a public remote needs a reseed as radkit-revit had (owner decision, MANUAL-CHECKS).
Dependency found: AC#3 (lockfiles), AC#4 (CI) and AC#5 (onto the template, whose CI restores RadKit.Revit.SDK from nuget.org) need the SDK published: a lockfile made against a locally packed SDK pins a hash nuget.org's package will not have. Added TASK-148 (rc.1 publish) as a dependency. AC#4 also needs the owner's remote decision (private: Actions minutes are billed; public: GPL code plus the history reseed), and the family's 'PyRevit' author segment (namespace PyRevit.Modules.Tools.*, ids pyrevit.tools.*) is a third party's project name: raised with the owner.

Owner answers (MANUAL-CHECKS, 2026-12-13): 1 B, a public repository as the GitHub-channel test module, seeded fresh (the nine existing commits carry the real address); 2 A, rename to the owner's author name with a family naming its origin, e.g. Radberi.Modules.PyRevitPorts.* / radberi.pyrevit-ports.*, tab 'pyRevit Ports', attribution kept in the README. Both happen with AC#5 (template move) after rc.1 publishes the SDK.

2026-12-15, owner's v1 action: the module is to ship in the RAD·kit bundle (TASK-350, decision: bundled under its own GPL v3 licence). Its panel is 'pyRevit for RAD·kit' on the RAD·kit tab, which replaces the 'pyRevit Ports' tab from answer 2. The rename of its namespaces and ids to the owner's author name still stands. TASK-350.06 (bundling) depends on this task.

2026-12-17, owner decision (MANUAL-CHECKS item 2, answer B): move early, locally. TASK-129's template move (.NET 10, the Radberi rename, 2027) goes ahead now against a local SDK pack, 0.9.1-local.1 in %LOCALAPPDATA%\RadKit\local-feed (nothing published), so TASK-350.02 (Pick) and TASK-350.05 (Tab Colouring) can be ported; the version switches to the real rc.1 when it exists. The pyRevit repository is committed locally only, never pushed (owner works locally; Claude publishes).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:54Z

---

P0b backlog rewrite (2026-12 audit): update (merge, LICENSE, lockfiles, remote, CI; template dogfood; 06 AC#5-6), m-7 -> m-20. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-004.

---

created: 2026-12-13T02:49:40Z

---

Paused for TASK-148's SDK publication at rc.1 and the owner's remote decision (MANUAL-CHECKS); resume at AC#5 (template move), then AC#3 lockfiles against the published SDK, then AC#4.

---
<!-- COMMENTS:END -->
