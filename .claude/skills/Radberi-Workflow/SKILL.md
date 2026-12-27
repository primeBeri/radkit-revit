---
name: Radberi-Workflow
description: Use when planning, implementing, reviewing or finishing a tracked change in RAD·kit, from picking up a backlog task, issue or feature request to the merged pull request, or when resuming one. Also when the user says "plan this", "break this down", "execute the plan", "start implementing" or "finish the branch", or asks how to approach a complex change. Not for a small edit whose steps are already clear.
---

# From task to merged pull request

What to ask the owner, and who merges: `AGENTS.md` › *Who Decides*. Everything else is yours to decide. Ask the
question itself, with a recommendation, never "is this plan OK?".

**Unattended** (the overnight routine): run `pwsh tools/Test-UsageFloor.ps1` before each new task. On `stop`, start
nothing new: finish the task in hand, put the reason in the morning report and end the loop. With the owner present,
report it and let them decide. The next ready task is a paused one whose question has been answered, else the first under
*Next* in `pwsh tools/roadmap-status.ps1`.

## Plan

1. Read the task, or the issue with its attachments, the decisions it touches (`docs/decisions/`,
   `backlog decision list`), and the design spec and `docs/conventions/` where they apply. Track the work as a task if
   `AGENTS.md` › *Task Management* says so. Place an unplaced one first: planning out of turn is drift.
2. Trace the code: callers, dependants, existing tests, and which test tier can reach it (`Radberi-TDD`). Check Revit
   API facts with `tools/inspect-revit-api.ps1` and library facts in current documentation, not from memory.
3. Write a short numbered plan into the task and start it (`Radberi-BacklogMd` › *Project workflow*). For each step:
   the files, what proves it and at which tier, and the rule files that apply, named and not restated. Mark each step
   that touches a **high-risk surface** (below). End with the extra tiers and smoke legs the change needs.

## Implement

- In a fresh worktree the baseline is master's last CI run. If it isn't green, stop and say so.
- Test first (`Radberi-TDD`). Commit each step once its diff meets its criteria and holds nothing extra: those commits
  are the way back.
- Verification has one definition, `AGENTS.md` › *Build & Test Commands*. When code changed, also run
  `dotnet format RadKit.Revit.sln --verify-no-changes` before the push: a format failure costs a whole CI round.
- Don't pipe test output through `tail` or `Select-Object -Last`: it cuts the failure list.
- After three failed fixes in a row, stop and ask. Unattended, record what was tried, pause the task and take the next.

### Work found mid-task

Classify it, act, and get back to the task. The full protocol is `docs/roadmap.md` › *How the plan changes*.

| The found work… | Do |
|---|---|
| **blocks this task's acceptance criteria** | In scope: `--append-plan` the step, do it, and name it in the final summary |
| **threatens the release**: data loss, a start-up crash, a security or privacy leak, a Met criterion broken | Create a High `bug` in Bug Fixes with the evidence, tell the owner now, and ask whether it interrupts. If it does, pause this task. Unattended: record the question on the bug, finish the current task, and put the bug first in the report |
| **is anything else**, a reviewer's out-of-scope suggestion included | `backlog draft create "<title>" -d "Found while: TASK-xxx. <evidence>"`, with no milestone, and carry on. **Never fix it on this branch** |

At most two tasks are In Progress per stream: the current one and one paused. The pause and resume comments are in
`Radberi-BacklogMd` › *Waiting and pausing*; `pwsh tools/roadmap-status.ps1` shows where to resume.

## Review

**High-risk surfaces:** updater downloads, staging, apply or rollback; the Bootstrap; the module loader (ALCs, unloading,
the compatibility gate, path containment); the public SDK's API and the manifest schema; signing and packaging; the
per-year build.

Commit first, because the reviewer reads commits only. Then run the `Radberi-ProductionReadiness` agent with the task ID
and the base:

- **after each step on a high-risk surface, if another step follows, before you start that one:** the base is the commit
  before the step; name the step by its number in the plan;
- **at the end**, with the base branch, when the plan had such a step, the change touches ribbon hot-reload, or the diff
  passes about 200 lines (leave out `backlog/` and generated files).

Otherwise read the final diff yourself, line by line, against the criteria and the rule files the plan names.

Findings are suggestions: the reviewer has not seen why the design was chosen. For each one:

1. Check it against the code. Reviewers suggest APIs the Bootstrap lacks (.NET 8 on 2025/2026) and Revit calls that
   are invalid outside an API context. Grep for real usage before "implementing it properly"; unused means remove.
2. Fix what holds, and decline the rest with a reason. A finding that contradicts a recorded decision is declined; ask
   the owner only if you think the decision itself should change.
3. Commit the fixes and have the same agent re-check them (`SendMessage`) until it passes. Re-run only what the fixes
   can affect, then every tier the plan names once more on the final code.

Apply the simplifications you agree with yourself, within `Radberi-CodeSimplification`'s guardrails.

## Finish

1. **Evidence**, from this session: each criterion checked line by line, a fixed bug's original symptom re-tested, an
   agent's work confirmed in the diff and not from its report, and the smoke legs the change touches run by you on
   every installed year (`revit-manual-test-checklist`). A check that only a person can do is reported as unverified.
2. **Triage this task's drafts** (`Radberi-BacklogMd` › *Placing and triaging*).
3. **Scope check:** compare `git diff --name-only <base>...HEAD` with the plan. Justify a stray file in the final
   summary, or move it out as a draft.
4. **Learnings:** `CLAUDE.md` › *Recording Learnings*. Usually there are none, and then say nothing.
5. **Pull request:** tick what is proven and write the final summary (`Radberi-BacklogMd` › *Project workflow*), then
   push and open the PR without offering a menu. The body is that summary, then the tiers run, the checks still owed,
   and the drafts with their triage. Add the owed checks to `MANUAL-CHECKS.md`. If the task closes the last item of a
   phase gate, say that the gate review is due.
6. **Merge** once CI is green on the final commit and every finding is fixed or answered. If the merge is the owner's,
   name the rule in the body, list the PR in `MANUAL-CHECKS.md` and carry on with the next ready task.
7. **Close**, only after the merge: remove the worktree, then the branch; update or close the linked GitHub issue; and
   remove what this branch settled from `MANUAL-CHECKS.md`. Set the task Done on the next branch, so that the record
   goes in with the next PR.

## Git traps

- **Confirm the base** (`git merge-base HEAD origin/master`): a branch can be stacked on another feature branch.
- **Squash only a branch that contains the base:** merge `origin/master` in first, and check
  `git merge-base --is-ancestor origin/master HEAD`. `git reset --soft` keeps the branch's tree, so a squash onto a
  newer base silently reverts everything merged since the branch was cut.
- **Stacked PRs:** open the PR against the branch it is stacked on, and say so in the body. Before merging the base PR,
  retarget the stacked one (`gh pr edit <n> --base master`): deleting the base branch closes it, and a closed PR can be
  neither retargeted nor reopened. After that merge, merge `origin/master` into yours and push, so CI runs on the result.
- **Merge locally only when the owner asks,** and from the main checkout (listed first by
  `git worktree list --porcelain`): Git won't check the base branch out twice. If `git -C "$main" status --porcelain`
  isn't empty, stop and ask. CI does not run on a local merge, so run the local three-year loop there.
- **Discarding work needs the owner to type `discard`**, after you list the branch, its commits and the worktree path.
- **Remove the worktree before the branch.** After `EnterWorktree`, call `ExitWorktree` with `action: "remove"` (add
  `discard_changes: true` when discarding). After `git worktree add`, use `git worktree remove`, then `git branch -d`
  (`--force` and `-D` when discarding). After a squash merge Git calls the commits unmerged: once the PR shows as merged
  at your HEAD and the tree is clean, `discard_changes: true` or `-D` is clean-up, not discarding.

History: `HISTORY.md` in this skill's directory (read on demand).
