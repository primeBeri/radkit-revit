# Spike record: in-Revit tests in a module repository

**Date:** 2026-12-09 · **Status:** Spike reported. The decision it informs, whether `IRadKitCommandInitializer`
stays public, is the owner's (TASK-150 AC#3)
**Spike:** TASK-184 AC#1 (V1-21, V1-29) · **Informs:** TASK-150 AC#3, TASK-184 AC#2-4

## Verdict

A module repository can run in-Revit tests today with **no ProjectReference to Core and no
`InternalsVisibleTo`**. Its test project needs only the two published packages (`RadKit.Revit.SDK`,
`RadKit.Revit.SDK.Testing`) and the ricaun plumbing. The command shell is driven through the public
`IRadKitCommandInitializer` with the SDK.Testing in-Revit fakes. This passed 4/4 on Revit 2025.5, 2026.5
and 2027.3 in Viewer mode, and on 2026 with RAD·kit not installed.

> **Correction (2026-12-11, TASK-258):** not on 2027.3. Autodesk removed Viewer mode in Revit 2027, which ignores
> `/viewer` (its journal records `[Jrn.ViewerMode] 0`, `License mode: User`), so the 2027 runs were licensed.

What the harness of TASK-184 AC#2 therefore has to ship is the **ricaun plumbing**, as props, plus a
small command runner in SDK.Testing. It does not need a new way into Core.

## What was measured

Measured on 2026-12-09. Hosts: Revit 2025.5 (25.5.10.17), 2026.5 (26.5.0.55), 2027.3 (27.3.0.28), each
launched by ricaun.RevitTest 1.11.1 with `/viewer`, and RAD·kit 0.9.1 deployed as the dev build.

**The repository**, built outside the RAD·kit tree so none of its props or central package pins applied:

- `SpikeModule`, a class library with one `RadKitCommandBase` command. It writes through `Output`,
  `Log` and `Context`, and fails with `ErrorMessage` when there is no active document.
- `SpikeModule.Tests`, with these references:
  - `PackageReference`s to `RadKit.Revit.SDK` and `RadKit.Revit.SDK.Testing` `{year}.0.9.1`, packed
    from master into a local feed;
  - `Nice3point.Revit.Api.RevitAPI`/`RevitAPIUI`, with `ExcludeAssets="runtime" PrivateAssets="all"`;
  - `Microsoft.NET.Test.Sdk`, `NUnit` 3.13.3 and `ricaun.RevitTest.TestAdapter` 1.11.1;
  - a `ProjectReference` to the module.

  It also carries the ricaun settings this repo's own in-Revit project uses: a nested `global.json`
  selecting VSTest, `integration.runsettings` with `/viewer`, and `AssemblyMetadata` `NUnit.Open`,
  `NUnit.Close` and `NUnit.Language`.

**The tests:**

| Test | Result on 2025, 2026 and 2027 |
|---|---|
| Drive the command with `null` `ExternalCommandData`: `new SpikeCommand()`, then `((IRadKitCommandInitializer)cmd).Initialize(FakeOutputChannel, FakeRadKitLogger, FakeRadKitServiceProvider, FakeRevitCommandContext)` with the live `UIApplication`, then `Execute(null!, ref message, new ElementSet())` | Pass. `Run` received null and worked through `Context`. `Result.Failed` with the command's `ErrorMessage` reached `message`. The output and log fakes recorded the lines |
| Drive it with a reflected `ExternalCommandData`. Its constructor is internal (read from `RevitAPIUI` metadata); `Application`, `View` and `JournalData` have public setters | Pass. The non-public constructor works in Revit; `Run` received the instance |
| Drive it against a model: the repository's 2025-format `Fixtures\sample.rvt` (TASK-110 AC#5), opened with `Application.OpenDocumentFile`, then given to the context fake as `new UIDocument(doc)` | Pass. The model opens in Viewer mode on every year, upgraded in memory on 2026 and 2027; `Result.Succeeded` |
| Report where everything bound | Below |

**Where things bound.** ricaun copies the test's `bin` to `%TEMP%\{guid}\RevitTest\` and loads the test
assembly and each of its DLLs with `Assembly.LoadFile`, each in its own load context
(`Assembly.LoadFile(<path>)`). NUnit and ricaun's own assemblies load the same way from a Costura cache.
A LoadFile context resolves anything already in Default from Default. So:

- **With RAD·kit installed** (all three years), the test's `RadKit.Revit.SDK` reference bound to the copy
  RAD·kit loaded into **Default** from `Addins\{year}`: the same assembly Core uses. The package's copy in
  the test's `bin` was never loaded. `RadKit.Revit.SDK.Testing`, the module and the test loaded from the
  copied `bin`, each in its own LoadFile context.
- **Without RAD·kit** (2026, with `RadKit.addin` moved aside), the SDK loaded from the test's `bin`, in its
  own LoadFile context. The four tests passed unchanged.

## What this means for the harness (TASK-184 AC#2-4)

1. **No Core reference and no internals are needed.** This repository's own in-Revit project needs Core
   because it drives the loader and the ribbon. A module's command tests drive only the command. That
   is the SDK's public surface plus SDK.Testing.
2. **The package should carry the ricaun plumbing,** so a module repository does not copy it by hand.
   That means the VSTest runner selection, the `/viewer` run settings, the `NUnit.*` metadata, and the
   NUnit 3.13.3 pin with its "version X is not allowed" trap. A small runner in SDK.Testing can wrap the
   initialise-then-execute pattern and pass `null` data. Commands that read `data` get a reflected
   instance, which is the only use of a non-public member.
3. **The SDK under test is whatever the machine has.** With RAD·kit installed, a module's tests run
   against the installed SDK, not the package version they compiled against. Within 1.x that is safe
   only because the SDK's public surface is additive and its `AssemblyVersion` is pinned (`versioning.md`).
   A test compiled against a newer SDK than the installed RAD·kit can still hit `MissingMethodException`
   on a member added later. The author guide should tell authors to test with a RAD·kit at least as new
   as their SDK package.
4. **Sample models:** the 2025-format fixture opens in Viewer mode on all three years. One shared model
   is enough for AC#3; it does not need one per year.

## Evidence for TASK-150 AC#3 (the owner decides)

The question is whether `IRadKitCommandInitializer` stays public. The spike shows the harness needs the
initialiser, and there are two ways to give it access:

- **Keep it public** (recommended). The harness wraps it in SDK.Testing using only public, frozen
  surface. Point 3 is why this is safe: an SDK.Testing at one 1.x version can bind to an installed SDK at
  another. Public members are frozen across 1.x; internals are not. The cost is that the interface joins
  the 1.x surface, so it can grow only by default interface methods. The XML docs already say it is
  infrastructure that authors do not call.
- **Make it internal**, with `InternalsVisibleTo` for Core and SDK.Testing. This keeps the interface out
  of the frozen surface. But SDK.Testing would then call SDK internals across that version skew, which
  is exactly the coupling the freeze exists to prevent. It also breaks any module that names the
  interface; none is known.
