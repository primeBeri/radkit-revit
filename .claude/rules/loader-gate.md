---
paths:
  - "**/Versioning/**"
  - "**/Loader/ModuleCompatibilityGate.cs"
  - "**/Loader/PathContainment.cs"
  - "**/Loader/ModuleLoader.cs"
  - "**/Loader/*Activator*.cs"
  - "**/Loader/ShadowCopyHelper.cs"
  - "**/Commands/RadKitCommandProxy.cs"
  - "**/Updates/UpdateStaging.cs"
---

# Loader gate and path containment rules — RadKit

Split from `loader.md` (ALC, unload pinning, year-scoped state, test seams). Story:
`.claude/history/rules/loader.md`.

## Compatibility gate — in the loader, never in `Validate()`

- Compare a manifest against the running environment (Core version, Revit year) only in
  `ModuleCompatibilityGate.Check`, called in `LoadModule` after `Validate()` and before shadow copy
  / activation — otherwise an incompatible module surfaces as a `MissingMethodException` inside a
  command. `ModuleManifest.Validate()` checks manifest shape only; moving the gate into the SDK would
  drag Core's version identity into the contract assembly.
- A `null` running year skips the Revit-year checks (never fail a module on missing information).
- The manifest year bounds are claims; `CheckRevitApiReference` also compares the DLL's compiled
  RevitAPI major with the running year, and `CheckSdkReference` refuses a `RadKit.Revit.SDK` reference
  newer than Core's (metadata only, never a load). Both fail open: no reference, or an unreadable file,
  is left to activation. An older SDK major passes on purpose (TASK-131 AC#5: 0.9.1 modules load on 1.0).
- `min-core-version`: unsatisfied → `Error` naming both versions; malformed → `Error` naming the
  value (an unreadable gate must not be ignored); blank → no gate.
- Use `Versioning/SemVersion` for every SemVer parse/compare (including the updater), never
  `System.Version`, which cannot rank prerelease tags. The exception is an `AssemblyVersion` (an
  AssemblyRef's, as `CheckSdkReference` compares): it is a four-part `System.Version` with no
  tag. `CoreVersionInfo.Current` comes from the
  central `<Version>` in `Directory.Build.props`; the SourceLink `+sha` suffix is build metadata.
- Any manifest a loader test drives to `Active` must declare a `min-core-version` ≤ the central
  `<Version>` (or omit it); `WriteValidModule` defaults to the current value — bump it with the
  version.

## Path containment — one helper for every manifest-supplied segment

Resolve every path built from a manifest field through
`PathContainment.ResolveContained(root, relative, description)`; never hand-roll the prefix check.
Current sites: `ReflectionModuleActivator.CreateModule`, `ModuleLoader.LoadModule` (assembly-reference
checks), `RadKitCommandProxy.ResolveAndInitialize`,
`ShadowCopyHelper.Copy` (from `Manifest.Id`), and the updater's install-directory resolution. Any
new site that loads or writes from a manifest field joins them. `Validate()` stays the primary gate
(it rejects separators/traversal/rooted values in `id` and `assembly`); containment is defence in
depth.
