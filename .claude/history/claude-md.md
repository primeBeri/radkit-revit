# History: `CLAUDE.md`

## Workflow adoption · gsd replaced by Backlog.md + PlanWrite/PlanExecute
- **Date / task:** 2026-11-08 · workflow adoption (no task; done in the session that adopted it)
- **Rule now:** `CLAUDE.md` › *Build & Test Commands* (standard verification + extra tiers), *Testing*, *Rules & Skills* (incl. *Recording Learnings*), *Task Management*; skills under `.claude/skills/Radberi-*`; agent `.claude/agents/Radberi-ProductionReadiness.md`; this `history/` directory.
- **Why:** the repo was built with the gsd spec-driven framework (its planning tree is archived in `.archive/.planning/`) and never adopted the user's preferred workflow. gsd is no longer used. The workflow, the history harness and the admission test were ported from SpaceHub-Plan (2026-10-25 copies — newer than SpaceHubNG's for every shared file).
- **Standard verification = the CI matrix.** Chosen by the user over "dev-default year only": both Revit years restore locked, build warning-clean and run the headless suite, then the format check. Per-year differences (`#if REVIT2025`, package pins, lockfiles) are a real source of breakage, so building one year locally pushes failures to CI.
- **Rejected:** keeping the old Backlog MCP block (Backlog.md 1.55 no longer writes it; replaced the same day with the version-stamped CLI block); a separate `## Build & Deploy` section beside the commands (the skills cite one heading, *Build & Test Commands*).
- **Removed in the move:** task-ID provenance from the build and testing paragraphs ("since MV-01/TASK-080", "MV-02/TASK-089", "since TASK-080") — derivable from git and noise in an every-session file; the integration-tier paragraph condensed to a tier list, with the runbook in `docs/conventions/`.
- **Superseded entries:** —

## /doctor trim · derivable lines removed
- **Date / task:** 2026-11-08 · `/doctor` health check
- **Rule now:** —
- **Why:** removed lines a session can read from the code: "Target framework: `net8.0-windows`…" (csproj/props), "Use SDK-style csproj with `PackageReference`" (any csproj), "Classes: PascalCase" (C# default). Added the `output-window.md` row to the rules index when it was split out of `wpf.md`.
- **Superseded entries:** —

## Owner delegation · Claude runs the smoke, decides minor calls
- **Date / task:** 2026-12-08 · after smoke window 1 (TASK-162 legs)
- **Rule now:** `CLAUDE.md` › *Extra tiers* (Revit smoke); `revit-manual-test-checklist` › *Running it yourself*; `Radberi-PlanExecute` › Verification; `Radberi-BacklogMd` › Triage; `Radberi-FinishingDevelopmentBranch` › §2.
- **Why:** the owner ran every TASK-162 smoke leg by hand from `MANUAL-CHECKS.md` and found they were all PowerShell plus reading logs, which Claude can do faster: "I am ultimately a bottleneck … I should be involved where it is checks you cannot perform or is a significant user/product decision point." They also delegated minor decisions (draft triage, tiers, bug and stability tasks, whether a fix is in v1): decide, record, report. Measured the same day: Claude launched Revit 2026.5, waited for "Core startup complete: 19 steps succeeded" in the log, read the RAD·kit ribbon in-process via rvt-mcp (`verify: false`, no document), and closed Revit with `CloseMainWindow`.
- **Rejected:** keeping "only the user can run it" for anything visual (most visual checks are readable in-process); asking before each draft triage.
- **Superseded entries:** the PR #40 wording ("Anything only the user can do (smoke legs, …) also goes in `MANUAL-CHECKS.md`"), and the skills' "list the steps for the user" / "apply what the user approves".

## AGENTS.md split · tool-neutral content moves out of CLAUDE.md
- **Date / task:** 2026-12-09 · TASK-187 (audit 06 N-41, V1-23)
- **Rule now:** `AGENTS.md` holds the project, build and the standard verification (*Build & Test Commands*, *Extra tiers*), architecture, conventions, testing, task management, the rules index and the Backlog.md block. `CLAUDE.md` starts with `@AGENTS.md` and keeps *Rules & Skills* and *Recording Learnings*. Their combined budget is 200 lines.
- **Why:** agents other than Claude Code read `AGENTS.md`, not `CLAUDE.md`, the rules or the skills, so they never saw the standard verification. Claude Code reads `AGENTS.md` only through the import; imported text costs the same context, so the budget covers both files. The text was moved, not rewritten: the audit's 05 §4.2 draft predated 2027, .NET 10 and several rules. The Backlog.md block was regenerated into `AGENTS.md` with `backlog agents --update-instructions` (driven through a pseudo-console; only its version stamp changed). `/AGENTS.md` came out of `.gitignore`, where it had been a per-clone local file.
- **Rejected:** duplicating the commands in both files (they would drift); committing the audit draft as written; moving *Recording Learnings* (it governs `.claude/rules/` and the skills, which only Claude Code loads).
- **Superseded entries:** every pointer to "`CLAUDE.md` › *Build & Test Commands*" or "› *Extra tiers*" (the skills, the ProductionReadiness agent, `backlog/config.yml`'s Definition of Done, `docs/release/rc-checklist.md`) now names `AGENTS.md`.

## Standard verification builds the sample modules
- **Date / task:** 2026-12-10 · TASK-087
- **Rule now:** the standard verification loop restores and builds `src/modules/AlphaModule` and `BetaModule` for each year; they are not in `RadKit.Revit.sln`.
- **Why:** TASK-087 changed both samples. Three green runs of the solution build never compiled them, and a Revit drive ran master's Beta (deployed the day before) until the samples were built by hand. CI builds them in a separate step (`ci.yml`), so the block's "mirrors the CI matrix" was untrue.
- **Rejected:** adding the samples to the solution (their per-year restore and deploy run through the SDK's module targets, and the solution build would deploy them on every side build); a test (nothing headless can see that a project was not built).

## CI's matrix is the standard verification; local runs are scoped to the change
- **Date / task:** 2026-12-12 · TASK-331 (owner request)
- **Rule now:** the standard verification is CI's matrix on the PR's final commit. Before push: the fast loop plus a build of any year whose code changed; the local three-year loop only when CI is unavailable, for build, packaging or per-year changes, or on a local merge. After review fixes, re-verify only what they can affect. Smoke: the legs the change touches; every leg file at release candidates and smoke windows. The in-Revit tier and red-first runs are unchanged.
- **Why:** measured on TASK-322: the local three-year loop ran three times and CI once, on the same machine (the self-hosted runners), with the same checks, and none of the local runs found anything CI would not have. The reruns after review fixes covered code the fixes could not touch. CI takes about 8.5 minutes, an in-Revit run about 50 s per year, a smoke leg file about 10 minutes per year. The checks that found problems that night were the in-Revit runs (TASK-293's Retry test, TASK-322's 2027 save) and a smoke leg (TASK-330), and they stay.
- **Rejected:** dropping years from CI's matrix (per-year package pins and `#if REVIT20xx` code are what it catches); running the three Revit years in parallel (memory, and TASK-326's unexplained loss was under three at once); path-filtering CI's template job (a skipped required check needs a stand-in job, medium risk, not taken).
- **Superseded entries:** "Before claiming any work complete: run the standard verification in this session" (`AGENTS.md`), PlanExecute's baseline run in a fresh worktree and its full verification at completion, FinishingDevelopmentBranch's local rerun, PlanWrite's validation task, CodeSimplification's and the ProductionReadiness agent's "run the standard verification afterwards", and the smoke "on every year" with every leg.

## Icons and the load wall corrected (TASK-197, 2026-12-13)
- **Date / task:** 2026-12-13 · TASK-197 (V1-41; audit 01 X-6, 03 CQ-30)
- **Rule now:** `AGENTS.md` › *Architecture* (icons are committed PNGs made by hand with the Icon Helper) and the
  cross-cutting load-wall paragraph (Revit assemblies only; WPF loads headless on an STA thread).
- **Why:** nothing wires the Icon Helper into a build, so "generated at build time" sent agents looking for a build
  step. The wall paragraph put `System.Windows` behind it, but `LogPaneUiTests` loads `LogPane` headless under
  `[StaFact]`, so the wording made agents avoid WPF types the headless tier can test.
- **Checked and already right:** `build-release.md`'s same-named-target reason (the package's target replaces the
  csproj's, audit C-095), `huml.md`'s `..` claim (`Validate` rejects `.` and `..` since TASK-275), and the in-Revit
  rule's R25 `Assert.Ignore` text (gone).
- **Superseded entries:** —

## Who Decides · one stop-list, and the agent merges on green
- **Date / task:** 2026-12-27 · TASK-408 (harness review; decision-035)
- **Rule now:** `AGENTS.md` › *Who Decides*. The skills point there and state no approval of their own.
- **Why:** the approval rules disagreed. PlanWrite and BacklogMd waited for the owner's approval of every plan, while 117 of 433 task records say the plan was self-approved; PlanWrite's usage-floor section told the agent to merge on green CI, while `AGENTS.md` and Finishing gave every merge to the owner; and `AGENTS.md` allowed three failed fixes where PlanExecute allowed one retry.
- **Removed to stay in budget:** the repository line, the sample modules' naming exemption (it is also under *Coding Conventions*), the *Key libraries* bullet (`Directory.Packages.props` shows the pins), the module-config bullet (merged into the HUML convention), the note that hosted CI "is possible" (hosted CI exists since TASK-090), and `CLAUDE.md`'s pointer to SpaceHub-Plan, where the skills came from.
- **Rejected:** a list of approvals per skill (that is how they came to disagree); the agent editing the harness without approval (it would be changing its own limits).
- **Superseded entries:** *Owner delegation* above, for merges and for "whether a fix is in v1": a found defect now has to pass decision-035's filter.

## Stale facts corrected across the harness
- **Date / task:** 2026-12-27 · TASK-408
- **Rule now:** every supported year (2025, 2026 and 2027), not "both"; a public repository on hosted runners; the in-Revit tier is local because hosted runners have no Revit; WPF is not behind the load wall. The Definition of Done has three items, for new tasks only.
- **Why:** `CONTRIBUTING.md`, the PR template and Radberi-TDD still described two years; `ci.yml`, `build-release.md` and `CONTRIBUTING.md` described a private repository, a self-hosted runner and signing as an open blocker (TASK-046 is Done). The lockfile loop missed `AlphaModule.Tests`, which CI restores in locked mode. `huml-dotnet` said RAD·kit uses no Huml.Net attribute, but `[HumlIgnore]` keeps the machine-only settings out of a user's `config.huml`.
- **Definition of Done:** the old list told the agent to list smoke steps "for the user" (the agent runs them since 2026-12-08), and repeated what the finish skill and the final summary already require.
- **Superseded entries:** —

## Backlog.md pinned to 2.1.0
- **Date / task:** 2026-12-27 · TASK-409 (owner request)
- **Rule now:** `AGENTS.md` › *Task Management* names the version and the install command, once, outside the tool's managed block; `.claude/settings.json` also refuses hand edits to `backlog/completed/`.
- **Why:** nothing pinned the version, and the old block told every session to run a command that, on a fresh 2.x install, migrates the whole repository.
- **Evidence:** 2.1.0's own migration replaced the managed block (23 lines to 9). It no longer says to read the tool's overview in every conversation, so a session that only answers a question skips it.
- **Rejected:** editing inside the managed block (the CLI rewrites it on an update).
- **Superseded entries:** "Task Management" wording about the version-stamped block, in *Workflow adoption* above.
