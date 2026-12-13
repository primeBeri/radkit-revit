# `.claude/history/` — why the rules say what they say

The rule files in `.claude/rules/`, the skills and `CLAUDE.md` hold **rules**: imperative sentences, each
with at most a one-sentence reason. The story behind them lives here: the task that found the problem,
what was measured, what was tried and rejected, and corrections to earlier versions of a rule.

## Not auto-loaded, on purpose

Nothing in this directory loads into an agent's context by itself. That is the point: the narrative
used to sit inside the rule files and cost tens of thousands of tokens on every edit, and its
descriptions of past behaviour read like current instructions.

- **Never put a history file under `.claude/rules/`.** Every `.md` file there is discovered
  recursively, and one without `paths:` frontmatter loads in **every** session: the opposite of what
  a history file is for.
- **Never link a history file with `@path` import syntax.** In `CLAUDE.md` an `@` import is expanded
  into context at launch. Refer to history with a plain path in backticks.
- A skill's own history sits beside it as `.claude/skills/<skill>/HISTORY.md`. Files in a skill's
  directory load only when read, so co-locating is safe there.

## When to read a history file

- **Before reversing or weakening a rule.** The rejected alternatives are usually here, with the
  reason they were rejected.
- **When a rule's reason is unclear**, or it looks wrong for the code in front of you.
- When a task, test or remark cites a rule by an old section name or a task ID.

Backlog tasks (`backlog/`) and decision records (`docs/decisions/`) remain the primary record. A history
file is an index into them plus whatever reasoning they don't already hold.

## Layout

| File | History of |
|---|---|
| `rules/<name>.md` | `.claude/rules/<name>.md` (and any file split out of it) |
| `claude-md.md` | `CLAUDE.md` |
| `agents/<name>.md` | `.claude/agents/<name>.md` |
| `.claude/skills/<skill>/HISTORY.md` | that skill |

## Entry format

Entries use the short format:

```markdown
## <Topic> · <one-line rule change>
- **Date / task:** 2026-09 · TASK-nnn (also TASK-nnn)
- **Rule now:** <the rule as it now reads, or where it lives>
- **Why:** <what goes wrong without it>
- **Evidence:** <tests that pin it; what was measured, and on which version>
- **Rejected:** <alternatives, and why>
- **Superseded entries:** <earlier entries this corrects, or —>
```

When a rule is corrected, **rewrite the rule** and add the correction here; don't annotate the rule
with what it used to say. The admission test for adding anything at all is in `CLAUDE.md` ›
*Recording Learnings*.
