---
id: TASK-037
title: Cache theme icons to avoid disk reads on every theme toggle
status: Done
assignee: []
created_date: '2026-06-21 21:08'
updated_date: '2026-07-01 06:38'
labels: []
milestone: m-2
dependencies: []
modified_files:
  - src/RadKit.Revit.Core/Icons/IconResolver.cs
  - src/RadKit.Revit.Core/Icons/ThemeManager.cs
  - src/RadKit.Revit.Core/Icons/IconRefreshHandler.cs
  - src/RadKit.Revit.Core/Loader/DeveloperModeWatcher.cs
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
  - src/RadKit.Revit.Core/App.cs
  - src/RadKit.Revit.SDK.Tests/IconResolverTests.cs
  - .claude/rules/wpf.md
priority: low
ordinal: 39000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** `IconResolver` reloads PNGs from disk on every theme toggle for every tracked button. A cache keyed by (name, size, theme) removes redundant I/O. (Distributed here from the architecture review — touches ribbon icons/theming.)

**Outcome:** A frozen `BitmapImage` cache keyed by (icon name, size, dark/light) reused across theme toggles.

**Estimate:** ~0.5 ideal-dev-day.

Ref: `.Analysis/Review_20260621.md` §5.2.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Resolved icons are cached by (name, size, theme) and reused on subsequent toggles
- [x] #2 Cached images are frozen for cross-thread ribbon use
- [x] #3 A theme toggle performs no disk read for an already-cached icon
- [x] #4 Missing-icon placeholder behaviour is unchanged
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Add a resolved-icon cache inside `IconResolver` (the single chokepoint for all 7 ribbon-icon call sites):
two `ConcurrentDictionary<string, BitmapImage>` fields — `_moduleCache` keyed
`"{moduleIconDir}|{iconName}|{size}|{D|L}"` for disk icons (`Resolve`), `_coreCache` keyed
`"{iconName}|{size}|{D|L}"` for embedded Core icons (`ResolveCore`, never evicted — embedded
resources can't change at runtime). Cache-hit check runs before any disk/stream access. Only
successful loads are cached — misses keep falling through to the existing static placeholders
unchanged. Eviction via new `IconResolver.ClearModuleCache(moduleIconDir)`, called from inside
the existing `ThemeManager.ClearModule` (already invoked at both hot-reload call sites in
`RibbonBuilder` before buttons re-resolve) — no edits needed at those call sites. Add headless
xUnit `[StaFact]` tests (`IconResolverTests`) covering reuse, frozen instances, no-disk-access-on-hit,
unchanged placeholder/traversal-guard behaviour, eviction, and `ResolveCore` reuse. Document the
design in `.claude/rules/wpf.md`.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Post-completion regression found by the user: caching removed the *incidental* dev workflow where toggling the Revit theme re-read every icon from disk, so editing an icon PNG and toggling theme used to show the new icon. DeveloperModeWatcher only ever watched *.dll, so icon-only edits had no invalidation trigger at all once the cache was added — icon edits were stuck until a Revit restart. Fixed by extending DeveloperModeWatcher to also watch *.png (independent debounce pipeline, no confirmation dialog — cosmetic-only change) and raising a new IconRefreshHandler ExternalEvent that calls the new ThemeManager.RefreshModuleIcons(moduleIconDir). New files: Icons/IconRefreshHandler.cs. Modified: Loader/DeveloperModeWatcher.cs, Icons/ThemeManager.cs, App.cs. Documented in .claude/rules/wpf.md under a new 'Regression: icon-only edits stopped refreshing in dev mode' subsection. Not headless-testable (Autodesk.Revit.UI-bound); full solution build + 176/176 headless tests still pass. Needs manual in-Revit verification with developer-mode: true.

Second, unrelated pre-existing bug found and fixed while validating the above: RibbonBuilder.SyncModuleButtons (Step 8, both dev-reload and manual 'Reload Modules') and RibbonBuilder.RebuildModule (re-enable path) both re-applied a survived button's icon from ModuleRibbonState.TrackedButtons — a mirror populated once at first build and never refreshed for unchanged-key buttons. Changing a button's icon: field in module.huml, rebuilding, and reloading never picked up the new icon name, and the button then looked stuck on every later theme toggle too (since it kept re-tracking under the original, wrong icon name). Reproduces identically with zero caching involved — confirmed NOT a TASK-037 regression, just surfaced while testing it. Fix: new RibbonBuilder.BuildProxyNameToIconMap(ribbon, moduleGuid) helper walks the CURRENT manifest (incl. Stack children, incl. pool-exhausted-placeholder composite names) mapping each trackable button's live Revit item name to its current icon; both call sites now look up the fresh icon via this map, drop tracking if the icon was removed, and write the fresh tuple back into ribbonState.TrackedButtons so the mirror stops drifting on every future reload too. Full solution build (0 warnings/errors) and 176/176 headless tests pass. Not headless-testable (RibbonBuilder is Autodesk.Revit.UI-bound) — needs manual in-Revit verification: rename an icon in module.huml, rebuild, reload (both paths), confirm it updates immediately and keeps toggling correctly afterwards. Documented in .claude/rules/wpf.md under 'Pre-existing bug found alongside the above: icon: renames never survived a hot-reload'.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
**What changed:** `IconResolver.Resolve`/`ResolveCore` now cache resolved `BitmapImage`s in two
`ConcurrentDictionary` fields (`_moduleCache` for disk icons, `_coreCache` for embedded Core icons),
keyed by (dir|)name|size|theme. A cache hit returns before any `File.Exists`/`GetManifestResourceStream`
call, so a theme toggle performs zero disk I/O for already-resolved icons. Cached bitmaps are already
`Freeze()`d by the existing `LoadFromStream` helper, so no extra work was needed for cross-thread safety.
Misses are deliberately **not** cached — the placeholder fallback and path-traversal guard behaviour are
unchanged, and a module icon added later in a dev session is still picked up.

`IconResolver.ClearModuleCache(moduleIconDir)` evicts a module's cached entries; it's called from inside
the existing `ThemeManager.ClearModule`, which both `RibbonBuilder` hot-reload paths already invoke before
re-resolving icons from disk — so cache invalidation can't drift out of lockstep with tracking, and no
existing call site needed editing.

**Why:** `IconResolver` reloaded every PNG from disk on every theme toggle for every tracked ribbon
button (2 sizes × N buttons), per `.Analysis/Review_20260621.md` §5.2.

**Tests:** New `IconResolverTests.cs` (8 headless xUnit `[StaFact]` tests) — reuse across calls, frozen
instances, no-disk-access-after-delete (proves the hit path skips I/O), missing-icon placeholder
unchanged, miss-not-cached (real icon picked up once it appears), traversal-guard unchanged, eviction
forces a fresh resolve, and `ResolveCore` reuse. Full headless suite: 176/176 passing. Full solution
build (`RadKit.Revit.sln`, all projects incl. integration tests and fixture modules): 0 warnings, 0
errors. In-Revit verification (theme toggle + hot-reload icon-edit pickup) not run this session —
recommend the manual smoke described in the plan before the next Revit-based release check.

**Docs:** Added a "Resolved-icon cache — IconResolver (TASK-037)" section to `.claude/rules/wpf.md`
covering the chokepoint rationale, two-dictionary split, hit-before-I/O ordering, misses-not-cached
decision, and the `ThemeManager.ClearModule` eviction wiring.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
