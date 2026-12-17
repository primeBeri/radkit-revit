---
id: TASK-114
title: >-
  Sign release Bootstrap and Core with a publicly trusted certificate (after
  1.0)
status: To Do
assignee: []
created_date: '2026-07-04T22:25:00Z'
updated_date: '2026-12-17T00:26:45Z'
labels:
  - release
  - signing
  - post-v1
milestone: m-21
dependencies:
  - TASK-378
priority: medium
ordinal: 90100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Post-v1 by decision-003: 1.0 ships unsigned, and development and testing keep the self-signed certificate plumbing (radkit.signing.local.props). V1-04 is downgraded to Post-v1. Signing plumbing is done (TASK-046), but only a locally trusted self-signed certificate exists (doc-005), so end-user machines show Revit's "publisher could not be verified" prompt (docs/installation.md:23-24); the 1.0 user documents and release notes explain that prompt and the "Always Load" choice. Revit checks the .addin entry assembly, RadKit.Revit.Bootstrap.dll, so Bootstrap must be signed as well as Core (.claude/rules/build.md:66-68). Core self-update never replaces the Bootstrap (src/RadKit.Revit.Bootstrap/CoreStagedUpdate.cs:35-36, :134-141), so 1.x users get a signed Bootstrap only through a bundle reinstall.

Route after 1.0 (decision-003): SignPath Foundation (free) once the repository is public (decision-002), or sponsored commercial signing. The alternatives and their costs are in doc-005 and decision-003: Azure Artifact Signing (formerly Trusted Signing) needs organisation validation, costs about US$9.99/month and suits CI (it needs the signtool dlib route in tools/sign-radkit.ps1, the single signing seam); Certum OSS signs only on a local hardware token. The RadKit.* NuGet prefix reservation (V1-26) is a separate task (TASK-151).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 On a clean VM with no dev certificate, the release bundle loads on every supported Revit year without the unverified-publisher prompt.
- [ ] #2 The release workflow (TASK-128) signs from secret-based configuration with no secret in logs. For a hardware-token route, the local signing step is documented and the workflow verifies signatures before publishing.
- [ ] #3 The signing route is recorded in docs/decisions.
- [ ] #4 Bootstrap, Core and every other first-party DLL in the release bundle carry a timestamped signature that chains to a publicly trusted root (signtool verify /pa passes).
- [ ] #5 docs/installation.md (the unsigned caveat and the "Always Load" step) and doc-005 are updated, and the upgrade notes say that users of an unsigned 1.x reinstall the bundle to get the signed Bootstrap.
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Owner decision (2026-12-17): defer the SignPath Foundation application. It asks for web findability, download links and reputation (coverage, posts), which RAD·kit lacks today: 'RAD·kit' searches return Cisco's RADKit. TASK-378 builds that presence after 1.0; apply once it is Done.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-07-05 09:24

---

2026-07-05: the user published RadKit.Revit.SDK + RadKit.Revit.SDK.Testing (2025.0.9 + 2026.0.9) to nuget.org as UNLISTED packages — both exact IDs are now permanently owned (verified via flat-container index). When this task runs (project going public), also: (1) re-list the packages, (2) apply for nuget.org **Package ID Prefix Reservation** for `RadKit.*` — exact-ID ownership does NOT protect the prefix, and the application's judgement-based criteria (identifiable owner, meaningful public package set) are best met at the same web-presence milestone as the signing cert.

---

created: 2026-12-07T09:12:50Z

---

P0b backlog rewrite (2026-12 audit): rescope to post-1.0 public signing, m-4 -> m-21. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-003, decision-001, decision-002, decision-004.

---
<!-- COMMENTS:END -->
