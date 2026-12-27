# History: Radberi-FinishingDevelopmentBranch

Read on demand. See `.claude/history/README.md`.

## Push, open the PR, merge on green · the five-option menu removed
- **Date / task:** 2026-12-27 · TASK-408 (decision-035)
- **Rule now:** SKILL.md › *3. Integrate*. The agent merges its own green, reviewed PR; the owner merges what `AGENTS.md` › *Who Decides* reserves.
- **Why:** work reaches master through pull requests anyway, and the menu held up a finished branch until someone chose.

## Triage and scope check before the options
- **Date / task:** 2026-12-06 · TASK-144
- **Rule now:** SKILL.md › *2. Triage and scope check*. Triage the drafts the task produced, compare the changed files with the plan, and flag a phase gate that falls due. The PR body lists the drafts.
- **Why:** the end of a task is the one moment when found work is both fresh and no longer competing with the task for attention. Triage here stops drafts piling up unread, and the file check catches a side fix that slipped onto the branch (`docs/roadmap.md` › *How the plan changes*).

## Adopted from SpaceHub-Plan · RAD·kit port
- **Date / task:** 2026-11-08 · workflow adoption (replaces gsd)
- **Changed in the port:** base branch `master`; stacked-PR handling (RAD·kit routinely stacks PRs, e.g. TASK-084's PR #11 on #9); the PR body reuses the Backlog final summary and names any manual Revit smoke still owed.
- **Superseded entries:** —

## Options presented without a recommendation (replaced 2026-09, SpaceHub TASK-379)

Inherited from SpaceHub. Audit §6 (points 4-6): plans restated rules that load automatically anyway,
every plan ended in a two-pass Opus review whatever its size, and Finishing forbade a recommendation.
The replaced wording:

> Present exactly these 5 options, with no extra explanation:

- **2026-12-09 (found while finishing TASK-164's stacked PRs):** PR #84 was stacked on #83. Merging #83 with branch deletion closed #84; GitHub did not retarget it, and refused both a retarget and a reopen. It was replaced by #87, rebased onto master. Added: retarget the stacked PR before merging its base.
