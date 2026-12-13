---
name: Radberi-FinishingDevelopmentBranch
description: Use when implementation is complete, all tests pass, and you need to decide how to integrate the work - guides completion of development work by presenting structured options for merge, PR, or cleanup
---

# Finishing a Development Branch

## 1. Verify

The extra tiers the plan called for have passed this session on the final code, and the fast loop on the current
commit (`Radberi-PlanExecute` › Verification). The standard verification is CI's matrix on the pushed commit: merge
only when it is green. If anything fails, stop and fix it before offering options. Outstanding manual Revit smoke
steps are listed again here, not assumed done.

## 2. Triage and scope check

Drift is cheapest to stop here, while the context is fresh (`docs/roadmap.md` › *How the plan changes*):

1. **Triage this task's drafts.** `backlog draft list --plain`; for each whose description says
   "Found while: <this task>", decide and apply: promote (milestone, tier label, an ordinal in its phase
   band, dependencies) or archive with a reason (`Radberi-BacklogMd` › *The roadmap*). Don't ask; list
   each call and its reason in the report and the PR body.
2. **Scope check.** Compare `git diff --name-only $(git merge-base HEAD <base>)` with the task's plan. A file
   the plan does not account for is justified in the final summary or moved out as a draft.
3. If the task closes the last item of a phase gate, say so: the gate review in `docs/roadmap.md` is due.

## 3. Offer the options

Confirm the base branch (`git merge-base HEAD master`; branches can be stacked on another feature branch,
so check which one the work was cut from), then offer these five and recommend one with a one-line reason
(e.g. "2, because this changes the SDK contract and deserves review"):

1. Merge back to the base branch locally
2. Push and create a pull request
3. Push, keep the branch
4. Keep the branch as-is
5. Discard this work

## 4. Gotchas when executing

- **Squash only a branch that contains the base:** merge `origin/master` in first, and check
  `git merge-base --is-ancestor origin/master HEAD`. `git reset --soft` keeps the branch's tree, so a squash onto a
  newer base silently reverts everything merged since the branch was cut (PR #155 undid #152 and #154).
- **Merge from the main checkout, not the feature worktree.** Git refuses to check out the base branch in a
  second worktree while the main checkout has it. Find the main checkout with
  `git worktree list --porcelain` (listed first), check `git -C "$main" status --porcelain` is empty
  (otherwise stop and ask), then checkout, pull and merge there. CI does not run on a local merge, so run the
  local three-year loop (`AGENTS.md`) there.
- **Stacked PRs:** when the base is another feature branch, open the PR against that branch, not `master`,
  and say so in the PR body. Before merging the base PR, retarget the stacked one
  (`gh pr edit <n> --base master`): deleting the base branch on merge closes it, and a closed PR cannot be
  retargeted or reopened.
- **Discard needs the user to type `discard`**, after you list the branch, its commits and the worktree path.
- **Remove the worktree before the branch** (git won't delete a checked-out branch). If the session used
  `EnterWorktree`, call `ExitWorktree` with `action: "remove"` (add `discard_changes: true` for option 5);
  for a `git worktree add` worktree, `git worktree remove` then `git branch -d` (`--force` / `-D` for option 5).
- Options 2–4 keep the worktree: it may be needed for review changes.
- Bring `MANUAL-CHECKS.md` up to date (`AGENTS.md` › Extra tiers): a PR left for the user to merge, any
  human-only check still owed, and product decisions; remove what this branch settled. Never put a check
  there that you can run yourself.
- PR body: the Backlog task's final summary (`Radberi-BacklogMd` › Project workflow), a test plan naming
  the tiers run and any manual smoke still owed, and the drafts captured during the task with their triage.
