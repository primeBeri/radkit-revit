## What & why

<!-- What does this PR change, and why? Link the backlog task (TASK-xxx) if one exists. -->

## Checklist

- [ ] Headless suite passes: `pwsh tools/run-tests.ps1` (and with `-Configuration "Debug R25"` and `"Debug R27"` if shared code changed)
- [ ] `dotnet format RadKit.Revit.sln` run (CI verifies with `--verify-no-changes`)
- [ ] Lockfiles regenerated for **every** supported year if any `PackageReference` changed
- [ ] In-Revit integration suite run locally (`pwsh tools/run-integration-tests.ps1`) **if** Revit-bound paths changed — see [CONTRIBUTING](../CONTRIBUTING.md#testing--two-tiers)
- [ ] Docs/conventions updated if behaviour or authoring guidance changed
