# 02 — Backlog triage: every open milestone, task and draft

**Date:** 2026-12-06 · **Audited commit:** `28d7a08` (master) · **Status:** audit finding, proposals only

**Method.** Three triage passes ran: (1) the route-to-v1 milestones m-3, m-4, m-13 and m-18; (2) the documentation, bug and idea milestones m-7, m-19 and m-21; (3) the Post-v1 milestones m-5 and m-6, the archived milestones m-15 and m-16 that still hold open tasks, the tasks with no milestone, and DRAFT-1. Each pass re-read every open task with `backlog task view`, opened each milestone file and read the code, rule, doc and git lines its verdicts cite. Each item was then tagged against the v1.0 definition, `docs/audit/2026-12/00-v1-definition.md`, which is final input. A skeptic pass per batch re-opened every task and cited line and challenged all 97 items (verdicts, proposed text and gaps). Result: 68 Upheld, 29 Downgraded, 0 Refuted.

- **Corrections.** Downgraded items appear in their corrected form. Nothing was refuted, so nothing was dropped on that ground.
- **Reconciliation.** Where the batches disagreed (TASK-100's home, the documentation milestone, duplicated gaps, the V1-35 split), the compiler reconciled them. Each reconciliation is logged as C-xx in the appendix.
- **Compiler checks.** The compiler re-ran `backlog task list`, `backlog milestone list --show-completed`, `backlog draft list` and `backlog milestone --help` (plus `remove --help` and `add --help`). It spot-checked these cited lines:
  - every milestone description line (`:8`) and `ModuleManagementDialog.cs:20-21`;
  - `UpdateStaging.cs:465-467,496-504`;
  - `.claude/rules/build.md:66-68,78` and `.claude/rules/updater.md:64,99`;
  - doc-005 line 48, `versioning.md:87-89` and `.claude/skills/Radberi-BacklogMd/SKILL.md:79-100`;
  - `HISTORY.md:11` and the Definition of Done of TASK-6, 8, 036, 101 and 111.
- **Tallies.** Where a batch summary's tally disagreed with its itemised verdicts, the itemised verdicts are used (C-13).
- **Read-only.** No backlog item, file or milestone was changed.

**Sources and baselines.**
- Backlog CLI state on 2026-12-06: 41 To Do, 1 In Progress, 42 Done, 1 draft, 9 active and 1 completed milestone. Archived milestones were read from `backlog/archive/`.
- `docs/audit/2026-12/00-v1-definition.md`, for the V1-xx criteria, OD-x decisions and tagging rules (00:163-175).
- `.claude/skills/Radberi-BacklogMd/SKILL.md` and `HISTORY.md` (milestone rules) and `backlog/config.yml:5` (Definition of Done defaults).
- The pyRevit v7.1.0 capability inventory (P-xx IDs), with URLs as cited.
- Baselines, re-verified rather than copied: `plans/route-to-v1/00-04` (2026-07-02), `.Analysis/Review_20260621*.md` (git-ignored) and `docs/planning/2026-06-13-pyrevit-feature-review.md`.

**Path abbreviations used in tables:**
- `Core/` = `src/RadKit.Revit.Core/`
- `SDK/` = `src/RadKit.Revit.SDK/`
- `Testing/` = `src/RadKit.Revit.SDK.Testing/`
- `Boot/` = `src/RadKit.Revit.Bootstrap/`
- `IT/` = `src/RadKit.Revit.SDK.IntegrationTests/`
- `rules/` = `.claude/rules/`
- `skill/` = `.claude/skills/Radberi-BacklogMd/`
- `spec` = `docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md`
- `00` = `docs/audit/2026-12/00-v1-definition.md`
- `doc-002` = `backlog/docs/testing/rv1-b-manual-log/doc-002 - RV1-B-Manual-Tests-Actions-Log.md`
- `doc-005` = `backlog/docs/testing/rv1-e-manual-log/doc-005 - RV1-E-Manual-Tests-Actions-Log.md`
- `sources-decision` = `docs/decisions/2026-07-05-update-sources-model.md`

## Summary

- **Coverage is complete.** The triage covers all 42 open tasks (41 To Do plus TASK-036 In Progress), the 9 active milestones, the 2 archived milestones still holding open tasks (m-15, m-16), DRAFT-1 and the completed rolling milestone m-20. Nothing is missing.
- **Verdicts.**
  - Tasks: 3 Keep, 38 Update and 1 Remove (TASK-101, archived as not reproducible). DRAFT-1 is Update.
  - Active milestones: 2 Keep, 6 Update and 1 Remove (m-7). The archived m-15 and m-16 stay archived once their orphan tasks are re-homed. m-20 is Keep.
  - Two new milestones are proposed: `RV1-I — 1.0 Documentation & Legal` and a Post-v1 `1.1 — Revit 2027`.
- **v1 tags.** 11 open tasks are Must-v1, 15 Should-v1 and 15 Post-v1, and 1 is archived.
  - **Wrong milestone:** four Must tasks sat in the wrong place. TASK-114 (signing) was in the updater milestone. TASK-042 (trust note) was in a Post-v1 milestone. TASK-111 (0.9.x state migration) was in M-Docs. TASK-125 needed splitting.
  - **Priority below tier:** ten Must tasks are rated Low or Medium.
- **The backlog under-covers v1.** 30 gaps have no task: 16 Must-v1, 11 Should-v1 and 3 Post-v1. They include four unfiled bugs in shipped updater behaviour:
  - no rollback on the restart path (V1-11);
  - Error and Disabled modules are never updated (V1-08);
  - no guard against a Core downgrade (V1-10);
  - the GitHub source fetches the release list twice (V1-16).

  They also include update one (V1-09), install from a zip (V1-17), module packaging (V1-18), the module AGENTS.md (V1-22), the Bootstrap-to-Core contract (V1-44) and the release-candidate record (V1-30).
- **Task scopes are too narrow for their criteria.**
  - TASK-131 catches only additions in a patch release (V1-27).
  - TASK-128 pushes NuGet only (V1-33).
  - TASK-035 has no R25, packaging or AGENTS.md (V1-21).
  - TASK-085 has no manifest reference (V1-40).
  - TASK-123 rests on the false premise that unauthenticated 304s are free (V1-16).
  - TASK-108 covers the gates only (V1-41).

  The proposed text widens each one to its acceptance test in 00.
- **Hygiene problems.**
  - Milestones: 6 tasks have no milestone and 2 sit under archived milestones.
  - Missing criteria: 8 tasks have no acceptance criteria, and 2 have no Definition of Done.
  - TASK-036 is In Progress at 0/4 ACs although it is merged (`ee76daf`).
  - 31 tasks carry the obsolete "log against M-Docs" DoD item.
  - TASK-125 and TASK-126 carry the malformed label `route-to-v1 dx`.
  - 6 bugs are not typed `bug`.
  - The M-Docs/Mop-up overlap recorded at adoption was never tidied.
  - The CLI reports m-20 as Completed although it is a rolling milestone.
- **Applying the triage needs the owner.**
  - The six milestone description updates have no CLI verb (`rename` changes only the title).
  - Several verdicts hinge on OD-1, OD-2, OD-4, OD-6, OD-7, OD-9 and OD-10.
  - Renumbered acceptance criteria leave stale references in 00; see the erratum table.

## Coverage check

| Population | Expected (brief or CLI) | Triaged here | Missing |
|---|---|---|---|
| Open tasks, To Do | 41 (`backlog task list --plain`) | 41 | none |
| Open tasks, In Progress | 1 (TASK-036) | 1 | none |
| Active milestones | 9: m-3, m-4, m-5, m-6, m-7, m-13, m-18, m-19, m-21 (`backlog milestone list --show-completed --plain`) | 9 | none |
| Archived milestones holding open tasks | m-15 (TASK-036), m-16 (TASK-105) | 2 | none |
| Drafts | DRAFT-1 (`backlog draft list --plain`) | 1 | none |
| Completed rolling milestone | m-20 Mop-up, 10/10 (not in the brief; receives four tasks below) | 1 (added) | n/a |

Of the 42 open tasks, batch 1 covers 15, batch 2 covers 15 and batch 3 covers 12. Each task ID was checked against the CLI list: none is duplicated and none is absent.

## Hygiene problems

| # | Problem | Items | Proposed fix | Evidence |
|---|---|---|---|---|
| H-01 | Open task with no milestone (rule: "Nothing stays without a milestone") | TASK-054, TASK-055, TASK-097, TASK-100, TASK-101, TASK-109 (6) | Re-home as in the task table; archive TASK-101 | `backlog task list --json` (milestone null); `skill/SKILL.md:100` |
| H-02 | Open task under an archived milestone | TASK-036 (m-15), TASK-105 (m-16) | m-20 and m-13 respectively | `backlog/archive/milestones/m-15 …`, `m-16 …`; 00:25-26 |
| H-03 | No acceptance criteria | TASK-048, TASK-056, TASK-097, TASK-100, TASK-101, TASK-105, TASK-111, TASK-113 (8) | ACs in the proposed text (TASK-101 archived) | `backlog task list --plain` (no `ac:` count) |
| H-04 | No Definition of Done items | TASK-6, TASK-8 | Project defaults | `backlog task view TASK-6`, `TASK-8` ("No Definition of Done items defined"); `backlog/config.yml:5` |
| H-05 | Obsolete DoD item #2: "Log any deferred scope … against the M-Docs" milestone, which this triage removes. The project default now reads "deferred scope logged in a milestone" | 31 open tasks: TASK-035, 036, 039, 042, 044, 045, 048, 054, 055, 056, 059, 085, 086, 087, 096, 097, 100, 101, 105, 107, 108, 109, 110, 111, 112, 113, 114, 115, 116, 117, 123 | Replace with the project defaults when each task is next edited | `grep "against the M-Docs" backlog/tasks/*.md`; `backlog/config.yml:5`; `skill/HISTORY.md:11` |
| H-06 | In Progress with no AC checked, although the work is merged | TASK-036 (0/4 ACs; DoD all ticked) | Check AC#1 now; finish AC#2-4 in Mop-up | `backlog task view TASK-036`; git `ee76daf` |
| H-07 | Malformed label: one label containing a space | TASK-125, TASK-126 (`route-to-v1 dx`) | Split into `route-to-v1` and `dx`. A filter on `route-to-v1` misses them today | `backlog task view TASK-125` ("Labels: route-to-v1 dx"); `backlog task list --json` |
| H-08 | Bugs not typed `bug`, so a bug-bar query (V1-31) cannot find them | TASK-097, TASK-100, TASK-101 (label only), TASK-111, TASK-112, TASK-133 | Set type `bug` | `backlog task list --json` (type null); 00:105 |
| H-09 | The `route-to-v1` label does not track the v1 tag | Post-v1 TASK-107 and TASK-115 carry it. TASK-109 carries both `route-to-v1` and `post-v1`. Must-v1 TASK-035, TASK-042, TASK-111 and TASK-123 lack it (TASK-035 and TASK-042 have no labels at all) | Labels in the proposed text (each of the four sets `route-to-v1`) | `backlog task list --json` |
| H-10 | Priority below the v1 tier | Must-v1 at Low: TASK-111, TASK-123. At Medium: TASK-035, TASK-042, TASK-085, TASK-114, TASK-125, TASK-126, TASK-128, TASK-131 | High in the proposed text | `backlog task list --plain` |
| H-11 | m-7 overlaps Mop-up; the re-home recorded at adoption never happened | 12 open tasks, including Must and Should v1 work (TASK-111, TASK-116, TASK-117) | Remove m-7 (see verdicts) | `skill/HISTORY.md:11`; `backlog milestone list` (m-7 5/17) |
| H-12 | A rolling milestone is reported as Completed, and the tidy rule conflicts with the rolling rule | m-20 Mop-up (10/10) | Keep it active. Owner to word `skill/SKILL.md:96` ("Archive milestones at 100%") so it exempts rolling milestones (`:81`, "never archived") | `backlog milestone list --show-completed`; `skill/SKILL.md:81,96` |
| H-13 | No CLI verb edits a milestone description | 6 Update verdicts (m-3, m-4, m-5, m-6, m-13, m-18) | Title: `backlog milestone rename`. Description: an owner-approved manual edit (CLAUDE.md forbids direct edits), or `milestone add -d` plus `milestone remove --task-handling reassign`, which changes the milestone ID and breaks references in 00 | `backlog milestone --help`; `backlog milestone remove --help`; `skill/SKILL.md:79-80` |
| H-14 | Done tasks still on the board awaiting the tidy | 42 Done, including TASK-140 (m-19) and m-7's TASK-047, 049, 052, 053, 061 | Archive at the next tidy | `backlog task list --plain` (Done section); `skill/SKILL.md:94-95` |
| H-15 | Duplicate scope | TASK-6 AC#5-6 and TASK-039 (both specify a diagnostics action) | Merge into TASK-039 | TASK-6, TASK-039 (`task view`) |
| H-16 | A draft hides 1.0 work | DRAFT-1 still holds "installing" and "enterprise managed deployment", now V1-17, V1-48 and V1-19 | Rewrite DRAFT-1 to the residual Post-v1 scope | DRAFT-1; `Core/Updates/UpdateChecker.cs:20-21` |

## Milestone verdicts

| ID | Title | Verdict | Reason | Evidence |
|---|---|---|---|---|
| m-3 | RV1-H — Declarative Hooks & Diagnostics (stretch) | **Update** (conditional on OD-10) | 00 splits RV1-H: diagnostics become Should-v1 (V1-36) and hooks Post-v1. The milestone mixes the two, and TASK-6 AC#5-6 duplicate TASK-039. Repurpose m-3 as "Diagnostics and Supportability" holding TASK-039 (merged) and TASK-100, which gets ACs and a Should-v1 tag. TASK-6 (hooks only) moves to Ideas. If OD-10 is declined, m-3 stays as it is and TASK-100 goes to m-19 | `backlog/milestones/m-3 - rv1-h-—-declarative-hooks-&-diagnostics-(stretch).md:8`; 00:110, 00:151, 00:190; TASK-6 AC#5-6 and TASK-039 AC#1-4; TASK-100 (no milestone, no ACs); 00:105 |
| m-4 | RV1-F — Updater v1 | **Update** | The description is the original sketch ("a source URL pointing to a version manifest … toast … manual download and hot-swap"). What shipped is a `sources::` config with path and github-repo types, a notify-only throttled check, crash-safe staging with in-session swap, and Core self-update through the bootstrap. The milestone is 9/13 done, yet most remaining Must updater work in 00 has no task under it. TASK-107 (Post-v1) and TASK-114 (signing) are misfiled. TASK-125, TASK-116 and TASK-117 belong here. V1-43 (TASK-111) is tracked in m-18 (C-04) | `backlog/milestones/m-4 - rv1-f-—-updater-v1.md:8`; `docs/conventions/core-config.md:17`; `Core/Commands/UpdateModulesCommand.cs:15-22`; 00:29, 00:159; TASK-116 description ("Post-V1"); `backlog milestone list` (m-4 9/13) |
| m-5 | Post-V1 — Search & Settings | **Update** | Post-v1 is right (00:150), but two things are wrong. Update "toasts" shipped in RV1-F as an Output-window block. The plan to retire Module Management conflicts with V1-09, V1-17 and V1-46, which all land in that dialog. The startup notice for failed modules stays Post-v1 here, through TASK-096 widened; it does not move to TASK-039 (C-08) | `backlog/milestones/m-5 - post-v1-—-search-&-settings.md:8`; `Core/App.cs:250,319-336`; `Core/UI/ModuleManagementDialog.cs:21`; 00:83, 00:91, 00:110, 00:120, 00:150 |
| m-6 | Post-V1 — Module Store & CLI | **Update** | Still the Post-v1 home for the Store UI, remote catalogue and CLI (00:148-149), but the description lists IModuleSource and the auto-update pipeline as future work, and both shipped (TASK-091/092/094/095). The CLI verbs are mostly superseded: scaffold by the template (V1-21), deploy by `RadKitDeployModule`, package by V1-18, diagnostics by V1-36. `validate` is **not** superseded: RADKIT000-003 check only the year and API/SDK references, not `module.huml`. TASK-042's documentation half leaves | `backlog/milestones/m-6 - post-v1-—-module-store-&-cli.md:8`; `Core/Updates/IModuleSource.cs:21`; `SDK/build/RadKit.Revit.SDK.targets:27-52,59`; 00:111, 00:148-149; DRAFT-1 |
| m-7 | M-Docs — Documentation & Rules Maintenance | **Remove** (re-home, then archive) | Superseded by the rolling milestones adopted on 2026-11-08. The history records "overlaps Mop-up; re-home its open tasks at the first tidy", and that never happened. Its 12 open tasks mix Must, Should and Post-v1 work, which hides release blockers. Re-home each (task table), archive the five Done tasks (TASK-047/049/052/053/061), then archive m-7. The v1 documentation work goes to the new RV1-I milestone (C-03) | `skill/HISTORY.md:11`; `backlog/milestones/m-7 - m-docs-—-documentation-&-rules-maintenance.md:8`; `skill/SKILL.md:79-81`; `backlog/config.yml:5`; git `cef3672`; `backlog milestone list` (m-7 5/17) |
| m-13 | RV1-G — Author Onramp | **Update** | The description still says "Extract RadKit.Revit.SDK.Testing to its own repo/package", but SDK and SDK.Testing 0.9.1 are listed on nuget.org (TASK-034 under m-18; TASK-121 notes). It omits the v1 bar (V1-18, V1-21, V1-22, V1-40). TASK-125's Must half moves to m-4. TASK-105 (V1-49, with new ACs), TASK-045 and TASK-112 move in | `backlog/milestones/m-13 - rv1-g-—-author-onramp.md:8`; TASK-121 notes (2026-12-03); 00:28, 00:30, 00:92-99, 00:123; TASK-105 (m-16, no ACs) |
| m-18 | RV1-E — Release Engineering | **Update** | The right home for release gates, 4/7 done, but the description covers only signing plumbing, CI, the bundle and NuGet. Add the Must gates: V1-33 release workflow, V1-27 compatibility promise, V1-30 RC record, V1-01 stated floor, V1-34 anonymous resolution, V1-43 legacy-state migration (TASK-111) and V1-31 bug bar. TASK-114 moves in. Split TASK-109: its assessment (AC#1, Should-v1, V1-42) stays here and the 2027 implementation is Post-v1. Prefix reservation (V1-26) is a separate Should task, not part of TASK-114. The documentation and legal gates go to RV1-I (C-03) | `backlog/milestones/m-18 - rv1-e-—-release-engineering.md:8`; 00:28, 00:100-117, 00:153, 00:174; TASK-109 (no milestone; labels `route-to-v1, post-v1`) |
| m-19 | Bug Fixes | **Keep** | A rolling milestone required by CLAUDE.md, with an accurate description. Archive TASK-140 (Done) at the next tidy. After triage it holds TASK-133 and TASK-097, plus TASK-100 if OD-10 is declined (C-01, C-02). The unfiled updater bugs (G-01, G-03, G-04, G-06) go to the m-4 thread as type `bug`, because thread milestones come first (`skill/SKILL.md:72-81`) | `backlog/milestones/m-19 - bug-fixes.md:8`; `skill/SKILL.md:81-87`; `backlog task list` (TASK-133 To Do, TASK-140 Done); 00:105 |
| m-21 | Ideas | **Keep** | Accurate rolling milestone. It already holds TASK-132 and TASK-141 (both Post-v1, 00:159) and receives TASK-044, TASK-056, TASK-113, TASK-107, TASK-6, TASK-054 and TASK-055. Nothing tagged Must or Should stays here | `backlog/milestones/m-21 - ideas.md:8`; `skill/SKILL.md:83-87`; 00:159 |
| m-15 (archived) | RV1-B — Ribbon Layer Consolidation | **Remove** (stays archived) | Complete and archived after the RV1-B re-verify. Its only open item, TASK-036, moves to m-20. No milestone edit needed | `backlog/archive/milestones/m-15 - rv1-b-—-ribbon-layer-consolidation.md:8`; doc-002:128; 00:25 |
| m-16 (archived) | RV1-C — Versioning & Compatibility Gates | **Remove** (stays archived) | Complete (TASK-062/078/079). TASK-105 was parked there as a dev-loop item (doc-002:43) and moves to m-13 (V1-49) | `backlog/archive/milestones/m-16 - rv1-c-—-versioning-&-compatibility-gates.md:8`; 00:26, 00:123 |
| m-20 (completed, rolling) | Mop-up | **Keep** (added by the compiler) | A rolling milestone that is "drained, never archived". The CLI lists it as Completed (10/10), and the tidy step "Archive milestones at 100%" would archive it in error (H-12). It receives TASK-036, TASK-048, TASK-115 and TASK-129, which reopens it | `backlog/milestones/m-20 - mop-up.md:8`; `backlog milestone list --show-completed`; `skill/SKILL.md:81,96` |
| *new* | RV1-I — 1.0 Documentation & Legal | **Create** (proposed) | m-7's removal leaves the v1 documentation and legal criteria without a thread. The closing condition covers only criteria whose work this milestone holds: V1-35, V1-37 (TASK-042), V1-38, V1-39 and V1-41 (TASK-108). V1-40 stays with the template in m-13 | 00:109-115; m-7 skeptic verdict |
| *new* | 1.1 — Revit 2027 | **Create** (proposed, Post-v1) | Gives TASK-109's implementation sibling a planned home other than Ideas. SKILL.md asks a new thread milestone for more than one task, so split the sibling (isolation, build axis, bundle) or park it in Ideas until 1.1 planning | 00:136, 00:153, 00:183 (OD-3); `skill/SKILL.md:78-80` |

### How to apply the milestone changes

| Change | CLI route | Note |
|---|---|---|
| Title of m-4, m-13, m-18, m-3, m-6 | `backlog milestone rename <from> <to>` | Updates local tasks by default (`backlog milestone --help`) |
| Description of m-3, m-4, m-5, m-6, m-13, m-18 | None | Needs the owner's explicit approval for a manual edit, or a new milestone plus `remove --task-handling reassign` (changes the ID) |
| Create RV1-I and 1.1 — Revit 2027 | `backlog milestone add "<name>" -d "<description>"` | Get the description right at creation (`skill/SKILL.md:79-80`) |
| Retire m-7 | Re-home each task with `backlog task edit`, then `backlog milestone archive m-7` | `remove --task-handling reassign` cannot be used, because the tasks go to different milestones |

### Proposed milestone text (Update and Create verdicts)

#### m-4

```text
Title: RV1-F — Updater v1 (load and update loop)

Description:
Route-to-v1 milestone F: Core and every installed module can be checked and updated from inside Revit, all at once or one at a time, without freezing Revit, with staging and rollback so that a failed update never leaves things worse than before (docs/audit/2026-12/00-v1-definition.md: V1-05, V1-07 to V1-17, V1-19, V1-44 to V1-48).
Delivered: sources:: config with path (local folder or UNC) and github-repo sources (docs/conventions/core-config.md:17); notify-only, throttled startup check; crash-safe staging, journal and quarantine; in-session module swap with backup until Active; stage-time compatibility gate; Core self-update staged by Core and applied by the bootstrap (TASK-7/083/091/092/094/095/106/122/124).
Remaining Must-v1: update all, including Error and Disabled modules, with staged-Core sequencing (V1-08); update one (V1-09); a never-downgrade Core apply with failures surfaced (V1-10); rollback when the new version fails to load on the restart path, for modules and Core (V1-11); a non-blocking source check with a bounded warning (V1-13); GitHub source hardening and the live check (V1-16, TASK-123); install from a module zip (V1-17); the SDK-reference gate at load and stage (V1-05, TASK-125); a frozen Bootstrap-to-Core contract (V1-44).
Should-v1: release notes and source in the confirm dialog (V1-12); stage-time RevitAPI-major check (TASK-142); owned-file Core apply and store-url removal before the 1.0 freeze (TASK-117); download progress and cancel (V1-45, TASK-116); remove a module (V1-46); same-year instance lock (V1-47); catalogue install list (V1-48); organisation-wide sources and policy (V1-19, OD-6).
Tracked elsewhere: legacy 0.9.x state migration (V1-43, TASK-111) and public signing (V1-04, TASK-114) in RV1-E; the RC acceptance runs for V1-14/15 in the RV1-E release-candidate record.
Out of scope (Post-v1): Module Store UI and remote catalogue (m-6), generic HTTPS URL source (V1-20), private-repo authentication, prerelease channels, in-session Core hot-swap, user-initiated downgrade.
```

#### m-18

```text
Title: RV1-E — Release Engineering and 1.0 Release

Description:
Route-to-v1 milestone E: a signed, CI-verified, installable 1.0 release on a public GitHub release, behind release gates that the release-candidate record proves on Revit 2025.5 and 2026.5 (docs/audit/2026-12/00-v1-definition.md).
Delivered: SDK NuGet publishing (TASK-034), signing plumbing (TASK-046), hosted CI (TASK-090), ApplicationPlugins bundle (TASK-093).
Remaining Must-v1: publicly trusted signing of Bootstrap and Core (V1-04, TASK-114, OD-2); one guarded release workflow producing the tag, the NuGet packages and a GitHub release with the bundle and notes (V1-33, TASK-128); the 1.x compatibility promise documented and enforced (V1-27, TASK-131); Revit 2025 runtime verification and the in-Revit tier on both years (V1-01/02/03/24/29, TASK-110); migration or warning for legacy pre-1.0 per-user state (V1-43, TASK-111); a release-candidate checklist and record on both years (V1-30); the minimum point release stated and tested (V1-01, OD-9); release, assets and package URLs resolving anonymously (V1-34, OD-1); a bug-bar query with a tier on every open bug (V1-31).
Should-v1: the Revit 2027 assessment before the API freeze (V1-42, TASK-109 assessment); the RadKit.* NuGet prefix reservation (V1-26); a recorded waiver or stable release for Huml.Net (V1-32, OD-7); a CI guard that fails on skipped tests (V1-28).
Tracked elsewhere: documentation and legal gates V1-35, V1-37, V1-38, V1-39, V1-41 in RV1-I; author documents V1-40 in RV1-G.
Out of scope: in-Revit tier in CI (TASK-113), MSI or all-user installer (PV-11; route-to-v1 post-V1 item, `plans/route-to-v1/00-executive-summary.md:125`; PV-12 is `:126`), Revit 2027 support (1.1).
```

#### m-13

```text
Title: RV1-G — Author Onramp

Description:
Route-to-v1 milestone G: a module author goes from the template to a working, tested, deployed and packaged module in under ten minutes, with an in-session rebuild-and-reload loop, guided by a template that owns all plumbing and an AGENTS.md that states the rules (docs/audit/2026-12/00-v1-definition.md: Must V1-18, V1-21, V1-22, V1-24, V1-40; Should V1-23, V1-25, V1-49).
Delivered: shared module build plumbing in the SDK package (TASK-084); radkit-module-pyrevit-tools migrated to it (TASK-121). SDK and SDK.Testing are listed on nuget.org per Revit year (TASK-034, delivered under RV1-E; 0.9.1 per TASK-121 notes).
Remaining Must-v1: the module template for both years with headless and in-Revit tests, deploy and pack (V1-21, TASK-035); the module AGENTS.md shipped in the template (V1-22); a per-year packaging command that includes private dependencies (V1-18, TASK-126 plus a packaging task); author documents: 0-to-1, manifest reference, packaging and publishing, testing (V1-40, TASK-085).
Should-v1: the repository AGENTS.md (V1-23); the RADKIT004 build check, typed settings and Choose/Pick dialogs (V1-25: the RADKIT004 task split from TASK-125, TASK-086, TASK-087; these add SDK surface, so they land before the 1.0.0 API baseline or wait for 1.1); dev-loop recovery from the Error state (V1-49, TASK-105); dev deploy without orphaned files (TASK-112); the in-Revit-only SDK.Testing fakes proved before the freeze (TASK-045).
Tracked elsewhere: the SDK-reference gate at load and stage (V1-05, TASK-125) in RV1-F.
```

#### m-3 (only if the owner accepts OD-10)

```text
Title: RV1-H — Diagnostics and Supportability

Description:
Should-v1 (docs/audit/2026-12/00-v1-definition.md V1-36; OD-10 split): one-click support diagnostics, and logs that are findable and correct. A "Copy Diagnostics" action collects versions (Core, Bootstrap, Revit build, .NET runtime), modules with id, GUID, version, state and error, paths, configured sources, proxy-slot use, recent unload outcomes, recent warnings and errors, and the last bootstrap apply outcome (TASK-039). Open Log File opens the current instance's file when several Revit instances run, and each log says which Revit wrote it (TASK-100).
Declarative event hooks moved to Post-v1 (TASK-6, Ideas) per OD-10: they add SDK surface and can ship in a 1.x minor. A startup notice naming failed modules is Post-v1 polish (TASK-096, Post-V1 — Search & Settings), not part of this milestone.
```

#### m-5

```text
Title: Post-V1 — Search & Settings

Description:
Post-1.0 user-experience polish, out of scope for 1.0 (docs/audit/2026-12/00-v1-definition.md, "Out of scope"):
- a command palette that finds and runs any loaded command by name, including commands with no ribbon button (TASK-8, palette only);
- a unified settings dialog for the common config.huml fields (sibling task split from TASK-8);
- a global setting to suppress New/Updated highlight badges (TASK-059);
- a once-per-session startup notice listing config.huml fallbacks and modules in Error (TASK-096, widened with the old TASK-8 AC#4).
These do not belong here: update notifications (shipped in RV1-F, TASK-7); Copy Diagnostics (TASK-039, V1-36); and Module Management's 1.0 actions (update one V1-09, install from file V1-17, remove V1-46). The settings dialog may host Module Management as a page but must not retire it.
```

#### m-6

```text
Title: Post-V1 — Module Store, Catalogue & CLI

Description:
Post-1.0 ecosystem work, out of scope for 1.0 (docs/audit/2026-12/00-v1-definition.md:148-149). Likely a separate sub-project.
- a Store browsing UI over a curated remote catalogue (DRAFT-1);
- a build-time module.huml check (the old `radkit validate`), as an MSBuild target or CLI verb, if load-time messages prove insufficient. RADKIT000-003 check only the Revit year and API/SDK references; RADKIT004 (split from TASK-125) reads only min-core-version;
- a `radkit` CLI, only if the module template and the SDK MSBuild targets leave a real gap;
- seeding default modules for all users (PV-11);
- opt-in signed-module enforcement (`require-signed-modules` spike, split from TASK-042);
- further source types such as a generic HTTPS index (V1-20, unless OD-5 promotes it).
Already delivered elsewhere: the update-source model and pipeline (RV1-F: TASK-091/092/094/095). 1.0 work, not here: first install from a zip (V1-17) and the catalogue list (V1-48), organisation-wide sources and policy (V1-19), the module packaging target (V1-18), Copy Diagnostics (V1-36) and the trust-model documentation (V1-37, TASK-042).
```

#### RV1-I (new; `backlog milestone add … -d`)

```text
Name: RV1-I — 1.0 Documentation & Legal

Description:
Closes when V1-35, V1-37, V1-38, V1-39 and V1-41 of docs/audit/2026-12/00-v1-definition.md are Met: user and admin documents current, including upgrade from 0.9.x (with the bundle reinstall for a signed Bootstrap), removing a module, recovery and a BIM-manager distribution guide (V1-39); the trust note (V1-37, TASK-042); LICENSE and THIRD-PARTY-NOTICES in the bundle (V1-38); CHANGELOG and SECURITY.md (V1-35); the design spec matches shipped behaviour (V1-41, TASK-108). Author documents (V1-40, TASK-085) stay in RV1-G with the template. Release notes for the GitHub release belong to the release workflow (TASK-128, V1-33).
```

#### 1.1 — Revit 2027 (new, Post-v1)

```text
Name: 1.1 — Revit 2027

Description:
Post-1.0 (docs/audit/2026-12/00-v1-definition.md:136, :153; OD-3): Revit 2027 support, released as 1.1. Closes when TASK-109's implementation sibling is Done: native add-in isolation adopted or declined by recorded decision, a net10.0-windows build and CI axis, an R2027 bundle component, and headless, in-Revit and RC smokes passing on 2027. The assessment that must precede the 1.0 API freeze (V1-42) stays in RV1-E (TASK-109).
```

### Milestone contents after triage

| Milestone | Open tasks after triage | Gaps to file there (see "v1 gaps no task covers") |
|---|---|---|
| m-3 RV1-H (if OD-10) | TASK-039, TASK-100 | none |
| m-4 RV1-F | TASK-123, TASK-125, TASK-142, TASK-116, TASK-117 | G-01, G-02, G-03, G-04, G-05, G-06, G-07, G-08, G-19, G-20, G-21, G-22, G-23 |
| m-5 Post-V1 Search & Settings | TASK-8, TASK-059, TASK-096, plus the settings-dialog sibling | none |
| m-6 Post-V1 Store & CLI | (draft DRAFT-1), plus the TASK-042 signature-spike sibling | G-30 |
| m-13 RV1-G | TASK-035, TASK-085, TASK-086, TASK-087, TASK-126, TASK-045, TASK-105, TASK-112 | G-14, G-15, G-17, G-18 |
| m-18 RV1-E | TASK-110, TASK-111, TASK-114, TASK-128, TASK-131, TASK-109 | G-09, G-11, G-12, G-16, G-25, G-26, G-27 |
| RV1-I (new) | TASK-042, TASK-108 (until it exists: TASK-042 in m-18, TASK-108 in m-20) | G-10, G-13, G-24 |
| m-19 Bug Fixes | TASK-133, TASK-097 (plus TASK-100 if OD-10 is declined) | none |
| m-20 Mop-up | TASK-036, TASK-048, TASK-115, TASK-129 | none |
| m-21 Ideas | TASK-132, TASK-141, TASK-044, TASK-056, TASK-113, TASK-107, TASK-6, TASK-054, TASK-055 | G-29 |
| 1.1 — Revit 2027 (new) | TASK-109 implementation sibling | G-28 is the milestone itself |
| m-7 | none (archive) | none |

Total: 41 open tasks re-homed, plus TASK-101 archived, makes 42.

## Task verdicts

Columns: the milestone moves from its current home to the proposed one. The v1 tag follows 00's tagging rules (00:163-175): one tag per task, citing the criteria it serves.

| ID | Title | Milestone (now → proposed) | Verdict | v1 tag (V1-xx) | Reason | Evidence |
|---|---|---|---|---|---|---|
| TASK-107 | Spike: AW-level within-panel repositioning of in-session ribbon adds | m-4 → m-21 | Update | Post-v1 (none; 00:159) | Not done: AdWindowsBridge only probes for presence. 00 lists this spike as Post-v1 and it serves no criterion. It sits in m-4 only because TASK-106 came from the RV1-F smoke. Drop `route-to-v1` | `Core/Ribbon/AdWindowsBridge.cs:149`; `Core/Ribbon/RibbonSyncReport.cs:17-20`; `Core/Ribbon/RibbonBuilder.cs:470`; `rules/ribbon.md:17-18`; 00:159 |
| TASK-114 | Acquire a public code-signing certificate for releases | m-4 → m-18 | Update | Must-v1 (V1-04; AC#5 also V1-43) | Not done (self-signed only). Wrong milestone. The route is stale (SignPath only, while OD-2 recommends Azure Trusted Signing, else Certum, with an RC date). Priority is too low. It misses that Revit checks the Bootstrap and that self-update never replaces it. ACs are ordered so AC#1-2 still match V1-04's reference. Prefix reservation is split off (G-26) | `docs/installation.md:23-24`; doc-005:48, doc-005:60-74; `Boot/CoreStagedUpdate.cs:35-36,134-141`; `rules/build.md:66-68`; 00:78, 00:100, 00:174, 00:182 |
| TASK-123 | Live end-to-end check of the GitHub releases update source | m-4 → m-4 | Update | Must-v1 (V1-16, V1-30) | Not done; blocked on OD-1. Low priority and 2026-only against a Must criterion. AC#3 rests on the false premise that an unauthenticated 304 does not count against the rate limit. The double fetch, the 403 throw and the 30-release window are code bugs, moved to G-06. This task becomes the live acceptance run on both years | `Core/Updates/GitHubReleasesSource.cs:20-23,49,55-56,92,108`; `Core/App.cs:277-280`; `Core/Updates/UpdateCatalogue.cs:82-84`; `rules/updater.md:63-64`; 00:33, 00:90 |
| TASK-142 | Updater: reject a staged module whose RevitAPI major does not match | m-4 → m-4 | **Keep** | Should-v1 (V1-05, V1-11) | Not done; the description is accurate. `CheckInstallable` is the single choke point for stage, pre-unload, in-session apply and reconcile. TASK-127 is Done. Defence in depth (00:79). Low priority fits | `Core/Updates/UpdateStaging.cs:100,232,309,382-389,468`; `Core/Loader/ModuleCompatibilityGate.cs:78-104`; `Core/Updates/CatalogueFilter.cs:34-37`; git `f853199`; 00:79 |
| TASK-110 | Revit 2025 runtime verification bundle | m-18 → m-18 | Update | Must-v1 (V1-01, V1-02, V1-03, V1-24, V1-29, V1-30) | AC#4 (runner year switch) is done; AC#1-3 are open. The blocker is gone (2025.5 installed), but the dev config holds a pre-TASK-081 literal. `sample.rvt` is 2026-format. No in-Revit test is year-aware, and there is no 2025 reload check. The side-by-side AC follows V1-03 ("or a startup warning names the literal") and depends on TASK-111 | `tools/run-integration-tests.ps1:5-9,21`; `IT/LoaderIntegrationTests.cs:42,61,85,123,161,184`; `Core/Config/CoreConfig.cs:62`; `Core/Loader/ModuleLoader.cs:635`; git log of `IT/Fixtures/sample.rvt` (`1310085`); 00:40, 00:77, 00:103 |
| TASK-128 | release.yml: guard the ref, run tests, tag the release | m-18 → m-18 | Update | Must-v1 (V1-33, V1-34) | Not done: the workflow dispatches from any ref, runs no tests, creates no tag and pushes NuGet packages only. Widen to V1-33 (tag, packages and a GitHub release with the bundle and notes). Notes do not hard-depend on the Should CHANGELOG. Signing follows TASK-114 or the recorded OD-2 fallback. It depends on OD-1 and OD-8 | `.github/workflows/release.yml:11-12,31-45`; `.github/workflows/ci.yml:91-98`; `git for-each-ref refs/tags` (v1.0, v2.0); `Directory.Build.props:64`; 00:107, 00:109, 00:168, 00:181-182, 00:188 |
| TASK-131 | Enforce "no SDK public surface in a patch release" | m-18 → m-18 | Update | Must-v1 (V1-27, V1-44) | Not done: no PublicApiAnalyzers, package validation or PublicAPI files. The scope is too narrow: it catches only additions in a patch, with no schema golden corpus and no compatibility document. The SDK has no per-year `#if` forks, so one baseline serves both years. AC#5 uses the nuget.org 0.9.1 package, because there is no v0.9.1 tag | `docs/conventions/versioning.md:18-25`; `Directory.Packages.props:30`; `SDK/build/RadKit.Revit.SDK.targets:13-17,28-52`; `src/RadKit.Revit.SDK.Tests/UpdateAssetNameTests.cs`; `Directory.Build.props:64`; 00:33, 00:101 |
| TASK-035 | Create a TDD-ready module developer template repository | m-13 → m-13 | Update | Must-v1 (V1-21, V1-22, V1-18, V1-24) | Not done: no template exists. Prerequisites TASK-034 and TASK-084 are Done. The ACs miss R25, packaging, AGENTS.md, the timed clean-VM test and the choice between a package and a template repository. pyRevit has no official template (P-H10), so RAD·kit can lead here | `git ls-files` (no template); doc-005:26; `SDK/build/RadKit.Revit.SDK.targets:59-73`; 00:95-96; P-H10 <https://github.com/orgs/pyrevitlabs/repositories> |
| TASK-085 | Write module authoring and distribution guides (PY-03) | m-13 → m-13 | Update | Must-v1 (V1-40; V1-17, V1-18 related) | Not done: no 0-to-1 guide and no manifest reference, and the distribution text predates the updater. Widened with the manifest reference page V1-40 requires (absorbs batch-2 GAP-4). README links to user documents are owned by G-13 (C-06) | `docs/conventions/` listing (no module-authoring or manifest page); `README.md:68-74`; `docs/installation.md:63-67`; `Core/Loader/ModuleLoadContext.cs:16-24`; sources-decision:56; 00:113-114 |
| TASK-086 | Typed module settings: GetSettings<T>/SaveSettings<T> (PY-04) | m-13 → m-13 | Update | Should-v1 (V1-25; constraint V1-27) | Not done. It adds SDK surface, so it lands before the 1.0.0 baseline or waits for 1.1. Huml.Net's static per-Type caches would pin a module's ALC if Core serialised module POCOs, so an unload test is added | `SDK/IRadKitServiceProvider.cs:24`; `Testing/FakeRadKitServiceProvider.cs:45`; `SDK/RadKit.Revit.SDK.csproj:32-33`; sibling `huml-dotnet/src/Huml.Net/Serialization/PropertyDescriptor.cs:51`; `rules/loader.md:52-54`; 00:99, 00:169-171; P-A22 |
| TASK-087 | UI-service edges: Choose, file/folder pickers; refit samples (PY-05) | m-13 → m-13 | Update | Should-v1 (V1-25; constraint V1-27) | Not done. The samples still call raw `TaskDialog.Show`. It adds SDK surface. If it lands after 1.0.0, the new members must be default interface members | `SDK/Ui/IRadKitUiService.cs:30-79`; `src/modules/AlphaModule/AlphaModule.cs:55`; `src/modules/BetaModule/BetaModule.cs:64`; 00:99, 00:169-171; P-G06, P-G07 |
| TASK-125 | RADKIT004 / name SDK bind failures at load | m-13 → m-4 | Update | Must-v1 (V1-05) | Not done: the targets define RADKIT000-003 only, and nothing handles FileLoadException. 00 splits the task: AC#2 is Must (V1-05) and AC#1 is Should (V1-25). Narrow it to the Must gate, widened to stage, apply and reconcile, beside TASK-142. RADKIT004 goes to G-18. Fix the malformed label (H-07) | `SDK/build/RadKit.Revit.SDK.targets:28-52`; `Core/Loader/ModuleCompatibilityGate.cs:33,78-104`; `Core/Updates/UpdateStaging.cs:382-389`; `Core/Loader/ModuleLoadContext.cs:16-24`; `docs/conventions/versioning.md:18-25`; 00:79, 00:99 |
| TASK-126 | RadKitDeployModule does not deploy private dependencies | m-13 → m-13 | Update | Must-v1 (V1-18; bug under V1-31) | Not done. Deploy copies only the dll, pdb, `module.huml` and icons. "Document the limitation" no longer meets V1-18. A System.* or Microsoft.* package can never be private. Set High priority and fix the label | `SDK/build/RadKit.Revit.SDK.targets:55-73`; `Core/Loader/ModuleLoadContext.cs:16-24,43-51`; `Core/Loader/IModuleActivator.cs:56`; `Core/Loader/ShadowCopyHelper.cs:49-55`; 00:92, 00:105 |
| TASK-6 | Declarative event hooks system and diagnostics dump | m-3 → m-21 | Update | Post-v1 (none; 00:151, OD-10) | Not done. Hooks are Post-v1. AC#5-6 duplicate TASK-039 and move there. The TASK-088 prerequisite is Done. The DoD is empty | `Core/Commands/AboutCommand.cs:17-23`; TASK-088 (Done, archived); TASK-039; 00:151, 00:190; P-F01 <https://github.com/pyrevitlabs/pyRevit/tree/v7.1.0.26319%2B1907/extensions/pyRevitDevHooks.extension/hooks> |
| TASK-039 | Add a RAD·kit diagnostics output | m-3 → m-3 (if OD-10) | Update | Should-v1 (V1-36) | Not done: About shows counts only. Merge TASK-6 AC#5-6 into this task as the single V1-36 task, adding versions, paths, sources, recent errors, the bootstrap outcome and clipboard/file output. The old TASK-8 AC#4 does **not** move here (C-08) | `Core/Commands/AboutCommand.cs:17-23`; `Core/Commands/ProxyTypePool.cs:48-50,101-122`; `Core/Loader/ModuleLoader.cs:635-638`; `Boot/Bootstrap.cs:48-51`; 00:110; P-D08 |
| TASK-044 | IRevitCommandContext v2: deferred orchestration surface | m-7 → m-21 | Update | Post-v1 (V1-27 as a design constraint only) | Not done; it has no consumer. The interface is public and implemented outside Core, so 1.x additions must be extension methods or default interface members | `SDK/IRevitCommandContext.cs:30-88`; `Core/Commands/RevitCommandContext.cs:54-74`; `Testing/FakeRevitCommandContext.cs:25`; 00:101; P-H01 |
| TASK-045 | Integration-tier fakes under the M04 Revit harness | m-7 → m-13 | Update | Should-v1 (V1-27, as risk reduction; V1-21 and V1-29 related) | AC#3 is met (the tier split is documented); AC#1-2 are open. The fakes are frozen public API that has never been constructed in Revit. Under a strict reading of 00:174 it is Post-v1, so the owner chooses. It depends on TASK-110's 2025-format fixture | `Testing/RadKit.Revit.SDK.Testing.csproj:17`; `tools/pack-sdk.ps1:27`; `rules/testing.md:38-43,52`; `docs/conventions/command-authoring.md:115-118`; 00:101, 00:103 |
| TASK-048 | In-Revit coverage for SelectFromList wrappers, grouping and dark templates | m-7 → m-20 | Update | Post-v1 (V1-29 related, 00:103) | No ACs and no in-Revit test. TASK-15 only deferred verification; no manual run is recorded. The duplicate "All" label is still present. A fix can ship in 1.0.x. AC#4 feeds the RC checklist (G-09) | `SDK/Ui/IRadKitUiService.cs:98,117,135,154`; `Core/UI/SelectFromListWindow.cs:38,135-140`; `backlog/archive/tasks/task-15 - …` (Final Summary); 00:103 |
| TASK-056 | Proxy-slot pool: raise ceiling and reclaim slots | m-7 → m-21 | Update | Post-v1 (none; 00:159 via TASK-132) | Not done; no ACs. Point 1 is stale: the drift test pins the spec and the generated file together. The work is gated on TASK-132 | `Core/Commands/ProxySlotPoolSpec.cs:24,30,36`; `Core/Commands/ProxySlotCounter.cs:47-61`; `Core/Commands/ProxyTypePool.cs:93`; `rules/commands.md:51-77`; TASK-132 AC#5 |
| TASK-108 | Update design spec: compatibility gates hard-fail to Error | m-7 → RV1-I (m-20 until it exists) | Update | Should-v1 (V1-41) | Not done; the single AC is too narrow for V1-41. More drift was found (.NET 9, a hard-coded 2025 path, store-url, error routing). Restore the facts the first rewrite dropped. Error routing has two paths | spec:48, :53, :63, :286, :289, :557-560, :594, :602; `Core/Commands/RadKitCommandProxy.cs:116-131`; `docs/conventions/versioning.md:82-93`; `rules/build.md:25`; `Core/Config/CoreConfig.cs:62`; 00:115 |
| TASK-111 | Sunset the legacy un-scoped disabled-modules.txt fallback | m-7 → m-18 | Update | Must-v1 (V1-43, V1-03; bug under V1-31) | Not done; the fallback is live. Widen it to the year-literal config (absorbs batch-1 GAP-8). Both historical defaults (…\2025\Modules until 2026-06-20, then …\2026\Modules) are legacy. Warn rather than rewrite, keeping ConfigLoader's leave-the-file-untouched contract. No ACs today. Type bug, High | `Core/Loader/DisabledModulesStore.cs:55-58`; `Core/Config/CoreConfig.cs:62`; `Core/Config/ConfigLoader.cs:36-39,49-50`; git `b2c3b16`, `4cf6d79`, `df76361`; `%APPDATA%\RadKit\Revit\config.huml:4`; 00:77, 00:117 |
| TASK-112 | Dev deploy never removes orphaned files | m-7 → m-13 | Update | Should-v1 (V1-24, V1-21; bug under V1-31) | Not done: both deploy targets only copy. "Defer to RV1-F" is obsolete, because the bootstrap overlay leaves orphans too. The risk grows once TASK-126 deploys private dependencies | `SDK/build/RadKit.Revit.SDK.targets:59-74`; `Core/RadKit.Revit.Core.csproj:120-133`; `docs/conventions/core-config.md:44-46`; `Boot/CoreStagedUpdate.cs:27-31`; 00:105 |
| TASK-113 | Run the in-Revit integration tier in CI | m-7 → m-21 | Update | Post-v1 (V1-29 is satisfied by a local run; 00:159) | Not done; no ACs. This is future infrastructure | `rules/build.md:78`; 00:159; P-I02 <https://github.com/pyrevitlabs/pyRevit/blob/v7.1.0.26319%2B1907/docs/ci-cd.md?plain=1>; TASK-141 |
| TASK-115 | Dedicated ribbon icon for the Update Modules button | m-7 → m-20 | Update | Post-v1 (none) | Not done and cosmetic. The tooltip is also inaccurate: the command stages Core as well. Fold it into G-02 (update one) if that lands first | `Core/App.cs:435,446-456,454`; `Core/Commands/UpdateModulesCommand.cs:94-98` |
| TASK-116 | Progress-pumped async download for Update Modules | m-7 → m-4 | Update | Should-v1 (V1-45; V1-13 related) | Not done: downloads run synchronously on the UI thread. AC#1 accepts "progress or cancel", but V1-45 requires both. Strike the "Post-V1" wording. The source check (V1-13, Must) is G-05 and goes first | `Core/Commands/UpdateModulesCommand.cs:74-76,148,179`; `rules/updater.md:99`; `SDK/Ui/IProgressScope.cs:9-31`; `Core/Updates/UpdateStaging.cs:36,438-439`; 00:87, 00:119 |
| TASK-117 | Post-V1 updater polish: full-sync Core apply and remove store-url | m-7 → m-4 | Update | Should-v1 (V1-44, V1-27, V1-10) | Not done. The bootstrap is never replaced, so the apply semantics shipped in 1.0 persist through 1.x. A full sync must use an owned-file manifest, because the dev install directory is the shared `Addins\{year}`. Remove store-url before the config freeze; this changes the decision record's "post-V1" and is an owner decision | `Boot/CoreStagedUpdate.cs:27-31,35-36,137-141`; `Boot/Bootstrap.cs:27`; `Core/RadKit.Revit.Core.csproj:130`; `Core/Config/CoreConfig.cs:22,116-119`; `Core/Config/ConfigLoader.cs:22`; Huml.Net 0.2.0-rc.1 package README.md:133 (local NuGet cache); sources-decision:34; 00:118 |
| TASK-129 | radkit-module-pyrevit-tools: add LICENSE, lockfiles and CI | m-7 → m-20 | Update | Post-v1 (none) | Not done, and the sibling repo is in a worse state than the task records: stacked unmerged branches hold the TASK-121/130/140 work, there is no remote, the README links a missing GPL-3.0 LICENSE, and there are no lockfiles or CI | `../radkit-module-pyrevit-tools`: `git log master` (`0329261`), `git branch --no-merged master`, `git remote -v` (empty), `README.md:7-14` |
| TASK-133 | Output window: decide and fix minimise behaviour | m-19 → m-19 | Update | Should-v1 (V1-31; Medium bug) | Accurate but under-scoped and untyped. The traceback and output paths also ignore WindowState, so a failing command's traceback can stay hidden | `Core/UI/OutputWindow.cs:55-70,87-97,146,261-263`; `Core/Output/CoreOutputChannel.cs:73,88,98`; `Core/Commands/RadKitCommandProxy.cs:123`; 00:105, 00:211 |
| TASK-132 | Spike: generate per-button proxy types on disk | m-21 → m-21 | **Keep** | Post-v1 (none; 00:159) | Accurate, with five ACs and the right constraints. Proxy slots are internal to Core and outside V1-27. Only follow-up: TASK-056 gains a dependency on it | `Core/Commands/ProxyTypePool.cs:36-51`; `Core/Commands/RadKitProxySlots.cs:1-2`; `rules/commands.md:53,68-72`; 00:159 |
| TASK-141 | Watch: evaluate RevitDevTool.TestAdapter | m-21 → m-21 | **Keep** | Post-v1 (none) | Accurate. Its dependency TASK-138 is Done. Swapping the runner before 1.0 would put V1-29 at risk for no gain | `Directory.Packages.props:46`; `IT/global.json`; `IT/RadKit.Revit.SDK.IntegrationTests.csproj:39`; TASK-138 |
| TASK-8 | Command palette and unified settings dialog | m-5 → m-5 | Update | Post-v1 (none; 00:150) | Split it. The palette stays, keeping its role for commands with no button (P-A11, P-G10). The settings dialog becomes a sibling. AC#5 (retire Module Management) conflicts with V1-09, V1-17 and V1-46. The old AC#4 moves to TASK-096. The DoD is empty | `Core/UI/ModuleManagementDialog.cs:21`; `Core/App.cs:179-180,250,319-336`; 00:83, 00:120, 00:150; pyRevit inventory P-A11, P-G10; <https://github.com/pyrevitlabs/pyRevit/blob/v7.1.0.26319%2B1907/extensions/pyRevitCore.extension/pyRevit.tab/pyRevit.panel/tools.stack/Search.pushbutton/script.py#L19-L40> |
| TASK-059 | Add a setting to suppress New/Updated badges | m-5 → m-5 | Update | Post-v1 (none) | Sound. Repoint the dependency from TASK-8 to the settings-dialog sibling, which must be created first. Drop "(soon to be retired)" | TASK-058 (Done); TASK-8; 00:150 |
| TASK-096 | Surface config.huml load problems in the UI | m-5 → m-5 | Update (minor; triage said Keep) | Post-v1 (V1-06 is met by logging; 00:150) | Accurate. Widen it to one startup-problems notice that also names modules in Error (the old TASK-8 AC#4), and replace "natural home: TASK-8" | `Core/App.cs:125-131,179-180`; 00:80, 00:150 |
| TASK-042 | Document the module trust model and spike opt-in signature verification | m-6 → RV1-I (m-18 until it exists) | Update | Must-v1 (V1-37; V1-39, V1-35 related) | Split it. The trust note is Must (V1-37). The signature spike is Post-v1 (00:157) and becomes an m-6 sibling. Neither the user nor the admin documents contain the trust note today. AC#5 is corrected: user and document are logged only during command dispatch, and the user is Revit's `Application.Username`. The cited review is git-ignored, so its points are restated | 00:111, 00:157; spec:42, spec:606-610; sources-decision:112-117; `docs/installation.md:50-56`; `Core/Commands/RadKitCommandProxy.cs:68-73`; `Core/Logging/AppLog.cs:53-55`; `.gitignore:52` |
| TASK-036 | Add a proxy-slot capacity audit and graceful overflow handling | m-15 (archived) → m-20 | Update | Should-v1 (V1-06) | Implemented and merged. The headless tests and the rule exist, and AC#1 is visible in the field logs on both years. Only a forced-overflow check in Revit remains. Lower to Low and replace the git-ignored reference | `Core/Commands/ProxyTypePool.cs:86-126`; `Core/Ribbon/RibbonBuilder.cs:62,1032-1056`; `Core/Commands/PoolExhaustedCommand.cs:19,38`; `src/RadKit.Revit.SDK.Tests/ProxySlotCounterTests.cs:47,94`; `rules/commands.md:51`; `%APPDATA%\RadKit\Revit\Logs\radkit-20261206.log:72-76`, `radkit-20261206_001.log:25-29`; git `ee76daf`; 00:25 |
| TASK-105 | Dev-mode recovery for Error-state modules | m-16 (archived) → m-13 | Update | Should-v1 (V1-49; V1-24, V1-46 related) | Open, with no ACs. Recovery must act by cause. `SetError` leaves the ALC live after OnLoad or OnRevitStartup throws, so those modules need an unload and then a load, not a refusal. Only unload-timeout Errors are restart-only, and the loader must record them, because `LoadContextWeakRef` is never assigned. Absorbs TASK-101's re-check | `Core/Loader/ModuleLoader.cs:128-131,196-200,580-599,630-639,681,705-711`; `Core/Loader/ModuleRecordState.cs:56`; `Core/Loader/DeveloperModeWatcher.cs:173,231`; `Core/Commands/DevReloadHandler.cs:77`; `Core/UI/ModuleManagementDialog.cs:307,321`; doc-002:43; 00:123 |
| TASK-109 | PV-12: Revit 2027 native add-in isolation; reassess the loader against .NET 10 | none → m-18 (implementation sibling → "1.1 — Revit 2027") | Update | Should-v1 (V1-42; V1-27, V1-44 as constraints) | No milestone. The decision point has arrived (2027.3 is installed). Split it: the assessment comes before the API baseline in m-18, and the implementation is a Post-v1 sibling. The ".NET 10 preview retrofit" wording is stale | 00:40, 00:116, 00:136, 00:153, 00:183; `docs/decisions/2026-07-04-core-dependency-isolation.md:82-90`; `tools/pack-bundle.ps1:52`; `rules/build.md:25` |
| TASK-100 | Open Log File opens the wrong file when several Revit instances run | none → m-3 if OD-10 is accepted, else m-19 (C-01) | Update | Should-v1 (V1-36; bug under V1-31) | The bug is still present, and side-by-side years make it worse: the log folder is shared and the initialisation line names no version or process. No ACs. Set Medium priority | `Core/UI/LogPane.cs:715-717`; `Core/Logging/AppLog.cs:48-49,68-70`; `Core/Config/CoreConfig.cs:65`; `%APPDATA%\RadKit\Revit\Logs\radkit-20261206_001.log:6`; doc-002:38; 00:105, 00:110 |
| TASK-097 | Dropdown ResourceLink items: honour `availability:` | none → m-19 | Update | Should-v1 (V1-31; V1-40 and V1-27 related) | Confirmed: the dropdown link case omits AvailabilityClassName. Settle it before the manifest reference is written. No ACs; set type `bug` | `Core/Ribbon/RibbonBuilder.cs:987,1275,1305-1312`; `rules/ribbon.md:104-108`; 00:105, 00:114 |
| TASK-101 | Pulldown icon theming occasionally sticks after a failed reload | none → archive | **Remove** | Post-v1 (V1-31; closed as not reproducible) | Not reproduced in round 3, and the task's own exit condition has passed. The hypothesised clear-then-abort path cannot occur in current code. The re-check moves to TASK-105 AC#6 | TASK-101 comment #1; doc-002:103, doc-002:128; `Core/Ribbon/RibbonBuilder.cs:78,208`; `Core/Loader/ModuleLoader.cs:175-180,219-225,446-455`; `rules/ribbon.md:71-72` |
| TASK-054 | Cascading Log filters | none → m-21 | Update (milestone only) | Post-v1 (none) | Valid enhancement; only the milestone is missing | `Core/UI/LogPane.cs:752-772`; git `ebdf2c3` |
| TASK-055 | Relabel Output "All commands" to "Last N commands" | none → m-21 | Update (milestone only) | Post-v1 (none) | Valid; every reference exists. Only the milestone is missing | `Core/UI/OutputCommandList.cs:42`; `Core/Output/OutputHistory.cs:51,56`; `Core/Output/OutputViewMode.cs:12,31`; `Core/UI/OutputPane.cs:200,443,481` |
| DRAFT-1 | Module Store, IModuleSource abstraction and radkit CLI | m-6 (draft) → m-6 | Update | Post-v1 (delineates V1-17, V1-18, V1-19, V1-20, V1-48) | Most of it is delivered (IModuleSource, the update pipeline) or superseded. `validate` is **not** superseded. Seeding default modules is residual (PV-11). The draft hides 1.0 work (install, enterprise sources) | `Core/Updates/IModuleSource.cs:21`; `Core/Updates/FileSystemSource.cs:37`; `Core/Updates/GitHubReleasesSource.cs:29`; `SDK/build/RadKit.Revit.SDK.targets:27-52,59`; `Core/Updates/UpdateChecker.cs:20-21`; 00:93, 00:122, 00:148-149 |

**Tally:**

| | Count | Items |
|---|---|---|
| Keep | 3 | TASK-142, TASK-132, TASK-141 |
| Update | 38 | every other open task except TASK-101 |
| Remove | 1 | TASK-101 |
| Must-v1 | 11 | TASK-035, 042, 085, 110, 111, 114, 123, 125, 126, 128, 131 |
| Should-v1 | 15 | TASK-036, 039, 045, 086, 087, 097, 100, 105, 108, 109, 112, 116, 117, 133, 142 |
| Post-v1 | 15 | TASK-6, 8, 044, 048, 054, 055, 056, 059, 096, 107, 113, 115, 129, 132, 141 |

## Proposed text for Update verdicts

Each block is the paste-ready replacement. Apply it through `backlog task edit` (CLAUDE.md forbids direct file edits). Where a block says "unchanged", keep the current text.

### TASK-107

```text
Title: Spike: AW-level within-panel repositioning of in-session ribbon adds (declared position without restart)
Milestone: m-21 (Ideas)
Priority: Low
Labels: ribbon, adwindows, spike (remove route-to-v1)

Description:
Post-v1 (docs/audit/2026-12/00-v1-definition.md, out-of-scope list: "AdWindows repositioning spike (TASK-107)"). Follow-on from TASK-104/106. In-session adds always append at the panel end, and land in the slideout when one is declared, because Revit's API has no insert-position and AddSlideOut is one-way (.claude/rules/ribbon.md:17-18). A small AdWindows operation could fix placement: after panel.AddItem, find the new AW item in awPanel.Source.Items (AdWindowsBridge.PanelContainsItem already proves it is there) and move it to its declared index, before the slideout's RibbonPanelBreak. That would upgrade TASK-106's ApproximatelyPlaced outcome to correct placement.
Spike questions (time-boxed, in-Revit, on both 2025 and 2026):
1. Can an AW RibbonItem be relocated within Source.Items after startup without breaking command routing, theming or the panel's layout state? Does the slideout boundary tolerate insertions before it?
2. Does the move survive panel Visible toggles, theme changes and further syncs?
3. On failure it must degrade to append plus the TASK-106 advisory, never a crash.
Constraints: keep the unsupported-API surface tiny and inside AdWindowsBridge, version-guarded per TASK-038. This is not a pyRevit-style parallel AW ribbon layer.

Acceptance criteria:
1. Spike verdict (go/no-go) recorded with in-Revit evidence for the three questions.
2. If GO: the new AW surface lives in AdWindowsBridge, is version-guarded per TASK-038, and degrades to append plus the TASK-106 advisory on any failure.
3. If NO-GO: rationale documented in .claude/rules/ribbon.md, and TASK-106's wording stays the permanent UX.
```

### TASK-114

```text
Title: Sign release Bootstrap and Core with a publicly trusted certificate (route per OD-2)
Milestone: m-18 (RV1-E — Release Engineering)
Priority: High
Labels: route-to-v1, release, signing

Description:
V1-04 (Must-v1). Signing plumbing is done (TASK-046), but only a locally trusted self-signed certificate exists (doc-005). End-user machines therefore show Revit's "publisher could not be verified" prompt (docs/installation.md:23-24). Revit checks the .addin entry assembly, RadKit.Revit.Bootstrap.dll, so Bootstrap must be signed as well as Core (.claude/rules/build.md:66-68). Core self-update never replaces the Bootstrap (src/RadKit.Revit.Bootstrap/CoreStagedUpdate.cs:35-36, :134-141), so the documented 0.9.x to 1.0 path must be a bundle reinstall (V1-43).
Route options and costs are in doc-005: SignPath OSS needs web presence and a public repo; Azure Trusted Signing costs about US$9.99/month and suits CI (it needs the signtool dlib route in tools/sign-radkit.ps1, the single signing seam); Certum OSS costs about EUR 69/year on a smartcard, so local signing only. OD-2 recommends Azure Trusted Signing if identity validation is available, otherwise Certum, with an RC date. If no certificate exists by then, the owner records in docs/decisions whether to wait or to ship unsigned with the documented "Always Load" step.
The RadKit.* NuGet prefix reservation (V1-26, Should-v1; the remaining half of comment #1) is a separate task. The SDK packages are already listed (TASK-121 notes).

Acceptance criteria:
1. On a clean VM with no dev certificate, the release bundle loads on Revit 2025 and 2026 without the unverified-publisher prompt.
2. The release workflow (TASK-128) signs from secret-based configuration with no secret in logs. For a smartcard route, the local signing step is documented and the workflow verifies signatures before publishing.
3. The signing route, the RC deadline and the fallback are recorded in docs/decisions (OD-2).
4. Bootstrap, Core and every other first-party DLL in the release bundle carry a timestamped signature that chains to a publicly trusted root (signtool verify /pa passes).
5. docs/installation.md (unsigned caveat) and doc-005 are updated. The upgrade guide states that 0.9.x users reinstall the bundle to get the signed Bootstrap (V1-43).
```

### TASK-123

```text
Title: Live end-to-end check of the GitHub releases update source on Revit 2025 and 2026 (needs a public release)
Milestone: m-4 (RV1-F — Updater v1)
Priority: High
Type: task
Labels: updater, route-to-v1, manual
Depends on: OD-1 (public repo or public releases repo); the GitHub source hardening task (one request per check, rate-limit fallback, pagination)

Description:
V1-16 (Must-v1) acceptance. GitHubReleasesSource is pinned headless with canned responses (TASK-091), but no live GitHub run has been possible: the repository is private and has no release (00:33). Correction to the original premise: GitHub exempts a conditional 304 from the primary rate limit only for authorised requests (00 V1-16 cites the REST best-practices page), and this source is unauthenticated (GitHubReleasesSource.cs:20-23). The ETag cache saves bandwidth, not rate limit. Each check currently fetches the list twice (:49, :56). Record the real request cost rather than assume it.

Acceptance criteria:
1. A public GitHub release (the main repo after OD-1, or a public test repo) carries {id}-{version}-revit2025.zip, {id}-{version}-revit2026.zip and RADkit.bundle-{version}.zip.
2. On Revit 2025.5 and 2026.5 with a github-repo source, the startup check lists the update in the Output window, and Update Modules installs the module update and stages the Core bundle. Results go in the RC record.
3. Each check makes exactly one releases request per source (debug log or proxy capture). A repeat check within the hour is answered 304 from the ETag cache, and its rate-limit cost (X-RateLimit-Remaining) is recorded.
4. With the unauthenticated limit exhausted (or a 403 simulated), the check falls back to the cached catalogue with one warning.
5. A repository with more than 30 releases still offers each module's newest asset.
6. Behaviour behind the Windows system proxy is verified, or documented as a limitation in the admin guide (with the UNC-mirror recommendation).
```

### TASK-110

```text
Title: Revit 2025 runtime verification: R25 bundle smoke on 2025.5, side by side with 2026.5, in-Revit tier on both years (year-aware)
Milestone: m-18 (RV1-E — Release Engineering)
Priority: High
Labels: route-to-v1, testing, manual
Depends on: TASK-111 (legacy-state warning or migration) for the year-literal leg of AC#4

Description:
RV1-D delivered Revit 2025 on the build side only. The dev machine now has Revit 2025.5 (Revit.exe 25.5.10.17) and 2026.5, so the blocker is gone. The first 2025.5 session (2026-12-06) is not a valid smoke: it ran beside 2026 and scanned the 2026 Modules folder, because the dev %APPDATA%\RadKit\Revit\config.huml still holds the pre-TASK-081 year literal (00 V1-03; the default is now {year}, CoreConfig.cs:62). Fix the dev config, or land TASK-111, before any 2025 run.
The committed Fixtures/sample.rvt is 2026-format (TASK-027), and Revit cannot open newer models. Every in-Revit test uses new ModuleLoader() with no year (LoaderIntegrationTests.cs:42 and others), so year-aware behaviour is untested in Revit. This task is the 2025 leg of V1-01/02/03/24/29 and feeds the V1-30 RC record.

Acceptance criteria:
1. Precondition recorded: the dev config.huml uses {year} (or TASK-111 has shipped) before any 2025 run.
2. The Release R25 bundle (pack-bundle.ps1) is installed on 2025.5: Core loads, the ribbon builds and commands dispatch. The Revit build number is recorded.
3. Year-scoped state lands under the 2025 subtrees (Modules, ShadowCopy, Staging, disabled-modules list).
4. 2025.5 and 2026.5 run side by side twice, once from a fresh default config and once from a pre-TASK-081 config with a year literal. Each year scans its own Modules folder, or a startup warning names the literal (V1-03). Disabling a module in one year does not affect the other.
5. A sample model that Revit 2025 can open is committed (a 2025-format sample.rvt usable by both years, or per-year fixtures), and the document-dependent in-Revit tests run, not Ignored, on 2025.
6. At least one in-Revit test constructs the loader with the running year and asserts the year-scoped paths and the RevitAPI-major gate.
7. tools/run-integration-tests.ps1 -Configuration "Debug R25" and "Debug R26" report 0 failed and 0 ignored on 2025.5 and 2026.5. Build numbers and pass/fail/ignored counts are recorded in the RC record.
8. A manual rebuild-and-reload of a module on 2025.5 logs no "did not unload within timeout" warning (V1-24).
9. [done] run-integration-tests.ps1 accepts a configuration/year switch.
```

### TASK-128

```text
Title: Release workflow: guarded, tested and tagged, publishing the SDK packages and a GitHub release with the bundle and notes
Milestone: m-18 (RV1-E — Release Engineering)
Priority: High
Type: chore
Labels: route-to-v1, release
Depends on: TASK-114, or the recorded OD-2 fallback (signing); OD-1 (which repository hosts the release); OD-8 (legacy tags)

Description:
V1-33 (Must-v1). .github/workflows/release.yml (lines 11-45) is a manual dispatch that packs and pushes the SDK NuGet packages from any ref, runs no tests and creates no tag or GitHub release. The bundle exists only as a CI artefact (ci.yml:91-98). 1.0 needs one guarded workflow that produces the tag v{Version}, the NuGet packages and a GitHub release with RADkit.bundle-{Version}.zip and release notes. NuGet versions are immutable, so the push runs last. Release candidates publish as GitHub prereleases (OD-11; the GitHub source ignores prereleases). The legacy planning tags v1.0 and v2.0 must be renamed before the first product tag (OD-8). Release notes come from a release-notes file, or from the CHANGELOG section once a CHANGELOG exists; the CHANGELOG itself (V1-35) is Should-v1, and this task must not depend on it. Under OD-1 (c) the release goes to a separate public releases repository.

Acceptance criteria:
1. Dispatching from any ref other than master fails before pack or publish.
2. Locked restore, build (zero warnings), headless tests (0 failed, 0 skipped) and the format check run for both Revit years before anything is published.
3. The workflow reads Version from Directory.Build.props, fails if tag v{Version} already exists, and creates the tag only after every check passes.
4. pack-bundle.ps1 runs. The payload is signed and verified per TASK-114, or is left unsigned only under a recorded OD-2 fallback decision. A GitHub release v{Version}, in the repository chosen under OD-1, carries RADkit.bundle-{Version}.zip and the release notes. A version with a prerelease suffix publishes as a GitHub prerelease.
5. The NuGet push (Trusted Publishing, .claude/rules/build.md) runs last.
6. The legacy tags v1.0 and v2.0 are renamed per OD-8 before the first product tag.
7. Recorded runs: a branch dispatch fails, and a master dispatch of a release candidate produces the tag, packages and prerelease, all resolving anonymously (V1-34).
```

### TASK-131

```text
Title: 1.x compatibility promise: document every frozen surface and enforce it in the build (SDK API baseline, schema golden corpus, asset names, MSBuild surface)
Milestone: m-18 (RV1-E — Release Engineering)
Priority: High
Type: chore
Labels: route-to-v1, sdk, compatibility

Description:
V1-27 (Must-v1). From 1.0.0, the SDK public API, the module.huml and config.huml schemas, asset names, the MSBuild surface and the Bootstrap-to-Core contract are frozen under SemVer. Today the rule exists only as text (docs/conventions/versioning.md:18-25). The SDK AssemblyVersion is pinned to {major}.{minor}.0.0, so a patch that adds SDK surface lets a module bind on an older Core and fail with MissingMethodException. A removed or changed member breaks every module built against the earlier version.
Options: Microsoft.CodeAnalysis.PublicApiAnalyzers (committed PublicAPI.Shipped/Unshipped.txt), or package validation (EnablePackageValidation plus PackageValidationBaselineVersion; note the year-first PackageVersion {year}.{Version}, Directory.Build.props:64). The SDK has no per-year API forks, so one baseline serves both years. Schemas are parsed by Huml.Net 0.2.0-rc.1 (Directory.Packages.props:30), so pin parse results with a golden corpus, not the library. The Bootstrap contract is specified by the V1-44 task; list it here.

Acceptance criteria:
1. docs/conventions/compatibility.md lists each frozen surface and its enforcement: SDK and SDK.Testing public API; module.huml and config.huml schemas; asset names (UpdateAssetNameTests); MSBuild knobs (RadKitModule, RadKitModuleRevitYear, RadKitModulesDir, RadKitDeployModule, RadKitSkipRevitApiCheck) and the RADKIT diagnostic codes; the Bootstrap-to-Core contract.
2. A public-API baseline for RadKit.Revit.SDK and RadKit.Revit.SDK.Testing is committed. Removing or changing a member without a major bump fails the build, adding a member without a minor bump fails the build, and each error message names the policy.
3. A headless golden-corpus test pins the parse results of representative module.huml and config.huml files (AlphaModule, BetaModule, the fixture modules, a full-featured manifest and the default config), so a Huml.Net upgrade cannot change them silently.
4. The baseline is re-committed at 1.0.0, after the TASK-086/087 decisions.
5. AlphaModule built against the nuget.org RadKit.Revit.SDK 0.9.1 package (there is no v0.9.1 git tag; alternatively a named commit) loads Active on the 1.0 release candidate on Revit 2025 and 2026, recorded in the RC record.
```

### TASK-035

```text
Title: Module template that owns all plumbing (both years, headless and in-Revit tests, deploy, pack): first button in Revit in 10 minutes or less
Milestone: m-13 (RV1-G — Author Onramp)
Priority: High
Labels: route-to-v1, dx, template
Depends on: the per-year packaging task (V1-18), TASK-126, the module AGENTS.md task (V1-22)

Description:
V1-21 (Must-v1): the single highest-leverage author-onramp item (PY-01). Prerequisites are done: SDK and SDK.Testing are on nuget.org per Revit year (TASK-034, TASK-121), and module build plumbing ships in the SDK package (TASK-084). First decide the form: a dotnet new template package (reserve its ID early; doc-005 line 26) or a GitHub template repository. Original estimate: about 2 ideal dev-days; re-estimate for the widened scope.
Template contents: a solution with the module project (RadKitModule=true, a fresh GUID, matched assembly, entry-type and namespace tokens per docs/conventions/module-naming.md); the R25/R26 configurations with per-year lockfiles and global.json; a headless test project (xunit.v3 on MTP, SDK.Testing fakes); an in-Revit test project (ricaun.RevitTest, with its nested global.json for VSTest); one sample RadKitCommandBase command split into a pure functional core and a thin Revit shell; an icons folder; the packaging target (V1-18); a CI workflow for both years; a README; and AGENTS.md (V1-22).

Acceptance criteria:
1. The form is decided and recorded (dotnet new package or template repo). If it is a package, its ID is reserved on nuget.org.
2. Timed on a clean VM per V1-21 (Revit 2025 and 2026, the pinned .NET SDK, the RAD·kit bundle installed with the publisher prompt already answered, a cold NuGet cache, no IDE): from dotnet new (or clone) to the sample button working in Revit 2026 takes 10 minutes or less, Revit launch excluded. The timing is recorded in the RC record.
3. The headless suite passes out of the box for Release R25 and Release R26 with zero warnings.
4. The in-Revit suite passes against Revit 2025 and Revit 2026 (Viewer mode).
5. The sample command is split into a pure functional core and a thin imperative shell. Unit tests use SDK.Testing fakes and integration tests use the ricaun harness.
6. One command produces {id}-{version}-revit2025.zip and -revit2026.zip, including private dependencies, and each installs via a path source.
7. The template ships AGENTS.md (V1-22) and a README covering setup, the test tiers, deploy, pack and publish, and the functional-core/imperative-shell pattern.
8. The template's own CI builds and tests both years.
```

### TASK-085

```text
Title: Author documentation for 1.0: 0-to-1 module guide, manifest reference, packaging and publishing guide, testing guide (PY-03)
Milestone: m-13 (RV1-G — Author Onramp)
Priority: High
Labels: route-to-v1, docs
Depends on: TASK-035 (template), the per-year packaging task (V1-18), the install-from-file task (V1-17)

Description:
V1-40 (Must-v1). command-authoring.md starts mid-journey and module-csproj.md covers only the csproj. There is no 0-to-1 guide, no reference for module.huml fields, and no guide to packaging and publishing a module. installation.md:63-67 still defers distribution to "once RV1-F lands". Write the author set against the shipped 1.0 behaviour. The README links to the user and admin documents (installation.md, core-config.md, README.md:68-74) belong to the user and admin documents task (V1-39), not this one.

Acceptance criteria:
1. docs/conventions/module-authoring.md walks 0-to-1 from the template: anatomy (csproj with RadKitModule, module.huml, entry class, icons with the _D/_L convention), the GUID/assembly/entry-type coupling and its failure modes, local deploy per year, the first command (linking command-authoring.md), and the rebuild-and-reload loop including recovery from Error.
2. A manifest reference page lists every module.huml field with type, default, soft-fail or hard-fail behaviour and the compatibility gates (min/max-revit-version, min-core-version, RevitAPI major, SDK reference). It is checked against ModuleManifest.
3. A packaging and publishing guide covers the {id}-{version}-revit{year}.zip naming rule, the packaging command, private dependencies and the Default-ALC shared set (RadKit.Revit.SDK, Revit, Nice3point.Revit, Wpf.Ui, System.*, Microsoft.*; ModuleLoadContext.cs:16-24), publishing to a local folder, a UNC share and a GitHub release, and how users install the module the first time.
4. An author testing section (headless tier with SDK.Testing fakes, in-Revit tier with ricaun, both years) links docs/conventions/testing.md.
5. The README Documentation list links every author document. A read-through verifies every path and command against 1.0.
```

### TASK-086

```text
Title: Typed module settings: GetSettings<T>/SaveSettings<T> over the data directory, without pinning the module ALC (PY-04)
Milestone: m-13 (RV1-G — Author Onramp)
Priority: Medium
Labels: route-to-v1, sdk

Description:
V1-25 (Should-v1). IRadKitServiceProvider.GetDataDirectory() returns a raw path, so every module hand-rolls path joining, file I/O and a serialiser. Add GetSettings<T>() and SaveSettings<T>(T) against {dataDir}/settings.huml, the compiled analogue of pyRevit's script.get_config/save_config. Keep the SDK surface Revit-free and the POCO constraints consistent with .claude/rules/huml.md.
Constraints: (1) This adds SDK public surface, so it must land before the 1.0.0 API baseline (TASK-131) or wait for 1.1 (versioning.md:18-25). (2) The SDK package has no Huml.Net dependency; keep it that way and let Core serialise. Huml.Net holds static per-Type caches (e.g. PropertyDescriptor's ConcurrentDictionary keyed by Type), and a module POCO type cached by Core's Default-ALC serialiser would pin the collectible module ALC (.claude/rules/loader.md). Choose a design that cannot pin, for example a cache-free path or serialising inside the module's context, and prove it. (3) The data directory is shared across Revit years by policy, so the settings file is too. Document this.

Acceptance criteria:
1. A module can round-trip a settings POCO with one call each way, with no paths or serialisers in module code.
2. A missing or corrupt settings file degrades gracefully: defaults are returned, a warning is logged and the module does not fail.
3. Headless unit tests cover round-trip, missing-file and malformed-file cases, each seen failing first.
4. A headless unload test (the ModuleUnloadCollectionTests pattern) proves that a module which used GetSettings/SaveSettings still collects after unload.
5. FakeRadKitServiceProvider supports the new members headlessly, and existing IRadKitServiceProvider implementers do not break (default interface members or a separate interface).
6. Documented in the module-authoring guide with an example, including the settings file location shared across Revit years.
7. Merged before the 1.0.0 API baseline is committed, or re-milestoned to 1.1 by owner decision.
```

### TASK-087

```text
Title: UI-service edges: command-link Choose, file/folder pickers; refit the samples off raw TaskDialog (PY-05)
Milestone: m-13 (RV1-G — Author Onramp)
Priority: Medium
Labels: route-to-v1, sdk

Description:
V1-25 (Should-v1). Both samples bypass the service the SDK provides: HelloCommand (AlphaModule.cs:55) and BetaCommand (BetaModule.cs:64) call raw TaskDialog.Show, which teaches newcomers the unsmoothed path at the place they copy from. IRadKitUiService also stops short of the two dialogs Revit developers hand-roll most: a command-link chooser and file/folder pickers (pyRevit's pick_file/pick_folder and CommandSwitchWindow). Add Choose(...), PickFile and PickFolder with Revit/BCL-only signatures (no System.Windows.* in SDK signatures), and refit both samples. These are SDK surface additions, so they land before the 1.0.0 API baseline (TASK-131) or wait for 1.1.

Acceptance criteria:
1. IRadKitUiService gains a command-link Choose and PickFile/PickFolder with Revit/BCL-only signatures. FakeRadKitUiService stays headless-constructable, and the default-interface-member rule is respected where Revit types appear.
2. Both sample commands use the UI service instead of raw TaskDialog.Show.
3. Headless tests cover the fakes' scripted behaviour for the new members, seen failing first.
4. The members are documented (XML docs gate) and shown in the module-authoring guide.
5. Standard verification passes for both Revit years. A manual 2026 smoke of Choose, PickFile and PickFolder is listed for the user.
6. Merged before the 1.0.0 API baseline is committed, or re-milestoned to 1.1 by owner decision. If it lands after 1.0.0, the new members are default interface members, so that TASK-131's API check passes and third-party implementers do not break.
```

### TASK-125

```text
Title: SDK-reference compatibility gate: reject a module built against a newer RadKit.Revit.SDK than Core's, at load and at stage/apply/reconcile
Milestone: m-4 (RV1-F — Updater v1)
Priority: High
Type: feature
Labels: route-to-v1, loader, updater (replace the single label "route-to-v1 dx")

Description:
V1-05 (Must-v1). Modules bind RadKit.Revit.SDK through Core's Default ALC (ModuleLoadContext.cs:16-24), which refuses a reference to a higher version than the copy Core loaded. Since TASK-121 the SDK AssemblyVersion is {major}.{minor}.0.0 (versioning.md:18-25). ModuleCompatibilityGate checks only the manifest and the RevitAPI reference (ModuleCompatibilityGate.cs:33, 78), so a module built against a newer SDK minor fails late and opaquely. Add a metadata-only CheckSdkReference(assemblyPath, coreSdkVersion) beside CheckRevitApiReference (System.Reflection.Metadata; no load, nothing locked). Call it in ModuleLoader before activation and in UpdateStaging.CheckInstallable, which covers stage, in-session apply and startup reconcile. As a backstop, report a FileLoadException binding RadKit.Revit.SDK during activation as a named Error. The RADKIT004 build check (original AC#1) moves to a separate Should-v1 task in RV1-G (V1-25). Coordinate with TASK-142, which uses the same choke point.

Acceptance criteria:
1. A module whose RadKit.Revit.SDK AssemblyRef is higher than Core's loaded SDK AssemblyVersion lands in Error at load with a message naming both versions (headless test, seen failing first).
2. The same package offered as an update is rejected at stage, at in-session apply and at startup reconcile, before any unload, and the installed module is left untouched (UpdateStagingTests).
3. An equal or lower SDK reference, and an assembly with no SDK reference, are still accepted.
4. A FileLoadException binding RadKit.Revit.SDK during activation is reported as an Error naming the SDK assembly and both versions where known.
5. versioning.md and the manifest reference page document the gate.
```

### TASK-126

```text
Title: Module deploy and packaging include the module's private dependencies (runtime closure minus the Default-ALC-shared set)
Milestone: m-13 (RV1-G — Author Onramp)
Priority: High
Type: bug
Labels: route-to-v1, dx, sdk (replace the single label "route-to-v1 dx")

Description:
V1-18 (Must-v1); a shipped bug under V1-31. RadKitDeployModule (RadKit.Revit.SDK.targets:59-73) copies only the module dll/pdb, module.huml and icons. A module with a private PackageReference deploys without it and fails at runtime, although ModuleLoadContext resolves module-local assemblies with AssemblyDependencyResolver (ModuleLoadContext.cs:50). Documenting the limitation no longer meets v1: the per-year zip must carry private dependencies. Define one item set: the module's runtime copy-local closure, plus the .deps.json if the resolver needs it (verify), minus the Default-ALC-shared prefixes (RadKit.Revit.SDK, RevitAPI, RevitAPIUI, AdWindows, Nice3point.Revit, Wpf.Ui, WPF assemblies, System.*, Microsoft.*, netstandard, mscorlib; ModuleLoadContext.cs:16-24). Use the same set in the deploy target and the packaging target (V1-18 task). Ship the fix in the next SDK minor.

Acceptance criteria:
1. A fixture module with a private NuGet dependency deploys it, loads Active and calls into it, on both years.
2. The packaging target's zips contain the same dependency set, and a module installed from them via a path source resolves the dependency.
3. Shared assemblies (SDK, Revit, Nice3point.Revit, Wpf.Ui, System.*, Microsoft.*) never land in a module folder or zip (test or target check).
4. module-csproj.md and the packaging guide document the rule that a System.* or Microsoft.* package always resolves from Core's Default ALC and cannot be private.
5. Per build.md, deploy output for a module without private dependencies is shown to be byte-identical before and after, for both years.
```

### TASK-6

```text
Title: Declarative event hooks: module.huml-declared Revit event handlers routed by a Core dispatcher (design spike first)
Milestone: m-21 (Ideas)
Priority: Low
Labels: framework, sdk, post-v1

Description:
Post-v1 (docs/audit/2026-12/00-v1-definition.md, out-of-scope list; OD-10 split). The diagnostics half (former AC#5-6) moved to TASK-039 (Should-v1, V1-36). Modules now subscribe to Revit events by hand in OnRevitStartup and must unsubscribe in OnUnload (EventTracker helps, but it is still manual). The goal is HUML-declared handlers: a module lists the events it handles in module.huml, and a Core dispatcher routes them to the module's handler, with no subscription boilerplate. pyRevit precedent: hooks/ scripts named after events (doc-opened, doc-synced, view-activated, command-before-exec and others). The prerequisite TASK-088 (unified manifest walk) is Done. Hooks add SDK and manifest surface, so they ship in a 1.x minor (versioning.md:18-25), and the 1.0 API baseline and manifest schema must not block them.
Design questions: handler exposure (named method, attribute or SDK interface); the first event set (doc-opened, doc-closed, view-activated, doc-synced); per-hook error isolation; hot-reload safety.

Acceptance criteria:
1. A design decision on handler exposure, the first event set, error isolation and unload safety is recorded in docs/decisions.
2. Modules declare event handler registrations in module.huml with no manual subscribe or unsubscribe in C#.
3. The Core dispatcher routes at least doc-opened, doc-closed and view-activated to registered handlers.
4. An exception in a hook handler is caught and logged without affecting Revit or other modules.
5. Hooks are unregistered when a module unloads, and a headless unload test proves the module ALC still collects.
6. The manifest reference and the module-authoring guide document hooks.

Definition of Done: project defaults (backlog/config.yml).
```

### TASK-039

```text
Title: Copy Diagnostics: one action collecting versions, modules and states, paths, sources, recent errors, proxy-slot use and unload outcomes
Milestone: m-3 (RV1-H — Diagnostics and Supportability; if OD-10 is declined, keep m-3 as is)
Priority: Medium
Labels: route-to-v1, supportability

Description:
V1-36 (Should-v1). Merges TASK-6 AC#5-6 (the diagnostics half, split out per OD-10) with this task's original scope (.Analysis/Review_20260621.md §7.4, git-ignored). Support currently has only the About dialog (version and counts, AboutCommand.cs:17-23), a startup log line for proxy-slot use (ProxyTypePool.cs:101-122), log-only unload timeouts (ModuleLoader.cs:635) and bootstrap.log, which no Core code reads. pyRevit precedent: pyrevit env [--json] and doctor. Keep collection Revit-free: build a snapshot, then format it in a pure function, so the report is headless-testable. A startup notice naming failed modules is not part of this task (Post-v1, TASK-096).

Acceptance criteria:
1. A "Copy Diagnostics" action (Core ribbon panel or Module Management) collects: Core and Bootstrap versions, Revit version and build, .NET runtime version, the running Revit year, the config path, the Modules, Staging, Logs and Data paths, and the configured sources (name and type only).
2. For each module: id, GUID, version, state and error message, with counts of Active, Error and Disabled modules.
3. Proxy-slot utilisation for each pool (command, link, availability).
4. Recent ALC unload outcomes (collected or timed out), the last N Warning/Error log entries, and the last bootstrap.log apply or quarantine outcome.
5. The report is copied to the clipboard and saved as a timestamped file in the logs folder. Collection never throws: a section that fails is reported as unavailable.
6. The formatter is covered by headless tests over a snapshot, seen failing first.

Definition of Done: project defaults (backlog/config.yml).
```

### TASK-044

```text
Title: IRevitCommandContext v2 — orchestration helpers on demand (transaction group, failure handling, value-returning transaction)
Milestone: m-21 (Ideas)
Priority: Low
Type: enhancement
Labels: sdk, commands, post-v1

Description:
Why: TASK-023 shipped a deliberately thin IRevitCommandContext (src/RadKit.Revit.SDK/IRevitCommandContext.cs:30-88: HasActiveDocument, UiApplication, ActiveUiDocument, ActiveDocument, SelectedIds, Selection and one RunTransaction(name, Action<Document>)). pyRevit's API wrapper offers transaction helpers and failure handling (P-H01). Add richer orchestration only when a real command needs it:
- a TransactionGroup / sub-transaction runner for grouped undo;
- an IFailuresPreprocessor (failure-handling options) hook on RunTransaction;
- a value-returning transaction (an extension method over RunTransaction needs no interface change);
- a fakeable selection seam only when a headless test must vary the selection.
1.x constraint: from 1.0.0 the SDK public API is frozen (V1-27). This interface is implemented by Core's RevitCommandContext, the SDK's NullRevitCommandContext, SDK.Testing's FakeRevitCommandContext and possibly by authors. An abstract member added in 1.x breaks every external implementer, so add extension methods or default interface members only. Keep the orchestration-only rule: never wrap Document or Element.

Acceptance criteria:
1. Each added member names a consumer (a command or test in this repo or a module-family repo), recorded in the task.
2. Additions are extension methods or default interface members; existing IRevitCommandContext implementers compile and run unchanged (minor version bump only).
3. Orchestration-only rule kept: no Document/Element wrapping, no System.Windows.* in SDK signatures.
4. FakeRevitCommandContext and NullRevitCommandContext cover every new member; docs/conventions/command-authoring.md and .claude/rules/commands.md are updated.
```

### TASK-045

```text
Title: Prove the in-Revit-only SDK.Testing fakes (FakeOutputChannel, FakeRevitCommandContext) under ricaun before the 1.0 API freeze
Milestone: m-13 (RV1-G — Author Onramp)
Priority: Medium
Labels: testing, sdk, route-to-v1
Depends on: TASK-110 (2025-format fixture, AC#5 there) for AC#3
Related: TASK-035 (template)

Description:
Why: RadKit.Revit.SDK.Testing ships on nuget.org (TASK-034), and its public API is frozen at 1.0.0 (V1-27). FakeOutputChannel and FakeRevitCommandContext name Revit types, so they work only inside Revit (.claude/rules/testing.md:52; docs/conventions/command-authoring.md:115-118). No in-Revit test constructs either, so a signature defect found after 1.0 could force a breaking change (a behavioural defect can be fixed in a patch). v1 tag: Should-v1 as risk reduction for V1-27; if the owner reads the one-criterion rule (00:174) strictly, Post-v1. The module template's in-Revit test project (TASK-035, V1-21) is the natural consumer. Already done: the tier split is documented (docs/conventions/testing.md, integration-testing.md) and SDK.Testing is packaged. Deferred: a recording IOutputChannel would have to live in the SDK assembly (.claude/rules/testing.md:38-41) and would add SDK surface, so it must land before 1.0.0 or wait for 1.1.

Acceptance criteria:
1. An in-Revit NUnit test in src/RadKit.Revit.SDK.IntegrationTests runs a RadKitCommandBase command against FakeOutputChannel and asserts on Entries/Lines, including one WriteElementLink entry.
2. An in-Revit test drives a command through FakeRevitCommandContext's Set* helpers (active document from the fixture model, selected ids, transaction result) and asserts the outcome.
3. Both pass on Revit 2025 and 2026 via tools/run-integration-tests.ps1, with build numbers and counts recorded in the task.
4. The module template's in-Revit sample test (TASK-035) uses the same pattern, or the task records why not.
5. command-authoring.md drops the stale "(M04)" reference and links the in-Revit example.
```

### TASK-048

```text
Title: Decide and add in-Revit coverage for the typed SelectFromList wrappers; fix the duplicate "All" group label
Milestone: m-20 (Mop-up)
Priority: Low
Type: task
Labels: testing, ui, post-v1

Description:
Deferred from TASK-15, whose final summary records the wrappers as manual-in-Revit only and defers automated coverage here; no manual run is recorded. The typed wrappers SelectViews, SelectViewTemplates, SelectSheets and SelectLevels (src/RadKit.Revit.SDK/Ui/IRadKitUiService.cs:98,117,135,154) name Revit types, so they cannot be tested headless. Only the WPF-free SelectionListModel grouping is tested (SelectionListModelTests). 00 lists this task as related to V1-29 (00:103), and the wrappers are SDK default interface members frozen at 1.0 (V1-27), so at least one recorded smoke before 1.0 is worth having; a behaviour fix can still ship in 1.0.x. The dialogs are modal, so test at the row-building layer or keep the check manual. Known limitation: the group drop-down reserves "All" at index 0 (src/RadKit.Revit.Core/UI/SelectFromListWindow.cs:38,135-140), so a real group named "All" appears twice (selection is by index, so it is safe).

Acceptance criteria:
1. Decision recorded: which wrapper behaviours are automated in-Revit and which stay manual, with the reason.
2. If automated: an in-Revit test against Fixtures/sample.rvt asserts the rows each wrapper builds (labels, groups, default group) without showing the modal window.
3. A group literally named "All" is distinguishable from the no-filter entry (e.g. label "(All groups)"), or the limitation is documented in the IRadKitUiService XML doc.
4. The typed wrappers, the group drop-down and the dark TextBox/ComboBox templates are listed steps in the revit-manual-test-checklist skill and in the release-candidate checklist (V1-30), so they get one recorded smoke on both years before 1.0.
```

### TASK-056

```text
Title: Proxy-slot pools: parameterise the ceiling and reclaim slots — only if TASK-132 keeps the pools
Milestone: m-21 (Ideas)
Priority: Low
Type: enhancement
Labels: ribbon, commands, post-v1
Dependencies: TASK-132

Description:
The pre-compiled pools (256 command / 64 link / 256 availability; src/RadKit.Revit.Core/Commands/ProxySlotPoolSpec.cs:24,30,36) are a global ceiling across all modules. The spec and the generated RadKitProxySlots.cs are pinned together by ProxySlotDriftTests (TASK-075), but regeneration is manual: there is no generator under tools/. Slot keys (module GUID, panel and button; ProxyTypePool.cs:93) are never released (ProxySlotCounter.cs:47-61), so renamed buttons and removed modules burn slots until Revit restarts. Running out is already non-fatal (placeholder plus startup audit, .claude/rules/commands.md:51-77). TASK-132 may remove the pools altogether, so start only if its AC#5 decides to keep them. Documenting the ceiling for authors belongs in TASK-085.

Acceptance criteria:
1. Work starts only if TASK-132 decides to keep the pools; otherwise archive this task as superseded, naming TASK-132.
2. RadKitProxySlots.cs is regenerated by a script or MSBuild step driven by ProxySlotPoolSpec, documented in .claude/rules/commands.md.
3. A module's slots are released on unload, and a renamed button frees its old slot, while unchanged buttons keep their slot across hot reload (headless ProxySlotCounter tests).
4. Pool sizes are chosen from measured utilisation (startup audit logs) and the choice is recorded.
```

### TASK-108

```text
Title: Bring the design spec in line with shipped behaviour (.NET runtimes, compatibility gates, config, error routing)
Milestone: RV1-I — 1.0 Documentation & Legal (new; until it exists, m-20 Mop-up)
Priority: Medium
Type: docs
Labels: docs, route-to-v1

Description:
Why: CLAUDE.md calls docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md the full design spec, so agents and contributors rely on it, but it contradicts shipped behaviour (V1-41). Drift found on 2026-12-06:
- :48 "Revit 2026 = .NET 9"; :53 Core multi-targets net8/net9; :63 module multi-target net9. Every project targets net8.0-windows, and 2025.5/2026.5 run it on .NET 10 (.claude/rules/build.md:25).
- :286 the loader scans %APPDATA%/RadKit/Revit/2025/Modules, but the default is {year} (CoreConfig.cs:62). The running year comes from ControlledApplication.VersionNumber, passed through the ModuleLoader constructor.
- :289 step b lists only min-core and min/max Revit. Add the RevitAPI-major gate (TASK-127), state that a malformed min-core-version is a hard load error (versioning.md:87-89), and link ModuleCompatibilityGate and docs/conventions/versioning.md.
- :557-560 the config sample has no year scoping and keeps the deprecated store-url. Point to docs/conventions/core-config.md.
- :594 "shown via TaskDialog". RadKitCommandBase failures go to the Output window with a traceback (RadKitCommandProxy.cs:116-124); plain IExternalCommand and pre-instantiation failures still return Result.Failed with a message that Revit shows (:126-131). Describe both paths.
- :602 "skipped with a log warning". Gates hard-fail to ModuleState.Error and name both versions (versioning.md:80-93).
- :70 and the store sections describe the Post-v1 store; mark them as such.

Acceptance criteria:
1. Searching the spec for ".NET 9" and "net9.0" finds nothing.
2. The gate sections describe Error-state behaviour, name every load gate (min/max Revit, min-core including the malformed-value hard fail, RevitAPI major, plus the SDK-reference gate once V1-05's task lands), state where the running year comes from, and link ModuleCompatibilityGate and docs/conventions/versioning.md.
3. The config, paths and error-routing sections match docs/conventions/core-config.md and the code: year-scoped Modules default, no store-url, RadKitCommandBase failures to the Output window with a traceback, and plain IExternalCommand failures to Revit's failure message.
4. Store and catalogue sections are marked Post-v1.
5. A status line at the top names the commit the spec was last checked against.
```

### TASK-111

```text
Title: Warn on or migrate legacy pre-1.0 per-user state at startup: year-literal modules-directory and the un-scoped disabled-modules.txt
Milestone: m-18 (RV1-E — Release Engineering)
Priority: High
Type: bug
Labels: loader, config, route-to-v1
Related: TASK-110

Description:
Why: TASK-081 year-scoped runtime state, and commit df76361 changed the generated default to %APPDATA%\RadKit\Revit\{year}\Modules (src/RadKit.Revit.Core/Config/CoreConfig.cs:62). Nothing migrates or flags state written by earlier builds; src/RadKit.Revit.Core/Config/ contains no migration code. The legacy state comes from pre-TASK-081 dev builds: the generated default was ...\2025\Modules from b2c3b16 until 4cf6d79 (2026-06-20), then ...\2026\Modules until df76361. 0.9.x releases already write {year}, but V1-43's acceptance runs on exactly such a dev machine. Two leftovers:
(1) A config.huml generated before df76361 keeps a year literal, because ConfigLoader writes defaults only when the file is missing (ConfigLoader.cs:49-50). The other Revit year then scans and watches the wrong Modules folder: the side-by-side clash seen on 2026-12-06 (V1-03; the dev machine's config.huml:4).
(2) FileDisabledModulesStore.Load reads the legacy un-scoped disabled-modules.txt whenever a year has no file of its own (DisabledModulesStore.cs:55-58), with no end date. Deleting the fallback without migrating would drop the legacy disables.
ConfigLoader's documented contract is to leave the on-disk file untouched so the user can fix it (ConfigLoader.cs:36-39), and config.huml is shared by both Revit years, which can start together. V1-43 accepts a warning instead of a rewrite.

Acceptance criteria:
1. At startup, a modules-directory containing a year literal that differs from the running year (including both historical generated defaults, ...\RadKit\Revit\2025\Modules and ...\RadKit\Revit\2026\Modules) produces one warning naming the literal, the running year and the one-line fix ({year}). The file is not modified. An in-place rewrite is allowed only by recorded owner decision, under a cross-process lock with an atomic write, with the contract change recorded in core-config.md.
2. The legacy disabled-modules.txt is copied once into the year-scoped file of each supported year (2025, 2026) that lacks one, then renamed to disabled-modules.legacy.txt; FileDisabledModulesStore.Load no longer reads the legacy path.
3. Headless tests cover: each historical default warned under the other year; a {year} value not warned; a custom literal warned and not rewritten; the disabled list migrated for both years; a second start does nothing.
4. docs/conventions/core-config.md and .claude/rules/loader.md describe the warning and the migration and drop the fallback text.
5. V1-43 acceptance run recorded in the release-candidate doc: the owner upgrades the dev machine's 0.9.1 state on both years, and each year loads its own Modules folder or the warning names the literal.
```

### TASK-112

```text
Title: Dev deploy leaves orphaned files: mirror the module deploy folder; clean or document Core's Addins\{year} deploy
Milestone: m-13 (RV1-G — Author Onramp)
Priority: Medium
Type: bug
Labels: dx, build, route-to-v1
Related: TASK-126, TASK-035

Description:
Why: both deploy targets only ever add files: RadKitDeployModule (src/RadKit.Revit.SDK/build/RadKit.Revit.SDK.targets:59-76) and DeployAddin (src/RadKit.Revit.Core/RadKit.Revit.Core.csproj:120-133). A stale DLL keeps resolving after its dependency is removed, which is how the missing-Wpf.Ui bug stayed hidden (TASK-093). Once TASK-126 deploys private dependencies, a removed or renamed dependency will linger in the module folder and hide a missing-runtime bug that a fresh machine would hit, which the template's inner loop (V1-21, V1-24) must not do. Mirroring the module folder is safe: it belongs to the module, it is unlocked during a session (modules load from shadow copies) and by convention it holds no data (module data lives under %APPDATA%\RadKit\Revit\Data\{module-id}, docs/conventions/core-config.md:44-46). Core's Addins\{year} folder is shared with other add-ins and locked while Revit runs, so it needs an owned-file list, a clean script or a documented manual step.

Acceptance criteria:
1. After RadKitDeployModule, the module deploy folder holds exactly the module assembly, its pdb, module.huml, icons and (with TASK-126) its private dependencies; files from earlier builds that are no longer produced are deleted.
2. A Core dev deploy cannot leave a no-longer-produced RAD·kit file in Addins\{year}: the mechanism (owned-file list, tools/clean-deploy.ps1 or a documented manual step) is chosen and recorded, and other add-ins' files are never touched.
3. For an unchanged module, deploy output is byte-identical before and after the change on both years (.claude/rules/build.md, "Changing these files").
4. No new MSBuild property is added, or any that is added lands before 1.0.0 and is listed in the V1-27 frozen-surface document.
5. docs/conventions/module-csproj.md states that a module must not write files beside its DLL (use the data directory), because the deploy mirror deletes files it did not produce.
```

### TASK-113

```text
Title: Run the in-Revit integration tier in CI (self-hosted Revit runner, signed build)
Milestone: m-21 (Ideas)
Priority: Low
Type: enhancement
Labels: testing, ci, post-v1
Related: TASK-141, TASK-114, TASK-110

Description:
Hosted runners carry no Revit, so CI (TASK-090) runs only the headless tier (.claude/rules/build.md:78). For 1.0 the owner's local tools/run-integration-tests.ps1 run on each year covers V1-29. Moving the tier into CI needs: (1) a build Revit loads unattended, which means a trusted certificate on the runner (TASK-046's self-signed trust is enough on a self-hosted runner; TASK-114 for public builds); (2) a self-hosted Windows runner with Revit 2025 and 2026 (Viewer mode, an Autodesk-licensed install of about 15 GB); (3) a 2025-format fixture (TASK-110 AC#5 in its proposed text). pyRevit's CI launches signed builds in Revit 2022–2027 to check that no unsigned-add-in dialog appears (docs/ci-cd.md, P-I02). Revisit the choice of adapter with TASK-141.

Acceptance criteria:
1. Runner decision recorded (self-hosted Windows with Revit 2025 and 2026 in Viewer mode, or not pursued), with licence and maintenance cost.
2. A CI job runs the in-Revit suite for both years on master and publishes pass/fail/ignored counts.
3. The job fails on any failed or ignored test and on Revit's unsigned-add-in prompt.
4. The Hosted CI section of .claude/rules/build.md is updated.
```

### TASK-115

```text
Title: Distinct icon and accurate tooltip for the Update Modules button
Milestone: m-20 (Mop-up), or fold into the V1-09 "update one" task when it is created
Priority: Low
Type: chore
Labels: ux, ribbon (remove route-to-v1)

Description:
The Update Modules stacked button (src/RadKit.Revit.Core/App.cs:446-456) reuses modules_16.png, the same icon as the Modules button above it (App.cs:435). Its tooltip (App.cs:454) promises "install available module updates", but the command also stages a RAD·kit Core self-update (UpdateModulesCommand.cs:94-98). The V1-09 "update one" work will redesign this button and dialog; do both together if that happens first.

Acceptance criteria:
1. A distinct 16 px update icon with _D/_L variants, generated by the Icon Helper, committed under src/RadKit.Revit.Core/Resources/ and theme-tracked like the Output button.
2. The label and tooltip say the button checks and updates RAD·kit Core and modules.
3. Manual smoke on 2025 and 2026 in both themes: the icon is distinct and readable.
```

### TASK-116

```text
Title: Download progress and cancel for module and Core updates (keep Revit responsive)
Milestone: m-4 (RV1-F — Updater v1)
Priority: Medium
Type: feature
Labels: updater, ux, route-to-v1
Related: the V1-13 bounded source-check task (Must-v1; do that first and share its async/progress pattern)

Description:
V1-45 (Should-v1). UpdateModulesCommand downloads the Core bundle (UpdateModulesCommand.cs:148) and each module zip (:179) synchronously on the Revit UI thread. A slow share or a large Core bundle freezes Revit with no feedback and no way to cancel. V1-45 requires progress and cancel. Route downloads through IProgressScope (dispatcher-pumped, with a Cancelled flag; src/RadKit.Revit.SDK/Ui/IProgressScope.cs) or a background download that hands off to the UI thread for the apply. A cancel must leave nothing half-staged: staging extracts to .tmp-* and renames atomically.

Acceptance criteria:
1. Module and Core bundle downloads show per-item progress (bytes or a percentage).
2. Cancel stops the download, leaves no partial staged item (only .tmp-* folders, swept by the next reconcile) and reports "cancelled" in the Output block.
3. Manual run with a throttled source (slow SMB share or throttling proxy): Revit repaints and stays responsive during the download.
4. Stage, swap and apply still run on the UI thread with no dispatcher deadlock; a headless test covers the download/cancel logic.
5. The "download runs synchronously" bullet in .claude/rules/updater.md (line 99) is replaced.
```

### TASK-117

```text
Title: Before the 1.0 bootstrap and config freeze: owned-file sync for the Core apply, and remove the deprecated store-url
Milestone: m-4 (RV1-F — Updater v1)
Priority: Medium
Type: task
Labels: updater, route-to-v1
Related: the V1-44 bootstrap-contract task and the V1-11 rollback task (both touch CoreStagedUpdate)

Description:
(1) CoreStagedUpdate.Apply overlays the payload (src/RadKit.Revit.Bootstrap/CoreStagedUpdate.cs:27-33), so files a new Core drops linger and can hide missing-runtime bugs (the same class as TASK-112). The apply runs inside RadKit.Revit.Bootstrap, which is never self-updated (:35-36, :141). Every 1.x install therefore keeps the 1.0 apply semantics until the bundle is reinstalled (V1-44), so this change must land before 1.0 or it will never reach self-updated installs. (Installs self-updated from 0.9.x keep the 0.9.x bootstrap's overlay semantics; V1-43's reinstall path covers them.) The install directory is the folder holding Bootstrap.dll (Bootstrap.cs:27). In a dev deploy that is %APPDATA%\Autodesk\Revit\Addins\{year}\, shared with other add-ins, so the sync may delete only files RAD·kit installed.
(2) CoreConfig.StoreUrl (CoreConfig.cs:22, :116-119) has been deprecated since TASK-091. Remove it before 1.0.0 so the frozen config.huml schema (V1-27) does not carry a dead key. 0.9.x files containing store-url still parse, because Huml.Net skips unknown keys by default (UnmappedMemberHandling = Skip) and ConfigLoader.cs:22 does not override it. Record this change to docs/decisions/2026-07-05-update-sources-model.md:34 ("remove post-V1") as an owner decision.

Acceptance criteria:
1. The Core payload carries an owned-file manifest. The bootstrap deletes only files listed in the previous manifest and absent from the new one, and never deletes RadKit.Revit.Bootstrap.dll, RadKit.addin or unlisted files.
2. Deletions are journaled and restored by the backup-done recovery path, the same as overwrites (headless CoreStagedUpdateTests).
3. The manifest format is part of the V1-44 Bootstrap-to-Core contract document.
4. store-url is removed from CoreConfig, its Normalize branch and CoreConfigTests; a headless test shows a 0.9.x config.huml containing store-url still loads with every other value intact; core-config.md and the decision record are updated.
```

### TASK-129

```text
Title: radkit-module-pyrevit-tools: merge the stacked branches, add the GPL-3.0 LICENSE, lockfiles, a remote and CI
Milestone: m-20 (Mop-up)
Priority: Low
Type: chore
Labels: dx, module-family
References: ../radkit-module-pyrevit-tools

Description:
Sibling repo state on 2026-12-06 (read-only check): master is at 0329261. The TASK-121 plumbing (bcfd50d, 8e11925), the M2.5/M2.6 Wipe UX (e9e0124), the min-core-version change (c7d781d) and the TASK-130/140 fixes (b972ecc, 8a832a3, f6ed32f) sit on stacked local branches that were never merged, and there is no remote. README.md:14 links a LICENSE that does not exist, although the Wipe commands are derived from GPL-3.0 pyRevit (README.md:7-11). There is no packages.*.lock.json (RAD·kit uses NuGetLockFilePath = packages.$(RevitYear).lock.json) and no CI. The LICENSE must exist before the repo is published or used as the GitHub-channel test module (V1-16, V1-30).

Acceptance criteria:
1. fix/task-130-140-wipe-constraints, which contains chore/task-121-radkit-module-plumbing and feat/module-ux-m2.5-m2.6, is merged to master and the merged branches are deleted.
2. LICENSE (full GPL-3.0 text) is present and linked from README.md.
3. Per-year lockfiles are committed, and a locked restore works for 2025 and 2026.
4. A remote exists; CI builds Release R25 and R26 and runs dotnet format --verify-no-changes on RadKit.Module.PyRevitTools.sln.
```

### TASK-133

```text
Title: Output window: a minimised window is never unrecoverable (ribbon button, command output and error tracebacks restore it)
Milestone: m-19 (Bug Fixes)
Priority: Medium
Type: bug
Labels: ux, output-window
References: src/RadKit.Revit.Core/UI/OutputWindow.cs

Description:
Why (user smoke, 2026-12-05, Revit 2026.5): the Output & Log window has a Minimise caption button (OutputWindow.cs:261-263), but it is an owned tool window with ShowInTaskbar = false (:146). When minimised it gets no taskbar entry and Windows parks it as a stub, so it is sometimes unrecoverable. All three surfacing paths ignore WindowState:
- the ribbon Output/Log button calls ShowOrActivate, which only calls Activate() on an existing window (:55-70);
- a failing RadKitCommandBase command writes its traceback and calls ShowOrActivate(showOutputTab: true) (RadKitCommandProxy.cs:123), so the traceback can stay hidden;
- command output calls EnsureVisibleForOutput (CoreOutputChannel.cs:73,88,98), whose EnsureVisibleCore returns early whenever the window is loaded, minimised included (:87-97).
Minimising is also possible without the button (Win+Down), so the restore fix is needed whatever is decided about the button. Options: (a) remove the Minimise button (Revit's own modeless palettes do not minimise), (b) keep it and guarantee recovery, (c) roll up to a title-bar strip. Recommendation: (a) plus the restore fix. Rules: .claude/rules/output-window.md, .claude/rules/wpf.md (custom WindowChrome caption buttons need manual verification).

Acceptance criteria:
1. The chosen minimise behaviour (remove, keep or roll-up) is decided with the owner and recorded in the task.
2. The ribbon Output or Log button always restores a minimised window to Normal and activates it, however it was minimised (caption button or Win+Down).
3. A command failure restores a minimised window to Normal on the Output tab, so the traceback is visible.
4. Command output written while the window is minimised makes it visible without stealing focus from Revit, or the chosen alternative is recorded.
5. Manual smoke on 2025 and 2026: minimise (if still possible), switch apps and back, re-open from the ribbon, run a failing command; the window is recoverable every time.
```

### TASK-8

```text
Title: Command palette: find and run any loaded command by name
Milestone: m-5 (Post-V1 — Search & Settings)
Priority: Low
Labels: framework, ui, ux

Description:
Why: users must know which tab and panel a command lives on. pyRevit's Search finds and runs any command, including hidden ones (pyRevit v7.1 Search.pushbutton/script.py L19-L40). Outcome: a code-only WPF overlay (Pattern B, .claude/rules/wpf.md), opened from a Core ribbon button, that fuzzy-filters the commands of every Active module by name and tooltip and runs the chosen one through the existing proxy dispatch, exactly as a ribbon click would. Reuse the WPF-free FuzzyFilter/SelectionListModel (.claude/rules/ui-service.md). It is also the intended way to reach commands with no ribbon button (pyRevit .nobutton, P-A11; the original "delivery vehicle for no-button commands (A7)"). A manifest form for button-less commands is a follow-up; the palette lists them once it exists. A keyboard shortcut needs a spike on Revit's shortcut constraints; a ribbon button is enough for the first cut. Split from the old TASK-8: the settings dialog is now a sibling task, and the old AC#4 (startup loaded/failed summary) moved to TASK-096 (Post-v1). Post-v1 per docs/audit/2026-12/00-v1-definition.md:150.

Acceptance criteria:
1. A Core ribbon button opens the palette, and typing filters the commands of all Active modules by name and tooltip.
2. Choosing a command runs it through the same proxy dispatch as its ribbon button, with availability honoured (a greyed command cannot run).
3. Commands of Disabled or Error modules are not listed, and the list reflects reloads and updates.
4. Filtering and ranking are Revit/WPF-free and headless-tested.
5. Manual check on 2025 and 2026: open, filter, run; Escape or focus loss dismisses it.

Definition of Done: project defaults (backlog/config.yml).

New sibling task (m-5, Low; create before re-pointing TASK-059):
Title: Unified settings dialog for config.huml
Description: One dialog for the common config.huml fields instead of hand-editing. Module Management stays, because it carries the 1.0 update-one, install-from-file and remove actions (V1-09, V1-17, V1-46). The settings dialog may host it as a page but must not retire it.
Acceptance criteria:
1. The dialog edits modules-directory, developer-mode, log level and log-to-file, output-history-size, check-for-updates and sources.
2. Saved files read back through ConfigLoader with the same values (headless round-trip test), and invalid input is rejected using the same rules as ConfigLoader's fallbacks.
3. Changes that need a restart say so.
4. Module Management stays reachable.
5. Manual check on 2025 and 2026.
```

### TASK-059

```text
Title: Add a setting to suppress New/Updated ribbon highlight badges (unchanged)
Milestone: m-5 (unchanged)
Priority: Low
Dependencies: the "Unified settings dialog for config.huml" task (sibling split from TASK-8), replacing TASK-8

Description: unchanged, except:
- replace "Depends on TASK-8 (Command palette + unified settings dialog)" with "Depends on the unified settings dialog task";
- delete "(soon to be retired)" before "Module Management dialog";
- add: "AC#1 may ship on its own as a config.huml key in any 1.x minor (an additive schema change)."

Acceptance criteria: unchanged (1-3), except AC#2 reads "The setting is surfaced as a toggle in the unified settings dialog (sibling task split from TASK-8)".
```

### TASK-096

```text
Title: Surface startup problems (config.huml fallbacks and modules in Error) in the UI, not just the log
Milestone: m-5 (Post-V1 — Search & Settings)
Priority: Low
Labels: tech-debt, ux, config

Description: keep the "Origin" and "Recommendation recorded at creation" paragraphs. Replace the "Outcome" paragraph with:
Outcome: one once-per-session, never-blocking notice that surfaces (a) config.huml parse failures and per-field fallbacks (ConfigLoader.Load problems, which App.OnStartup only logs today, App.cs:125-131) and (b) modules in Error after startup (today the loaded/failed counts go only to the log, App.cs:179-180; absorbed from the old TASK-8 AC#4). Home: a standalone Output-window notice, or the unified settings dialog sibling task once it exists. Post-v1 (docs/audit/2026-12/00-v1-definition.md:150); V1-06 needs only the logging, which is met.

Acceptance criteria:
1. Config parse-failure and per-field fallback problems are visible in a UI surface without opening the log. (unchanged)
2. The surface appears at most once per session and never blocks startup. (unchanged)
3. Modules in Error after startup are named in the same notice, which points to Module Management.
```

### TASK-042

```text
Title: Document the trust model for users and admins (V1-37)
Milestone: RV1-I — 1.0 Documentation & Legal (new; until it exists, m-18 RV1-E)
Priority: High
Labels: docs, security, route-to-v1

Description:
Why: RAD·kit Core and every module run at full trust inside Revit's process. The collectible AssemblyLoadContext exists so modules can be unloaded; it does not reduce their privileges. Update sources are trusted by configuration (docs/decisions/2026-07-05-update-sources-model.md:112-117; design spec Security section :606-610). None of this appears in the user or admin documents (docs/installation.md, README.md), and V1-37 makes it a 1.0 release blocker. Points kept from the 2026-06-21 security review (git-ignored, so not in clones; §2.5): full trust is the normal model for Revit add-ins, but it must be stated; anyone who can write %APPDATA% can already run code as the user, so that is no escalation; log lines written while a command runs carry the Revit user name and the document title (RadKitCommandProxy.cs:68-73; AppLog.cs:53-55).
Scope: documentation only. The opt-in signed-module spike (old AC#2-3) is split into a Post-v1 task in m-6. The review's §6 item 2 (a switch to omit or hash User/Document in logs) is logged as a separate Post-v1 idea.

Acceptance criteria:
1. A trust section, in docs/installation.md or a new page linked from README.md and installation.md, says that RAD·kit Core and every module run at full trust inside Revit, that module isolation exists only so modules can be unloaded, and that users should install modules only from sources they trust.
2. It says that update sources are trusted by configuration. A path or github-repo source can install any module that passes the GUID and compatibility checks. 1.0 checks no module signature or hash; both are planned for after 1.0.
3. Admin guidance: whoever can write the per-year Modules folder, config.huml or a configured share can run code in Revit; publish modules from a share that only the publisher can write; turn update traffic off with an empty sources list (until V1-19 ships a policy setting).
4. It says what is Authenticode-signed (Bootstrap and Core, once V1-04 lands) and what is not (modules), and what prompt a user sees for an unsigned or unknown-publisher assembly.
5. It says that log lines written while a command runs record the Revit user name (Application.Username) and the active document title (RadKitCommandProxy.cs:68-73; output template AppLog.cs:53-55), so logs and Copy Diagnostics output should be reviewed before sharing.
6. The text agrees with installation.md and core-config.md, README.md links it, and SECURITY.md (V1-35) points to it once that file exists.

New sibling task (Post-v1):
Title: Spike: opt-in signed-module verification (require-signed-modules)
Milestone: m-6
Priority: Low
Acceptance criteria:
1. A spike evaluates checking an Authenticode or strong-name signature before module activation. Under an opt-in config flag, an unverified module goes to the Error state.
2. The spike records a go/no-go recommendation and a rough effort for full implementation, including the stage-time check in UpdateStaging.
```

### TASK-105

```text
Title: Dev-loop recovery from the Error state: a rebuild reloads an Error module to Active (V1-49)
Milestone: m-13 (RV1-G — Author Onramp)
Priority: Medium
Labels: dx, loader, dev-mode, route-to-v1

Description:
When a module lands in Error, the developer loop dead-ends. ReloadModule accepts only Active records (ModuleLoader.cs:196-200). The dev watcher ignores non-Active modules (DeveloperModeWatcher.cs:173, :231), and so does DevReloadHandler (:77). Module Management cannot reload or disable an Error module (ModuleManagementDialog.cs:307, :321). Today the only ways out are Reload Modules (a full rescan) or a restart (doc-002:43). The desired flow, as in pyRevit: fix module.huml or the code, rebuild, accept the prompt, and the module is Active again.
Design constraint: an Error has three causes that need different handling. (a) The module failed before an ALC existed (manifest, compatibility gate, shadow copy, activator). (b) It failed after the ALC was created: OnLoad or OnRevitStartup threw, and SetError leaves LoadContext and Module live (ModuleLoader.cs:128-131, :590-599, :705-711); for an OnRevitStartup Error the ALC is registered and the ribbon is built. (c) Its Error came from an unload timeout (:635-639), so a previous ALC may still be alive. UnloadModule keeps the WeakReference local (:630-631) and clears LoadContext before the wait (:681), and ModuleRecordState.LoadContextWeakRef (:56) is never assigned, so today a timed-out record looks the same as one that never loaded; the loader must record the timeout. A module that errored before building its ribbon gets a fresh build rather than a diff.
Related: V1-46 (remove or re-install an Error module), V1-08 (Error modules are updatable). Replaces TASK-101's open concern (AC#6).

Acceptance criteria:
1. ReloadModule, and the watcher and Module Management paths, accept an Error module and act by cause: (a) failed before an ALC existed: load fresh; (b) failed after the ALC was created: unregister it, run OnUnload, unload and wait as a normal reload, then load; (c) Error from an unload timeout: refuse with a "restart Revit" message. UnloadModule records the timeout on the record (assign LoadContextWeakRef or set a flag).
2. In developer mode, rebuilding a module in Error raises the usual reload prompt; accepting it brings the module to Active without a restart. Its ribbon is built (first load) or diffed (previous build). Disabled modules are still never prompted (INT-02).
3. Module Management offers Reload/Retry for an Error module, under the same rule as AC#1.
4. The rule for which Error records can be reloaded is a Revit-free helper with headless tests covering all three causes, and the Error-to-Active load leg is covered headless with the fake activator.
5. An in-Revit test (LoaderIntegrationTests) drives Error, fix, ReloadModule, Active.
6. Manual check on 2025 and 2026: break module.huml (Error), fix it and rebuild, accept the prompt. The module is Active with no restart, its buttons run, and pulldown icons still switch with the theme (the TASK-101 concern).
```

### TASK-036

```text
Title: Add a proxy-slot capacity audit and graceful overflow handling (unchanged)
Milestone: m-20 (Mop-up)
Priority: Low
Status: In Progress (assignee unchanged)

Description (replace the Ref line; keep the plan and notes):
Status 2026-12-06: implemented and merged (ee76daf). Headless coverage: ProxySlotCounterTests (exhaustion, threshold). AC#1 is observed in the field logs: radkit-20261206.log:72-76 (Revit 2026: command 24/256, link 7/64, availability 31/256) and radkit-20261206_001.log:25-29 (Revit 2025.5). Remaining work: one forced-overflow check in Revit for AC#2-4. Re-homed from the archived m-15. The old reference (.Analysis/Review_20260621.md §5.1) is git-ignored; the design is in .claude/rules/commands.md ("Proxy-slot exhaustion is non-fatal"). v1: Should-v1 via V1-06 (one module overflowing the pool must not stop other modules loading).

Acceptance criteria:
1. Startup logs the slot utilisation of each pool (command / link / availability). Check this now, citing the log lines above.
2. With a throwaway module that declares enough resource-link buttons to exceed the 64-slot link pool (65 or more), startup logs the >80% warning for the link pool.
3. Each overflowing button renders as a greyed placeholder, and a warning names the pool, the module (by GUID is acceptable), the panel and the button.
4. Other modules and their buttons load and run normally in the same session.
5. The run (Revit build, module used) is recorded in the task notes, and the throwaway module is removed.
```

### TASK-109

```text
Title: Revit 2027 assessment before the 1.0 API freeze (V1-42)
Milestone: m-18 (RV1-E — Release Engineering)
Priority: Medium
Labels: route-to-v1, revit-2027 (remove post-v1)

Description:
The scheduled decision point in docs/decisions/2026-07-04-core-dependency-isolation.md:82-90 has arrived. Revit 2027.3 is installed on the dev machine, and 2025.5/2026.5 already run net8 add-ins on .NET 10 (the ".NET 10 preview retrofit" in the old text has shipped; .claude/rules/build.md:25). 1.0 supports 2025 and 2026 only (OD-3), and the 1.0 bundle stays out of 2027 (pack-bundle.ps1:52). What 1.0 needs is the assessment: proof that 2027 can be added in a 1.x minor without breaking the frozen surfaces (V1-27) or the Bootstrap-to-Core contract (V1-44). Implementation moves to a Post-v1 sibling.

Acceptance criteria:
1. Revit 2027's add-in isolation model (PublicAssemblies / ClientIdDependency / ContextNameDependency) is evaluated against the constraints in the 2026-07-04 decision record (SDK and Wpf.Ui type identity in the Default ALC), and the result is recorded in a decision record.
2. Every 1.x frozen surface that 2027 support would touch is listed: SDK package and year versioning, module.huml year fields, asset names, MSBuild knobs, .addin generation and the Bootstrap-to-Core contract. Each entry states whether 2027 can be added in a 1.x minor; any that cannot is changed before 1.0.0.
3. A go/no-go for 2027 in 1.1 is recorded, including the build-matrix approach (a net10.0-windows TFM axis, or configuration only). This closes OD-3.
4. AC#1-3 are recorded before TASK-131's API baseline is committed.

New sibling task (Post-v1):
Title: Revit 2027 support (1.1): native add-in isolation, net10.0-windows axis, R2027 bundle component
Milestone: "1.1 — Revit 2027" (new), or m-21 Ideas until it exists
Priority: Medium
Acceptance criteria:
1. Core dependency isolation is implemented through the native model, or a decision not to is recorded.
2. The ModuleLoadContext whitelist is reassessed for 2027, and net10.0-windows enters the build and CI matrix.
3. The bundle gains an R2027 component, and headless, in-Revit and RC smokes pass on 2027.
```

### TASK-100

```text
Title: Open Log File opens another instance's log, and log files do not say which Revit wrote them
Milestone: m-3 (RV1-H — Diagnostics and Supportability) if the owner accepts OD-10; otherwise m-19 (Bug Fixes)
Priority: Medium
Type: bug
Labels: logging, dx, bug

Description:
V1-36 (Should-v1); a shipped bug under V1-31. Open Log File picks the newest radkit-*.log by ordinal name (LogPane.cs:715-717). With two Revit instances running on the same day, both open the rolled _001 file. Logs go to one folder for all years (%APPDATA%\RadKit\Revit\Logs, CoreConfig.cs:65), and the initialisation line (AppLog.cs:68-70) names no Revit version, RAD·kit version or process. So when 2025 and 2026 run side by side, a supported 1.0 scenario (V1-03), nobody can tell which file belongs to which session (seen 2026-12-06: radkit-20261206.log was 2026, radkit-20261206_001.log was 2025.5). The planned home, TASK-081 (doc-002:38), shipped without fixing it. The fix options listed in the original description still apply (record the file Serilog actually opened for this process, rather than guessing by name).

Acceptance criteria:
1. AppLog records the path of the file this process writes, and Open Log File opens exactly that file.
2. With two instances running on the same day (2026 + 2026, and 2025 + 2026), each instance's Open Log File opens its own file.
3. The first line of each session names the Revit version and build, the Revit year, the RAD·kit Core version and the process id.
4. Any file-resolution logic is a Revit/WPF-free helper with headless tests, including the rolled _NNN names.
5. Copy Diagnostics (TASK-039) reports the same path once it exists.
```

### TASK-097

```text
Title: Dropdown resource-link items ignore `availability:` — honour it at build
Milestone: m-19 (Bug Fixes)
Priority: Low
Type: bug
Labels: ribbon, bug, route-to-v1

Description:
An `availability:` preset on a pulldown/split-button dropdown ResourceLink item is silently ignored. BuildPulldownItem's link case sets no AvailabilityClassName (RibbonBuilder.cs:1305-1312), unlike top-level links (:987) and dropdown push items (:1275). RegisterModuleButtons still reserves an availability slot for the item on every reload. Fix option (a): honour the field at build, so authoring behaves the same everywhere. Settle it before the module.huml schema freezes at 1.0 (V1-27) and the manifest reference is written (V1-40); as a behaviour fix it could also land in 1.0.x.

Acceptance criteria:
1. BuildPulldownItem's ResourceLink case sets AvailabilityClassName through ResolveAvailability, as the push case does. Slot registration is unchanged (one availability slot per item).
2. In Revit 2025 and 2026, a dropdown link item with an `availability:` preset is greyed when the condition is false and enabled when it is true, including after a hot-reload.
3. The "Known quirk" section in .claude/rules/ribbon.md is removed, and the manifest reference (TASK-085, V1-40) says that `availability:` applies to dropdown link items.
```

### TASK-054

```text
No content change. Set Milestone: m-21 (Ideas). Priority: Low. Title, description and ACs 1-5 unchanged.
```

### TASK-055

```text
No content change. Set Milestone: m-21 (Ideas). Priority: Low. Optionally reword the handoff note so the identifier reads OutputViewKind.AllCommands (enum) and OutputViewMode.AllCommands (factory property), as both exist.
```

### DRAFT-1

```text
Title: Module Store: browse and install from a curated catalogue (post-1.0)
Milestone: m-6
Priority: Low
Status: Draft

Description:
Post-1.0 placeholder. Likely a separate sub-project.
Already delivered: IModuleSource with path (local or UNC) and GitHub sources (TASK-091); the notify, download, stage, swap and reload update pipeline with in-session hot-swap (TASK-092/094/095).
Superseded by 1.0 work: `radkit new` → the module template (TASK-035, V1-21); `radkit deploy` → the SDK MSBuild target RadKitDeployModule; `radkit package` → the packaging target (V1-18); `radkit diagnostics` → Copy Diagnostics (V1-36); enterprise sources and policy → V1-19; first install → install from file (V1-17) and a plain catalogue list (V1-48); HTTP ZIP source → V1-20 (Post-v1 unless OD-5).
Not superseded: `radkit validate` (a module.huml check). RADKIT000-003 check only the Revit year and API/SDK references; RADKIT004 (split from TASK-125) covers only min-core-version.
Residual post-1.0 scope: a browsing UI (descriptions, screenshots, categories); a curated remote catalogue index; trust-on-first-use rules for catalogue entries with no GUID; a build-time module.huml check (MSBuild target or CLI verb) if load-time messages prove insufficient; seeding default modules for all users (PV-11); a `radkit` CLI only if a concrete need appears that the template and MSBuild targets do not meet.

Acceptance criteria:
1. After 1.0, decide from V1-48 usage whether a Store UI is wanted, and record the decision.
2. If it is: the catalogue format, the identity and trust rules for first-seen modules, and the UI scope are written as tasks in m-6.
```

## Remove — reasons

| Item | Action | Reason | Evidence |
|---|---|---|---|
| m-7 M-Docs — Documentation & Rules Maintenance | Re-home its 12 open tasks (task table), archive its five Done tasks, then `backlog milestone archive m-7` | Superseded by the rolling milestones adopted on 2026-11-08, which overlap it. The adoption note asked for its tasks to be re-homed "at the first tidy", and that never happened. Its description (a recurring sweep fed by the old DoD) no longer matches the process, and its mix of Must, Should and Post-v1 work hides release blockers. A milestone description cannot be repurposed through the CLI, so retire it and give the v1 documentation work a new thread (RV1-I) | `skill/HISTORY.md:11`; `skill/SKILL.md:79-81`; `backlog/config.yml:5`; git `cef3672`; `backlog milestone list` (m-7 5/17) |
| m-15 RV1-B (archived) | Leave archived; move TASK-036 to m-20 | Complete; archived after the RV1-B re-verify. Its only open task is a verification remainder | doc-002:128; 00:25 |
| m-16 RV1-C (archived) | Leave archived; move TASK-105 to m-13 | Complete. TASK-105 was parked there as a dev-loop item and serves V1-49 | doc-002:43; 00:26, 00:123 |
| TASK-101 | `backlog task archive TASK-101` with a comment naming TASK-105 AC#6; do not delete | Not reproduced in re-verify round 3, and the task's own exit condition ("close if it doesn't resurface … over the next milestone") has passed several milestones over. The hypothesised path (ThemeManager.ClearModule on a reload that then fails) cannot occur: ClearModule runs only after the module is Active again. Round 3 tested a clean reload, not a failed one, so the check moves to TASK-105 AC#6, where Error-to-Active reloads are created | TASK-101 comment #1; doc-002:103, doc-002:128; `Core/Ribbon/RibbonBuilder.cs:78,208`; `Core/Loader/ModuleLoader.cs:175-180,219-225,446-455`; `rules/ribbon.md:71-72` |

## v1 gaps no task covers

These feed deliverable 06. G-xx labels are local to this document and are not task IDs. "Source" names the batch gaps merged into each row (B1 = route-to-v1, B2 = docs-bugs-ideas, B3 = post-v1-orphans).

| # | Proposed task | v1 tag (V1-xx) | Proposed home | Rationale | Evidence | Source |
|---|---|---|---|---|---|---|
| G-01 | Bug: Update all includes Error and Disabled modules, matches the startup notice, and sequences updates that need the newly staged Core | Must-v1 (V1-08, V1-31) | m-4, type bug | The batch updates only Active modules, while the startup notice counts every module with a manifest, so the notice offers updates the command then filters out. Entries are filtered against the running Core, not the staged one. pyRevit's Update updates everything at once (P-E01) | `Core/Commands/UpdateModulesCommand.cs:74,85-86,166-173`; `Core/Loader/ModuleLoader.cs:294`; `Core/App.cs:257-260`; `Core/Updates/UpdateCatalogue.cs:89`; 00:82 | B1 GAP-1, B2 GAP-9 |
| G-02 | Update one: per-item selection of modules and Core in the update dialog | Must-v1 (V1-09) | m-4 | The confirm dialog offers only "Install all" or "Cancel", and Module Management has no per-row update. pyRevit offers per-item updates only in its CLI (P-E05). TASK-115's icon and tooltip can fold in | `Core/Commands/UpdateModulesCommand.cs:118-121`; `Core/UI/ModuleManagementDialog.cs:21`; 00:83 | B1 GAP-2 |
| G-03 | Bug: rollback on the restart path when a restart-applied module or Core update fails to load | Must-v1 (V1-11, V1-31) | m-4, type bug | The startup reconciler deletes the module backup straight after the swap, before any load. The bootstrap deletes `core.apply`, which holds the Core backup, at copy-done. A Core that then fails gets only a TaskDialog | `Core/Updates/UpdateStaging.cs:465-467,496-504` (backup deleted at :503); `Boot/CoreStagedUpdate.cs:165-168`; `Boot/Bootstrap.cs:46-53`; 00:85 | B1 GAP-3, B2 GAP-8 |
| G-04 | Bug: Core self-update never downgrades, surfaces bootstrap apply failures in Core, and documents its per-year scope | Must-v1 (V1-10, V1-31) | m-4, type bug | The apply validates only that Core.dll is present and the RevitAPI major; it never compares versions. A stale staged 0.9.2 would be applied over a hand-installed 1.0.0. Failures go only to `bootstrap.log`, which no Core code reads | `Boot/CoreStagedUpdate.cs:91-126` (validation at :101-118), `:171-179`; `Boot/Bootstrap.cs:48-51`; 00:84 | B1 GAP-4, B2 GAP-10 |
| G-05 | Non-blocking update-source check with a bounded per-source timeout and one warning per unreachable source | Must-v1 (V1-13, V1-15) | m-4, before TASK-116 | Update Modules blocks the UI thread on both listings. FileSystemSource relies on a caller timeout that is never passed. GitHub requests time out at 30 s each, two per check. TASK-116 covers downloads only | `Core/Commands/UpdateModulesCommand.cs:73-76`; `Core/Updates/FileSystemSource.cs:33-35,54,90`; `Core/Updates/GitHubReleasesSource.cs:49,56,84`; 00:87 | B1 GAP-5, B2 GAP-1 |
| G-06 | Bug: GitHub source hardening: one request per check, 403 fallback to the cached catalogue, pagination past 30 releases, proxy. Correct the 304 claim everywhere it appears | Must-v1 (V1-16, V1-31) | m-4, type bug | Each check calls FetchReleasesJsonAsync twice despite the "no extra API call" comment. A 403 throws. Only `per_page=30` is fetched. The rule, the code comment and the decision record all assert that a 304 is free, which is false for unauthenticated requests. TASK-123 is only the live run | `Core/Updates/GitHubReleasesSource.cs:20-22,49,55-56,92,108`; `Core/Updates/UpdateCatalogue.cs:82-84`; `rules/updater.md:63-64`; sources-decision:106-107; 00:90 | B1 GAP-6, B2 GAP-11 |
| G-07 | Install from file: first install of a module zip with id and GUID identity checks | Must-v1 (V1-17) | m-4 | There is no install action. StageFromZip requires an expected GUID, and GitHub entries have none before download. The reconciler already handles a fresh install directory, so the cost is modest (OD-4 b) | `Core/UI/ModuleManagementDialog.cs:21`; `Core/Updates/UpdateStaging.cs:129,306-308,477-481`; `Core/Updates/ModuleCatalogueEntry.cs:18-19`; 00:91 | B1 GAP-7, B3 GAP-1 |
| G-08 | Freeze the Bootstrap-to-Core contract: pinned entry type and layout, a minimum-bootstrap declaration, quarantine of unhostable payloads | Must-v1 (V1-44, V1-27) | m-4 | The bootstrap hard-codes the entry type and layout and cannot self-update, so every 1.x Core runs under the 1.0 bootstrap. TASK-117's owned-file manifest becomes part of the contract | `Boot/Bootstrap.cs:39-43`; `Boot/CoreStagedUpdate.cs:35-36,42-44,113`; 00:118 | B1 GAP-9 |
| G-09 | Release-candidate checklist template and RC record on 2025.5 and 2026.5. Covers install, upgrade from 0.9.1, uninstall, update all and update one, Core self-update, path, UNC (two profiles) and GitHub sources, and first install | Must-v1 (V1-30; pending legs of V1-06, V1-07, V1-14, V1-15) | m-18 | The only checklist has seven dev-loop steps, and no RC record doc exists. Every "Implemented, acceptance pending" Must item routes here | `.claude/skills/revit-manual-test-checklist/SKILL.md:25,30-46`; `backlog doc list` (doc-001 to doc-006, no RC record); 00:89, 00:104 | B1 GAP-10, B2 GAP-7 |
| G-10 | Ship LICENSE and THIRD-PARTY-NOTICES in the bundle | Must-v1 (V1-38) | RV1-I | pack-bundle copies only dll, json and addin files, and the repo has no notices file | `tools/pack-bundle.ps1:46-48`; `git ls-files` (no NOTICE or THIRD-PARTY file); `Directory.Build.props:66`; 00:112 | B1 GAP-11, B2 GAP-3 |
| G-11 | State and test the minimum point release per year, and validate the RevitAPI reference of every shipped DLL | Must-v1 (V1-01; OD-9) | m-18 | pack-bundle checks only Core's reference, while the shipped Toolkit and Extensions DLLs reference 25.4.60 and 26.4.10. The README says only "V1 will support" | `tools/pack-bundle.ps1:89-107`; `Directory.Packages.props:12-14`; `README.md:5-7`; 00:75 | B1 GAP-12 |
| G-12 | Public repository, or a public releases repository, so the release, assets and package URLs resolve anonymously. Under OD-1 (c), PackageProjectUrl and RepositoryUrl change too | Must-v1 (V1-34, V1-16; OD-1) | m-18 | The nupkgs point at a private repository with no releases. OD-1 also blocks TASK-123 and the SignPath route | `Directory.Build.props:67-68`; 00:33, 00:108, 00:181 | B1 GAP-13 |
| G-13 | User and admin documents for 1.0. README links to installation.md and core-config.md; upgrade from 0.9.x (bundle reinstall for a signed Bootstrap); removing a module (per-year steps); recovery; a BIM-manager distribution guide with the UNC-mirror recommendation; the trust section delivered by TASK-042; all-user guidance marked unsupported unless V1-19 ships | Must-v1 (V1-39; V1-37 via TASK-042; V1-43 docs leg; V1-46 related) | RV1-I | `installation.md` tells admins to "Disable self-updates" with no mechanism and still says "once RV1-F lands". The README omits the user documents. TASK-085 covers author documents only | `README.md:68-74`; `docs/installation.md:55-56,65-67`; 00:111, 00:113, 00:117 | B1 GAP-14, B2 GAP-2 |
| G-14 | Per-year module packaging target producing `{id}-{version}-revit{year}.zip` with private dependencies | Must-v1 (V1-18, V1-21) | m-13 | The SDK targets only validate and deploy, and the naming rule lives only in a decision record. TASK-126 covers the dependency set but not the pack command | `SDK/build/RadKit.Revit.SDK.targets:27,59`; sources-decision:56; 00:92 | B1 GAP-15, B3 GAP-2 |
| G-15 | Module AGENTS.md shipped in the template (create, build, test, deploy, pack and publish commands with gotchas; scripted check) | Must-v1 (V1-22) | m-13 | No AGENTS.md exists, and TASK-035's original ACs do not mention one. pyRevit ships a root AGENTS.md (P-H12). Drafts live in deliverable 05 | `git ls-files` (no AGENTS.md); 00:96; P-H12 <https://github.com/pyrevitlabs/pyRevit/blob/v7.1.0.26319%2B1907/AGENTS.md?plain=1> | B1 GAP-16 |
| G-16 | Bug bar: a documented backlog query for open bugs (type or label `bug`) and a v1 tier on every open bug | Must-v1 (V1-31) | m-18 | V1-31's acceptance needs a query showing no High bug open and a tier on every bug. Six bugs are untyped (H-08). This document assigns tiers to TASK-097, 100, 111, 112, 126 and 133; TASK-111 is missing from 00's open-bug list | 00:105; `backlog task list --json` | B1 verifier notes |
| G-17 | Repository AGENTS.md consistent with CLAUDE.md and the rules | Should-v1 (V1-23) | m-13 | Only CLAUDE.md exists, and no task covers an AGENTS.md | `git ls-files` (no AGENTS.md); 00:97 | B1 GAP-17, B2 GAP-6 |
| G-18 | RADKIT004 build check: min-core-version below the referenced SDK major.minor (split from TASK-125 AC#1). Strip the year prefix from the year-first PackageVersion before comparing | Should-v1 (V1-25) | m-13 | 00 assigns TASK-125 AC#1 to Should and AC#2 to Must, and the split gives each task one tag. The targets define only RADKIT000-003 | `SDK/build/RadKit.Revit.SDK.targets:28-52`; `Directory.Build.props:64`; 00:99 | B1 GAP-18 |
| G-19 | Release notes and source on every line of the Update Modules confirm dialog | Should-v1 (V1-12) | m-4 | The Core line has no source, module lines have no notes, and notes appear only in the startup notice | `Core/Commands/UpdateModulesCommand.cs:107-111`; `Core/App.cs:330-333`; 00:86 | B1 GAP-19 |
| G-20 | Remove a module, including one in Error, from Module Management (unload, delete, stage for restart if locked), or documented per-year steps | Should-v1 (V1-46; reloading an Error module stays with TASK-105, V1-49) | m-4 | For an Error module both Reload and Disable are disabled, and the documents give no removal steps | `Core/UI/ModuleManagementDialog.cs:21,307,321`; `docs/installation.md:63-67`; 00:120 | B1 GAP-20, B3 GAP-3 |
| G-21 | Same-year multi-instance lock around reconcile, apply and shadow-copy cleanup | Should-v1 (V1-47) | m-4 | There is no cross-process lock in `src`. CleanStale assumes this year's copies are not in use. The effect is unverified | `grep "new Mutex\|FileShare.None"` in `src` (no matches); `Core/Loader/ShadowCopyHelper.cs:61-63`; 00:121 | B1 GAP-21 |
| G-22 | Catalogue-driven first-install list from configured sources; depends on G-07 (shared id and GUID trust-on-first-use rules) | Should-v1 (V1-48; OD-4) | m-4 | Only installed modules are compared, and the code calls the rest "Module-Store territory (post-V1)" | `Core/Updates/UpdateChecker.cs:16-21`; `Core/Updates/ModuleCatalogueEntry.cs:18-19`; 00:122, 00:184 | B1 GAP-22, B3 GAP-4 |
| G-23 | Organisation-wide sources and update policy (read-only `%PROGRAMDATA%` overlay), conditional on OD-6 | Should-v1 (V1-19, V1-39) | m-4 | Config is per-user only, and installation.md promises a switch that does not exist. pyRevit seeds a locked `%PROGRAMDATA%` config (P-D06) | `docs/installation.md:55-56`; `docs/conventions/core-config.md:3`; 00:93, 00:186 | B1 GAP-23, B3 GAP-5 |
| G-24 | CHANGELOG.md and SECURITY.md (with a reporting route, pointing at TASK-042's trust section), linked from the release body. The 1.0 release-notes text is produced by TASK-128 (Must) and the 0.9 upgrade path by G-13 (Must); no Must task depends on this one | Should-v1 (V1-35) | RV1-I | Neither file exists. Splitting V1-35 this way keeps every part homed without forcing a Should item to Must | `git ls-files` (no CHANGELOG or SECURITY file); 00:107, 00:109, 00:117, 00:168 | B1 GAP-24, B2 GAP-5, B3 GAP-6 |
| G-25 | Huml.Net 0.2.0-rc.1 in 1.0: a recorded waiver or a move to a stable release (golden corpus in TASK-131 AC#3) | Should-v1 (V1-32, V1-27; OD-7) | m-18 | A prerelease runtime dependency ships in the bundle | `Directory.Packages.props:30`; 00:106, 00:187 | B1 GAP-25 |
| G-26 | Apply for the nuget.org Package ID Prefix Reservation for `RadKit.*` (split from TASK-114) | Should-v1 (V1-26) | m-18 | The packages are listed but the prefix is not reserved. Moving it out of TASK-114 keeps a Should item out of a Must task | doc-005:48; 00:100, 00:174 | B1 verifier (TASK-114) |
| G-27 | CI guard that fails the build when the TRX reports a skipped test | Should-v1 (V1-28; recommended by 00) | m-18 | V1-28 is Met, but its acceptance recommends a skip guard and none exists | `.github/workflows/ci.yml:46-48`; 00:102 | B1 verifier notes |
| G-28 | Milestone "1.1 — Revit 2027" for TASK-109's implementation sibling | Post-v1 (V1-42 related; OD-3) | new milestone | Once TASK-109 is split, its implementation half has no fitting home; Ideas is for unplanned features | TASK-109 (no milestone); 00:136, 00:153, 00:183; `tools/pack-bundle.ps1:52` | B3 GAP-7 |
| G-29 | Log privacy switch: omit or hash User and Document in log lines (security review §6 item 2) | Post-v1 (none) | m-21 | The TASK-042 rewrite documents what is logged. The review's switch recommendation would otherwise be lost | `Core/Commands/RadKitCommandProxy.cs:68-73`; `Core/Logging/AppLog.cs:53-55`; `.Analysis/Review_20260621_Security_Architecture.md` §6 (git-ignored) | B3 verifier (TASK-042) |
| G-30 | Build-time module.huml check (the old `radkit validate`), as an MSBuild target or CLI verb, if load-time messages prove insufficient | Post-v1 (none) | m-6 (DRAFT-1 residual) | RADKIT000-003 check only the Revit year and API/SDK references, so nothing validates `module.huml` at build | `SDK/build/RadKit.Revit.SDK.targets:27-52`; DRAFT-1 | B3 verifier (m-6, DRAFT-1) |

**Absorbed into existing tasks** (no longer gaps):

| Batch gap or concern | Now covered by | Evidence |
|---|---|---|
| Manifest reference page (B2 GAP-4) | TASK-085 AC#2 | 00:114 |
| Upgrade from 0.9.x: year-literal config (B1 GAP-8) | TASK-111 (widened); the reinstall wording sits in TASK-114 AC#5 and G-13 | 00:117; `Core/Config/ConfigLoader.cs:36-39,49-50` |
| V1-41 widening (B1 verifier notes) | TASK-108 | 00:115 |
| Year-aware in-Revit loader test (V1-29) | TASK-110 AC#6 | 00:103 |
| Reloading an Error module (the V1-49 part of B1 GAP-20 and B3 GAP-3) | TASK-105 | 00:123 |
| Release notes on the GitHub release (V1-33) | TASK-128 AC#4 | 00:107 |
| Diagnostics duplicate (TASK-6 AC#5-6) | TASK-039 | 00:110 |
| Download progress and cancel (V1-45) | TASK-116 | 00:119 |

## Cross-reference erratum for 00

The proposed text renumbers acceptance criteria that 00 cites. Map them when the updates are applied. Post-review: 06 §9 is the authoritative criterion-to-task map and supersedes this table where they differ (00 Errata E1-E3):

| 00 location | Current reference | Maps to (proposed numbering) |
|---|---|---|
| V1-03 Related (00:77) | TASK-110 AC#2 | TASK-110 AC#4 |
| V1-04 test (00:78) | TASK-114 AC#1-2 | Unchanged: AC#1 is the clean-VM load and AC#2 is CI signing |
| V1-05 test and Related (00:79) | TASK-125 AC#2 | TASK-125 AC#1-2 (AC#3-4 add the acceptance and backstop cases). Post-review: the manual check is TASK-125 AC#6 (06 §4), beside N-11 (06 §9) |
| V1-16 test (00:90) | TASK-123 AC#1-2 | TASK-123 AC#1-2 (now both years); AC#3-6 carry the rest of V1-16's test |
| V1-21 test (00:95) | TASK-035 AC#1-2 | TASK-035 AC#2-4 |
| V1-25 test (00:99) | TASK-125 AC#1 | G-18 (RADKIT004 task split from TASK-125), created as 06 N-42 |
| V1-26 Related (00:100) | TASK-114 | G-26 (prefix reservation task), created as 06 N-31 |
| V1-29 Related (00:103) | TASK-110 AC#3 | TASK-110 AC#5-7 |
| V1-31 status (00:105) | Open-bug list includes TASK-101; omits TASK-111 | TASK-101 archived; TASK-111 typed bug (Must-v1) |
| V1-36 test (00:110) | TASK-6 AC#5-6 and TASK-039 AC#1-4 | TASK-039 AC#1-6 |
| V1-37 test (00:111) | TASK-042 AC#1 | TASK-042 AC#1-6 (documentation-only task) |
| V1-40 test (00:114) | TASK-085 AC#1-3, plus a manifest reference page | TASK-085 AC#1-4 (the manifest reference is AC#2) |
| V1-42 test (00:116) | TASK-109 AC#1 | TASK-109 AC#1-4 (assessment task) |

## Appendix — adversarial review log

Every item the skeptic passes challenged is listed below. No item was Refuted. The batch-1 verifier's summary said 28 Upheld and 16 Downgraded, but its itemised verdicts give 30 and 14. The batch-3 summary said 9 Downgraded, but its itemised verdicts give 8. This log follows the itemised verdicts (C-13). Totals: 97 challenged, 68 Upheld, 29 Downgraded, 0 Refuted.

### Batch 1 — route-to-v1 (44 items: 30 Upheld, 14 Downgraded)

| # | Item | Triage verdict | Disposition | Reason and correction applied |
|---|---|---|---|---|
| B1-01 | m-4 | Update | Downgraded | Wrong evidence (`core-config.md:14` → `:17`). The scope sentence omitted V1-19, which the Should list includes. No CLI verb edits a description. TASK-116 needs re-tagging. Applied: evidence fixed, V1-19 added, route noted (H-13), TASK-116 Should-v1. V1-43 moved to m-18 (C-04) |
| B1-02 | m-18 | Update | Downgraded | Whole TASK-109 placed under Should, though 00:153 makes 2027 support Post-v1. V1-26 sat inside the Must signing task. No CLI verb. Applied: TASK-109 split, prefix reservation moved to G-26, documentation gates moved to RV1-I (C-03) |
| B1-03 | m-13 | Update | Downgraded | TASK-105 moved in with no ACs. TASK-034 credited to m-13 (it counts in m-18, 00:28). No CLI verb. Applied: TASK-105 ACs and Should-v1 (V1-49); TASK-034 credited to RV1-E |
| B1-04 | m-3 | Update | Downgraded | TASK-100 absorbed without ACs or a tier (V1-31). Applied: TASK-100 ACs, Should-v1; repurpose stays conditional on OD-10 (C-01) |
| B1-05 | TASK-107 | Update, Post-v1 | Upheld | Not done; 00:159 lists it as Post-v1; content kept |
| B1-06 | TASK-114 | Update, Must-v1 | Downgraded | AC#6 (V1-26, Should) inside a Must task broke the one-tag rule. Renumbering broke V1-04's "AC#1-2" reference. `build.md` was cited without a line. Applied: AC#6 moved to G-26; ACs reordered so AC#1-2 are the clean-VM load and CI signing; `build.md:66-68` cited |
| B1-07 | TASK-123 | Update, Must-v1 | Upheld | Double fetch, 304 premise, 30-release window and 403 throw all verified; dependency on the hardening task (G-06) is correct |
| B1-08 | TASK-142 | Keep, Should-v1 | Upheld | Evidence nit: reconcile call is `:468`, not `:467`; call sites `:232`, `:309` added |
| B1-09 | TASK-110 | Update, Must-v1 | Downgraded | Proposed AC#4 could pass only after the migration shipped and contradicted V1-03's "or a startup warning". Missing dependency. Applied: AC#4 reworded to V1-03's form; depends on TASK-111 (C-09) |
| B1-10 | TASK-128 | Update, Must-v1 | Downgraded | A Must task depended on the Should CHANGELOG task. AC#4 assumed signing despite the OD-2 fallback. OD-1 dependency unstated. Applied: notes from a release-notes file or the CHANGELOG if present; signing per TASK-114 or the recorded fallback; OD-1 and OD-8 dependencies added |
| B1-11 | TASK-131 | Update, Must-v1 | Upheld | Minor: no v0.9.1 tag exists. Applied: AC#5 uses the nuget.org 0.9.1 package or a named commit |
| B1-12 | TASK-035 | Update, Must-v1 | Upheld | Only the "~2 ideal-dev-days" estimate was lost. Applied: estimate restored in the description |
| B1-13 | TASK-085 | Update, Must-v1 | Upheld | Overlap: README links also claimed by B1 GAP-14. Applied: links to user documents owned by G-13; TASK-085 AC#5 links author documents (C-06) |
| B1-14 | TASK-086 | Update, Should-v1 | Upheld | Huml.Net per-Type cache confirmed in sibling source and package DLLs; unload-test AC addresses a real risk |
| B1-15 | TASK-087 | Update, Should-v1 | Upheld | Suggestion: default interface members if it slips to 1.1. Applied in AC#6 |
| B1-16 | TASK-125 | Update, Must-v1 | Upheld | Split matches 00:79 and 00:99. The renumbering makes V1-05's "AC#2" stale. Applied: erratum table |
| B1-17 | TASK-126 | Update, Must-v1 | Upheld | Deploy restriction, the System.*/Microsoft.* delegation and the byte-identical rule all verified |
| B1-18 | TASK-6 | Update, Post-v1 | Upheld | Hooks are Post-v1 (00:151); AC#5-6 duplication removed; empty DoD filled |
| B1-19 | TASK-039 | Update, Should-v1 | Upheld | V1-36's acceptance references must be re-pointed. Applied: erratum table |
| B1-20 | GAP-1 (G-01) | Must-v1 gap | Upheld | Active-only filter and running-Core filter verified |
| B1-21 | GAP-2 (G-02) | Must-v1 gap | Downgraded | Evidence line: `ModuleManagementDialog.cs:20` → `:21`. Corrected |
| B1-22 | GAP-3 (G-03) | Must-v1 gap | Downgraded | Evidence line: `UpdateStaging.cs:502` is blank; the deletion is at `:503` within `:496-504`. Corrected |
| B1-23 | GAP-4 (G-04) | Must-v1 gap | Upheld | No version compare; failures only logged |
| B1-24 | GAP-5 (G-05) | Must-v1 gap | Upheld | UI-thread block and missing caller timeout verified |
| B1-25 | GAP-6 (G-06) | Must-v1 gap | Upheld | Also correct the 304 claim in `GitHubReleasesSource.cs:20-22` and sources-decision:106-107. Applied in G-06 |
| B1-26 | GAP-7 (G-07) | Must-v1 gap | Downgraded | Evidence line `:20` → `:21`. Corrected |
| B1-27 | GAP-8 (absorbed) | Must-v1 gap | Downgraded | Lost the link to TASK-111, whose plain fallback removal would drop legacy disables. Applied: TASK-111 widened to absorb this gap (C-09) |
| B1-28 | GAP-9 (G-08) | Must-v1 gap | Upheld | Hard-coded entry type and layout verified |
| B1-29 | GAP-10 (G-09) | Must-v1 gap | Upheld | Checklist is dev-loop only; no RC record doc |
| B1-30 | GAP-11 (G-10) | Must-v1 gap | Upheld | Bundle omits licence and notices |
| B1-31 | GAP-12 (G-11) | Must-v1 gap | Upheld | Evidence range widened to `pack-bundle.ps1:89-107` |
| B1-32 | GAP-13 (G-12) | Must-v1 gap | Upheld | Under OD-1 (c) the package URLs change too. Applied in G-12 |
| B1-33 | GAP-14 (G-13) | Must-v1 gap | Downgraded | Proposed nothing for TASK-042 AC#1 (the V1-37 test). README links duplicated TASK-085 AC#5. Applied: trust section delivered by TASK-042; README user-doc links owned here (C-06) |
| B1-34 | GAP-15 (G-14) | Must-v1 gap | Upheld | No pack target |
| B1-35 | GAP-16 (G-15) | Must-v1 gap | Upheld | No AGENTS.md (`.agents/skills/` is not one) |
| B1-36 | GAP-17 (G-17) | Should-v1 gap | Upheld | — |
| B1-37 | GAP-18 (G-18) | Should-v1 gap | Upheld | Implementation note: strip the year-first prefix from PackageVersion. Applied in G-18 |
| B1-38 | GAP-19 (G-19) | Should-v1 gap | Upheld | — |
| B1-39 | GAP-20 (G-20) | Should-v1 gap | Downgraded | V1-49 overlaps TASK-105, and the evidence line was `:20` instead of `:21`. Applied: V1-46 only; Error reload stays with TASK-105 |
| B1-40 | GAP-21 (G-21) | Should-v1 gap | Upheld | Labelled "effect unverified", as stated |
| B1-41 | GAP-22 (G-22) | Should-v1 gap | Upheld | — |
| B1-42 | GAP-23 (G-23) | Should-v1 gap | Upheld | — |
| B1-43 | GAP-24 (G-24) | Should-v1 gap | Downgraded | Making a Must task (TASK-128) depend on this Should item would force it to Must (00:168). Applied: CHANGELOG and SECURITY.md only; notes under TASK-128, the upgrade path under G-13 (C-05) |
| B1-44 | GAP-25 (G-25) | Should-v1 gap | Upheld | — |

### Batch 2 — docs, bugs and ideas (29 items: 22 Upheld, 7 Downgraded)

| # | Item | Triage verdict | Disposition | Reason and correction applied |
|---|---|---|---|---|
| B2-01 | m-7 | Remove | Downgraded | The proposed RV1-I closing condition named V1-37 and V1-40, whose tasks it did not hold. Nit: TASK-123, created after adoption, still carries the old DoD item. Applied: RV1-I closes on V1-35, 37, 38, 39 and 41 and holds TASK-042; V1-40 stays in m-13 (C-03) |
| B2-02 | m-19 | Keep | Downgraded | The reason contradicted itself about which tasks remain. Applied: open set TASK-133 and TASK-097, plus TASK-100 if OD-10 is declined; TASK-101 is archived (C-02) |
| B2-03 | m-21 | Keep | Upheld | — |
| B2-04 | TASK-044 | Update, Post-v1 | Upheld | Extension-method or DIM constraint confirmed |
| B2-05 | TASK-045 | Update, Should-v1 | Downgraded | Criteria mapping too generous. "testing.md rules out" a recording channel was wrong (SDK-assembly types construct headless). Missing TASK-110 dependency. Applied: V1-27 risk reduction only (owner may read strictly as Post-v1); deferral sentence rewritten; dependency added |
| B2-06 | TASK-048 | Update, Post-v1 | Downgraded | "Verified manually under TASK-15" is unverified, and 00:103 lists it as related to V1-29. Applied: reason corrected; V1-29 related; AC#4 feeds the RC checklist |
| B2-07 | TASK-056 | Update, Post-v1 | Upheld | — |
| B2-08 | TASK-108 | Update, Should-v1 | Downgraded | Dropped facts (malformed min-core-version is a hard fail; source of the running year). The TaskDialog correction was only half right. m-18 is a poor fallback for a docs task. Applied: facts restored; two error paths; fallback m-20 |
| B2-09 | TASK-111 | Update, Must-v1 | Downgraded | AC#1 missed the …\2025\Modules default (2026-03-17 to 2026-06-20). An in-place rewrite breaks ConfigLoader's contract and races between years. "0.9.x users" overstated. Applied: both defaults are legacy; warn by default, rewrite only by owner decision under a lock; rationale reworded |
| B2-10 | TASK-112 | Update, Should-v1 | Upheld | Nit: "holds no data" is a convention. Applied: AC#5 documents it in module-csproj.md |
| B2-11 | TASK-113 | Update, Post-v1 | Upheld | — |
| B2-12 | TASK-115 | Update, Post-v1 | Upheld | — |
| B2-13 | TASK-116 | Update, Should-v1 | Upheld | `.tmp-*` sweep claim verified |
| B2-14 | TASK-117 | Update, Should-v1 | Upheld | Nuance: self-updated 0.9.x installs keep the 0.9.x bootstrap's semantics. Applied: sentence added |
| B2-15 | TASK-129 | Update, Post-v1 | Upheld | Nit: c7d781d missing from the stack list. Applied |
| B2-16 | TASK-133 | Update, Should-v1 | Upheld | — |
| B2-17 | TASK-132 | Keep, Post-v1 | Upheld | — |
| B2-18 | TASK-141 | Keep, Post-v1 | Upheld | — |
| B2-19 | GAP-1 (G-05) | Must-v1 gap | Upheld | Merged with B1 GAP-5 |
| B2-20 | GAP-2 (G-13) | Must-v1 gap | Downgraded | V1-37 belongs to TASK-042. Line numbers off (`installation.md:54-55` → `:55-56`; `:64-66` → `:65-67`). Applied: TASK-042 linked; lines corrected; V1-46 related |
| B2-21 | GAP-3 (G-10) | Must-v1 gap | Upheld | Merged with B1 GAP-11 |
| B2-22 | GAP-4 (absorbed) | Must-v1 gap | Upheld | Covered by TASK-085 AC#2 (C-07) |
| B2-23 | GAP-5 (G-24) | Should-v1 gap | Upheld | Merged (C-05) |
| B2-24 | GAP-6 (G-17) | Should-v1 gap | Upheld | Merged with B1 GAP-17 |
| B2-25 | GAP-7 (G-09) | Must-v1 gap | Upheld | Merged with B1 GAP-10 |
| B2-26 | GAP-8 (G-03) | Must-v1 gap | Upheld | Merged with B1 GAP-3 |
| B2-27 | GAP-9 (G-01) | Must-v1 gap | Upheld | Merged with B1 GAP-1 |
| B2-28 | GAP-10 (G-04) | Must-v1 gap | Upheld | Evidence nit: validation call site `:101-118`. Applied |
| B2-29 | GAP-11 (G-06) | Must-v1 gap | Upheld | Merged with B1 GAP-6 |

### Batch 3 — Post-v1 milestones, orphans and DRAFT-1 (24 items: 16 Upheld, 8 Downgraded)

| # | Item | Triage verdict | Disposition | Reason and correction applied |
|---|---|---|---|---|
| B3-01 | m-5 | Update | Downgraded | Moving the failed-modules startup notice into TASK-039 would enlarge V1-36 without an owner decision, contradicting 00:150. Applied: the notice stays in m-5 via TASK-096 (C-08) |
| B3-02 | m-6 | Update | Downgraded | Wrongly said `validate` is covered by RADKIT000-003. Applied: build-time manifest-check residual bullet; reason corrected |
| B3-03 | m-15 | Remove | Upheld | Archived; only TASK-036 points at it |
| B3-04 | m-16 | Remove | Upheld | Archived; only TASK-105 points at it |
| B3-05 | TASK-042 | Update, Must-v1 | Downgraded | AC#5 overstated the logs: user and document are pushed only during command dispatch, and the user is Revit's `Application.Username`. Source misattributed; privacy switch dropped. Applied: AC#5 rewritten; §2.5 cited; switch logged as G-29 |
| B3-06 | TASK-105 | Update, Should-v1 | Downgraded | AC#1 would refuse the main case (OnLoad threw, ALC live). `LoadContextWeakRef` is never assigned. "Unchanged since July" was false. Applied: three-cause rule; timeout recorded; AC#4 covers all causes; false claim dropped |
| B3-07 | TASK-036 | Update, Should-v1 | Upheld | Nit: the placeholder warning names the module by GUID. Applied in AC#3 |
| B3-08 | TASK-109 | Update, Should-v1 | Upheld | Split keeps every original AC |
| B3-09 | TASK-100 | Update, Should-v1 | Upheld | Home reconciled with batch 1 (C-01) |
| B3-10 | TASK-097 | Update, Should-v1 | Upheld | Nit: a behaviour fix could land in 1.0.x. Noted in the description |
| B3-11 | TASK-101 | Remove | Upheld | Caveat: round 3 was a clean reload, so the check moves to TASK-105 AC#6. Archive with a note, not delete |
| B3-12 | TASK-8 | Update, Post-v1 | Downgraded | The old AC#4 moved to TASK-039 enlarged V1-36. The palette's no-button-command role and "focus loss" dismissal were dropped. Applied: AC#4 → TASK-096; role and dismissal restored |
| B3-13 | TASK-059 | Update, Post-v1 | Upheld | The sibling settings task must exist first. Noted |
| B3-14 | TASK-096 | Keep | Downgraded | A Keep that recommends an edit is an Update, and it is the natural home for the old TASK-8 AC#4. Applied: Update (minor), retitled, AC#3 added |
| B3-15 | TASK-054 | Update (milestone) | Upheld | — |
| B3-16 | TASK-055 | Update (milestone) | Upheld | — |
| B3-17 | DRAFT-1 | Update, Post-v1 | Downgraded | The `validate` and enterprise-seeding mappings were wrong, and "separate sub-project" was dropped. Applied: validate not superseded; seeding default modules residual (PV-11); note restored |
| B3-18 | GAP-1 (G-07) | Must-v1 gap | Upheld | Merged with B1 GAP-7 |
| B3-19 | GAP-2 (G-14) | Must-v1 gap | Upheld | Merged with B1 GAP-15 |
| B3-20 | GAP-3 (G-20) | Should-v1 gap | Upheld | Merged with B1 GAP-20; V1-49 removed per B1-39 (C-10) |
| B3-21 | GAP-4 (G-22) | Should-v1 gap | Upheld | Addition: home m-4, depends on G-07. Applied |
| B3-22 | GAP-5 (G-23) | Should-v1 gap | Upheld | Conditional on OD-6. Applied |
| B3-23 | GAP-6 (G-24) | Should-v1 gap | Downgraded | Covered only a third of V1-35. Applied with B1-43 (C-05): every part of V1-35 now has a home |
| B3-24 | GAP-7 (G-28) | Post-v1 gap | Upheld | — |

### Compiler reconciliations (cross-batch conflicts)

| # | Conflict | Batches | Disposition | Resolution |
|---|---|---|---|---|
| C-01 | TASK-100's home: m-3 (B1) or m-19 (B3) | B1, B3 | Reconciled | m-3 if OD-10 is accepted (thread milestones before rolling ones, `skill/SKILL.md:72-81`); otherwise m-19 |
| C-02 | m-19's open set listed TASK-101, which B3 removes | B2, B3 | Reconciled | m-19 holds TASK-133 and TASK-097 (plus TASK-100 under C-01's fallback) |
| C-03 | Documentation and legal gates appear in B1's m-18 text, B2's RV1-I proposal and B3's TASK-042 → m-18 | B1, B2, B3 | Reconciled | Create RV1-I with closing condition V1-35, 37, 38, 39 and 41. It holds TASK-042 and TASK-108 plus G-10, G-13 and G-24. m-18's text drops those criteria. V1-40 stays in m-13. Fallbacks until RV1-I exists: TASK-042 in m-18, TASK-108 in m-20 |
| C-04 | V1-43 listed in m-4's text, while TASK-111 goes to m-18 | B1, B2 | Reconciled | V1-43 is tracked in m-18 with TASK-110; m-4's text points there |
| C-05 | V1-35 split: B1 GAP-24 (CHANGELOG and SECURITY only) vs B3 GAP-6 (widen to all of V1-35) | B1, B2, B3 | Reconciled | G-24 covers CHANGELOG and SECURITY.md (Should). Release notes stay under TASK-128 (Must); 0.9 migration notes under G-13 (Must). No Must task depends on G-24 |
| C-06 | README links to user documents claimed by TASK-085 AC#5 and by B1 GAP-14 / B2 GAP-2 | B1, B2 | Reconciled | G-13 owns the links to installation.md and core-config.md; TASK-085 AC#5 links author documents |
| C-07 | Manifest reference page: B2 GAP-4 vs B1 TASK-085 AC#2 | B1, B2 | Reconciled | Absorbed into TASK-085 AC#2 |
| C-08 | Old TASK-8 AC#4 destination: TASK-039 (B3 triage) or TASK-096 (B3 verifier) | B1, B3 | Reconciled | TASK-096 (Post-v1). TASK-039's B1 text is unchanged apart from a note that the notice is not in scope |
| C-09 | TASK-110 depends on "GAP-8 (legacy-config migration)" (B1 verifier), which B2 handles as TASK-111 | B1, B2 | Reconciled | TASK-110 depends on TASK-111; B1 GAP-8 absorbed into TASK-111 |
| C-10 | Duplicate gaps across batches | B1, B2, B3 | Reconciled | The 43 batch gaps (25 + 11 + 7) merge into 25 G-xx rows. One is absorbed into a task's ACs (B2 GAP-4 → TASK-085) and one is folded into a widened task (B1 GAP-8 → TASK-111). Five further rows come from verifier notes (G-16, G-26, G-27, G-29, G-30), giving 30. Sources are recorded per row |
| C-11 | TASK-114 AC order vs V1-04's "AC#1-2" reference | B1 | Reconciled | ACs reordered so 00 stays valid without an erratum |
| C-12 | TASK-109 split: B1 m-18 verifier and B3 TASK-109 | B1, B3 | Consistent | Assessment (Should-v1) in m-18; implementation (Post-v1) in "1.1 — Revit 2027" |
| C-13 | Verifier tallies disagreed with itemised verdicts (B1: 28/16 vs 30/14; B3: 9 vs 8 Downgraded) | B1, B3 | Reconciled | Itemised verdicts used; totals 68 Upheld, 29 Downgraded |
| C-14 | TASK-100 AC#5 cites "TASK-6/TASK-039" after the diagnostics merge | B1, B3 | Reconciled | AC#5 cites TASK-039 only |
| C-15 | m-20 not in the brief, but four tasks move into it | none | Added | Keep verdict added; hygiene note H-12 |
| C-16 | TASK-116 "Related: new V1-13 task" | B2 | Reconciled | Linked to G-05 by description (no task ID invented) |
