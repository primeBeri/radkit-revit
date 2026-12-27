# RAD·kit roadmap to 1.0 (living document)

**Revision:** r1.3 (P1 starts with three sessions; the order of attack is r1's) · **Current phase:** P1 Foundations (P0b's TASK-149 runs beside it) · **Last updated:** 2026-12-07

This is the one place that says where the project is on the way to 1.0, and how the plan changes. It holds
only what the backlog cannot. The backlog holds the rest.

| What | Where it lives |
|---|---|
| Task state, acceptance criteria, dependencies, **execution order** (ordinals) | The backlog (`backlog …`, CLI only) |
| Phases and gates, the critical path, owner-only steps, the change protocol, the change log | This file |
| Why the plan looks as it does: criteria, evidence, sizing, review logs | [`docs/audit/2026-12/`](audit/2026-12/README.md), the frozen **r0 baseline**. It is never edited; changes since r0 are logged below |
| The scope contract: what 1.0 must deliver | [00, the v1.0 definition](audit/2026-12/00-v1-definition.md) (V1-xx criteria; changing it needs an owner decision) |

`plans/route-to-v1/` (July 2026) is history. Where it differs from this file, this file wins.

## Where am I?

```powershell
pwsh tools/roadmap-status.ps1                       # all of the below, plus unplaced tasks, Must work left and drift
backlog task list -s "In Progress" --plain          # current and paused work; pause comments say where to resume
backlog task list --ready -m <milestone> --plain    # the next task: unblocked, lowest ordinal first
backlog draft list --plain                          # discovered work waiting for triage
backlog task list --needs-feedback                  # questions waiting for the owner
```

`roadmap-status.ps1` is read-only. It shows the current phase (from this file's header), each In Progress task
as active, paused (its latest comment) or asked (a question waits for the owner's answer), the next placed and
ready tasks, the draft inbox, the unplaced tasks, the open `must-v1` tasks per milestone, and the drift measures
since `-Since <date>`.

## Decisions

The owner's decisions are recorded in the backlog (`backlog decision view decision-NNN --plain`): the P0a
decisions (2026-12-06) and the answers to the P0b and placement questions (2026-12-07, "all as recommended").
Where they differ from the r0 baseline in `docs/audit/2026-12/`, the decisions win. P0b applied them to the
tasks. The audit's task names (N-01…N-63) map to task IDs in `backlog doc view doc-007`.

| Decision | Choice | What it changes in the plan |
|---|---|---|
| decision-001 | **No 0.9.x installed base**; 1.0 is the first supported release | V1-43 not applicable; the 0.9.1 legs of V1-10, V1-30 and V1-39, N-10's 0.9.1 legs, N-26 AC#6 and owner step #4 are dropped. TASK-111 reverts to removing the legacy fallback. Its reach is set by decision-017 |
| decision-002 | OD-1: **repo public at the RC** | TASK-143 (N-62) first, then N-28. SignPath becomes possible after 1.0 |
| decision-003 | OD-2: **1.0 ships unsigned**; signing after 1.0 | V1-04 → Post-v1; TASK-114 → Post-v1; N-48 documents the "Always Load" prompt; the signing gate and owner steps #3 and #17 go |
| decision-004 | OD-3: **2025, 2026 and 2027 in 1.0** (against the audit's recommendation) | V1-42 and TASK-109, N-58 → Must; 2027 joins CI, the bundle, every smoke window and the RC; **TASK-109's spike starts P1**; the critical path is re-derived at r1 (below). Guarded by decision-019 |
| decision-005 | OD-4: install from file Must, catalogue list Should | As planned (N-13 Must, N-18 Should) |
| decision-006 | OD-5: generic HTTPS source Post-v1 | As planned (N-60) |
| decision-007 | OD-6: read-only `%PROGRAMDATA%` overlay | As planned (N-19, Should; on the freeze-gate list) |
| decision-008 | OD-7: **Huml.Net (owner-maintained) goes stable before the freeze gate** | A new owner step in P2–P3. N-33 verifies the upgrade, with a waiver as the fallback |
| decision-009 | ~~OD-8: **delete** the tags `v1.0` and `v2.0`~~ | **Superseded by decision-021:** the public repository starts with no tags, and the old tags stay in the private archive |
| decision-010 | OD-9: **the floor is the .NET 10 runtime** (2025.5+, 2026.5+, 2027) and tracks Autodesk's .NET LTS moves | The TFM is `net10.0-windows` on every year, except the Bootstrap on 2025 and 2026 (decision-023; on the freeze-gate list) |
| decision-011 | OD-10: split m-3 | Diagnostics Should, hooks Post-v1 |
| decision-012 | OD-11: RCs as prereleases plus a path source | As planned (public test repository) |
| decision-013 | Template: `dotnet new` package `RadKit.Revit.Templates` | As planned (TASK-035) |
| decision-014 | ~~N-25: accept the ALC delegation change~~ | **Superseded by decision-024** (TASK-220) |
| decision-015 | N-34 AC#1: keep `OnRevitStartup(object)` and add a helper | The helper is in N-34 AC#1, a Must task (P0b answer 5); N-35's samples use it |
| decision-016 | N-34 AC#2: forbid cross-module panel sharing | As planned (N-24 AC#2) |
| decision-017 | decision-001's reach | V1-03's year-literal leg goes (the owner fixes the dev config by hand). TASK-131's 0.9.1-built AlphaModule check and N-10's Bootstrap binding rule (AC#6) stay |
| decision-018 | **A code task is Done without waiting for its manual Revit legs** | Manual legs are smoke-window legs listed in N-26's checklist; a failing leg becomes a draft. Keeps the r1 best case at about 23 units, not 25–26 |
| decision-019 | **Tripwire on decision-004** | A worst-case report from TASK-109 (a Core and loader rework, or a broken 1.x surface) triggers an owner review of decision-004 before the rework starts, with 2027 in 1.1 on the table |
| decision-020 | The RC test matrix | Each RC runs the latest point release of every year plus one year's floor, rotating; every floor is run at least once before 1.0.0 |
| decision-021 | **Go public as a fresh repository seeded from a snapshot**; keep the history private | No history rewrite. At going public, the private repository is renamed and archived, and a new public `primeBeri/radkit-revit` gets one commit of the files owner step #8 selects, under the owner's GitHub noreply address. TASK-143 AC#7 scans the seed, not the history; TASK-148 AC#1 seeds the repository; TASK-128 AC#6 starts with no tags. Supersedes decision-009; amends decision-002 and 06 D-23 |
| decision-022 | **TASK-109's verdict: the best case.** 1.0 runs in Revit's default add-in context on every year; 2027's native isolation is post-1.0 (TASK-218) | decision-019 is not triggered. TASK-165 makes the Bootstrap load Core into its own load context, with a scoped sibling resolver (freeze-gate list). TASK-181 reads 'already loaded' as the Default ALC's own assemblies and checks versions. TASK-154 AC#1 is met by the decision |
| decision-023 | **`net10.0-windows` for every year**, except the Bootstrap on 2025 and 2026 (net8, with a floor message); the 2027 build matrix | TASK-155 switches the TFM, pins 2027 at 2027.0.x and adds R27; TASK-165 adds the Bootstrap's floor check. Both TFMs are on the freeze-gate list. Module projects retarget to net10 |
| decision-024 | **A module's own copies load privately, except the contract and Revit's .NET platform** (TASK-220; supersedes decision-014) | The loader no longer reads what Default holds; `ContractSurfaceTests` keeps the shared surface inside contract plus platform. TASK-085 AC#3 documents it |

## Phases and gates

Sizes are relative units from 06 (S = 1, M = 2, L = 3). The phase bands give the ordinal range for tasks
placed in each phase (see [Execution order](#execution-order)).

| Phase | Ordinal band | Ends when (gate) | Detail |
|---|---|---|---|
| **P0a** Decide | 10000-14999 | ~~OD-1…OD-11 and the task-level decisions are recorded~~ (decision-001…020); ~~TASK-144's controls are in place~~ (PR #27); ~~the order of attack is agreed~~ (**r1**, below); ~~the P1 tasks exist with their ACs~~ (P0b). **Passed 2026-12-07** (change log, r1.1); the review before going public moved to the P1 gate | [06 §1](audit/2026-12/06-roadmap.md#1-decisions-that-gate-the-plan) |
| **P0b** Apply | 15000-19999 | ~~The rest of 02 and 06 is applied through the CLI~~: done 2026-12-07 in six batches, one commit each; all 105 open tasks placed. Left in the band: N-29's bug bar (TASK-149) | [06 §7.3 #6](audit/2026-12/06-roadmap.md#73-owner-only-steps-on-the-path) |
| **P1** Foundations | 20000-29999 | TASK-109's 2027 spike has reported first (isolation, runtime, TFM; decision-019 applies to a worst case). Seams: N-06, N-03, N-10, N-24's `CoreStartup` and N-01 are Done, with N-34's decisions, N-25 with TASK-126, N-63's 2027 build axis, N-40's spike and N-26's checklist template. Smoke window 1 has run on all three years. The provisional freeze-gate calls are made. The review before going public has started (owner step #8), after TASK-143's PR check (06 D-23) | [06 §1](audit/2026-12/06-roadmap.md#1-decisions-that-gate-the-plan) |
| **P2** Build | 30000-39999 | Every Must code task, including N-58's 2027 support, is Done with headless tests; smoke windows 2a and 2b have run on all three years; the clean VM and the public test repository are ready | |
| **P3** Freeze and document | 40000-49999 | Huml.Net is stable and adopted (decision-008); smoke window 2c has run; the freeze gate has passed (TASK-131 baseline committed); documents drafted; public hosting ready (no signing gate: decision-003) | [06 §8.1](audit/2026-12/06-roadmap.md#81-before-rc1-entry-gates) |
| **P4** Release candidates | 50000-59999 | rc.1…rc.N recorded in N-26 on all three years; 1.0.0 tagged | [06 §8](audit/2026-12/06-roadmap.md#8-release-candidate-plan) |
| **1.1 and later** | 90000-99999 | Planned at the 1.0 retrospective | [06 §10](audit/2026-12/06-roadmap.md#10-post-v1-backlog-11) |

**Smoke windows (decision-018).** A code task closes on merged code with headless tests. Its manual Revit legs are
listed in N-26's checklist ([`docs/release/rc-checklist.md`](release/rc-checklist.md), TASK-146) and run in the next window (1 in P1, 2a and 2b in P2, 2c in P3), on all
three years. A failing leg becomes a draft ("Found while: smoke window N"), and a release threat goes to the owner
at once. Claude runs the legs itself on every installed year (launch Revit, logs, rvt-mcp); the owner runs only
the legs that need human eyes or hands, listed in their local `MANUAL-CHECKS.md`.

## Critical path and streams (r1)

Units as in 06 (S = 1, M = 2, L = 3); [n] is the cumulative unit at which a step ends. A task unblocks its
dependants when its code is merged; its manual legs run in the next smoke window (decision-018). The method
and r0's figures are in [06 §7](audit/2026-12/06-roadmap.md#7-critical-path-to-v10); r1 applies decision-001…020 to it.

| Case | 1.0.0 at | What sets it |
|---|---|---|
| r0, without 2027 | about 21 | The m-4 module lifecycle chain |
| **r1 best** | **about 23** | The same code chain, still ending at [12]. The extra 2 units are owner Revit time on a third year: window 2c takes 3, the RC record 4 |
| r1 middle | about 24 | 2027 needs its own `net10.0-windows` axis: the template and TASK-131's baseline grow, and the author onramp sets the date |
| r1 worst | about 29 | TASK-109 overruns, and 2027's isolation forces a Core and loader rework ahead of N-07, N-25 and N-10. **decision-019:** the owner reviews decision-004 first |

**Critical path (r1 best case):** P0a [1] → N-06 (TASK-161) ∥ N-24 (TASK-145) [3] → N-07 (TASK-162) [6] →
N-04 (TASK-159) [9] → N-05 (TASK-160) [12] → smoke window 2c [15] → rc.1 [16] → RC record [20] → rc.2 [22] →
1.0.0 [23].

**Co-critical, 0 slack: the author onramp.** TASK-109 [3] → N-25 (TASK-181) [5] → N-37 (TASK-182) [7] →
TASK-035 [10] → N-39 (TASK-183) AC#2 [11] → freeze gate [12]. The Huml.Net upgrade (decision-008) puts the
freeze gate before window 2c, and the spike now sits in front of N-25. **TASK-109 reports AC#1-2 first** (the
isolation verdict and the decision-014 check), which can win one unit back.

**One unknown accounts for the gap between 23 and 29:** whether 2027's native add-in isolation moves Core, and with it
the SDK, Wpf.Ui and Toolkit, out of the default load context. That would break the type identity modules rely on,
or the collectible module contexts' unload. TASK-109 AC#1 answers it.

| Stream | Chain (r1, best case) | Slack | Owns |
|---|---|---|---|
| m-4 (ii) module lifecycle | N-06 ∥ N-24 → N-07 → N-04 → N-05 (AC#5 last, after N-13 AC#7) | **0 (critical)** | `ModuleLoader`, restart path, Updates command and window |
| Author onramp (m-13) | TASK-126 while the spike runs; N-25 after TASK-109 → N-37 → TASK-035 → N-39 AC#2 → freeze gate. N-40's spike on day one | **0 (co-critical)** | `ModuleLoadContext`, SDK build targets, template |
| Revit 2027 (decision-004) | TASK-109 (spike) → N-63 (TASK-155), the build axis, needed by about [5]; N-58 (TASK-154), the isolation work and 2027 smokes, after both | N-63: 0–1. N-58: about 6 before the freeze gate | R27 configurations and lockfiles; the 2027 isolation decision |
| m-4 (i) catalogue and check | N-03 (TASK-158); N-24 → N-01 (TASK-156) → N-02 (TASK-157) → N-12 (TASK-167) | 1 | `UpdateCatalogue`, sources, the planner |
| m-4 (iii) Core, then install from file | N-38 (TASK-169) and N-13 AC#7 during the spike → N-10 (TASK-165) → N-09 (TASK-164) → N-13 (TASK-168) | 2 | Bootstrap, `CoreHandOff`, Core staging, Module Management |
| m-4 (iv) staging gate and in-session rollback | after N-07: TASK-125 → N-11 (TASK-166) → N-08 (TASK-163) | 1 | `CheckInstallable`, in-session update path |
| Release and runtime (m-18) | N-24 first; then N-34 (TASK-150), N-27 (TASK-147), N-26's template (TASK-146), TASK-143, TASK-131, TASK-128; TASK-110 (owner legs) | 2+ before window 2c; 4+ for TASK-128 before rc.1 | `App` and `CoreStartup`, config, CI guards, release workflow |
| Docs and legal (RV1-I, m-22) | N-30 (TASK-194) and TASK-042 in P1; N-48 (TASK-195) after N-09; TASK-085 after TASK-035 | 7 | Documents |
| Owner, external | TASK-143 → the review chooses the seed → N-28 (TASK-148) seeds the public repository (decision-021); Huml.Net stable → N-33 (TASK-153) before the freeze gate; smoke windows 1, 2a, 2b, 2c on three years | Large, but the windows are on the path | |

**Shared files.** `.github/workflows/ci.yml` and `tools/pack-bundle.ps1` are touched in P1 by N-63 (the 2027 axis)
and by the Release stream: N-27's per-DLL check, N-32's CI guards, **TASK-143** (AC#1, a `secrets` job in `ci.yml`)
and **N-30** (TASK-194 AC#2, `pack-bundle.ps1` copies the licence files). N-63 lands first; the other four start
after it merges or rebase onto it. `App.OnStartup` changes land on N-24's `CoreStartup` (06 D-16).

**Staffing.** Day one of P1 has six streams with work: m-4 (i), (ii) and (iii), Author, Release (N-24 first)
and **Revit 2027, with its own agent** (placement answer P2). (iv) starts after N-07, and Docs is light. The
limit is how many parallel sessions the owner supervises. With fewer agents, the streams with the most slack
wait first: Docs (7), then (iii) and Release after N-24 (2). Never delay N-24 or TASK-126 for the spike: that
moves the path by 2.

**P1 with three sessions (r1.3).** The owner started P1 with three sessions. Each one works its queue in
order, taking the next ready task when the one ahead is blocked:

| Session | Streams | Queue |
|---|---|---|
| **S1** | m-4 (ii), critical | **TASK-161** (N-06) → TASK-162 (N-07, after TASK-145) → TASK-159 (N-04) → TASK-160 (N-05). If TASK-145 has not merged when TASK-161 does: TASK-158 (N-03), then TASK-149 |
| **S2** | Revit 2027 spike and the author onramp, co-critical | **TASK-109** (AC#1-2 reported first), with **TASK-126** filling the owner-Revit waits, so the spike never delays it → TASK-184 (N-40's spike) → TASK-181 (N-25, after TASK-109) → TASK-182 (N-37, after TASK-155) → TASK-035 → TASK-183 AC#2. Later TASK-154 (N-58) |
| **S3** | N-24, then the shared files and Release | **TASK-145** (N-24, nothing ahead of it) → **TASK-155** (N-63, by about [5]) → after TASK-155 merges, TASK-147 (N-27), TASK-152 (N-32), TASK-143 and TASK-194 (N-30). Between them: TASK-150 (N-34), TASK-146 (N-26's template, before smoke window 1), and m-4 (i), TASK-156 → TASK-157 → TASK-167, ahead of Release's slack-2 work |

- **N-63 (TASK-155) moves from the 2027 stream to S3.** In S2 it would queue behind the spike → N-25 chain,
  which has no slack, so one of them would slip. In S3, one session makes every P1 edit to `ci.yml` and
  `pack-bundle.ps1`, so the shared-files rule above holds without any coordination. Fallback: if TASK-145
  runs late, S2 takes TASK-155 while the spike waits on the owner.
- **Waiting first**, per the staffing advice: Docs (TASK-042), then m-4 (iii) (TASK-169 and TASK-168 AC#7, then
  TASK-165 → TASK-164 → TASK-168 after TASK-109).
- **m-4 (iv)** (TASK-125 → TASK-166 → TASK-163) opens after N-07 and goes to the first free session. It edits
  `ModuleLoader.UpdateModule`, so it coordinates with S1.

## Owner steps

Tick these off as they happen; the detail and the reasons are in
[06 §7.3](audit/2026-12/06-roadmap.md#73-owner-only-steps-on-the-path).

- **P0a**
  - [x] #1 Decide OD-1…OD-11 and the task-level decisions: recorded as decision-001…016 (2026-12-06)
  - [x] #2 Approve the P1 tasks and their ACs: the P0b and placement answers, "all as recommended" (2026-12-07; decision-017…020)
  - ~~#3 Start signing identity validation~~: not needed for 1.0 (decision-003)
  - ~~#4 Preserve the 0.9.1 fixtures~~: no installed base (decision-001)
  - [x] #5 Fix this machine's `config.huml` year literal by hand before any 2025 run (`modules-directory` → `{year}`; done 2026-12-07)
  - [x] Review and merge TASK-144's PR (PR #27, merged 2026-12-07)
  - [x] Agree the order of attack and publish **r1** (2026-12-07; the owner delegated the session)
  - [x] Review and merge the P0b PR (PR #28, merged 2026-12-07), then hold the **P0 gate review**: passed 2026-12-07 (r1.1)
- **P0b**
  - [x] #6 Approve each batch of the backlog rewrite: approved with the answers and applied on the owner's behalf (2026-12-07)
- **P1**
  - [x] #7 Commit a 2025-format sample model (2026-12-07, TASK-110 AC#5; the in-Revit tier passes 12/12 on 2025 and 2026)
  - [ ] #8 Start the review before going public, with N-62's PR check (TASK-143) required first (a P1 gate condition since r1.1). It chooses the files that seed the public repository (decision-021)
  - [ ] #9 Decide N-34 AC#3 after N-40's spike, and make the provisional freeze-gate calls
  - [x] When TASK-109 reports: if it is the worst case, review decision-004 before any rework starts (decision-019). **Reported 2026-12-08: the best case** (decision-022), so no review is needed
  - [ ] #10 Run smoke window 1 on all three years (decision-018: it carries the code tasks' manual legs)
  - [ ] #11 Provision the clean VM with Revit 2025.5, 2026.5 and 2027
  - [ ] #12 Create the public test repository
- **P2–P3**
  - [ ] Publish a stable Huml.Net and upgrade RAD·kit to it before the freeze gate (decision-008)
  - ~~Delete the tags `v1.0` and `v2.0` before going public~~: the public repository starts without them (decision-021)
- **P2 to P4:** #13-#22 in 06 §7.3 (smoke windows 2a-2c, the freeze-gate decisions, going public, the rc dispatches and the release decision), on all three years. #17 (the certificate) is dropped by decision-003

## How the plan changes

These rules exist so that new work is neither lost nor allowed to pull the project off course.
TASK-144 builds them into the agents' skills.

### 1. Capture, don't chase

Anything found during a task (a bug, an idea, a gap) is captured within a minute as a **draft**, and work
returns to the current task:

```powershell
backlog draft create "<title>" -d "Found while: TASK-xxx. <what was seen, with file:line or log evidence>"
```

Drafts stay off the board and outside milestones, so they do not distort the plan. `backlog draft list`
means they are not forgotten.

### 2. The three-way rule

| The discovered work… | Then |
|---|---|
| **(a) blocks the current task's acceptance criteria** | It is part of the job: add an AC, or create a dependency task, and do it now. Not drift |
| **(b) threatens the release**: data loss, a startup crash, a security or privacy leak, or a criterion that was Met is broken | Create a High task in Bug Fixes (m-19) and ask the owner straight away whether it interrupts. If it does, pause the current task (rule 3) |
| **(c) is anything else** | A draft (rule 1). Never fixed on the current branch |

### 3. Pausing leaves a return point

An interrupted task stays **In Progress** with a comment:

```powershell
backlog task edit TASK-xxx --comment "Paused for TASK-yyy at <step>; resume from <point>"
```

Each stream has at most two In Progress tasks: the current one and one paused one. Rejoining the plan means
reading the In Progress list. On resuming, add `--comment "Resumed from <point>"`: the status command treats
a task whose latest comment is a pause as paused.

### 4. Decide only at fixed points

- **At the end of each task** (in Radberi-FinishingDevelopmentBranch): triage the drafts it produced, while they are
  fresh. A draft becomes 1.0 work only if a 1.0 user would meet the defect, a Must task needs it, or the owner asked
  for it (decision-035). Promote it with a milestone, a type, a tier label, an ordinal and its dependencies, move it
  to Ideas, or archive it with a reason. Then check that the diff stays within the task's scope.
- **At each phase gate:** a review covering what is done, what slipped, whether the inbox is empty, whether the
  critical path has moved, and the drift measures. Record it in the change log. **The order changes only at
  these two points.** Take the drift measures (`pwsh tools/roadmap-status.ps1 -Since <last gate>`) *before*
  the backlog tidy: archived tasks drop out of the count.

### 5. The scope test

- A task is **must-v1** only if it traces to a Must criterion in 00. Adding or changing a criterion is a
  recorded owner decision (`backlog decision create`).
- Everything else is should-v1 or post-v1. **Should work never displaces Must work on the critical path.**
- Process tasks such as TASK-144 trace to no criterion and are not counted in the totals.

### Execution order

- **Ordinals** give the one execution order. A task placed in a phase gets an ordinal in that phase's band
  (table above), in steps of 100, so new work slots in without renumbering; to slot a task in between, halve
  the gap (N-58 at 20650, after N-63 at 20600). Within a band: the critical path first, then Must, then Should.
- **A task is placed when it has exactly one tier label and an ordinal in a band.** The ordinal alone cannot
  mark placement: the pre-roadmap ordinals (4000-137000, in creation order) overlap the bands, and the CLI's
  default for a new task is the highest ordinal + 1000 (TASK-144 AC#5, measured 2026-12-06). P0b re-banded
  every open task (2026-12-07), so give every new task an explicit `--ordinal`.
- **Tier labels** (`must-v1`, `should-v1`, `post-v1`; one per open task, applied in P0b) make the remaining
  Must work a query: `backlog task list --labels must-v1 -m <milestone> --plain`. Process tasks such as
  TASK-144 carry `should-v1`.

### Drift measures (recorded at each gate)

| Gate | Planned tasks finished | Unplanned tasks finished | Unplanned share | Drafts waiting | Must tasks left |
|---|---|---|---|---|---|
| P0 baseline (2026-12-07, before P0b's batch 3) | 0 | 0 | 0 % | 0 | 39 after placement (38 at r0: TASK-114 and TASK-111 left Must; TASK-109, N-58 and N-63 joined) |
| P0 gate (2026-12-07) | 0 | 0 | 0 % | 0 | 39 |

If the unplanned share goes above about 20 %, discuss it at that gate rather than letting it accumulate.

## Change log

| Rev | Date | Change | Effect on the path |
|---|---|---|---|
| r0 | 2026-12-06 | Created from the 2026-12 audit (06 is the baseline). Added N-62 → **TASK-143** (secret and personal-data scan, Must-v1, m-18) and the process task **TASK-144** (these controls, P0, ordinal 10100). TASK-143 is placed at r1 | None: N-62 is off the critical path (S, one edge into N-28, D-23) |
| r0.1 | 2026-12-06 | P0a decisions recorded as **decision-001…016** (see [Decisions](#decisions)). The main changes: no 0.9.x installed base; 1.0 unsigned; **Revit 2027 in 1.0**; Huml.Net stable before the freeze gate; legacy tags deleted; the floor is the .NET 10 runtime | **Changed:** TASK-109's spike starts P1 and N-58 joins the Must work, so the r0 path no longer holds and r1 re-derives it. Signing leaves the path; the 0.9.1 legs and N-10 AC#6-8 go |
| r0.2 | 2026-12-06 | TASK-144: the change protocol is built into `Radberi-BacklogMd`, `Radberi-PlanExecute` and `Radberi-FinishingDevelopmentBranch`; tier labels added to the backlog config; `tools/roadmap-status.ps1` added. Measured: the default ordinal is the highest + 1000 and the old ordinals overlap the bands, so **placement = one tier label + an in-band ordinal** | None |
| r1 | 2026-12-07 | **The order of attack.** The owner answered the P0b and placement questions "all as recommended" (decision-017…020) and delegated the batch approvals and this revision. P0b applied in six batches: RV1-I (m-22) created and m-7 retired; 62 new tasks, TASK-145…206 (N-01…N-61, plus **N-63**, N-58's 2027 build axis split out); 38 tasks rewritten; dependencies set; **all 105 open tasks placed** (must-v1 39, should-v1 45, post-v1 21). Manual Revit legs become smoke-window legs (decision-018). The helper of decision-015 moves to N-34. The P1 gate loses TASK-111 and gains N-63 | **Re-derived with 2027:** about 23 units at best (the code chain still ends at [12]), 24 in the middle case, 29 at worst. The author onramp is co-critical with 0 slack. decision-019 puts a tripwire on the worst case. Without decision-018, the best case would be 25–26 |
| r1.1 | 2026-12-07 | **The P0 gate review** (TASK-144 AC#8). Done: decision-001…020, the drift controls (PR #27), P0b and r1 (PR #28), owner steps #1, #2, #5 and #6. Slipped: nothing. Inbox: empty (DRAFT-1 is an older draft that already has a milestone). Drift since the baseline: 0 planned and 0 unplanned tasks finished, 0 drafts waiting, 39 Must left (table above). **Gate amended by the owner:** "the review before going public has started" (owner step #8) moves from the P0a gate to the P1 gate, where 06 puts it (OD-1, §7.3 #8), after TASK-143's PR check (D-23). It was a P0a condition only as a long-lead item for signing, which decision-003 removed. **The gate passed and P1 starts.** The tidy then archived the 38 Done tasks, TASK-144 among them | None: public hosting has large slack. The path is r1's, about 23 units at best, with P0a's [1] spent |
| r1.2 | 2026-12-07 | **decision-021: go public from a snapshot.** A check of history for the old Autodesk-derived `sample.rvt` (DRAFT-002) also found the owner's Windows username in 26 commits and personal commit identities. A rewrite would renumber 181 of 372 commits and still leave the old objects in 26 PR refs on GitHub. Instead, the public repository will be a fresh one seeded from the reviewed files, and the private one is archived. TASK-143 AC#7, TASK-148 AC#1 and TASK-128 AC#6 rewritten (indexes kept); decision-009 superseded; DRAFT-002 resolved | None: public hosting has large slack, and the seed replaces the tag deletion and the history scan |
| r1.3 | 2026-12-07 | **P1 starts with three sessions** (owner-approved, [P1 with three sessions](#critical-path-and-streams-r1)). The shared-files rule now also covers TASK-143 (AC#1 edits `ci.yml`) and N-30 (TASK-194 AC#2 edits `pack-bundle.ps1`): both start after N-63. N-63 moves from the 2027 stream to the session that runs N-24 and the Release work, so a single session makes every P1 edit to those two files. No ordinals change | None in the best case. N-63 is due by about [5] after N-24 ends at [3]; if N-24 runs late, the spike's session takes N-63 instead |
