---
id: TASK-046
title: Authenticode-sign RadKit.Revit.Core so the integration harness runs unattended
status: Done
assignee:
  - Claude (RV1-E delivery)
created_date: '2026-06-23 07:04'
updated_date: '2026-07-04 22:26'
labels: []
milestone: m-18
dependencies: []
references:
  - docs/conventions/integration-testing.md
  - .claude/rules/testing.md
  - src/RadKit.Revit.Core/RadKit.Revit.Core.csproj
  - plans/route-to-v1/03-multi-version-and-deployment.md
priority: medium
ordinal: 48000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** RAD·kit ships unsigned, so Revit 2025+ shows a modal "the publisher of this add-in could not be verified" dialog at startup. The in-Revit integration harness (TASK-025/026) then **hangs** in an unattended run (all tests report the ricaun 10-minute "Timeout") until someone clicks "Always Load". Writing Revit's per-add-in trust to the registry (`HKCU\…\Autodesk Revit 2026\CodeSigning\<ClientId>=1`) was tried under TASK-026 and **does not** suppress the prompt; it was removed. Per-add-in "Always Load" also does not persist reliably across the `NUnit.Close` hard-kill / a Core rebuild.

**Outcome:** `RadKit.Revit.Core.dll` (and any other RAD·kit add-in DLLs Revit verifies) are Authenticode-signed so Revit loads them without the security prompt, letting `pwsh tools/run-integration-tests.ps1` run with no manual interaction.

**Handoff context:** Requires a code-signing certificate (user-supplied). Touch points: the build/deploy (sign on build or post-build before the `DeployAddin` copy in `src/RadKit.Revit.Core/RadKit.Revit.Core.csproj`), and the known-limitation notes in `docs/conventions/integration-testing.md` + `.claude/rules/testing.md` (remove the "click Always Load" caveat once signing lands). Background captured in TASK-026.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 RadKit.Revit.Core.dll is Authenticode-signed as part of the build/deploy with a configurable certificate (path/thumbprint not hard-coded)
- [x] #2 Launching Revit 2026 with the RAD·kit add-in shows no unsigned-add-in security prompt
- [x] #3 pwsh tools/run-integration-tests.ps1 completes with no manual click on a machine where the signing cert is trusted
- [x] #4 The 'click Always Load' known-limitation notes in docs/conventions/integration-testing.md and .claude/rules/testing.md are updated to reflect the signed state
- [x] #5 Signing is skipped gracefully (build still succeeds, with a warning) when no certificate is configured, so unsigned local dev builds are unaffected
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
## Plan (RV1-E delivery, 2026-07-04)

1. **Signing target in the build** — a `SignRadKitAssembly` target in `RadKit.Revit.Core.csproj` (AfterTargets=Build, BeforeTargets=GenerateAddinManifest/DeployAddin so the deployed+packaged copy is the signed one). Keyed off optional properties/env: `RadKitSigningThumbprint` (cert-store signing) or `RadKitSigningCertPath`+`RadKitSigningCertPassword` (PFX), plus `RadKitTimestampUrl` (default DigiCert). When neither is set → skip silently at normal verbosity except a single low-importance message (AC#5: unsigned dev builds unaffected, build still green).
2. Use `signtool.exe` located from the Windows SDK (vswhere/known paths) — or prefer `sign` via PowerShell `Set-AuthenticodeSignature`? Decision: `signtool` if locatable, else fail with clear message *only when signing was requested*.
3. **Test with a throwaway self-signed cert** (New-SelfSignedCertificate → sign → verify signature status = "signed, untrusted root"). This proves the plumbing end-to-end without a real cert (AC#1, #5 automated).
4. **Docs**: update the "click Always Load" known-limitation notes in docs/conventions/integration-testing.md + .claude/rules/testing.md to reference the signing hook and its current status (plumbing present, cert pending). AC#4 partially — full rewording once a real cert exists.
5. **Spike note** (in task notes + docs): OSS cert options — Azure Trusted Signing (~$9.99/mo, needs identity validation), SignPath.io free OSS tier, classic OV cert. Recommendation recorded for the user.
6. **User actions logged to doc-005**: acquire/choose a certificate; once trusted cert configured, verify AC#2 (no Revit prompt) + AC#3 (unattended integration run).

ACs #2/#3 are cert-blocked (user-supplied) — the task's automatable surface is #1/#5 + docs; remainder goes to doc-005 pending-user-actions.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Route-to-V1 register: MV-07. Scope is broader than the unattended integration harness: signing kills the trust prompt on every fresh install (the first impression of any public release) and is the prerequisite trust story for the updater (TASK-095 depends on this). Spike OSS-friendly cert options (Azure Trusted Signing, SignPath for OSS) as part of this task.

2026-07-04 (RV1-E delivery): plumbing complete + verified. `SignRadKitAssembly` target (Core csproj) runs after Build, BEFORE GenerateAddinManifest/DeployAddin so the deployed DLL is the signed one; config via RadKitSigningThumbprint or RadKitSigningCertPath (+ RADKIT_SIGN_PFX_PASSWORD env var — password never on a command line); mechanism in tools/sign-radkit.ps1 (Set-AuthenticodeSignature — no Windows SDK signtool dependency; single seam to swap for Azure Trusted Signing later). No cert → Debug silent, Release warns once, build green (AC#5 verified). AC#1 verified end-to-end with a throwaway self-signed cert (thumbprint AND pfx paths; cert deleted after; unsigned Debug redeployed). AC#4: both docs updated to describe the signed path + remaining caveat. ACs #2/#3 are BLOCKED on a user-supplied trusted certificate — options + recommendation (SignPath OSS first) recorded in doc-005 §2. Rules: build.md 'Authenticode signing' section; testing.md unsigned-prompt section updated.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Delivered in two stages during RV1-E. **Plumbing:** `SignRadKitAssembly` target (Core csproj) signs `$(TargetPath)` after Build, before GenerateAddinManifest/DeployAddin — configured via `RadKitSigningThumbprint` (cert store) or `RadKitSigningCertPath` + `RADKIT_SIGN_PFX_PASSWORD` env var; `RadKitTimestampUrl=none` skips per-build network timestamping (script `-NoTimestamp`). No cert → Debug silent, Release warns once, build green (AC#5). Mechanism isolated in `tools/sign-radkit.ps1` (`Set-AuthenticodeSignature`; single seam for a future Azure Trusted Signing/signtool swap).

**Interim dev-machine trust (user decision 2026-07-04 — OSS cert application premature until the project has web presence):** self-signed code-signing cert `396D6EE647892DD948585AE25D01950167E622FE` (non-exportable key, 3-year validity, CurrentUser\My) trusted in CurrentUser Root + TrustedPublisher; public copy at `%APPDATA%\RadKit\dev-signing.cer`; user-level env vars `RadKitSigningThumbprint` + `RadKitTimestampUrl=none` so every build signs automatically (restart pre-existing IDE processes to pick them up).

**Verification:** deployed `RadKit.Revit.Core.dll` signature Status=Valid (AC#1); Revit 2026 launched by the integration harness with NO unverified-publisher prompt (AC#2); `pwsh tools/run-integration-tests.ps1` ran **unattended, 11/11 passed, zero clicks** (AC#3 — the task's headline outcome). Docs updated: integration-testing.md + rules testing.md/build.md (AC#4).

**Remaining scope split out:** the PUBLIC release trust story (cert that chains on end-user machines) → TASK-114 (m-4), gated on the project gaining web presence for a SignPath OSS application.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
