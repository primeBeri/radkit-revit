# History: Radberi-PlanExecute

Read on demand. See `.claude/history/README.md`.

## One review pass, one retry limit, and a default for unattended runs
- **Date / task:** 2026-12-27 · TASK-408 (decision-035)
- **Rule now:** SKILL.md › *End-of-Plan Review* and *Failure Handling*. One read-only review; three failed fixes in a row, then stop and ask; unattended, pause the task and take the next ready one. Diffs are against `origin/master...HEAD`.
- **Why:** "retry once, then escalate" contradicted the three in `AGENTS.md`. The second review pass asked the user to confirm tidy-ups. `git diff master` compares with a local branch that may be stale.

## Manual Revit smoke no longer holds a task open
- **Date / task:** 2026-12-07 · decision-018 (P0b, roadmap r1)
- **Rule now:** SKILL.md › verification tiers, *Manual Revit smoke*. List the steps for the user and add them to the next smoke window's checklist. The Revit behaviour is reported as unverified, but the task can close on merged code with headless tests.
- **Why:** Backlog unblocks a dependant only when its dependency is Done. Holding each task open for its manual leg made the critical path wait on the owner's batched smoke windows, adding 2-3 units at r1.
- **Replaced:** "mark the work unverified until they report back", which kept the task open.

## Work found mid-task · the three-way rule (drift control)
- **Date / task:** 2026-12-06 · TASK-144 (after the 2026-12 v1 audit)
- **Rule now:** SKILL.md › *Work Found Mid-Task*. A blocker is in scope; a release threat goes to the user at once; anything else becomes a draft and work returns to the task. A paused task keeps an In Progress "Paused for…" comment, with at most two In Progress tasks per stream.
- **Why:** RAD·kit had no roadmap, and work drifted into bugs and ideas found mid-task, after which it was hard to tell where to rejoin the plan (the owner's words at the audit). Agents are the main source: a found bug invites a fix. Plan 007 showed that a rule kept only in a document decays; its one-off check regressed through backlog notes.
- **Replaced:** "Out-of-scope issues raised by reviewers are flagged to the user, for the backlog or an immediate fix". That gave no default, so the fix usually won.
- **Rejected:** a hard ban on any unplanned work. Blockers and release threats are legitimate, and a ban would only hide them.

## Adopted from SpaceHub-Plan · RAD·kit port
- **Date / task:** 2026-11-08 · workflow adoption (replaces gsd)
- **Rule now:** this skill and `spec-reviewer-prompt.md`, ported from SpaceHub-Plan's copies of 2026-10-25.
- **Changed in the port:** base branch `master` (not `main`); verification tiers are RAD·kit's (both-year build + headless suite + format as standard; in-Revit integration, bundle check and manual Revit smoke as extras); manual smoke is something the agent lists for the user, never claims; reviewer findings are checked against .NET 8 / Revit API / ALC realities and `docs/decisions/`; the Direction Check's "implications" line names path containment, signatures, the load wall, ALC unloadability and SDK compatibility instead of tenant isolation.
- **Superseded entries:** —

## Every plan ended in a two-pass review (replaced 2026-09, SpaceHub TASK-379)

Inherited from SpaceHub. Audit §6 (points 4-6): plans restated rules that load automatically anyway,
every plan ended in a two-pass Opus review whatever its size, and Finishing forbade a recommendation.
The replaced wording:

> Execute plan tasks sequentially, with proportionate verification per task and a **Production Readiness + Code Simplification** review at the end.
>
> - ❌ Claiming "all tasks complete" without the Production Readiness review
>
>    └─ Launch Radberi-ProductionReadiness agent with files-changed list
>    └─ Findings: evaluate → fix → re-review (same agent, second pass via resume/SendMessage)
>    └─ Pass 2: Code Simplification — present suggestions → user confirms → apply
