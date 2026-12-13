# Plan 003: Validate the module manifest at load — required fields and path containment

> **Executor instructions**: Follow this plan step by step. Run every
> verification command and confirm the expected result before moving to the
> next step. If anything in the "STOP conditions" section occurs, stop and
> report — do not improvise. When done, update the status row for this plan
> in `plans/README.md`.
>
> **Drift check (run first)**: `git diff --stat 1fac21d..HEAD -- src/RadKit.Revit.Core/Loader/ModuleLoader.cs src/RadKit.Revit.SDK/ModuleManifest.cs`
> If either changed since this plan was written, compare the "Current state"
> excerpts against the live code before proceeding; on a mismatch, treat it as a
> STOP condition.

## Status

- **Priority**: P1
- **Effort**: M
- **Risk**: LOW
- **Depends on**: plans/001 (green test gate). Touches the same file as plan 004
  (`ModuleLoader.cs`) — see "Maintenance notes"; land one then rebase the other.
- **Category**: security / bug
- **Planned at**: commit `1fac21d`, 2026-06-19

## Why this matters

`ModuleLoader.LoadModule` deserialises `module.huml` straight into a
`ModuleManifest` POCO and immediately uses its string fields to build filesystem
paths and load an assembly — with **no validation**:

1. **No required-field checks.** An empty `Guid`, `Id`, `Assembly`, or `EntryType`
   deserialises fine and only fails later, deep in the load, with a cryptic error
   (e.g. `Activator.CreateInstance` on a null type, or a GUID collision on
   `Guid.Empty`). The user gets no clear "your manifest is missing X".
2. **Path traversal in `Assembly`.** `ModuleLoader.cs:360` does
   `Path.Combine(record.ShadowCopyPath, record.Manifest.Assembly)` with the raw,
   attacker-controllable manifest value. `Assembly: "..\\..\\something.dll"` (or an
   absolute path) resolves to a file **outside** the module's shadow-copy
   directory. Modules already run arbitrary code by design, but loading from
   outside the intended directory is still an isolation breach worth closing
   cheaply (e.g. a module could load a DLL planted elsewhere, sidestepping the
   shadow-copy snapshot).
3. **Same risk in icon names.** `IconResolver.Resolve` (`IconResolver.cs:61`) does
   `Path.Combine(moduleIconDir, fileName)` where `fileName` derives from the
   manifest `icon` field with no containment check, so `icon: "..\\..\\x"` reads
   outside the icons directory. Lower impact (icons fail safe to a placeholder),
   but the same one-line guard closes it.

Validating once, at load, turns all of these into a clear Error-state message
instead of a late crash or a silent escape.

## Current state

- `src/RadKit.Revit.SDK/ModuleManifest.cs` — the POCO. Relevant required fields:
  `Guid Guid`, `string Id`, `string Assembly`, `string EntryType` (and informational
  `Name`, `Version`). All default to `Guid.Empty` / `string.Empty`. No validation
  method exists.
- `src/RadKit.Revit.Core/Loader/ModuleLoader.cs:317-402` — `LoadModule`. The
  relevant sequence after deserialisation:

  ```csharp
  // Step 1: Deserialise module.huml  (lines 323-332) -> record.Manifest set
  // ... disabled-store check ...
  // Step 2: Shadow copy            (lines 343-354)
  // Step 3: Create ALC and load assembly  (lines 356-375)
  var assemblyPath = Path.Combine(record.ShadowCopyPath, record.Manifest!.Assembly);   // line 360
  record.LoadContext = new ModuleLoadContext(assemblyPath);
  var assembly = record.LoadContext.LoadFromAssemblyPath(assemblyPath);
  var entryType = assembly.GetType(record.Manifest.EntryType) ?? throw ...;             // line 365
  record.Module = (IRadKitModule)Activator.CreateInstance(entryType)!;
  ```

  Errors during load are funnelled through `SetError(record, message, ex)`
  (`ModuleLoader.cs:465-471`), which sets `ModuleState.Error` + `ErrorMessage`.
  This is the established error path to reuse.
- `src/RadKit.Revit.Core/Icons/IconResolver.cs:57-79` — `Resolve`:

  ```csharp
  var fileName = $"{iconName.ToLowerInvariant()}_{size}_{variant}.png";
  var fullPath = Path.Combine(moduleIconDir, fileName);
  if (File.Exists(fullPath)) { ... }
  return GetPlaceholder(size, isDark);   // safe fallback
  ```

- Existing tests for manifests/loading:
  `src/RadKit.Revit.SDK.Tests/ModuleManifestDeserializationTests.cs` (deserialisation)
  and `ModuleLoaderTests.cs` (the malformed-HUML → Error-state test). Follow these
  for new tests. `ModuleLoaderTests.LoadAll_MalformedModuleYaml_SetsModuleToErrorState`
  is the exact pattern: write a temp module dir, call `LoadAllWithoutStartup`,
  assert `ModuleState.Error` + non-null `ErrorMessage`.

**Conventions to match:**

- Error handling uses `SetError(record, "human message", ex)` — do not invent a new
  error channel. Validation failures should produce a clear `ErrorMessage`.
- `ModuleManifest` lives in the SDK, which already depends only on BCL types for
  this POCO — keep the validation method BCL-only (no Revit, no Core types) so the
  SDK stays buildable in isolation.

## Commands you will need

| Purpose    | Command                                                                | Expected              |
| ---------- | ---------------------------------------------------------------------- | --------------------- |
| Build SDK  | `dotnet build src/RadKit.Revit.SDK/RadKit.Revit.SDK.csproj`            | 0 warnings            |
| Build Core | `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj`          | 0 warnings            |
| Tests      | `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj` | `Passed! - Failed: 0` |

## Scope

**In scope** (the only files you should modify or create):

- `src/RadKit.Revit.SDK/ModuleManifest.cs` (add a `Validate()` method)
- `src/RadKit.Revit.Core/Loader/ModuleLoader.cs` (call validation; guard the
  assembly path)
- `src/RadKit.Revit.Core/Icons/IconResolver.cs` (guard the icon filename)
- `src/RadKit.Revit.SDK.Tests/ModuleManifestDeserializationTests.cs` or a new
  `ModuleManifestValidationTests.cs` (validation unit tests)
- `src/RadKit.Revit.SDK.Tests/ModuleLoaderTests.cs` (a load-time path-traversal test)
- `plans/README.md` (status row)

**Out of scope** (do NOT touch):

- The ALC / shadow-copy mechanics themselves (`ModuleLoadContext.cs`,
  `ShadowCopyHelper.cs`). This plan validates *inputs*; it does not change loading.
- The thread-safety of the `_modules` list — that is **plan 004**.
- Collection-size limits / DoS hardening on the manifest — out of scope (low value).
- The `EntryType` value beyond non-empty: the existing
  `(IRadKitModule)Activator.CreateInstance(...)` cast already throws if the type
  does not implement the contract; do not add reflection-based type vetting.

## Steps

### Step 1: Add `Validate()` to `ModuleManifest`

In `src/RadKit.Revit.SDK/ModuleManifest.cs`, add a method that returns a list of
human-readable problems (empty list = valid). Keep it BCL-only.

```csharp
/// <summary>
/// Validates that the required manifest fields are present and that the
/// <see cref="Assembly"/> filename is a bare filename (no path separators or
/// traversal) so it cannot escape the module's shadow-copy directory.
/// Returns an empty list when the manifest is valid; otherwise one message per problem.
/// </summary>
public IReadOnlyList<string> Validate()
{
    var errors = new List<string>();

    if (Guid == System.Guid.Empty)
        errors.Add("'guid' is required and must be a non-empty GUID.");
    if (string.IsNullOrWhiteSpace(Id))
        errors.Add("'id' is required.");
    if (string.IsNullOrWhiteSpace(Assembly))
        errors.Add("'assembly' is required.");
    else if (Assembly != System.IO.Path.GetFileName(Assembly))
        errors.Add($"'assembly' must be a bare filename with no path separators (got '{Assembly}').");
    if (string.IsNullOrWhiteSpace(EntryType))
        errors.Add("'entry-type' is required.");

    return errors;
}
```

The `Assembly != Path.GetFileName(Assembly)` check rejects `..\x.dll`, `a/b.dll`,
`C:\x.dll`, and any other non-bare value, because `Path.GetFileName` strips
everything up to the last separator (and returns the input unchanged only when it
is already a bare filename).

**Verify**: `dotnet build src/RadKit.Revit.SDK/RadKit.Revit.SDK.csproj` → 0 warnings.

### Step 2: Call validation in `LoadModule`, before shadow copy

In `ModuleLoader.cs`, immediately after the manifest is deserialised and the
disabled-store check passes (i.e. just before "Step 2: Shadow copy", around line
343), insert a validation gate:

```csharp
// Validate the manifest before touching the filesystem or loading the assembly.
// A bad manifest becomes a clear Error state instead of a late, cryptic failure.
var validationErrors = record.Manifest!.Validate();
if (validationErrors.Count > 0)
{
    SetError(record, "Invalid module.huml: " + string.Join(" ", validationErrors),
        new InvalidOperationException("Manifest validation failed."));
    return;
}
```

Place this **after** the `disabledGuids.Contains(...)` early-return block (so a
disabled module is still short-circuited first) and **before** `ShadowCopyHelper.Copy`.

**Verify**: `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj` → 0 warnings.

### Step 3: Defence-in-depth — assert the resolved assembly path stays inside the shadow-copy dir

Even with Step 1, add a containment check at the point of use (`ModuleLoader.cs`
~line 360) so the guarantee is local to where the path is consumed:

```csharp
// Step 3: Create ALC and load assembly
var assemblyPath = Path.GetFullPath(Path.Combine(record.ShadowCopyPath, record.Manifest!.Assembly));
var shadowRoot   = Path.GetFullPath(record.ShadowCopyPath);
if (!assemblyPath.StartsWith(shadowRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException(
        $"Resolved assembly path '{assemblyPath}' escapes the module directory.");
record.LoadContext = new ModuleLoadContext(assemblyPath);
var assembly = record.LoadContext.LoadFromAssemblyPath(assemblyPath);
```

This is inside the existing `try` block at Step 3, so any throw is already routed
to `SetError(record, "Failed to load module assembly or instantiate entry type", ex)`.

**Verify**: `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj` → 0 warnings.

### Step 4: Guard the icon filename in `IconResolver`

In `IconResolver.Resolve` (`IconResolver.cs:57`), reject an `iconName` that is not
a bare name before building the path. Add at the top of the method body:

```csharp
// Reject path separators / traversal in the icon name so it cannot read outside moduleIconDir.
if (iconName != Path.GetFileName(iconName))
    return GetPlaceholder(size, isDark);
```

(`GetPlaceholder` is the existing safe fallback — a bad icon name simply shows the
placeholder, consistent with the method's "never throws" contract.)

**Verify**: `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj` → 0 warnings.

### Step 5: Tests

Add validation unit tests (new file `ModuleManifestValidationTests.cs`, or append
to `ModuleManifestDeserializationTests.cs`):

- `Validate_ValidManifest_ReturnsNoErrors` — a fully-populated manifest → empty list.
- `Validate_MissingGuid_ReportsError`
- `Validate_EmptyAssembly_ReportsError`
- `Validate_AssemblyWithTraversal_ReportsError` — `Assembly = "..\\evil.dll"` → error.
- `Validate_AssemblyWithAbsolutePath_ReportsError` — `Assembly = "C:\\x.dll"` → error.
- `Validate_MissingEntryType_ReportsError`

Add one load-level test in `ModuleLoaderTests.cs`, modelled on
`LoadAll_MalformedModuleYaml_SetsModuleToErrorState`:

- `LoadAll_ManifestWithAssemblyTraversal_SetsModuleToErrorState` — write a temp
  module dir with a syntactically valid `module.huml` whose `assembly` is
  `"..\\escape.dll"`, call `LoadAllWithoutStartup`, assert the record is
  `ModuleState.Error` and `ErrorMessage` mentions the assembly/manifest problem.
  (Use the HUML conventions from `.claude/rules/huml.md`: 2-space indent, quoted
  GUID, kebab-case keys.)

**Verify**: `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj`
→ all pass including the new tests.

## Test plan

- Unit: `ModuleManifest.Validate()` happy path + one failing case per required
  field + two path-traversal cases (relative `..` and absolute).
- Integration: a manifest with a traversal `assembly` value drives the module to
  `Error` state through `LoadAllWithoutStartup` without throwing.
- Pattern: `ModuleLoaderTests.cs` (temp dir + `LoadAllWithoutStartup` + assert
  Error state).
- Verification: `dotnet test …` → all pass.

## Done criteria

- [ ] `ModuleManifest.Validate()` exists, is BCL-only, and the SDK builds standalone
- [ ] `LoadModule` calls `Validate()` before shadow copy and routes failures through `SetError`
- [ ] The assembly-path containment check is present at the load site
- [ ] `IconResolver.Resolve` rejects non-bare icon names (returns placeholder)
- [ ] `dotnet test …` exits 0; new validation + traversal tests exist and pass
- [ ] All three production builds emit 0 warnings
- [ ] No files outside the in-scope list modified (`git status`)
- [ ] `plans/README.md` status row updated

## STOP conditions

Stop and report if:

- `LoadModule`'s structure no longer matches the "Current state" excerpt (the
  step ordering or `SetError` signature has changed) — drift.
- Adding `Validate()` to the SDK pulls in a non-BCL dependency or breaks the SDK's
  standalone build — report; the method must stay dependency-free.
- A validation rule rejects one of the in-repo sample manifests
  (`src/modules/AlphaModule/module.huml`, `BetaModule/module.huml`) — those are
  known-good; if they fail validation, your rule is too strict. Re-check against
  them (their `assembly` values are bare filenames like `"AlphaModule.dll"`).

## Maintenance notes

- **Coupling with plan 004**: both edit `ModuleLoader.cs`. Land whichever first,
  then rebase the other and re-confirm `LoadModule` against the live file. The
  edits are in different regions (004 touches list access / the watcher; 003
  touches the load sequence), so conflicts should be mechanical.
- If a future "module store" downloads modules from remote sources (roadmap
  m-7 / draft-1), this validation becomes the trust boundary for untrusted
  manifests — revisit the rule set then (e.g. size limits, version-range checks).
- Reviewer should confirm the containment check uses `Path.GetFullPath` on **both**
  sides before comparing (otherwise `..` segments defeat the `StartsWith`).
</content>
