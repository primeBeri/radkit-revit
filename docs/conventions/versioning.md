# Versioning — RAD·kit

How RAD·kit itself is versioned, where the number lives, and how module compatibility gates use
it. Introduced by TASK-078 (route-to-V1 register MV-04).

## Single source of truth

The version is set **once**, in `Directory.Build.props`:

```xml
<Version>0.9.1</Version>
```

It flows to every assembly in the repository (Core, SDK, SDK.Testing, tools, sample modules) as
`AssemblyVersion` (`0.9.1.0`), `FileVersion` and `AssemblyInformationalVersion`. Do not set a
`Version`/`AssemblyVersion` in any individual `.csproj`, with one exception, described below.

**The SDK's `AssemblyVersion` is pinned to `{major}.{minor}.0.0`**: `0.9.0.0` for every 0.9.x, while
`FileVersion` and the informational version keep the patch. Modules bind `RadKit.Revit.SDK`
through Core's Default ALC, which refuses a reference to a *higher* version than the copy Core
loaded. Core checks that reference before loading a module, and before staging or applying an update to one
(TASK-125, under [Module manifests](#module-manifests)). If the SDK's `AssemblyVersion` included the patch,
every module rebuilt against a patch release would fail to load on an older Core of the same minor. `SdkAssemblyVersionTests` guards
this. It follows that **a patch release must not add to the SDK's public surface**: a module using
the addition would bind on an older Core and then fail with `MissingMethodException`. Additions
to the SDK contract need a minor bump (TASK-121), and removals a major one. The build enforces both, along with
the public-API baseline files and the step at each release that moves the baseline (TASK-131):
`compatibility.md`, Public API.

At runtime, Core reads its own version through `CoreVersionInfo.Current`
(`src/RadKit.Revit.Core/Versioning/CoreVersionInfo.cs`) — a `SemVersion` parsed from the
informational version. **All comparisons go through that property**: the About dialog, the
`min-core-version` load gate (TASK-062) and the future updater's "is remote newer?" check
(RV1-F). Note the .NET SDK appends the git commit as `+<sha>` build metadata to the
informational version; SemVer comparison ignores build metadata, so this is harmless.

## Scheme

- **Pre-V1:** `0.9.x`. Bump the patch for fix rounds; stay on `0.9` until V1.
- **A minor or major bump** also raises `min-core-version` in `src/modules/*/module.huml` and
  `tools/ci/fixtures/consumer-module/module.huml`: to the new `X.Y.0`, or for a prerelease of `X.Y.0` (`1.0.0-rc.1`)
  to that prerelease, which the release candidate's Core accepts (the template's rule). Below the new major.minor,
  `RADKIT004` warns and the consumer job's clean-build case fails.
- **V1 release:** `1.0.0`. Thereafter plain [SemVer 2.0](https://semver.org/): breaking SDK
  contract change → major, features → minor, fixes → patch.
- **Pre-release tags** (`1.0.0-beta.1`) are supported by the comparer (full SemVer §11
  precedence) and may be used for release candidates; a prerelease sorts *below* its release.

## The Revit year is a separate axis

RAD·kit `0.9.0` for Revit 2025 and RAD·kit `0.9.0` for Revit 2026 are **the same version** built
against different Revit APIs (RV1-D). The year is never encoded in the SemVer — it appears in
package/artefact naming and deploy paths instead (e.g. per-year add-in folders). One release tag
therefore produces one version number and N per-year artefacts.

## NuGet package versions (MV-10, TASK-034)

`RadKit.Revit.SDK` and `RadKit.Revit.SDK.Testing` publish **one package pair per Revit year**.
The package version is year-first, derived centrally in `Directory.Build.props`:

```
PackageVersion = {RevitYear}.{Version}       e.g. 2026.0.9.0
```

so NuGet's four parts map to `{year}.{RadKit major}.{RadKit minor}.{RadKit patch}` — the year
sorts first (mirroring the Nice3point idiom) and the full RAD·kit SemVer follows unchanged.
Notes:

- **NuGet normalises a zero fourth part away**: `2026.0.9.0` is published as `2026.0.9`. A
  patch release re-grows it (`0.9.1` → `2026.0.9.1`). Both forms resolve identically.
- Prerelease tags flow through: `<Version>1.0.0-rc.1</Version>` → `2026.1.0.0-rc.1`.
- The **assembly** version stays year-free (`0.9.0.0` for every year); only the package
  version and artefact names carry the year.
- Pack with `tools/pack-sdk.ps1`; publish via the manually-triggered **"Release (NuGet
  publish)" workflow** (nuget.org Trusted Publishing / OIDC — no stored API key;
  `pack-sdk.ps1 -Publish` with the `NUGET_API_KEY` env var is the CLI fallback). CI validates
  that every year packs cleanly on every push.
- Consumers must add their own `Nice3point.Revit.Api.*` references for their Revit year —
  the SDK's Revit references are deliberately non-transitive (`PrivateAssets="all"`,
  see `.claude/rules/testing.md`). A module project (`<RadKitModule>true</RadKitModule>`) gets
  a build error if they are missing or for the wrong year — [module-csproj.md](module-csproj.md).
- The SDK package also carries the module build plumbing (`build/`) and bakes its Revit year
  into `build/RadKit.Revit.SDK.Year.props`, so the package year IS the module's deploy year.

## Module manifests

- `version:` in `module.huml` is the **module's own** version — display/updater metadata, not a
  gate. Make it a semantic version (`1.2.0`; short forms such as `1.2` are read as `1.2.0`): anything else loads,
  with a warning naming the module, but update checks cannot compare it and skip the module (TASK-189).
- `min-core-version:` is a compatibility gate enforced at module load (TASK-062): the module
  goes to Error state when the installed Core is older, with a message naming both versions. Use
  the lowest Core your module actually requires (e.g. `"0.9.0"`), not the latest you happened to
  build against. It must be at least the **major.minor** of the `RadKit.Revit.SDK` package you
  compile against (SDK `2026.0.9.x` → `"0.9.0"` or higher), because a Core with an older minor
  cannot bind it; the build warns `RADKIT004` when it is lower (TASK-188). Accepted forms: `major[.minor[.patch]][-prerelease]` — short forms like `"1.0"`
  normalise to `1.0.0`; a malformed value is a load error (a compatibility gate that cannot be
  read must not be silently ignored).
- `min-revit-version:` / `max-revit-version:` gate on the running Revit year (TASK-079).
- The module assembly's compiled RevitAPI major must equal the running year − 2000 (TASK-127): a
  2026 build copied into Revit 2025's Modules folder lands in Error even when the manifest allows
  both years. Modules with no RevitAPI reference are not checked.
- The module assembly's compiled `RadKit.Revit.SDK` reference must not be newer than the SDK Core loaded
  (TASK-125): a module built on SDK 0.10 lands in Error on a RAD·kit with SDK 0.9, with
  `Module assembly '{file}' is built against RadKit.Revit.SDK 0.10; this RAD·kit has SDK 0.9. Install a build of
  the module for RAD·kit 0.9, or update RAD·kit.` An equal or older reference binds to Core's copy and passes, an
  older major included: a module built on SDK 0.9.1 loads on RAD·kit 1.0 (TASK-131), because the API freeze keeps
  what it uses ([compatibility.md](compatibility.md)).
  If a bind of the SDK still fails at activation (a private dependency built on a newer SDK), the Error names the
  SDK and both versions where known instead of the binder's text.
- Both assembly checks also run before an update or an Add from zip file install is staged, before an in-session apply
  unloads anything, and when a staged copy is applied at start-up (TASK-142, TASK-168, TASK-125), so a build that
  would not load never replaces the installed version.
