# Plan 004: Make the developer-mode watcher's access to the module list thread-safe

> **Executor instructions**: Follow this plan step by step. Run every
> verification command and confirm the expected result before moving to the
> next step. If anything in the "STOP conditions" section occurs, stop and
> report — do not improvise. When done, update the status row for this plan
> in `plans/README.md`.
>
> **Drift check (run first)**: `git diff --stat 1fac21d..HEAD -- src/RadKit.Revit.Core/Loader/ModuleLoader.cs src/RadKit.Revit.Core/Loader/DeveloperModeWatcher.cs`
> If either changed since this plan was written, compare the "Current state"
> excerpts against the live code before proceeding; on a mismatch, treat it as a
> STOP condition.

## Status

- **Priority**: P2
- **Effort**: S
- **Risk**: MED
- **Depends on**: plans/001 (green test gate). Shares `ModuleLoader.cs` with plan
  003 — land one, rebase the other.
- **Category**: bug (concurrency)
- **Planned at**: commit `1fac21d`, 2026-06-19

## Why this matters

`ModuleLoader` stores modules in a plain `List<ModuleRecord> _modules`
(`ModuleLoader.cs:24`) and exposes it directly as `public IReadOnlyList<ModuleRecord>
Modules => _modules` (line 45). In developer mode, `DeveloperModeWatcher`
**enumerates that list on thread-pool threads**:

- `DeveloperModeWatcher.OnFswEvent` (`:124`) — a `FileSystemWatcher` callback —
  does `foreach (var record in _moduleLoader.Modules)`.
- `DeveloperModeWatcher.OnDebounceExpired` (`:186`) — a `Timer` callback — does
  `_moduleLoader.Modules.FirstOrDefault(...)`.
- `DeveloperModeWatcher.CancelPendingTimer` (`:88`) — iterates `Modules` too.

Meanwhile, on the **Revit UI thread**, `ModuleLoader` mutates the same list:
`LoadAllWithoutStartup` calls `_modules.Clear()` then `_modules.Add(...)`
(`:57`, `:74`), and this runs during `ReloadAll` (hot-reload). `List<T>` is not
safe for concurrent enumerate-while-mutate: a reload firing at the same moment as
a file-change event can throw `InvalidOperationException` ("Collection was
modified") off the UI thread, or read a torn/half-updated list. The window is
narrow and developer-mode-only, but it is a real data race in the hot-reload
feedback loop — exactly when files are changing on disk.

The fix is to stop handing out the live list and to snapshot under a lock.

## Current state

- `src/RadKit.Revit.Core/Loader/ModuleLoader.cs`:

  ```csharp
  private readonly List<ModuleRecord> _modules = new();          // line 24
  public IReadOnlyList<ModuleRecord> Modules => _modules;        // line 45  (returns the LIVE list)
  // mutations on the UI thread:
  _modules.Clear();                                              // line 57 (in LoadAllWithoutStartup)
  _modules.Add(record);                                          // line 74
  ```

  Internal callers also enumerate `_modules` directly (e.g. `DispatchRevitStartup`
  `:87`, `ReloadAll` `:117-159`, `FindRecord` `:104`) — these all run on the UI
  thread and are fine; they may keep using `_modules` directly.
- `src/RadKit.Revit.Core/Loader/DeveloperModeWatcher.cs` — the only off-UI-thread
  consumer. It already owns a private `object _lock` (`:26`) used for its debounce
  timer dictionary, but that lock does **not** cover the `_modules` enumeration.
  The three enumeration sites:

  ```csharp
  foreach (var record in _moduleLoader.Modules) { ... }                 // :88  CancelPendingTimer (inside its own _lock)
  foreach (var record in _moduleLoader.Modules) { ... }                 // :124 OnFswEvent
  _moduleLoader.Modules.FirstOrDefault(m => m.DirectoryPath.Equals(...))// :186 OnDebounceExpired
  ```

**Conventions to match:**

- Keep the public surface minimal — `Modules` is consumed by `DeveloperModeWatcher`,
  `DevReloadHandler`, `App`, and UI. Prefer adding a thread-safe snapshot accessor
  over changing the existing property's semantics where callers are UI-thread-only.
- The codebase uses simple `lock (obj)` for synchronisation (see
  `DeveloperModeWatcher._lock`). Match that; do not introduce
  `ReaderWriterLockSlim` unless a measured need arises (there isn't one — the list
  is tiny and mutations are rare).

## Commands you will need

| Purpose    | Command                                                                | Expected              |
| ---------- | ---------------------------------------------------------------------- | --------------------- |
| Build Core | `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj`          | 0 warnings            |
| Tests      | `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj` | `Passed! - Failed: 0` |

## Scope

**In scope** (the only files you should modify):

- `src/RadKit.Revit.Core/Loader/ModuleLoader.cs` (lock mutations; add a snapshot accessor)
- `src/RadKit.Revit.Core/Loader/DeveloperModeWatcher.cs` (use the snapshot)
- `plans/README.md` (status row)

**Out of scope** (do NOT touch):

- The UI-thread-only consumers of `Modules` (`App.cs`, `DevReloadHandler.cs`,
  `ModuleManagementDialog.cs`, `RibbonBuilder.cs`) — they run on the Revit UI
  thread and must keep working unchanged. Do not "thread-safe" them.
- The reload logic / state machine in `ReloadAll` / `ReloadModule` — only the
  list's storage and the watcher's reads change.
- Manifest validation — that is plan 003.

## Steps

### Step 1: Add a lock around the module list and a snapshot accessor

In `ModuleLoader.cs`, add a private lock object and guard every mutation. Add a
public method that returns a **copy** for off-thread callers:

```csharp
private readonly List<ModuleRecord> _modules = new();
private readonly object _modulesLock = new();

/// <summary>
/// Returns a point-in-time snapshot copy of the module records. Safe to call
/// from any thread (e.g. FileSystemWatcher callbacks in developer mode).
/// Callers on the Revit UI thread may continue to use <see cref="Modules"/>.
/// </summary>
public IReadOnlyList<ModuleRecord> SnapshotModules()
{
    lock (_modulesLock)
        return _modules.ToArray();
}
```

Guard the two mutation sites in `LoadAllWithoutStartup` with the same lock:

```csharp
lock (_modulesLock)
    _modules.Clear();
// ...
var record = new ModuleRecord { DirectoryPath = dir };
lock (_modulesLock)
    _modules.Add(record);
LoadModule(record, revitApplication, disabledGuids);
```

Keep the existing `public IReadOnlyList<ModuleRecord> Modules => _modules;` for the
UI-thread callers (it still returns the live list; those callers never run
concurrently with a mutation). Do **not** remove it.

> Note: `ModuleRecord` fields are mutated in place during load (state transitions).
> The snapshot copies the *list*, not the records — that is sufficient here, because
> the race we are closing is "list structure modified during enumeration", not
> per-record field tearing. Do not attempt to deep-clone records.

**Verify**: `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj` → 0 warnings.

### Step 2: Point the watcher's off-thread reads at the snapshot

In `DeveloperModeWatcher.cs`, replace the three `_moduleLoader.Modules`
enumerations with `_moduleLoader.SnapshotModules()`:

- `CancelPendingTimer` (`:88`) — `foreach (var record in _moduleLoader.SnapshotModules())`
- `OnFswEvent` (`:124`) — `foreach (var record in _moduleLoader.SnapshotModules())`
- `OnDebounceExpired` (`:186`) — `_moduleLoader.SnapshotModules().FirstOrDefault(...)`

Leave all other logic (the debounce timer dictionary, `_lock`, the `ExternalEvent`
raise) unchanged.

**Verify**: `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj` → 0 warnings.

### Step 3: Add a concurrency regression test

In a new `src/RadKit.Revit.SDK.Tests/ModuleLoaderConcurrencyTests.cs`, add a test
that hammers `SnapshotModules()` from a background thread while the main thread
repeatedly calls `LoadAllWithoutStartup` on a temp directory, asserting no
exception escapes. This reproduces the race the fix closes. Sketch:

```csharp
[Fact]
public void SnapshotModules_DuringConcurrentReload_DoesNotThrow()
{
    var tempRoot = Path.Combine(Path.GetTempPath(), "RadKit.Tests", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(Path.Combine(tempRoot, "m1"));
    File.WriteAllText(Path.Combine(tempRoot, "m1", "module.huml"), "not valid huml");
    try
    {
        var loader = new ModuleLoader();
        Exception? raced = null;
        var stop = false;
        var reader = new Thread(() =>
        {
            try { while (!Volatile.Read(ref stop)) { foreach (var _ in loader.SnapshotModules()) { } } }
            catch (Exception ex) { raced = ex; }
        });
        reader.Start();
        for (int i = 0; i < 200; i++)
            loader.LoadAllWithoutStartup(tempRoot, new object(), new CoreConfig());
        Volatile.Write(ref stop, true);
        reader.Join();
        Assert.Null(raced);
    }
    finally { try { Directory.Delete(tempRoot, recursive: true); } catch { } }
}
```

(Before the fix this test intermittently fails with `InvalidOperationException`;
after, it passes deterministically. Use the SDK.Tests conventions; the project
already pulls in the needed Revit assemblies after plan 001.)

**Verify**: `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj`
→ all pass, including the new test, run it a few times to confirm stability:
`dotnet test … --filter SnapshotModules_DuringConcurrentReload_DoesNotThrow` ×3.

## Test plan

- New: `SnapshotModules_DuringConcurrentReload_DoesNotThrow` — concurrent
  read/reload produces no exception.
- Pattern: `ModuleLoaderTests.cs` (temp dir + `LoadAllWithoutStartup`).
- Verification: `dotnet test …` green, including a repeated run of the new test.

## Done criteria

- [ ] `_modules` mutations in `LoadAllWithoutStartup` are inside `lock (_modulesLock)`
- [ ] `SnapshotModules()` exists and returns a copy under the lock
- [ ] `DeveloperModeWatcher` uses `SnapshotModules()` at all three off-thread sites
- [ ] `grep -n "_moduleLoader.Modules" src/RadKit.Revit.Core/Loader/DeveloperModeWatcher.cs` returns no matches
- [ ] `dotnet test …` exits 0; the new concurrency test passes (stable across 3 runs)
- [ ] `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj` → 0 warnings
- [ ] No files outside the in-scope list modified (`git status`)
- [ ] `plans/README.md` status row updated

## STOP conditions

Stop and report if:

- `ModuleLoader._modules` / the `Modules` property no longer match the "Current
  state" excerpt (drift — e.g. it was already changed to a concurrent collection).
- A UI-thread caller turns out to depend on `Modules` returning the *live* list by
  reference (mutating through it). Search confirms current callers only read; if
  that changes, report rather than guessing.
- The concurrency test cannot be made to pass deterministically after the fix —
  that suggests another unguarded mutation site exists; report it.

## Maintenance notes

- **Coupling with plan 003**: both edit `ModuleLoader.cs` (different regions —
  003 in `LoadModule`, 004 in `LoadAllWithoutStartup` + new accessor). Land one,
  rebase the other, re-confirm against the live file.
- If future work mutates `_modules` from additional methods (e.g. an incremental
  add-module path), those mutations must also take `_modulesLock`. A reviewer
  should grep for `_modules.` writes and confirm each is locked.
- This closes the *list-structure* race only. If per-`ModuleRecord` field reads
  from off-thread code are added later, those would need their own synchronisation
  — out of scope now (the watcher only reads `State`, `DirectoryPath`, `Manifest`,
  which are set before a record goes live).
</content>
