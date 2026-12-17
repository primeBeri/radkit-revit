---
id: TASK-153
title: 'Huml.Net: adopt the stable release before the freeze gate, or record a waiver'
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:26Z'
updated_date: '2026-12-17T13:45:41Z'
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
- [x] #1 Before the freeze gate, `Directory.Packages.props` pins a stable Huml.Net release (no prerelease suffix), every year's lockfile is updated, and the standard verification passes
- [ ] #2 TASK-131 AC#3's golden HUML corpus is final and green on the stable version, and smoke window 2c runs on it
- [ ] #3 Fallback, only if the stable release slips past the freeze gate: a waiver for the pinned 0.2.0-rc.1 is recorded with `backlog decision create` at the rc.1 gate, and is accepted only once TASK-131 AC#3's corpus is green (an upgrade after the freeze gate forces a new RC, 06 §8.3)
- [x] #4 On the adopted stable Huml.Net, each RAD·kit workaround whose huml-dotnet issue (#53-#59) is fixed there is removed, or the reason to keep it is recorded
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
2026-12-17, adopt 0.2.0-rc.3 (owner: if no regression, Huml.Net goes stable next):
1. Red on rc.2: a manifest with min-revit-version 2025.0 refuses to load and names the key; config.huml with an integer setting written 20.0 is reported unreadable (all defaults, as for any bad value); a malformed module guid's error names the value with Huml.Net's own message (#63).
2. Bump Directory.Packages.props to 0.2.0-rc.3; regenerate every Huml.Net lockfile (Core, SDK.Tests, IntegrationTests, IconHelper) for 2025/2026/2027.
3. AC#4: remove GuidConverter (#63 shipped in rc.3); update the assertions that matched the old message text.
4. Docs: huml-dotnet skill (measured on rc.3), the huml history, comments that say rc.2.
5. Standard verification on three years, the in-Revit tier (manifests load at start-up), a start-up smoke per year; report regression or none to the owner.
Out of scope, for the owner: SettingsTree still accepts a whole-valued float (3.0) for an integer module setting, unlike Huml.Net rc.3 and System.Text.Json (settings contract, decision-030).

2026-12-17, stable 0.2.0 (published on GitHub 12:56Z; waiting for NuGet to index): bump the pin and all lockfiles from rc.3; HumlValueErrorTests also asserts the manifest error shows the literal as written (red on rc.3); three-year verification, in-Revit tier, start-up smoke; then AC#1 is met. Checked against the release notes: our one converter (LenientEnumConverter) never throws, so the wrapping of converter exceptions changes nothing; nothing matches the parse-error location text; values that can fail conversion here are numbers, enums, guids and dates, never a string, so no secret reaches a message.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-10: the Huml.Net limitations RAD·kit hit, re-measured on 0.2.0-rc.1 and filed upstream as primeBeri/huml-dotnet #53 (an empty root serialises to a document the parser rejects), #54 (nan/inf into untyped values), #55 (integers beyond long: written but not read), #56 (DateTime/DateTimeOffset read only the exact 'O' form), #57 (no Guid/Uri/Version coercion), #58 (static Type-keyed caches root collectible ALCs), #59 (converter Read gets no key, target type or options). RAD·kit's workarounds name their issue in a comment: GuidConverter (#57), SettingsTree (#54, #55), ModuleSettingsStore's header-only case (#53), and decision-030's uncached mapping (#58). Re-measured fixed since the old notes: init-only setters, positional records and TimeSpan bind natively.

2026-12-10: adopted Huml.Net 0.2.0-rc.2 (still a prerelease, so AC#1 waits for the stable). rc.2 fixed huml-dotnet #53-#58 with no API change; #59 targets 0.2.1. Code changes for rc.2's new shapes, test-first: LenientEnumConverter and SettingsTree accept an integer above long.MaxValue, which now arrives as a ulong (the converter had overflowed; settings rejected the node). Workarounds reviewed against AC#4: kept, with reasons in their comments — GuidConverter (the built-in error omits the value; filed as #63), the header-only read in ModuleSettingsStore (files rc.1 already wrote; the maintainer's advice in #53), SettingsTree's text form for nan and big ulongs (keeps files loadable by an rc.1 Core), and SettingsTree itself (#58 removed its first reason, but it carries the settings contract; decision-030). The owner's standing rule from now on: file Huml.Net bugs upstream rather than only working around them (the huml-dotnet skill).

2026-12-17, rc.3 adopted (PR #108). Standard verification R25/R26/R27: 0 warnings, 2,303/2,303 headless each (golden corpus included), samples, format, docs strict. In-Revit tier 76/76 on 2025.5, 2026.5, 2027.3. Start-up smoke on all three on rc.3: Core startup complete (21 steps), Module load complete 6/6/4 active with 0 failed, no issue beyond the 50 known missing-icon lines on 2025/2026, clean close. No regression: the only behaviour change is the intended one (a float literal for an integer is refused; HumlValueErrorTests). AC#4: GuidConverter removed (#63 shipped). Remaining for AC#1/AC#2: the stable Huml.Net release, then smoke window 2c on it. Owner question raised (MANUAL-CHECKS item 3): SettingsTree still accepts a whole 3.0 for an integer module setting.

2026-12-17, adopted Huml.Net 0.2.0, the first stable release, the day it reached NuGet (PR #109, 9ed7162). It fixed the four points RAD·kit reported on rc.3 (numbers shown as written; converter exceptions wrapped with key and position; one location format; AOT warning text). HumlValueErrorTests now asserts the literal as written (red on rc.3). Standard verification R25/R26/R27: 0 warnings, 2,303/2,303 headless each; in-Revit 76/76 on 2025.5, 2026.5, 2027.3; start-up smoke on 0.2.0 (deployed Huml.Net confirmed): 21 steps, modules 6/6/4 active, 0 failed, clean close; CI 8/8. AC#1 met. AC#4 met: GuidConverter, the last workaround waiting on a fix (#63), is removed; the others stay for the reasons recorded on 2026-12-10, and #59 is open for 0.2.1. AC#3 (waiver) is moot. Left: AC#2, the golden corpus green on 0.2.0 (it is: it runs in the headless suite) and smoke window 2c run on it, which belongs to the release work.
<!-- SECTION:NOTES:END -->
