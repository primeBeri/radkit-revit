---
id: m-18
title: "RV1-E — Release Engineering and 1.0 Release"
---

## Description

Route-to-v1 milestone E: a CI-verified, installable 1.0 release on a public GitHub release, behind release gates that the release-candidate record proves on Revit 2025.5, 2026.5 and 2027 (docs/audit/2026-12/00-v1-definition.md; decision-004, decision-010). 1.0 ships unsigned (decision-003), and the repository goes public at the release candidate (decision-002).

Delivered: SDK NuGet publishing (TASK-034), signing plumbing (TASK-046), hosted CI (TASK-090), ApplicationPlugins bundle (TASK-093).

Remaining Must-v1: Revit 2027 in 1.0 (V1-42, decision-004): the spike on native add-in isolation, the .NET 10 runtime and the target framework runs first in P1 (TASK-109), then 2027 support in the build, CI, the bundle and the in-Revit tier (docs/audit/2026-12/06-roadmap.md N-58); one guarded release workflow producing the tag, the NuGet packages and a GitHub release with the bundle and notes (V1-33, TASK-128); the 1.x compatibility promise documented and enforced (V1-27, TASK-131); Revit 2025 runtime verification and the in-Revit tier (V1-01/02/03/24/29, TASK-110); a release-candidate checklist and record on every supported year (V1-30); the minimum point release stated and tested, with the .NET 10 runtime as the floor: 2025.5+, 2026.5+ and 2027 (V1-01, decision-010); release, assets and package URLs resolving anonymously (V1-34, decision-002); a bug-bar query with a tier on every open bug (V1-31); start-up fault isolation (V1-06, with RV1-F); the pre-freeze contract decisions (decision-015, decision-016); a secret and personal-data scan before the repository goes public (TASK-143); the legacy tags v1.0 and v2.0 deleted before going public and before rc.1 (decision-009).

Should-v1: removal of the legacy un-scoped disabled-modules.txt fallback (TASK-111, decision-001); the RadKit.* NuGet prefix reservation (V1-26); Huml.Net stable before the freeze gate, with a recorded waiver as the fallback (V1-32, decision-008); a CI guard that fails on skipped tests (V1-28).

Tracked elsewhere: documentation and legal gates V1-35, V1-37, V1-38, V1-39, V1-41 in RV1-I; author documents V1-40 in RV1-G.

Out of scope: public code signing (V1-04, TASK-114; after 1.0 by decision-003); legacy 0.9.x state migration (V1-43; decision-001); in-Revit tier in CI (TASK-113), MSI or all-user installer (PV-11; route-to-v1 post-V1 item, `plans/route-to-v1/00-executive-summary.md:125`; PV-12 is `:126`).
