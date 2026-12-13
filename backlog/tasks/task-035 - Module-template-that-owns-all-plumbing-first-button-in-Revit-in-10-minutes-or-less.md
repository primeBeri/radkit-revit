---
id: TASK-035
title: >-
  Module template that owns all plumbing: first button in Revit in 10 minutes or
  less
status: Done
assignee:
  - '@claude'
created_date: '2026-06-21T21:07:00Z'
updated_date: '2026-12-10T00:55:24Z'
labels:
  - route-to-v1
  - dx
  - template
  - must-v1
milestone: m-13
dependencies:
  - TASK-084
  - TASK-034
  - TASK-181
  - TASK-182
  - TASK-126
references:
  - plans/route-to-v1/01-pyrevit-intent.md
priority: high
ordinal: 30500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-21 (Must-v1): the single highest-leverage author-onramp item (PY-01). Prerequisites are done: SDK and SDK.Testing are on nuget.org per Revit year (TASK-034, TASK-121), and module build plumbing ships in the SDK package (TASK-084). The form is decided (decision-013): a dotnet new template package, RadKit.Revit.Templates, with the short names radkit-family and radkit-submodule; its source lives in this repository, and it is packed and published with the SDK, its version tracking the SDK. Original estimate: about 2 ideal dev-days; re-estimate for the widened scope.

Template contents: a solution with the module project (RadKitModule=true, a fresh GUID, matched assembly, entry-type and namespace tokens per docs/conventions/module-naming.md); a configuration with a per-year lockfile for every supported Revit year (R25, R26 and R27; decision-004) and global.json; a headless test project (xunit.v3 on MTP, SDK.Testing fakes); an in-Revit test project (ricaun.RevitTest, with its nested global.json for VSTest); one sample RadKitCommandBase command split into a pure functional core and a thin Revit shell; an icons folder; the packaging target (TASK-182, V1-18); a CI workflow for every supported Revit year; a README; and AGENTS.md (TASK-183, V1-22).

A freeze-gate item that lands after the provisional land-or-defer calls brings its own template update (docs/audit/2026-12/06-roadmap.md, D-22).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The template ships as the dotnet new package RadKit.Revit.Templates (decision-013), with the short names radkit-family and radkit-submodule and the parameters in docs/audit/2026-12/05-module-template-and-AGENTS.md §2.4; it is packed and published with the SDK.
- [ ] #2 Smoke-window leg, listed in TASK-146's checklist (decision-018): timed on a clean VM per V1-21 (Revit 2025, 2026 and 2027, the pinned .NET SDK, the RAD·kit bundle installed with the publisher prompt already answered, a cold NuGet cache, no IDE): from dotnet new to the sample button working in Revit 2026 takes 10 minutes or less, Revit launch excluded. The timing is recorded in the RC record.
- [x] #3 The headless suite passes out of the box for the Release configuration of every supported Revit year with zero warnings.
- [x] #4 The in-Revit suite passes against every supported Revit year (Viewer mode).
- [x] #5 The sample command is split into a pure functional core and a thin imperative shell. Unit tests use SDK.Testing fakes and integration tests use the ricaun harness.
- [x] #6 One command produces {id}-{version}-revit{year}.zip for every supported Revit year, including private dependencies, and each installs via a path source.
- [x] #7 The template ships AGENTS.md (V1-22) and a README covering setup, the test tiers, deploy, pack and publish, and the functional-core/imperative-shell pattern.
- [x] #8 The template's own CI builds and tests every supported Revit year.
- [x] #9 A RAD·kit CI job packs, instantiates, restores, builds and tests the template for every supported Revit year (05 §2.6).
- [x] #10 The template's commands carry no [Transaction] or [Regeneration] attributes, because module commands always run under Manual (03 CQ-46).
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
Plan of record: plan035 (scratchpad), self-approved under the owner's delegation. Spec 05 §2 corrected by current code: net10.0-windows every year; eight configurations; 2025/2026/2027; TASK-184 harness (RadKitInRevitTests, RevitCommandRunner, SampleModels); RevitHost.WhenReady entry; RadKitPack. 1. Template package project (src/RadKit.Revit.Templates, PackageType Template, pack-time version tokens) packed once by pack-sdk.ps1. 2. radkit-family content: repo files (global.json, Directory.Build/Packages.props, .editorconfig, .gitignore, LICENSE variants, 8-config sln) and the module project (csproj, module.huml with guid generator, entry, HelloLogic/HelloCommand with no attributes, star icons); pin-drift guard test. 3. Headless and in-Revit test projects, AGENTS.md (05 §3 corrected), CLAUDE.md, README, module CI (windows-latest, matrix, format, RadKitPack artefacts). 4. radkit-submodule with sln post-action. 5. tools/ci/Test-ModuleTemplate.ps1 + CI job: unpublished prerelease pack, disposable DOTNET_CLI_HOME and NUGET_PACKAGES, packed-feed nuget.config, instantiate (defaults, --wpf, + sub-module), per year restore/locked restore/build/test/RadKitPack zips, format, feed assertion. 6. Validation: standard verification x3, template script, bundle check; AC#4 generated RevitTests in Viewer on 2025/26/27 (closes TASK-184 AC#4); AC#6 Revit leg per year (deploy 0.1.0, pack 0.1.1, path source update); AC#2 timed clean-VM run -> RC-60 (TASK-146). 7. Pass 1 + Pass 2. 8. Learning capture. Calls: no release.yml in this task (draft); RadKitCommandBase stale doc -> draft.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Route-to-V1 register: PY-01 — rated the single highest-leverage author-onramp item. Depends on TASK-084 (the template emits the shared RadKit.Module.props import instead of pasted plumbing) and TASK-034 (the template references the published SDK package so it works outside this repo). Template contents per the report: fresh GUID, matched assembly/entry-type/namespace tokens, one sample RadKitCommandBase command with a functional-core headless test, icons folder, README.

2026-12-09, from TASK-184: the template's optional in-Revit project (TASK-184 AC#4) needs only these:
- RadKitInRevitTests=true;
- PackageReferences to the SDK, SDK.Testing, the Revit API (ExcludeAssets=runtime), Microsoft.NET.Test.Sdk, NUnit 3.13.3 and ricaun.RevitTest.TestAdapter;
- a nested global.json selecting VSTest when the root selects Microsoft.Testing.Platform;
- a sample test using RevitCommandRunner and SampleModels.Basic.
The worked example is in docs/conventions/integration-testing.md, 'In-Revit tests in a module repository'.

2026-12-09 calls (minor, mine):
- --org replaces --author: dotnet new reserves --author (it renders as --param:author). Short form -au; help text ties it to {Author}.
- .slnx, not .sln: it maps every solution configuration to the project configuration of the same name, so the eight per-year configurations need no per-project blocks; dotnet sln add (and radkit-submodule's add-to-solution post-action) adds a sub-module with nothing to check. Verified in the Test-ModuleTemplate run.
- --module-id '.'/'..'/separators/colon/space: dotnet new cannot refuse a value, so the generated Directory.Build.props carries a target that fails the build naming the id, plus a post-action message. Tested.
- The functional core returns the greeting rather than taking IOutputChannel: IOutputChannel names ElementId, so FakeOutputChannel cannot load headless (spec 05 G-02).
- The test projects import the module's Commands namespace as a project-level Using, so dotnet format's import order does not depend on where the author's name sorts.
- WPF-UI's PackageVersion is always in Directory.Packages.props (CPM ignores unused versions), so a --wpf sub-module works in a family made without --wpf.
- The default year (plain Debug/Release) is 2026 when chosen, else the earliest chosen year, so dotnet format and plain builds always have a lockfile.
- GPL-3.0 text from gnu.org, sha256 3972dc9744f6499f0f9b2dbf76696f2ae7ad8af9b23dde66d6af86c9dfb36986 (the canonical file).

Pass 1 (Production Readiness): 0 Critical, 5 Important, 8 Minor. Fixed: I1 generated CI pack skips a module whose min/max-revit-version leaves the matrix year out (a narrower sub-module turned other legs red with RADKIT010); I2 the bad-id guard moved from the family's Directory.Build.props into the module csproj, so radkit-submodule has it too; I3 a names check (author.module must be C# identifiers) with a post-action warning and a csproj guard (no -n falls back to the folder name, e.g. radkit-module-survey); I4 README/AGENTS.md use RADKIT_DEFAULT_CONFIG/RADKIT_DEFAULT_YEAR, post-actions no longer name years; I5 first install unzips into a folder of its own under Modules (the zip has no top folder). Minor: M1 locked restore in the pack step; M2 the pack fails if a staged file still holds a version token; M3/M4 docs say sub-modules are for family repositories and to pass the repository's years; M5 Test-ModuleTemplate runs from inside each repository, packs through the generated ci.yml's own step, generates a 2027-only sub-module and a 2025+2027 standalone, checks licence/RevitTests/docs/token content, guards for both templates' bad ids and for names, counts a throw as a failure; M6 build-release.md packaging line; M7 pack-sdk warns when fewer years are packed; M8 the guard message no longer embeds the id. The new checks caught that the guard target's name contained the source name TemplateModule (renamed RadKitModuleIdNotPlain; rule line in templates.md). Reviewer's Revit check: after the 0.1.0 to 0.1.1 update on 2026, opening a second model (rvt-mcp open_model) logged exactly one acme.survey.main 'Document opened: reload-check' line, so the old instance's handler is gone. Drafts: DRAFT-005 (ModuleManifest.Validate accepts '.'/'..'), DRAFT-006 (RadKitPack fails under SDK 11.0.101 without a global.json: MSB4216 in the nested build).

AC evidence: #1 pack-sdk.ps1 packs RadKit.Revit.Templates (Template package type, radkit-family + radkit-submodule, the §2.4 parameters with --org for the reserved --author) and release.yml pushes every nupkg it writes. #3 Test-ModuleTemplate: generated headless suites pass with zero warnings for Release R25/R26/R27 (52/52 checks). #4 generated RevitTests passed on 2025/2026 (Viewer, journals) and 2027 (licensed: Revit 2027 ignores /viewer, TASK-258). #5 HelloLogic (core, no Revit type, returns HelloResult) + HelloCommand (shell); HelloLogicTests on SDK.Testing fakes; HelloCommandTests on RevitCommandRunner. #6 one RadKitPack per module gives {id}-{version}-revit{year}.zip with private dependencies; the AC#6 leg installed 0.1.1 from a path source through Update Modules on 2025/2026/2027 (13/13 each). #7 generated AGENTS.md (V1-22) and README cover setup, tiers, deploy, pack/publish, core/shell. #8 generated ci.yml: matrix over the chosen years, locked restore, build, headless tests, pack (its pack step run verbatim by Test-ModuleTemplate), format job. #9 module-template job in ci.yml runs Test-ModuleTemplate. #10 HelloCommand carries no attributes. AC#2 open: RC-60 in TASK-146's checklist (decision-018), owner's clean-VM timed run.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:41Z

---

P0b backlog rewrite (2026-12 audit): update (02 text widened to V1-21/22/18/24; 06 AC#9-10). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-013, decision-004.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Adds RadKit.Revit.Templates (decision-013): dotnet new radkit-family makes a module repository (per-year builds in a .slnx, a Hello module split into a functional core and a thin shell, headless tests on SDK.Testing, optional in-Revit tests on the TASK-184 harness, AGENTS.md/CLAUDE.md/README, CI over the chosen years), and radkit-submodule adds a module to it. The package is packed with the SDK at the same version by pack-sdk.ps1 and published by release.yml.

Options: --org (dotnet new reserves --author), --submodule, --standalone, --module-id, --years, --wpf, --revit-tests, --licence MIT/GPL-3.0/none. Values dotnet new can't refuse (a module id that isn't a plain name, names that aren't C# identifiers) make the generated build fail with a message saying what to fix.

Verification: standard verification on 2025/2026/2027 (960 headless tests each, 0 warnings, format clean); tools/ci/Test-ModuleTemplate.ps1 (new CI job module-template) 52/52 on all years: generates a family with a narrower sub-module, a 2025+2027 standalone --wpf --licence GPL-3.0 --revit-tests false, and the guard cases; restores locked, builds warning-free, tests, packs through the generated ci.yml's own step, checks format and content. In Revit: generated RevitTests pass on all three years; the AC#6 leg (deploy 0.1.0 with a private NuGet dependency, run Hello, update to 0.1.1 from a RadKitPack zip in a path source, run again) passed 13/13 per year; after the update a second document open logged one handler line (no duplicate).

Reviews: Pass 1 (0 Critical, 5 Important, 8 Minor), all fixed; Pass 2 simplifications applied. Rule: .claude/rules/templates.md.

Open: AC#2, the timed clean-VM run, is RC-60 for the owner. Follow-ups placed: TASK-257 (RadKitPack under SDK 11 without a global.json), TASK-258 (Revit 2027 ignores /viewer), TASK-259 (Validate accepts '.'/'..'), TASK-260 (stale RadKitCommandBase doc), TASK-261 (template release.yml).
<!-- SECTION:FINAL_SUMMARY:END -->
