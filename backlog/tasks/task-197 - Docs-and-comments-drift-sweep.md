---
id: TASK-197
title: Docs and comments drift sweep
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:50Z'
updated_date: '2026-12-13T04:04:50Z'
labels:
  - should-v1
milestone: m-22
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: docs
ordinal: 40900
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-41: conventions, rules, skills and XML docs contradict the shipped behaviour in several places, and agents follow the docs.

- **Tier (after decisions):** should-v1 · V1-41 · Size M · Phase P3 · Owner legs: the edits to CLAUDE.md and `.claude/` need owner approval
- **Depends on:** none
- **Decisions applied:** decision-001 (AC#9 takes TASK-111's dropped year-scoped-paths criterion)
- **Source:** 06 §3 N-50 (05 A-12, S-08, S-10, S-19; 03 CQ-08, CQ-30, CQ-35, CQ-44, CQ-46, CQ-47; 01 X-6)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 `module-naming.md:19,145,157` is corrected
- [x] #2 The 2026-only text in `docs/conventions/testing.md` and `integration-testing.md` is made year-neutral, including the hard-coded ‘2026’ in the sample (`integration-testing.md:160`)
- [x] #3 The checklist skill's ‘In a DEBUG build’ (`SKILL.md:44-45`) refers to `developer-mode` instead
- [x] #4 The stale `/viewer` comment in the IntegrationTests csproj (`:80-83`) is fixed
- [x] #5 Radberi-TDD's `SKILL.md:39` says xunit.v3, with `TestContext.Current`
- [x] #6 The SDK XML docs contain no `.claude/` or `TASK-` references, enforced by a CI grep
- [x] #7 The dead AdWindows reflection is deleted and the superseded comments are corrected (CQ-44)
- [x] #8 `command-authoring.md` and the XML docs at `RadKitCommandBase.cs:26-30` say that module commands always run under Manual transaction mode
- [x] #9 `docs/conventions/core-config.md` lists Staging and UpdateCache as year-scoped paths (TASK-111's former criterion, dropped by decision-001)
- [x] #10 CLAUDE.md's icon claim (01 X-6) and its `System.Windows` load-wall wording (CQ-30) are corrected
- [x] #11 `.claude/rules/build.md:110-111`, whose target-override reason is inverted (05 G-27, refuted by 05 C-095), and `.claude/rules/huml.md:47-48` (the `Validate()` claim for `..`) are rewritten, with history entries per CLAUDE.md's Recording Learnings rule 4
- [x] #12 `.claude/rules/integration-testing.md:88`, which says an R25 run `Assert.Ignore`s the document-dependent tests, is rewritten to match the code: the only guard is `File.Exists` (`RibbonIntegrationTests.cs:182-186`)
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
Self-approved (owner delegation). Line numbers in the ACs are the private history's (audit commit 259b65e on remote history); each item re-located in the current code. Two PRs, because the task says edits to CLAUDE.md and .claude/ need owner approval:
PR A (merged on green CI): AC1 module-naming (no-constraint claim -> the id rules; schema link -> module-manifest.md), AC2 testing.md/integration-testing.md year-neutral incl. the sample's hard-coded 2026, AC4 the IntegrationTests csproj /viewer comment (2025/2026 only), AC6 SDK + SDK.Testing XML docs free of TASK-/.claude refs, enforced by a headless test that scans the shipped sources (runs in CI), AC7 delete RemoveButtonFromPanel/RemovePanel/CleanRevitPanelCache, correct the AdWindowsBridge summary, ResourceLinkCommand (slots are pre-compiled, not Reflection.Emit), RadKitCommandProxy's cross-ALC premise (state what is true: AppDomain-backed), ModuleLoader's RemovePanel comment, AC8 command-authoring.md (XML already says it), AC9 core-config.md Staging + UpdateCache.
PR B (left for the owner): AC3 checklist skill, AC5 TDD skill xunit.v3, AC7's ribbon.md RemoveButtonFromPanel line, AC10 AGENTS.md icon and load-wall wording, AC11 build.md target-override reason + huml.md '..' claim with history entries, AC12 integration-testing rule.
Standard tasks; inline self-review against ribbon.md, commands.md, testing.md.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-09, from TASK-131: AC#11's first half is done there. The target-override reason (now in .claude/rules/build-release.md, which took over from build.md) is rewritten with the right direction: a same-named csproj target is replaced by the package's, and one in Directory.Build.targets replaces it. The history entry is .claude/history/rules/build-release.md. Still open: AC#11's huml.md:47-48 half.

2026-12-09 (Claude): if TASK-187 merges, the load-wall paragraph and the icon claim that AC#10 corrects live in AGENTS.md, not CLAUDE.md.

PR A (docs, comments, dead code; merged on green CI): AC1 module-naming.md now names the id rules the loader does check and links module-manifest.md (the GUID de-dup claim had already been replaced by ModuleIdentity's rule). AC2 testing/integration-testing year-neutral; the sample asserts against the build's RevitAPI major. AC4 the csproj's /viewer comment says 2025/2026 only. AC6 SDK + SDK.Testing XML docs carry no TASK-/.claude refs; SdkXmlDocsTests guards it (seen red on the old docs, green after; runs in CI). AC7 code half: RemoveButtonFromPanel, RemovePanel, CleanRevitPanelCache deleted (no callers, 152 lines); AdWindowsBridge's summary, ResourceLinkCommand (pre-compiled slots, not Reflection.Emit), RadKitCommandProxy (the AppDomain backing stated as a defence, not a claim about Revit's loading) and ModuleLoader's comment corrected; RibbonBuilder's and the walker's stale comments had already been fixed. Not verified in Revit: whether Revit loads Core.dll twice (the comment no longer depends on it). AC8 command-authoring.md says commands run under Manual (the XML already did). AC9 core-config.md lists Staging and UpdateCache. PR B (CLAUDE.md/.claude edits: AC3, AC5, AC7's ribbon.md line, AC10-12) is left for the owner's approval.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The drift sweep landed in two PRs. The docs, code and XML half (#20) merged on green CI; this half, the agent instructions (#21), was merged by the owner, as the task requires.

#20:
- module-naming.md names the id rules the loader checks and links the manifest reference.
- testing.md and integration-testing.md are year-neutral; the sample asserts against the build's RevitAPI major.
- The IntegrationTests csproj's /viewer note is limited to 2025/2026.
- The SDK and SDK.Testing XML docs name no TASK- id or .claude path, guarded by SdkXmlDocsTests (red on the old docs, green after).
- RemoveButtonFromPanel, RemovePanel and CleanRevitPanelCache (no callers, 152 lines) are deleted. Their comments, and those of ResourceLinkCommand, RadKitCommandProxy and ModuleLoader, are corrected.
- command-authoring.md says commands run under Manual.
- core-config.md lists Staging and UpdateCache.

#21:
- AGENTS.md: icons are committed PNGs made by hand, and the load wall covers Revit's assemblies only (WPF loads under StaFact).
- ribbon.md's RemoveButtonFromPanel bullet is replaced.
- The checklist skill says developer-mode; Radberi-TDD says xunit.v3 with TestContext.Current.
- AC11 and AC12 were already right: build-release.md, huml.md's '..' claim, and the gone Assert.Ignore text. Recorded in history.

The audit's line numbers were the private history's; each item was re-located in the current code. Not verified in Revit: whether Revit loads Core.dll twice. The comment no longer depends on it.
<!-- SECTION:FINAL_SUMMARY:END -->
