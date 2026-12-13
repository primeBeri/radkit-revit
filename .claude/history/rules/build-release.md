# History: .claude/rules/build-release.md

## Target-override direction corrected
- **Date / task:** 2026-12-09 · TASK-131 (Production Readiness re-check)
- **Rule now:** "Keep the target named `RadKitDeployModule`": a same-named target in a consuming csproj is
  silently replaced by the package's; one in `Directory.Build.targets` replaces the package's.
- **Why:** the earlier wording said a same-named csproj target "would silently override" the package's. MSBuild
  keeps the last definition of a target, and package `build/*.targets` import after the project body (through
  `nuget.g.targets`) but before `Directory.Build.targets`, so the direction was backwards for the csproj case.
  The advice (don't reuse the name) was right either way.
- **Evidence:** MSBuild's last-definition-wins rule; TASK-184 measured package targets importing before
  `Directory.Build.targets`.
- **Rejected:** —
- **Superseded entries:** —

## Never pack a local feed under a published version
- **Date / task:** 2026-12-09 · TASK-131
- **Rule now:** the "Never pack a local or spike feed under a published version number" bullet.
- **Why:** TASK-184's spike packed SDK and SDK.Testing as 0.9.1 (and 2027.0.9.1) into a scratch feed; the global
  NuGet cache then served those copies for every later restore of 0.9.1, in place of nuget.org's. Found by the
  TASK-131 review from each package's `.nupkg.metadata` source; the six folders were deleted.
- **Evidence:** `%USERPROFILE%\.nuget\packages\radkit.revit.sdk.testing\2026.0.9.1\.nupkg.metadata` named the scratch feed.
- **Rejected:** —
- **Superseded entries:** —

## Hand an Exec'd child build its paths through the environment
- **Date / task:** 2026-12-09 · TASK-182
- **Rule now:** the "A path an `<Exec>` hands to a child build goes in `EnvironmentVariables`" bullet.
- **Why:** RadKitPack runs one `dotnet build` per year. Its output folder (default: under the project folder) went
  on the command line as `"-p:RadKitPackageOutputPath=..."`. MSBuild splits `-p:` values on `,` and `;` despite
  the shell quotes (MSB1006 for `C:\Users\Name, Surname\...`). Quoting inside the value (`\"...\"`) fixed that but
  broke `&`: Exec runs a .cmd file, cmd does not treat `\` as an escape, so `\"` closed cmd's quoted span and `&`
  split the command after a first build had written a zip to a truncated path.
- **Evidence:** Production Readiness Pass 1 and its re-review reproduced both in scratch MSBuild projects;
  `Test-ModulePack.ps1` packs into `radkit pack, R&D {guid}` and failed on each earlier form.
- **Rejected:** inner `\"` quoting (breaks `&`, `^`, `%VAR%`).
- **Superseded entries:** —

## A pack never ships the build machine's paths
- **Date / task:** 2026-12-11 · TASK-280
- **Rule now:** the "A pack never ships the build machine's paths" bullet, and the bundle's "Build it with
  `-p:ContinuousIntegrationBuild=true --no-incremental`" bullet.
- **Why:** AlphaModule's 2026 zip held the user-profile path twice: the DLL's CodeView entry (`obj\…\AlphaModule.pdb`)
  and the PDB's SourceLink map, keyed by the local git root. A module release built on an author's machine, or on a
  runner under a user profile, published that user's name and folder layout.
  - **Set in the targets, not the props:** the outer `-p:` never reaches `RadKitPack`'s per-year builds (separate
    processes), and `RadKitPackModule` may come from the csproj, which the props evaluate before.
  - **Two checks:** a portable PDB stores each document name as separate parts, so RADKIT011's text scan found the
    leaking PDB only by the user-profile root, never by the project path. `MachinePaths.ps1` reads the documents.
  - **Roots, not a pattern:** the scan's roots are this build's own (project folder, `%USERPROFILE%`). On the CI
    runner `USERPROFILE` is `C:\Windows\ServiceProfiles\NetworkService`, where a `\Users\` pattern passes vacuously.
- **Evidence:**
  - Outside any repository, `-p:ContinuousIntegrationBuild=true` alone left a class library naming its PDB at the local
    `obj` path: deterministic paths map source roots, and none covered the project folder (NuGet's package folders are
    the only ones there). Hence the appended project-folder `PathMap`;
    the compiler takes the first matching mapping, so inside git the source root still wins.
  - An incremental pack over an ordinary build recompiled (the compiler arguments changed); `--no-incremental` makes
    that certain, and RADKIT011 is the backstop.
  - Deploy output was byte-identical with master's targets and the new ones on every year.
  - Production Readiness Pass 1 found three more. A `,` or `=` in the project folder broke every pack (CS8101): the
    compiler splits `/pathmap` on both, so a key doubles them. A helper ProjectReference compiled with local paths,
    since only the module imported the settings; the children's global `ContinuousIntegrationBuild` reaches it.
    A root matched as a bare prefix (`C:\Users\user` in `C:\Users\username\…`), so a separator must follow.
    `Test-ModulePack.ps1`'s helper leg fails without either of the first two fixes.
- **Rejected:** a `\Users\` text pattern (vacuous on CI); setting the properties in the props (they miss a csproj's
  `RadKitPackModule`); relying on the scan alone (blind to PDB documents).
- **Superseded entries:** —
