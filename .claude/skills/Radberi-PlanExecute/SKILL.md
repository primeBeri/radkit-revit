---
name: Radberi-PlanExecute
description: Use when executing an implementation plan produced by Radberi-PlanWrite, or when resuming plan execution after a break. Trigger when a plan is ready to start, the user says "execute the plan" or "start implementing", or references a previously written plan to begin work on.
---

**After context compaction:** Re-read this skill AND `./spec-reviewer-prompt.md` before continuing.

# Session-Based Plan Execution

Execute plan tasks sequentially, with proportionate verification per task and an end-of-plan review scaled to the plan.

## Before Telling the User It Is Done

- Each task has been checked against its acceptance criteria (Checking Model), the end-of-plan review has run at its scale, and the verification was read: CI's matrix on the final commit and every extra tier run in this session (Verification).
- The related Backlog task or GitHub issue is updated.
- Out-of-scope issues, found by reviewers or while working, are captured as drafts and listed for triage
  (*Work found mid-task*, below); release threats were raised with the user at once.
- The Revit smoke legs the change touches have been run by you on every installed year, with the evidence read; only
  checks needing human eyes or hands are in `MANUAL-CHECKS.md`, step by step, with what each should show.

## The Workflow

```
1. Setup
   └─ Read the plan on the Backlog task (`backlog task view <id> --plain`) → Extract tasks with complexity tiers
   └─ Track tasks with the harness task list
   └─ In a fresh worktree: the baseline is master's last CI run (stop and say so if it isn't green)
2. Per Task
   └─ Implement task (invoke required skills)
   └─ Check per the Checking Model below
   └─ Commit when the check passes
3. Completion (after all tasks)
   └─ Fast loop and the tiers the plan names (below); CI's matrix gates the PR
   └─ End-of-plan review, scaled (below): the review agent or an inline self-review
   └─ Findings: evaluate → fix → re-review (same agent, via SendMessage)
   └─ Invoke Radberi-FinishingDevelopmentBranch
```

## Checking Model

Checking effort scales with what a wrong task costs, not with ceremony:

| Tier | Check |
|------|-------|
| **Trivial** | None. Batch contiguous Trivial tasks and report completion as a group. |
| **Standard** | **Orchestrator inline check** — no subagent. Run `git diff` for the task's changes and compare against the acceptance criteria line by line; confirm nothing extra was built. You have the plan and conversation context; a subagent would re-derive it at full cost. |
| **Complex** | **Direction Check subagent** — independent verification per `./spec-reviewer-prompt.md`: diff-fed, run on Sonnet, one persistent agent continued via `SendMessage` across tasks. |

**Short-plan rule:** for plans with **3 or fewer implementation tasks**, skip Direction Check subagents entirely — the end-of-plan review arrives soon enough to be the backstop. Inline checks still apply.

Direction Checks exist because an independent reader with no stake in the implementation catches drift the implementer rationalises. Reserve that cost for Complex tasks — multi-file changes, architectural decisions, SDK contract / ALC / updater surface — where drift compounds.

## Verification Before Claiming Anything

Read the verification output before claiming success, from this session's runs and CI's, never from memory of a previous run. The project's **standard verification** is defined once, in `AGENTS.md` › *Build & Test Commands*: CI's matrix (locked restore, a warning-clean build and the headless suite for every supported year, the sample modules, the template, the bundle and the format check) on the PR's final commit. Locally, run only what can catch something CI won't, or catch it sooner:

- **Before push:** the fast inner loop (`tools/run-tests.ps1`), `dotnet format RadKit.Revit.sln --verify-no-changes` when code changed (a format failure costs a whole CI round), and a build of any year whose code changed (`#if REVIT20xx`, per-year packages). The local three-year loop only when CI is unavailable, or for build, packaging and per-year configuration changes.
- **After review fixes:** re-verify only what the fixes can affect. Docs and comments: nothing. In-Revit tests: build, then that tier on the year that proves them. Product code: the fast loop, and the extra tiers that cover the changed path. Run every tier the plan names once more on the final code, not after each fix.

Add the extra tiers listed there when the change calls for them, and say in the report which tiers you ran:

- **In-Revit integration tier** — the change touches a path only reachable with Revit loaded.
- **Bundle check** — build, packaging, signing or deploy changes.
- **Revit smoke** — startup, ribbon, updater, hot-reload. **Run it yourself** on every installed year, the legs the change touches (`-Leg`; all of them at release candidates and smoke windows) (`revit-manual-test-checklist` › *Running it yourself*): launch Revit, read the log and the files, query the ribbon and loader in-process via rvt-mcp, close Revit. Record the result per year on the task and in TASK-146's smoke-window record. Only a check that needs human eyes or hands (a flicker, a dialog only a person can drive, a machine you cannot reach) goes to `MANUAL-CHECKS.md`, step by step; report that part as unverified until it comes back. A failing leg becomes a draft (decision-018).

Don't pipe test output through `tail` or `Select-Object -Last`, which truncates the failure list.

Evidence rules: "tests pass" requires test output with 0 failures; "bug fixed" requires the original symptom re-tested; "agent completed" requires the VCS diff showing the changes, not the agent's success report; "requirements met" requires the line-by-line acceptance-criteria check.

## Commit Cadence

Commit after each task passes its check (or after a trivial batch completes). This creates clean rollback points — if a later task goes wrong, earlier work is safely preserved.

## Progress Reporting

After each task (or trivial batch), briefly report to the user what was completed and what's next.

## End-of-Plan Review (scaled)

| Plan | Review |
|------|--------|
| Has a **Complex** task, or more than three tasks | The `Radberi-ProductionReadiness` agent, given the task ID and the base branch |
| Three or fewer tasks, all Standard/Trivial | **Inline self-review**: read `git diff origin/master...HEAD` against the rule files the plan's tasks name, line by line; no agent |

The agent is read-only and reports once: findings, then at most five simplifications worth making now. Apply the
ones you agree with yourself (`Radberi-CodeSimplification` holds the guardrails). There is no second pass.

## Handling Review Findings

Findings from Direction Checks, Production Readiness, or any reviewer are suggestions to evaluate, not orders to follow. Reviewers have full codebase access but **lack the conversation context about WHY design decisions were made** — verify each finding against codebase reality before implementing:

1. **Verify it's technically correct for THIS codebase** (.NET 10 runtime with `LangVersion latest` — the Bootstrap compiles for .NET 8 on 2025/2026 — Revit 2025/2026/2027 API, collectible module ALCs — a reviewer may suggest .NET 9+ APIs or Revit calls that are invalid outside an API context) and doesn't break existing functionality or conflict with an agreed architectural decision (`docs/decisions/`).
2. **YAGNI check:** when a reviewer suggests "implementing properly" or adding features, grep for actual usage first. Unused → propose removal instead.
3. Fix what survives; push back on the rest with technical reasoning (reference working tests/code). Reject a finding that contradicts a recorded decision, and record why; ask the owner only if you think the decision itself should change.
4. Re-check with the same review agent; repeat until it passes.
5. Summarise what was found, fixed, and deferred.

When feedback is correct, fix it and say "Fixed. [what changed]". If you pushed back and were wrong, state the correction factually and move on.

## Failure Handling

**Task failure:** find the root cause and fix it. After three failed fixes in a row, stop and ask (`AGENTS.md` › *Testing*); unattended, record what was tried, pause the task and take the next ready one.

## Work Found Mid-Task (drift control)

A bug, gap or idea found while executing is the commonest way off the plan. Classify it, act, and get back
to the task; the full protocol is `docs/roadmap.md` › *How the plan changes*.

| The found work… | Do |
|---|---|
| **blocks this task's acceptance criteria** | In scope. `--append-plan` the step, do it, and name it in the final summary. Ask first only if the step is on the stop-list (`AGENTS.md` › *Who Decides*) |
| **threatens the release**: data loss, a startup crash, a security or privacy leak, a Met criterion broken | Create a High `bug` in Bug Fixes with the evidence, tell the user now, and ask whether it interrupts. If it does, pause (below). Unattended: record the question on the bug, which waits for the answer; finish the current task, which doesn't; and put the bug first in the report |
| **anything else**, including reviewer suggestions outside the task | `backlog draft create "<title>" -d "Found while: TASK-xxx. <evidence>"` (no milestone) and carry on. **Never fix it on this branch** |

**Pausing:** the interrupted task stays In Progress with
`--comment "Paused for TASK-y at <step>; resume from <point>"`. At most two In Progress tasks per stream
(the current one and one paused). To resume, read `pwsh tools/roadmap-status.ps1` (or the In Progress list
and the latest pause comment), then add `--comment "Resumed from <point>"`.

## Integration

- `Radberi-PlanWrite` — creates the plan
- `Radberi-ProductionReadiness` — end-of-plan review agent
- `Radberi-FinishingDevelopmentBranch` — completion
