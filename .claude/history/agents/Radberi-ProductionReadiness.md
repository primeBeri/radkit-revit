# History: `.claude/agents/Radberi-ProductionReadiness.md`

## Adopted from SpaceHub-Plan · RAD·kit "what to check" table
- **Date / task:** 2026-11-08 · workflow adoption (replaces gsd)
- **Rule now:** the agent file, ported from SpaceHub-Plan's copy of 2026-10-25.
- **Why:** the SpaceHub-Plan table (CSP, tenant isolation, engine parity, determinism) does not apply to a Revit plugin host. The RAD·kit table is built from the failure classes this repo's rules already document: the RevitAPI load wall, collectible-ALC pinning, Revit API context, path containment and signing on the updater path, per-year build state, the SDK as a public contract, HUML degradation, and code-only module windows.
- **Kept from the source:** the `SendMessage` tool and the "deliver the report as one message" section — without it a named background agent finishes its review with nobody to send it to (SpaceHub finding, inherited).
- **Added:** a "manual Revit checks" section in the Pass 1 output, because much of RAD·kit's UI and hot-reload behaviour has no automated tier.
- **Superseded entries:** —

## One read-only pass · the simplification pass and its approval prompt removed
- **Date / task:** 2026-12-27 · TASK-408
- **Rule now:** the agent reviews once, changes no file, and ends with at most five simplifications. The orchestrator applies what it agrees with. It is given the task ID and the base branch, and its first check is whether the change is what was asked for.
- **Why:** Pass 2 had the agent ask the user through `AskUserQuestion` and then edit files, while its caller also asked the user to confirm. Its file list used `git diff master` with an extension filter, so it compared against a local `master` that may be stale, and never showed Markdown or JSON changes. Nothing told it to compare the change with the acceptance criteria.
- **Also:** `effort: high`, because a subagent otherwise runs at the session's effort. The load-wall row no longer names WPF, which loads headless under `[StaFact]` (TASK-197).
- **Rejected:** removing the `SendMessage` section (still how a named background agent delivers its report).
- **Superseded entries:** —

## Reviews a step as well as a branch
- **Date / task:** 2026-12-27 · TASK-410
- **Rule now:** the base it is given may be the commit before one step. It then judges only the criteria that step serves.
- **Why:** it replaces the Direction Check, whose value was catching a wrong step before others were built on it. See `Radberi-Workflow`'s `HISTORY.md`.
- **Superseded entries:** *One read-only pass*, on being given only the base branch.
