# Icon cache and hot-refresh — how the current design was arrived at (TASK-037)

Background for the icon rules in [`.claude/rules/wpf.md`](../../.claude/rules/wpf.md)
(§"Resolved-icon cache", §"Dev-mode icon hot-refresh", §"Icon renames must re-derive from the
manifest"). Those sections state what the code must do; this file records **why**, including two
bugs found during the work whose root causes explain shapes that otherwise look arbitrary.

Shipped 2026-07-03.

---

## 1. Why the cache lives inside `IconResolver`

`IconResolver.Resolve`/`ResolveCore` allocated a fresh `BitmapImage` on every call. Every tracked
ribbon button resolves twice (16 px + 32 px), and `ThemeManager.OnThemeChanged` re-resolves **every**
tracked button on **every** dark/light toggle — so a ribbon with N buttons did `2N` redundant disk
reads + PNG decodes per toggle, of bitmaps that had not changed.

Both resolve methods were already the single chokepoint for all 7 ribbon-icon call sites
(`ThemeManager.OnThemeChanged`, `RibbonBuilder` build/sync/rebuild, `App.cs`'s Core panel build), so
the cache went **inside `IconResolver`** rather than at any caller — no call site needed editing, and
no caller can opt out.

## 2. The regression the cache caused: icon-only edits stopped refreshing

Before the cache, `Resolve` had no caching, so every theme toggle re-read every icon from disk. That
made "edit a PNG, toggle dark/light, see the new icon" an **accidental** dev workflow — nothing
watched icon files; the toggle's unconditional disk read just happened to pick up edits.

The cache removed that incidental refresh, and `DeveloperModeWatcher` only ever watched `*.dll` — so
an icon-only edit had **no** invalidation path left at all. Icon edits became visible only after a
Revit restart. This was a real regression, caught after the cache shipped.

The fix added a `*.png` watch on a **separate** debounce pipeline from `*.dll`, because the two need
different treatment: a DLL change means code/ALC changed and warrants a confirmation dialog before a
full hot-reload; an icon swap is cosmetic and is applied silently. Collapsing them into one pipeline
would either put a dialog in front of icon edits or let a pending DLL reload cancel an icon refresh.

## 3. The pre-existing bug found alongside it: `icon:` renames never survived a hot-reload

Changing a button's `icon:` in `module.huml`, rebuilding, and reloading (dev-reload prompt *or* the
manual "Reload Modules" command — both call `RibbonBuilder.SyncModuleButtons`) never picked up the
new icon name, and the button then looked "stuck" on every later theme toggle too.

**This bug predates TASK-037 and is independent of the icon cache** — it reproduces with caching
removed entirely. It was found while validating the cache work, not caused by it.

**Root cause:** `ModuleRibbonState.TrackedButtons` is populated once, by `FinishButton`, when a button
is first built — and was **never refreshed** for a button whose `(PanelName, ButtonName)` key was
unchanged across a reload. `SyncModuleButtons`'s Step 8 (buttons that survived the diff) and
`RebuildModule`'s tracked-button loop (re-enable path) both blindly trusted that stale snapshot's
`IconName`. A renamed icon was therefore discarded forever — and because the button kept getting
re-tracked under its *original* icon name on every reload, later theme toggles kept re-displaying
that same wrong icon, which reads to a user as "the icon is stuck".

This is why the live rule insists the icon is **re-derived from the current manifest** and the fresh
tuple **written back** into `TrackedButtons`: fixing only the read would repair one reload while
leaving the mirror list drifting from the manifest on every subsequent one.
