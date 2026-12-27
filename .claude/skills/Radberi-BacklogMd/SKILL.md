---
name: Radberi-BacklogMd
description: Use when creating, placing, triaging, pausing, closing or archiving Backlog.md tasks, drafts, milestones or decisions in RAD·kit, and before any other change to a Backlog record. Holds what the tool's own guides do not know, such as tiers, ordinal bands, the draft filter, questions for the owner and the tidy.
---

# Backlog.md in RAD·kit

How the tool works is in its own guides (`backlog agent-instructions`, then the guide it names for the step) and
`backlog <command> --help`. This skill holds only what is specific to this project, and **wins where the two differ**:
the guides ask for approval of larger plans and of follow-up tasks, and here only the stop-list does
(`AGENTS.md` › *Who Decides*). The pinned version is in `AGENTS.md` › *Task Management*.

**Never hand-edit a record under `backlog/`**; the project settings refuse it. Reading the files is fine. Only
`backlog/config.yml` is edited by hand, for keys the CLI refuses to set, such as `definition_of_done`.

## Project workflow

1. **Search first**: `backlog search "<keywords>"`, and `backlog task list --completed --search "<keywords>"`.
2. **Start** in one call: `backlog task edit <id> -s "In Progress" -a @claude --plan "…"`. Pass `-a` only on this
   first claim: on a task that already has an assignee, the whole edit is refused, even for the same name.
3. **While working**: progress in `--append-notes`, and only what the summary will not hold: measurements, rejected
   options, how to resume. Tick each criterion as it is proven (`--check-ac 1,3`).
4. **Wrap-up**: `--final-summary` is the PR description: outcome first, then what changed, the tiers run, checks still
   owed, risks and follow-ups.
5. **Done** needs every criterion and Definition of Done item ticked, or the CLI refuses it. **Never pass `--force`.** A
   Revit leg that cannot run now is ticked when its steps are in the next smoke window's checklist; the window runs it, and a
   failure comes back as a draft (decision-018). Leave Done tasks on the board until the tidy.

`--plan`, `--notes` and `--final-summary` replace; their `--append-*` forms append.

## Placing and triaging

`docs/roadmap.md` › *How the plan changes* owns the protocol. A new task carries the *why*, criteria, a milestone,
`--type`, a tier label, an ordinal and its dependencies, never a plan.

- **Tier**, exactly one label: `must-v1` (traces to a Must criterion of the v1 definition), `should-v1` or `post-v1`.
  No tier label means unplaced.
- **The ordinal is the execution order.** Always set it, in the phase band of the roadmap's table, in steps of 100;
  halve the gap to slot one in. The CLI's default (the highest + 1000) can land inside a band.
- **Work found mid-task is a draft, not a fix and not a question**, with **no milestone** (that marks the inbox):
  `backlog draft create "<title>" -d "Found while: TASK-xxx. <evidence>"`. A blocker or a release threat is not a draft:
  `Radberi-Workflow` › *Work found mid-task*.
- **Triage** at the end of each task and at each phase gate. **A draft becomes 1.0 work only if** a 1.0 user would meet
  the defect, a Must task needs it, or the owner asked for it. Any other worth keeping goes to `Ideas` as `post-v1`,
  whatever its type; the rest are archived, saying why. `backlog draft promote DRAFT-n` gives it a new task ID, then set
  `-m`, `--type`, `--priority`, `--add-label <tier>`, `--ordinal` and `--dep`. **Make the call yourself**, with the
  reason in a task note, and list each in your report.
- **A bug** is incorrect shipped behaviour, in any milestone: `--type bug` and a priority, plus the label `data-loss` if
  it can lose user data. No High or `data-loss` bug may be open at the RC (V1-31, TASK-149). Removing code that cannot
  affect a 1.0 user is a chore (decision-001).
- **Titles** stay under about 100 characters, with the detail in the criteria: the title becomes the file name, and a
  long one breaks `git show` on Windows.
- **Decisions**: product and plan in `backlog decision create`, architecture in `docs/decisions/`. A new record amends or
  supersedes an old one; never rewrite it.

## Milestones: every task has one

1. **The current thread of work**, if the task belongs to one.
2. **A new thread milestone**, if it starts one: more than one task, and a description saying what closes it. The CLI
   cannot edit that description later.
3. **A rolling milestone** otherwise. These are drained, never archived: `Bug Fixes` (defects outside any thread),
   `Mop-up` (chores, docs, rules, tech debt, spikes) and `Ideas` (future features, and found work that is not 1.0
   work). `High` there means "before the next feature is planned".

## Waiting and pausing

- **Waiting on the owner**: `backlog task ask <id> "<one question; the steps are in MANUAL-CHECKS.md>"`, add
  `--comment "Paused for the owner's answer to Q<n>; resume from <point>"`, and take the next ready task. Record the
  reply with `backlog task answer`. The owner's queue is `backlog task list --needs-feedback`.
- **Interrupted**: the task stays In Progress with `--comment "Paused for TASK-y at <step>; resume from <point>"`, then
  `"Resumed from <point>"`. `tools/roadmap-status.ps1` reads those words.

## The tidy, at each phase gate

1. Close every In Progress task whose work is merged and whose items are all proven: final summary, then Done.
2. Record the drift measures (`pwsh tools/roadmap-status.ps1 -Since <last gate>`): archived tasks drop out of them.
3. Archive finished thread milestones **before** their tasks, because the count ignores archived tasks. They are hidden
   from `backlog milestone list` without `--show-completed`.
4. Archive every Done task, one `backlog task archive <id>` at a time; `backlog cleanup` needs a person at a terminal.
   Done tasks go to `backlog/completed/`, unfinished ones to `backlog/archive/tasks/`. Never delete a completed one.
5. Check each open task against the code, not its text: still true, superseded (archive, naming what replaced it) or
   partly delivered (retitle to what remains). Record the verdict as a comment.
6. Commit `backlog/` once for the batch.

## Shell

- Plain lists stop at 50 rows; the last line gives the command for the next page.
- PowerShell: quote `'@claude'`, because bare it is splatting. In Bash and PowerShell alike, put text with backticks or
  `$` in single quotes, or pass a file: `"$(cat file)"`, `(Get-Content -Raw file)`.
- `auto_commit` is off: commit `backlog/` with the work it describes.

History: `HISTORY.md` in this skill's directory (read on demand).
