---
id: TASK-057
title: Wire up icons for pulldown and split-button dropdown items
status: Done
assignee: []
created_date: '2026-07-01 07:22'
updated_date: '2026-07-01 11:22'
labels:
  - ribbon
  - ui
milestone: m-2
dependencies: []
references:
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
  - src/RadKit.Revit.SDK/Config/PulldownItem.cs
  - src/RadKit.Revit.Core/Icons/IconResolver.cs
  - src/RadKit.Revit.Core/Icons/ThemeManager.cs
  - .claude/rules/huml.md
  - .claude/rules/wpf.md
modified_files:
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
  - .claude/rules/wpf.md
priority: medium
ordinal: 41000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** Top-level ribbon buttons already render themed (dark/light) icons via `IconResolver`/`ThemeManager`, but dropdown items inside `pulldown`/`split-button` menus render with no icon at all, even though the Revit API supports it (the same `PushButtonData.Image`/`LargeImage` mechanism used for top-level buttons works identically for items added via `PulldownButton.AddPushButton`).

**Current state (confirmed by code inspection):**
- `PulldownItem.Icon` already exists as a field on the SDK model (`src/RadKit.Revit.SDK/Config/PulldownItem.cs`) and is already documented in `.claude/rules/huml.md`'s `PulldownItem` field list — module authors can already write `icon:` on a dropdown item today.
- The icon-generation CLI (`tools/RadKit.Revit.IconHelper/IconGenerator.cs`) already scans dropdown items' `icon` fields when generating PNGs — so authors following the docs may already have unused icon files sitting in their `icons/` directory.
- `RibbonBuilder.BuildPulldownItem` (`src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs`) builds the `PushButtonData` for each dropdown item but never calls `ApplyIcons`/`IconResolver.Resolve` for it, so the `icon` field is silently dropped.
- `FinishButton` only calls `ThemeManager.Track` for top-level `Push`/`ResourceLink` items — dropdown children are never tracked, so even a one-time icon application would not survive a light/dark theme toggle without also wiring theme tracking for them.

**Outcome:** Dropdown items in `pulldown`/`split-button` menus render their configured icon, themed consistently with top-level buttons (correct dark/light variant on load and on theme toggle).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A pulldown/split-button dropdown item with an `icon:` field in module.huml renders that icon in the Revit ribbon dropdown, using the same `{name}_{size}_{D|L}.png` on-disk convention as top-level buttons
- [x] #2 Dropdown item icons update to the correct dark/light variant when the Revit UI theme is toggled, consistent with top-level button icon theming
- [x] #3 A dropdown item with no `icon:` field renders with no icon, unchanged from current behaviour (no placeholder/blank-icon regression)
- [x] #4 Existing dropdown item behaviour (command dispatch, tooltip, help-url, availability) is unaffected
- [x] #5 Manual in-Revit verification is documented, since RibbonBuilder is Autodesk.Revit.UI-bound and not headless-testable per .claude/rules/testing.md
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Wire icons into pulldown/split-button dropdown items by reusing the exact machinery already
proven for top-level buttons — no new mechanism, no schema change (`PulldownItem.Icon` already
existed). In `RibbonBuilder.BuildPulldownItem`: apply `ApplyIcons(childData, item.Icon, isDark,
moduleIconDir, small: false)` before `AddPushButton` (both Push and ResourceLink cases, both the
real-slot and exhausted-placeholder branches); capture the live `PushButton` returned by
`AddPushButton` (previously discarded) and register it via a new `TrackPulldownItem` helper that
mirrors `FinishButton`'s top-level tracking (`ThemeManager.Track` + `ribbonState.TrackedButtons.Add`).
Thread `isDark`/`moduleIconDir`/`ribbonState` from `FinishButton` into `BuildPulldownItem` (all
three already in scope at the call site). Extend `BuildProxyNameToIconMap` (the TASK-037 hot-reload
fix) with a `Pulldown`/`SplitButton` case recursing into `button.Items`, keyed the same way
`RegisterButton` already assigns dropdown proxy slots — otherwise a dropdown item would be dropped
from tracking on its first hot-reload. Manual verification documented in `.claude/rules/wpf.md`
rather than exercised in a live Revit session this pass.
<!-- SECTION:PLAN:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
**What changed:** `RibbonBuilder.BuildPulldownItem` now applies `item.Icon` to each dropdown item's
`PushButtonData` (both 16px/32px, via the existing `ApplyIcons` helper) before adding it to the
pulldown/split-button, and captures the live `PushButton` `AddPushButton` returns (previously
discarded) so it can be registered for live theme updates via a new `TrackPulldownItem` helper —
mirroring exactly how `FinishButton` already tracks top-level Push/ResourceLink buttons. This is
applied uniformly across both the real-slot and exhausted-placeholder (TASK-036) code paths, which
also incidentally fixed the exhausted path passing dummy `icon: null, isDark: false,
moduleIconDir: string.Empty` instead of real values (those weren't threaded into
`BuildPulldownItem` before this task).

`BuildProxyNameToIconMap` (the hot-reload icon-freshness fix from TASK-037) gained a
`Pulldown`/`SplitButton` case that recurses into dropdown `Items`, keyed identically to how
`RegisterButton` already assigns their proxy slots. This was necessary, not optional — without it a
newly-tracked dropdown item would be dropped from tracking on its very first hot-reload.

**Why:** `PulldownItem.Icon` already existed in the SDK model, was already documented in
`.claude/rules/huml.md`, and was already scanned by the icon-generation CLI — but `BuildPulldownItem`
never read it, so configured icons were silently dropped. Pure wiring gap, no schema change (DoD #3
huml.md update is a no-op, confirmed).

**Tests:** Not headless-testable — `RibbonBuilder` is `Autodesk.Revit.UI`-bound (same wall as the rest
of the ribbon layer). Full solution build (`RadKit.Revit.sln`, all projects): 0 warnings, 0 errors.
Full headless suite: 176/176 passing (unaffected, as expected — this code isn't reachable from the
headless test process). Manual in-Revit verification steps are documented in `.claude/rules/wpf.md`
(a new "Pulldown/split-button dropdown item icons (TASK-057)" section) and in the task's own AC #5,
but were **not** exercised in a live Revit session this pass — `AlphaModule`'s `module.huml` already
has `icon:` set on several dropdown items (pre-dating this fix, previously silently dropped), so no
manifest edits are needed to verify: build, load in Revit, open the `MoreTools` pulldown and
`AlphaSplit` split-button, confirm icons render and theme-toggle correctly, then edit one item's
`icon:`, rebuild, reload, and confirm the new icon is picked up.

**Docs:** Documented in `.claude/rules/wpf.md` (chokepoint reuse, tracking mechanism, the
`BuildProxyNameToIconMap` extension, and the incidental exhausted-placeholder fix).
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
