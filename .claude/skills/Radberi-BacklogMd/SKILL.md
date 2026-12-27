---
name: Radberi-BacklogMd
description: Use when creating tasks, updating task status, managing acceptance criteria, archiving, or using the Backlog.md CLI for task tracking; invoke before any task file operations or when planning multi-step work that needs tracking
---

# Backlog.md Task Management

Written against Backlog.md **1.57.4**, CLI mode (the MCP server is disabled for this repo). **Don't upgrade to 2.x in
passing:** its first command migrates the whole repository, which `backlog_data_version` in `backlog/config.yml` holds
off until the migration is done on its own branch. The tool ships its own version-matched guides; read the one that fits before acting, and use this skill for what is specific
to this project:

| Before… | Read |
|---|---|
| creating or splitting tasks | `backlog instructions task-creation` |
| planning, changing status, adding notes | `backlog instructions task-execution` |
| checking criteria, final summary, marking Done | `backlog instructions task-finalization` |
| an unfamiliar flag | `backlog <command> --help` |

## The golden rule

**Never hand-edit task, draft, document, decision or milestone files under `backlog/`.** Every change goes
through the CLI, with `--plain` on reads. Reading the files is fine. The one exception is
`backlog/config.yml` keys the CLI refuses to set, such as `definition_of_done`, where the CLI itself tells
you to edit the file.

## Project workflow

1. **Before starting**: search for an existing task (`backlog search "<keywords>" --plain`).
2. **Plan** (`Radberi-PlanWrite`). Plans need no approval; the only stops are in `AGENTS.md` › *Who Decides*.
3. **Start**, in one call: `backlog task edit <id> -s "In Progress" -a @claude --plan "…"`.
4. **During work**: progress into notes (`--append-notes`); questions or review points as comments
   (`--comment`); check each criterion as it is proven (`--check-ac N`).
5. **Wrap-up**: write the **final summary** (`--final-summary`). That is the PR description: outcome first,
   then what changed, verification tiers run, manual smoke owed, risks and follow-ups. Notes are the working
   log, not the PR text.
6. **Done**: status `Done` only when the Definition of Done holds. Leave it on the board; archiving happens
   at the tidy.

Creation carries title, description (the *why*), acceptance criteria, milestone, `--type`, a tier label, an
ordinal and dependencies, never a plan. Scope growth: a blocker becomes a criterion or a dependency; anything
else becomes a **draft** (next section). You triage drafts yourself (below); the user is not asked.

## The roadmap: tier, order, and work found mid-task

`docs/roadmap.md` is the living plan and owns the protocol (› *How the plan changes*). The backlog side:

- **Tier label, exactly one per open task:** `must-v1`, `should-v1` or `post-v1`, set when the task is placed
  in the plan. **No tier label means unplaced.** `must-v1` only if the task traces to a Must criterion of the
  v1 definition; changing a criterion is a `backlog decision create`.
- **Decisions:** product and plan decisions are `backlog decision create` records; architecture records go
  in `docs/decisions/`. A decision never changes silently: a new record amends or supersedes an old one.
- **The ordinal is the order.** Set it explicitly in the task's phase band (the roadmap's table), in steps of
  100; to slot a task in between, halve the gap. The CLI default is the highest ordinal + 1000, which can
  land inside a band. Next task: `backlog task list --ready -m <milestone> --plain`.
- **Work found mid-task is a draft, not a fix**, created with **no milestone** (that is what marks it as
  inbox): `backlog draft create "<title>" -d "Found while: TASK-xxx. <evidence>"`. A draft is a proposal, so
  it needs no approval. This replaces the upstream guide's "stop and ask" for work that is neither a blocker
  nor a release threat (those two: `Radberi-PlanExecute` › *Work found mid-task*).
- **Triage** (end of each task, and each phase gate). **A draft becomes 1.0 work only if** a 1.0 user would meet the
  defect, a Must task needs it, or the owner asked for it. Every other one worth keeping goes to `Ideas` as `post-v1`;
  the rest are archived (`backlog draft archive DRAFT-n`), saying why. To promote: `backlog draft promote DRAFT-n` (it
  gets a new TASK ID), then `backlog task edit TASK-m -m <milestone> --type <type> --priority <p> --add-label <tier>
  --ordinal <n> --dep …`. **Make the call yourself**, with the reason in a task note, and list each in your report.
- **Pausing:** the task stays In Progress with
  `--comment "Paused for TASK-y at <step>; resume from <point>"`.
- Everything at a glance: `pwsh tools/roadmap-status.ps1`.
- In PowerShell, quote `'@claude'`: a bare `@claude` is splatting, and `-a` swallows the next flag.

## Details that aren't obvious

- **`--check-ac`, `--uncheck-ac`, `--remove-ac`, `--check-dod`: one index per flag**, repeated
  (`--check-ac 1 --check-ac 2`). `--check-ac 1,2` ticks only the first and reports success.
- **`--acceptance-criteria` replaces the whole list** (checks are kept where the text matches); `--ac` adds.
- **`--plan`, `--notes` and `--final-summary` replace; the `--append-*` forms append.**
- **Backticks and `$` in text:** in Bash use single quotes, or the shell substitutes them before Backlog
  sees the text. In PowerShell the backtick is the escape character: use single quotes there too. For long
  multi-line text, write it to a file and pass `"$(cat file)"` (Bash) or `(Get-Content -Raw file)` (PowerShell).
- Newlines: Bash `$'a\nb'`; PowerShell `"a`nb"`. A `"\n"` in plain double quotes stays a literal backslash-n.
- **Read the echo.** Add `--plain` to an edit and the CLI prints the task; if your change isn't in it, it wasn't written.
- **Keep titles to about 100 characters; put the detail in the ACs.** The title becomes the file name, and the
  CLI reads other branches with `git show <sha>:./backlog/tasks/<file>`, which fails on Windows ("Filename too
  long") once the working folder, the SHA and that path pass 260 characters: about 140 title characters here.
- **`auto_commit` is off here**: Backlog writes are ordinary working-tree changes. Commit `backlog/` with
  the work it describes, never in a separate drive-by commit on an unrelated branch.

## Lifecycle: Done, archive, restore, delete

`task complete` **no longer exists** (removed in 1.54), and there is no `completed/` folder.

- **Archive** (`backlog task archive <id>`) takes a task in *any* status off the board into
  `backlog/archive/tasks/`, keeping its ID, record and links: finished work at the tidy, and cancelled,
  duplicate or invalid work at any time. A dependency on an archived task counts as satisfied only if that
  task was Done.
- **Archived tasks are read-only.** Write the notes, final summary and closing comment *before* archiving;
  `backlog task restore <id>` to change one.
- **Delete** (archive first, then `backlog task delete <id>`) erases the record and releases the ID. Only for
  work that should leave no trace, and it asks no confirmation.
- `backlog cleanup` is interactive-only; archive task by task instead.

## Milestones: every task has one

Found work that fails the 1.0 filter (*Triage*, above) goes to `Ideas`, whatever its type. Otherwise pick on
creation, in this order:

1. **A current thread of work**: the milestone the task belongs to (the `RV1-*` route-to-v1 milestones,
   `Post-V1 — *`). Review follow-ups start as drafts; when promoted they go into the milestone under review.
2. **A new thread milestone**, if the task starts one. It needs a **description saying what closes it**
   (goal, trigger, link to the plan) and **more than one task**. There is no command to edit a milestone
   description, so get it right at creation (`backlog milestone add "<name>" -d "…"`).
3. **A rolling milestone** otherwise. These are drained, never archived:

| Milestone | Holds | Typical `--type` |
|---|---|---|
| `Bug Fixes` | Defects found outside any current thread | `bug` |
| `Mop-up` | Chores, cleanup, docs, rules upkeep, tech debt, review suggestions | `chore`, `docs`, `task`, `spike` |
| `Ideas` | Future features, and found work that is not 1.0 work | `feature`, `enhancement` |

`High` priority in a rolling milestone means "before the next feature is planned"; still `High` after two
planning boundaries means mis-rated or it deserves its own thread milestone.

## Bugs: the V1-31 bar

A task that describes incorrect shipped behaviour is a bug, in any milestone: give it `--type bug`, a
priority and one tier label, and add the label `data-loss` if it can lose user data. The saved query is
`backlog task list --type bug --exclude-status Done --plain`; it is complete only while every bug is typed,
so `pwsh tools/roadmap-status.ps1` flags a `bug` label without the type, a missing tier or priority, and
lists the High or `data-loss` bugs, which must be 0 at the RC (V1-31, TASK-149). Removing code that cannot
affect a 1.0 user (decision-001: no installed base) is a chore, not a bug.

## The tidy at each planning boundary

1. **Close what is finished.** `In Progress` tasks with every criterion checked and the work merged: write
   the final summary, set `Done`, then archive each Done task. Commit `backlog/` once for the batch.
2. **Archive thread milestones at 100%** (`backlog milestone list --plain`, then `backlog milestone archive
   <id>`). Never the rolling ones: drained, they show as Completed and stay.
3. **Review every open task against the code, not the task text**: still true, superseded (archive with a
   comment naming what replaced it), or partly delivered (check what is done, retitle to what remains).
   Record the verdict as a comment.
4. **Re-home** everything still open into a thread or rolling milestone. Nothing stays without a milestone.

## Definition of Done

The project defaults live in `backlog/config.yml` (`definition_of_done`) and are added to every new task as
checkable items, so they are checked with `--check-dod` like acceptance criteria. A task is Done only when
every acceptance criterion and every DoD item is checked, the final summary is written, and the status is
set. Never set Done with anything outstanding. A manual Revit leg is a smoke-window leg: it is checked when
its steps are in the next window's checklist, so dependants are not held up by the owner's Revit time; the
window runs it, and a failure comes back as a draft (decision-018).

History: `HISTORY.md` in this skill's directory (read on demand).
