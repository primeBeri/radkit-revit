# Skill Reference by Task Type

Use this table to tag each plan task with the appropriate skills.

| Task Type | Skills |
|-----------|--------|
| Implementing a feature/bugfix, or writing/modifying tests | `Radberi-TDD` |
| Reading or writing HUML from C# (manifests, `core.huml`, converters) | `huml-dotnet` |
| Backlog task changes | `Radberi-BacklogMd` |
| Simplifying or modernising code already covered by tests | `Radberi-CodeSimplification` |

**Test tier:** say in the task which tier proves it. Headless xUnit (`src/RadKit.Revit.SDK.Tests/`) is the
default; a path that needs `RevitAPI.dll` at runtime goes to the in-Revit NUnit tier
(`docs/conventions/integration-testing.md`) or, for UI, to a manual Revit smoke step the user runs.
Prefer extracting the decision into a Revit-free type that the headless tier can reach.

**Path-scoped rules:** `.claude/rules/*.md` files with `paths:` frontmatter load automatically with the
files they cover, so no skill tag is needed. Name the ones that apply in the task description.

Most implementation tasks need only `Radberi-TDD`.
