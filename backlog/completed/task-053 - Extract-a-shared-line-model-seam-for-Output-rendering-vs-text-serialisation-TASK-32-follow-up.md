---
id: TASK-053
title: >-
  Extract a shared line-model seam for Output rendering vs text serialisation
  (TASK-32 follow-up)
status: Done
assignee: []
created_date: '2026-06-27T10:43:00Z'
updated_date: '2026-12-07T09:13:39Z'
labels:
  - tech-debt
  - output
milestone: m-7
dependencies: []
modified_files:
  - src/RadKit.Revit.Core/Output/OutputLineLayout.cs
  - src/RadKit.Revit.Core/Output/OutputHistoryText.cs
  - src/RadKit.Revit.Core/UI/OutputPane.cs
  - src/RadKit.Revit.SDK.Tests/OutputLineLayoutTests.cs
  - .claude/rules/wpf.md
priority: low
ordinal: 55000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** TASK-32 added `OutputHistoryText` (plain-text Save serialiser) as a hand-maintained twin of `OutputPane.RenderEntryInto` (WPF `FlowDocument` renderer). Both run the same inline-composition state machine and `[Module] [Command]` attribution rules; they can't share code today because one emits `Paragraph`/`Run` and the other a `StringBuilder`. The duplication carries a divergence risk, currently mitigated by `OutputHistoryTextTests` (the pinning contract) + cross-reference comments in both methods.

**Outcome (optional cleanup):** Refactor the renderer to first build a pure, Revit-free "line model" (e.g. a sequence of `(prefix, text, breakAfter)` segments per block) that both the WPF path and the text path consume, removing the duplicated inline state machine. Only worth doing if the Output rendering is touched again; the current twin + pinning test is acceptable.

**Files:** `src/RadKit.Revit.Core/UI/OutputPane.cs` (`RenderEntryInto`), `src/RadKit.Revit.Core/Output/OutputHistoryText.cs`. Captured in `.claude/rules/wpf.md` (TASK-32 Save section).
<!-- SECTION:DESCRIPTION:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:13:39Z

---

P0b backlog rewrite (2026-12 audit): archived because its milestone, m-7 M-Docs, is retired (02 m-7 verdict and H-11; 06 §2 row 0a and §5). The task is Done; nothing replaces it.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Extracted the duplicated Output attribution + inline-composition state machine into a shared, Revit-free + WPF-free reducer `Output/OutputLineLayout` (new file): `OutputLineLayout.Resolve(entry, atLineStart, out next)` returns a medium-neutral `OutputSegment` record struct (`Kind`/`Prefix`/`Text`/`ElementId`/`ContinuesOpenLine`/`ClosesOpenLineFirst`/`EndsLine`) plus the static `Prefix(moduleId, commandName)` rule. Both former twins now consume it:
- `OutputHistoryText.AppendEntry` (text/Save) translates each segment into a `StringBuilder`, keeping the three Save-only divergences (oldest-first blocks, visible rule for separators, `(id: N)` on links).
- `OutputPane.RenderEntryInto` (WPF) builds the `Paragraph`/`Run` tree per segment; `AppendAttributionRun` now takes the resolved prefix string. The `_atStartOfOutputLine`/`_openOutputParagraph` cursor fields are unchanged (so live-append + RenderAll capture/restore are untouched) — the method just delegates the per-kind decision to `Resolve`.

Net win: the line-start/attribution rules live in ONE place and became headless-testable for the first time (they were WPF-only before). Added `OutputLineLayoutTests` (13 cases: prefix rule, stand-alone kinds reset + close-prior-line, inline→line composition, empty attribution, reserved-kind skip). The existing `OutputHistoryTextTests` stays green, proving the text output is byte-identical post-refactor.

Verification: Core + full solution build clean (0/0 under TreatWarningsAsErrors); headless suite 150/150 pass (137 prior + 13 new). The WPF path (`OutputPane`) is confirmed by the sweep-level manual Revit Output smoke (Copy/Save render unchanged aside from the three intended divergences). Documented in `.claude/rules/wpf.md` (TASK-32 Save section rewritten to describe the shared reducer + the POCO-only constraint). DoD #2/#3 N/A.
<!-- SECTION:FINAL_SUMMARY:END -->
