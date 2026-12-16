---
paths:
  - "**/Icons/**"
  - "**/Loader/DeveloperModeWatcher.cs"
  - "**/Commands/DevReloadHandler.cs"
  - "**/Commands/PendingReloadQueue.cs"
  - "**/Loader/ModuleChangeRouter.cs"
  - "**/Ribbon/RibbonBuilder.cs"
  - "**/Ribbon/ModuleRibbonState.cs"
---

# Ribbon icon rules — cache, hot-refresh, re-derivation

Background: `.claude/history/rules/wpf.md` and
`docs/decisions/2026-07-03-icon-cache-and-hot-refresh.md`.

## `IconResolver` cache

- Cache inside `IconResolver` only, never at a call site — it is the single chokepoint for every
  ribbon-icon resolve, so no caller can bypass it.
- Keep two caches: `_moduleCache` (disk, keyed `{iconDir}|{name}|{size}|{D|L}`, lower-invariant) and
  `_coreCache` (embedded, never evicted). Only `_moduleCache` is ever cleared.
- Check the cache **before** any `File.Exists`/`GetManifestResourceStream` — a hit must be zero-I/O.
- Cache only successful loads, never misses — a miss must keep returning the unchanged fallback (the RAD·kit mark)
  and pick up an icon file added or fixed later in the session. The once-per-file warning set for missing files and
  files that are not a PNG (`_warnedFiles`) is keyed like `_moduleCache`, and `ClearModuleCache` clears both by the
  same prefix.
- Every cached `BitmapImage` must be frozen (`LoadFromStream` freezes) — instances are shared across
  buttons and threads.
- Evict through `ThemeManager.ClearModule` (which calls `IconResolver.ClearModuleCache`); don't add
  eviction call sites in `RibbonBuilder`. Pinned by `IconResolverTests` (`[StaFact]`).

## Developer-mode `*.png` hot-refresh

- Keep `*.dll` and `*.png` on **independent** debounce pipelines so an icon edit never collapses into
  or cancels a pending DLL reload for the same module.
- `*.png` → `IconRefreshHandler` → `ThemeManager.RefreshModuleIcons(dir)` with **no** confirmation
  dialog; it evicts and re-applies but must not change `_tracked` (only `ClearModule` drops tracking).
- Keep the reload policy in the Revit-free types, the handlers thin over them: `PendingReloadQueue`
  (coalescing set, in-progress deferral without draining, Active-only), `DevReloadPrompt`, and
  `ModuleChangeRouter` (folder + separator, longest match; Active re-check for icons). `DevLoopTests`
  pins each. `IconRefreshHandler` keeps a locked set too, never a single field (`Raise()` coalesces),
  and isolates each folder's refresh so one bad icon can't skip the batch.
- `DeveloperModeWatcher.CancelPendingTimer(guid)` must cancel **both** debounce timers and call
  `RemovePending` on **both** handlers — a disabled module must not get a late icon refresh.
- The Revit wiring (watcher, handlers, dialog) is not headless-testable; verify in Revit with
  `developer-mode: true`: a PNG edit updates the button within ~1 s with no dialog, a DLL edit prompts.

## Reload paths re-derive icons from the current manifest

- Never read `IconName` from `ModuleRibbonState.TrackedButtons` on a reload path — the snapshot is
  written once at build and goes stale for a button whose key survives, so a renamed `icon:` would
  never apply.
- Look up each tracked button's icon by live item name in `BuildProxyNameToIconMap` (built on
  `RibbonLeafWalker`, `ribbon.md`), then write the fresh `(Button, Icon, Dir)` back into
  `TrackedButtons` (`RemoveAll` + `Add`); drop tracking if the button is gone. A button with no icon maps to `""`,
  which resolves to the RAD·kit mark (TASK-345), so it stays tracked.
- The map must cover dropdown items (same slot pool as top-level buttons) and exhausted placeholders
  (`ProxyNaming` composite name), or those items fall out of tracking on the first reload.
- Dropdown (`pulldown`/`split-button`) items get icons via `ApplyIcons(…, small: false)` (16 px row +
  32 px split-button face) and `TrackPulldownItem` on **both** the real-slot and exhausted-placeholder
  paths.
- A pulldown's face has an icon of its own: track it at build and put it in the map
  (`RibbonLeafWalker.EnumeratePulldownFaces`), or it stays on the start-up theme (TASK-199). A split button's face shows its
  current item, so it is never tracked.
- Not headless-testable; verify in Revit: change `icon:`, reload (both paths), then toggle the theme and
  confirm D/L variants still switch.
