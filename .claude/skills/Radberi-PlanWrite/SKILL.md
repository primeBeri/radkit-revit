---
name: Radberi-PlanWrite
description: Use when planning multi-step implementation work — features, bugfixes, refactoring, or any task requiring multiple files or steps. Trigger when the user has requirements, specs, GitHub issues, backlog tasks, or describes a feature to build, before writing any code. Also use when the user says "plan this", "break this down", or asks how to approach a complex change.
---

# Writing Plans

## Unattended Runs: Check the Usage Floor First

When you start a new task without the owner present (the overnight routine), run
`pwsh tools/Test-UsageFloor.ps1` first. The owner's rule: the weekly allowance left must stay at least 5% per day
before the reset. On `stop`, start nothing new. Finish the task in hand (its PR, the merge on green CI and the
morning report), record the reason in the report, and end the loop. With the owner present, report it and let them decide.

## Recommended: Plan Mode

If not already in Plan Mode, suggest switching (`/plan`) for safety — it prevents accidental edits during research. Not required.

## Input Sources

Before planning, check for existing context that shapes the plan:

- **Backlog task**: `backlog search "<keywords>" --plain`, then `backlog task view <id> --plain` — read description, acceptance criteria, milestone, dependencies, tier label and ordinal. An unplaced task (no tier label) is placed with the user before it is planned (`docs/roadmap.md` › *Execution order*); planning it out of turn is drift
- **GitHub issue**: `gh issue view <n>` — read all info including screenshots/attachments
- **User conversation**: extract requirements from discussion history
- **Design and decisions**: the design spec (`docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md`), decision records in `docs/decisions/` and the backlog (`backlog decision list --plain`, the roadmap decisions), and the conventions in `docs/conventions/`. If the work contradicts a recorded decision, say so and ask before planning around it

Keep these sources in step with the work, per `Radberi-BacklogMd` › Project workflow: on approval, set the task `In Progress` and write the plan summary into it (one call); append implementation notes as you go; write the final summary (the PR description) at wrap-up; add the `Blocker` label with a note if blocked.

## Research & Discovery

- **Trace affected code**: identify files to modify, their callers, and downstream dependencies (CodeGraph first, where indexed)
- **Check existing tests**: understand current coverage to scope TDD work, and which **tier** can reach the code (headless xUnit vs in-Revit NUnit — `docs/conventions/testing.md`)
- **Use Context7 MCP and Web Search** for up-to-date API/framework documentation; the Revit API itself via `tools/inspect-revit-api.ps1` rather than memory
- **Ask clarifying questions** about scope, constraints, and success criteria

After research, suggest YAGNI simplifications where appropriate.

### Rules and Skills Review

Review `CLAUDE.md` and the relevant `.claude/rules/` for each task, then **name** the rule files and skills in the task (per the [Task Format](#task-format) guidance). Don't summarise them: the rules auto-load when the executing agent touches the files, and a restated copy in the plan goes stale.

See `references/skill-lookup.md` for the task-type to skill mapping.

## Plan Structure

### Required Plan Tasks

Every plan must include:

1. **Implementation tasks** — the core work
2. **Validation task** — the fast loop, then CI's standard verification on the PR (`AGENTS.md` › *Build & Test Commands*); add the in-Revit integration tier for Revit-bound paths, the bundle check for build/packaging changes, and the Revit smoke legs the change touches, run by the executing agent itself; only human-only checks go to the user (`Radberi-PlanExecute` › Verification), then commit
3. **End-of-plan review task** — scaled as `Radberi-PlanExecute` › *End-of-Plan Review* sets it: the `Radberi-ProductionReadiness` agent (Pass 1) when the plan has a Complex task or more than three tasks; an inline self-review against the named rules for three or fewer Standard/Trivial tasks; Pass 2 (simplification) only above about 200 changed lines or on request.
4. **Learning capture (may be empty)** — apply the admission test in `CLAUDE.md` › *Recording Learnings* to what the work taught. "Nothing to record" is the expected outcome for most plans. When something does pass the test, prefer a test with a good failure message over a rule, keep the rule to an imperative line with the story in `.claude/history/`, and include the sweep: `grep` the other rules, skills, the agent and `CLAUDE.md` for copies of the old statement and update every one.

### Task Format

Each task includes **Complexity** and **Skills** lines. Complexity controls how PlanExecute verifies the work (Trivial = no check, Standard = orchestrator checks the diff against acceptance criteria inline, Complex = independent Direction Check subagent). Skills tell the executing agent which domain-specific guidance to load.

```md
**Task N:** [Description]
**Complexity:** Trivial | Standard | Complex
**Skills:** [comma-separated skill names or "None"]
**Description:** [TaskDescription, including file paths, relevant code snippets, testing requirements and tier, and the rule files that apply — named, not restated]
**Acceptance Criteria:**
- [Conditions that must be met — these become the Direction Check's verification spec]...
```

### Complexity Tiers

| Tier | Criteria | Examples |
|------|----------|----------|
| **Trivial** | Single file, <10 lines, mechanical | Fix typo, config default, log message |
| **Standard** | Clear spec, 1-3 files | New manifest field, new command, dialog tweak |
| **Complex** | Multiple files, architectural decisions | Loader/ALC changes, updater staging, SDK contract changes |

**Default to Standard** if unsure. Err toward higher for anything touching the SDK's public contract (modules compile against it), the module ALC, the updater/bootstrap path, signing, or per-year build configuration.

### Example Plan (illustrative)

```md
> **Execution:** This plan is implemented via `Radberi-PlanExecute`.

**Task 1:** Add an optional `min-core-version` key to the module manifest
**Complexity:** Standard
**Skills:** Radberi-TDD, huml-dotnet
**Description:** Add the property to the manifest POCO and parse it as a semantic version. Absent = no
  constraint. Rules: the HUML rule files (auto-load with `*.huml` and the manifest code).
**Acceptance Criteria:**
- Headless test seen failing first, then passing, for present / absent / malformed values
- Malformed value is a manifest validation error naming the module and key, not an exception

**Task 2:** Skip modules whose `min-core-version` is above the running Core at load
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:** Check before the module's ALC is created, so a rejected module never loads an assembly.
  Rules: `loader.md` (auto-loads with `**/Loader/**`).
**Acceptance Criteria:**
- Rejected module logs one warning with both versions and is absent from the ribbon
- No ALC is created for it (headless test on the decision; no Revit types in the tested class)

**Task 3:** Validation — fast loop, CI's standard verification (`AGENTS.md` › Build & Test Commands); Revit smoke: load a module with a too-high `min-core-version`; commit
**Task 4:** End-of-plan review — has a Complex task, so Pass 1 by the `Radberi-ProductionReadiness` agent
**Task 5:** Learning capture (may be empty) — admission test in `CLAUDE.md` › Recording Learnings, including the sweep
```

## Approval & Handoff

1. Display complete plan with exact file paths
2. Ask: "Does this plan look correct? Reply 'Approved' to proceed."
3. On approval, update the Backlog task (status, assignee, plan summary), then invoke `Skill(skill: "Radberi-PlanExecute")`
