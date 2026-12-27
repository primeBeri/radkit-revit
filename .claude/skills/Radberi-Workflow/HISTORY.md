# History: Radberi-Workflow

Read on demand: before reversing a rule, or when a rule's reason is unclear. See `.claude/history/README.md` for the
format. The entries of the three skills this one replaced follow the first, unchanged. In them, "SKILL.md" means the
old skill.

## One workflow skill in place of three
- **Date / task:** 2026-12-27 · TASK-410 (owner request, after the harness review)
- **Rule now:** the whole of SKILL.md. It replaces Radberi-PlanWrite, Radberi-PlanExecute and Radberi-FinishingDevelopmentBranch, with `skill-lookup.md` and `spec-reviewer-prompt.md`.
- **Why:** one task loaded all three in turn, and each repeated rules from the others and from `AGENTS.md`. TASK-408 had to correct approvals, retries and merging that had come to disagree between them.
- **Review by surface, not by tier.** Trivial, Standard and Complex decided who checked a step. The planner chose the label, "multiple files" was enough for Complex, and plans of three tasks or fewer skipped the early check. The trigger is now what the step touches. The Direction Check (a second reviewer on Sonnet, with its own prompt) is gone, but its early look is kept as a rule: `Radberi-ProductionReadiness` reviews each high-risk step before the next one builds on it. That early look found the cross-volume backup move and the undo that could delete a restored version in TASK-162, two bugs in TASK-186, and a lost weak reference in TASK-159.
- **Traded away:** a plan with a Complex task (several files, or an architectural decision) or with more than three steps now gets a self-review where it had the agent, if it meets none of the new triggers. A Complex task off the high-risk list no longer gets an early check.
- **Dropped:** the plan template and its example (48 of 240 plans since 2026-12-07 filled it in; the median plan was about 140 words); the mandatory learning-capture task (now *Finish*, step 4, which points at `CLAUDE.md`); the YAGNI note after research, the harness task list, progress reports and what to say when feedback is right or wrong (ordinary behaviour); re-reading the skill after compaction (an invoked skill is re-attached, up to 5,000 tokens); the skill table by task type (each skill's description says when to use it).
- **Moved:** the pause and resume comments to `Radberi-BacklogMd`; the smoke steps to `revit-manual-test-checklist`; what to run before a push and after review fixes to `AGENTS.md`, which already had them.
- **Tried:** two agents, given only the new instructions, worked through 12 sample situations and chose the intended action in each. Where they had to guess became text: which step the reviewer is given, how the next ready task is chosen, that the manifest schema is part of the SDK surface, and what closes a task after the merge.
- **Squash only a branch that contains the base:** a squash in PR #155 silently undid #152 and #154 (numbers from the private repository, before the public seed).
- **Corrected on the way:** the clean-up steps assumed Git can see that a branch is merged. Pull requests are squashed here, so it cannot, and an unattended run would have stopped there.
- **Rejected:** a short skill that only points at the three old ones (a fourth thing to load); relying on the reviewer's judgement for the early look (a named list of surfaces is checkable).
- **Also removed:** the third-party `improve` skill (`shadcn/improve`, two copies and a lock file, already in the public seed b82508a). It wrote the June 2026 plans in `plans/`, which `docs/roadmap.md` has since replaced, and no task record uses it. To bring it back, reinstall it from its source.
- **Superseded entries:** the rules below on complexity tiers, Direction Checks and required plan tasks.

## From Radberi-PlanWrite

### Plans start without approval
- **Date / task:** 2026-12-27 · TASK-408 (decision-035)
- **Rule now:** SKILL.md › *Handoff*. Put the plan on the task and start; ask only for what `AGENTS.md` › *Who Decides* lists. Place an unplaced task yourself.
- **Why:** the "Reply 'Approved'" step was skipped in practice, and stopped unattended runs when it was not. See `.claude/history/claude-md.md` › *Who Decides*.
- **Replaced:** the Plan Mode suggestion, "placed with the user", "Ask clarifying questions", and the `Blocker` label, which no task carries.

### Unplaced tasks are placed before planning; backlog decisions are an input
- **Date / task:** 2026-12-06 · TASK-144
- **Rule now:** SKILL.md › *Input Sources*. Read the tier label and ordinal; place an unplaced task with the user before planning it. Read the backlog decisions alongside `docs/decisions/`.
- **Why:** planning is where an agent commits to the next piece of work, so it is the last cheap point to notice that the task is not in the plan (`docs/roadmap.md`). The P0a decisions (decision-001…016) live in `backlog/decisions/`, which the skill previously did not name.

### Adopted from SpaceHub-Plan · RAD·kit port
- **Date / task:** 2026-11-08 · workflow adoption (replaces the earlier gsd spec-driven workflow, archived in `.archive/.planning/`)
- **Rule now:** this skill, ported from SpaceHub-Plan's copy of 2026-10-25 (the newest of the SpaceHub-Plan / SpaceHubNG copies).
- **Why:** one planning workflow across the user's repos; gsd is no longer used.
- **Changed in the port:** input sources point at RAD·kit's design spec, `docs/decisions/` and `docs/conventions/` instead of SpaceHub-Plan's approved-spec lock; tasks name their test tier (headless vs in-Revit vs manual smoke); Complex-tier examples are SDK contract, ALC, updater and per-year build changes; the example plan is RAD·kit-shaped and marked illustrative.
- **Rejected:** a user-level shared copy in `~/.claude/skills/` — the per-repo copies carry project-specific verification and examples, which is where the value is. Keep shared improvements in step with SpaceHub-Plan by hand.
- **Superseded entries:** —

### Plans summarised the rules in each task (replaced 2026-09, SpaceHub TASK-379)

Inherited from SpaceHub. Audit §6 (points 4-6): plans restated rules that load automatically anyway,
every plan ended in a two-pass Opus review whatever its size, and Finishing forbade a recommendation.
The replaced wording:

> Review `CLAUDE.md` and relevant `.claude/rules/` and `.claude/skills/rules-*` for architecture and code standards relevant to each task. Summarise these in each Task (per the [Task Format](#task-format) guidance) and link to the full rules.
>
> 3. **Production Readiness & Simplification task** — invoke `Radberi-ProductionReadiness` agent (two passes: production readiness review, then code simplification with user approval)

## From Radberi-PlanExecute

### One review pass, one retry limit, and a default for unattended runs
- **Date / task:** 2026-12-27 · TASK-408 (decision-035)
- **Rule now:** SKILL.md › *End-of-Plan Review* and *Failure Handling*. One read-only review; three failed fixes in a row, then stop and ask; unattended, pause the task and take the next ready one. Diffs are against `origin/master...HEAD`.
- **Why:** "retry once, then escalate" contradicted the three in `AGENTS.md`. The second review pass asked the user to confirm tidy-ups. `git diff master` compares with a local branch that may be stale.

### Manual Revit smoke no longer holds a task open
- **Date / task:** 2026-12-07 · decision-018 (P0b, roadmap r1)
- **Rule now:** SKILL.md › verification tiers, *Manual Revit smoke*. List the steps for the user and add them to the next smoke window's checklist. The Revit behaviour is reported as unverified, but the task can close on merged code with headless tests.
- **Why:** Backlog unblocks a dependant only when its dependency is Done. Holding each task open for its manual leg made the critical path wait on the owner's batched smoke windows, adding 2-3 units at r1.
- **Replaced:** "mark the work unverified until they report back", which kept the task open.

### Work found mid-task · the three-way rule (drift control)
- **Date / task:** 2026-12-06 · TASK-144 (after the 2026-12 v1 audit)
- **Rule now:** SKILL.md › *Work Found Mid-Task*. A blocker is in scope; a release threat goes to the user at once; anything else becomes a draft and work returns to the task. A paused task keeps an In Progress "Paused for…" comment, with at most two In Progress tasks per stream.
- **Why:** RAD·kit had no roadmap, and work drifted into bugs and ideas found mid-task, after which it was hard to tell where to rejoin the plan (the owner's words at the audit). Agents are the main source: a found bug invites a fix. Plan 007 showed that a rule kept only in a document decays; its one-off check regressed through backlog notes.
- **Replaced:** "Out-of-scope issues raised by reviewers are flagged to the user, for the backlog or an immediate fix". That gave no default, so the fix usually won.
- **Rejected:** a hard ban on any unplanned work. Blockers and release threats are legitimate, and a ban would only hide them.

### Adopted from SpaceHub-Plan · RAD·kit port
- **Date / task:** 2026-11-08 · workflow adoption (replaces gsd)
- **Rule now:** this skill and `spec-reviewer-prompt.md`, ported from SpaceHub-Plan's copies of 2026-10-25.
- **Changed in the port:** base branch `master` (not `main`); verification tiers are RAD·kit's (both-year build + headless suite + format as standard; in-Revit integration, bundle check and manual Revit smoke as extras); manual smoke is something the agent lists for the user, never claims; reviewer findings are checked against .NET 8 / Revit API / ALC realities and `docs/decisions/`; the Direction Check's "implications" line names path containment, signatures, the load wall, ALC unloadability and SDK compatibility instead of tenant isolation.
- **Superseded entries:** —

### Every plan ended in a two-pass review (replaced 2026-09, SpaceHub TASK-379)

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

## From Radberi-FinishingDevelopmentBranch

### Push, open the PR, merge on green · the five-option menu removed
- **Date / task:** 2026-12-27 · TASK-408 (decision-035)
- **Rule now:** SKILL.md › *3. Integrate*. The agent merges its own green, reviewed PR; the owner merges what `AGENTS.md` › *Who Decides* reserves.
- **Why:** work reaches master through pull requests anyway, and the menu held up a finished branch until someone chose.

### Triage and scope check before the options
- **Date / task:** 2026-12-06 · TASK-144
- **Rule now:** SKILL.md › *2. Triage and scope check*. Triage the drafts the task produced, compare the changed files with the plan, and flag a phase gate that falls due. The PR body lists the drafts.
- **Why:** the end of a task is the one moment when found work is both fresh and no longer competing with the task for attention. Triage here stops drafts piling up unread, and the file check catches a side fix that slipped onto the branch (`docs/roadmap.md` › *How the plan changes*).

### Adopted from SpaceHub-Plan · RAD·kit port
- **Date / task:** 2026-11-08 · workflow adoption (replaces gsd)
- **Changed in the port:** base branch `master`; stacked-PR handling (RAD·kit routinely stacks PRs, e.g. TASK-084's PR #11 on #9); the PR body reuses the Backlog final summary and names any manual Revit smoke still owed.
- **Superseded entries:** —

### Options presented without a recommendation (replaced 2026-09, SpaceHub TASK-379)

Inherited from SpaceHub. Audit §6 (points 4-6): plans restated rules that load automatically anyway,
every plan ended in a two-pass Opus review whatever its size, and Finishing forbade a recommendation.
The replaced wording:

> Present exactly these 5 options, with no extra explanation:

- **2026-12-09 (found while finishing TASK-164's stacked PRs):** PR #84 was stacked on #83. Merging #83 with branch deletion closed #84; GitHub did not retarget it, and refused both a retarget and a reopen. It was replaced by #87, rebased onto master. Added: retarget the stacked PR before merging its base.
