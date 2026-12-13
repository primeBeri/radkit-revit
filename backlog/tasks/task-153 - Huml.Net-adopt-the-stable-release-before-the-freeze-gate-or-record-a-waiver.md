---
id: TASK-153
title: 'Huml.Net: adopt the stable release before the freeze gate, or record a waiver'
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:26Z'
updated_date: '2026-12-10T12:08:21Z'
labels:
  - should-v1
milestone: m-18
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: chore
ordinal: 32600
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-32: no prerelease runtime dependency ships in 1.0 without a recorded waiver, and RAD·kit pins Huml.Net 0.2.0-rc.1 (`Directory.Packages.props:30`). decision-008: the owner publishes a stable Huml.Net and RAD·kit upgrades to it before the freeze gate, so TASK-131 AC#3's golden corpus and smoke window 2c run against it. The waiver is the fallback only.

- **Tier (after decisions):** should-v1 · V1-32 · Size S · Phase P2-P3 (the upgrade, before the freeze gate); P4 (the waiver fallback, at the rc.1 gate) · Owner legs: yes (publishing Huml.Net; the waiver decision)
- **Depends on:** the owner's stable Huml.Net release (a roadmap owner step, P2-P3). TASK-131 AC#3's corpus is finalised on the upgraded version; a waiver needs that corpus green
- **Decisions applied:** decision-008 (reshaped from ‘a waiver or a stable release at the RC’ to ‘upgrade before the freeze gate, with a waiver as the fallback’)
- **Source:** 06 §3 N-33 (02 G-25; 00 OD-7)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Before the freeze gate, `Directory.Packages.props` pins a stable Huml.Net release (no prerelease suffix), every year's lockfile is updated, and the standard verification passes
- [ ] #2 TASK-131 AC#3's golden HUML corpus is final and green on the stable version, and smoke window 2c runs on it
- [ ] #3 Fallback, only if the stable release slips past the freeze gate: a waiver for the pinned 0.2.0-rc.1 is recorded with `backlog decision create` at the rc.1 gate, and is accepted only once TASK-131 AC#3's corpus is green (an upgrade after the freeze gate forces a new RC, 06 §8.3)
- [ ] #4 On the adopted stable Huml.Net, each RAD·kit workaround whose huml-dotnet issue (#53-#59) is fixed there is removed, or the reason to keep it is recorded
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
2026-12-10: the Huml.Net limitations RAD·kit hit, re-measured on 0.2.0-rc.1 and filed upstream as primeBeri/huml-dotnet #53 (an empty root serialises to a document the parser rejects), #54 (nan/inf into untyped values), #55 (integers beyond long: written but not read), #56 (DateTime/DateTimeOffset read only the exact 'O' form), #57 (no Guid/Uri/Version coercion), #58 (static Type-keyed caches root collectible ALCs), #59 (converter Read gets no key, target type or options). RAD·kit's workarounds name their issue in a comment: GuidConverter (#57), SettingsTree (#54, #55), ModuleSettingsStore's header-only case (#53), and decision-030's uncached mapping (#58). Re-measured fixed since the old notes: init-only setters, positional records and TimeSpan bind natively.

2026-12-10: adopted Huml.Net 0.2.0-rc.2 (still a prerelease, so AC#1 waits for the stable). rc.2 fixed huml-dotnet #53-#58 with no API change; #59 targets 0.2.1. Code changes for rc.2's new shapes, test-first: LenientEnumConverter and SettingsTree accept an integer above long.MaxValue, which now arrives as a ulong (the converter had overflowed; settings rejected the node). Workarounds reviewed against AC#4: kept, with reasons in their comments — GuidConverter (the built-in error omits the value; filed as #63), the header-only read in ModuleSettingsStore (files rc.1 already wrote; the maintainer's advice in #53), SettingsTree's text form for nan and big ulongs (keeps files loadable by an rc.1 Core), and SettingsTree itself (#58 removed its first reason, but it carries the settings contract; decision-030). The owner's standing rule from now on: file Huml.Net bugs upstream rather than only working around them (the huml-dotnet skill).
<!-- SECTION:NOTES:END -->
