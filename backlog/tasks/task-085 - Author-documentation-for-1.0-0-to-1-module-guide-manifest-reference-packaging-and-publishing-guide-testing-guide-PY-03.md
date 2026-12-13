---
id: TASK-085
title: >-
  Author documentation for 1.0: 0-to-1 module guide, manifest reference,
  packaging and publishing guide, testing guide (PY-03)
status: Done
assignee:
  - '@claude'
created_date: '2026-07-02T21:24:00Z'
updated_date: '2026-12-13T02:57:11Z'
labels:
  - route-to-v1
  - docs
  - must-v1
milestone: m-13
dependencies:
  - TASK-035
  - TASK-168
references:
  - plans/route-to-v1/01-pyrevit-intent.md
  - docs/conventions/command-authoring.md
priority: high
ordinal: 40100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-40 (Must-v1). command-authoring.md starts mid-journey and module-csproj.md covers only the csproj. There is no 0-to-1 guide, no reference for module.huml fields, and no guide to packaging and publishing a module. installation.md:63-67 still defers distribution to "once RV1-F lands". Write the author set against the shipped 1.0 behaviour. The README links to the user and admin documents (installation.md, core-config.md, README.md:68-74) belong to the user and admin documents task (TASK-195, V1-39), not this one, and so does the BIM-manager distribution guide (06 CR-03).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 docs/conventions/module-authoring.md walks 0-to-1 from the template: anatomy (csproj with RadKitModule, module.huml, entry class, icons with the _D/_L convention), the GUID/assembly/entry-type coupling and its failure modes, local deploy per year, the first command (linking command-authoring.md), and the rebuild-and-reload loop including recovery from Error.
- [x] #2 A manifest reference page lists every module.huml field with type, default, soft-fail or hard-fail behaviour and the compatibility gates (min/max-revit-version, min-core-version, RevitAPI major, SDK reference). It is checked against ModuleManifest.
- [x] #3 A packaging and publishing guide covers the {id}-{version}-revit{year}.zip naming rule, the packaging command, private dependencies and the names the Default ALC serves (decision-024: the contract assemblies always; Revit's .NET platform whenever Revit's copy is at least as new as the module's, a newer shipped copy serving every reference with a Warning; every other package the module ships, Microsoft.Extensions.* included, private to the module), publishing to a local folder, a UNC share and a GitHub release, and how users install the module the first time.
- [x] #4 An author testing section (headless tier with SDK.Testing fakes, in-Revit tier with ricaun, every supported Revit year) links docs/conventions/testing.md.
- [x] #5 The README Documentation list links every author document. A read-through verifies every path and command against 1.0.
- [x] #6 The packaging and publishing guide covers the author half of publishing: the pack command (TASK-182), the per-year zips, uploading them to a GitHub release, and the id/version rule (TASK-169 AC#3) (04 E-06).
- [x] #7 module-authoring.md states the proxy-slot ceilings (256 command, 64 link, 256 availability) and that module commands always run under Manual transaction mode (03 CQ-43, CQ-46).
- [x] #8 module-authoring.md carries a lifecycle table (03 CQ-23) and documents the lifecycle and Services as shipped, including a null GetService at cold start (03 CQ-41), or as changed by TASK-185 if it has landed; and module version handling as shipped, or per TASK-189 if it has landed.
- [x] #9 IOutputChannel semantics are documented per TASK-186 if decided, otherwise as current behaviour.
- [x] #10 The manifest reference states that `availability:` applies to every command and resource-link leaf, dropdown (pulldown/split-button) items included (TASK-097).
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. docs/conventions/module-manifest.md: every module.huml field (type, default, soft/hard-fail, gates, availability on every command/link leaf incl. dropdown items), with a headless drift test (ModuleManifestReferenceTests) that every settable manifest/ribbon/button property and every enum member appears as its HUML key. 2. docs/conventions/module-publishing.md: pack command and per-year zips ({id}-{version}-revit{year}.zip), private dependencies and the Default ALC's names (decision-024), publishing to a folder, a UNC share and a GitHub release, first install (Install from file / sources). 3. docs/conventions/module-authoring.md: 0-to-1 from the template (anatomy, GUID/assembly/entry-type coupling and failure modes, deploy per year, first command, rebuild-and-reload incl. recovery from Error), proxy-slot ceilings and Manual transaction mode, lifecycle table and Services (null GetService at cold start), version handling (TASK-189), IOutputChannel semantics (TASK-186), author testing section. 4. README Documentation list links every author doc; read-through of paths and commands. Split: two subagents draft 1 and 2; I write 3 and 4 and review both.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
AC#3 rewritten 2026-12-08 (TASK-220): decision-024 supersedes decision-014, so the guide documents the new rule.

TASK-169 (AC#3 for AC#6): the publishing guide must say {id} and {version} in {id}-{version}-revit{year}.zip equal module.huml's id and version, and link docs/conventions/compatibility.md › Asset names (frozen for 1.x). module-naming.md already carries the sentence; reuse it.

Shipped behaviour documented where the audit text predates it: AC#7's link ceiling is 256, not 64 (TASK-238 raised it to match commands); AC#8's 'null GetService at cold start' no longer holds (TASK-185: Core registers its services before any module loads, so GetService resolves from OnLoad on); version handling per TASK-189 (non-SemVer loads with a warning, update checks skip it); IOutputChannel per TASK-186. The manifest page and the publishing guide were drafted by two Sonnet subagents and reviewed by me against the code: fixed the pack command's path (the template has no src/), a csproj anchor, and the Modules button name; confirmed availability values (AvailabilityPreset), the .radkit- id rule, install-from-file timing (new module at next start; installed module now). Link check: every relative link and anchor in README and the three pages resolves. ModuleManifestReferenceTests (2) fails when a field, button type, highlight or availability value is missing from the page (red shown by removing help-url). Triage: the five code-doc disagreements -> draft (Mop-up candidate).

Triage: the code-doc disagreements draft -> TASK-341 (Mop-up, should-v1, low, ordinal 34160).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:45Z

---

P0b backlog rewrite (2026-12 audit): update (adds the manifest reference; 06 AC#6-9; AC#3 replaced). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-014, decision-004.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Three author documents for 1.0, and the README lists every author document.

- docs/conventions/module-authoring.md: the 0-to-1 guide. Template options, a module's anatomy (RadKitModule csproj, module.huml, entry class, _D/_L icons), the guid/assembly/entry-type coupling with the loader's actual messages, per-year deploy, the first command (Manual transactions, availability, the 256/256/256 proxy-slot ceilings, Output semantics), the lifecycle table and Services as shipped (GetService resolves from OnLoad, TASK-185), version handling (TASK-189), keeping a module unloadable, the rebuild-and-reload loop with recovery from Error, the two test tiers, shipping.
- docs/conventions/module-manifest.md: every module.huml field with type, default and hard/soft-fail behaviour, button types, availability on every command and link leaf including dropdown items (TASK-097), dropdown items, and the compatibility gates. ModuleManifestReferenceTests fails when the page misses a field or value.
- docs/conventions/module-publishing.md: RadKitPack and the {id}-{version}-revit{year}.zip contract, what a zip holds and the RADKIT005-011 pack diagnostics, private dependencies and the names the Default ALC serves (decision-024), publishing to a folder, a UNC share and a GitHub release, the template's release workflow, and the first install through Modules > Install from file.
- README: a 'Writing modules' list linking all of them.
<!-- SECTION:FINAL_SUMMARY:END -->
