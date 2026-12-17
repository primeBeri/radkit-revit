---
id: TASK-129
title: >-
  radkit-module-pyrevit-tools: merge the stacked branches, add the GPL-3.0
  LICENSE, lockfiles, a remote and CI
status: In Progress
assignee:
  - '@claude'
created_date: '2026-11-08T20:35:00Z'
updated_date: '2026-12-17T22:47:45Z'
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
- [x] #4 The sibling repository moves onto the module template (TASK-035) as its first dogfood (05 A-14).
- [x] #5 README.md:14 and :25 are corrected (05 A-14).
- [ ] #6 A remote exists; CI builds the Release configuration of every supported Revit year and runs dotnet format --verify-no-changes on Radberi.Modules.PyRevitPorts.slnx (the template's ci.yml).
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for both Revit years (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
2026-12-17, AC#5 under the owner's answer B (self-approved): 1. repack the SDK from master as 0.9.1-local.2 into the local feed; 2. generate the family skeleton (radkit-family: author Radberi, family PyRevitPorts, sub-module Tools, id radberi.pyrevit-ports.tools, tab RAD·kit, 2025-2027, GPL-3.0, in-Revit tests) and build it untouched for every year; 3. move Wipe and Spy into it on chore/task-129-template-move (stacked on feat/task-350.03-spy-ports), one panel 'pyRevit for RAD·kit' on the RAD·kit tab, the Project module's GUID kept, the Analysis placeholder dropped; 4. validate on 2025/2026/2027 (builds, headless, in-Revit project, smoke incl. TASK-350.03's 2027 List Elements leg), after removing the old deployed pyrevit.tools.* folders; 5. production-readiness review; 6. learning capture; 7. branch stays stacked until Wipe and Spy finish. Local commits only; nuget.config and lockfiles stay local (AC#3, AC#4 wait on rc.1).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-13 (sibling repo, local only, no remote): AC#1 master fast-forwarded 0329261 -> f6ed32f (the three stacked branches were linear) and the merged branches deleted with -d. AC#2 + AC#6: 06f11d2 adds LICENSE (the full GPL v3 text, from the template's LICENSE.GPL-3.0) and fixes README.md:25 (.NET 8 -> .NET 10 SDK, as global.json pins); README.md:14's LICENSE link now resolves. 06f11d2 is authored with the noreply address; the nine earlier commits carry the owner's real address, so a public remote needs a reseed as radkit-revit had (owner decision, MANUAL-CHECKS).
Dependency found: AC#3 (lockfiles), AC#4 (CI) and AC#5 (onto the template, whose CI restores RadKit.Revit.SDK from nuget.org) need the SDK published: a lockfile made against a locally packed SDK pins a hash nuget.org's package will not have. Added TASK-148 (rc.1 publish) as a dependency. AC#4 also needs the owner's remote decision (private: Actions minutes are billed; public: GPL code plus the history reseed), and the family's 'PyRevit' author segment (namespace PyRevit.Modules.Tools.*, ids pyrevit.tools.*) is a third party's project name: raised with the owner.

Owner answers (MANUAL-CHECKS, 2026-12-13): 1 B, a public repository as the GitHub-channel test module, seeded fresh (the nine existing commits carry the real address); 2 A, rename to the owner's author name with a family naming its origin, e.g. Radberi.Modules.PyRevitPorts.* / radberi.pyrevit-ports.*, tab 'pyRevit Ports', attribution kept in the README. Both happen with AC#5 (template move) after rc.1 publishes the SDK.

2026-12-15, owner's v1 action: the module is to ship in the RAD·kit bundle (TASK-350, decision: bundled under its own GPL v3 licence). Its panel is 'pyRevit for RAD·kit' on the RAD·kit tab, which replaces the 'pyRevit Ports' tab from answer 2. The rename of its namespaces and ids to the owner's author name still stands. TASK-350.06 (bundling) depends on this task.

2026-12-17, owner decision (MANUAL-CHECKS item 2, answer B): move early, locally. TASK-129's template move (.NET 10, the Radberi rename, 2027) goes ahead now against a local SDK pack, 0.9.1-local.1 in %LOCALAPPDATA%\RadKit\local-feed (nothing published), so TASK-350.02 (Pick) and TASK-350.05 (Tab Colouring) can be ported; the version switches to the real rc.1 when it exists. The pyRevit repository is committed locally only, never pushed (owner works locally; Claude publishes).

2026-12-17 (Claude), AC#5 under answer B. Paused at Task 4 of the plan; resume from the command leg.
Done:
- Template move committed locally on chore/task-129-template-move (8d7d17c, plus Direction Check fixes 78015a5), stacked on feat/task-350.03-spy-ports, not pushed. One module, Radberi.Modules.PyRevitPorts.Tools (id radberi.pyrevit-ports.tools, Project GUID kept); one panel, 'pyRevit for RAD·kit', on the RAD·kit tab; 23 commands; R25/R26/R27 0 warnings; 122/122 headless each; format clean.
- Direction Check (Sonnet): spec compliant, five MINOR items; four fixed, one (.gitignore) needs nothing.
- Old deployed PyRevit.Modules.Tools.* folders removed on 2025 and 2026; the new module deployed to 2025, 2026 and 2027.
- Smoke start-up leg, all three years (2025.5, 2026.5, 2027.3): Module load complete 5 active, 0 failed; Core startup 21 steps; RAD·kit tab holds Core and 'pyRevit for RAD·kit'; only issues are the known missing icons.
Open:
- Command leg: the ribbon click through UIA ran neither Spy command. The pulldown opens (Toggle on the Spy Button), but its items are Text inside a Custom element with no Invoke pattern, so nothing executes. Find how TASK-350.03's run started List Elements.
- Then: List Elements 'Levels' on all three years (TASK-350.03's 2027 leg); the in-Revit test project on each year; ProductionReadiness Pass 1; learning capture; tick AC#5.

Resume hint: TASK-350.03's run did not click the menu item. run35003.ps1 held Revit (HOLD), rvt-mcp posted the button's command via UIApplication.PostCommand (after a CanPostCommand check on its RevitCommandId), and pick35003.ps1 chose Levels. Use the same for the command leg (rvt-mcp in that session: don't judge unload there).

Resumed and Task 4 done (2026-12-17 evening):
- Command leg on 2025.5, 2026.5 and 2027.3: Find All Loaded Assemblies and List Elements 'Levels' ran through Core's proxy (started via rvt-mcp PostCommand; Levels picked through UIA); Output matches the model's two levels; recorded on TASK-350.03.
- In-Revit test project: failed on all three years with 'A non-collectible assembly may not reference a collectible assembly' while the module was deployed; passed 1/1 on each year with the deployed folder set aside. Filed as TASK-387 (Bug Fixes, should-v1, High); the README documents the workaround (pyRevit commit 7a52f2a).
- Next: Task 5, ProductionReadiness Pass 1.

Task 5 (ProductionReadiness Pass 1): 0 Critical, 1 Important, 5 Minor. Fixed in pyRevit 7b9823d: I1, the README workaround needs -p:RadKitDeployModule=false (a plain build redeploys); M1, the ci.yml pointer; M2, the gap-analysis Shift-click note; M4, a manifest guard on assembly and entry-type (seen red on both). M4 for the template is a RAD·kit draft. M5 (CI wording in AGENTS.md and the README) waits for AC#4. Reload leg not run: every Revit session today ran rvt-mcp scripts (TASK-154), and the entry holds only a logger. It goes with TASK-350.01's in-Revit plan.
At rc.1 (AC#3/AC#4), the switch from the local pack takes four steps, not one:
1. RadKitSdkVersion in Directory.Packages.props.
2. The three 0.9.1-local.2 strings in AGENTS.md (:4, :37, :166; :37 is a dotnet new install that only resolves locally).
3. Remove the packages.*.lock.json line from .git/info/exclude, or git add skips the lockfiles.
4. Delete the local nuget.config.

Template move done (2026-12-17); the plan's Tasks 1-7 are complete. The old AC#5 is now AC#4 and ticked; the CI criterion, restated for the .slnx, is now AC#6.
- Local commits on chore/task-129-template-move in the pyRevit repository: 8d7d17c (the move), 78015a5 (Direction Check), 7a52f2a (README), 7b9823d (ProductionReadiness).
- The branch stays stacked on feat/task-350.03-spy-ports and unmerged. Master moves only when Wipe and Spy are finished (TASK-350.01, TASK-350.03).
- Learning capture: nothing new. The revit-manual-test-checklist skill already records PostCommand for pulldown items, and integration-testing.md's claim about the deployed copy is TASK-387 AC#3.
- Template gaps this first real use found: TASK-387, DRAFT-002.
- Pass 2 skipped: the change is about 75 lines of code; the rest is template files, docs and pure renames.
- Stays In Progress: AC#3 and AC#6 wait on rc.1. The four switch steps are in the note above.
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

created: 2026-12-17T22:47:45Z

---

Paused for rc.1 (TASK-148's SDK publication) at AC#3. AC#4, the template move, is done. Resume with the four switch steps in the notes, then AC#3 (lockfiles) and AC#6 (remote and CI, the owner's remote decision).

---
<!-- COMMENTS:END -->
