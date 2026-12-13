# History: `.claude/agents/Radberi-ProductionReadiness.md`

## Adopted from SpaceHub-Plan · RAD·kit "what to check" table
- **Date / task:** 2026-11-08 · workflow adoption (replaces gsd)
- **Rule now:** the agent file, ported from SpaceHub-Plan's copy of 2026-10-25.
- **Why:** the SpaceHub-Plan table (CSP, tenant isolation, engine parity, determinism) does not apply to a Revit plugin host. The RAD·kit table is built from the failure classes this repo's rules already document: the RevitAPI load wall, collectible-ALC pinning, Revit API context, path containment and signing on the updater path, per-year build state, the SDK as a public contract, HUML degradation, and code-only module windows.
- **Kept from the source:** the `SendMessage` tool and the "deliver the report as one message" section — without it a named background agent finishes its review with nobody to send it to (SpaceHub finding, inherited).
- **Added:** a "manual Revit checks" section in the Pass 1 output, because much of RAD·kit's UI and hot-reload behaviour has no automated tier.
- **Superseded entries:** —
