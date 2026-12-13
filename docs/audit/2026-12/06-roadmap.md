# 06 — Roadmap to v1.0

Date: 2026-12-06 · Audited commit: 28d7a08 (master) · Status: proposal for the owner. Revised after an adversarial review (two reviewers, 36 challenges; dispositions in the appendix).

**Method.**

- **Inputs.** The criteria, tiers and open decisions come from 00 (V1-01…V1-49, OD-1…OD-11, tagging rules `00:163-175`). Milestone and task verdicts, and their paste-ready text, come from 02. Risk context comes from 03 (CQ-xx) and 04 (R1…R14, UL-/DS-/T-/E-xx), and the template and AGENTS.md material from 05. The headless baseline is `test-results.md`, reproduced verbatim in [03's appendix](03-code-quality.md#appendix---test-resultsmd-verbatim): 490/490 tests per year and 30.4 % line coverage.
- **Consolidation.** A scratch task register deduplicated every proposed task change in 01–05:
  - 61 new tasks (N-01…N-61);
  - updates to 39 open tasks and DRAFT-1, 2 Keeps and 1 removal;
  - 27 conflicts reconciled (CR-01…CR-27; for example CR-01 for the ALC prefix delegation and CR-17 for the template/AGENTS.md cycle).
- **Post-review addition (2026-12-06).** At the owner's request, N-62 (a CI secret and personal-data scan, plus a one-off history scan before going public) was added after the adversarial review and created in the backlog as TASK-143. The counts in the Summary, §4's size note, §7 and §9 include it. It is Size S and off the critical path, so §7.1's chain is unchanged; its one edge is D-23. The challenge-pass statements below (for example "all 37 Must-v1 tasks") describe the review as it ran.

  This document carries the register's task changes forward in full: every N-xx is in §3, and every existing item is in §4 or §5. The register's conflict log is reproduced in the appendix [Register conflict log (CR-01…CR-27)](#appendix---register-conflict-log-cr-01cr-27), because the register itself is a session scratch file. The register numbered these conflicts C-01…C-27; they are renamed CR-xx here so they do not collide with 02's compiler reconciliations (C-01…C-16) or 05's claim checks (C-001…C-137). A C-xx with a document number (for example 02 C-05 or 05 C-137) is that document's own ID.
- **Backlog state re-checked read-only.** On 2026-12-06, `backlog milestone list --show-completed --plain` returned 9 active milestones (m-3, m-4, m-5, m-6, m-7, m-13, m-18, m-19, m-21), with m-20 listed as Completed (10/10). This matches 02.
- **The challenge pass (new in 06):**
  1. A dependency graph was drawn for all 37 Must-v1 tasks. It found four further split dependencies beside CR-17 (D-01…D-04) and one false wait (D-05).
  2. Every Must task that waited on a Should task was checked, because a Should item may slip (`00:169`). Five such edges were softened to "if landed" or "decision, not delivery" (D-06…D-10). The adversarial review softened or removed four more (D-12, D-13, D-15 and D-21).
  3. Each task's legs were divided into "code complete" and "needs a release candidate", which makes the rc.1 gate precise.
  4. Relative sizing (S = 1, M = 2, L = 3 units) gave the longest chain. N-xx sizes come from the register (N-10 raised from M to L by the review); sizes for existing tasks are **06 estimates**, given in §4's Size column.
  5. Every Must criterion was traced again to a task acceptance criterion and an RC leg (§9). The adversarial review found one untraced leg, V1-05's manual check, which is now TASK-125 AC#6.
  6. Owner-only legs were counted.
  7. Milestone homes were checked against 02's verdicts. No home differs from 02 or the register.

  D-xx labels are local to this document. They are not task IDs.
- **The adversarial review (this revision).** Two reviewers raised 36 challenges: A1…A15 on coverage and traceability, B1…B21 on sequencing and the critical path. Each was checked against the deliverables, the backlog and the code. None was rejected outright: 27 were accepted as proposed, 7 with a modification and 2 in part (A15 and B7: one claim of each was not adopted). The changes add D-11…D-22, re-derive the critical path (§7), widen the bug bar and the freeze-gate list, and re-tag N-43 and N-44. The log is the appendix.

**Summary**

- **38 Must-v1 tasks stand between master and 1.0.0.**
  - 11 are existing tasks, all updated; 27 are new (N-xx, including the post-review N-62).
  - A further 44 Should-v1 tasks (16 existing, 28 new) target 1.0 but may slip.
  - 21 open Post-v1 tasks and DRAFT-1 wait for 1.1 or later. The review moved N-44 to Post-v1 and N-43's build-time checks back to DRAFT-1 (appendix A8).
  - Every Must criterion is covered (§9), and V1-28 is already Met.
- **The plan runs in five phases:** P0 decide and apply, P1 foundations, P2 build, P3 freeze and document, P4 release candidates.
  - P0a (the decisions, fixtures and tasks that gate P1) is on the path. P0b (the remaining backlog edits) runs beside P1.
  - P1 puts the seams first, as 03 recommends (`03:74-78`).
  - At least two release candidates are needed, because V1-10's acceptance test includes an rc.N → rc.N+1 self-update (`00:84`).
- **The critical path runs through the update loop (m-4), not the author onramp.** The review corrected the draft's slack arithmetic (appendix B1).
  - With four m-4 streams that own separate files, the chain is P0a → N-06 → N-07 → N-04 → N-05 → smoke window 2c → rc.1 → the RC record → rc.2 → 1.0.0, about 21 relative units.
  - The author onramp (N-25 with TASK-126 → N-37 → TASK-035 → N-39 AC#2 → the freeze gate) ends at about [10], with about 4 units of slack before rc.1.
  - With three m-4 streams, the path grows by one unit (§7.2).
- **The updater milestone (m-4) carries the volume:** 16 of the 38 Must tasks and 37 of the 81 Must units (about 46 %). Four parallel agent streams with assigned file ownership are a P1 staffing requirement (§7.2).
- **Two owner-only items can overtake the engineering path:**
  - a publicly trusted signing certificate (OD-2; external identity validation);
  - public hosting (OD-1, with OD-8's tag rename first).

  Start both in P0. If the certificate is late, the OD-2 fallback is decided at the rc.1 gate.
- **The 0.9.1 starting point must be preserved in P0.** There is no 0.9.x tag or release (`00:33`), and the 0.9.1 bundle exists only as a CI artefact that expires on 2027-02-06. The first P1 build overwrites the dev machine's 0.9.1 install and migrates its legacy state. Yet the V1-02, V1-10, V1-27 and V1-43 legs start from it (§7.3 #4).
- **The milestones follow 02's verdicts.**
  - m-4, m-13 and m-18 are updated; m-18 closes last, with the 1.0.0 tag. m-4 and m-13 also close in P4, once the RC record checks their RC-time legs.
  - RV1-I and "1.1 — Revit 2027" are new. m-3 is repurposed under OD-10.
  - m-7 is retired, and m-15 and m-16 stay archived. m-20 is reactivated as a rolling milestone.
  - m-19 and m-21 are unchanged, and m-5 and m-6 stay Post-v1.
- **The challenge pass changed the register in three ways:**
  - five dependency fixes: four further split dependencies (D-01…D-04) and one false wait removed (D-05);
  - five Must-on-Should edges softened (D-06…D-10);
  - the GitHub-channel RC legs re-routed through a public test repository, because the GitHub source skips prereleases (`GitHubReleasesSource.cs:18,158,198`).

  The adversarial review added D-11…D-22. Among them: the rc.1 hosting check split from N-28; N-34's visibility decision moved after N-40's spike; a seam-first rule for the startup code; shared-code ordering inside m-4; a node for the last smoke window; and a freeze-gate list widened to every frozen or non-updatable surface. It also gave N-10 three ACs for a 1.0 Core hosted by the 0.9.1 bootstrap.
- **The owner's Revit time is the scarcest resource.**
  - 20 of the 27 new Must tasks have legs that only the owner can run. 15 of them need both Revit years or a clean VM. N-03 and N-39 need Revit 2026 only, and N-28, N-34 and N-62 need owner actions, not Revit.
  - TASK-035, TASK-110, TASK-111, TASK-114, TASK-123, TASK-125 (AC#6), TASK-126 and TASK-131 also have Revit or clean-VM legs, and TASK-128's dispatches are the owner's.
  - Write N-26's checklist template in P1, and run the legs in rolling smoke windows as tasks land. Only the last window (2c) sits on the path, and the RC record then repeats checks instead of discovering problems.

## 1. Decisions that gate the plan

**Phases used in this document** (relative, with no calendar dates):

| Phase | Name | Ends when |
|---|---|---|
| P0 | Decide and apply | **P0a** (on the path, S): the decisions that gate P1 are made (OD-1…OD-11 or 00's defaults, the template form, N-25, N-34 AC#1-2, TASK-111's warn-or-rewrite). The 0.9.1 fixtures are preserved (§7.3 #4). The P1 tasks exist with their ACs. The long-lead owner items (signing identity validation, public-hosting preparation) have started. **P0b** (off the path, M, beside P1): the rest of 02 and this plan is applied through the CLI |
| P1 | Foundations | These are Done: the seams (N-06, N-03, N-10, N-24's `CoreStartup`, N-01), N-34's decisions, the legacy-state fix (TASK-111), the ALC and private-dependency fix (N-25 with TASK-126), N-40's spike and the RC checklist template (N-26 AC#1-3). Smoke window 1 has run, and the provisional land-or-defer calls are made (below) |
| P2 | Build | Every Must code task is Done with its headless tests. Rolling smoke windows 2a and 2b have run, on both years, the manual legs of the tasks landed by then. The clean VM and the public test repository are ready |
| P3 | Freeze and document | Smoke window 2c has run the remaining legs. The freeze gate is passed (TASK-131 baseline committed; every item on the freeze-gate list landed or deferred). The documents are drafted. Signing and public hosting are ready |
| P4 | Release candidates | rc.1…rc.N are recorded in N-26, and 1.0.0 is tagged |

| OD | Decision (00) | Blocks | Recommended default (00) | Decide by (latest) | If it slips |
|---|---|---|---|---|---|
| OD-1 | Make the repo public, and when | N-28 (Must); TASK-128 AC#4 and AC#7; TASK-123 only for a leg run on the main repository (D-15); N-20, and N-31's web presence (Should). The SignPath route of OD-2 needs a public repo (02 TASK-114 text, `02:358`). Under (c), `Directory.Build.props:67-68` changes before the rc.1 dispatch (N-28 AC#1) | (a) public at the release candidate | **Decision in P0.** Start the repository review in P1 (§7.3 #8). Execute it before the rc.1 dispatch (end of P3), or in P1 if OD-2 picks SignPath | rc.1 cannot publish, and V1-16 and V1-34 cannot be Met |
| OD-2 | Public signing route | TASK-114 (Must); TASK-128 AC#4; N-48's upgrade and unsigned-caveat text; N-61 (Post-v1) | Azure Trusted Signing if identity validation is available, else Certum. Set an RC deadline now | **P0.** Start identity validation immediately: its external lead time is the least controllable item in the plan. Certificate deadline: the rc.1 gate. The fallback (wait, or ship unsigned with the "Always Load" step) is then recorded in `docs/decisions/` | V1-04 stays unmet. Only a recorded owner decision can downgrade a Must (`00:167-168`) |
| OD-3 | Revit 2027 in 1.0? | TASK-109's scope (Should, V1-42); N-58; creating "1.1 — Revit 2027" | (a) 1.0 = 2025 and 2026; 2027 in 1.1 | **P0.** TASK-109 AC#1-3 are recorded before TASK-131's baseline (AC#4; V1-42), so the freeze gate in P3 at the latest. Any surface change that AC#2 requires before 1.0.0 is a freeze-gate item | (b) or (c) would add a TFM axis and an ALC reassessment to the critical path |
| OD-4 | Scope of first install | N-13 (Must); N-18 and N-23's shared identity rule (Should); TASK-085's first-install guide; N-26's V1-17 legs | (b): Install from file is Must; the catalogue list is Should | **P0**, and before N-13 starts in P2 at the latest | N-13 cannot start. Choosing (a) moves N-18 to Must |
| OD-5 | Generic HTTPS URL source (V1-20) | N-60 only | Post-v1 | Confirm in P0. Latest: the freeze gate, because a Must or Should promotion would put a new source type into the config schema frozen by TASK-131 AC#3 | No effect while it stays Post-v1 |
| OD-6 | Organisation-wide sources and policy | N-19 (Should); N-48 AC#4's all-user wording | (a) a read-only `%PROGRAMDATA%` overlay | **P1**, before N-19 starts. Latest: before N-48 is drafted in P3 | N-48 marks all-user use unsupported for 1.0. V1-19 (Should) slips |
| OD-7 | `Huml.Net 0.2.0-rc.1` in a stable 1.0 | N-33 (Should) | Ship the pinned rc with a recorded waiver if no stable release exists by the RC. Freeze parse results with the golden corpus | **Upgrade or waive: the freeze gate**, so that an upgrade lands before TASK-131 AC#3's corpus is final and before smoke window 2c. **The waiver record: the rc.1 gate (P4 entry)**; it needs TASK-131 AC#3 green | An upgrade after the corpus freeze changes the bundle payload and forces a new RC (§8.3). V1-32 (Should) fails; no Must is affected |
| OD-8 | Legacy tags `v1.0` and `v2.0` | TASK-128 AC#6; going public under OD-1 (a) | Rename to `planning/v1.0` and `planning/v2.0` | **Decision in P0.** Execute before the repo goes public and before the first product tag (rc.1) | The first product tag would collide with planning tags |
| OD-9 | Minimum point release and the .NET 8 stance | N-27 (Must), and through it TASK-128; N-26's test matrix (floor plus latest); README and release notes; N-48 | Raise the floor to .5 | **P0a**, because it shapes N-26's template and N-27 AC#2. Latest: rc.1 | V1-01 cannot be stated or tested |
| OD-10 | RV1-H (m-3) | m-3's rename and description; the TASK-6 split; the TASK-039 merge; the homes of TASK-100 and N-51 | Split: diagnostics Should-v1, hooks Post-v1 | **P0**, because the triage cannot be applied without it | If declined, m-3 stays as it is, TASK-100 goes to m-19 and N-51 to m-20 |
| OD-11 | Release-candidate channel | TASK-128 AC#4 (prerelease); N-09 AC#6's GitHub leg; TASK-123's RC run; N-26's matrix | RCs as GitHub prereleases plus a path source | **P0a**, before N-09 starts (the graph makes N-09 depend on it, and N-09 AC#6's GitHub leg follows it) and before TASK-128 is built. N-09's prerelease-ordering tests (§8.1) are plain SemVer and do not depend on the choice | Under the default, the GitHub legs need a non-prerelease release in a public test repository (§8.1) |

**Task-level owner decisions that also gate work.** These are not OD-x, but each one holds a Must or freeze item:

| Decision | Where it lives | Decide by | Default or recommendation |
|---|---|---|---|
| Warn about, or rewrite, a legacy year-literal `modules-directory` | TASK-111 AC#1 (register CR-04) | P0a | 02 recommends warning; 03 (CQ-10) and 04 (T-02) recommend rewriting. Either passes V1-03 and V1-43. A rewrite brings a cross-year lock and an atomic write into TASK-111 as Must work: `config.huml` is shared by both years (`02:756`), and N-16's mutex is per year (TASK-111 AC#1, `02:759`; appendix A6) |
| Accept the ALC delegation change, or record the limitation | N-25 AC#5 (CR-01) | P0a, before N-25, N-37 and TASK-035 | Accept. Declining forces V1-18's acceptance module onto a dependency outside the `System.*` and `Microsoft.*` prefixes |
| `OnRevitStartup(object)` and cross-module panels | N-34 AC#1-2 | P0a | 03's options: keep `object` and add a helper; forbid panel sharing |
| `IRadKitCommandInitializer` visibility | N-34 AC#3 | After N-40's spike (AC#1), before N-40 AC#2 (D-14) | Keep it public if the harness needs it: it is the only public hook that a module repository's test can drive without `InternalsVisibleTo` |
| Template form | TASK-035 AC#1 (05 A-01) | P0a. 05 A-01 has no dependency, and N-37 AC#1 and N-39 AC#1 need the answer in P1 (appendix B16) | A `dotnet new` package, `RadKit.Revit.Templates` (05 summary). If it is a package, reserve its ID |
| The GitHub-channel RC module | CR-06; D-15 | P1–P2, before the test repository is seeded | AlphaModule's per-year zips packed by N-37, so no Must leg waits on a Should task. TASK-129's release joins the test repository if it is ready; TASK-129 stays Should as the template's first dogfood (05 A-14) |
| Land or defer each item that changes a frozen or non-updatable surface (the **freeze-gate list**) | TASK-131 AC#4 (`00:169-171`); appendix A5, B10, B13 | **Provisional: end of P1**, so the template, its AGENTS.md and TASK-085 build against the decided surface (D-22). **Confirmed: the freeze gate** | Land the items that are ready; the rest wait for 1.1, not 1.0.x (§10). The list:<br>- SDK and SDK.Testing surface: TASK-086, TASK-087, N-35, N-36, and TASK-045's CQ-26 fixes to the fakes;<br>- the `config.huml` schema: TASK-117's `store-url` removal, N-19's machine file and `updates:` key, N-20's generated default;<br>- the asset surface: N-14 AC#2's `RADkit.bundle-{version}.huml` sidecar;<br>- the MSBuild surface: TASK-112 AC#4, N-42's RADKIT004;<br>- the Bootstrap: TASK-117's owned-file apply, N-16 AC#3, N-55. These reach installs only through a bundle reinstall (§10);<br>- from TASK-109 (2026-12-08; decision-022, decision-023): the `net10.0-windows` target framework for the SDK, SDK.Testing and the template on every year (TASK-155, TASK-035); the Bootstrap's own target framework (`net8.0-windows` on 2025 and 2026, with a floor message) and its loading Core into its own load context with a scoped sibling resolver (TASK-155, TASK-165), on condition that TASK-117's owned-file apply keeps `RadKit.addin` updatable, so that a later Core update can switch 2027's isolation on; 2027's additive SDK package, `R27` configurations, `revit2027` asset names and `R2027` bundle component (TASK-155, TASK-182). AC#2 requires no frozen-surface change |
| `IOutputChannel` semantics; manifest schema types public and mutable | N-36 AC#1, AC#3 | Freeze gate | Decide, or defer N-36 to 1.1 |
| Widen V1-25 to the build-time manifest checks | 00 V1-25 (`00:99`); appendix A8 | Freeze gate (the checks add RADKIT codes) | Do not widen (05's claim check C-137). If the owner widens it, the SemVer and missing-icon warnings return from DRAFT-1 as Should (03 tags them Should-v1, CQ-25 and CQ-49) |
| Default Core source | N-20 AC#1 | P3, after OD-1 | A default `github-repo` source pointing at the official release repository |
| Promote the RC to 1.0.0 | §8.4 | P4 | — |

## 2. Reordered milestones

**Order.** The order is the one in which each milestone's work starts. The Goal column states when each milestone closes.

**Closing versus Met.** A Must milestone closes when its tasks are Done. Its criteria become **Met** only when m-18's RC record holds acceptance on both years (`00:165-168`). Every task stays in a milestone, and the rolling milestones (Bug Fixes m-19, Mop-up m-20, Ideas m-21) are kept.

| # | Milestone | Goal | Exit criteria (V1-xx) | Contents | Tag |
|---|---|---|---|---|---|
| 0a | m-7 M-Docs — Documentation & Rules Maintenance → **retired** (02: Remove) | P0. Re-home its 12 open tasks (below), archive its five Done tasks (TASK-047, 049, 052, 053, 061), then `backlog milestone archive m-7` (02:1147) | none | Re-homed: TASK-044 → m-21; TASK-045 → m-13; TASK-048 → m-20; TASK-056 → m-21; TASK-108 → RV1-I; TASK-111 → m-18; TASK-112 → m-13; TASK-113 → m-21; TASK-115 → m-20; TASK-116 → m-4; TASK-117 → m-4; TASK-129 → m-20 | — |
| 0b | m-15 RV1-B (archived) → **stays archived** | P0. Move the orphan task | none | TASK-036 → m-20 | — |
| 0c | m-16 RV1-C (archived) → **stays archived** | P0. Move the orphan task | none | TASK-105 → m-13 | — |
| 1 | m-18, renamed **RV1-E — Release Engineering and 1.0 Release** | Opens in P0/P1 with the items that gate others: N-34, TASK-111, N-29, N-24, N-26's template, N-27, and the long-lead owner work in TASK-114 and N-28. Closes **last**, in P4, with the 1.0.0 tag | Must: V1-01, V1-02, V1-03, V1-04, V1-06 (with m-4), V1-24 (with m-13), V1-27, V1-29, V1-30, V1-31, V1-33, V1-34, V1-43. V1-28 stays Met. Should: V1-26, V1-32, V1-42 | **Must:** TASK-110, TASK-111, TASK-114, TASK-128, TASK-131, N-24, N-26, N-27, N-28, N-29, N-34, N-62 (TASK-143, post-review). **Should:** TASK-109, N-31, N-32, N-33 | Must-v1 |
| 2 | m-4, renamed **RV1-F — Updater v1 (load and update loop)** | P1–P2, in four sub-streams with file ownership (§7.2). It holds the critical path. Seams first (N-06, N-03, N-10, N-01, with N-24's `CoreStartup` beside them). Then: update all and update one; rollback on both paths; the bounded check; safe Core self-update; install from file; GitHub hardening. Code complete by the rc.1 gate. Closes in P4, when the RC record checks its RC-time legs (TASK-123's final run, N-09 AC#6) | Must (code and headless legs; the manual legs become Met in the RC record): V1-05, V1-06 (with m-18), V1-07, V1-08, V1-09, V1-10, V1-11, V1-13, V1-14, V1-15, V1-16, V1-17, V1-44. Should: V1-12, V1-19, V1-45, V1-46, V1-47, V1-48 | **Must:** N-01, N-02, N-03, N-04, N-05, N-06, N-07, N-08, N-09, N-10, N-11, N-12, N-13, N-38, TASK-123, TASK-125. **Should:** N-14, N-15, N-16, N-17, N-18, N-19, N-20, N-21, N-22, N-23, N-55, TASK-116, TASK-117, TASK-142 | Must-v1 |
| 3 | m-13 **RV1-G — Author Onramp** (title kept, description updated) | P1–P3, with about 4 units of slack (§7.2). The ALC and private-dependency fix and packaging first, then the harness, the template and the module AGENTS.md, then the author documents. Closes in P4, once the RC record holds TASK-035 AC#2 and N-39 AC#4 and TASK-085 is final | Must: V1-18, V1-21, V1-22, V1-40 (V1-24 with m-18). Should: V1-23, V1-25, V1-49 | **Must:** TASK-035, TASK-085, TASK-126, N-25, N-37, N-39, N-40. **Should:** TASK-045, TASK-086, TASK-087, TASK-105, TASK-112, N-35, N-36, N-41, N-42, N-43, N-45, N-46, N-47, N-53 (N-44 moved to m-21, appendix A8) | Must-v1 |
| 4 | **NEW: RV1-I — 1.0 Documentation & Legal** (02: Create) | P1 (N-30, TASK-042), then P3 (N-48, N-49, N-50, TASK-108). Closes at the promoted RC, after N-48's clean-VM read-through. Create it in P0, before re-homing, so 02's interim homes (TASK-042 in m-18, TASK-108 in m-20) are not needed | Must: V1-37, V1-38, V1-39. Should: V1-35, V1-41 | **Must:** TASK-042, N-30, N-48. **Should:** TASK-108, N-49, N-50 | Must-v1 |
| 5 | m-3, renamed **RV1-H — Diagnostics and Supportability** (only if OD-10 is accepted) | P2–P3. Copy Diagnostics, the correct log file and the logging seams. Closes before rc.1, or the items slip as Should | Should: V1-36 | **Should:** TASK-039, TASK-100, N-51. If OD-10 is declined, m-3 stays as it is (TASK-6, TASK-039), TASK-100 goes to m-19 and N-51 to m-20 | Should-v1 |
| 6 | m-19 **Bug Fixes** (rolling; Keep) | Ongoing. Holds the Should-tier bugs. An RC-found bug that blocks the release goes to m-18, because thread milestones come first (02 m-19 row); otherwise it comes here. Archive TASK-140 (Done) at the next tidy | V1-31's bar applies to all its contents | **Should:** TASK-097, TASK-133, N-54 (plus TASK-100 if OD-10 is declined) | Rolling (Should-v1) |
| 7 | m-20 **Mop-up** (rolling; Keep; **reactivated**) | Ongoing. The CLI reports it as Completed (10/10). The owner rewords `skill/SKILL.md:96` so the 100 % archive rule exempts rolling milestones (02 H-12) | none of its own (TASK-036 supports V1-06; TASK-129 dogfoods the template, D-15) | **Should:** TASK-036, TASK-129, N-52 (plus N-51 if OD-10 is declined). **Post:** TASK-048, TASK-115 (unless N-05 AC#7 absorbs it) | Rolling (Should/Post) |
| 8 | m-21 **Ideas** (rolling; Keep) | Parking for unplanned Post-v1 work. Nothing Must or Should stays here | none | **Post:** TASK-6, TASK-044, TASK-054, TASK-055, TASK-056, TASK-107, TASK-113, TASK-132, TASK-141, N-44, N-59 | Post-v1 |
| 9 | **NEW: 1.1 — Revit 2027** (02: Create, Post-v1) | After 1.0.0. The skill asks a thread milestone to hold more than one task (02 row, `skill/SKILL.md:78-80`). So when 1.1 is planned, split N-58 (isolation, build axis, bundle), or park N-58 in Ideas until then | 1.1 only (V1-42 related) | **Post:** N-58 | Post-v1 |
| 10 | m-5 **Post-V1 — Search & Settings** (description updated) | After 1.0.0 | none | **Post:** TASK-8, TASK-059, TASK-096, N-56 | Post-v1 |
| 11 | m-6, renamed **Post-V1 — Module Store, Catalogue & CLI** | After 1.0.0 | Post-v1: V1-20 (via N-60; OD-5) | **Post:** DRAFT-1, N-57, N-60, N-61 | Post-v1 |

**Applying the milestone changes** (CLI routes from 02's "How to apply"):

- **Titles** use `backlog milestone rename`.
- **Descriptions** need the owner's explicit approval for a manual edit, because no CLI verb edits a milestone description (02 H-13). The paste-ready texts are in 02's "Proposed milestone text": m-4 (`02:143`), m-18 (`02:157`), m-13 (`02:171`), m-3 (`02:184`), m-5 (`02:194`), m-6 (`02:208`), RV1-I (`02:224`) and 1.1 (`02:233`).
- **The two new milestones** use `backlog milestone add "<name>" -d "<description>"`.
- **m-7** has its tasks re-homed with `backlog task edit` and is then archived. `milestone remove --task-handling reassign` cannot be used, because the tasks go to different milestones.
- **Erratum to 02's paste-ready texts** (appendix A11):
  - RV1-I closes when V1-37, V1-38 and V1-39 are Met and V1-35 and V1-41 are Met or have slipped under §10 (`00:169`). 02's text (`02:230`) waits for all five.
  - 02's m-6 text (`02:216`) stands as written, because N-43's build-time checks return to DRAFT-1 (appendix A8).
  - m-4's exit list here adds V1-06 (with m-18) and V1-14. 02's m-4 text already covers both (`02:149`).

## 3. New tasks

Notation:

- **Size:** S, M or L, relative, from the register.
- **Phase:** when the task's work starts or lands, per §1.
- **Owner-only:** "yes" means only the owner can do it. "Partly (AC#n)" means the agent builds the task and the owner runs the named leg in Revit, on a clean VM or in an external account. "Both years" means Revit 2025.5 and 2026.5, or the OD-9 floor where it differs.
- **Bug tasks** are typed `bug` with a tier (N-29 AC#3). "(bug)" in a tag line means the task fixes incorrect shipped behaviour, so it counts toward V1-31's bar (`00:105`). "(bug if reproduced)" applies once the task's reproduction step confirms the defect (appendix A2).
- **Manual legs.** Every manual leg is also a step in the RC checklist (N-26).

Within each milestone, Must tasks come first, then Should, and each group is in ID order.

### m-18 — RV1-E Release Engineering and 1.0 Release

#### N-24 — Start-up fault isolation: one bad ribbon declaration or path never aborts later modules or Core steps
Must-v1 (bug) · V1-06 · Size M · Phase P1, first in its stream · Owner-only: partly (AC#5) · Depends on: none. AC#3's `CoreStartup` precedes the other `App.OnStartup` edits (N-01's App half, N-07 AC#2, N-09 AC#4, TASK-111, N-16 AC#1), and AC#2 precedes N-34 AC#2 (D-16) · Source: 03 CQ-02
1. `ModuleManifest` validation rejects a blank `tab:` or panel name, with a message (headless).
2. `BuildAll` catches failures per tab and per panel and names the Revit limit (20 custom tabs, 100 panels), so later panels and Core steps still run. The per-panel decisions move into a Revit-free panel plan beside `PanelOrdering` (`Ribbon/PanelOrdering.cs`, already headless-tested), which is where N-34 AC#2's check lands (D-16).
3. Each `App.OnStartup` step is isolated, including creating `modules-directory` (`App.cs:144`) and the Core tab (`:368-382`). The steps move into a headless `CoreStartup` that returns a `StartupReport`, with one test per failing step.
4. The doc at `RibbonConfig.cs:14-15` ("an empty tab just produces an unlabelled tab") is corrected.
5. Manual, both years: a module that declares a 21st tab or a blank panel fails alone, and the other modules go Active.

#### N-26 — Release-candidate checklist template and RC record on both years
Must-v1 · V1-30 (plus the pending legs of V1-02, V1-05, V1-06, V1-07, V1-08, V1-10, V1-11, V1-14, V1-15, V1-17, V1-24, V1-27, V1-43) · Size L · Phase P1 (AC#1-3, 5-6), P2–P3 (AC#7), P4 (AC#4) · Owner-only: partly (the runs in AC#4) · Depends on: AC#1-3 and 5 on none; AC#6 on the 0.9.1 fixtures (§7.3 #4); AC#4 on rc.1 and every other Must task (D-04) · Source: 02 G-09; 04 T-01, UL-01, DS-01, DS-02; 01 P-D11, 01 G-8; TASK-048 AC#4
1. A checklist template lists numbered steps per year for:
   - install, upgrade from 0.9.1 by bundle reinstall, and uninstall with no orphaned `.addin` (V1-02);
   - side by side (V1-03);
   - V1-05's manual check (TASK-125 AC#6): a wrong-year and a too-new module go to Error naming both versions; a module built on a newer SDK minor is rejected at load and at stage; a wrong-year update is rejected before any unload;
   - a throwing module, a malformed `config.huml` and a corrupt staged update (V1-06);
   - the startup notice and the throttle (V1-07);
   - update all with two Active updates, an Error and a Disabled module, and a module that needs the staged Core, which is shown "after the Core restart" and offered again at the next start (V1-08, N-04 AC#5); a staged-for-restart apply that completes at the next start (04 T-01); update one, and Core only (V1-09);
   - Core self-update in three legs (V1-10, §8.2): (a) 0.9.1 → RC over a path source and a GitHub source, with a `bootstrap.log` check; (b) on a bundle-installed RC, a refused downgrade and a restore after a failed start; (c) rc.1 → rc.2, including on an install that reached rc.1 by self-update;
   - rollback after a deliberately throwing update, and a kill mid-apply for a module and for Core (V1-11);
   - a local folder holding both years' zips plus the bundle, which lists only the running year's module and Core, and a sidecar whose `release-notes` appear in the notice (V1-14; 04 T-01); UNC under two profiles, including a read-only and an unreachable share (V1-15); the GitHub leg of TASK-123 (V1-16);
   - first install from a folder, UNC and GitHub (V1-17);
   - rebuild and reload with no unload timeout (V1-24);
   - TASK-048's UI items (checklist steps only, not a dependency on TASK-048), the V1-21 timed template run and N-39's 2026 click.
2. Each step names the expected log line or UI text. A step that relies on a Debug line says `developer-mode: true` is needed, or checks `last-check.stamp` instead.
3. The `revit-manual-test-checklist` skill links the template and states its `{year}\Modules` assumption (`SKILL.md:25`).
4. An RC backlog doc records pass or fail per step on both years, with the Revit build numbers. The RC passes only when every step passes on both years, or when a criterion's downgrade is recorded in `docs/decisions/` (`00:165-168`; §8.4).
5. (06 addition) The template also lists every per-task manual leg named in §3 and §4, which includes:
   - TASK-114 AC#1, TASK-125 AC#6, TASK-131 AC#5, TASK-035 AC#2 and AC#4, N-40 AC#4, TASK-110 AC#7, N-27 AC#4, N-28 AC#2 and N-48 AC#6;
   - the rc.N → rc.N+1 self-update over a path source (`00:84`);
   - N-39 AC#4's agent run, with the model ID and prompt copied from the template repository.
6. (06 addition) The template names the 0.9.1 fixtures preserved in P0a (§7.3 #4): the backed-up `%APPDATA%\RadKit\Revit` and `Addins\{year}` folders, the archived 0.9.1 bundle and its Bootstrap, and AlphaModule's zips built against SDK 0.9.1. They are restored before the V1-02, V1-10 (a), V1-27 and V1-43 legs. V1-43's no-publisher-prompt check runs on a clean VM seeded with the 0.9.1 bundle and the legacy config.
7. (06 addition) The per-task legs run in rolling smoke windows as tasks land (window 1 in P1, 2a and 2b in P2, 2c in P3; §7.3), each recorded in the RC doc. The RC record then repeats them on the candidate build.

#### N-27 — State and test the minimum point release per year; validate the RevitAPI reference of every shipped DLL
Must-v1 · V1-01 · Size S · Phase P1 · Owner-only: partly (AC#1 is an owner decision; the owner runs AC#4 inside N-26) · Depends on: OD-9 · Source: 02 G-11; 04 E-04 #3; 00 OD-9; 01 P-B10
1. OD-9 is decided and recorded in `docs/decisions/`: the floor is the highest RevitAPI AssemblyRef shipped, or .5.
2. `pack-bundle.ps1` checks the RevitAPI reference of every shipped DLL, not only Core's (`:89-107`), and fails above the stated floor.
3. The README and the release notes name the floor per year and say that pre-.5 builds run on out-of-support .NET 8 (`README.md:5-7`).
4. N-26 covers the stated floor and the latest point release of each year, or the release notes mark the floor untested.

#### N-28 — Public release hosting: the release, its assets and the package URLs resolve anonymously
Must-v1 · V1-34, V1-16 · Size S · Phase P3 (P1 if OD-2 picks SignPath) for AC#1 and AC#3; AC#2 on rc.1 (D-11) · Owner-only: yes (making the repo public, or creating a releases repo) · Depends on: OD-1; under OD-1 (a), OD-8 is executed first (`00:188`). AC#1 and AC#3 come before the TASK-128 dispatch; AC#2 is verified on rc.1 together with TASK-128 AC#7, because the release and the 1.0 package pages exist only after the dispatch (D-11) · Source: 02 G-12; 00 OD-1; 04 E-04 #4; 05 P-09, A-16 (Must half), S-03; 01 P-H09
1. OD-1 is decided, recorded and executed before the rc.1 dispatch: (a) the repo is made public, or (c) a separate public releases repo is created and `Directory.Build.props:67-68` is changed to point at it, so the nupkgs carry the public URLs (D-11).
2. On rc.1, and again on 1.0.0, an anonymous browser opens:
   - the GitHub release and its assets;
   - the nuget.org pages;
   - each `PackageProjectUrl` and `RepositoryUrl` in the nupkgs;
   - the `PackageContents.xml` CompanyDetails URL (`pack-bundle.ps1:66`).
3. Issues, or another stated reporting route, are reachable anonymously.

The legacy tag rename stays in TASK-128 AC#6, under OD-8.

#### N-29 — Bug bar: a saved query and a tier on every open bug
Must-v1 · V1-31 · Size S · Phase P0–P1 (AC#4 at the RC) · Owner-only: no (the owner approves the CLI edits) · Depends on: none · Source: 02 G-16, H-08; 00 V1-31 (`00:105`)
1. A documented backlog query lists open bugs: type `bug`, label `bug`, or a task whose tag cites V1-31 because it describes incorrect shipped behaviour (V1-31's definition, `00:105`).
2. TASK-097, 100, 111, 112, 126 and 133 are typed `bug`, and every open bug carries one tier.
3. Every bug task created from this plan is typed `bug`, with its tier: N-01, 02, 03, 04, 07, 08, 09, 11, 12, 17, 21, 22, 24 and 47, plus N-16, N-23 and N-54 once reproduced.
4. At the RC, the query shows no open High-priority or data-loss bug (V1-31's bar), and this is recorded in N-26.
5. If N-16's scenario (run on the current code first) or N-23 AC#1 reproduces data loss, that task becomes a Must-v1 bug, because V1-31 admits no open data-loss bug at 1.0.

#### N-34 — Pre-freeze contract decisions (before TASK-131's baseline)
Must-v1 · V1-27 · Size M · Phase P0a (AC#1-2 decisions), P1 (AC#2's loader change; AC#3 after N-40's spike) · Owner-only: partly (the owner decides; the agent implements) · Depends on: AC#1-2 on none. AC#3 follows N-40 AC#1 (the spike) and precedes N-40 AC#2 (D-14). AC#2's loader change follows N-24 AC#2 (D-16). All of it precedes TASK-131 AC#2 · Source: 01 P-B09, X-4, 01 G-9; 03 CQ-11 (decision half), CQ-12
1. A decision on the dual-type `OnRevitStartup(object)` handle (`IRadKitModule.cs:19-36`) is recorded in `docs/decisions/`. The default is 03's option: keep `object`, document both types and add a helper (N-35).
2. A decision on cross-module panel sharing is recorded. If sharing is forbidden (03's recommendation):
   - the loader warns and skips the second module's panel, naming both modules (headless, in N-24 AC#2's Revit-free panel plan);
   - `module-naming.md:69` and `RibbonConfig.cs:27-28` agree.
3. Whether `IRadKitCommandInitializer` stays public is decided after N-40's spike shows whether the harness needs it, and applied.
4. All three are recorded before TASK-131 AC#2's baseline is committed.

#### N-62 — CI secret and personal-data scan on every PR, plus a one-off history scan before going public
Must-v1 · V1-34 (gates N-28 AC#1 under OD-1 (a)) · Size S · Phase P1 (AC#1-6 and 8-10), AC#7 before the repo goes public · Owner-only: partly (AC#6's fixture decision, AC#7's rewrite-or-accept decision, AC#9's repository settings) · Depends on: none. N-28 AC#1 follows AC#7 (D-23) · Source: post-review owner request (2026-12-06), after the redaction of `03-code-quality.md`; plan 007's regression · **Created as TASK-143** (m-18, High, `route-to-v1`)
1. A `secrets` job in `ci.yml` runs on `ubuntu-latest` with a pinned, checksum-verified betterleaks release, passing `--config .betterleaks.toml --redact` explicitly.
2. On `pull_request` it scans only the PR's commit range (full-history checkout); on `push` to master, the pushed range. Any finding fails the job.
3. `.betterleaks.toml` keeps the default rules and adds user-profile-path and email rules, exempting `%USERPROFILE%`, `Public`, `Default`, `<user>`-style placeholders, `noreply` and `example.*`.
4. A step fails the job when the range adds `*.pfx`, `*.p12`, `*.snk` or `radkit.signing.local.props`.
5. Each custom rule has a must-flag and a must-pass fixture; CI asserts both, and the main scan excludes the fixtures.
6. Before the job is required, the 11 tracked leaks are cleaned (TASK-4, TASK-5, TASK-027, TASK-028 and TASK-036 through the CLI; `plans/007`; the `sample-module.huml` author and its test, unless the owner keeps the handle), and a full working-tree scan passes.
7. A one-off full-history scan, including commit and tag messages, is recorded for §7.3 #8's review, and the owner records rewrite or accept for `1ae9cca`, `cd7a0a3`, `2b74033` and `1310085`.
8. `CONTRIBUTING.md` documents an optional pre-commit hook (`betterleaks git . --staged`).
9. The check is required on master where the GitHub plan allows; secret scanning and push protection are enabled when the repo goes public.
10. `.claude/rules/build.md` gains one line naming the job.

Why Must: making the repo public (N-28 AC#1, V1-34) without a history scan risks publishing what cannot be withdrawn, and a one-off clean-up without the PR check regresses, as plan 007's did. Off the critical path: Size S, no Revit legs, no dependants other than N-28 AC#1.

#### N-31 — Reserve the `RadKit.*` NuGet ID prefix
Should-v1 · V1-26 · Size S · Phase P3 · Owner-only: yes (nuget.org account) · Depends on: none. It may need N-28 for web presence (05 A-16a) · Source: 02 G-26; 05 P-09, A-16 (Should half); 01 L-04
1. The application for Package ID Prefix Reservation is submitted on nuget.org.
2. nuget.org shows the SDK, SDK.Testing and template packages with the prefix-reserved tick.

#### N-32 — CI integrity guards
Should-v1 · V1-28 (V1-24) · Size M · Phase P1 · Owner-only: no · Depends on: none · Source: 02 G-27; 03 CQ-32, CQ-33 (except the release workflow, which is TASK-128)
1. CI fails when the TRX reports any skipped or NotExecuted test, or fewer tests than a minimum expected count: the per-year TRX count at the baseline (490 per year at `28d7a08`, `00:43`), raised as tests are added.
2. The TRX is uploaded on every run.
3. A per-folder coverage ratchet fails on a drop.
4. The actions in the OIDC job are SHA-pinned.
5. A CI leg runs the ALC collection tests with `DOTNET_ROLL_FORWARD=LatestMajor`. The scrubber logs a missing WPF field at Warning (`WpfAssemblyCacheScrubber.cs:89-136`).

#### N-33 — Huml.Net 0.2.0-rc.1 in 1.0: a recorded waiver or a stable release
Should-v1 · V1-32 · Size S · Phase P4 (the rc.1 gate) · Owner-only: yes (decision) · Depends on: TASK-131 AC#3; OD-7 · Source: 02 G-25; 00 OD-7
1. At the RC, Huml.Net is on a stable release, or a waiver for 0.2.0-rc.1 is recorded in `docs/decisions/`.
2. A waiver is accepted only once TASK-131 AC#3's golden corpus is green.

### m-4 — RV1-F Updater v1 (load and update loop)

#### N-01 — Revit-free update plan shared by the startup notice and Update Modules; the throttle is stamped only after a successful check
Must-v1 (bug) · V1-07, V1-08 · Size M · Phase P1 · Owner-only: partly (AC#5) · Depends on: none in the update chain. Its App half lands on N-24 AC#3's `CoreStartup` (D-16) · Source: 04 T-04, UL-07; 03 CQ-05 (planner extraction), CQ-36; 02 G-01 (same-set part); 01 P-E03
1. A Revit-free `UpdatePlanner` in `Core/Updates/` takes four inputs: the catalogue, the installed modules in all states, the running Core and the staged Core. It returns the offered rows and the default selection, and both `App.StartUpdateCheck` and `UpdateModulesCommand` use it. Headless tests cover Active, Error and Disabled modules, and exclude parse errors.
2. For the same inputs, the startup notice and the command list the same set (headless).
3. The stamp decision moves into Revit-free code, and no stamp is written when no source answered. With all-throwing fakes, `ShouldCheck` stays true (headless).
4. When any source fails, the log line and the notice name it instead of saying "all … up to date" (`App.cs:293-296`).
5. Manual, both years: an update is listed at startup, and a second start within 6 h makes no source call. Verify with `developer-mode: true` or an unchanged `last-check.stamp`.

#### N-02 — Off-thread, bounded source check with one warning per failing source
Must-v1 (bug) · V1-13, V1-15 · Size L · Phase P2 · Owner-only: partly (AC#1) · Depends on: N-01, N-03. N-12 AC#1 builds on AC#3 (D-17) · Source: 04 T-03, UL-08, DS-03, R3; 02 G-05; 03 CQ-05 (bound recipe); 01 P-C08, 01 G-6
1. Update Modules runs the source check off the UI thread, behind a cancellable progress window that appears within 1 s. Manual, both years: with an unreachable UNC share and a blocked GitHub host, Revit stays responsive and the check returns within 10 s.
2. The whole check has one overall bound (default 10 s, injectable). A blocked path listing runs on a task that can be abandoned (headless, with a blocking fake listing).
3. Each path source is listed once per check and serves both module and Core entries (headless, with a counting seam).
4. A failed, timed-out or abandoned source gives exactly one result warning and one log warning. The result never says "up to date" when any source failed (headless message composer).
5. Headless tests cover `UpdateCatalogue.CreateSources` and `GatherAsync`:
   - a throwing source while the other sources still contribute;
   - cancellation;
   - a count of the sources that answered.
6. A truncated or unreadable zip gives one per-module failure line. The installed module and the staging root are untouched (headless).
7. The remarks in `IModuleSource.cs:13-18` and `FileSystemSource.cs:33-35` describe the threading and the bound as built.

#### N-03 — Bug: off-UI-thread log and Output writes must not block on `Dispatcher.Invoke`
Must-v1 (bug) · V1-13, V1-16, V1-06 · Size M · Phase P1 · Owner-only: partly (AC#5) · Depends on: none · Source: 03 CQ-01 (plus the `IUiDispatcher` seam from CQ-30)
1. `OutputState` no longer calls the blocking `dispatcher.Invoke` off the UI thread (`OutputState.cs:130-137`). It uses `BeginInvoke`, or a queue drained on the UI thread.
2. Through an `IUiDispatcher` seam, a headless STA test shows that a worker's log write completes while the UI thread waits on that worker. The test fails on the current code.
3. Entries written from one thread keep their order (headless).
4. The safety claims are corrected at `rules/updater.md:99-100`, at `CoreOutputChannel.cs:21-22` and in TASK-116's text.
5. Manual, 2026, developer mode on: Update Modules against a GitHub source that answers 304 completes without a hang.

#### N-04 — Bug: Update all covers Error and Disabled modules, sequences updates that need the staged Core, and tracks a staged Core
Must-v1 (bug) · V1-08, V1-10 · Size L · Phase P2 · Owner-only: partly (AC#5) · Depends on: N-01, N-06, N-07 (AC#2's swap without loading uses N-07's transaction; D-17) · Source: 04 T-06, UL-09, UL-11a, UL-15; 02 G-01; 01 P-E01
1. Updates are offered for Active, Disabled and Error modules that have a parsed manifest. Parse-error rows are excluded and pointed to Install from file (N-13).
2. A Disabled or Error module with no ALC is swapped without being loaded. An Error module that still holds an ALC (because it failed in `OnLoad` or `OnRevitStartup`) is unloaded first or staged for restart. Headless tests through N-06 cover both Error variants, and every outcome is in the same Output block.
3. Some modules have a `min-core-version` above the running Core but not above the staged Core. Such a module is listed as "after the Core restart" instead of being dropped (`CatalogueFilter.cs:56-57`). It is offered at the next start whatever the 6 h throttle says (headless).
4. While `Staging\core` exists, About and Update Modules show "Core X staged; restart Revit to apply" and do not download it again. `HasStagedCore` gains a production caller.
5. Manual, both years: one source carries updates for two Active modules, an Error and a Disabled module, a module whose `min-core-version` needs the staged Core, plus a Core bundle. All outcomes appear in one Output block, and the notice and the command list the same set. The Core-dependent module is shown "after the Core restart" and is offered again at the next start. One Active module's folder is held open, so its update is staged for restart and applies at the next start.

#### N-05 — Updates window: update all or one, a Core row and a results summary
Must-v1 · V1-09 (V1-08) · Size L · Phase P2 · Owner-only: partly (AC#2) · Depends on: N-01, N-02, N-04; AC#5 on N-13 AC#7's `ModuleRowModel` (D-18). N-21 AC#2 follows it (D-17) · Source: 04 T-05, §4.3, UL-10, UL-17, UL-20; 02 G-02; 01 P-E05, P-C04; TASK-115 (optional)
1. A code-only window replaces the "Install all / Cancel" TaskDialog (`UpdateModulesCommand.cs:112-122`).
   - Core and each module are checkable rows showing the installed and new versions, the source and the module state.
   - All rows are checked by default, and Update applies only the checked rows.
2. Manual, both years: with three updates offered (one of them for an Error module), selecting one leaves the other two, and Core, at their old versions. Repeat with Core only (Core is staged and no module is unloaded), then with the Error module only.
3. The selection model, built on N-01, is headless-tested for all, none, Core only, one module and an Error module.
4. The window ends with one result row per item: Updated, Staged for restart, Rolled back, Not applied, or Failed with the reason. The same lines go to the single Output block.
5. A Module Management row shows "Update available x.y.z" and an Update action that opens the window with only that module checked.
6. Single-flight with Module Management and the dev watcher still holds. A code comment records that `ReloadModulesCommand` relies on serial command execution.
7. Optional: TASK-115's icon and tooltip land here, and TASK-115 is archived.

#### N-06 — Loader ribbon seam, so the module lifecycle runs headless
Must-v1 · V1-08, V1-11 · Size M · Phase P1 · Owner-only: no · Depends on: none · Source: 03 CQ-06 (plus 03's in-Revit tier gap: no RolledBack or StagedForRestart test)
1. `ReloadModule`, `UpdateModule`, `DisableModule`, `EnableModule` and `ReloadAll` reach the ribbon only through an internal `IModuleRibbonSync`, injected like `IModuleActivator`. The default implementation wraps today's statics, so behaviour does not change: the in-Revit suite still passes on 2026.
2. Headless tests with fakes cover the RolledBack and StagedForRestart outcomes, reload from Error, and Disable/Enable.
3. The "in-Revit only" wording in `rules/loader.md:34-37` is updated.

#### N-07 — Bug: restart-path module rollback, with one apply transaction and the backup kept until Active
Must-v1 (bug) · V1-11, V1-06 · Size L · Phase P2 · Owner-only: partly (the in-Revit leg of AC#4) · Depends on: N-06; AC#2 lands on N-24 AC#3 (D-16). AC#1 lands first: TASK-125, N-11 and N-04 build on its transaction (D-17) · Source: 04 T-07, UL-06, R2; 02 G-03 (module half); 03 CQ-03 (module half)
1. The in-session and reconcile appliers share one `ApplyTransaction` (journal, backup, swap) with Commit and Rollback. The duplicated sequence (`UpdateStaging.cs:240-248` vs `:489-501`) is removed.
2. Reconcile keeps the backup and the journal past swap-done (`:503-504`) until the module is Active and `OnRevitStartup` has returned. App then commits.
3. When a staged update's `OnLoad` throws, the update is restored in the same startup. The module is Active at the old version and the staged content is quarantined (headless).
4. A throw in `OnRevitStartup` gives the same result: headless through `DispatchRevitStartup`, plus an in-Revit test on both years.
5. A crash between swap and load is recovered at the next start with no data loss (headless).
6. Each applied, quarantined or restored outcome appears once in a startup Output block, with the module, the versions and the reason.
7. "No rollback at startup" (`UpdateStaging.cs:465-467`; `rules/updater.md:33-34`) is replaced.

#### N-08 — Bug: in-session update rolls back on an `OnRevitStartup` throw or a swap I/O failure, and reports honest outcomes
Must-v1 (bug) · V1-11, V1-06 · Size M · Phase P2 · Owner-only: partly (the in-Revit leg of AC#1) · Depends on: N-06, N-07 · Source: 04 T-08, UL-12; 03 CQ-15 (CR-05)
1. When the new version's `OnRevitStartup` throws, the old version is restored and reloaded, and the outcome is RolledBack. The backup is deleted only after `OnRevitStartup` returns. This is tested headless through N-06, and in-Revit on both years. An in-Revit test on both years also covers the StagedForRestart outcome (04 T-08 AC#5).
2. An IOException from the swap (`ModuleLoader.cs:334`) is caught, and the old directory is restored and reloaded. The message says "untouched" only when no file moved (headless, with a `FileShare.None` handle).
3. `MoveDirectory` copies and deletes only when the path roots differ (headless, with a locked file).
4. When the restored version also fails, the outcome names both errors (`:352-358`).
5. The failed ALC is unloaded before the rollback reload (`:353`).
6. `rules/updater.md` gives one rule for when `Commit()` runs.

#### N-09 — Bug: Core self-update never downgrades, restores after a failed start, surfaces its outcomes and has a stated per-year stance
Must-v1 (bug) · V1-10, V1-11 · Size L · Phase P2 · Owner-only: partly (the manual leg of AC#3, and AC#6) · Depends on: N-10; OD-11 (P0a). AC#4 lands on N-24 AC#3 (D-16) · Source: 04 T-09, UL-15, UL-16, DS-07, R6; 02 G-03 (Core half), G-04; 03 CQ-03 (Core half), CQ-07 (journalled restore); 01 P-E04, 01 G-5
1. `CoreUpdateStager` rejects a bundle whose Core version differs from the name, or is not newer than the running Core. The version is read through metadata as `AssemblyInformationalVersion` without the `+sha` suffix (headless).
2. The bootstrap quarantines a staged Core that is not newer than the installed one, without loading it, and logs the reason (headless).
3. The bootstrap keeps `core.apply\backup` until Core's `OnStartup` returns Succeeded. A failed load or start is journalled, and the backup is restored at the next start before Core loads. This is tested headless through N-10's `CoreHandOff`, and manually with a deliberately throwing Core.
4. Core shows each bootstrap outcome since the last start, once, in the Output window. It reads them from a small status file, not from `bootstrap.log` (headless parser). A missing status file, as under the 0.9.1 bootstrap, shows nothing and raises no error (N-10 AC#6).
5. A recorded decision either stages every year in the bundle, or makes the docs (N-48) say that only the running year updates.
6. Manual, both years, in three legs (§8.2 V1-10):
   - (a) the RC applies over the restored 0.9.1 install (§7.3 #4) from a path source and from a GitHub source (OD-11). About shows the new version, and `bootstrap.log` records the apply. This is the happy path only: the 0.9.1 bootstrap performs the apply, so AC#2-4 do not exist on it;
   - (b) on an RC installed from the bundle (the 1.0 bootstrap), a downgrade is refused (AC#2) and a deliberately throwing Core is restored at the next start (AC#3), with the outcomes shown once (AC#4);
   - (c) rc.1 → rc.2, on a bundle-installed rc.1 and on an install that reached rc.1 by self-update, whose bootstrap is still 0.9.1's (N-10 AC#7-8).

   (06 note: under OD-11, the GitHub leg needs a non-prerelease release that carries the RC bundle; see §8.1.)

#### N-10 — Freeze the Bootstrap-to-Core contract
Must-v1 · V1-44, V1-27, V1-10 · Size L (M in the register; AC#6-8 added by the review, appendix B11) · Phase P1 · Owner-only: no · Depends on: the archived 0.9.1 Bootstrap (§7.3 #4) for AC#6 and AC#8 · Source: 04 T-10, UL-16; 02 G-08; 03 CQ-07 (seam, pinning tests, single staging root); appendix B11
1. The hand-off moves into a Revit-free `CoreHandOff` with an activation factory, and `Bootstrap.OnStartup` becomes a thin shell.
2. `BootstrapContractTests` pin the contract:
   - the entry type `RadKit.Revit.Core.App`, resolved against the Core assembly so that a rename fails the tests;
   - the layout `core\`, `core.apply\` and `quarantine\`;
   - the journal steps `begin`, `backup-done` and `copy-done`.
3. Core and the bootstrap compute the staging root in one shared place. This replaces the comment-only link (`UpdateStaging.cs:105-113` vs `CoreStagedUpdate.cs:46-55`).
4. A staged Core can declare a minimum bootstrap version. The 1.0 bootstrap quarantines a payload it cannot host, with a logged reason (headless).
5. The contract, including TASK-117's owned-file manifest if it lands, is listed in TASK-131's compatibility document.
6. (06 addition) The 1.0 Core starts when activated by the 0.9.1 hand-off (`Bootstrap.cs:37-43`: `GetType` and a parameterless `CreateInstance`). A headless test activates it through the archived 0.9.1 `RadKit.Revit.Bootstrap.dll`, with no status file present.
7. (06 addition) Core never binds a Bootstrap type newer than the hosting bootstrap's. Code that both need (AC#3's staging root, N-55's paths) is linked source compiled into each assembly, or the Bootstrap's AssemblyVersion is pinned for 1.x, as the SDK's is, with the 0.9.1 bootstrap handled separately. Reason: the Bootstrap is never replaced by self-update (`CoreStagedUpdate.cs:35-36`), Core project-references it (`RadKit.Revit.Core.csproj:54`), and its AssemblyVersion follows `Version` (`Directory.Build.props:6-11`). This hazard is inferred from the binding rule, not reproduced.
8. (06 addition) A two-hop headless test: under the archived 0.9.1 bootstrap, an rc.1-level Core stages an rc.2-level Core, which then activates.

#### N-11 — Bug: module payload version cross-check
Must-v1 (bug) · V1-31, V1-05 · Size S · Phase P2 · Owner-only: no · Depends on: TASK-125, whose gate it extends at the same `CheckInstallable` call sites (N-07 AC#1 → TASK-125 → N-11; D-17) · Source: 04 T-11, DS-07, R6; 05 R-07
1. A payload whose `module.huml` version differs from the catalogue entry is rejected before any unload, and the message names both versions (headless).
2. On the update path, a payload that is not strictly newer than the installed module is rejected (headless).
3. The installed module is untouched in every rejection, and the rejection appears in the same Output block.

#### N-12 — Bug: harden the GitHub source (one request per check, cached fallback, paging, no false 304 claim)
Must-v1 (bug) · V1-16, V1-31 · Size M · Phase P2 · Owner-only: no · Depends on: N-02 AC#3 (one listing per source per check, the same refactor of `UpdateCatalogue`'s two gathers; D-17) · Source: 04 T-14, DS-04, R7; 02 G-06; 05 R-18
1. One check, covering modules and Core together, sends exactly one releases request per GitHub source (the headless handler counts 1).
2. On a 403, a 429 or a network failure with a cached body present, the source serves the cached catalogue and raises one warning naming the source. The warning adds the reset time when `X-RateLimit-Reset` is present (headless).
3. With more than 30 releases, `per_page=100` plus `Link`-header paging, up to a fixed bound, still offers each module's newest asset (headless, two pages).
4. No text still claims that an unauthenticated 304 is free: not `GitHubReleasesSource.cs:20-23,55`, `rules/updater.md`, the decision record (`:103-107`) or TASK-123.

#### N-13 — Module Management: "Install from file…" with identity checks (first install)
Must-v1 · V1-17 · Size L · Phase P2 · Owner-only: partly (AC#5) · Depends on: OD-4 (b). It shares the identity rule with N-23, and `CheckInstallable` with TASK-125 (D-17). AC#7 lands first (D-18) · Source: 04 T-12, DS-09, UL-17; 02 G-07; 05 P-10; 01 P-C04
1. The action accepts a module zip, flat or with one leading folder, from a local, UNC or downloaded location.
2. Before staging, the manifest is checked with `Validate`, the compatibility gate (including the RevitAPI major) and the entry type. A failure names the reason. The stage path calls TASK-125's gate through `CheckInstallable`; whichever of N-13 and TASK-125 lands second adds the fresh-install case (D-17).
3. A zip is rejected when its GUID is installed under another id, or its id is installed with another GUID. The message names both (headless).
4. A zip whose GUID and id are both installed follows the update path, with no duplicate folder.
5. A new module is staged through a `StageFromZip` variant with no expected GUID, and is Active after the next restart. Manual, both years, from a folder, a UNC share and a GitHub asset.
6. Headless tests cover fresh-install staging and every identity rejection.
7. (06 addition) Before any new row action, a WPF-free `ModuleRowModel` (state, versions, failure reason, available actions) backs the Module Management rows, with headless tests. N-05 AC#5, N-15 and TASK-105 AC#9 build on it (03 CQ-28's order; D-18).

#### N-38 — Freeze and document asset naming; warn visibly on misnamed assets
Must-v1 · V1-27, V1-40 · Size S · Phase P1 (AC#4), P3 (AC#1-3) · Owner-only: no · Depends on: TASK-131 AC#1 (the document exists). AC#3 lands inside TASK-085 (D-02) · Source: 04 T-15, DS-06
1. TASK-131's document lists both asset rules, naming `UpdateAssetNameTests` and `CoreBundleAssetNameTests` as their enforcement.
2. Those tests' failure messages name the 1.x compatibility promise.
3. The author publishing guide (TASK-085) says `{id}` and `{version}` must equal the `module.huml` values.
4. A `.zip` on a source that parses under neither rule gives one Information-level warning per check, naming the file. Today it is Debug at `FileSystemSource.cs:63` and silent at `GitHubReleasesSource.cs:214-215`.

#### N-14 — Release notes, versions and source on every row of the Updates window
Should-v1 · V1-12 · Size M · Phase P2–P3 · Owner-only: no · Depends on: N-05 · Source: 04 T-16, UL-13; 02 G-19; 01 P-D09 (notes half)
1. Each row shows the installed and new versions, the source name and the full notes (the GitHub body, or the sidecar's `release-notes`), collapsed by default.
2. The Core row shows its source and notes. For a path source, an optional `RADkit.bundle-{version}.huml` sidecar supplies the notes; otherwise the row says "no release notes".
3. The startup notice prints the first notes line for Core, as it already does for modules (`App.cs:322-333`).
4. A Revit-free line composer is headless-tested with and without notes.

#### N-15 — Remove a module, including one in Error or Disabled
Should-v1 · V1-46 · Size M · Phase P2 · Owner-only: partly (AC#4) · Depends on: N-06, N-13 AC#7 (D-18) · Source: 04 T-17 (AC#1-3, 5), UL-18; 02 G-20; 01 P-D10, P-C09; 03 CQ-28 (Remove half)
1. Every Module Management row has Remove. After confirmation, an Active module is unloaded and its folder moves to a year-scoped `Staging\removed\`. Its panels stay hidden, and it does not load at the next start.
2. A locked folder is staged for removal, and the startup reconciler finishes it (headless).
3. The shared data directory is kept unless the user opts in, with a note that it is shared across years.
4. Manual, both years: remove an Active module and an Error module.

The per-year manual steps live in N-48 AC#2 (register CR-16).

#### N-16 — Cross-process lock for same-year instances (staging, reconcile, apply, shadow clean-up)
Should-v1 (bug if reproduced) · V1-47, V1-31 · Size M · Phase P2 · Owner-only: partly (AC#4) · Depends on: AC#1 lands on N-24 AC#3 (D-16). AC#3 is Bootstrap work: on the freeze-gate list (§1) · Source: 04 T-18, UL-19; 02 G-21; 03 CQ-17
1. A per-year named mutex guards `Reconcile`, the stage-to-commit window and Core staging. A second instance waits a bounded time, or skips with a log line (headless, with two threads or processes).
2. Shadow copies are per process (`ShadowCopy\{year}\{pid}\…`). `CleanStale` deletes only folders whose process has exited, and an age gate applies (headless).
3. While another same-year Revit runs, the bootstrap neither applies nor quarantines a staged Core, and logs why. A `FileShare.None` pre-flight defers the apply.
4. Manual: with two Revit 2026 instances, update in one while the other starts. There is no journal error and no missing shadow file, and both instances load their modules.
5. (06 addition) AC#4's scenario is run on the current code first. If it loses data (a missing or half-applied module), the task becomes a Must-v1 bug (N-29 AC#5).

#### N-17 — Bug: no cross-source shadowing when two sources offer the same id
Should-v1 (bug) · V1-31 · Size M · Phase P2 · Owner-only: no · Depends on: N-01 · Source: 04 T-19, DS-08, R12
1. Path entries whose sidecar GUID conflicts with the installed module are dropped before reduction (decision record `:82-83`; headless).
2. When the chosen entry fails GUID verification after download, the next-best entry from another source is tried, or the Output block names the conflicting source.
3. Headless tests cover the same id with different GUIDs from GitHub (no GUID) and from a path source (sidecar).
4. An identity conflict gives one Information-level warning per check, not a Debug note (`UpdateChecker.cs:49-50`; `App.cs:284-285`).

#### N-18 — List and install modules that configured sources offer but are not installed
Should-v1 · V1-48 · Size M · Phase P3 · Owner-only: no · Depends on: N-13; OD-4 · Source: 04 T-20, DS-10; 02 G-22; 01 P-C04, P-C08
1. A list shows the modules that the configured sources offer for the running year and that are not installed, with version, source and notes.
2. Installing one downloads it and checks the manifest after download, because GitHub entries carry no GUID beforehand. It then stages a fresh install through N-13's identity checks.
3. Two cases are rejected with a message naming the sources: the same id from two sources with different GUIDs, and a GUID that clashes with an installed module.
4. Headless tests cover the listing and the identity rules.

#### N-19 — Machine-level config overlay and update policy
Should-v1 · V1-19 · Size M · Phase P2 · Owner-only: no · Depends on: OD-6 · Source: 04 T-21, DS-14; 02 G-23; 01 P-D06, P-E07
1. When a read-only `%PROGRAMDATA%\RadKit\Revit\config.huml` exists, its sources merge beneath the user's.
2. A policy key in the machine file (proposed `updates:`, with off, notify or allow) governs Update Modules and the startup check. The user's config cannot override it.
3. A malformed machine file never stops startup: it is logged, and the user config still applies.
4. Headless tests cover merge order and policy precedence in the Revit-free `ConfigLoader`.
5. The admin guide documents the file, its keys and its precedence, replacing `installation.md:55-56` together with N-48.

#### N-20 — The official release repository as the default Core source
Should-v1 · V1-10, V1-39 · Size S · Phase P3 · Owner-only: partly (AC#1 is an owner decision) · Depends on: OD-1, N-28 · Source: 04 T-22, DS-17
1. An owner decision is recorded: a default `github-repo` source, or a built-in Core source.
2. A fresh install's generated `config.huml` lists the source. Existing files are not rewritten silently, and the docs say how to add it.
3. `installation.md` documents the default source and how to remove it.
4. A headless test pins the generated default content.

#### N-21 — Harden `sources::`: fully qualified locations, per-instance routing, a current example
Should-v1 (bug) · V1-31, V1-15 · Size S · Phase P1 (AC#1, 3-4), P2 (AC#2) · Owner-only: no · Depends on: AC#2 follows N-05, which restructures the same apply loop (D-17). Coordinate with TASK-117 on `store-url` · Source: 04 T-23, DS-13, DS-02 (a, d), R10
1. A path location that is not fully qualified after env-var expansion is skipped, with a warning naming the entry. The check uses `Path.IsPathFullyQualified`, and `%TEMP%\\RadKitStore` still works (`CoreConfigTests.cs:77`).
2. Downloads are routed by source instance, not display name (`UpdateModulesCommand.cs:146,177`). Two sources of different types with the same `name:` each download from themselves (headless).
3. Duplicate display names give one startup warning.
4. The `core-config.md` example (`:74-84`) shows a `sources::` block with a doubled-backslash UNC path and drops `store-url`.

#### N-22 — Crash-on-load marker
Should-v1 (bug) · V1-06, V1-11, V1-31 · Size M · Phase P2 · Owner-only: no · Depends on: N-07 · Source: 03 CQ-13
1. A per-module `{year}\Loading\{guid}` marker is written before `OnLoad` and `OnRevitStartup` and removed after they return (headless).
2. At the next start, a module whose marker survived is put into Error, naming the crash marker, and the user is told once in the Output window (headless).
3. A crash between the in-session swap and Commit restores the previous version instead of keeping the new one (`UpdateStaging.cs:176-178, 630-636`), through N-07's transaction (headless).

#### N-23 — Detect duplicate module identity at scan
Should-v1 (bug if reproduced) · V1-17, V1-06, V1-31 · Size S · Phase P1 · Owner-only: no · Depends on: none · Source: 03 CQ-16; 05 A-15, gotcha G-20, S-08, R-10
1. Reproduce first: two folders with one GUID in one year's Modules folder (a dev deploy named by AssemblyName plus a fresh install named by id). Record the observed effect. If it is harmful (data loss, a crash, or a module loading the wrong code or version), type the task `bug` with a tier; data loss makes it Must (N-29 AC#5).
2. After the scan, records are grouped by GUID and by id, and the extras go to Error naming the duplicate folder (headless).
3. N-13 reuses the same rule.
4. The GUID de-duplication claim at `module-naming.md:19,145` is corrected.

#### N-55 — One `RadKitPaths` for every year-scoped path
Should-v1 · V1-03, V1-44 · Size S · Phase P2 · Owner-only: no · Depends on: N-10, whose AC#7 binding rule it follows. Bootstrap work: on the freeze-gate list (§1) · Source: 03 CQ-37 (the part beyond N-10's staging root)
1. A dependency-free `RadKitPaths(int? year)` in the Bootstrap assembly builds Staging, UpdateCache, the disabled list and ShadowCopy.
2. Core and the Bootstrap use it, and headless tests pin each path.

### m-13 — RV1-G Author Onramp

#### N-25 — Module load context: delegate `System.*` and `Microsoft.*` only when the Default ALC can serve them
Must-v1 · V1-18, V1-21 · Size M · Phase P1 · Owner-only: partly (AC#4; the owner may decline, see AC#5) · Depends on: none. It lands with TASK-126 · Source: 03 CQ-04; 01 X-1, P-A26, P-H05, 01 G-2, L-02; 05 gotcha G-04
1. `ModuleLoadContext` sends `System.*` and `Microsoft.*` names to the Default ALC only when it can serve them (on the TPA list or already loaded). The contract names stay unconditional: RadKit.Revit.SDK, RevitAPI*, AdWindows, Nice3point.Revit*, Wpf.Ui and WPF.
2. A fixture module with a private `Microsoft.*` package that is not on the TPA list loads that package from the module folder (headless; `ModuleLoadContextTests.cs:44` updated).
3. The module ALC still collects after unload with that dependency loaded (headless).
4. In-Revit or manual, both years: the fixture loads Active and calls into the dependency. This feeds TASK-126 AC#1.
5. If the owner declines the change:
   - the limitation is recorded in `docs/decisions/` and documented under TASK-126 AC#4;
   - V1-18's acceptance module uses a dependency outside these prefixes (CR-01).

#### N-37 — `RadKitPackModule`: one command produces per-year module zips
Must-v1 · V1-18, V1-21 · Size M · Phase P1–P2 · Owner-only: partly (the manual leg of AC#4) · Depends on: TASK-126, N-25; TASK-112 if landed (D-21) · Source: 04 T-13, DS-11, R9; 02 G-14; 05 P-01, A-03
1. One command (an SDK-package MSBuild target, or a template script) produces `{id}-{version}-revit2025.zip` and `{id}-{version}-revit2026.zip`. It reads `{id}` and `{version}` from `module.huml`, not from the AssemblyName.
2. Each zip holds `module.huml`, the assembly, the icons, `.deps.json` and the private dependencies (TASK-126). It holds none of the assemblies the ALC delegates to Core.
3. Packing fails if the assembly references a RevitAPI major other than year − 2000, the same check as `pack-bundle.ps1:89-107`.
4. The zips parse with `UpdateAssetName` and install through a path source on both years.
5. Optional: a `.huml` sidecar carrying `release-notes` is written beside each zip.
6. New MSBuild properties are documented in `module-csproj.md` and listed in TASK-131's document.
7. (06 addition) AlphaModule is packed with it. Those per-year zips are the default GitHub-channel RC module in the public test repository (D-15).

#### N-39 — Module AGENTS.md shipped in the template, with a scripted command check
Must-v1 · V1-22 · Size M · Phase P1–P2 (AC#1), P2–P3 (AC#2-3), P4 (AC#4, an RC leg) · Owner-only: partly (the click in AC#4) · Depends on: AC#1 follows N-37 and N-40 AC#2-3, whose commands it lists (D-20), and lands before TASK-035 AC#7; AC#2-3 follow TASK-035 and N-37 (CR-17); AC#4 runs on the RC · Source: 02 G-15; 05 A-08, §3, §1.3; 01 P-A27, P-H10
1. The template ships 05 §3's AGENTS.md, which lists the exact create, build, test, deploy and pack commands for both years. It also ships a `CLAUDE.md` holding only `@AGENTS.md`.
2. A script runs each listed command in a fresh instantiation, for 2025 and 2026, and all exit 0. The script runs inside TASK-035's template CI job.
3. A checklist review (not a CI step) confirms that all 28 gotchas in 05 §1.3 are covered.
4. On the RC, an agent run adds a command. The model ID and the prompt are committed in the template repository and copied into N-26. The headless suite passes, and a manual 2026 click is recorded in N-26.

#### N-40 — An in-Revit test harness that module repositories can reuse
Must-v1 · V1-21, V1-29 · Size L · Phase P1 (AC#1, at its start), P1–P2 (AC#2-3) · Owner-only: partly (AC#4) · Depends on: AC#1 (the spike) on none; AC#2 on N-34 AC#3, which the spike informs (D-14); AC#3 on TASK-110 AC#5 (the 2025 model; D-05). AC#4 is verified with TASK-035 AC#4 in smoke window 2b (D-01) · Source: 05 P-04, A-04, R-05, R-12, S-14
1. A spike records two things: how a module repo's in-Revit test drives a command shell (for example `IRadKitCommandInitializer` with the SDK.Testing in-Revit fakes), and how the SDK binds inside Revit while RAD·kit is loaded.
2. The harness ships as props or a package, with no ProjectReference to Core and no `InternalsVisibleTo` (`IntegrationTests.csproj:42-46`).
3. Sample models in 2025 and 2026 format are available to module repos (shared with TASK-110 AC#5).
4. The template's optional in-Revit project uses the harness and passes on Revit 2025 and 2026 in Viewer mode. This is an owner run (in-Revit CI is Post-v1, TASK-113).
5. (06 addition) If the harness ships as a package, TASK-128 publishes it and N-31 covers its prefix (D-19).

#### N-35 — SDK author ergonomics before the freeze
Should-v1 · V1-25, V1-21 · Size L · Phase P2 (before the freeze gate) · Owner-only: no · Depends on: N-34 · Source: 03 CQ-23, CQ-24, CQ-41
1. Three lifecycle hooks (`OnRevitStartup`, `OnRevitShutdown` and `OnUnload`; `OnLoad` stays required) become default interface methods and `entry-type` becomes optional, or a decision not to is recorded (CQ-23).
2. A dual-host event helper and a lifecycle-order table (startup, reload, shutdown, unload) are added to the XML docs.
3. `RadKitCommandBase.Services` becomes a null object and a `protected IRadKitUiService Ui` property is added. The contradiction at `command-authoring.md:28` vs `:34` is fixed (CQ-24).
4. Core services are registered before module `OnLoad`, documented, and covered by a headless loader test (CQ-41).
5. It lands before TASK-131's 1.0.0 baseline, or moves to 1.1 by owner decision (`00:169-171`).

#### N-36 — SDK contract semantics before the freeze
Should-v1 · V1-25, V1-27 · Size M · Phase P2 (before the freeze gate) · Owner-only: partly (the owner decides; the agent implements) · Depends on: N-34 · Source: 03 CQ-21, CQ-22, CQ-48
1. `IOutputChannel` semantics are decided and documented, and behaviour matches (headless `OutputHistory` tests). Two questions are covered:
   - writes outside a command: an ad hoc block or one log line, and no empty window popping up;
   - the scope of `Clear()`.
2. `WriteElementLink(long)` is added, with the `ElementId` overload kept as a default interface method.
3. `GetManifest()` returns a snapshot. Whether the schema types stay public and mutable is decided (`EditorBrowsable(Never)`, or internal).
4. `IRadKitLogger` gains `Warning(Exception, …)` and `IsEnabled` as default interface methods. The `EventTracker` templates stop concatenating exception text (tests).
5. It lands before the 1.0.0 baseline, or moves to 1.1 by owner decision.

#### N-41 — Repository AGENTS.md, imported by CLAUDE.md
Should-v1 · V1-23 · Size S · Phase P1 · Owner-only: partly (owner approval for the CLAUDE.md, skill and config edits) · Depends on: none · Source: 02 G-17; 05 A-09, §4, R-16, R-20; 01 P-H12
1. 05 §4.2's AGENTS.md is committed.
2. `CLAUDE.md` starts with `@AGENTS.md` and keeps only Claude-specific content, with the combined length within budget.
3. These point to the new home of the standard verification: `backlog/config.yml:5`, and the skills at `Radberi-PlanExecute/SKILL.md:55`, `Radberi-FinishingDevelopmentBranch/SKILL.md:10` and `Radberi-CodeSimplification/SKILL.md:66`.
4. `CONTRIBUTING.md:8` (".NET 8 SDK") matches `global.json:3`.
5. A review finds no contradiction between AGENTS.md, CLAUDE.md and the rules, including the `net8.0-windows` wording against the IconHelper's `net8.0`.
6. (06 addition, 05 A-09) The Backlog.md managed block is regenerated into AGENTS.md with `backlog agents --update-instructions`, not by hand, and removed from CLAUDE.md.
7. (06 addition, 05 A-09) The lockfile step in `CONTRIBUTING.md:27-30` is corrected.

#### N-42 — RADKIT004: warn when `min-core-version` is below the referenced SDK major.minor
Should-v1 · V1-25 · Size S · Phase P2 · Owner-only: no · Depends on: TASK-131 AC#6 · Source: 02 G-18; 05 A-06, P-05 (RADKIT004 part), gotcha G-10; 04 E-01 #4
1. A build warning fires when `module.huml`'s `min-core-version` is below the SDK major.minor. The year prefix is stripped from the year-first PackageVersion before comparing (`Directory.Build.props:64`).
2. A negative fixture runs in TASK-131 AC#6's consumer job.
3. It is documented in the manifest reference and listed in TASK-131's document.

#### N-43 — Load-time soft-fail for a non-SemVer `version`
Should-v1 · V1-25, V1-08 · Size S · Phase P2 · Owner-only: no · Depends on: none · Source: 03 CQ-25 (load-time half); 05 gotcha G-17
1. At load, a non-SemVer `version` soft-fails with a warning naming the module, instead of being skipped silently by the updater (`UpdateChecker.cs:54-58`). Headless.
2. `versioning.md:80-81` and `ModuleManifest.cs:46-48` are corrected.

The review narrowed this task (appendix A8). The build-time checks it held (assembly name, entry and command types, SemVer, icon PNGs) return to DRAFT-1 in m-6, with the `validate` verb, as 02's m-6 text has it (`02:216`). 05's claim check C-137 made those checks Post-v1 (P-05b and A-06b, `05:272`, `05:839`). The register's CR-07 read 05 as keeping a Should subset (`task-register.md:251`; reproduced in the conflict-log appendix); 05 does not support that reading. The owner can still widen V1-25 (§1), in which case the checks return as Should.

#### N-45 — Make the sample modules fit to teach
Should-v1 · V1-21, V1-22 · Size S · Phase P1 · Owner-only: no · Depends on: none · Source: 03 CQ-49, CQ-25 (sample half), CQ-46 (samples); 05 S-05, S-06, A-12 (icons); 01 X-7, P-A27
1. AlphaModule's 2026-literal link (`module.huml:65`) is removed or made year-neutral.
2. Every icon the samples reference has its PNGs (AlphaModule `warning`, BetaModule `link`).
3. BetaModule's `version` is SemVer (`module.huml:6`).
4. No sample link points at the private repository.
5. The samples drop the unread `[Transaction]` and `[Regeneration]` attributes.
6. One sample gets a headless test project.

#### N-46 — Dev-loop seams and watcher fixes
Should-v1 · V1-24, V1-49 · Size M · Phase P1 · Owner-only: no · Depends on: none · Source: 03 CQ-34, CQ-39
1. A Revit-free `PendingReloadQueue` and prompt builder are extracted from `DevReloadHandler`. Headless tests cover coalescing, deferral and the Active/Error policy, including a regression test for TASK-065 (commit 29ee1d9).
2. `IconRefreshHandler` re-checks Active, as `rules/icons.md:42` describes.
3. `DeveloperModeWatcher` matches on the directory path plus a separator, preferring the longest match. Rebuilding `X.DrawingSet` then no longer prompts for `X.Draw` (headless router test).

#### N-47 — Correct ribbon hot reload: a panel-level diff and a materialised baseline
Should-v1 (bug) · V1-24, V1-31 · Size L · Phase P2 · Owner-only: partly (AC#4) · Depends on: N-06 · Source: 03 CQ-18, CQ-19, CQ-20
1. A Revit-free `RibbonSyncPlanner` with an injected slot-name resolver drives `SyncModuleButtons`, with one headless test per `rules/ribbon.md` rule.
2. Adding a panel builds only that panel. Removed panels stay hidden, and outcomes are reported per panel. A missing tab reports RestartRequired, not Applied.
3. The diff baseline is the last materialised ribbon, recorded in `ModuleRibbonState`. Enable after an edit, and ReloadAll after a gate Error, diff against what was built. `RebuildModule` is retired.
4. In-Revit tests cover add-panel and remove-panel reloads on both years.

#### N-53 — SelectFromList at scale
Should-v1 · V1-25 · Size M · Phase P2–P3 · Owner-only: partly (the AC#1 measurement) · Depends on: none · Source: 03 CQ-31
1. Opening and filtering with 2,000 sheets is measured in Revit, before and after. Target (06 proposal): the list opens in 1 s or less, and the filter settles within 300 ms of the last keystroke.
2. Row Locate buttons share one `Wpf.Ui` dictionary instance.
3. The rows use a virtualising ItemsControl.
4. The filter is debounced.

### RV1-I — 1.0 Documentation & Legal (new)

#### N-30 — Ship LICENSE and THIRD-PARTY-NOTICES in the bundle
Must-v1 · V1-38 · Size S · Phase P1 · Owner-only: no · Depends on: none · Source: 02 G-10; 04 E-04 #2; 01 X-8
1. A THIRD-PARTY-NOTICES file lists every third-party assembly in the bundle payload, with its licence.
2. `pack-bundle.ps1` copies LICENSE and THIRD-PARTY-NOTICES into the bundle, and fails if either is missing. Today it copies dll, json and addin files only (`:46-48`).
3. Unzipping the bundle shows both files, and the nupkgs show MIT.
4. If a GPL-3.0 module family ships alongside Core, the notices state that the licences are separate.

#### N-48 — User and admin documents for 1.0
Must-v1 · V1-39 (plus the doc legs of V1-02, V1-37, V1-43, V1-46) · Size M · Phase P3 (AC#6 in P4) · Owner-only: partly (AC#6) · Depends on: TASK-042, TASK-111, TASK-114, N-09. Optional: N-19, N-38, N-49 (D-09) · Source: 02 G-13; 04 E-06 #1 and #3, DS-18, R10, T-09 AC#5, T-17 AC#4; 01 P-H08, P-D10, P-E07, 01 G-1; 05 S-12
1. The README links `installation.md`, `core-config.md` and every user and admin document (`README.md:68-74`).
2. `installation.md` covers:
   - install;
   - upgrade from 0.9.x by bundle reinstall, which brings the signed Bootstrap (V1-43, TASK-114 AC#5);
   - uninstall;
   - About as the authoritative version after a Core self-update (V1-02);
   - per-year removal of a module (V1-46);
   - recovery by reinstalling the bundle (V1-44).

   The stale "Once RV1-F lands" (`:66-67`) is removed.
3. A BIM-manager distribution guide covers:
   - a flat, top-level share;
   - both asset rules and the sidecar fields;
   - copy-then-rename publishing, and admin-only write on shares;
   - doubled backslashes for UNC paths in HUML;
   - a UNC mirror where many users share one IP;
   - adding the release repository as a source;
   - the per-year self-update scope (N-09 AC#5);
   - misnamed-asset visibility (until N-38 lands).
4. "Disable self-updates" (`installation.md:55-56`) is replaced by the real mechanism: an empty sources list, or N-19's policy. All-user guidance is marked unsupported for 1.0 unless N-19 ships.
5. It carries TASK-042's trust section, and links SECURITY.md once N-49 exists.
6. A read-through on a clean VM confirms every path and claim against 1.0.

#### N-49 — CHANGELOG.md and SECURITY.md
Should-v1 · V1-35 · Size S · Phase P3 · Owner-only: partly (the owner chooses the reporting route) · Depends on: TASK-042 · Source: 02 G-24; 01 P-H09
1. CHANGELOG.md has a 1.0 section with migration notes from 0.9, linking N-48's upgrade section.
2. SECURITY.md gives a reporting route and points to TASK-042's trust section.
3. The release body links both. No Must task depends on this one (02 C-05).

#### N-50 — Docs and comments drift sweep
Should-v1 · V1-41 · Size M · Phase P3 · Owner-only: partly (the edits to CLAUDE.md and `.claude/` need owner approval) · Depends on: none · Source: 05 A-12 (`05:786`), S-08, S-10, S-19; 03 CQ-30 (wall wording), CQ-35, CQ-44, CQ-46 (docs), CQ-47; 01 X-6
1. `module-naming.md:19,145,157` is corrected.
2. The 2026-only text in `docs/conventions/testing.md` and `integration-testing.md` is made year-neutral, including the hard-coded "2026" in the sample (`integration-testing.md:160`).
3. The checklist skill's "In a DEBUG build" (`SKILL.md:44-45`) refers to `developer-mode` instead.
4. The stale `/viewer` comment in the IntegrationTests csproj (`:80-83`) is fixed.
5. Radberi-TDD's `SKILL.md:39` says xunit.v3, with `TestContext.Current`.
6. The SDK XML docs contain no `.claude/` or `TASK-` references, enforced by a CI grep.
7. The dead AdWindows reflection is deleted and the superseded comments are corrected (CQ-44).
8. `command-authoring.md` and the XML docs at `RadKitCommandBase.cs:26-30` say that module commands always run under Manual transaction mode.
9. CLAUDE.md's icon claim (01 X-6) and its `System.Windows` load-wall wording (CQ-30) are corrected.
10. (06 addition, 05 A-12) `.claude/rules/build.md:110-111`, whose target-override reason is inverted (05 gotcha G-27, refuted by 05 C-095, `05:838`), and `.claude/rules/huml.md:47-48` (the `Validate()` claim for `..`) are rewritten, with history entries per CLAUDE.md's Recording Learnings rule 4.
11. (Post-review, 03 CQ-08) `.claude/rules/integration-testing.md:88`, which says an R25 run `Assert.Ignore`s the document-dependent tests, is rewritten to match the code: the only guard is `File.Exists` (`RibbonIntegrationTests.cs:182-186`), so an R25 run tries to open the 2026-format `sample.rvt` until TASK-110 AC#5 commits a 2025-format model. The text matches 05 §4.2's In-Revit row, which N-41 ships.

### m-3 — RV1-H Diagnostics and Supportability (if OD-10; otherwise m-20)

#### N-51 — Headless seams for logging and the Log pane
Should-v1 · V1-36 · Size M · Phase P2 · Owner-only: no · Depends on: N-03 · Source: 03 CQ-30
1. A `LogFilterModel` is extracted from `LogPane`, with headless tests for the filter semantics.
2. `OutputWindowSink` and `SerilogLogger` get headless tests over constructed LogEvents, covering property mapping, level gating and the ring.
3. N-03's `IUiDispatcher` seam is reused, not duplicated.

### m-19 — Bug Fixes (rolling)

#### N-54 — Bug (if confirmed): pulldown face icons do not switch theme
Should-v1 (bug if reproduced) · V1-31 · Size S · Phase P2 · Owner-only: partly (the owner runs the repro) · Depends on: none · Source: 03 CQ-42 (CR-08; unverified at runtime)
1. In Revit, with AlphaModule's MoreTools2, confirm or refute that the pulldown face icon fails to switch theme.
2. If confirmed: theme tracking accepts `RibbonButton` with one tracking store, and the task is typed `bug`.
3. If not reproduced: close it with the evidence.

### m-20 — Mop-up (rolling)

#### N-52 — UI robustness and contrast
Should-v1 · V1-06 · Size M · Phase P2 · Owner-only: no · Depends on: none · Source: 03 CQ-51, CQ-27, CQ-52
1. The Copy (`Clipboard.SetText`) and Open (`Process.Start`) handlers in OutputPane and ModuleManagementDialog are guarded: a failure is logged and shown, never thrown into WPF.
2. `OutputHistory` raises `EntryAppended` only for kept entries, adds a one-shot truncation event and coalesces scrolling (headless).
3. A muted-foreground token with at least 4.5:1 contrast replaces the border brush as secondary text, including the module error message, with a contrast test. The Log filter TextBox uses `DialogChrome.TextBox()`.

### m-21 — Ideas (rolling)

#### N-44 — IconHelper as a .NET tool
Post-v1 (Should-v1 only if the owner widens V1-25) · none · Size S · Phase 1.1+ · Owner-only: no · Depends on: none · Source: 05 P-07, A-13 (Post-v1 after 05 C-137, `05:274`, `05:787`, `05:839`); 01 L-11
1. IconHelper packs with `PackAsTool` and is published with the SDK.
2. The author docs show it in use without a RAD·kit clone.

Moved from m-13 by the review (appendix A8): the template ships pre-generated icons, so no criterion's acceptance needs it. The CLAUDE.md claim that icons are generated at build time is fixed in N-50.

#### N-59 — Log privacy switch
Post-v1 · none · Size S · Phase 1.1+ · Owner-only: no · Depends on: TASK-042 · Source: 02 G-29
1. With a config switch on, log lines written during command dispatch omit or hash the Revit user name and the document title (headless over the enricher, `RadKitCommandProxy.cs:68-73`).
2. The trust section documents the switch.

### 1.1 — Revit 2027 (new)

#### N-58 — Revit 2027 support
Post-v1 · V1-42 related · Size L · Phase 1.1 · Owner-only: partly (the smokes) · Depends on: TASK-109 · Source: 02 TASK-109 split (sibling), 02 G-28
1. Core dependency isolation is implemented through the native model, or a decision not to is recorded.
2. The ModuleLoadContext whitelist is reassessed, and net10.0-windows enters the build and CI matrix.
3. The bundle gains an R2027 component, and the headless, in-Revit and RC smokes pass on 2027.

### m-5 — Post-V1 Search & Settings

#### N-56 — Unified settings dialog for `config.huml`
Post-v1 · none · Size M · Phase 1.1+ · Owner-only: no · Depends on: none · Source: 02 TASK-8 split (sibling)
1. It edits modules-directory, developer-mode, log level and log-to-file, output-history-size, check-for-updates and sources.
2. Saved files read back through ConfigLoader with the same values, and ConfigLoader's rules reject invalid input (headless).
3. Changes that need a restart say so.
4. Module Management stays reachable.
5. Manual check on both years.

### m-6 — Post-V1 Module Store, Catalogue & CLI

#### N-57 — Spike: opt-in signed-module verification
Post-v1 · none · Size S · Phase 1.1+ · Owner-only: no · Depends on: none · Source: 02 TASK-042 split (sibling)
1. A spike evaluates checking an Authenticode or strong-name signature before activation. Under an opt-in flag, an unverified module goes to Error.
2. A go/no-go recommendation and a rough effort are recorded, including the stage-time check.

#### N-60 — `type: "url"` source over a static HTTPS index
Post-v1 · V1-20 · Size M · Phase 1.1+ · Owner-only: no · Depends on: N-02; OD-5 · Source: 04 T-24, DS-05; 00 OD-5
1. A decision record defines the index format and the HTTPS-only rule.
2. A `UrlIndexSource` implements `IModuleSource` with N-02's isolation and bound.
3. Headless tests over the `HttpMessageHandler` seam cover parsing, download, a failure giving one warning, and rejection of non-HTTPS URLs.
4. No SDK surface is added, and the schema change is additive.

#### N-61 — Verify the staged Core's publisher; restrict Core bundles
Post-v1 · none · Size M · Phase 1.1+ · Owner-only: no · Depends on: TASK-114 · Source: 04 T-25, DS-15, R5
1. When the running Core is Authenticode-signed, the stager and the bootstrap reject a staged Core with a different signer, logging the reason.
2. Unsigned dev builds keep working.
3. Optional: Core bundles are accepted only from sources marked as Core sources.
4. Headless tests use signed and unsigned fixtures.

## 4. Updated tasks

Each row gives the proposed home, the tag, a size estimate, the change in one line and a pointer to 02's paste-ready text. That text stays the base, and the register's additions are appended as new ACs, so 02's numbering is unchanged (CR-27). Apply 02's erratum table (`02:1202-1220`) at the same time. Where this plan changes a dependency or an AC that 02's text already states, the row says **Replace in 02 base** and gives the line: apply the replacement instead of 02's wording, because an appended AC would leave two contradicting statements (appendix A10).

Hygiene goes with each edit:

- replace the obsolete "M-Docs" DoD item on the 30 tasks that carry it (02 H-05 lists 31, less TASK-101, which §5 archives);
- split the malformed label on TASK-125 and TASK-126 (H-07);
- type the bugs `bug` (H-08, delivered by N-29);
- align the `route-to-v1` labels with the tag (H-09);
- raise the Must tasks to High priority (H-10).

| Task | Milestone (now → proposed) | Tag (V1-xx) | Size (06 estimate) | Phase | One-line change | 02 paste-ready text |
|---|---|---|---|---|---|---|
| TASK-110 | m-18 → m-18 | Must (V1-01, 02, 03, 24, 29, 30) | L | P1 (AC#1, AC#5), P2, AC#7 at RC | 02's 9 ACs (R25 bundle smoke, side by side twice, 2025-format model, year-aware in-Revit test, counts on both years). Append AC#10 (a temporary disabled store, never the real `%APPDATA%`), AC#11 (`Assert.Ignore` on a missing Core tab becomes a failing precondition) and AC#12 (the runner emits a TRX and records the Revit build), all from CQ-08. High | `02:391` |
| TASK-111 | m-7 → m-18 | Must (V1-43, V1-03; bug) | M | P1 | 02's text (warn on a year literal; migrate the disabled list). Append AC#6 (refuse to reconcile, stage into or watch another year's default Modules folder; custom paths exempt) and AC#7 (`core-config.md` lists Staging, with `bootstrap.log`, and UpdateCache as year-scoped). Warn versus rewrite stays the owner decision (CR-04; 03 CQ-10 recommends rewriting). If rewrite: a cross-year lock and an atomic write become Must work here, because `config.huml` is shared by both years and N-16's mutex is per year (`02:756`, `02:759`; appendix A6). Its startup warning lands on N-24 AC#3 (D-16). AC#5 starts from the restored 0.9.1 fixtures (§7.3 #4). Type bug, High | `02:742` |
| TASK-114 | m-4 → m-18 | Must (V1-04; AC#5 V1-43) | M | P0 start, P3 done; AC#1-2 verified on the RC (D-03) | Route per OD-2. Sign Bootstrap, Core and every first-party DLL. Record the RC deadline and the fallback. The prefix reservation moves to N-31. High | `02:348` |
| TASK-128 | m-18 → m-18 | Must (V1-33, V1-34) | M | P2 build, P4 dispatch | 02's 7 ACs. Append AC#8 (the bundle asset name parses with `CoreBundleAssetName`; stable releases are not marked prerelease), AC#9 (immutable releases on), AC#10 (template package published) and AC#11 (only master and tags dispatch; actions SHA-pinned). **Replace in 02 base** (`02:424`): Depends on TASK-114 or the OD-2 fallback, OD-1, OD-8, N-27, N-28 AC#1 and AC#3, and N-30. AC#7 is verified on rc.1 together with N-28 AC#2 (D-11). If N-40 ships a package, the workflow publishes it (D-19) | `02:416` |
| TASK-131 | m-18 → m-18 | Must (V1-27, V1-44) | L | P1 (AC#1, AC#3, analyser plumbing), P3 freeze, 1.0.0 re-commit | 02's 5 ACs. Append AC#6 (a per-year consumer CI job with negative RADKIT000-003 fixtures; 03 CQ-09, whose API baseline and golden corpus are 02's AC#2 and AC#3), AC#7 (the interface-growth rule; the interfaces authors may implement), AC#8 (the MSBuild surface, including RadKitPackModule and any new RADKIT codes that have landed, D-06) and AC#9 (the asset rules from N-38 and the Bootstrap contract from N-10 are listed). **Replace in 02 base** (`02:456`): AC#4's re-commit follows the decisions on every item of the freeze-gate list (§1), not only TASK-086 and TASK-087. AC#5 uses the archived AlphaModule zips built against SDK 0.9.1 (§7.3 #4). The baseline follows TASK-035 and N-40 (D-19) | `02:439` |
| TASK-109 | none → m-18 | Should (V1-42) | M | P1–P2, before the freeze gate | Split: the 2027 assessment (4 ACs) stays here; the implementation moves to N-58 (1.1). AC#1-3 are recorded before TASK-131's baseline (AC#4; 02's erratum, `02:1220`). A surface change that AC#2 requires before 1.0.0 joins the freeze-gate list (§1) | `02:1046` |
| TASK-123 | m-4 → m-4 | Must (V1-16, V1-30) | M | P2 against the public test repository (smoke window 2b); P4 final | 02's 6 ACs (both years; request cost recorded). Append AC#7 (04 E-03 #4): asset downloads through `browser_download_url` succeed via GitHub's redirect with the source's default headers (`GitHubReleasesSource.cs:68,86`). **Replace in 02 base**: the P2 legs depend on N-12 and the public test repository (§7.3 #12), seeded with AlphaModule's N-37 zips and more than 30 releases (AC#5); N-28 only for a leg run on the main repository (D-15). High | `02:369` |
| TASK-125 | m-13 → m-4 | Must (V1-05) | M | P2, after N-07 AC#1 (D-17) | Narrowed to the SDK-reference gate at load and at stage, apply and reconcile (5 ACs). Append AC#6, V1-05's manual check (`00:79`), both years: a wrong-year and a too-new module go to Error naming both versions; a module built on a newer SDK minor is rejected at load and at stage; a wrong-year update is rejected before any unload. Its apply and reconcile calls go into N-07's `ApplyTransaction`, and N-11 extends the same gate (D-17). RADKIT004 moves to N-42. Labels fixed. High | `02:546` |
| TASK-116 | m-7 → m-4 | Should (V1-45) | M | P2 | 02's 5 ACs. Append AC#6 (04 E-07 #4): a stalled transfer is cancelled within a stated bound, while a large Core bundle over a slow link completes (headless). Depends on N-02 and N-03 | `02:825` |
| TASK-117 | m-7 → m-4 | Should (V1-44, V1-27, V1-10) | M | P2, before the freeze gate | An owned-file manifest for the Core apply. Remove `store-url` (owner decision; changes the decision record). Coordinate with N-10 (AC#7's binding rule) and N-21 AC#4. Both halves are on the freeze-gate list; the owned-file apply is Bootstrap code, so it reaches installs only through a bundle reinstall (§10) | `02:846` |
| TASK-142 | m-4 → m-4 | Should (V1-05, V1-11) | S | P2 | 02 kept it unchanged. The register adds CQ-38 as the implementation route: one `ModuleInstallabilityCheck` shared by load and stage. TASK-125 must not depend on it (CR-15) | none; 02 verdict row `02:270` |
| TASK-035 | m-13 → m-13 | Must (V1-21, V1-22, V1-18, V1-24) | L | P2 | 02's 8 ACs. Add: the `dotnet new` package `RadKit.Revit.Templates` with 05 §2.4's parameters (05 A-01); a RAD·kit CI job that packs, instantiates, restores, builds and tests the template for both years (05 §2.6, P-08); the template drops `[Transaction]`/`[Regeneration]` (CQ-46). Ships N-39's AGENTS.md. AC#4's in-Revit suite runs in smoke window 2b with N-40 AC#4. **Replace in 02 base** (`02:467`): Depends on N-25, N-37, N-40 AC#1-3, TASK-126 and N-39 AC#1 (before AC#7); TASK-112 if landed (D-21). A freeze-gate item that lands after the provisional calls brings its own template update (D-22). High | `02:460` |
| TASK-085 | m-13 → m-13 | Must (V1-40) | L | P2–P3 | 02's text (0-to-1, manifest reference, packaging and publishing, testing). Add:<br>- the author half of E-06 (pack command, per-year zips, GitHub upload, the id/version rule = N-38 AC#3);<br>- the proxy-slot ceilings (CQ-43) and the always-Manual transaction mode (CQ-46);<br>- the lifecycle table (CQ-23) and the private-dependency rule per N-25;<br>- `IOutputChannel` semantics per N-36 if decided, otherwise current behaviour (D-07);<br>- the lifecycle and `Services` per N-35 if landed, otherwise as shipped, including the null `GetService` at cold start (CQ-41; D-12); `version` handling per N-43 if landed, otherwise as shipped (D-13).<br>**Replace in 02 base** (`02:499`): AC#3's shared set is the names the Default ALC actually serves after N-25, not a fixed list.<br>The BIM-manager guide moves to N-48. High | `02:484` |
| TASK-126 | m-13 → m-13 | Must (V1-18; bug) | M | P1 | 02's text. Add E-02:<br>- a sample module with a pure-managed dependency loads Active from the deploy folder and from an installed zip on both years;<br>- a build-time check fails when a delegated assembly lands in a module folder or zip;<br>- the module and its dependency still unload on reload.<br>In AC#3-4, "shared" means the names the Default ALC actually serves (N-25). Type bug, High | `02:566` |
| TASK-086 | m-13 → m-13 | Should (V1-25) | M | P2, before the freeze gate or 1.1 | 02's 7 ACs. Append CQ-50: the XML doc says the data directory is shared across years and processes, and that settings are written atomically | `02:504` |
| TASK-087 | m-13 → m-13 | Should (V1-25) | M | P2, before the freeze gate or 1.1 | 02's 6 ACs: Choose, PickFile and PickFolder; the samples move off raw TaskDialog | `02:526` |
| TASK-045 | m-7 → m-13 | Should (V1-27, risk reduction) | M | P2 | 02's text (in-Revit proofs of FakeOutputChannel and FakeRevitCommandContext on both years). Add CQ-26: `FakesContractTests`, plus fixes to the fakes. The owner may read it strictly as Post-v1; CQ-26's fixes still go in before the freeze (CR-23) | `02:655` |
| TASK-105 | m-16 (archived) → m-13 | Should (V1-49) | L | P2 | 02's 6 ACs. Append:<br>- AC#7 (04 E-08 #5): a parse-error module can be replaced through Install from file;<br>- AC#8: a reload after an unload timeout flags the module as leaked and never deletes the live copy (CQ-14);<br>- AC#9: Retry and the failure reason, on N-13 AC#7's `ModuleRowModel` (CQ-28; D-18);<br>- AC#10: `TransitionTo` with an allowed-transition table (CQ-40).<br>Depends on N-06, N-13 AC#7 and N-46 | `02:1005` |
| TASK-112 | m-7 → m-13 | Should (V1-24, V1-21; bug) | S | P1, after TASK-126 (D-21) | Mirror the module deploy folder; choose a clean-up mechanism for Core's `Addins\{year}`; keep deploy output byte-identical. On the freeze-gate list (AC#4's MSBuild properties). Type bug | `02:766` |
| TASK-042 | m-6 → RV1-I | Must (V1-37) | S | P1 | 02's 6 ACs (documentation only). Add from E-05: any configured source can supply a Core bundle that replaces Core at the next start, checked only for `Core.dll` and its RevitAPI major; shares writable by admins only; advise immutable releases. Add from CQ-45 and 01 L-15: resource links, including `file:`, run with full user rights. The signature spike moves to N-57. High | `02:976` |
| TASK-108 | m-7 → RV1-I | Should (V1-41) | S | P3 | 02's 5 ACs. Append E-09: superseded notes on the spec's store and updater sections (`:502, :530, :560`), pointing to the update-sources decision record | `02:715` |
| TASK-039 | m-3 → m-3 (if OD-10) | Should (V1-36) | M | P2–P3 | 02's 6 ACs (absorbing TASK-6 AC#5-6). Append AC#7: About shows the Core, Revit and .NET versions and offers Copy Diagnostics (01 P-G13). Reports TASK-100's log path | `02:609` |
| TASK-100 | none → m-3 if OD-10, else m-19 | Should (V1-36; bug) | S | P2 | 02's 5 ACs. Append CQ-29: log events carry the Revit year, PID and Core version, and the year appears in the log folder or file name. Type bug, Medium | `02:1073` |
| TASK-097 | none → m-19 | Should (V1-31; bug) | S | P1–P2, before TASK-085's manifest reference (D-07) | Honour `availability:` on dropdown link items. ACs added; type bug | `02:1093` |
| TASK-133 | m-19 → m-19 | Should (V1-31; bug) | S | P2 | Decide the minimise behaviour. The ribbon button, tracebacks and command output all restore a minimised window. Type bug | `02:887` |
| TASK-036 | m-15 (archived) → m-20 | Should (V1-06) | S | P1 | Tick AC#1 from the field logs. Run the forced-overflow smoke in Revit (AC#2-5, which also closes CQ-43's exhaustion smoke). Low priority; replace the git-ignored reference | `02:1027` |
| TASK-129 | m-7 → m-20 | Should (V1-21 dogfood; CR-06, narrowed by D-15) | M | P2–P3 | 02's text (merge the stacked branches; GPL-3.0 LICENSE, lockfiles, a remote, CI). Add 05 A-14: move the sibling onto the template as its first dogfood; fix `README.md:14,25`. Its release joins the public test repository if it is ready, but no Must leg waits on it: AlphaModule's N-37 zips are the default GitHub-channel module (D-15) | `02:867` |
| TASK-048 | m-7 → m-20 | Post (V1-29 related) | — | 1.1+ (AC#4 feeds N-26 in P1) | Decide what to automate in-Revit; fix the duplicate "All" label | `02:676` |
| TASK-115 | m-7 → m-20 | Post | — | 1.1+, or inside N-05 | A distinct icon and an accurate tooltip (the command also stages Core). Archive it if N-05 AC#7 absorbs it (CR-26) | `02:807` |
| TASK-6 | m-3 → m-21 | Post (OD-10) | — | 1.1+ | Hooks only, with a design spike first. AC#5-6 move to TASK-039. Project-default DoD | `02:586` |
| TASK-044 | m-7 → m-21 | Post (V1-27 as a constraint) | — | 1.1+ | Additions only as extension methods or default interface members, each naming its consumer | `02:631` |
| TASK-054 | none → m-21 | Post | — | 1.1+ | Milestone only | `02:1111` |
| TASK-055 | none → m-21 | Post | — | 1.1+ | Milestone only | `02:1117` |
| TASK-056 | m-7 → m-21 | Post | — | 1.1+ | Gated on TASK-132. Adds a generator and slot release | `02:695` |
| TASK-107 | m-4 → m-21 | Post | — | 1.1+ | Drop the `route-to-v1` label | `02:326` |
| TASK-113 | m-7 → m-21 | Post | — | 1.1+ | Record the runner decision. In-Revit CI is Post-v1 | `02:787` |
| TASK-8 | m-5 → m-5 | Post | — | 1.1+ | Palette only. The settings dialog moves to N-56 and AC#4 to TASK-096; the "retire Module Management" AC is dropped. Project-default DoD | `02:912` |
| TASK-059 | m-5 → m-5 | Post | — | 1.1+ | Repoint the dependency from TASK-8 to N-56; drop "(soon to be retired)" | `02:943` |
| TASK-096 | m-5 → m-5 | Post (V1-06 is met by logging) | — | 1.1+ | One startup-problems notice that also names modules in Error (the old TASK-8 AC#4) | `02:959` |
| DRAFT-1 | m-6 (draft) → m-6 | Post (delineates V1-17, 18, 19, 20, 48) | — | 1.1+ | Keeps the residual Store scope, the `validate` CLI verb and the build-time manifest checks (02's m-6 text, `02:216`; the CR-07 correction, appendix A8) | `02:1123` |

**Kept unchanged:** TASK-132 and TASK-141, both in m-21 and Post-v1. TASK-056 gains a dependency on TASK-132 (02 TASK-132 row).

**Sizes:** the Size column is a 06 estimate (S = 1, M = 2, L = 3); Post-v1 rows are not sized. The 11 existing Must tasks total 25 units (TASK-035, TASK-085, TASK-110 and TASK-131 at L; TASK-111, TASK-114, TASK-123, TASK-125, TASK-126 and TASK-128 at M; TASK-042 at S). With the 26 new Must tasks from the register (55 units, N-10 raised to L) and the post-review N-62 (S, 1 unit), the Must total is 81 units, 37 of them in m-4.

**Totals:** 39 tasks and DRAFT-1 updated; 2 kept; 1 removed (§5). After the plan, the 41 open tasks are tagged Must 11, Should 16 and Post 14 (register totals; TASK-129 moved up from Post-v1 under CR-06).

## 5. Tasks to remove

| Item | Action | Reason | Source |
|---|---|---|---|
| TASK-101 Pulldown icon theming occasionally sticks after a failed reload | `backlog task archive TASK-101`, with a comment naming TASK-105 AC#6. Do not delete | It was not reproduced in re-verify round 3, and its own exit condition has passed. The hypothesised path cannot occur: `ThemeManager.ClearModule` runs only after the module is Active again. The failed-reload re-check moves to TASK-105 AC#6. The different PushButton-only tracking mechanism (03 CQ-42) becomes N-54 (CR-08) | 02 Remove (`02:1150`); verdict row `02:306` |
| TASK-115 (conditional) | Archive only if N-05 AC#7 absorbs its icon and tooltip | It would duplicate N-05's button work | CR-26; 02 `02:290` |
| m-7 M-Docs milestone | Re-home its 12 tasks (§2 row 0a), archive its 5 Done tasks, then archive the milestone | Superseded by the rolling milestones adopted on 2026-11-08. Its mix of Must, Should and Post-v1 work hides release blockers | 02 Remove (`02:1147`) |
| m-15 and m-16 (already archived) | Leave archived; re-home TASK-036 to m-20 and TASK-105 to m-13 | Both are complete; only orphan tasks remain | `02:1148-1149` |

**Scope removed from tasks that stay** (the tasks themselves are updated, not removed):

- TASK-6: AC#5-6 move to TASK-039 (02 H-15).
- TASK-8: the settings dialog moves to N-56 and AC#4 to TASK-096. The "retire Module Management" AC is dropped, because it conflicts with V1-09, V1-17 and V1-46.
- TASK-042: the signature spike moves to N-57.
- TASK-109: the implementation moves to N-58.
- TASK-125: RADKIT004 moves to N-42.
- TASK-114: the prefix reservation moves to N-31.
- TASK-085: the BIM-manager guide moves to N-48 (CR-03).

## 6. Dependencies

The graph shows every Must-v1 task and the owner decisions that gate them. An arrow points from a prerequisite to the task that needs it. Two kinds of edge are left out to keep it readable, and the table below lists them:

- transitive edges, for example N-01 → N-05 and N-06 → N-08;
- N-26's dependency on every Must task. The graph shows only the stream ends feeding rc.1.

Split nodes (N-26, N-28, N-34, N-39, N-40, TASK-110, TASK-131) follow D-01…D-05, D-11, D-14 and D-20. Rounded nodes are owner steps or release points, not tasks: FX (the 0.9.1 fixtures, §7.3 #4), VM (the clean VM), TR (the public test repository) and SW2 (smoke window 2c, the only smoke window on the path).

```mermaid
graph TD
  subgraph DEC["Owner decisions and owner steps"]
    OD1{{"OD-1 public hosting"}}
    OD2{{"OD-2 signing route"}}
    OD4{{"OD-4 first-install scope"}}
    OD8{{"OD-8 legacy tags"}}
    OD9{{"OD-9 point-release floor"}}
    OD11{{"OD-11 RC channel"}}
    FX(["0.9.1 fixtures preserved"])
    VM(["clean VM provisioned"])
    TR(["public test repository"])
  end
  subgraph UL["m-4 update loop"]
    N06["N-06 loader ribbon seam"]
    N03["N-03 non-blocking log writes"]
    N01["N-01 shared update planner"]
    N10["N-10 Bootstrap contract"]
    N02["N-02 bounded source check"]
    N12["N-12 GitHub source hardening"]
    N07["N-07 restart-path rollback"]
    T125["TASK-125 SDK-reference gate"]
    N11["N-11 payload version check"]
    N04["N-04 update Error and Disabled"]
    N08["N-08 in-session rollback"]
    N09["N-09 safe Core self-update"]
    N13["N-13 install from file, row model"]
    N05["N-05 Updates window"]
    N38["N-38 asset naming freeze"]
    T123["TASK-123 live GitHub check"]
  end
  subgraph AO["m-13 author onramp"]
    N25["N-25 ALC delegation fix"]
    T126["TASK-126 private dependencies"]
    N37["N-37 per-year pack command"]
    N40s["N-40 AC1 spike"]
    N40["N-40 AC2-3 harness"]
    N39a["N-39 AC1 module AGENTS.md"]
    T035["TASK-035 module template"]
    N39b["N-39 AC2-3 scripted check"]
    T085["TASK-085 author documents"]
  end
  subgraph RE["m-18 release engineering"]
    N24["N-24 startup isolation, CoreStartup"]
    N34i["N-34 AC1-2 decisions and loader change"]
    N34d["N-34 AC3 initializer decision"]
    T111["TASK-111 legacy 0.9 state"]
    T110a["TASK-110 AC5 2025 model"]
    T110["TASK-110 R25 runtime and tiers"]
    N29["N-29 bug bar query"]
    N27["N-27 floor and DLL check"]
    N28a["N-28 AC1, AC3 hosting"]
    N26a["N-26 AC1-3, 5-6 RC checklist"]
    T131a["TASK-131 AC1 compat document"]
    T131b["TASK-131 baseline and corpus"]
    T114["TASK-114 public signing"]
    T128["TASK-128 release workflow"]
    SW2(["smoke window 2c"])
    RC1(["rc.1 prerelease"])
    N28b["N-28 AC2 anonymous check on rc.1"]
    N26b["N-26 AC4 RC record"]
    V100(["v1.0.0 tag"])
  end
  subgraph DL["RV1-I docs and legal"]
    T042["TASK-042 trust model"]
    N30["N-30 licence and notices"]
    N48["N-48 user and admin docs"]
  end

  OD1 --> N28a
  OD8 --> N28a
  OD2 --> T114
  OD4 --> N13
  OD8 --> T128
  OD9 --> N27
  OD9 --> N26a
  OD11 --> N09
  OD11 --> T128
  FX --> N10
  FX --> N26a
  N37 --> TR
  TR --> T123
  VM --> N26b

  N24 --> N01
  N24 --> N07
  N24 --> N09
  N24 --> T111
  N24 --> N34i
  N01 --> N02
  N03 --> N02
  N02 --> N12
  N01 --> N04
  N06 --> N04
  N07 --> N04
  N06 --> N07
  N07 --> N08
  N07 --> T125
  T125 --> N11
  N02 --> N05
  N04 --> N05
  N13 --> N05
  N10 --> N09
  N12 --> T123

  N25 --> N37
  T126 --> N37
  N25 --> T035
  T126 --> T035
  N37 --> T035
  N40 --> T035
  N39a --> T035
  N40s --> N34d
  N34d --> N40
  T110a --> N40
  N37 --> N39a
  N40 --> N39a
  T035 --> N39b
  N37 --> N39b
  T035 --> T085
  N13 --> T085

  T111 --> T110
  T110a --> T110
  T131a --> N38
  T131a --> T131b
  N34i --> T131b
  N34d --> T131b
  N38 --> T131b
  N10 --> T131b
  N37 --> T131b
  N40 --> T131b
  T035 --> T131b
  T114 --> T128
  N27 --> T128
  N28a --> T128
  N30 --> T128

  T042 --> N48
  T111 --> N48
  T114 --> N48
  N09 --> N48

  N05 --> SW2
  N08 --> SW2
  N09 --> SW2
  N11 --> SW2
  N13 --> SW2
  T123 --> SW2
  SW2 --> RC1
  N24 --> RC1
  N29 --> RC1
  N26a --> RC1
  T110 --> RC1
  N39b --> RC1
  T131b --> RC1
  T128 --> RC1
  RC1 --> N28b
  RC1 --> N26b
  N28b --> N26b
  T085 --> N26b
  N48 --> N26b
  N26b --> V100

  classDef decision fill:#fff4d6,stroke:#b08800
  classDef owner fill:#e3f2fd,stroke:#1565c0
  classDef releasepoint fill:#e8f5e9,stroke:#2e7d32
  class OD1,OD2,OD4,OD8,OD9,OD11 decision
  class FX,VM,TR,SW2 owner
  class RC1,V100 releasepoint
```

**Dependencies the graph omits, simplifies or splits:**

| Item | Depends on | Kind | Note |
|---|---|---|---|
| D-01: N-40 ↔ TASK-035 | N-40 AC#1-3 come before TASK-035. N-40 AC#4 is verified within TASK-035 AC#4, in smoke window 2b | Split (cycle) | TASK-035 needs the harness, and N-40 AC#4 needs the template |
| D-02: TASK-131 ↔ N-38 | TASK-131 AC#1 (the document) → N-38 AC#1-2, 4 → TASK-131 AC#9. N-38 AC#3 is one sentence inside TASK-085 | Split (cycle) | N-38 writes into TASK-131's document, and TASK-131 lists N-38's rules. TASK-085 is not on the chain to rc.1 |
| D-03: TASK-114 ↔ TASK-128 | TASK-114 AC#3-4 (route, signed DLLs) → TASK-128 AC#4 → TASK-114 AC#1-2, verified on the RC | Split (cycle) | TASK-114 AC#2 checks the workflow, which needs the certificate |
| D-04: N-26 | AC#1-3, 5-6 (the template) in P1; AC#4 (the record) after rc.1 and every other Must task | Split | Without an early template, each task's manual leg would be written ad hoc. The template is also where TASK-048's UI items appear, as steps, not as a dependency on TASK-048 (Post-v1) |
| D-05: N-40 → TASK-110 | Only TASK-110 AC#5 (the 2025-format model), and only for N-40 AC#3 | Narrowed | The register's "TASK-110" read as the whole task, which waits on TASK-111. The model alone does not |
| D-06: TASK-131 AC#8 → N-42 | Lists RADKIT004 **if landed** | Softened (Must on Should) | A Must task cannot wait on a Should task (`00:169`). Codes added in 1.1 join the document then. N-43 no longer adds a code (appendix A8) |
| D-07: TASK-085 → N-36, TASK-097 | Documents `IOutputChannel` per N-36 if decided, otherwise current behaviour. Documents the dropdown-link `availability:` behaviour as fixed by TASK-097 if landed, otherwise as shipped | Softened | 02 asks for TASK-097 to be settled before the manifest reference (`02:305`). Recommended, but not a hard wait |
| D-08: TASK-131 AC#4 → the freeze-gate list (§1) | The land-or-defer **decisions**, not their delivery. Provisional at the end of P1, confirmed at the freeze gate (D-22) | Softened | Each item lands before the baseline or waits for 1.1 (`00:169-171`; §10) |
| D-09: N-48 → N-19, N-49 | Optional links | Softened | N-48 AC#4 and AC#5 already carry the fallback text ("unsupported for 1.0 unless N-19 ships"; "once N-49 exists") |
| D-10: V1-42, TASK-109 AC#1-3 before TASK-131's baseline | Scheduling constraint on a Should. The baseline in question is AC#4's re-commit, per 02's erratum (`02:1220`) | Softened | If TASK-109 slips, the baseline still commits and V1-42 (Should) fails. Schedule TASK-109 in P1–P2 to avoid that |
| D-11: N-28 ↔ TASK-128 | N-28 AC#1 and AC#3 → the TASK-128 dispatch for rc.1 → N-28 AC#2, verified on rc.1 together with TASK-128 AC#7 (`02:436`) | Split (cycle) | The anonymous check needs the release and the 1.0 package pages, which exist only after the dispatch. Same shape as D-03 (appendix B5) |
| D-12: TASK-085 → N-35 | Documents the lifecycle and `RadKitCommandBase.Services` per N-35 if landed, otherwise as shipped, including the null `GetService` before Core services register at cold start (CQ-41) | Softened (Must on Should) | Appendix A6 |
| D-13: TASK-085 AC#2 → N-43 | Documents `version` handling per N-43 if landed, otherwise as shipped (skipped silently by the updater) | Softened (Must on Should) | Appendix A6 |
| D-14: N-34 ↔ N-40 | N-34 AC#1-2 are decided in P0a. N-40 AC#1 (the spike) → N-34 AC#3 (the decision) → N-40 AC#2. All of N-34 → TASK-131 AC#2 | Split; a false wait removed | The old edge put all of N-34 (M) before N-40, although AC#3's answer depends on what the spike finds (`IRadKitCommandInitializer.cs:8-18`; 03 CQ-11). Appendix B2 |
| D-15: TASK-123 → N-12, the public test repository | The P2 legs need N-12 and the test repository, seeded with AlphaModule's N-37 zips; N-28 only for a leg run on the main repository. TASK-129 has no edge into TASK-123 | Narrowed | Removes a Must → Should wait on TASK-129 (CR-06), whose own chain runs through the template's publication at rc.1 (05 A-14 → A-07). Appendix B6 |
| D-16: N-24 → the other `App.OnStartup` edits; N-24 AC#2 → N-34 AC#2 | N-24 AC#3's `CoreStartup` lands before N-01's App half, N-07 AC#2, N-09 AC#4, TASK-111's warning and N-16 AC#1. N-34 AC#2's warn-and-skip lands in N-24 AC#2's Revit-free panel plan | Seam first | All of them edit the startup sequence (`App.cs:144-306`) or the `BuildAll` loop (`RibbonBuilder.cs:50-60`). A Revit-free panel plan beside `PanelOrdering`, which is already headless-tested, makes N-34 AC#2's check headless. Appendix B7 |
| D-17: shared code inside m-4 | N-02 AC#3 → N-12 AC#1; N-07 AC#1 → TASK-125 → N-11; N-13 and TASK-125 both route through `CheckInstallable`, and whichever lands second adds the fresh-install case; N-05 → N-21 AC#2; N-07 → N-04 | Ordering (same files) | `UpdateCatalogue.cs:64,100`; `UpdateStaging.cs:100,232,240-251,309,468,489-504`; `UpdateModulesCommand.cs:146,177`. N-11 and N-12 move to P2. Appendix B8 |
| D-18: N-13 AC#7 → N-05 AC#5, N-15, TASK-105 AC#9 | The WPF-free `ModuleRowModel` before any new Module Management row action | Seam first (a Must seam ahead of Should work) | 03 CQ-28's order (`03:278`). Retry stays in TASK-105. Appendix B9 |
| D-19: TASK-035, N-40 → TASK-131's baseline | Drawn | Ordering | The baseline covers SDK.Testing (`02:454`), which N-40 may extend. If N-40 ships a package, TASK-128 publishes it and N-31 covers its prefix. Appendix B14 |
| D-20: N-37, N-40 → N-39 AC#1 | Drawn | Ordering | The module AGENTS.md lists their exact pack and test commands. Appendix B16 |
| D-21: TASK-112 → N-37, TASK-035 | **If landed** | Softened (Must on Should) | TASK-112 runs in P1 after TASK-126, on the same `RadKitDeployModule` target (`02:576`, `02:776-782`), and is on the freeze-gate list. Appendix B15 |
| D-22: TASK-035, N-39, TASK-085 → the provisional land-or-defer calls | Calls made at the end of P1, confirmed at the freeze gate | Ordering | An item that lands after TASK-035 starts brings its own template, AGENTS.md and document updates. Appendix B13 |
| D-23: N-62 AC#7 → N-28 AC#1 | Drawn (post-review) | Ordering | The history scan and the owner's rewrite-or-accept decision come before the repo is made public; a rewrite after going public cannot withdraw what was published. N-62 AC#1-2 should be required before §7.3 #8's review starts, so the cleaned tree cannot regress |
| N-02 | N-01, N-03 | Must → Must | — |
| N-04, N-05, N-08 | N-01 → N-05 and N-06 → N-08 (transitive) | Must → Must | Omitted from the graph |
| N-13 → N-23 | Shared identity rule | Shared code | N-23 (Should) is not a prerequisite; N-13 can introduce the rule and N-23 reuse it |
| TASK-125 ↔ TASK-142 | TASK-125 keeps its own call into `CheckInstallable` | Kept apart (CR-15) | A Must task does not depend on Should TASK-142 |
| TASK-128 → OD-1 | Which repository hosts the release | Gate | Drawn through N-28 AC#1 |
| OD-3 → TASK-109, N-58 | Should and Post | Gate | — |
| OD-5 → N-60 | Post | Gate | — |
| OD-6 → N-19; N-48 AC#4 | Should; the Must wording | Gate | — |
| OD-7 → N-33 | Should | Gate | Upgrade or waive at the freeze gate; the waiver record at rc.1 |
| OD-10 → TASK-039, TASK-100, N-51, TASK-6 | Should and Post homes | Gate | — |
| N-14 | N-05 | Should → Must | — |
| N-15 | N-06, N-13 AC#7 (D-18) | Should → Must | — |
| N-16 | N-24 AC#3 (D-16) | Should → Must | AC#3 is Bootstrap work (freeze-gate list) |
| N-17 | N-01 | Should → Must | — |
| N-18 | N-13; OD-4 | Should → Must | — |
| N-20 | OD-1, N-28 | Should → Must | — |
| N-21 | AC#2 after N-05 (D-17) | Should → Must | — |
| N-22 | N-07 | Should → Must | — |
| N-33 | TASK-131 AC#3; OD-7 | Should → Must | — |
| N-35, N-36 | N-34 | Should → Must | Both before the freeze gate, or 1.1 |
| N-42 | TASK-131 AC#6 | Should → Must | — |
| N-43 | none | Should | Narrowed to the load-time soft-fail (appendix A8) |
| N-47 | N-06 | Should → Must | — |
| N-49 | TASK-042 | Should → Must | — |
| N-51 | N-03 | Should → Must | — |
| N-55 | N-10 (AC#7's binding rule) | Should → Must | Bootstrap work (freeze-gate list) |
| TASK-112 | TASK-126 | Should → Must | P1 (D-21) |
| TASK-116 | N-02, N-03 | Should → Must | CR-11 |
| TASK-105 | N-06 (Must), N-13 AC#7 (Must, D-18), N-46 (Should) | Should | CR-10 |
| TASK-045 | TASK-110 AC#5 | Should → Must | — |
| TASK-117 | Coordinates with N-10 and N-21 AC#4 | Should | Its owned-file manifest joins N-10's contract if it lands. Bootstrap work (freeze-gate list) |
| TASK-039 | Reports TASK-100's log path | Should → Should | — |
| TASK-129 | TASK-035 (its migration) | Should → Must | The template's first dogfood. No edge into TASK-123 (D-15) |
| N-31 | Possibly N-28 (web presence); N-40's package, if any (D-19) | Should → Must | 05 A-16a |
| TASK-056 | TASK-132 | Post → Post | — |
| TASK-059 | N-56 | Post → Post | — |
| N-58 | TASK-109 | Post → Should | — |
| N-59 | TASK-042 | Post → Must | — |
| N-60 | N-02; OD-5 | Post → Must | — |
| N-61 | TASK-114 | Post → Must | Reaches 1.0 installs only through a bundle reinstall (§10) |

## 7. Critical path to v1.0

### 7.1 The longest chain

Units are relative: S = 1, M = 2, L = 3. Sizes for existing tasks are 06 estimates (§4). The figure in brackets is the cumulative units at the **end** of each step. Slack is measured against the **start** of the step that consumes the work, so a stream that ends at [12] has no slack before a step that starts at [12]. The review re-derived this section (appendix B1): the draft measured the m-4 streams against the end of rc.1, which made the author onramp look critical.

The chain assumes four m-4 agent streams, each owning its files (§7.2). It runs through the module lifecycle stream:

1. **P0a: the gating decisions, the 0.9.1 fixtures and the P1 tasks (S, [1]).** The owner decides what P1 needs (OD-1…OD-11 or 00's defaults, the template form, N-25, N-34 AC#1-2, TASK-111's warn-or-rewrite), preserves the 0.9.1 fixtures (§7.3 #4) and creates the P1 tasks with their ACs. The rest of the backlog edits (P0b, M) run beside P1, off the path (appendix B19).
2. **N-06, the loader ribbon seam (M, [3]).** In parallel, the other seams start on day one: N-03, N-10, N-24's `CoreStartup`, N-25 with TASK-126, N-40's spike and TASK-110 AC#5.
3. **N-07, the restart-path rollback (L, [6]).** Its AC#1, the shared `ApplyTransaction`, lands first, so that TASK-125, N-11 and N-04 build on it (D-17).
4. **N-04, update all across Error and Disabled modules (L, [9]).** It needs N-01 (ends at [5]) and N-07.
5. **N-05, the Updates window (L, [12]).** It needs N-02 (ends at [8]), N-04, and N-13 AC#7's row model, which lands first in N-13 at about [8] (D-18). This is the last m-4 code.
6. **Smoke window 2c, owner, both years (M, [14]).** It runs the legs of the tasks that landed last (N-05 AC#2, N-08's in-Revit leg), the remaining Should legs, and any re-runs from windows 2a and 2b. It is an rc.1 entry gate (§8.1 item 1), so it is on the path (appendix B3).
7. **rc.1 (S, [15]).** The owner dispatches TASK-128, whose workflow was built and branch-tested in P2. Ready by then: signing (TASK-114, or the recorded OD-2 fallback), N-28 AC#1 and AC#3 (D-11), the tag rename (OD-8) and the freeze gate (see a, below).
8. **RC smoke and record on both years (L, [18]).** N-26 AC#4 covers every V1-30 leg (§8.2), from the restored 0.9.1 fixtures where a leg starts from 0.9.1. This is where the remaining Must criteria become Met.
9. **rc.2 (M, [20]).** It carries the fixes from rc.1, and its install records the rc.1 → rc.2 self-update over a path source (V1-10 (c), `00:84`). The steps a fix touched are re-run.
10. **Promotion to 1.0.0 (S, [21]).** TASK-131 AC#4 re-commits the baseline at 1.0.0, the version is bumped, the owner dispatches TASK-128 for `v1.0.0`, and the promotion smoke runs (§8.4).

**a. The author onramp and the freeze gate run beside the path:** P0a [1] → N-25 with TASK-126 (M, [3]) → N-37 (M, [5]) → TASK-035 (L, [8]) → N-39 AC#2, the scripted command check in the template's CI job (S, [9]) → the freeze gate (S, [10]).

- N-40 (spike first, then AC#2-3) ends at about [4], and N-39 AC#1 runs beside TASK-035 and lands before its AC#7. Neither delays TASK-035's start at [5].
- The owner legs of this chain are not on it (appendix A13). N-40 AC#4 and TASK-035 AC#4 run in smoke window 2b, N-39 AC#3 is a review, and N-39 AC#4 is an RC leg.
- **The freeze gate** confirms the land-or-defer calls on the freeze-gate list (§1), records TASK-109 AC#1-3 (AC#4), decides OD-7, and makes TASK-131's baseline (AC#2) and listings (AC#6-9) final. Its slack is 4 units before rc.1 starts at [14], or 2 if OD-7 upgrades Huml.Net, because the upgrade must land before smoke window 2c. The gate can move later within that slack, which gives the SDK-surface Should items more time.

### 7.2 Near-critical and parallel streams

| Stream | Chain (sizes) | Ends at | Slack | Notes |
|---|---|---|---|---|
| m-4 (i): catalogue and check | N-03 (2) → N-01 (2) → N-02 (3) → N-12 (2) | [10] | 1: N-02 ends at [8], and N-05 starts at [9] | Owns `UpdateCatalogue`, the sources and the planner. N-12 builds on N-02 AC#3 (D-17) |
| m-4 (ii): module lifecycle | N-06 (2) → N-07 (3) → N-04 (3) → N-05 (3) | [12] | 0. **The critical path** | Owns the loader, the restart path and the Updates command and window |
| m-4 (iii): Core, then install from file | N-10 (3) → N-09 (3) → N-13 (3, AC#7 first) | [10] | 1: N-13 AC#7 is due at about [8] for N-05 AC#5; 2 against window 2c | Owns the Bootstrap, `CoreHandOff`, Core staging and Module Management |
| m-4 (iv): staging gate and in-session rollback | after N-07 AC#1 (about [6]): TASK-125 (2) → N-11 (1) → N-08 (2) | [11] | 1 against window 2c at [12] | Owns `CheckInstallable` and the in-session update path. Free before [6] for Should or m-18 work |
| m-4 overall | 16 Must tasks, 37 units (about 46 % of the 81 Must units) | — | — | **Four streams with assigned file ownership are a P1 staffing requirement.** With three (stream (iv)'s work split across (i) and (iii)), the path grows by 1 unit, to about 22. With one or two, m-4 becomes the binding constraint by a wide margin |
| Author onramp | P0a (1) → N-25 with TASK-126 (2) → N-37 (2) → TASK-035 (3) → N-39 AC#2 (1) → freeze gate (1) | [10] | 4 before rc.1 starts at [14] (2 if OD-7 upgrades Huml.Net) | Start N-25, TASK-126 and N-40's spike on day one of P1. TASK-112, if it lands, lands in P1 after TASK-126 (D-21) |
| Release and runtime (m-18) | N-24 (2) first, then TASK-111 (2) → TASK-110 (3, owner-heavy); N-34's loader change (1); N-29 (1); N-27 (1, after OD-9); TASK-131 build (3); TASK-128 build (2) | About [8] | 4 or more before window 2c | N-24 lands before the other startup edits (D-16). TASK-110's runs fall into smoke windows 1, 2a and 2b |
| Docs and legal (RV1-I) | N-30 (1) and TASK-042 (1) in P1; N-48 (2) after N-09, TASK-111 and TASK-114; TASK-085 (3) after TASK-035 | TASK-085 at about [11] | Final before the RC record closes at [18] | Docs are not in the bundle, so they can finish during rc.1 testing, but they must be final in the promoted RC |
| Signing (owner, external) | OD-2 (P0a) → identity validation (unknown duration) → TASK-114 (2) | Unknown | Becomes critical if validation takes longer than about 11 units | Start in P0a. The fallback decision is due at the rc.1 gate |
| Public hosting (owner) | OD-1 and OD-8 (P0a) → repository review (from P1) → tags renamed, visibility switched (S) → N-28 AC#1 and AC#3 (S) | 2–3 units of work | Large | Pull it into P1 if OD-2 = SignPath (SignPath needs a public repo, `02:358`) |
| Owner infrastructure | Clean VM provisioned and snapshotted (P1–P2); public test repository seeded (P1–P2, after N-37 for AlphaModule's zips) | Before window 2b | Large if started in P1 | Window 2b dry-runs V1-21 on the VM and runs TASK-123's P2 legs against the repository |
| Should work | Same milestones, queued behind the Must work | — | — | The freeze-gate list is called provisionally at the end of P1 and confirmed at the freeze gate (D-22). Items that miss 1.0 follow the §10 slip rules |

### 7.3 Owner-only steps on the path

| # | Phase | Owner step | Why it sits there |
|---|---|---|---|
| 1 | P0a | Decide OD-1…OD-11, or accept 00's defaults. Decide the P0a task-level items (§1): the template form, N-25, N-34 AC#1-2, TASK-111's warn-or-rewrite. OD-11 is recorded before N-09 starts | Gates P1 |
| 2 | P0a | Approve and create the P1 Must tasks with their ACs through the CLI (N-01, N-03, N-06, N-10, N-24, N-25, N-26, N-27, N-29, N-30, N-34, N-37, N-38, N-40; N-62 already exists as TASK-143), and apply 02's edits to the P1 existing Must tasks (TASK-042, TASK-110, TASK-111, TASK-126, TASK-131). N-39 (P1–P2) and P1's Should tasks are created in P0b (#6) and start once created | P1 cannot start until its tasks carry their ACs |
| 3 | P0a | Start the signing route's identity validation (OD-2) | Longest external lead time |
| 4 | P0a | **Preserve the 0.9.1 fixtures**, before step 5 and before any P1 build deploys over the dev install (appendix A3, B4):<br>- back up `%APPDATA%\RadKit\Revit` (the `config.huml` with its year literal, and the disabled list) and the `Addins\2025` and `Addins\2026` payloads;<br>- tag commit 97c0d47 under a non-product name consistent with OD-8. It is the master commit whose CI run 42535395749 built the 0.9.1 bundle, so the tag matches the artefact;<br>- download that run's 0.9.1 bundle artefact before it expires on 2027-02-06, or rebuild it from the tag, and archive it with its `RadKit.Revit.Bootstrap.dll` (N-10 AC#6 and AC#8);<br>- build and archive AlphaModule's per-year zips against SDK 0.9.1, before TASK-087 or N-45 change the samples (TASK-131 AC#5) | No 0.9.x tag or release exists (`00:33`), the artefact expires, and the first P1 build overwrites the dev install. The V1-02, V1-10 (a), V1-27 and V1-43 legs start from these fixtures (N-26 AC#6) |
| 5 | P0a | Fix the dev `config.huml` year literal before any 2025 run (TASK-110 AC#1; 00 V1-03), after step 4 | Otherwise 2025.5 scans the 2026 Modules folder, and every 2025 smoke is invalid |
| 6 | P0b, beside P1 | Approve and apply the rest of 02 and this plan through the CLI: create RV1-I and 1.1; rename and re-describe milestones (manual description edits, H-13); re-home m-7's tasks and archive it; archive TASK-101; reactivate m-20; create the remaining N-xx tasks; apply H-05, H-07, H-08, H-09 and H-10 (§4) | Off the path. The P2 tasks need their ACs before P2 starts |
| 7 | P1 | Commit a 2025-format sample model (TASK-110 AC#5) | Needed by N-40 AC#3 and by the 2025 in-Revit tier |
| 8 | P1 | Start the review of the repository before making it public (06 recommendation; OD-1), next to OD-2's identity validation. N-62 supplies its tooling: the PR check (AC#1-2) is required first, then the history scan (AC#7) feeds the review | A history rewrite, if needed, happens before P2's SHA-citing work builds up. Required in P1 anyway if OD-2 = SignPath (appendix B21) |
| 9 | P1 | Decide N-34 AC#3 once N-40's spike reports (D-14). Make the provisional land-or-defer calls on the freeze-gate list at the end of P1 (D-22) | AC#3 gates N-40 AC#2; the calls fix what the template is built against |
| 10 | P1 | **Smoke window 1, both years:** N-03 AC#5 (2026), N-24 AC#5, N-25 AC#4, TASK-126 AC#1, TASK-110 AC#2-4, TASK-036's overflow smoke | The first recorded 2025 runtime evidence (00 V1-01 has none). Surfaces any 2025-only defect early |
| 11 | P1–P2 | Provision and snapshot the clean VM: Revit 2025.5 and 2026.5, the pinned .NET SDK, no dev certificate (`00:70-71`) | TASK-114 AC#1, TASK-035 AC#2, N-48 AC#6 and V1-43's no-prompt check need it. Installing two Revit years is a long-lead task (appendix B17) |
| 12 | P1–P2 | Create the public test repository. Seed it with AlphaModule's per-year zips from N-37, a dev bundle as a normal release, and more than 30 releases (TASK-123 AC#5; N-12 AC#3) | TASK-123's P2 legs and N-09 AC#6's GitHub leg need it (OD-11; D-15) |
| 13 | P2 | **Smoke window 2a, both years (about [6]-[7]):** N-01 AC#5, N-07 AC#4's in-Revit leg, N-37 AC#4, TASK-110 AC#6-8 as they land | Each task can be Done when it lands; the RC repeats checks instead of discovering problems |
| 14 | P2 | **Smoke window 2b, both years (about [9]-[11]):** N-02 AC#1, N-04 AC#5, N-09 AC#3, TASK-125 AC#6, N-13 AC#5, TASK-035 AC#4 with N-40 AC#4, TASK-123 AC#2-6 against the test repository; the V1-21 timed run, dry-run on the clean VM with a dev bundle; Should legs as they land | As above. The V1-21 dry run makes the RC's timed run a repeat |
| 15 | P3 | **Smoke window 2c, both years (about [12]-[14], on the path):** N-05 AC#2, N-08's in-Revit legs, the remaining Should legs (N-15, N-16, N-47), and re-runs of anything that failed in 2a or 2b | rc.1 entry gate (§8.1 item 1) |
| 16 | P3 | Freeze-gate decisions: confirm land or defer for every item on the freeze-gate list (§1), `store-url`, N-36's semantics, OD-7's upgrade or waiver, TASK-109 AC#1-3 | TASK-131's baseline cannot be committed without them |
| 17 | P3 | Certificate issued and CI secrets configured (TASK-114 AC#2-4), or the OD-2 fallback recorded | rc.1 gate |
| 18 | P3 | Rename the legacy tags (OD-8). Make the repository public or create the releases repo (OD-1; N-28 AC#1 and AC#3). Apply for the prefix reservation (N-31). Decide the default Core source (N-20) | rc.1 must publish anonymously resolvable assets (TASK-128 AC#7) |
| 19 | P4 | Record the N-33 waiver if OD-7 chose to waive. Dispatch rc.1 (TASK-128), then verify N-28 AC#2 with TASK-128 AC#7 on it (D-11) | Starts the RC record |
| 20 | P4 | RC smoke on 2025.5 and 2026.5, and on the OD-9 floor if it differs. Restore the 0.9.1 fixtures (#4) before the V1-02, V1-10 (a), V1-27 and V1-43 legs. Clean-VM legs: TASK-114 AC#1, TASK-035 AC#2 (timed), N-48 AC#6, and V1-43's no-prompt check on a VM seeded with the 0.9.1 bundle and the legacy config. N-39 AC#4's agent run and click; TASK-131 AC#5. Record everything in N-26 | §8.2 |
| 21 | P4 | Dispatch rc.2. Record the rc.1 → rc.2 self-update (V1-10 (c)) and the re-runs | `00:84` |
| 22 | P4 | Release decision. Dispatch `v1.0.0`; run the promotion smoke | §8.4 |

### 7.4 What can move the path

- **External signing validation (OD-2).** This is the least controllable step. Set the RC deadline in P0a, and record the fallback decision at the rc.1 gate rather than letting the release drift.
- **Owner Revit time.** 20 of the 27 new Must tasks have owner legs (N-62's are decisions and settings, not Revit), and so do TASK-035, TASK-110, TASK-111, TASK-114, TASK-123, TASK-125 (AC#6), TASK-126, TASK-128 (the dispatches) and TASK-131 (AC#5). Rolling windows 1, 2a and 2b keep most of this load off the path; only window 2c is on it. If 2a or 2b slip, 2c grows by the same amount, and so does the path.
- **m-4 staffing and file ownership.** With three streams, the path grows by 1 unit (§7.2). With one or two, m-4's 37 units set the date. Streams that share files without an agreed owner lose the parallelism the plan counts on (D-17).
- **N-40's spike.** If a module repository cannot host in-Revit tests while RAD·kit is loaded, TASK-035 AC#4 (the in-Revit suite on both years) needs another route. The spike runs at the start of P1 and informs N-34 AC#3 (D-14).
- **The 0.9.1 bootstrap.** N-10 AC#6-8 come from the binding rule and were not reproduced. If the two-hop test fails, Core must stop binding Bootstrap types newer than 0.9.1's, which also touches N-10 AC#3, N-55 and TASK-117.
- **The 0.9.1 fixtures.** If the CI artefact expires before #4, the bundle must be rebuilt from the tag, and the rebuild must match what users installed.
- **The first 2025 runtime evidence.** Nothing has been recorded on 2025 yet (00 V1-01, V1-24). The WPF scrubber's private-field reflection has never run on 2025 (`WpfAssemblyCacheScrubber.cs:89-114`). Smoke window 1 is where a 2025-only defect would appear.
- **N-25 declined.** V1-18's acceptance module must then use a dependency outside the `System.*` and `Microsoft.*` prefixes, and the limitation is recorded (CR-01).

## 8. Release-candidate plan

### 8.1 Before rc.1 (entry gates)

1. **Code complete.** Every Must task is Done, apart from the legs that need an RC to exist. Those legs are N-26 AC#4, TASK-131 AC#4-5, TASK-114 AC#1, TASK-128 AC#7 with N-28 AC#2 (D-11), TASK-123's final run, N-09 AC#6, TASK-035 AC#2, N-39 AC#4, N-48 AC#6, TASK-110 AC#7's final counts, N-27 AC#4 and N-29 AC#4. Smoke windows 1, 2a, 2b and 2c have already run each task's manual legs once (§7.3 #10, #13-15).
2. **Quality gates green on the rc commit.**
   - CI passes on both years with 0 skipped (V1-28), plus N-32's guards if they have landed.
   - The in-Revit tier passes on 2025.5 and 2026.5 with 0 failed and 0 ignored (TASK-110 AC#7, V1-29).
3. **Freeze gate passed.** Three things are recorded: the land-or-defer decision for every item on the freeze-gate list (§1), TASK-109 AC#1-3 (AC#4), and OD-7's choice between upgrading Huml.Net and a waiver. If it chose the waiver, N-33 records it at this gate. TASK-131's baseline (AC#2), golden corpus (AC#3) and consumer job (AC#6) are committed and green.
4. **Version.** `Directory.Build.props` carries `1.0.0-rc.1`. The legacy tags have been renamed (OD-8).
5. **Signing.** TASK-114 AC#3-4 are done, or the OD-2 fallback is recorded in `docs/decisions/`, with the documented "Always Load" step in N-48.
6. **Public hosting.** OD-1 has been executed and N-28 AC#1 and AC#3 pass. N-28 AC#2 is checked on rc.1 itself, with TASK-128 AC#7 (D-11).
7. **Bug bar.** N-29's query shows no open High-priority or data-loss bug (V1-31, `00:105`).
8. **Bundle content.** LICENSE and THIRD-PARTY-NOTICES are in the bundle (N-30). The all-DLL RevitAPI check passes against the stated floor (N-27).
9. **Documents.** N-48 and TASK-085 are drafted. They are final in the promoted RC.
10. **The RC checklist template** (N-26 AC#1-3, 5-6) holds every leg in §8.2.
11. **The channel follows OD-11.**
    - rc.N publishes as a GitHub prerelease on the main repository (TASK-128 AC#4) and is copied to a path source for testing.
    - The GitHub source skips prereleases (`GitHubReleasesSource.cs:18,158,198`). The GitHub legs of N-09 AC#6 and TASK-123 AC#2 therefore need a **public test repository** (§7.3 #12) that carries the module releases (AlphaModule's N-37 zips by default, D-15) and a copy of the RC bundle as a normal release. TASK-123 AC#1 already allows a public test repository.
    - `CoreBundleAssetName` and `UpdateAssetName` parse SemVer with a prerelease suffix (`CoreBundleAssetName.cs:31-43`; `UpdateAssetName.cs:11-13`). N-09 AC#1's "strictly newer" rule must still order 0.9.1 < 1.0.0-rc.1 < 1.0.0-rc.2 < 1.0.0. Add that ordering to N-09's headless tests.
12. **The 0.9.1 fixtures** (§7.3 #4) are archived, and N-26's template names them (N-26 AC#6).

### 8.2 What the RC smoke covers (V1-30)

The owner runs each leg on Revit 2025.5 and 2026.5, and on the OD-9 floor if it differs from .5, and records pass or fail with build numbers in N-26's RC record.

| Leg | Criteria | Task ACs exercised |
|---|---|---|
| Clean-VM install with no publisher prompt; replace with a newer bundle (also over the restored 0.9.1 install, §7.3 #4); uninstall with no orphaned `.addin`; About is authoritative after self-update | V1-02, V1-04 | TASK-110 AC#2, TASK-114 AC#1, N-48 AC#2 |
| Upgrade a 0.9.1 install with the pre-TASK-081 config by bundle reinstall: on the dev machine from the restored fixtures, and on a clean VM seeded with the 0.9.1 bundle and the legacy config, where no publisher prompt appears | V1-43, V1-03 | TASK-111 AC#5, TASK-114 AC#5, N-48 AC#2, N-26 AC#6 |
| Side by side twice: fresh config, then a legacy year literal | V1-03 | TASK-110 AC#4, TASK-111 AC#6 |
| A wrong-year and a too-new module go to Error naming both versions; a module built on a newer SDK minor is rejected at load and at stage; a wrong-year update is rejected before any unload | V1-05 | TASK-125 AC#6, N-11 |
| A throwing module, a malformed `config.huml`, a corrupt staged update, and a 21st tab or blank panel | V1-06 | N-24 AC#5, N-07 AC#3-4 |
| Startup notice and the 6 h throttle | V1-07 | N-01 AC#5 |
| Update all: two Active updates, an Error and a Disabled module, a module that needs the staged Core (shown "after the Core restart" and offered again at the next start), a staged-for-restart apply, plus Core, in one Output block | V1-08 | N-04 AC#5, N-08 AC#1 |
| Update one module; Core only; an Error module only | V1-09 | N-05 AC#2 |
| (a) Core self-update from the restored 0.9.1 install to the RC, over a path source and the GitHub test repository: About, `bootstrap.log`, and the staged-Core notice before the restart. Happy path only, because the 0.9.1 bootstrap does the apply | V1-10 | N-09 AC#6 (a), N-10 AC#6, N-04 AC#4 |
| (b) On an RC installed from the bundle (the 1.0 bootstrap): a downgrade is refused, a deliberately throwing Core is restored at the next start, and each outcome is shown once | V1-10, V1-11 | N-09 AC#2-4, AC#6 (b) |
| (c) rc.1 → rc.2 over a path source, on a bundle-installed rc.1 and on an install that reached rc.1 by self-update from 0.9.1 (whose bootstrap is still 0.9.1's) | V1-10 | N-09 AC#6 (c), N-10 AC#7-8 |
| A deliberately throwing update (`OnLoad`, `OnRevitStartup`); a kill mid-apply for a module and, on a bundle-installed RC, for Core | V1-11 | N-07, N-08, N-09 AC#3 |
| An unreachable UNC share and a blocked GitHub host: response within 10 s, one warning each | V1-13, V1-15 | N-02 AC#1 |
| A local folder holding both years' zips plus the bundle, which lists only the running year's module and Core; a sidecar's release notes in the notice; UNC under two profiles, including read-only and unreachable shares; GitHub (one request per check, 304 cost recorded, cached fallback, more than 30 releases, proxy) | V1-14, V1-15, V1-16 | N-26 AC#1 (04 T-01 steps), TASK-123 AC#2-7 |
| First install from a folder, a UNC share and a GitHub asset; identity rejections | V1-17 | N-13 AC#5 |
| Template module with a NuGet dependency packed per year and installed through a path source | V1-18 | N-37 AC#4, TASK-126, N-25 AC#4 |
| Template timed at 10 minutes or less on a clean VM (Revit 2026), after a dry run in window 2b; template suites on both years (first run in window 2b) | V1-21 | TASK-035 AC#2-4, N-40 AC#4 |
| Module AGENTS.md agent run and a 2026 click | V1-22 | N-39 AC#4 |
| Rebuild and reload with no unload-timeout warning | V1-24 | TASK-110 AC#8 |
| A 0.9.1-built AlphaModule (the archived fixture, §7.3 #4) loads Active | V1-27 | TASK-131 AC#5 |
| In-Revit tier counts and builds | V1-29 | TASK-110 AC#7 |
| Floor and latest point release per year | V1-01 | N-27 AC#4 |
| Bug-bar query: no open High-priority or data-loss bug | V1-31 | N-29 AC#4 |
| The release, assets, package pages and URLs resolve anonymously, on rc.1 (D-11) and again on 1.0.0 (§8.4) | V1-34 | N-28 AC#2, TASK-128 AC#7 |
| Clean-VM read-through of the user and admin documents | V1-39, V1-37 | N-48 AC#6 |
| Should legs that have landed: notes on every row, download progress and cancel, remove a module, same-year instances, machine policy, TASK-048's UI items | V1-12, V1-45, V1-46, V1-47, V1-19 | N-14, TASK-116, N-15 AC#4, N-16 AC#4, N-19 |

### 8.3 Between candidates

- **Any change to a file in the bundle payload or the SDK packages** needs a new RC. The steps the change touches are re-run, and so are install and About on both years (06 rule).
- **A change to documents only** does not need a new RC, but N-48 AC#6's read-through is repeated on the final text.
- **An RC-found bug** that blocks the release is filed in m-18 (the thread milestone). Any other RC-found bug goes to m-19, and every new bug gets a tier (N-29).
- **At least two candidates are planned.** V1-10's acceptance needs an rc.N → rc.N+1 self-update (`00:84`), so rc.1 can never be the promoted candidate.

### 8.4 Promotion to 1.0.0

1. **The promoted RC's record is complete.** Every step has passed on both years, and every Must criterion is Met per `00:165-168`. Any Must that is not Met has been downgraded only by a decision recorded in `docs/decisions/`.
2. **Nothing has changed since the promoted RC** except the version string, the release notes and the documents.
3. **No open High-priority or data-loss bug** (N-29; `00:105`). The Huml.Net waiver or stable release is recorded (N-33).
4. **TASK-131 AC#4:** the API baseline is re-committed at 1.0.0, with Unshipped moved to Shipped.
5. **The owner records the release decision.** The version is set to `1.0.0` and TASK-128 is dispatched. The workflow produces the tag `v1.0.0`, a normal (non-prerelease) GitHub release with `RADkit.bundle-1.0.0.zip` and notes, and the NuGet push last (TASK-128 AC#5).
6. **Promotion smoke, both years:**
   - install the 1.0.0 bundle;
   - check that About shows 1.0.0;
   - from an RC install with the main repository as a GitHub source, check that 1.0.0 is offered and applied.

   This last step is the first time the main repository's GitHub channel carries a product release. It also confirms V1-34 on the final release.

## 9. Criteria coverage check

"Met at RC" means the criterion is planned to become Met in the promoted RC's record. **No Must-v1 criterion is uncovered.**

| V1 | Tier | Covered by (Must tasks; Should support in brackets) | Status after the plan |
|---|---|---|---|
| V1-01 | Must | TASK-110, N-27, N-26 | Met at RC. Needs OD-9; the floor is tested or marked untested |
| V1-02 | Must | TASK-110 AC#2, TASK-114 AC#1, N-48 AC#2, N-26 | Met at RC |
| V1-03 | Must | TASK-111, TASK-110 AC#4, N-26 (Should: N-55) | Met at RC |
| V1-04 | Must | TASK-114, TASK-128 AC#4 | Met at RC. At risk on external lead time; can only be downgraded by a recorded owner decision (OD-2) |
| V1-05 | Must | TASK-125 (AC#6 is the manual check, `00:79`), N-11, N-26 (Should: TASK-142) | Met at RC |
| V1-06 | Must | N-24, N-07, N-08, N-26 (Should: TASK-036, N-22, N-52) | Met at RC |
| V1-07 | Must | N-01, N-26 | Met at RC |
| V1-08 | Must | N-01, N-04 (AC#5 with the Core-dependent and staged-for-restart cases, `00:82`), N-05, N-06, N-08, N-26 | Met at RC |
| V1-09 | Must | N-05, N-26 | Met at RC |
| V1-10 | Must | N-09, N-10 AC#6-8, N-04 AC#4, N-26 (legs a, b and c, including rc.1 → rc.2) (Should: TASK-117, N-20) | Met at the promoted RC. Needs at least two RCs and the 0.9.1 fixtures |
| V1-11 | Must | N-06, N-07, N-08, N-09, N-26 (Should: N-22, TASK-142) | Met at RC |
| V1-12 | Should | N-14 | Planned (may slip) |
| V1-13 | Must | N-02, N-03 | Met at RC |
| V1-14 | Must | N-26 (AC#1's local-folder steps from 04 T-01) | Met at RC |
| V1-15 | Must | N-02, N-26, N-48 (Should: N-21) | Met at RC |
| V1-16 | Must | N-12, TASK-123, N-28, N-48 | Met at RC. The GitHub legs use a public test repository (§8.1) |
| V1-17 | Must | N-13, N-26 (Should: N-23) | Met at RC (OD-4 b) |
| V1-18 | Must | N-37, TASK-126, N-25 | Met at RC. If N-25 is declined: a recorded limitation and a dependency outside the prefixes (CR-01) |
| V1-19 | Should | N-19 | Planned (OD-6) |
| V1-20 | Post-v1 | N-60 | Deferred to 1.x (OD-5) |
| V1-21 | Must | TASK-035, N-40, N-37, TASK-126, N-25 (Should: N-45, N-35) | Met at RC (the timed clean-VM run, dry-run in window 2b) |
| V1-22 | Must | N-39, TASK-035 AC#7 | Met at RC |
| V1-23 | Should | N-41 | Planned |
| V1-24 | Must | TASK-110 AC#8, N-26 (Should: TASK-112, N-46, N-47, N-32) | Met at RC |
| V1-25 | Should | N-42, TASK-086, TASK-087; also N-43 (the load-time soft-fail), N-35, N-53 | Planned. SDK-surface items land before the freeze or wait for 1.1. N-43 and N-53 sit outside V1-25's stated acceptance test (`00:99`) and are the first to slip. N-44 and the build-time manifest checks are Post-v1 unless the owner widens V1-25 (§1; 05 C-137; appendix A8) |
| V1-26 | Should | N-31 | Planned (owner) |
| V1-27 | Must | TASK-131 (AC#5 against the archived 0.9.1 AlphaModule zips), N-34, N-10, N-38 (Should: N-35, N-36, TASK-045, TASK-117) | Met at RC. The baseline is re-committed at 1.0.0 |
| V1-28 | Must | none needed (Should: N-32) | **Met (no work).** `ci.yml`; 490/490 per year (`test-results.md`, 03 appendix) |
| V1-29 | Must | TASK-110, N-40 | Met at RC |
| V1-30 | Must | N-26, TASK-110, TASK-123 (Should: TASK-129) | Met at RC |
| V1-31 | Must | N-29, plus the Must bug fixes TASK-126, TASK-111, N-01, N-02, N-03, N-04, N-07, N-08, N-09, N-11, N-12, N-24 (Should bugs: TASK-097, TASK-100, TASK-112, TASK-133, N-17, N-21, N-22, N-47; N-16, N-23 and N-54 if reproduced, N-16 and N-23 Must if they lose data, N-29 AC#5) | Met at RC (the query shows no open High-priority or data-loss bug) |
| V1-32 | Should | N-33 | Planned (waiver path, OD-7) |
| V1-33 | Must | TASK-128 | Met at RC |
| V1-34 | Must | N-28, TASK-128 AC#7, N-62 (gates N-28 AC#1; D-23) | Met at RC (OD-1) |
| V1-35 | Should | N-49 (notes in TASK-128, upgrade notes in N-48) | Planned |
| V1-36 | Should | TASK-039, TASK-100, N-51 | Planned (its home depends on OD-10) |
| V1-37 | Must | TASK-042, delivered inside N-48 | Met at RC |
| V1-38 | Must | N-30 | Met at RC |
| V1-39 | Must | N-48 | Met at RC |
| V1-40 | Must | TASK-085, N-38 AC#3 | Met at RC |
| V1-41 | Should | TASK-108, N-50 | Planned |
| V1-42 | Should | TASK-109 AC#1-3 | Planned. Recorded before TASK-131's baseline (AC#4; `02:1220`; D-10) |
| V1-43 | Must | TASK-111, TASK-114 AC#5, N-48 AC#2, N-26 (AC#6: the restored 0.9.1 fixtures and a seeded clean VM) | Met at RC. Needs the 0.9.1 fixtures (§7.3 #4) |
| V1-44 | Must | N-10, TASK-131 AC#9 (Should: TASK-117, N-55) | Met at RC |
| V1-45 | Should | TASK-116 | Planned |
| V1-46 | Should | N-15 (the fallback is N-48 AC#2's documented steps, a Must task) | Planned. The documented-steps alternative is guaranteed |
| V1-47 | Should | N-16 | Planned |
| V1-48 | Should | N-18 | Planned (OD-4) |
| V1-49 | Should | TASK-105, N-46 | Planned |

**Tally:** 33 Must criteria (1 already Met; 32 Met at RC under the plan; 0 uncovered), 15 Should (all planned) and 1 Post-v1 (deferred).

## 10. Post-v1 backlog (1.1+)

**Slip rules for Should items that miss 1.0:**

- Items that add SDK or SDK.Testing public surface (TASK-086, TASK-087, N-35, N-36, TASK-045's CQ-26 fixes) can only land in **1.1**, not in a 1.0.x patch (`00:169-171`).
- 06 recommends the same rule for every other item on the freeze-gate list (§1): new RADKIT diagnostic codes (N-42), the MSBuild surface (TASK-112 AC#4), the `config.huml` schema (N-19, N-20, TASK-117's `store-url`) and the asset surface (N-14 AC#2's sidecar). The MSBuild surface is frozen (TASK-131 AC#1), and a new warning in a patch can break a module build that treats warnings as errors.
- **Bootstrap changes** (TASK-117's owned-file apply, N-16 AC#3, N-55, and N-61's bootstrap half) reach existing installs only through a bundle reinstall, because self-update never replaces the Bootstrap (`CoreStagedUpdate.cs:35-36`). One that misses 1.0 waits for a 1.x release that ships a new bundle, and that release's notes must say a reinstall is needed. N-10 AC#4's minimum-bootstrap declaration keeps the path open, and N-10 AC#7 keeps a self-updated Core working under an older bootstrap.
- Every other Should item can land in a 1.0.x patch if it adds no frozen surface.

| Group | Items | Home | Notes |
|---|---|---|---|
| Revit 2027 | N-58 (isolation, a net10.0-windows axis, an R2027 bundle component and smokes) | 1.1 — Revit 2027 | TASK-109's assessment (Should) runs before the 1.0 freeze, so 2027 can arrive as 1.x (V1-42, OD-3) |
| Update and distribution | N-60 (generic HTTPS URL source, V1-20); N-61 (verify the staged Core's publisher); N-57 (signed-module spike); DRAFT-1 (Store UI, `validate` CLI verb and the build-time manifest checks, seeding default modules, PV-11: route-to-v1 post-V1 item, `plans/route-to-v1/00-executive-summary.md:125`) | m-6 | N-61's bootstrap half reaches 1.0 installs only through a bundle reinstall, because self-update never replaces the Bootstrap (00 V1-43). N-10 AC#4's minimum-bootstrap declaration keeps that path open |
| Deferred by recorded decision | Private-repo authentication or an optional GitHub token; prerelease channels; per-module source overrides; SHA-256 integrity for path sources; enforced signed modules; user-initiated downgrade; in-session Core hot-swap; all-user installer or MSI | Not yet tasks (00 out-of-scope table, `00:154-160`) | Telemetry stays excluded (`00:161`). Script runtimes are not adopted (`00:152`) |
| User experience | TASK-8 (command palette), N-56 (settings dialog), TASK-059 (badge setting), TASK-096 (startup-problems notice); TASK-054, TASK-055 (Output and Log polish); TASK-115 (unless absorbed by N-05); 01 X-9 (a fresh Output window takes focus; P-E02, P-G14; not converted) | m-5, m-21, m-20 | N-56 must not retire Module Management (02 m-5 text) |
| SDK and framework | TASK-6 (declarative hooks, design spike first); TASK-044 (`IRevitCommandContext` v2, additions only as DIMs or extensions); TASK-132 then TASK-056 (proxy-slot generator and ceiling); TASK-107 (AdWindows repositioning spike) | m-21 | All must respect the 1.x promise (V1-27) |
| Test and build infrastructure | TASK-113 (in-Revit tier in CI); TASK-141 (watch RevitDevTool.TestAdapter); TASK-048 (SelectFromList in-Revit coverage); 03 CQ-53 (a "seam first" rule in Radberi-TDD); 03 CQ-58 (build wrappers exit 0 on failure; a single verify script) | m-21, m-20; CQ items not converted | CQ-53 and CQ-58 are Post-v1 at source (03) and not yet tasks |
| Code health (03, not converted) | CQ-54 (leaf button data built four times); CQ-55 (`LogPane` responsibilities); CQ-56 (one dialog-owner helper); CQ-57 (`ProgressScope` pumping and close-as-cancel) | Not yet tasks | Take them up with N-47 (CQ-54) and N-51 (CQ-55) if those land first |
| Security and privacy | N-59 (log privacy switch) | m-21 | Depends on TASK-042's trust section |
| Author tooling | N-44 (IconHelper as a .NET tool) | m-21 | Moved from Should by the review (appendix A8). Returns as Should, with DRAFT-1's build-time checks, only if the owner widens V1-25 (§1) |
| pyRevit parity | The 47 Post-v1 parity rows in 01, apart from those already held by TASK-6, TASK-8, TASK-044, TASK-054, TASK-055, TASK-113 and TASK-132 | Not converted | 01 lists them by area. Review them at 1.1 planning |
| Should items that slip | Any of the 44 Should-v1 tasks that miss 1.0 | Same milestone; re-tag for 1.0.x or 1.1 per the slip rules above | TASK-045 may also be read strictly as Post-v1 (CR-23) |

## Appendix - adversarial review log

Two reviewers challenged the draft: A on coverage and traceability (A1…A15), B on sequencing and the critical path (B1…B21). Each challenge was checked against 00–05, the register, the backlog CLI and the code before a disposition was given. **Accepted** means the document changed as the reviewer proposed. **Accepted, modified** means it changed, but differently, for the reason given. **Partly accepted** means one of the challenge's claims was refuted or not adopted. No challenge was rejected outright. The Target column cites the draft's section and step numbers, as the reviewers did.

| # | Target | Challenge (short) | Disposition | Reason |
|---|---|---|---|---|
| A1 | V1-05; §9; N-26; §8.2; TASK-125 | V1-05's acceptance includes a manual check, but no task AC, checklist step or RC leg carries it | Accepted | Confirmed at `00:79`. Added TASK-125 AC#6 (§4), an N-26 AC#1 step, a §8.2 V1-05 row and a window 2b leg (§7.3 #14); §9 and Method #5 updated |
| A2 | V1-31; N-29; §8.1 gate 7; §8.4 #3 | The bar is "no open High-priority or data-loss bug", and the definition counts tasks that describe incorrect shipped behaviour; the plan checked High only, and typed only some such tasks as bugs | Accepted, modified | Confirmed at `00:105`. The bar now names data loss (N-29 AC#4, §8.1, §8.4). The query includes tasks whose tag cites V1-31. N-01, N-02, N-21, N-22, N-24 and N-47 are tagged (bug), and N-16 and N-23 (bug if reproduced). New N-29 AC#5 makes a reproduced data-loss defect Must. Modified: tags and the query, not a blanket re-typing of every V1-31 task |
| A3 | V1-43, V1-10 and V1-02 legs; §7.3 #4 and #7; §8.2 | No step preserves the 0.9.1 state the RC legs start from, and the P0 config fix destroys it | Accepted | Confirmed: no 0.9.x tag or release (`00:33`); the dev install is overwritten by each Core build's deploy. New §7.3 #4 and N-26 AC#6. Same fix as B4 |
| A4 | TASK-109; V1-42; D-10; freeze gate | 02's erratum moves V1-42 to TASK-109 AC#1-3 before AC#4's re-commit; the plan cites AC#1 only | Accepted | Confirmed at `02:1057-1061` and `02:1220`. "TASK-109 AC#1-3 (AC#4)" in OD-3, D-10, §7.1, §8.1 gate 3 and §9. A change that AC#2 requires joins the freeze-gate list |
| A5 | Freeze gate (§1, §7.1, §8.1 gate 3); §10 | The land-or-defer list misses SDK.Testing, the config schema, the asset sidecar, the MSBuild surface and Bootstrap work | Accepted | Each item verified in 02 and §3. §1's freeze-gate list now names them all; §10 adds the bundle-reinstall rule for Bootstrap changes. Same fix as B10 |
| A6 | Method challenge step 2; D-07; TASK-085; TASK-111 | More Must-on-Should waits exist (TASK-085 on N-35 and N-43), and a TASK-111 rewrite needs a cross-year lock that only Should N-16 offers, per year | Accepted | Confirmed at `02:756`, `02:759`. D-12 and D-13 added. §1 and the TASK-111 row make the lock and atomic write Must work inside TASK-111 if the owner picks rewrite |
| A7 | V1-08; N-04 AC#5; N-26; §8.2 | V1-08's test names two updates, Error, Disabled and a Core-dependent module; the leg covered fewer | Accepted | Confirmed at `00:82`. N-04 AC#5, N-26 AC#1 and §8.2 V1-08 now cover two Active updates, Error, Disabled, the Core-dependent module and a staged-for-restart apply |
| A8 | N-43, N-44 tags; register CR-07; §9 V1-25 | 05 made the build-time checks and IconHelper Post-v1 (05 C-137); the register's CR-07 misread 05 | Accepted, modified | Confirmed at `05:272`, `05:274`, `05:787`, `05:839`; register `:251` (CR-07 in the conflict-log appendix). N-44 moved to m-21 as Post-v1. N-43 narrowed to the load-time soft-fail (Should, S), and its build checks return to DRAFT-1, as 02's m-6 text has it. A §1 row lets the owner widen V1-25 (03 tags the warnings Should, CQ-25 and CQ-49). The CR-07 correction is recorded in N-43's note; the register itself is not edited. Counts: Should 44, Post 21 |
| A9 | N-41; N-50 (05 A-09, A-12) | Dropped 05 items: the managed-block regeneration, the CONTRIBUTING lockfile step, and two inverted or wrong rule texts | Accepted | Confirmed at `05:783`, `05:786`, `05:838`; `backlog agents --update-instructions` exists (CLI help). New N-41 AC#6-7 and N-50 AC#10 |
| A10 | §4 rule "02's text stays the base … appended" (CR-27) | Appending cannot change a dependency or AC that 02 already states; contradictions would remain | Accepted | Confirmed at `02:424`, `02:456-457`, `02:467`, `02:499`. §4 adds "Replace in 02 base" notes on TASK-035, TASK-085, TASK-123, TASK-128 and TASK-131, and an intro sentence |
| A11 | §2 exit criteria; 02 milestone texts | m-4's exit list omits V1-06 and V1-14; 02's RV1-I text waits on two Should criteria | Accepted | Confirmed at `02:149`, `02:230`. m-4's list adds V1-06 and V1-14; a §2 erratum bullet relaxes RV1-I's close. 02's m-6 text stands after A8 |
| A12 | N-26 AC#1; N-08 | Three 04 T-01 steps and T-08 AC#5's in-Revit StagedForRestart test were lost | Accepted | Confirmed at `04:393-406`, `04:465`. N-26 AC#1 adds the three steps; N-08 AC#1 adds the in-Revit StagedForRestart test on both years |
| A13 | §7.1 step 5; N-39 AC#4; N-40 AC#4 | Step 5 put owner legs and an RC leg on the chain as if they were CI | Accepted | Confirmed: in-Revit CI is Post-v1 (TASK-113). The chain step is now N-39 AC#2 only (S); N-40 AC#4 and TASK-035 AC#4 run in window 2b; N-39 AC#3 is a review; N-39 AC#4 is an RC leg. Same fix as B12 |
| A14 | Testability (N-23, N-53, N-32, N-26, N-39, N-35, N-50) | Seven ACs lack a pass/fail rule | Accepted | Each rule added: harm defined (N-23 AC#1); a 06-proposed target (N-53 AC#1); the per-year TRX count at the baseline, 490 (`00:43`; N-32 AC#1); all steps pass or a recorded downgrade (N-26 AC#4); model and prompt committed (N-39 AC#4); hooks named (N-35 AC#1); target documents named (N-50 AC#8) |
| A15 | Traceability nits (Summary, §4, §7.2) | E-xx sources uncited; no Size column; the owner-leg list and the count of 19 are wrong; "one unit behind" contradicts §7.2 | Partly accepted | E-03 #4, E-07 #4 and E-08 #5 cited; a Size column and a sizes note added; the owner-leg list adds TASK-111, TASK-126 and TASK-128; "one unit behind" removed with the path re-derivation. The count of 19 stands, because it counts owner actions as owner legs (N-28, N-34), but the Summary now says that only 15 need both years or a clean VM |
| B1 | §7.1; §7.2; Summary | m-4 slack was measured against rc.1's end; corrected, the updater chain is longer than the onramp | Accepted | Recomputed against each consumer's start. The path now runs through m-4 stream (ii) and smoke window 2c, about 21 units with four streams, 22 with three. Four streams with file ownership are a P1 staffing requirement |
| B2 | §7.1 step 2; graph N34 → N40; §1 N-34 row | All of N-34 sat before N-40, but only AC#3 matters, and it should follow the spike | Accepted | Confirmed at `IRadKitCommandInitializer.cs:8-18` and 03 CQ-11. D-14: AC#1-2 decided in P0a; N-40 AC#1 → N-34 AC#3 → N-40 AC#2; all of N-34 → TASK-131 AC#2 |
| B3 | §7.1; §7.3 smoke window 2; §8.1 item 1 | Smoke window 2 is an rc.1 gate that the path gave no time | Accepted | Rolling windows 2a and 2b run as tasks land; window 2c (M) is an explicit node (SW2) on the path |
| B4 | §7.3 #4; §8.2 V1-43, V1-02, V1-10, V1-27; TASK-131 AC#5 | The 0.9.1 fixtures are not preserved, and the CI artefact expires on 2027-02-06 | Accepted | Same fix as A3. One correction: the commit to tag is 97c0d47, the master commit whose CI run (42535395749) built the 0.9.1 bundle artefact, so that the tag matches the artefact. 2ed7769 is the earlier version-bump commit |
| B5 | N-28 AC#2; §8.1 gate 6; graph N28 → T128 | The anonymous check needs a release that exists only after the dispatch; the gate could not be met | Accepted | Confirmed at `02:436`. D-11 splits N-28; gate 6 and §8.1 item 1 updated; nodes N28a and N28b |
| B6 | TASK-123's P2 run; §7.3; CR-06 | TASK-123's P2 legs waited on N-28 (P3) and on Should TASK-129 | Accepted, modified | Confirmed at `05:788` (A-14 depends on A-07). D-15: the P2 legs need N-12 and the test repository, seeded with AlphaModule's N-37 zips and more than 30 releases (§7.3 #12). Modified: TASK-129 stays Should, as the template's first dogfood, rather than optional; it has no edge into TASK-123 |
| B7 | N-24 versus the other `App.OnStartup` edits; N-24 AC#2 versus N-34 AC#2 | The startup seam does not precede the features that edit the same code, and N-34 AC#2's headless test is impossible | Partly accepted | The ordering is accepted: D-16 puts N-24 first. The "impossible headless" claim is refuted: `Ribbon/PanelOrdering.cs` is already a Revit-free, headless-tested planner (`PanelOrderingTests.cs`), so N-34 AC#2's check goes into N-24 AC#2's panel plan beside it |
| B8 | §7.2 m-4 sub-streams; N-12, N-11, TASK-125, N-13, N-21, N-04 | Tasks treated as independent edit the same files | Accepted | Confirmed at `UpdateCatalogue.cs:64,100`, `UpdateStaging.cs:100,232,309,468`, `UpdateModulesCommand.cs:146,177`. D-17 orders them; N-11 and N-12 move to P2; TASK-125 runs in P2 after N-07 AC#1 |
| B9 | N-05 AC#5 and N-13 versus TASK-105 AC#9 | CQ-28's row-model seam sat in a Should task after the Must row actions | Accepted, modified | Confirmed at `03:278`. The seam becomes N-13 AC#7 (not an N-05 AC), because N-13 starts earlier in stream (iii); D-18 makes N-05 AC#5, N-15 and TASK-105 AC#9 follow it; Retry stays in TASK-105 |
| B10 | §1 freeze-gate decisions; §7.1; TASK-131 AC#4; §10 | The land-or-defer list omits Bootstrap, MSBuild and config-schema items | Accepted | Same fix as A5 |
| B11 | N-10; N-09; §8.2 V1-10, V1-11 | The 0.9.1 bootstrap hosts the first 1.0 Core; the plan assumed 1.0 bootstrap behaviour, and a binding hazard exists | Accepted, modified | Confirmed at `Bootstrap.cs:37-43`, `CoreStagedUpdate.cs:35-36`, `RadKit.Revit.Core.csproj:54`, `Directory.Build.props:6-11`. N-10 AC#6-8 added (N-10 M → L; Must units 80); N-09 AC#4 and AC#6 updated; §8.2 V1-10 split into (a), (b), (c). Modified: AC#7 allows linked shared source as well as a pinned AssemblyVersion. The hazard stays marked as inferred, not reproduced |
| B12 | §7.1 step 5 | Owner legs on the chain as if CI | Accepted | Same fix as A13 |
| B13 | TASK-035 versus the freeze-gate decisions on N-35, N-36, TASK-086, TASK-087 | The template is built before the SDK-surface calls are made | Accepted | D-22: provisional calls at the end of P1, confirmed at the freeze gate; late items carry their own template and document updates |
| B14 | Graph node T131b versus §7.1 | The graph let the baseline commit before N-40 and TASK-035; a harness package had no publisher | Accepted | Confirmed at `02:454`. D-19 draws N-40 → T131b and T035 → T131b; N-40 AC#5 covers a package |
| B15 | TASK-112 versus TASK-126, N-37, TASK-035 | TASK-112 edits the same deploy target but ran later, with no edges | Accepted, modified | Confirmed at `02:576`, `02:776-782`. D-21: TASK-112 runs in P1 after TASK-126, not with it (one target, one change at a time), with "if landed" edges into N-37 and TASK-035, and joins the freeze-gate list |
| B16 | §1 template-form decision; §7.3; N-39 AC#1 node | The template form gates P1 work but was decided in P2; N39a had no inputs | Accepted | Confirmed at `05:774` (A-01 has no dependency). The decision moves to P0a; D-20 draws N-37 and N-40 into N-39 AC#1 |
| B17 | §7.3 (no clean-VM step) | Three Must legs need a clean VM that the plan first mentions in P4 | Accepted | Confirmed at `00:70-71`, `00:95`. §7.3 #11 provisions it in P1–P2; window 2b dry-runs V1-21 on it |
| B18 | §2 close points for m-4 and m-13 | Both hold RC-time legs, so neither can close before P4 | Accepted | Both now close in P4, once the RC record checks their legs |
| B19 | §7.1 step 1 (P0 sized S) | P0 holds far more than one unit of work | Accepted, modified | Split into P0a (S, on the path: the gating decisions, the fixtures, the P1 tasks) and P0b (M, off the path, beside P1). Modified: the reviewer proposed M or L for P0 as a whole |
| B20 | OD-7 and N-33 timing; OD-11 deadline | An OD-7 upgrade at the rc.1 gate forces a new RC; OD-11 was due after N-09 | Accepted | OD-7's upgrade-or-waive moves to the freeze gate, before window 2c; the waiver record stays at rc.1. OD-11 is due in P0a, before N-09. N-09's ordering tests are plain SemVer and do not depend on the channel |
| B21 | §7.3 repository review | The review before going public may force a history rewrite, which would break cited SHAs | Accepted | The review starts in P1 (§7.3 #8), next to OD-2's identity validation |

**Tally:** 36 challenges. 27 accepted as proposed, 7 accepted with a modification (A2, A8, B6, B9, B11, B15, B19) and 2 partly accepted (A15, B7). None rejected outright. Three pairs were the same finding seen by both reviewers (A3 = B4, A5 = B10, A13 = B12).

## Appendix - register conflict log (CR-01…CR-27)

Reproduced from the scratch task register's conflict log (`task-register.md:241-271`, a session file outside the repository), condensed to one line per conflict. The register numbered them C-01…C-27; this document renames them CR-xx (see Method). "Sources" names the deliverables in conflict. "06 status" says whether this document kept the register's resolution or changed it, with the place where it changed.

| CR | Conflict | Sources | Resolution (register) | 06 status |
|---|---|---|---|---|
| CR-01 | Private `System.*`/`Microsoft.*` dependencies: 02 writes the limitation into TASK-126 (AC#3-4); 01 (X-1, P-A26, P-H05) and 03 (CQ-04) say the prefix delegation is the defect; 04 E-02 excludes "ALC-delegated" assemblies without saying which | 01, 02, 03, 04 | New Must task N-25 fixes the delegation; TASK-126 AC#3-4 reworded so "shared" means what the Default ALC actually serves. If N-25 is declined, record the limitation and give V1-18's acceptance module a dependency outside those prefixes | Kept; owner decision in §1 (N-25 AC#5) |
| CR-02 | Bundle licences and the all-DLL RevitAPI check: 02 files separate gaps (02 G-10, 02 G-11); 04 folds them into TASK-128 (E-04 #2-3) | 02, 04 | Kept separate as N-30 and N-27; TASK-128 depends on both. E-04 #4 goes to N-28; E-04 #1 and #5 stay in TASK-128 | Kept |
| CR-03 | Owner of the BIM-manager distribution guide: 04 E-06 widens TASK-085; 02 C-06 keeps TASK-085 to author documents and gives user and admin documents to 02 G-13 | 02, 04 | N-48 (= 02 G-13) takes E-06 #1 and #3 (V1-39); TASK-085 takes E-06 #2, the author side (V1-40) | Kept (§5) |
| CR-04 | Legacy year-literal `modules-directory`: 04 T-02 proposes a new task; 03 CQ-10 recommends rewriting the former default to `{year}` with a `.bak`; 02 widened TASK-111 to warn by default | 02, 03, 04 | No new task. TASK-111 absorbs T-02 AC#3 (cross-year write refusal) and AC#5 (docs); warn versus rewrite stays the owner decision in TASK-111 AC#1 | Kept; §1 decision row; a rewrite brings a cross-year lock (appendix A6) |
| CR-05 | Swap IOException in an in-session update: 03 CQ-15 tags it Should; 04 T-08 tags it Must | 03, 04 | Must, in N-08 (V1-11's acceptance; `00:168`) | Kept |
| CR-06 | TASK-129's tag: 02 Post-v1; 05 A-14 Should-v1 as the template's first dogfood and the GitHub-channel RC module | 02, 05 | Should-v1 with A-14 folded in; reverts to Post-v1 if the owner picks another public test module | Narrowed by D-15 (appendix B6): stays Should as the dogfood, but no Must leg waits on it; AlphaModule's N-37 zips are the default GitHub-channel module |
| CR-07 | Build-time `module.huml` checks: 02 G-30 tags them Post-v1; 05 P-05/A-06 and 03 CQ-25/CQ-49 were read as tagging named checks Should-v1 (V1-25) | 02, 03, 05 | N-43 Should-v1 for assembly name, entry or command type, SemVer and icon files; the `validate` verb stays Post-v1 in DRAFT-1; RADKIT004 alone is N-42 | **Corrected** (appendix A8): the register misread 05 (05 C-137 made the build checks Post-v1). N-43 is narrowed to the load-time soft-fail; the build checks return to DRAFT-1 unless the owner widens V1-25 (§1) |
| CR-08 | Pulldown theme tracking: 03 CQ-42 says fold into TASK-101; 02 archives TASK-101 as not reproduced | 02, 03 | TASK-101 archived (re-check in TASK-105 AC#6); CQ-42 becomes N-54, a repro-first bug (a different, PushButton-only mechanism) | Kept (§5) |
| CR-09 | `OnRevitStartup(object)`: 01 (P-B09, X-4) asks for an owner decision before the freeze (Must, V1-27); 03 CQ-23 recommends keeping `object` plus a helper (Should) | 01, 03 | The decision is Must in N-34 AC#1, with 03's option as the default; the helper and other ergonomics are Should in N-35 | Kept; N-34 AC#1-2 decided in P0a (D-14) |
| CR-10 | TASK-105's headless claim: 02 expects the Error-to-Active leg to run headless; 03 CQ-06 shows the loader's ribbon statics prevent it until a seam exists | 02, 03 | TASK-105 depends on N-06 (Must); N-04, N-07, N-08, N-15 and N-47 also need N-06 | Kept (§6) |
| CR-11 | Dispatcher safety: 02's TASK-116 text and `rules/updater.md:99-100` treat the UI-thread apply as safe; 03 CQ-01 shows the log path can deadlock | 02, 03 | N-03 (Must) fixes the marshalling and corrects the claims; TASK-116 depends on N-02 and N-03 | Kept (§6) |
| CR-12 | TASK-123 AC numbering: 04 E-03 edits the old ACs; 02 already replaced the text | 02, 04 | 02's six ACs stay; only E-03 #4 (redirect with default headers) is added, as AC#7 | Kept |
| CR-13 | TASK-105's ACs: 04 E-08 was written against a task with no ACs; 02's text is richer | 02, 04 | 02's text stays; only E-08 #5 (replace a parse-error module through Install from file) is added | Kept |
| CR-14 | TASK-116's ACs: 04 E-07's four ACs differ from 02's five | 02, 04 | 02's text, plus E-07 #4 (stall bound versus a large bundle completing) as AC#6 | Kept |
| CR-15 | TASK-142: 02 says Keep; 03 CQ-38 proposes one shared load-and-stage check that would also carry TASK-125 AC#2 | 02, 03 | TASK-142 becomes an Update with CQ-38 as its route; TASK-125 (Must) keeps its own call into `CheckInstallable` | Kept (§4, §6) |
| CR-16 | Removal documentation: 04 T-17 (Should) and 02 G-13 (Must, V1-39) both include the `installation.md` removal steps | 02, 04 | The steps go to N-48 AC#2 (Must), the action to N-15 (Should) | Kept |
| CR-17 | Dependency cycle: 02 makes TASK-035 depend on the module AGENTS.md task; 05 A-08 makes that task depend on the template (A-07) | 02, 05 | Split: N-39 AC#1 (the content) lands first and TASK-035 AC#7 ships it; N-39 AC#2-4 follow TASK-035 and N-37 | Refined: N-39 AC#1 also follows N-37 and N-40 (D-20); AC#4 runs on the RC (appendix A13) |
| CR-18 | Scope of 02 G-01 (Error/Disabled updates, notice/command parity, Core sequencing): 04 splits it into T-04 and T-06 | 02, 04 | 04's split kept: N-01 (planner, same set, stamp) and N-04 (Error/Disabled, sequencing, staged-Core state); 03 CQ-36 merged into N-01 | Kept |
| CR-19 | 02 G-03 covers module and Core rollback in one gap; 04 splits it into T-07 and T-09; 03 CQ-03 proposes one structural fix | 02, 03, 04 | Two tasks: N-07 (module `ApplyTransaction`) and N-09 (Core backup kept until `OnStartup` succeeds); the bootstrap side needs N-10's `CoreHandOff` seam first | Kept |
| CR-20 | RC checklist: 02 G-09 covers every release leg; 04 T-01 covers the update loop and channels | 02, 04 | Merged into N-26: every pending leg in 00 plus T-01's step-level rules | Kept; three T-01 steps restored (appendix A12) |
| CR-21 | 05 P-09/A-16 mixes two tiers in one item | 05 | Split per the one-tag rule (`00:174`): N-31 (prefix reservation, Should, V1-26) and N-28 (anonymous URLs, Must, V1-34) | Kept |
| CR-22 | In-Revit tier fixes: 03 CQ-08 proposes code changes; 02 already places the year-aware test and the 2025 fixture in TASK-110 | 02, 03 | CQ-08's remaining items join TASK-110 as AC#10-12; no new task | Kept |
| CR-23 | TASK-045's tag: 02 tags it Should-v1 but notes a strict reading makes it Post-v1; 03 CQ-26 (Should) adds contract tests for the fakes | 02, 03 | Should-v1, widened with CQ-26; under the strict reading CQ-26's fixes still go in before the freeze | Kept |
| CR-24 | Pre-freeze SDK items carry different tags: CQ-11 and CQ-12 Must; CQ-21, CQ-22, CQ-23, CQ-24, CQ-41 and CQ-48 Should | 03 | Must decisions go to N-34, CQ-11's growth-rule text to TASK-131 AC#7; the Should changes split into N-35 (ergonomics) and N-36 (semantics) | Kept |
| CR-25 | Parity rows tagged Must for frozen surfaces (P-A02, P-A04, P-A08, P-C02, P-C13, P-B04) have no gap of their own | 01 | No new task: listed under TASK-131 (frozen surface) and TASK-085 (manifest reference) | Kept |
| CR-26 | TASK-115: 02 sends it to m-20 or into the update-one task; 04 T-05 redesigns the same button | 02, 04 | Stays Post-v1 in m-20; N-05 AC#7 optionally absorbs it (then archive TASK-115) | Kept (§4, §5) |
| CR-27 | Erratum: 00 cites ACs that 02's rewrites renumber; the register appends ACs to TASK-110, TASK-111, TASK-123, TASK-128, TASK-131, TASK-105, TASK-039 and TASK-116 | 00, 02 | Apply 02's erratum table with the edits; added ACs are appended, so 02's ACs are not renumbered | Modified: "Replace in 02 base" notes where an append would contradict 02 (appendix A10); TASK-125 AC#6 added (appendix A1) |
