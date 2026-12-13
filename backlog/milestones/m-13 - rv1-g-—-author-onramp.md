---
id: m-13
title: "RV1-G — Author Onramp"
---

## Description

Route-to-v1 milestone G: a module author goes from the template to a working, tested, deployed and packaged module in under ten minutes, with an in-session rebuild-and-reload loop, guided by a template that owns all plumbing and an AGENTS.md that states the rules (docs/audit/2026-12/00-v1-definition.md: Must V1-18, V1-21, V1-22, V1-24, V1-40; Should V1-23, V1-25, V1-49).

Delivered: shared module build plumbing in the SDK package (TASK-084); radkit-module-pyrevit-tools migrated to it (TASK-121). SDK and SDK.Testing are listed on nuget.org per Revit year (TASK-034, delivered under RV1-E; 0.9.1 per TASK-121 notes).

Remaining Must-v1: the module template, shipped as the dotnet new package RadKit.Revit.Templates (decision-013), for every supported Revit year (2025, 2026 and 2027; decision-004) with headless and in-Revit tests, deploy and pack (V1-21, TASK-035); the module AGENTS.md shipped in the template (V1-22); a per-year packaging command that includes private dependencies (V1-18, TASK-126 plus a packaging task); the module load-context change that lets a module keep private the System.* and Microsoft.* packages the Default ALC cannot serve (decision-014); an in-Revit test harness that module repositories can reuse; author documents: 0-to-1, manifest reference, packaging and publishing, testing (V1-40, TASK-085).

Should-v1: the repository AGENTS.md (V1-23); the RADKIT004 build check, typed settings and Choose/Pick dialogs (V1-25: the RADKIT004 task split from TASK-125, TASK-086, TASK-087; these add SDK surface, so they land before the 1.0.0 API baseline or wait for 1.1); SDK author ergonomics, including a helper beside OnRevitStartup(object) (decision-015), and the SDK contract semantics decided before the freeze; sample modules fit to teach, dev-loop seams and a correct ribbon hot reload; dev-loop recovery from the Error state (V1-49, TASK-105); dev deploy without orphaned files (TASK-112); the in-Revit-only SDK.Testing fakes proved before the freeze (TASK-045).

Tracked elsewhere: the SDK-reference gate at load and stage (V1-05, TASK-125) in RV1-F.

Closes in P4, once the release-candidate record holds the template's timed first-button run and the module AGENTS.md check, and the author documents are final (docs/audit/2026-12/06-roadmap.md §2).
