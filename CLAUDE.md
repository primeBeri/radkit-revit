@AGENTS.md

# CLAUDE.md — Claude Code specifics; everything tool-neutral lives in `AGENTS.md` (imported above), not here.

## Rules & Skills

`.claude/rules/*.md` are path-scoped via `paths:` frontmatter and load automatically with matching files.
The reasoning behind them lives in `.claude/history/` (not auto-loaded; see its `README.md`).

Skills in `.claude/skills/` load on demand; each description states when to invoke it. Workflow chain:
`Radberi-PlanWrite` (plan) → `Radberi-PlanExecute` (implement, verify, review) →
`Radberi-FinishingDevelopmentBranch` (merge/PR). Supporting: `Radberi-TDD`, `Radberi-CodeSimplification`,
`Radberi-BacklogMd`, `huml-dotnet`. End-of-plan review runs via the `Radberi-ProductionReadiness` agent.
These are adapted from SpaceHub-Plan; keep shared improvements in step with it where sensible.

### Recording Learnings

When you discover a durable project gotcha, record it in the repo so future and worktree sessions see it,
but only after this admission test. **"Nothing to record" is the expected outcome for most plans.** In order:

1. **Would a capable agent reading the code get this wrong?** If not, record nothing.
2. **Can a test or analyser enforce it?** Then write the test and put the explanation in its failure message.
   The rule gets at most one line naming the test, and only if the agent would otherwise *design* the wrong
   thing before the test could catch it.
3. **Otherwise, write the rule in the imperative, with a reason of one sentence at most** — the failure
   signature, the cause, the fix. The story goes in `.claude/history/`: the task, what was measured, what
   was tried and rejected.
4. **Replace, don't annotate.** If an entry was wrong, rewrite it and log the correction in history.
5. **Stay within budget:** about 150 lines / 8 KB per rule file, about 250 lines per skill, `AGENTS.md` and
   `CLAUDE.md` together under 200 lines. Over budget means condense (or split by `paths:`) before you add.
6. **Sweep.** `grep` the other rules, skills, the agent, `docs/conventions/` and both instruction files for
   the old statement and update every copy.
7. **Put it where it will load.** Use the narrowest `paths:` glob that matches the files where the mistake
   would be made. `AGENTS.md` and `CLAUDE.md` are only for things that apply in every session.

Point-in-time observations belong in session memory, not the repo.
