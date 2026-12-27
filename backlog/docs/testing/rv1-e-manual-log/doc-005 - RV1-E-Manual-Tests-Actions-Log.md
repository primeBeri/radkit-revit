---
labels:
  - route-to-v1
  - testing
  - manual
id: doc-005
title: RV1-E Manual Tests & Actions Log
type: guide
created_date: '2026-07-04 21:03'
updated_date: '2026-07-05 09:47'
---
# RV1-E Manual Tests & Actions Log

Milestone: m-18 (RV1-E — Release Engineering). Tasks: TASK-090 (CI, Done), TASK-046 (signing, **Done**), TASK-034 (NuGet publish, **Done** — unlisted publish 2026-07-05), TASK-093 (bundle, **Done** — user smoke passed 2026-07-05), TASK-110 (R25 runtime verification — needs a Revit 2025 install; the milestone's only open task). QC-11 (TASK-070) was already Done pre-milestone.

Every manual action or test the user must perform is logged here, batched so one Revit session / one credential session covers them.

## Pending user actions

### 1. TASK-110 — Revit 2025 runtime verification (needs a Revit 2025 install)

Unchanged from RV1-D (doc-004): R25 deploy smoke, 2025+2026 side-by-side state check, commit a 2025-format `sample.rvt`. New in RV1-E: also smoke the bundle's `Contents/2025` component, and the integration runner now takes `-Configuration 'Debug R25'` (AC#4 was delivered in RV1-E). The 2025 component is otherwise only *structurally* validated (RevitAPI 25.x AssemblyRef confirmed at packaging time).

### 2. Later (with TASK-114 / going public): NuGet ID prefix reservation + re-listing

- The 2026-07-05 unlisted publish claims the two **exact IDs** only. When the project goes public: re-list the packages (nuget.org → package → Manage → Listing) and apply for **Package ID Prefix Reservation** for `RadKit.*` (NuGet.org team application; judgement-based criteria — clearer identification + a meaningful public package set help, so it pairs naturally with the TASK-114 web-presence milestone). Until then, other `RadKit.*` IDs (e.g. a future `RadKit.Revit.Templates`) can be squatted — publish new IDs early if in doubt.

## Completed manual actions

### Dev-machine hygiene complete (2026-07-05, user)

The stale `JetBrains.Annotations.dll` was removed from `%APPDATA%\Autodesk\Revit\Addins\2026\` (the TASK-112 interim step). The systematic fix (deploy orphan handling) remains TASK-112, recommended to ride RV1-F.

### Pull requests merged (2026-07-05, user)

- PR #6 (`rv1-e` → `master`, the milestone branch) merged at 08:54Z.
- PR #7 (`rv1-e-trusted-publishing`, the Trusted Publishing release workflow) merged the same morning. Note: two bookkeeping commits pushed to that branch after its merge were dropped with the branch deletion and recovered via cherry-pick onto `rv1-e-bookkeeping` (final PR).

### TASK-093 — bundle load smoke PASSED (2026-07-05, user, Revit 2026)

The user installed `RADkit.bundle` into `%APPDATA%\Autodesk\ApplicationPlugins` and confirmed it works — RAD·kit loads from the bundle in Revit 2026 (AC#1, 2026 half; the 2025 half rides TASK-110). This also exercised the Wpf.Ui fresh-install fix on a bundle-only load. TASK-093 is Done.

### TASK-034 — first NuGet publish, unlisted (2026-07-05)

The user published both packages to nuget.org and unlisted them: `RadKit.Revit.SDK` and `RadKit.Revit.SDK.Testing`, versions **2025.0.9 + 2026.0.9** (verified via the flat-container index). Effect:

- Both **exact package IDs are permanently owned** by the user's account — unlisting hides them from search/browse but the IDs cannot be taken by anyone else, and they remain restorable by exact ID+version (the third-party consumption path works from nuget.org already).
- **The `RadKit.*` prefix is NOT reserved** — that needs the separate Package ID Prefix Reservation application (see pending action 2). Exact-ID squatting protection achieved; prefix protection deferred with TASK-114.

### Trusted Publishing setup reference (for future publishes)

The `Release (NuGet publish)` workflow (`.github/workflows/release.yml`) publishes via nuget.org **Trusted Publishing** (OIDC → 1-hour single-use key; no stored secret). One-time setup if not already done:
1. nuget.org → username → **Trusted Publishing** → add policy: Owner `primeBeri`, Repository `radkit-revit`, Workflow File `release.yml`, Environment empty. (A new policy can start "temporarily active" for 7 days; it locks in after the first successful publish.)
2. GitHub repo secret **`NUGET_USER`** = nuget.org profile username.
3. Actions → *Release (NuGet publish)* → Run workflow (`--skip-duplicate` makes re-runs safe).
CLI fallback: `$env:NUGET_API_KEY = '<key>'; pwsh tools/pack-sdk.ps1 -Publish`.

### TASK-046 — dev-machine code signing via locally-trusted self-signed cert (2026-07-04)

**User decision:** an OSS certificate application (SignPath.io) is premature until the project has more web presence — the public release cert is now TASK-114 (m-4). Interim, the dev machine signs everything with a self-signed cert:

- Cert `396D6EE647892DD948585AE25D01950167E622FE` — `CN=RAD-kit Dev Code Signing (self-signed)`, non-exportable key, 3-year validity, in CurrentUser\My; public copy at `%APPDATA%\RadKit\dev-signing.cer`; trusted in CurrentUser **Root** (via `certutil -user -addstore`) + **TrustedPublisher**.
- **Config carrier: `radkit.signing.local.props`** (git-ignored, repo root, imported by Directory.Build.props) with `RadKitSigningThumbprint` + `RadKitTimestampUrl=none`. It was initially user-level env vars, which **failed in practice** — the user's already-open shell rebuilt Core unsigned and redeployed it, and the prompt came back. The props file works in every shell/IDE, no restarts.
- **Verified twice:** deployed Core.dll `Status=Valid`; integration suite ran **unattended — 11/11 passed, zero clicks, no publisher prompt** — first via env vars in a fresh shell, then again after the props-file switch from a clean-environment shell (TASK-046 ACs #2/#3).
- Scope note: this trust exists only on this machine. Distribution builds for other machines are still effectively unsigned → TASK-114.
- The user-level env vars `RadKitSigningThumbprint`/`RadKitTimestampUrl` are now redundant (props file wins the same values; explicit env/`/p:` still overrides) — harmless to leave, safe to delete.

**Public cert options for TASK-114 (when web presence exists):**

| Option                        | Cost                  | Notes                                                                                                        |
| ----------------------------- | --------------------- | ------------------------------------------------------------------------------------------------------------ |
| **SignPath.io OSS programme** | Free                  | Needs an established OSS project (the web-presence gate). GitHub Actions integration.                        |
| **Azure Trusted Signing**     | ~US$9.99/month        | Individual identity validation; CI-friendly; needs the signtool-dlib route — extend `tools/sign-radkit.ps1`. |
| **Certum Open Source cert**   | ~€69/yr + card reader | Key on smartcard; works with the existing thumbprint path as-is.                                             |

## Automated verification performed (no user action needed)

### TASK-090 (CI) — 2026-07-04

- Local dry-run of every CI command: locked restore both years, `Release R25`/`Release R26` solution builds (0 warnings), headless suite **351/351 per year**, sample-module locked restore + builds, `dotnet format --verify-no-changes` exit 0.
- First hosted run green: <https://github.com/primeBeri/radkit-revit/actions/runs/28719680605> (R25 matrix, R26 matrix, format). Actions bumped to `checkout@v7` / `setup-dotnet@v5` after Node-20 deprecation annotations. Final run (with pack + bundle jobs): 4/4 jobs green.

### TASK-046 (signing) — 2026-07-04

- No cert: Debug silent; `Release R26` warns once ("Release build is UNSIGNED") and stays green (AC#5).
- Plumbing proven with a throwaway self-signed cert (thumbprint + PFX/`RADKIT_SIGN_PFX_PASSWORD` paths), then the real dev cert (see Completed manual actions): deployed DLL `Status=Valid`, **integration suite 11/11 unattended, zero clicks — twice** (env-var route, then props-file route from a clean environment) (ACs #1–#3).

### TASK-034 (NuGet packages) — 2026-07-04/05

- All four packages + snupkgs pack (SDK + SDK.Testing × 2025/2026). Nuspec: SDK.Testing → RadKit.Revit.SDK package dependency at same version; no Revit API / Core deps.
- Out-of-repo consumer (module + xunit tests) restored from a local source, built, passed 1/1 with FakeRadKitLogger.
- 2026-07-05: publish path switched to nuget.org **Trusted Publishing** per current nuget.org guidance (`release.yml` workflow, `NuGet/login@v1` OIDC exchange, manual dispatch); `pack-sdk.ps1 -Publish` kept as the documented CLI fallback.
- 2026-07-05: both IDs confirmed live on nuget.org (flat-container index: 2025.0.9 + 2026.0.9 each) after the user's unlisted publish.

### TASK-093 (bundle) — 2026-07-04

- `pwsh tools/pack-bundle.ps1`: both years build, bundle assembles, **automated payload validation passes** — per-year RevitAPI AssemblyRef (25.0.0.0 / 26.0.4.0), no host-assembly leaks, `Wpf.Ui.dll` present — zip produced. CI `bundle` job builds + uploads it per push.
- **Real bug found + fixed:** `Wpf.Ui.dll` never reached any build output (`ExcludeAssets="runtime"` on WPF-UI); dev machine ran on stale pre-flag copies in `Addins\2026`; a fresh install would have crashed on the first WPF-UI control. Now a plain PackageReference + a required-file check in the bundle validation. Headless suite + format + locked restores re-verified green after the change.
