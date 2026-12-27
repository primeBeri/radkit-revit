# History: Radberi-BacklogMd

Read on demand: before reversing a rule, or when a rule's reason is unclear. See
`.claude/history/README.md` for the format.

## Backlog.md 2.1.0 · migrated, pinned, and the skill cut to what the tool does not say
- **Date / task:** 2026-12-27 · TASK-409 (owner request)
- **Rule now:** the whole of SKILL.md; the pin is in `AGENTS.md` › *Task Management*, and `tools/roadmap-status.ps1` refuses any JSON schema but 3.
- **Why:** 1.57.4 ticked only the first of a comma list and reported success, and let a task be set Done with items open (38 of 377 Done tasks have some, archived ones included). 2.1.0 fixes the first and refuses the second.
- **What the migration did:** 113 Done tasks moved byte-identical from `archive/tasks/` to `completed/`, six documents' `tags` became `labels`, `config.yml` gained the data version, and `AGENTS.md` took the tool's shorter block. All 314 tasks, the draft and 35 decisions read the same before and after, apart from fields the tool added, dropped or redefined (`isReady` is now false for a task already started).
- **Traps in 2.1.0, each tried on a copy:** `-a` on an assigned task refuses the whole edit; plain lists stop at 50 rows; `milestone list` hides finished milestones without `--show-completed`; `backlog instructions <guide>` became `backlog agent-instructions <guide>`; its guides ask for approvals this project does not; a new decision or document file carries no number in its name (the ID is in the front matter), so find it with `backlog decision view decision-NNN` or `backlog doc view doc-NNN`.
- **Order of the tidy:** a milestone's count ignores archived tasks, so archiving the tasks first left RV1-H at 0/0 and never "finished". Milestones now go first.
- **Dropped from the skill:** what the tool's guides or its own refusals now cover (restore, delete, newlines, `--acceptance-criteria`, the Definition of Done paragraph), and the bug-bar query, which `rc-checklist.md` and the status script hold.
- **Rejected:** staying on 1.57.4 (it keeps both faults, and any fresh install brings 2.x); an unpinned install (seven 2.x releases came out in eight days).
- **Superseded entries:** the stopgap `backlog_data_version` key in the entry below; the key is now the tool's own. *Lifecycle* (no `completed/` folder) and *CLI truncation* below, for 2.x. Section names used below: *The roadmap*, *Triage* and *Details that aren't obvious* are now *Placing and triaging*; *Definition of Done* is *Project workflow*, step 5.

## Draft filter, no plan approval, and holding off Backlog.md 2.x
- **Date / task:** 2026-12-27 · TASK-408 (decision-035)
- **Rule now:** SKILL.md › *Project workflow* and *Triage*. A draft becomes 1.0 work only if a 1.0 user would meet the defect, a Must task needs it, or the owner asked for it. Promotion sets a type and a priority.
- **Why:** more than half of the tasks finished since 2026-12-07 began as found work. The promote command left out `--type`, so TASK-397, TASK-398 and TASK-401 were missing from the bug-bar query.
- **Evidence (2.1.0, on a copy):** the first command that opens the project moves the archived tasks to `completed/` and rewrites `config.yml`, `AGENTS.md` and several docs, 122 paths in all. With `backlog_data_version: "v2.0.2"` in `config.yml` it changes nothing, and 1.57.4 ignores the key.

## Titles of about 100 characters
- **Date / task:** 2026-12-07 · the P0 gate review (after P0b)
- **Rule now:** SKILL.md › *Details that aren't obvious* (keep titles to about 100 characters).
- **Why:** P0b batch 2 gave TASK-035 and TASK-131 titles of 149 characters. Once they were on `master`, `backlog doctor` from any other branch failed to read them: git checks the `git show` argument as a path under the working folder, and 43 (the folder) + 1 + 43 (`<sha>:./`) + 177 (the path) = 264 is over Windows' limit, which is not lifted on the dev machine. Measured: 264 fails and 255 passes. A worktree's folder is about 6 characters longer, so the archived TASK-144 (255) would have failed there too.
- **Fixed:** the three titles were shortened, keeping the detail, which was already in their ACs. The longest read is now 250. 29 open tasks still have titles over 100 characters; they are under the limit, so they were left alone.
- **Not a test:** the limit depends on the working folder's path, so a fixed check would be wrong in a worktree. The status command could warn; not built.

## Decisions, rolling milestones, manual legs, and a one-off milestone edit
- **Date / task:** 2026-12-07 · the P0b backlog rewrite (owner's answers "as recommended", decision-017…020)
- **Rule now:** SKILL.md › *The roadmap* (decisions: `backlog decision create` for product and plan, `docs/decisions/` for architecture; halve the ordinal gap to slot a task in), *The tidy* (rolling milestones are never archived), and *Definition of Done* (a manual Revit leg is a smoke-window leg, decision-018).
- **Why:** the rolling milestone Mop-up (m-20) showed as Completed once drained, and the tidy's "archive at 100 %" rule would have archived it. The manual-leg rule kept dependants waiting for the owner's Revit time, adding 2-3 units to the r1 critical path.
- **One-off exception:** P0b batch 1 edited the descriptions of m-3, m-4, m-5, m-6, m-13 and m-18 directly in their milestone files (`-ApplyDescriptions`; RV1-I, m-22, was created through the CLI), because the CLI cannot edit a milestone description and recreating the milestones would change their IDs. The owner approved it as a one-off; it is not a precedent.

## The roadmap: tier labels, phase-band ordinals, the draft inbox
- **Date / task:** 2026-12-06 · TASK-144 (after the 2026-12 v1 audit; `docs/roadmap.md`)
- **Rule now:** SKILL.md › *The roadmap*. There is one tier label per open task, and none means unplaced. The ordinal is set explicitly in a phase band. Work found mid-task becomes a draft with no milestone; a draft is a proposal, and promotion at triage is the approval.
- **Why:** the project had no single execution order (ordinals ran in creation order, 4000-137000), and found work was either chased at once or forgotten. Drafts give a third state, captured but not committed, so the old "don't create follow-ups without approval" rule no longer forces a choice between interrupting the user and losing the item.
- **Measured:** the CLI's default ordinal is the highest existing ordinal + 1000. A probe on 2026-12-06 got 138000 after 137000 and was then archived and deleted. Once every open task sits in a band, a default can land inside one, so the ordinal cannot mark placement and the tier label does.
- **Gotcha recorded:** in PowerShell, `-a @claude` splats an undefined variable, and `-a` then took `--plan` as the assignee (2026-12-06, TASK-144). Quote it: `'@claude'`.
- **Rejected:** phase labels (p1, p2 and so on) in place of ordinal bands. They would duplicate the ordinal and need relabelling at every re-plan.

## Adopted from SpaceHub-Plan · RAD·kit port, CLI-first
- **Date / task:** 2026-11-08 · workflow adoption (replaces gsd)
- **Rule now:** this skill, ported from SpaceHub-Plan's copy of 2026-10-25.
- **Why CLI, not MCP:** Backlog.md 1.55 made CLI instructions the default and stopped writing MCP guidance into `CLAUDE.md`. The `backlog` MCP server was disabled for this repo the same day (`/mcp disable backlog`) and `CLAUDE.md`'s Backlog block replaced with the 1.55.3 CLI block (version-stamped markers, so `backlog init` can update it in place).
- **Changed in the port:** every MCP call replaced with its CLI flag (all checked against `backlog task edit --help` on 1.55.3); PowerShell quoting added (the backtick is PowerShell's escape character); `auto_commit` is **off** in this repo, so SpaceHub-Plan's autoCommit batch-toggle recipe was dropped in favour of "commit `backlog/` with the work"; no spec-review step at the tidy (RAD·kit has no approved-spec lock); thread milestones named for RAD·kit's `RV1-*` / `Post-V1` set.
- **Open at adoption:** `M-Docs — Documentation & Rules Maintenance` (16 tasks) predates the rolling milestones and overlaps `Mop-up`; re-home its open tasks at the first tidy.
- **Rejected:** keeping MCP as the preferred route — the SpaceHub-Plan reason (no shell quoting) is real, but one CLI path is simpler than two, and the file-based recipe above handles long text.
- **Superseded entries:** —

## Inherited from SpaceHub-Plan (2026-10-25)

### Lifecycle · `task complete` replaced by archive
- **Date / task:** 2026-10-25 · Backlog.md 1.54.0 breaking changes
- **Rule now:** SKILL.md › Lifecycle. Done, then archive at the tidy; archive also for cancelled work; archived tasks are read-only; delete only after archive.
- **Why:** 1.54.0 removed `task complete` / MCP `task_complete` (the CLI now prints "was removed. Use backlog task archive"), moved cleanup output from `completed/` to `archive/tasks/`, and changed archive to keep IDs and links.
- **Evidence:** `gh release view v1.54.0 -R MrLesk/Backlog.md`; RAD·kit's 72 archived tasks are already in `backlog/archive/tasks/` and `backlog/completed/` is empty, so no migration was needed here.

### CLI truncation warning · removed
- **Date / task:** 2026-10-25
- **Rule now:** "Read the echo" only.
- **Why:** not reproducible on 1.55.3. An 8.7 KB multi-line `--notes` / `--final-summary` via `$(cat file)`, and a 2 KB `--desc` via a nested heredoc containing a `## ` line, both saved in full. Sections are now wrapped in BEGIN/END markers, and 1.54.0 made ambiguous legacy-section replacements fail instead of cutting text, which is the likely original cause (SpaceHub TASK-246 measured silent truncation on an older version).

### Milestones: every task has one — why
An unassigned task is a forgotten task. SpaceHub's 2026-09-19 tidy found twelve tasks from February with no milestone, none looked at since, and two milestones that had each held one placeholder task for seven months. Both are the same failure: a task with no home, or a home with nothing in it.

### Definition of Done · moved into config
- **Rule now:** `definition_of_done` in `backlog/config.yml`; every new task gets the items as `--check-dod` checkboxes.
- **Why:** the project-level DoD defaults make the list part of each task instead of prose an agent has to remember. `config set definitionOfDone` is refused by the CLI, which says to edit the file.
