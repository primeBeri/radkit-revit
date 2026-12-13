# Report 03 — Multi-Revit-Version Support & Deployment

**Series:** Route to V1 · [Executive summary](00-executive-summary.md)
**Maintainer's questions:** how to support Revit 2025+ (multiple API/.NET versions); ApplicationPlugins vs Revit Addins; per-user vs all-user installs; the "slightly flawed" module structure.

---

## 1. Platform reality (verified July 2026 — this reshapes the spec's plan)

| Revit | Runtime | Notes |
|---|---|---|
| 2025 | .NET 8 | First .NET-Core Revit |
| 2026 | .NET 8 | The spec's ".NET 9" assumption never happened |
| 2027 | .NET 10 | New explicit add-in isolation model (`PublicAssemblies`, `ClientIdDependency`, `ContextNameDependency` in `.addin`); all-user Addins folder moves `ProgramData` → `Program Files` (admin-only) |
| 2025/2026 retrofit | .NET 10 preview | Autodesk preview-testing, driven by .NET 8 EOL (Nov 2026) |

Consequences: **supporting 2025+2026 needs one TFM (`net8.0-windows`) and two API-reference sets** — a per-year build *configuration* matrix, not TFM multi-targeting. TFM multi-targeting only enters with 2027 (`net10.0-windows`). And the 2027 isolation model + Autodesk's own retrofit plans mean the loader/ALC design should be re-assessed against 2027 as a scheduled decision point (~Q4 2026), not discovered late (PV-12).

## 2. What breaks today (verified findings)

### Side-by-side 2025+2026 actively clashes — not merely unsupported

- **Shadow copies:** root is `%TEMP%\RadKit\ShadowCopy` (no year), and `CleanStale()` deletes **every** subdirectory at each Core startup (`ShadowCopyHelper.cs:13,48-64`). Launch a second Revit version and it wipes the first's in-use copies (loaded DLLs survive via file locks — the per-dir catch swallows the error — but unlocked assets in those dirs do not).
- **Config:** one `config.huml` at `%APPDATA%\RadKit\Revit\` whose generated default hardcodes `…\Revit\2026\Modules` as a literal (`ConfigLoader.cs:19-21,53`) — a 2025 host would scan 2026's modules dir.
- **Disabled-modules list and per-module data dirs** are also un-year-scoped (`DisabledModulesStore.cs:16-18`, `RadKitServiceProvider.cs:33-35`).

### Compatibility fields are decorative

- `min-revit-version`/`max-revit-version` are deserialized and never checked; nothing reads `application.VersionNumber` for gating (**MV-05**). The ALC whitelist then happily rebinds a 2026-built module against 2025's `RevitAPI` — failure surfaces as a `MissingMethodException` deep inside a command, not a clear load-time Error.
- `min-core-version` is likewise unenforced (task-062), and **cannot** be enforced: no project sets any `<Version>`, so Core is `1.0.0.0` (**MV-04**, also a hard prerequisite for the updater — report 04).

### The dependency surface invites classic Revit DLL-hell

`DeployAddin` copies **all** `*.dll` beside `RadKit.Revit.Core.dll` into `Addins\{year}\` — Serilog + sinks, Huml.Net, Material.Icons(.WPF), Nice3point.* — all loading into Revit's **default** context (`RadKit.Revit.Core.csproj:75-88`). Any co-installed add-in shipping a different Serilog/Huml.Net wins or loses the first-load race process-wide. RadKit isolates its *modules*' dependencies meticulously and leaves its *own* exposed. Nice3point's Toolkit ships an add-in isolation mechanism RadKit doesn't use (`App : ExternalApplication` is used for boilerplate only). *(MV-11, assess with MV-02 — and note Revit 2027's native isolation model may solve this platform-side; don't over-invest just before the platform changes.)*

### Other verified deployment findings

- Single hand-written `RadKit.addin` copied per year — no per-year generation (**folds into MV-02**).
- Unsigned Core ⇒ modal "publisher could not be verified" on every fresh install; blocks unattended/CI runs (**MV-07** = task-046).
- `AdWindowsBridge` reflects 2026-specific internal field names with no version guard (**MV-08** = task-038).
- Integration harness pinned to 2026 by the API reference and a literal `"2026"` assertion (**PV-10**; parameterise with MV-02).
- Host-assembly hygiene is delete-after-copy rather than never-copy (`RadKit.Revit.Core.csproj:77-82`) — fragile at exactly the point that matters for a clean install (**fold into MV-02/09**).
- No installer, no `PackageContents.xml`, no all-user path anywhere in the repo — the only deploy is the dev post-build (**MV-09**).

## 3. Recommendations

### MV-01 · Adopt Nice3point.Revit.Api NuGet reference packages (keystone, do first)

Replace the raw `$(RevitDir)` HintPath references with `Nice3point.Revit.Api.RevitAPI` / `.RevitAPIUI` / `.AdWindows`, versioned `$(RevitVersion).*`. These are per-year reference assemblies on NuGet (2025/2026/2027 lines, widely used in the Revit OSS community). This single move:

- removes the local-Revit-install requirement for **building** (a fresh clone compiles anywhere);
- unlocks **hosted CI** (QC-13) — restore, build, run all 180 headless tests on `windows-latest`;
- makes the per-year matrix (MV-02) a package-version switch instead of a filesystem convention;
- fixes the README onboarding friction honestly.

Runtime behaviour is unchanged (reference-only assemblies; Revit still provides the real ones). Keep `RevitDir` solely for the deploy/integration-test targets. Effort M, risk LOW.

### MV-02 · Per-year build configurations + per-year artefacts

Adopt the community-standard pattern (Nice3point templates): solution configurations `Release R25` / `Release R26` (+ Debug variants) setting `RevitVersion` 2025/2026, `DefineConstants` `REVIT2025`/`REVIT2026`, package versions `$(RevitVersion).*`, output `bin\{config}\`, and per-year `.addin` emission + deploy (`Addins\2025\`, `Addins\2026\`). Same `net8.0-windows` TFM for both today; the structure accepts `net10.0-windows` for 2027 later. Pin Nice3point.Toolkit per configuration (2025.x vs 2026.x). Includes: templated `.addin` generation, never-copy host assemblies (replace the delete-after-copy), parameterise the integration harness year and the smoke-test assertion. Effort L. This is the milestone that makes "Revit 2025+" true.

### MV-03 · Year-scope all runtime state

Derive the year **at runtime** from `application.VersionNumber` (not a baked literal):

- Shadow root → `%TEMP%\RadKit\ShadowCopy\{year}\`; `CleanStale` scopes to its own year's subtree.
- Modules dir default → resolve `%APPDATA%\RadKit\Revit\{year}\Modules` at load time (support a `{year}` token in `config.huml` so one shared config file remains valid for both hosts).
- Disabled store → year-scoped (recommended: module sets differ per year; note the trade-off that disabling becomes per-year — document it). Do together with the TASK-043 seam so it finally becomes testable (QC-19).
- Per-module data dirs → `…\Revit\{year}\Data\{id}` **or** deliberately keep shared so user settings survive a Revit upgrade — decide and document; recommended: keep data shared, scope everything else.

Effort M. One-time migration note for existing installs.

### MV-04/05/06 · Versioning & gates (small, high leverage)

Central `<Version>` in `Directory.Build.props` (recommend `0.9.x` pre-V1 → `1.0.0` at release); surface Core's version in About and a constant; SemVer compare helper; enforce `min/max-revit-version` and `min-core-version` in `LoadModule` with clear Error messages naming both sides. All headless-testable. Effort S each.

### MV-07 · Code signing (task-046)

Authenticode-sign Core before the updater ships (report 04's trust story depends on it) and before any public release (the trust prompt is the first impression). `signtool` post-build keyed off an optional cert config — skip gracefully when absent. OSS cert options (Azure Trusted Signing, SignPath for OSS) are worth a short spike. Effort M.

### MV-09 · Distribution artefact: per-user ApplicationPlugins bundle

**Recommendation: per-user install, packaged as an ApplicationPlugins `.bundle`, delivered by a lightweight installer/updater — not an MSI, not all-user, for V1.**

Reasoning on the two axes you asked about:

- **Per-user vs all-user.** Self-update (a V1 goal) requires the install location to be writable without elevation — that rules out all-user locations (`ProgramData` today, **`Program Files` from 2027**, both admin-managed). pyRevit itself defaults to per-user for the same reason. Enterprise all-user rollout remains possible later via IT-managed deployment of the same bundle to `ProgramData\Autodesk\ApplicationPlugins` with updates disabled (PV-11 documents this path; config seeding post-V1).
- **ApplicationPlugins vs Addins.** A `.bundle` with `PackageContents.xml` declares **one artefact serving multiple Revit years** (`<Components>` with per-year `RevitPlatform`/`SeriesMin/Max` gating, each pointing at the R25/R26 output from MV-02) and installs to a single folder (`%APPDATA%\Autodesk\ApplicationPlugins\RADkit.bundle`). That collapses the per-year copy problem, is the format an eventual Autodesk-App-Store listing needs anyway, and gives the updater exactly one directory to own. The raw `Addins\{year}` copy remains the **developer** loop (fast, post-build) — the bundle is the **release** artefact.

Effort L (bundle layout, PackageContents.xml, packaging script/CI step, install/uninstall doc). Modules stay in `%APPDATA%\RadKit\Revit\{year}\Modules` — per-user, updater-writable, year-scoped by MV-03; distribute as `{id}-{version}-revit{year}.zip` per the spec's naming.

### MV-10 · Publish the SDK to NuGet

Modules today must `ProjectReference` the SDK by path — impossible for third-party authors and for the PY-01 template. Pack `RadKit.Revit.SDK` + `RadKit.Revit.SDK.Testing` per year (mirror the Nice3point versioning idiom: `2026.0.x`), publish on release. Effort M. (The SDK referencing RevitAPI is fine once MV-01 makes those refs NuGet-resolvable.)

## 4. V1 / post-V1 split

**V1:** MV-01…MV-10 (MV-08 = task-038; MV-11 assess-only alongside MV-02).
**Post-V1:** PV-10 (integration matrix runs), PV-11 (enterprise all-user productisation, config seeding), PV-12 (Revit 2027 / .NET 10 target + isolation-model assessment — calendar it for when the 2027 SDK is stable and the 2025/2026 .NET 10 retrofit lands).

## 5. Suggested backlog conversion

| Register ID | Suggested task title | Milestone | Effort |
|---|---|---|---|
| MV-01 | Replace Revit HintPath references with Nice3point.Revit.Api packages | RV1-D | M |
| MV-02 | R25/R26 build configurations, per-year .addin generation + deploy, harness parameterisation | RV1-D | L |
| MV-03 | Year-scope shadow root, modules dir, disabled store; decide data-dir policy | RV1-D | M |
| MV-04 | Central `<Version>`, Core version surface, SemVer helper | RV1-C | S |
| MV-05 | Enforce min/max-revit-version at load (+ tests) | RV1-C | S |
| MV-06 | Enforce min-core-version at load (= task-062) | RV1-C | S |
| MV-07 | Authenticode signing step (= task-046) | RV1-E | M |
| MV-08 | Version-guard AdWindows reflection (= task-038) | RV1-D | M |
| MV-09 | ApplicationPlugins bundle + PackageContents.xml release artefact | RV1-E | L |
| MV-10 | Pack & publish SDK + SDK.Testing NuGet per year | RV1-E | M |
| MV-11 | Assess Core dependency isolation (Toolkit isolation vs 2027 native model) | RV1-D (spike) | S–M |
