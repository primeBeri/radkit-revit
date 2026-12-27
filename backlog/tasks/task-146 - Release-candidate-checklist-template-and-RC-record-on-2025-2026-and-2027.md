---
id: TASK-146
title: Release-candidate checklist template and RC record on 2025, 2026 and 2027
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:13Z'
updated_date: '2026-12-27T19:12:15Z'
field_updated_at:
  content: '2026-12-27T19:12:15.767Z'
labels:
  - must-v1
milestone: m-18
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: task
ordinal: 21300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-30 needs a written, repeatable RC smoke. Without an early template each task's manual leg is written ad hoc and the RC record discovers problems instead of repeating checks. The template is written in P1, the per-task legs run in rolling smoke windows (1, 2a, 2b, 2c), and the record is completed on each candidate.

- **Tier (after decisions):** must-v1 · V1-30, plus the pending legs of V1-01, V1-02, V1-05, V1-06, V1-07, V1-08, V1-10, V1-11, V1-14, V1-15, V1-17, V1-24, V1-27 and V1-42 · Size L · Phase P1 (AC#1-3, 5-6), P2-P3 (AC#7), P4 (AC#4) · Owner legs: the runs in AC#4
- **Depends on:** none for the template. AC#4 runs after rc.1 and after every other Must task (D-04)
- **Decisions applied:** decision-001 (no 0.9.1 legs; 06's AC#6 replaced); decision-003 (unsigned-prompt step; TASK-114's leg removed); decision-004 (every step on 2025, 2026 and 2027, plus N-58's legs); decision-010 and decision-020 (each year's latest point release on every RC, the floors rotating); decision-012 (GitHub legs on the public test repository); decision-018 (the code tasks' manual legs are smoke-window legs listed here)
- **Source:** 06 §3 N-26 (02 G-09; 04 T-01, UL-01, DS-01, DS-02; 01 P-D11, G-8; TASK-048 AC#4)

Template legs (AC#1), each on 2025, 2026 and 2027:

- install, replace with a newer bundle, and uninstall with no orphaned `.addin` (V1-02); the first start shows Revit's unsigned add-in prompt, and ‘Always Load’ behaves as N-48 documents;
- side by side (V1-03);
- V1-05's manual check (TASK-125 AC#6): a wrong-year and a too-new module go to Error naming both versions; a module built on a newer SDK minor is rejected at load and at stage; a wrong-year update is rejected before any unload;
- a throwing module, a malformed `config.huml` and a corrupt staged update (V1-06);
- the startup notice and the throttle (V1-07);
- update all with two Active updates, an Error and a Disabled module, and a module that needs the staged Core, shown ‘after the Core restart’ and offered again at the next start (V1-08, N-04 AC#5); a staged-for-restart apply that completes at the next start (04 T-01); update one, and Core only (V1-09);
- Core self-update in two legs (V1-10): (a) on a bundle-installed RC, a refused downgrade and a restore after a failed start; (b) rc.1 → rc.2 from a path source and from the public test repository;
- rollback after a deliberately throwing update, and a kill mid-apply for a module and for Core (V1-11);
- a local folder holding every year's zips plus the bundle, which lists only the running year's module and Core, and a sidecar whose `release-notes` appear in the notice (V1-14); UNC under two profiles, including a read-only and an unreachable share (V1-15); the GitHub leg of TASK-123 (V1-16);
- first install from a folder, UNC and GitHub (V1-17);
- rebuild and reload with no unload timeout (V1-24);
- TASK-048's UI items (as steps, not a dependency on TASK-048), the V1-21 timed template run and N-39's 2026 click.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A checklist template lists numbered steps for each of 2025, 2026 and 2027, covering every leg under ‘Template legs’ in the description
- [x] #2 Each step names the expected log line or UI text; a step that relies on a Debug line says `developer-mode: true` is needed, or checks `last-check.stamp` instead
- [x] #3 The `revit-manual-test-checklist` skill links the template, covers 2027, and states its `{year}\Modules` assumption (`SKILL.md:25`)
- [ ] #4 An RC backlog doc records pass or fail per step on 2025, 2026 and 2027, with the Revit build numbers; the RC passes only when every step passes on every year, or when a criterion's downgrade is recorded as an owner decision (runs after rc.1 and every other Must task, D-04)
- [x] #5 The template also lists every per-task manual leg named in 06 §3 and §4, including TASK-125 AC#6, TASK-131 AC#5, TASK-035 AC#2 and AC#4, N-40 AC#4, TASK-110 AC#7, N-27 AC#4, N-28 AC#2 and N-48 AC#6, the rc.N → rc.N+1 self-update over a path source, and N-39 AC#4's agent run with the model ID and prompt copied from the template source, plus every criterion written as a smoke-window leg (decision-018)
- [x] #6 The template covers Revit 2027 with N-58's and N-63's legs (native add-in isolation, the R2027 bundle component, the 2027 in-Revit tier), and runs each year's latest point release on every RC plus one year's stated floor, rotating, so every floor is run at least once before 1.0.0 (decision-020, N-27 AC#4)
- [ ] #7 The per-task legs run in rolling smoke windows as tasks land (window 1 in P1, 2a and 2b in P2, 2c in P3), each recorded in the RC doc with pass or fail per year; a failing leg becomes a draft (‘Found while: smoke window N’, naming the task and the leg), and a release threat goes to the owner at once (decision-018); the RC record then repeats them on the candidate build
- [ ] #8 Each year's latest point release runs on every RC, and each year's stated floor runs at least once before 1.0.0 (decision-020 rotation); a floor that never ran is marked untested in the 1.0.0 release notes (moved from TASK-147 AC#4)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Template slice: AC#1, AC#2, AC#3, AC#5 and AC#6. AC#4 and AC#7 run later, on the candidates and in the windows. Plan of 2026-12-09, owner-delegated overnight run.

1. Write docs/release/rc-checklist.md, the template.
   - How it is used: smoke windows, the RC record, and who runs each step. Claude runs what logs, files, UIA, rvt-mcp or tools/smoke can reach; the owner runs only steps needing eyes or hands, a clean VM or a second profile.
   - The run matrix (decision-020): the latest build of each year plus one floor, rotating, with a rotation table.
   - Preconditions.
   - Numbered RC steps covering every leg in the description's "Template legs", each step with:
     - the exact expected log line or UI text, taken from Core's code; text that a task has not built yet is marked "text set by TASK-x";
     - the developer-mode: true note, or last-check.stamp, where a step relies on a Debug line.
   - The 2027 legs (N-58/N-63, decision-022: no native isolation in 1.0).
   - The per-task smoke-window leg index (AC#5): each task AC mapped to its step and window.
   - A record format.
2. Create a backlog doc for the RC record: a smoke-window section per window, filled for window 1 from this task's notes, and a candidate section to copy per rc.N.
3. Update the revit-manual-test-checklist skill (AC#3): link the template, and state the {year}\Modules assumption (config.huml's default modules-directory). It already covers 2027.
4. Add links: docs/roadmap.md's smoke-window paragraph, and tools/smoke/README.md to the step it scripts.
5. Validation: a script cross-check that every task AC with a manual or smoke-window leg appears in the index; standard verification; commit.
6. Review: inline self-review, since there are three or fewer Standard tasks. Learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Smoke window 1, TASK-126/181 legs (Claude, 2026-12-08, branch feat/task-126-181-private-deps, Debug R25/R26 builds): PASS on Revit 2025 and 2026. PrivateDepFixtureModule deployed with /p:RadKitDeployModule=true to the real %APPDATA%\RadKit\Revit\{year}\Modules; production start-up loaded it Active with Microsoft.IO.RecyclableMemoryStream from the module's shadow copy (log line 'RecyclableMemoryStream from ...\ShadowCopy\{year}\radkit.test.private-dep-fixture-...'); Alpha, Beta and both pyRevit-tools modules Active ('19 steps succeeded'). 2025 also reported GammaModule failed: the gate refusing min-revit-version 2026, as intended. Fixture removed afterwards. Still owed: the 2027 leg after TASK-154/155.

Smoke-window leg from TASK-220 (decision-024, decision-018), 2025 and 2026, Claude-run: a module shipping Microsoft.Extensions.DependencyInjection 11.x plus a helper library built against System.Text.Json 10 loads Active, a command resolves a service, the log shows one Warning per newer platform copy (System.Text.Json 11 etc.) and one copy of each in the module ALC, and a reload collects the old ALC.

Smoke record, TASK-155 (net10 + 2027 axis), 2026-12-08, Claude-run on 2025.5, 2026.5 and 2027.3: production start-up 19 steps on each; private-dependency fixture Active; net8-built modules Active beside the net10 Core on 2025/2026; ApplicationPlugins bundle install loads Bootstrap and Core from Contents\{year} on all three; in-Revit 18/18 on all three. No failing leg.

TASK-156 AC#5 leg run 2026-12-08 on 2025, 2026, 2027: update listed at startup (failed source named), stamp written only when a source answered, second start within 6 h made no source call (stamp unchanged). PASS on all three; details on TASK-156.

Smoke window 1, 2027 legs (TASK-154; Claude-run 2026-12-08 on Revit 2027.3, master 75ed9aa built Debug R27). ALL PASS:
- In-Revit tier: `tools/run-integration-tests.ps1 -Configuration "Debug R27"` 18/18 (incl. PrivateDependencyIntegrationTests, RuntimePlatformIntegrationTests; Harness_LaunchesConfiguredRevitYear) — closes TASK-181 AC#4's 2027 leg.
- TASK-162 legs 1-6: (1) OnRevitStartup throw: RolledBack 1.0.1 → 1.0.0, quarantined, no journal/backup left; (2) OnLoad throw: RolledBack 1.0.4 → 1.0.3 before BuildAll (ribbon built once); (3) good update Applied 1.0.0 → 1.0.3, backup gone; (4) FailFast before confirmation: Revit died leaving journal + backup, next start "Revit stopped before the update was confirmed", 1.0.3 restored; (5) restored version has a panel the failed one lacked: "Part of its ribbon appears only after a Revit restart", panel absent that session, present after restart; (6) "Core startup complete: 19 steps succeeded" on every start.
- TASK-161 legs: Reload Modules with a button removed and one added (Ping hidden, Pong added, both modules Active); Disable hides the panel; a module disabled at start-up gets its panel built on Enable; Disable/Enable round trip; developer-mode reload (DLL rewrite, prompt clicked) clean, twice, including a batched "Reload all" of two modules, with no unload timeout; in-session Update Modules from a real ribbon click (UI Automation, no rvt-mcp) ended Updated 1.0.3 → 1.0.6.
- TASK-145: blank-panel probe in Error naming the field; tab 18 refused at runtime (RvtMcp's and RAD·kit's tabs count towards the 20), tabs 19-25 skipped by the plan with one Error each; other modules Active.
- TASK-158 AC#5: Update Modules against a public GitHub source (developer mode): two clean runs, dialog 0.6-1.1 s after the click, both "releases unchanged (304, served from cache)" Debug lines in the log; no hang. Each check sends two requests (modules, then Core bundles): TASK-167's known item.
- TASK-156: run earlier the same day on 2027 (see its record).
Not run on 2027 by hand: the Output/Log tab-switching part of TASK-158 (visual), and TASK-145's unreachable-directory optional leg. Window 1 has no 2027 leg left owed apart from those.

TASK-165 smoke (2026-12-08, by Claude, no rvt-mcp scripts): new Bootstrap (CoreHandOff) on 2025, 2026, 2027.3 - start from Addins, start from RADkit.bundle, start applying a staged Core (bootstrap.log 'Core update applied (14 file(s))'): Core startup complete on all nine; in-Revit tier 18/18 on all three years.

Template slice (2026-12-09, Claude, owner-delegated). docs/release/rc-checklist.md:
- Who runs each step, the run matrix (decision-020, with the floor rotation rc.1 2025, rc.2 2026, rc.3 2027) and preconditions P-1 to P-6.
- 31 numbered steps, RC-01 to RC-82. Each gives the exact expected text from Core's code; text not built yet is marked "text set by TASK-x".
- The per-task leg index, 44 rows. A script cross-checked it against every task AC naming a manual or smoke-window leg; that caught TASK-114 and TASK-153, now added.

RC record: backlog doc-008, seeded with smoke window 1 from this task's notes and comments. Window 1 is complete for the P1 legs. TASK-110's own legs (clean 2025 install, side by side, 2025 reload) run with TASK-110.

Skill: links the template and doc-008, and states the {year} modules-directory assumption. Roadmap and tools/smoke README link the template.

Decisions (minor calls):
- The template lives in docs/release/, versioned with the code it quotes. The record is a backlog doc (AC#4).
- Every step is run on all three years, as in RC-02's design.
- Owner-only steps are clean VM, second profile, accounts, anonymous browser, look and feel; everything else is Claude's.
- RC-21's optional unreachable-directory leg now expects "6 skipped": TASK-162 added two dependent steps, where the owner's 16-step run saw 4.

Smoke window 1, 2026-12-09 (Claude): TASK-238 / TASK-036 AC#4 leg on Revit 2026 (26.5.0.55). PASS: 66 links leave every module's links live (link pool 73/256). PASS: 260 links log the full-pool warning naming slot-flood-036. 2025 and 2027 not run: the leg checks pool sizing, which is year-independent Core code, and the owner's Revit 2027 is open.

Smoke window 2026-12-09 evening, TASK-164 legs A-D (Core self-update: version guard, backup until the start is confirmed, outcomes shown once). PASS on 2026 (2026.5), 2027 (2027.3) and 2025 (2025.5).

TASK-164 AC#6 is carried by rc-checklist RC-34/35. On the RC installed from the bundle, on every year:
- (a) a downgrade is refused, and a deliberately throwing Core is restored at the next start, with the outcomes shown once;
- (b) rc.1 to rc.2 from a path source and from the GitHub source on the public test repository: About shows the new version, and bootstrap.log records the apply.
Dev-build legs A-D already pass on 2025, 2026 and 2027 (TASK-164 notes).

Next smoke window, TASK-173 leg (b) (Revit-bound catch, text pinned headless): on 2026, put alpha-module-{higher}-revit2026.zip in a path source with NO sidecar, its module.huml GUID changed; Update Modules -> Install. Expect the Output line '... Failed — <source> offers a different module under the id 'alpha-module' (its module.huml declares GUID ...)', a Warning log line naming the source, and AlphaModule still loaded on its old version. Leg (a) (the pre-download drop) ran unattended on 2025/2026/2027 on 2026-12-10: PASS.

TASK-178 (crash-on-load marker), owed in the next smoke window: (c) a real crash: a throwaway module calling Environment.FailFast in OnRevitStartup; start Revit (it crashes), start again: the module is kept out, the Output block names it, nothing crashes; (d) then Reload Modules: the module retries (crashes again, by design) or, with the throw removed, loads and the marker is gone.

Smoke leg from TASK-116 (AC#3, decision-018), every year: a module update from a throttled source (a local path source on an SMB share throttled with e.g. clumsy or a Windows QoS policy, or a GitHub-style source behind a throttling proxy, ~100 KB/s). Update Modules: the 'Downloading updates...' window shows the item, MB and percentage; Revit repaints and answers behind it (drag the window, the view redraws); Cancel ends it within a second or two, the Output block reads 'Not applied - the download was cancelled, so nothing was installed.', and Staging holds no new {guid} folder (only .tmp-*, swept next start). Then, unthrottled, the same update installs. A stall (pull the share mid-download) fails that item after ~30 s with 'the download stalled'.

Correction to TASK-116's leg (its Pass 1 review): after a Cancel the Output line reads 'Not applied - left as it is: the download was cancelled, so nothing was installed.', and Staging gains nothing at all (a cancel can only happen before any staging, so not even a .tmp-* folder). A fast local path source with a large Core bundle should also keep the window repainting and Cancel answering.

Owed from TASK-207/271 (2026-12-10, blocked by Revit's Autodesk sign-in on every year): the in-Revit tier (tools/run-integration-tests.ps1 per year) and the smoke legs 162-2 (default leg file) and 207-1 (-LegFile tools/smoke/legs/task-207.ps1) on 2025/2026/2027. 207-1's note gives the start-up time a failed OnLoad's release takes (review M-3: if over ~0.5 s, pass maxIterations: 1 on the scan path).

TASK-213 leg (each year, Output window open, developer mode / Verbose): from a worker (Task.Run via rvt-mcp in a session where unload is not being measured) emit about 50k Log.Verbose events plus Output WriteLine calls. Encodable: round-trip latency of a Dispatcher.InvokeAsync at Input priority stays under about 50 ms during the flood; afterwards the Log holds the last 500 entries in order. Human: pan, orbit and click the ribbon during the flood; Revit stays responsive. Also: close the Output window, start a worker writing WriteLine in a loop: the window opens once, and reopens if closed mid-run; switching tabs during the flood does not stop capture.

RC-51 (TASK-105 AC#6), 2026-12-11, Release R25/R26/R27 on 2025.5, 2026.5 and 2027.3, Claude via UIA: leg105 11/11 on each year (break Alpha's module.huml, then Reload: Error with Retry; fix and rewrite the DLL, then accept the Developer Reload prompt: Active, Reload, Hello runs). leg105b 14/14 on each year: Beta refused at start-up, fixed and retried, Active and its button runs; Install from file over an unparsable folder asks in front of Module Management, and No leaves nothing staged. Theme switch after the retry (rvt-mcp): all 20 Alpha buttons re-imaged on each year. PASS.

Smoke 2026-12-11, TASK-192 (RC-52, leg192, UIA, developer mode): PASS on 2025.5, 2026.5 and 2027.3 — a panel added to Alpha's module.huml is built on Developer Reload, its button runs, removing it hides it, the other panels stay. Theme switch over rvt-mcp on 2026 re-iconed the new button with the other 20. In-Revit 51/51 per year.

Smoke record 2026-12-12 (TASK-325, worktree on 84fa3f4, Release): leg 312-1 with Beta's Click and Loaded handlers (Refresh clicked by a posted Enter) PASS on 2025, 2026, 2027 (11 checks each). With a {Binding} to a module view model it FAILED on all three (unload timeout; WPF DataBindEngine AccessorTable, heap dump) -> guidance + TASK-327.

TASK-039 leg 039-1 (About and Copy Diagnostics), 2026-12-12, branch feat/task-039-copy-diagnostics: PASS on 2025, 2026 and 2027 (9 checks each; year row PASS). Revit 2026.5 build 26.5.0.55.

2026-12-12 (TASK-293, Release, all on this machine): task-162 legs 162-1 to 162-4 PASS on 2025, 2026 and 2027; 162-5 FAIL on all three when run after 162-4 (a stale crash marker from 162-4, TASK-330), PASS on all three alone with the marker removed. In-Revit integration suite 56/56 on 2026.

RC-81 (TASK-133, Output window recovery) 2026-12-13, Claude, leg 133-1 on master 6e9deec, Release: 2025 PASS, 2026 (2026.5) PASS, 2027 PASS.

2026-12-15: RC-83 (TASK-351 Shift-click, leg 351-1) PASS on 2025 (25.5), 2026 (26.5) and 2027 (27.3), 13 checks each. RC-83 step 5 (a click during Wall, the split drop-down's item) is the owner's, by hand.

2026-12-15: RC-83 step 5 (owner, by hand, 2026): the split drop-down item reports Shift. PASS.

TASK-289 leg (Claude, 2026-12-17, Release builds of the TASK-289 branch), on 2025, 2026 and 2027, each 7/7 PASS: a path entry with no sidecar whose zip is another module (alpha-module 1.3.0 declaring another GUID) is offered, ticked; Update refuses it with the identity-conflict line saying the download is not offered again; Staging\module.refused-entries holds one line (installed GUID, declared GUID, id, version, asset path); the log has the warning and no 'could not record'; nothing is staged. In a second session (the Modules menu can be driven once per session), Update all offers the genuine 1.2.0 and a note names the refused 1.3.0 and the record's %APPDATA% path. Restored after each: the store, the record, the check stamp, the installed module (1.0.0).

Found while: TASK-410 (2026-12-27). RC-52 in docs/release/rc-checklist.md names the scripted leg leg192, which is not in tools/smoke/legs or anywhere else in the repository. Its written steps stand alone, so run it by hand at the RC, or encode it as tools/smoke/legs/task-192.ps1 first.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T23:03:48Z

---

Smoke window 1 leg from TASK-158 (N-03) AC#5, for the template's per-task legs (AC#5). On Revit 2026 (and 2025; 2027 once it builds), developer mode on (Verbose logging):
1. Configure a GitHub releases source (the public test repository once TASK-123 exists) and run Update Modules once so the source caches an ETag.
2. Run Update Modules again so the source answers 304. Expected: the command completes without a hang; the "304" Debug line appears in the Log pane after the command returns.
3. With the Output & Log window open on the Log tab, repeat step 2: the source-check lines appear in order.
4. Regression baseline: run a command that writes output, switch Output/Log tabs several times; capture continues.
Already shown in-host on 2026.5 via rvt-mcp (2026-12-07): a worker logging through RAD·kit's Serilog while the UI thread waits finishes at once on dabd0e8; on dbf22c5 it stayed blocked at the 8 s bound.

---

created: 2026-12-07T23:18:17Z

---

Smoke window 1 leg from TASK-145 (N-24) AC#5, for the template's per-task legs, on 2025, 2026 and 2027:
1. Add a module that declares 25 tabs (one panel each), named so they sort after the other modules' tabs, plus a module with a blank panel name (a copy of BetaModule with a new guid/id works).
2. Start Revit. Expected: the blank-panel module is in Error ("panel 1 in tab '…': 'name' is required"); the 25-tab module builds until Revit's 20-custom-tab limit and logs one Error per refused tab/panel naming the limit; every other module is Active with its ribbon; the Log shows "Core startup complete: 16 steps succeeded".
3. Remove the probe modules.
2026: run in-host via rvt-mcp on 2026-12-07 with the TASK-145 branch build: passed (tab 17 refused at runtime because Enscape and RAD·kit's tabs reached 20; tabs 18-25 refused by the plan; Alpha, Beta, pyRevit Tools Active).

---

created: 2026-12-08T12:10:50Z

---

Smoke window 1 results (owner, 2026-12-08), master after PR #38:

- **TASK-145 AC#5, Revit 2025: PASS.**
  - Blank-panel probe in Error ("panel 1 in tab 'ZZ Probe Blank': 'name' is required").
  - The 25-tab probe was refused from tab 17 by Revit at runtime (InvalidOperationException, logged naming the 20-tab limit); tabs 18-25 skipped by the plan, one Error each.
  - Alpha, Beta and the pyRevit modules Active; "Core startup complete: 16 steps succeeded".
  - GammaModule in Error is expected: a hand-made fixture in 2025\Modules (not in the repo) declaring min-revit-version 2026 and min-core-version 1.0.0. The gate named both versions, and the other modules were unaffected. The checklist wrongly listed it as Active.
  - 2026 passed in-host on 2026-12-07; 2027 owed (no 2027 build yet).
- **TASK-145 optional, unreachable modules-directory (Q:\), 2025: PASS.** EnsureModulesDirectory Failed (DirectoryNotFoundException); ReconcileStagedUpdates, LoadModules and WireDeveloperMode skipped (needs EnsureModulesDirectory), StartDeveloperWatcher skipped (needs WireDeveloperMode); "Core startup complete with problems: 1 step(s) failed, 4 skipped".
- **TASK-145 optional, 25-tab probe with developer-mode: true, 2025: PASS** (covered by the run above).
- **TASK-158 AC#5, Revit 2026 and 2025: PASS**, steps 1-6, with a public github-repo source. No hang; "releases unchanged (304, served from cache)" Debug lines appear after the command returns, in order, with the Log tab open; capture continues across Output/Log tab switches. 2027 owed.
- **TASK-161 legs:** passed on 2025 and 2026 (2026-12-07); 2027 owed.

Still owed in window 1: every 2027 leg, after TASK-154/TASK-155.

---

created: 2026-12-08T13:49:30Z

---

Smoke legs added by TASK-162 (start-up rollback). Run each on 2025 and 2026, and on 2027 once TASK-154/155 land. Use HappyFixture-style test copies or a real module, with Developer mode off.
1. OnRevitStartup throws: stage version N+1 of an installed module whose OnRevitStartup throws (a test build, or the fixture with its "throw-on-startup" file beside the DLL), then restart Revit.
   - N is Active and its buttons run.
   - Output shows the block "Module updates at start-up" with one "Rolled back:" line naming the module, both versions and the reason.
   - Staging\quarantine\ holds N+1, and no *.journal or *.backup-* remains in the staging root.
   - The log may say "stays loaded, unused, until Revit restarts". That is expected: Revit keeps the thrown exception.
2. OnLoad throws: same as leg 1 but the new version throws in OnLoad. Same results, with no ribbon flicker; the ribbon is built once, for N.
3. Good update: stage a working N+1 and restart. The block shows "Applied:", the module is at N+1, and the backup is gone by the end of start-up.
4. Crash before confirmation: stage an N+1 whose OnRevitStartup calls Environment.FailFast. Start Revit (it dies), then start again. N is restored, and the block says "Revit stopped before the update was confirmed".
5. Ribbon after restore: restore a version that has a panel the failed version lacked. Expected: the block says that part of its ribbon appears only after a Revit restart, and it does.
6. The start-up summary log line reads "19 steps succeeded" (it was 16 before TASK-162).
7. Optional, until TASK-172 lands: start two same-year Revits a few seconds apart with an update staged. Record what happens; data loss is the known TASK-172 hazard.

---

created: 2026-12-08T16:25:48Z

---

Smoke window 1, TASK-162 legs (owner, 2026-12-08, master at PR #41 merge, Release R25/R26 builds): ALL PASS on Revit 2025 and 2026. Setup ('Core startup complete: 19 steps succeeded'); leg 1 OnRevitStartup throw rolled back to 1.0.0 and quarantined; leg 2 OnLoad throw rolled back, ribbon built once, buttons run; leg 3 good update Applied and backup gone; leg 4 FailFast before confirmation rolled back at next start ('Revit stopped before the update was confirmed'); leg 5 ribbon-after-restore note shown and panel back after restart. Optional leg 6 (two same-year instances ~2 s apart, both years): one instance applied 1.0.3 -> 1.0.5 ('Applied: ... was applied.'), no journal/backup left, no corruption seen; the race was not hit, so TASK-172 stands. Clean-up leaves an empty quarantine folder and bootstrap.log, as expected (TASK-212 covers pruning). Still owed: the 2027 legs after TASK-154/155.

---

created: 2026-12-09T02:31:11Z

---

Smoke window 1, scripted (TASK-217), 2026-12-09, Claude-run with tools/smoke/Invoke-RadKitSmoke.ps1 (Release, locked builds) on Revit 2025.5, 2026.5 and 2027.3: TASK-162 legs 1-5 PASS on all three years, leg 6 (Core startup complete, every step succeeded) on every start; the year folders unchanged after the run. Also TASK-150 (PR #52) smoke on the same three years: AlphaModule's deferred RevitHost.WhenReady start-up path logs one document-opened line per module; a second module declaring Alpha's panel is skipped with one Warning naming both modules. No failing leg.

---

created: 2026-12-09T02:41:29Z

---

Paused for smoke windows 2a, 2b and 2c (AC#7) and the release candidates (AC#4), at rc-checklist.md's first commit; resume at window 2a by running the steps of the tasks merged since window 1, recording in doc-008.

---

created: 2026-12-09T03:29:03Z

---

AC#8 moved here from TASK-147 (AC#4), which can only be met at the RCs this task records. Claude, 2026-12-09.

---

created: 2026-12-09T03:53:06Z

---

Smoke result for TASK-191 (dev-loop seams), 2026-12-09, Revit 2026.5 (26.5.0.55): the icons.md leg passed (DLL rebuild prompts and reloads; PNG edit refreshes silently; no unload timeout). Claude ran it unattended. To record in doc-008 at smoke window 2a.

---

created: 2026-12-09T13:33:19Z

---

TASK-159 smoke-window legs owed on 2027 (decision-018): RC-31 (docs/release/rc-checklist.md), and the in-place-update ribbon leg (Disable a module that has a ribbon, update it in place, Reload Modules, Enable: new button added, old one gone). Both passed on 2025 and 2026, run by Claude 2026-12-09; not run on 2027 because the owner's Revit 2027 session was open.

---

created: 2026-12-09T14:11:22Z

---

TASK-182 owes on 2027 (owner's Revit 2027 open): AC#4 leg — RadKitPack AlphaModule at a bumped version into a path source, Update Modules installs it, it loads Active at the new version (scratch leg182.ps1 -Year 2027). RC step: publish AlphaModule's RadKitPack zips (CI artifact module-packages) as the default GitHub-channel RC module once the public test repository exists (owner roadmap item #12; TASK-182 AC#7).

---

created: 2026-12-09T15:25:21Z

---

2027 legs owed while the owner's Revit 2027 was open, run by Claude 2026-12-09 on master (Revit 2027.3, 27.3.0.28) after the owner closed it:
- TASK-184 / leg 162-1 (tools/smoke, Invoke-RadKitSmoke -Year 2027 -Leg 162-1): PASS, 7 checks.
- TASK-239 AC#2 (in-Revit suite, Debug R27): 32/32.
- TASK-159 RC-31 update leg (run159): 20/20 PASS.
- TASK-182 AC#4 (packed AlphaModule 1.0.1 installs through a path source): 5/5 PASS (first two runs failed on a harness bug: UIA through Process.MainWindowHandle, see TASK-250).
- TASK-159 in-place-update ribbon leg: the sync is correct (log: added new button 'Pong'; stale Ping gone from the ribbon by UIA), but the leg cannot pass on 2027 until TASK-250 is fixed: Module Management intermittently never opens there (its owner is a transient window). Rerun after TASK-250.

---
<!-- COMMENTS:END -->
