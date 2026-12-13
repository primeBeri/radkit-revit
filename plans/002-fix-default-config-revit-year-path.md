# Plan 002: Fix the auto-generated default config so a fresh install loads modules

> **Executor instructions**: Follow this plan step by step. Run every
> verification command and confirm the expected result before moving to the
> next step. If anything in the "STOP conditions" section occurs, stop and
> report — do not improvise. When done, update the status row for this plan
> in `plans/README.md`.
>
> **Drift check (run first)**: `git diff --stat 1fac21d..HEAD -- src/RadKit.Revit.Core/Config`
> If `ConfigLoader.cs` changed since this plan was written, compare the
> "Current state" excerpt against the live code before proceeding; on a
> mismatch, treat it as a STOP condition.

## Status

- **Priority**: P1
- **Effort**: S
- **Risk**: LOW
- **Depends on**: plans/001 (for the green test gate; not a hard code dependency)
- **Category**: bug
- **Planned at**: commit `1fac21d`, 2026-06-19

## Why this matters

On first run, `ConfigLoader.WriteDefaults` generates `config.huml` with
`modules-directory` pointing at `…\RadKit\Revit\2025\Modules`. But the framework
targets Revit **2026**: the build deploys modules to `…\RadKit\Revit\2026\Modules`
(see `src/modules/AlphaModule/AlphaModule.csproj:23`,
`RadKitModulesDir … $(APPDATA)\RadKit\Revit\2026\Modules`) and CLAUDE.md documents
2026 throughout. The recent commits `0f967f6` / `1fac21d` bumped the deploy path
from 2025 to 2026 but missed this generated default. Result: a brand-new user gets
a config whose `modules-directory` does not exist, the loader logs *"Modules
directory not found"* (`ModuleLoader.cs:61`), and **zero modules load** — with no
obvious cause. This is a one-line content fix with high user impact.

## Current state

- `src/RadKit.Revit.Core/Config/ConfigLoader.cs:44-61` — `WriteDefaults` writes a
  hard-coded HUML template. The offending line (line 53) is:
  ```csharp
  "modules-directory: \"%APPDATA%\\\\RadKit\\\\Revit\\\\2025\\\\Modules\"\n" +
  ```
  The full template for context:
  ```csharp
  const string defaultContent =
      "%HUML v0.2.0\n" +
      "# RAD·kit Core Configuration\n" +
      "# Generated automatically on first run. Edit to customise.\n" +
      "modules-directory: \"%APPDATA%\\\\RadKit\\\\Revit\\\\2025\\\\Modules\"\n" +   // <-- 2025 is wrong
      "store-url: \"\"\n" +
      "developer-mode: false\n" +
      "log-buffer-size: 10000\n" +
      "log-to-file: true\n" +
      "log-directory: \"%APPDATA%\\\\RadKit\\\\Revit\\\\Logs\"\n";
  ```
- `ConfigLoader.Load` (line 27-36) only writes defaults when the file is absent,
  then deserialises and env-var-expands. Existing users with a `config.huml`
  already on disk are unaffected by this change (correctly — we must not rewrite
  their file).
- `src/RadKit.Revit.SDK.Tests/CoreConfigTests.cs` already tests `ConfigLoader`
  (valid deserialisation, env-var expansion, default-file auto-generation). This
  is the structural pattern to follow for the new test.

**Convention to match:** `CoreConfigTests.cs` uses temp directories and asserts on
`ConfigLoader.Load(path)` results. Match its xUnit `[Fact]` + temp-dir cleanup
shape.

## Commands you will need

| Purpose   | Command                                                                 | Expected on success   |
|-----------|-------------------------------------------------------------------------|-----------------------|
| Build     | `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj`           | `Build succeeded`, 0 warnings |
| Tests     | `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj`  | `Passed! - Failed: 0` |

## Scope

**In scope** (the only files you should modify):
- `src/RadKit.Revit.Core/Config/ConfigLoader.cs`
- `src/RadKit.Revit.SDK.Tests/CoreConfigTests.cs` (add one test)
- `plans/README.md` (status row update)

**Out of scope** (do NOT touch):
- Any other hard-coded `2026`/`2025` literal in csproj/deploy targets — version
  parameterisation is **plan 006**.
- `CoreConfig.cs` and the loader's read path — only the generated default content
  changes.
- Do NOT add logic to overwrite or migrate an existing on-disk `config.huml`;
  existing user configs must be left untouched.

## Git workflow

- Branch: `advisor/002-default-config-year`
- Commit message style: conventional commits, e.g.
  `fix(config): default modules-directory targets Revit 2026 not 2025`.
- Do NOT push or open a PR unless instructed.

## Steps

### Step 1: Correct the year in the generated default

In `src/RadKit.Revit.Core/Config/ConfigLoader.cs`, change the `modules-directory`
line in `defaultContent` from `2025` to `2026`:

```csharp
"modules-directory: \"%APPDATA%\\\\RadKit\\\\Revit\\\\2026\\\\Modules\"\n" +
```

Leave every other line of the template unchanged.

**Verify**: `grep -n "2025" src/RadKit.Revit.Core/Config/ConfigLoader.cs` → returns
no matches.

### Step 2: Add a regression test

In `src/RadKit.Revit.SDK.Tests/CoreConfigTests.cs`, add a `[Fact]` that writes the
default to a temp path (by calling `ConfigLoader.Load` on a non-existent file) and
asserts the resulting `ModulesDirectory` ends with the 2026 path segment. Model it
on the existing default-generation test in that file. Target shape:

```csharp
[Fact]
public void Load_MissingFile_DefaultModulesDirectoryTargetsRevit2026()
{
    var tempDir = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));
    var configPath = Path.Combine(tempDir, "config.huml");
    try
    {
        var config = ConfigLoader.Load(configPath); // writes + loads the default
        Assert.EndsWith(Path.Combine("RadKit", "Revit", "2026", "Modules"), config.ModulesDirectory);
        Assert.DoesNotContain("2025", config.ModulesDirectory);
    }
    finally
    {
        try { Directory.Delete(tempDir, recursive: true); } catch { /* best-effort */ }
    }
}
```

(Adjust the `using` directives / namespace to match the rest of the test file.
`config.ModulesDirectory` is env-var-expanded, so `%APPDATA%` is already resolved —
asserting on the trailing segment avoids depending on the machine's APPDATA root.)

**Verify**: `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj`
→ all pass including the new test.

## Test plan

- New test: `Load_MissingFile_DefaultModulesDirectoryTargetsRevit2026` in
  `CoreConfigTests.cs` — asserts the generated default points at the 2026 modules
  path and contains no `2025`.
- Pattern to follow: the existing default-generation test in `CoreConfigTests.cs`.
- Verification: `dotnet test …` → all pass, 1 new test.

## Done criteria

- [ ] `grep -n "2025" src/RadKit.Revit.Core/Config/ConfigLoader.cs` returns nothing
- [ ] `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj` → 0 warnings
- [ ] `dotnet test …` exits 0; the new 2026 test exists and passes
- [ ] No files outside the in-scope list modified (`git status`)
- [ ] `plans/README.md` status row updated

## STOP conditions

Stop and report if:

- The `defaultContent` template in `ConfigLoader.cs` no longer matches the
  "Current state" excerpt (drift).
- The repo has standardised on a `$(RevitYear)` property and `ConfigLoader` now
  reads the year from config/build rather than a literal — in that case this fix
  belongs in that mechanism; report and defer to plan 006.

## Maintenance notes

- This literal `2026` is exactly the kind of string plan 006 aims to centralise.
  If 006 lands a single source of truth for the Revit year, this generated default
  should read from it. Note the coupling in the 006 work.
- Reviewer should confirm existing user configs are not rewritten (the change is
  only to the first-run default-generation path).
</content>
