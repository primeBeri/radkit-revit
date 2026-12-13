---
id: TASK-197
title: Docs and comments drift sweep
status: To Do
assignee: []
created_date: '2026-12-07T09:11:50Z'
updated_date: '2026-12-09T10:52:20Z'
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
- [ ] #1 `module-naming.md:19,145,157` is corrected
- [ ] #2 The 2026-only text in `docs/conventions/testing.md` and `integration-testing.md` is made year-neutral, including the hard-coded ‘2026’ in the sample (`integration-testing.md:160`)
- [ ] #3 The checklist skill's ‘In a DEBUG build’ (`SKILL.md:44-45`) refers to `developer-mode` instead
- [ ] #4 The stale `/viewer` comment in the IntegrationTests csproj (`:80-83`) is fixed
- [ ] #5 Radberi-TDD's `SKILL.md:39` says xunit.v3, with `TestContext.Current`
- [ ] #6 The SDK XML docs contain no `.claude/` or `TASK-` references, enforced by a CI grep
- [ ] #7 The dead AdWindows reflection is deleted and the superseded comments are corrected (CQ-44)
- [ ] #8 `command-authoring.md` and the XML docs at `RadKitCommandBase.cs:26-30` say that module commands always run under Manual transaction mode
- [ ] #9 `docs/conventions/core-config.md` lists Staging and UpdateCache as year-scoped paths (TASK-111's former criterion, dropped by decision-001)
- [ ] #10 CLAUDE.md's icon claim (01 X-6) and its `System.Windows` load-wall wording (CQ-30) are corrected
- [ ] #11 `.claude/rules/build.md:110-111`, whose target-override reason is inverted (05 G-27, refuted by 05 C-095), and `.claude/rules/huml.md:47-48` (the `Validate()` claim for `..`) are rewritten, with history entries per CLAUDE.md's Recording Learnings rule 4
- [ ] #12 `.claude/rules/integration-testing.md:88`, which says an R25 run `Assert.Ignore`s the document-dependent tests, is rewritten to match the code: the only guard is `File.Exists` (`RibbonIntegrationTests.cs:182-186`)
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
2026-12-09, from TASK-131: AC#11's first half is done there. The target-override reason (now in .claude/rules/build-release.md, which took over from build.md) is rewritten with the right direction: a same-named csproj target is replaced by the package's, and one in Directory.Build.targets replaces it. The history entry is .claude/history/rules/build-release.md. Still open: AC#11's huml.md:47-48 half.

2026-12-09 (Claude): if TASK-187 merges, the load-wall paragraph and the icon claim that AC#10 corrects live in AGENTS.md, not CLAUDE.md.
<!-- SECTION:NOTES:END -->
