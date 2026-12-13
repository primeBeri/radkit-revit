# RAD·kit v1.0 audit - December 2026

**Date:** 2026-12-06 · **Audited commit:** `28d7a08` (master) · **pyRevit reference:** pyRevit v7.1.0, tag
[`v7.1.0.26319+1907`](https://github.com/pyrevitlabs/pyRevit/releases/tag/v7.1.0.26319%2B1907), published
2026-11-15T20:09:37Z · **Status:** proposals only - nothing in the code or backlog was changed (the audit added
only the files in this folder). This folder is the frozen **r0 baseline**; the living plan is
[`docs/roadmap.md`](../../roadmap.md).

## Verdict

Against the proposed v1.0 definition, RAD·kit meets **1 of 33 Must-v1 criteria** (V1-28, the headless quality gates); 4 more are implemented with acceptance pending, **14 are Partly met and 14 are Not met** ([00](00-v1-definition.md#release-criteria)). The foundations are strong: both years build with zero warnings and pass 490/490 headless tests, the updater layer is Revit-free with crash-safe journals and quarantine, per-module collectible-ALC unload works in Revit 2026, and 03 rates architectural fit 4/5 and finds the gap to pyRevit-like ease to be ceremony rather than structure ([03](03-code-quality.md#summary)). Four blocks of work stand between master and 1.0: a safe, complete update loop (update one, Error and Disabled modules, restart-path rollback, no downgrade, never freezing Revit, first install: V1-08…V1-11, V1-13, V1-17, V1-44); the author onramp (template, module AGENTS.md, packaging with private dependencies, author documents: V1-18, V1-21, V1-22, V1-40); release engineering, documents and the 1.x freeze (signing, a public guarded release, an enforced compatibility promise, the 0.9.x upgrade, trust note, licences, user documents: V1-04, V1-27, V1-33, V1-34, V1-37…V1-39, V1-43); and two-year qualification, because nothing has been recorded at runtime on Revit 2025 (V1-01, V1-29, V1-30). The roadmap covers every Must criterion with **38 Must tasks (about 81 relative units)**, runs the critical path through the updater milestone m-4 (about 21 units with four parallel agent streams) and needs at least two release candidates ([06](06-roadmap.md#7-critical-path-to-v10)). The least controllable items are owner-only: a publicly trusted signing certificate, public hosting, and the owner's Revit time on both years.

## Headline numbers

| Measure | Result | Source |
|---|---|---|
| Headless suite (xunit.v3), both years | **490/490 passed per year** (R25 and R26), 0 failed, 0 skipped; build 0 warnings (warnings are errors); `dotnet format` clean. CI run 47655836375 on `28d7a08` green | [03 Test results](03-code-quality.md#test-results) |
| Line coverage, headless, product assemblies | **30.4 %** (2,378 / 7,815 lines). Config 98.6 %, Versioning 94.4 %, Updates 74.1 %; Ribbon 10.9 %, UI 6.3 %, Commands 3.5 %, `App.cs` 0 % | [03 Coverage](03-code-quality.md#coverage) |
| In-Revit tier (NUnit, ricaun.RevitTest) | **12 tests, not run** in this audit. Last recorded pass on Revit 2026 only (2026-12-05, TASK-138, no build or counts recorded); never on 2025; not year-aware (CQ-08) | [03 In-Revit tier](03-code-quality.md#in-revit-tier) |
| v1.0 criteria | 49: **33 Must** (1 Met, 4 implemented with acceptance pending, 14 Partly met, 14 Not met), 15 Should, 1 Post | [00](00-v1-definition.md#release-criteria) |
| pyRevit parity | 116 capabilities: **10 Full, 59 Partial, 26 Missing, 21 Not adopting**; tags 34 Must, 14 Should, 47 Post, 21 n/a; 25 gaps block v1, in 9 themes (01 G-1…G-9) | [01](01-parity-matrix.md#counts-by-status) |
| Backlog triage | 42 open tasks: **3 Keep, 38 Update, 1 Remove** (TASK-101); DRAFT-1 Update. Milestones: 2 Keep, 6 Update, 1 Remove (m-7), 2 new. Tags: 11 Must, 15 Should, 15 Post. **30 v1 gaps with no task** (16 Must; 02 G-01…G-30); 16 hygiene problems | [02](02-backlog-triage.md#summary) |
| Code findings | 58 ranked: **9 High, 26 Medium, 23 Low**; 12 Must-v1 (all 9 High among them), 40 Should-v1, 6 Post-v1 | [03](03-code-quality.md#ranked-findings) |
| Feature rows | 39: update loop 21 (4 Complete, 11 Partial, 6 Missing); distribution 18 (2 Complete, 10 Partial, 6 Missing). Proposed 25 tasks (T-01…T-25) and 9 edits (E-01…E-09) | [04](04-feature-completeness.md#summary) |
| Roadmap tasks | **62 new** (N-01…N-62; N-62, the secret and personal-data scan, was added after the review and already exists as TASK-143); **39 open tasks and DRAFT-1 updated**, 2 kept, **1 removed** (TASK-101; TASK-115 only if N-05 absorbs it). Result: 38 Must (11 existing, 27 new; 16 in m-4), 44 Should, 21 Post plus DRAFT-1. 06 supersedes 02 on two items: TASK-142 Keep → Update (CQ-38 as its route, 06 CR-15) and TASK-129 Post-v1 → Should-v1 (the template's first dogfood, 06 CR-06). Hence 39 updated / 2 kept / 1 removed against 02's 38/3/1, and existing-task tags 11 Must / 16 Should / 14 Post against 02's 11/15/15 | [06](06-roadmap.md#4-updated-tasks) |

## Top 5 risks

1. **A failed update can leave an install worse than before.** The startup reconciler and the bootstrap delete the backup before the new version loads, an in-session `OnRevitStartup` throw is reported as "Updated", no module or Core payload version is compared (so a downgrade is possible), and a failed Core apply is reported only to `bootstrap.log`. *Why it matters:* this breaks the definition's central promise and V1-10/V1-11 (Must). *Evidence:* [00 V1-10, V1-11](00-v1-definition.md#release-criteria); [03 CQ-03](03-code-quality.md#detail-high-findings); [04 R2, R6](04-feature-completeness.md#7-risks); `UpdateStaging.cs:496-504`; `CoreStagedUpdate.cs:91-126,165-168`; `ModuleLoader.cs:362-364`. Planned fix: N-07, N-08, N-09.
2. **Update Modules can freeze Revit, and may deadlock it.** The source check runs sync-over-async on the UI thread with no bound (two 30 s requests per GitHub source; no bound on an unreachable UNC share), then says "up to date" when every source failed; off-UI-thread log writes block on `Dispatcher.Invoke` with no timeout (deadlock unverified at runtime). *Why it matters:* V1-13 (Must, Not met) and the UNC channel V1-15; its acceptance case is a laptop off the network. *Evidence:* [00 V1-13](00-v1-definition.md#release-criteria); [03 CQ-01, CQ-05](03-code-quality.md#ranked-findings); [04 UL-08, R3](04-feature-completeness.md#7-risks); `UpdateModulesCommand.cs:73-76,100-103`; `OutputState.cs:130-137`; `GitHubReleasesSource.cs:49,56,84`. Planned fix: N-02, N-03.
3. **Revit 2025 is unqualified, and legacy install state crosses years.** No 2025 smoke, in-Revit run or update-loop run is recorded; the WPF unload scrubber's private-field reflection has never run on 2025; a pre-TASK-081 year literal made the first 2025.5 session scan, watch and hot-reload the 2026 Modules folder, and nothing migrates or warns. *Why it matters:* half the support matrix (V1-01, V1-29, V1-30) and V1-03/V1-43 (Must); a 2025-only defect would surface late. *Evidence:* [00 V1-01, V1-03, V1-43](00-v1-definition.md#release-criteria); [03 CQ-08, CQ-10](03-code-quality.md#ranked-findings); [04 R1, R13](04-feature-completeness.md#7-risks); `WpfAssemblyCacheScrubber.cs:89-114`; dev machine `config.huml:4` and `radkit-20261206_001.log:4,6,41,77`; TASK-110, TASK-111.
4. **Owner-only external steps can overtake the engineering path.** Only a self-signed development certificate exists, and the public signing routes need external identity validation or web presence; the repository is private with no GitHub release; `release.yml` pushes NuGet packages only, from any ref, with no tests or tag. *Why it matters:* V1-04, V1-16, V1-33 and V1-34 (Must) cannot be Met without them, and only a recorded owner decision can downgrade a Must. *Evidence:* [06 §7.4](06-roadmap.md#74-what-can-move-the-path); [00 V1-04, V1-33, V1-34, OD-1, OD-2](00-v1-definition.md#open-decisions-for-the-owner); `release.yml:11-45`; `Directory.Build.props:67-68`; TASK-114, TASK-128, N-28.
5. **The 1.x freeze would lock in contracts that nothing enforces.** There is no API baseline for removals or changes, no golden HUML corpus and no consumer test of the SDK MSBuild targets; four surface decisions are open (interface growth, panel sharing, `IOutputChannel` semantics, the public mutable manifest); the Bootstrap never self-updates, so every 1.x Core runs under the 1.0 bootstrap's hard-coded contract. *Why it matters:* V1-27 and V1-44 (Must); after 1.0.0 a removal needs a major version, and a Bootstrap fix reaches installs only through a bundle reinstall. *Evidence:* [03 CQ-07, CQ-09, CQ-11, CQ-12, CQ-21, CQ-22](03-code-quality.md#ranked-findings); [00 V1-27, V1-44](00-v1-definition.md#release-criteria); [06 §10](06-roadmap.md#10-post-v1-backlog-11); `Bootstrap.cs:39-43`; `CoreStagedUpdate.cs:35-36`; TASK-131, N-10, N-34.

## Top 5 next actions

1. **Make the P0a decisions and start the long-lead owner items.** Decide OD-1…OD-11 (or accept 00's defaults) and the task-level gates: the template form, N-25's ALC delegation change, N-34 AC#1-2 and TASK-111's warn-or-rewrite. Start the signing identity validation (OD-2) and set the RC certificate deadline. *Owner:* owner-only. *Advances:* every P1 task; V1-04, V1-34. [06 §1](06-roadmap.md#1-decisions-that-gate-the-plan); [06 §7.3 #1-3](06-roadmap.md#73-owner-only-steps-on-the-path).
2. **Preserve the 0.9.1 fixtures, then fix the dev config.** Back up `%APPDATA%\RadKit\Revit` and the `Addins\2025`/`Addins\2026` payloads; tag 97c0d47 under a non-product name; download CI run 42535395749's 0.9.1 bundle before the artefact expires on 2027-02-06; archive AlphaModule zips built against SDK 0.9.1. Only then remove the year literal from the dev `config.huml`. *Owner:* owner-only (an agent can script the backup). *Advances:* the 0.9.1-start legs of V1-02, V1-10, V1-27, V1-43; V1-03. [06 §7.3 #4-5](06-roadmap.md#73-owner-only-steps-on-the-path).
3. **Create the P1 tasks and apply 02's edits through the backlog CLI.** P1 Must tasks with ACs: N-01, N-03, N-06, N-10, N-24, N-25, N-26, N-27, N-29, N-30, N-34, N-37, N-38, N-40 (N-62 already exists as TASK-143); edits to TASK-042, TASK-110, TASK-111, TASK-126, TASK-131. The rest (milestones, m-7 re-home, TASK-101 archive, remaining N-xx including N-39 and P1's Should tasks, hygiene H-05/H-07/H-08/H-09/H-10) follows beside P1 as P0b. *Owner:* agent-doable once the owner approves; milestone description edits need explicit owner approval (02 H-13). *Advances:* task coverage for all 33 Must criteria. [06 §3](06-roadmap.md#3-new-tasks); [02 Task verdicts](02-backlog-triage.md#task-verdicts).
4. **Build the P1 foundations, seams first.** Four m-4 agent streams with file ownership: N-06 (loader ribbon seam) then N-07 (restart-path rollback) is the critical path; beside it N-03 (CQ-01), N-10 (Bootstrap contract), N-24's `CoreStartup` (CQ-02), N-01 (one update plan), N-25 with TASK-126 (ALC prefix delegation and private dependencies, CQ-04), N-40's harness spike and N-26's RC checklist template. *Owner:* agent-doable. *Advances:* V1-06, V1-08, V1-11, V1-13, V1-18, V1-30, V1-44. [06 §7.1](06-roadmap.md#71-the-longest-chain); [06 §7.2](06-roadmap.md#72-near-critical-and-parallel-streams); [03 Summary](03-code-quality.md#summary).
5. **Run smoke window 1 on both years and prepare the owner infrastructure.** Commit a 2025-format sample model (TASK-110 AC#5); run TASK-110 AC#2-4, N-24 AC#5, N-25 AC#4, TASK-126 AC#1, N-03 AC#5 (2026) and TASK-036's overflow smoke, which gives the first recorded Revit 2025 runtime evidence; start the clean VM, the public test repository and the review before going public. *Owner:* owner-only. *Advances:* V1-01, V1-03, V1-24, V1-29; later V1-16 and V1-21 legs. [06 §7.3 #7-12](06-roadmap.md#73-owner-only-steps-on-the-path).

## Decisions needed from the owner

All eleven open decisions gate the plan ([06 §1](06-roadmap.md#1-decisions-that-gate-the-plan); options in [00](00-v1-definition.md#open-decisions-for-the-owner)).

| OD | Decision | Recommended default (00) | Decide by (06) |
|---|---|---|---|
| OD-1 | Make the repo public, and when | Public at the release candidate | P0; execute before the rc.1 dispatch (in P1 if OD-2 = SignPath) |
| OD-2 | Public signing route | Azure Trusted Signing if identity validation is available, else Certum; set an RC deadline | P0, start validation now; fallback recorded at the rc.1 gate |
| OD-3 | Revit 2027 in 1.0? | No: 1.0 = 2025 and 2026; 2027 in 1.1 | P0; TASK-109 AC#1-3 before the API baseline |
| OD-4 | First-install scope | Install from file Must; catalogue list Should | P0, before N-13 |
| OD-5 | Generic HTTPS URL source | Post-v1 | Confirm in P0; latest the freeze gate |
| OD-6 | Organisation-wide sources and policy | Read-only `%PROGRAMDATA%` overlay | P1, before N-19 |
| OD-7 | `Huml.Net 0.2.0-rc.1` in 1.0 | Ship the pinned rc with a recorded waiver if no stable release | Upgrade or waive at the freeze gate; waiver recorded at rc.1 |
| OD-8 | Legacy tags `v1.0`, `v2.0` | Rename to `planning/v1.0`, `planning/v2.0` | P0; execute before going public and before rc.1 |
| OD-9 | Minimum point release and .NET 8 stance | Raise the floor to .5 | P0a |
| OD-10 | RV1-H (m-3) | Split: diagnostics Should, hooks Post | P0 |
| OD-11 | Release-candidate channel | GitHub prereleases plus a path source | P0a, before N-09 |

Also in P0a: the template form (05 A-01), N-25's ALC delegation, N-34 AC#1-2 (`OnRevitStartup(object)`, cross-module panels) and TASK-111's warn-or-rewrite.

## Deliverables

| # | Document | What it holds |
|---|---|---|
| 00 | [v1.0 definition](00-v1-definition.md) | Proposed definition; criteria V1-01…V1-49 with acceptance tests and evidence; platform matrix; out of scope; tagging rules; OD-1…OD-11; post-review errata (06 §9 is the authoritative criterion-to-task map). Final input to 01-06 |
| 01 | [pyRevit parity matrix](01-parity-matrix.md) | 116 pyRevit v7.1.0 capabilities (P-A01…, grouped by area letter A–I) against RAD·kit; v1-blocking gaps; Not adopting reasons; lead areas (L-xx); ease-of-development scorecard |
| 02 | [Backlog triage](02-backlog-triage.md) | A verdict for every open milestone, task and draft, with paste-ready Update text; hygiene problems (H-xx); uncovered gaps (G-01…G-30); erratum for 00 |
| 03 | [Code quality](03-code-quality.md) | Scorecard; test and coverage results; in-Revit tier and TDD health; 58 ranked findings (CQ-xx); strengths; architectural fit; the orchestrator's `test-results.md`, reproduced verbatim in an appendix |
| 04 | [Feature completeness](04-feature-completeness.md) | Traced load/update loop; update-all-or-one UI sketch; UL-xx and DS-xx rows; channels; risks R1…R14; proposed T-xx and E-xx |
| 05 | [Module template and AGENTS.md](05-module-template-and-AGENTS.md) | `dotnet new` template proposal; 28-gotcha catalogue; draft module and RAD·kit AGENTS.md; adoption steps A-01…A-16 |
| 06 | [Roadmap to v1.0](06-roadmap.md) | Gating decisions; milestones; N-01…N-62; updated and removed tasks; dependencies; critical path; RC plan; criteria coverage; Post-v1; register conflict log (CR-01…CR-27) |

## ID legend

IDs are local to the document that defines them, and several prefixes recur with different meanings. A mention
outside the defining document carries its number: 02 G-20 (remove a module) is not 05 gotcha G-20 (one module in two folders).
Appendix review-log IDs (00 A1…/B1…, 04 A…, 06 A1…A15/B1…B21) are likewise local.

| Prefix | Defined in | Meaning |
|---|---|---|
| V1-01…V1-49; OD-1…OD-11; E1…E5 | 00 | v1.0 criteria; open decisions; post-review errata |
| P-A01… (area letter A–I) | 01 | pyRevit capability rows |
| G-1…G-9 (one digit) | 01 | Gap themes that block v1 |
| L-xx; NA-x; X-x | 01 | Where RAD·kit leads; Not adopting reasons; cross-cutting review findings |
| G-01…G-30 (two digits) | 02 | v1 gaps no task covers |
| H-01…H-16; C-01…C-16 | 02 | Hygiene problems; compiler reconciliations of cross-batch conflicts |
| CQ-01…CQ-58 | 03 | Ranked code findings |
| UL-xx; DS-xx; R1…R14; T-01…T-25; E-01…E-09 | 04 | Update-loop rows; distribution rows; risks; proposed tasks; edits to open tasks |
| S-xx; G-01…G-28 (gotchas); P-01…P-10 (platform features); A-01…A-16; R-01…R-21; C-001…C-137 | 05 | Scaffolding map; gotcha catalogue; template prerequisites; adoption steps; drafting challenges; claim checks |
| N-01…N-62; D-01…D-23; CR-01…CR-27 | 06 | New tasks; dependency decisions; register conflicts (renamed from the register's C-01…C-27) |

## How the audit was run

- **Seven read-only workstreams.** 00 re-verified the July route-to-v1 definition against code, backlog, CI, docs, installed Revit builds and RAD·kit logs, and became the final input; 01 mapped a 116-item pyRevit inventory pinned to the tag; 02 triaged in three passes; 03 read the code through five lenses; 04 traced the loop in two sweeps (20 and 18 items); 05 re-verified the scaffolding and drafted the template and AGENTS.md; 06 consolidated every proposal in one register (61 new tasks, 27 conflicts reconciled).
- **Adversarial verification of every deliverable.** 00: 42 challenges from two reviewers (38 accepted, 4 partly). 01: 142 items (121 upheld, 21 downgraded, 0 refuted). 02: 97 items (68 upheld, 29 downgraded, 0 refuted). 03: 64 findings and 48 strengths (findings 43 upheld, 21 downgraded, 0 refuted; merged into 58 rows). 04: 46 challenges (31 upheld, 11 downgraded, 4 refuted). 05: 21 drafting challenges plus 147 claims (130 upheld, 14 downgraded, 3 refuted). 06: 36 challenges from two reviewers (27 accepted, 7 modified, 2 partly, none rejected). Refuted claims were removed; effects not observed at runtime are marked "unverified" or "inferred".
- **Tests run:** CLAUDE.md's standard verification on both years (locked restore, build with warnings as errors, headless suite, format check), with `/p:AppData=<scratchpad>` so nothing was deployed to the live Revit Addins folder; line coverage with dotnet-coverage 18.12 on the R26 binaries ([03](03-code-quality.md#coverage)).
- **Not run:** the in-Revit NUnit tier (12 tests), any manual Revit smoke, the bundle pack and any Revit session. Runtime evidence comes from recorded backlog test logs (doc-005, doc-006) and the dev machine's existing RAD·kit logs.

## README review

This README was checked against its sources after a completeness review of all seven deliverables (2026-12-06).

- **Headline numbers re-counted from the source tables:** 00's V1 table (33 Must: 1 Met, 4 implemented with acceptance pending, 14 Partly met, 14 Not met; 15 Should; 1 Post); 01's Counts by status; 02's tally (`02:310-319`); 03's CQ table (9/26/23 by severity; 12/40/6 by tag); 04's UL and DS rows (21 and 18); 06's N-xx tags (26 Must, 28 Should, 7 Post; 27 Must once the post-review N-62 is added) and §4 Totals. The review-log tallies under "How the audit was run" match each appendix. All matched; the 02-versus-06 difference is explained in the Roadmap tasks row.
- **OD table** checked against 06 §1's "Decide by" column: consistent. **Risk evidence** spot-checked at `UpdateStaging.cs:496-504`, `ModuleLoader.cs:362-364`, `UpdateModulesCommand.cs:73-76`, `OutputState.cs:130-137`, `GitHubReleasesSource.cs:49,84`, `Bootstrap.cs:39-43`, `CoreStagedUpdate.cs:165-168` and `Directory.Build.props:67-68`: each line says what the risk cites.
- **Corrections from the review:** next action 3 now lists every P1 Must task and the H-09/H-10 hygiene items (as 06 §7.3 #2 and #6 now do); the Roadmap tasks row explains where 06 supersedes 02; the ID legend was added. Errata for 00 are at [00 Errata (post-review)](00-v1-definition.md#errata-post-review); the orchestrator's test record is reproduced in [03's appendix](03-code-quality.md#appendix---test-resultsmd-verbatim); the task register's conflict log is in [06's appendix](06-roadmap.md#appendix---register-conflict-log-cr-01cr-27).
