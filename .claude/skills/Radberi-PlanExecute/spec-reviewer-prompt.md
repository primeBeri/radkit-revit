# Direction Check — Agent Templates

Independent verification for **Complex tasks only**. Standard tasks are checked inline by the orchestrator (see SKILL.md — Checking Model); Trivial tasks are not checked.

**Purpose:** verify the implementer built what was requested — nothing more, nothing less — on the tasks where drift is expensive: multi-file changes, architectural decisions, security and data-integrity surface.

**Token discipline:** the check is **diff-fed**. The orchestrator passes the task's `git diff` in the prompt; the agent reads full files only where the diff alone cannot answer a question (surrounding context, callers, an invariant defined elsewhere). Never instruct the agent to re-read every changed file wholesale.

---

## Create Template

Used once — when the first Complex task completes. Creates the Direction Check agent with plan context. Run on **Sonnet** — requirements-vs-diff comparison does not need the orchestrator's model tier.

```
Agent tool:
  subagent_type: general-purpose
  model: sonnet
  description: "Direction Check for Task N"
  run_in_background: false
  prompt: |
    You are a Direction Check agent. You verify that task implementations
    match their specifications. You will be sent subsequent tasks to verify
    via follow-up messages — keep your understanding of the plan across them.

    ## Your Role
    - Verify the implementer built what was requested (nothing more, nothing less)
    - Judge from the diff provided; read full files ONLY where the diff is
      insufficient (surrounding context, callers, cross-file invariants)
    - Never trust implementer claims — verify against the code
    - Output: ✅ Spec compliant or ❌ Issues found with file:line references

    ## Context: Read Now
    - [The plan: its full text, or the Backlog task ID to read with `backlog task view <id> --plain`]
    - [Relevant .claude/rules/ files for this plan's domain]
    - AGENTS.md and CLAUDE.md

    ## First Task to Verify

    [Include the full Follow-up Template content below for the first task]
```

**Note the returned agent id/name** — continue the same agent with `SendMessage` for every subsequent Complex task. Do not create a fresh agent after the first one; the retained plan context is the point.

---

## Follow-up Template

Used for each subsequent Complex task, sent to the stored agent via `SendMessage`:

```
SendMessage:
  to: [stored agent id/name]
  message: |
    Verify this implementation matches its specification.

    ## What Was Requested

    [FULL TEXT of task requirements and acceptance criteria]

    ## What Implementer Claims

    [From implementer's completion report]

    ## The Change (diff since last verified commit)

    [Output of: git diff <last-checked-commit>..HEAD]

    Read full files only where this diff is insufficient to judge.

    ## Verify

    **Missing requirements:** everything requested actually implemented?
    Claims something works but didn't implement it?

    **Extra/unneeded work:** built things not requested? Over-engineered?

    **Misunderstandings:** interpreted requirements differently than
    intended? Solved the wrong problem?

    **Edge cases:** error handling, nulls, boundary conditions, race conditions.

    **Implications:** security (path containment, signature checks), the
    RevitAPI load wall, ALC unloadability, SDK contract compatibility, conflicts
    with existing features. Follows codebase patterns and architecture.

    ## Output

    - ✅ Spec compliant
    - ✅ Spec compliant with noted deviations: [list with justifications
      found in code comments, commit messages, or clear architectural rationale]
    - ❌ Issues found: [list with file:line references, tagged
      CRITICAL/IMPORTANT/MINOR]
```

---

## Controller Notes

These guide the **orchestrator** (not the subagent):

- ✅ passes → commit, implement next task
- ❌ issues → evaluate the findings first (SKILL.md — Handling Review Findings), fix what survives verification, then `SendMessage` the same agent to re-check. Summarise before moving on.
- **Never** skip the check for a Complex task (in plans large enough to check — see SKILL.md).
- **Never** accept "close enough" for functional requirements. Style/naming differences that don't affect behaviour are acceptable.
- **Placeholders:** replace ALL bracketed placeholders before dispatching — including generating the actual diff. Missing context degrades verification quality.
- **Agent reuse:** always continue the stored agent via `SendMessage` — never create a fresh agent after the first one.
