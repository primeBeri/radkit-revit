# History: Radberi-PlanWrite

Read on demand. See `.claude/history/README.md`.

## Plans start without approval
- **Date / task:** 2026-12-27 · TASK-408 (decision-035)
- **Rule now:** SKILL.md › *Handoff*. Put the plan on the task and start; ask only for what `AGENTS.md` › *Who Decides* lists. Place an unplaced task yourself.
- **Why:** the "Reply 'Approved'" step was skipped in practice, and stopped unattended runs when it was not. See `.claude/history/claude-md.md` › *Who Decides*.
- **Replaced:** the Plan Mode suggestion, "placed with the user", "Ask clarifying questions", and the `Blocker` label, which no task carries.

## Unplaced tasks are placed before planning; backlog decisions are an input
- **Date / task:** 2026-12-06 · TASK-144
- **Rule now:** SKILL.md › *Input Sources*. Read the tier label and ordinal; place an unplaced task with the user before planning it. Read the backlog decisions alongside `docs/decisions/`.
- **Why:** planning is where an agent commits to the next piece of work, so it is the last cheap point to notice that the task is not in the plan (`docs/roadmap.md`). The P0a decisions (decision-001…016) live in `backlog/decisions/`, which the skill previously did not name.

## Adopted from SpaceHub-Plan · RAD·kit port
- **Date / task:** 2026-11-08 · workflow adoption (replaces the earlier gsd spec-driven workflow, archived in `.archive/.planning/`)
- **Rule now:** this skill, ported from SpaceHub-Plan's copy of 2026-10-25 (the newest of the SpaceHub-Plan / SpaceHubNG copies).
- **Why:** one planning workflow across the user's repos; gsd is no longer used.
- **Changed in the port:** input sources point at RAD·kit's design spec, `docs/decisions/` and `docs/conventions/` instead of SpaceHub-Plan's approved-spec lock; tasks name their test tier (headless vs in-Revit vs manual smoke); Complex-tier examples are SDK contract, ALC, updater and per-year build changes; the example plan is RAD·kit-shaped and marked illustrative.
- **Rejected:** a user-level shared copy in `~/.claude/skills/` — the per-repo copies carry project-specific verification and examples, which is where the value is. Keep shared improvements in step with SpaceHub-Plan by hand.
- **Superseded entries:** —

## Plans summarised the rules in each task (replaced 2026-09, SpaceHub TASK-379)

Inherited from SpaceHub. Audit §6 (points 4-6): plans restated rules that load automatically anyway,
every plan ended in a two-pass Opus review whatever its size, and Finishing forbade a recommendation.
The replaced wording:

> Review `CLAUDE.md` and relevant `.claude/rules/` and `.claude/skills/rules-*` for architecture and code standards relevant to each task. Summarise these in each Task (per the [Task Format](#task-format) guidance) and link to the full rules.
>
> 3. **Production Readiness & Simplification task** — invoke `Radberi-ProductionReadiness` agent (two passes: production readiness review, then code simplification with user approval)
