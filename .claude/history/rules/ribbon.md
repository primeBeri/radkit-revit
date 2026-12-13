# History: .claude/rules/ribbon.md

RV1-B (ribbon-layer consolidation) decisions: TASK-076 (QC-09), TASK-077 (QC-08), TASK-088 (QC-07).
Older ribbon decisions live where they were made: proxy-slot pools and exhaustion in `commands.md`
(TASK-036/075); icon cache, hot-reload icon maps and highlight badges in `wpf.md` (TASK-037/057/058/064).

## AdWindowsBridge · reflection must degrade, never throw, and every miss names the Revit version
- **Date / task:** TASK-038 · MV-08
- **Rule now:** `ribbon.md` › *`AdWindowsBridge` reflection degrades, never throws*.
- **Why:** The bridge reflects into unsupported `Autodesk.Windows` internals (`m_RibbonPanel`, the
  `UIApplication` panel-cache fields, nested `Items` collections). With RV1-D shipping two Revit years (and
  2027 changing the platform), an internals change must surface as a clear, version-attributed warning plus
  graceful degrade — hidden/stale buttons, panels that need a restart — never an exception escaping a reload.
  `RevitVersionLabel` is derived from RevitAPIUI's assembly version (`2000 + major` is the year).
- **Evidence:** Normal operation on the supported years is byte-identical (guards only add catch/attribution).
  Verified per year in the milestone smoke, not headless — the whole class is behind the RevitAPIUI load wall.
- **Rejected:** Wrapping only the reflective fallback in `RemoveButtonFromPanel`; the entire walk is now
  try/caught.
- **Superseded entries:** —

## RibbonLeafWalker · the only manifest walk
- **Date / task:** TASK-088 (QC-07), RV1-B; QC-03 for the divergence that motivated it.
- **Rule now:** `ribbon.md` › *`RibbonLeafWalker` is the only manifest walk*.
- **Why:** Before RV1-B the tab → panel → button → (Stack children / Pulldown+SplitButton Items) type-switch
  was hand-reimplemented 5+ times in `RibbonBuilder`, and the copies had already diverged once (QC-03). Every
  traversal is now a projection over `Ribbon/RibbonLeafWalker.cs`. `EnumerateTopLevel` yields every
  top-level `(PanelName, ButtonConfig)`, all types, no recursion (the diff key universe: `FlattenButtonKeys`,
  `FindButton`). `EnumerateBuildableLeaves` yields every slot-consuming leaf (top-level, Stack children,
  dropdown items) in declaration order, gated on command/url presence (icon map, highlight map,
  `RegisterModuleButtons`). `TryProjectDirectLeaf` projects one top-level button (`GetProxyNameForButton`).
  `RibbonLeaf` deliberately has no reference to the underlying `ButtonConfig`/`PulldownItem` so consumers
  can't re-diverge on per-type access. Future consumers (RV1-H hooks, the updater) were told to project over
  the walker.
- **Evidence:** `RibbonLeafWalkerTests` pins the gates headless;
  `EnumerateBuildableLeaves_YieldsDeclarationOrder_AcrossMixedShapes` pins order; idempotency is pinned at the
  `ProxySlotCounter` level.
- **Rejected:** Leaving per-consumer type-switches in place.
- **Superseded entries:** —

## RibbonLeafWalker · stack gates are stack-level (post-review fix riding TASK-088)
- **Date / task:** TASK-088 post-review.
- **Rule now:** `ribbon.md` › stack-gates bullet.
- **Why:** `BuildStack` requires 2–3 children and aborts the whole stack if ANY child produces no button
  data (all-or-nothing), so `VisitButton`'s Stack case applies the same gates via `StackIsBuildable` before
  recursing. The pre-RV1-B walker (and the old `RegisterButton` recursion) lacked these, so an invalid
  stack's gate-passing siblings leaked phantom proxy-slot assignments and phantom `CommandRegistry` entries
  for buttons that never existed. Child validity mirrors `CreateButtonData`'s non-null cases: gated
  Push/ResourceLink valid; Pulldown/SplitButton always valid (pool exhaustion still yields placeholder data);
  nested Stack/Separator/Slideout invalidate the stack.
- **Evidence:** Hot-reload consequence accepted: a stack edited from valid to invalid stops having its
  children's proxies re-registered on reload — the stale live buttons go dead, mirroring a fresh build.
- **Rejected:** Per-child-only gates.
- **Superseded entries:** —

## Hot-reload diff · exhausted placeholders join the diff (deliberate behaviour change riding TASK-088)
- **Date / task:** TASK-088.
- **Rule now:** `ribbon.md` › *`ProxyNaming`* (last sentence).
- **Why:** `GetProxyNameForButton` used to return `null` for a button whose pool was exhausted at first build
  (`Assign*()?.FullName` — null slot, null name), so the diff could never hide/restore its placeholder. The
  diff now resolves through the shared `ResolveLeafProxyName`, which falls back to the placeholder's
  composite name — consistent with how the icon/highlight maps have always matched placeholders.
- **Evidence:** —
- **Rejected:** —
- **Superseded entries:** —

## Hot-reload sync · composites are diffable via set-based hide/restore
- **Date / task:** TASK-098 (RV1-B smoke session).
- **Rule now:** `ribbon.md` › *Hot-reload sync (`SyncModuleButtons`)*.
- **Why:** The old diff treated composites as opaque (`GetProxyNameForButton` → null): a removed stack's
  children lingered (clickable but unregistered → "Proxy dispatch failed"), and a re-added stack collided
  with Revit's append-only session name registry (`AddStackedItems` → "The name already exists" → caught →
  button silently never appeared, unfixable until restart). `GetLivePanelItemNames` maps each key to the set
  of live names it owns; the stack case reuses `StackIsBuildable` (made `internal` for this). Step 3 hides
  removed sets; Step 7 restores/builds/warns on a mix. `RestoreItemIconAndTracking` recurses into dropdown
  children because their tracking was dropped on removal — visibility alone left icons stuck on the last
  theme (the TASK-101 symptom class).
- **Evidence:** RV1-B smoke.
- **Rejected:** Building a partial composite in-session (collides with existing names; registry is
  append-only).
- **Superseded entries:** —

## Hot-reload sync · surviving keys get a content diff (Step 7b)
- **Date / task:** TASK-102 (second smoke round).
- **Rule now:** `ribbon.md` › Step 7b bullet.
- **Why:** A composite whose top-level key is unchanged can still change inside (child renamed/added/removed)
  — invisible to the key diff, which left the old child visible-but-unregistered ("Proxy dispatch failed — no
  registry entry" on click) and never materialised the new name. Unlike panel items,
  `PulldownButton.AddPushButton` works post-startup, so `SyncDropdownContents` builds new dropdown items live
  (appended; reordering and removed separators need a restart). `RibbonLeafWalker.EnumerateButtonLeaves` is
  the single-button surface this uses.
- **Evidence:** Second smoke round.
- **Rejected:** Grafting new children into an existing stack (no API).
- **Superseded entries:** —

## Manifest validation · `name:` uniqueness is fatal at load
- **Date / task:** TASK-103.
- **Rule now:** `ribbon.md` › *`name:` uniqueness is fatal at load*.
- **Why:** The slot key is `(module, panel-name, name)` — tab not included. Duplicates silently deduped onto
  one slot (cross-wired dispatch) and threw "The name already exists" from `AddStackedItems` at startup.
- **Evidence:** `ModuleManifest.Validate()` rejects them with a message naming duplicate and panel.
- **Rejected:** `ValidateRibbon`'s soft tier — ambiguous identity is a dispatch-correctness hazard, not a
  cosmetic per-element problem.
- **Superseded entries:** —

## Hot-reload sync · in-session adds need a forced AdWindows re-layout; placement is approximate
- **Date / task:** TASK-104.
- **Rule now:** `ribbon.md` › *Revit platform limits*.
- **Why:** A post-startup `panel.AddItem` lands in Revit's API model, but the AdWindows presentation does not
  pick it up — invisible until restart. Step 7c toggles the owning panel's `Visible` false → true. Revit has no
  insert-position API: (1) a new button renders last regardless of declared position until restart;
  (2) `AddSlideOut` is a one-way switch — on a panel that declares a slideout, an in-session addition lands
  IN the slideout. Step 7 logs an explicit note when that happens.
- **Evidence:** Verified in the RV1-B smoke, round 3; `AdWindowsBridge.PanelContainsItem` is the probe.
- **Rejected:** —
- **Superseded entries:** —

## Reload paths · both now diff through SyncModuleButtons
- **Date / task:** TASK-104 documented the limitation; later RBN-01/02 work closed it (rule rewritten in the
  2026-11 condensation after checking `ModuleLoader.ReloadAll`).
- **Rule now:** `ribbon.md` › *Hot-reload sync* intro.
- **Why:** The earlier rule said only `ReloadModule` → `SyncModuleButtons` diffed, while "Reload Modules"
  (`ReloadAll` → `RebuildModule`) only re-registered/re-showed, so a newly added button appeared only via the
  dev prompt or a restart. Current source: `ReloadAll` captures old ribbon configs by `DirectoryPath` and
  calls `SyncModuleButtons` per active module ("identical to the single-module ReloadModule path (RBN-01/02)");
  `RebuildModule` is now only called from `EnableModule`. The Information-level
  `SyncModuleButtons: added new button …` log line remains the diagnostic: added-but-invisible → AdWindows
  render issue; no log line → diff miss.
- **Evidence:** `src/RadKit.Revit.Core/Loader/ModuleLoader.cs` `ReloadAll`.
- **Rejected:** —
- **Superseded entries:** the "Two reload paths still differ (documented limitation)" paragraph.

## ProxyNaming · single source for slot-free composite names
- **Date / task:** TASK-076 (QC-09), extended TASK-098.
- **Rule now:** `ribbon.md` › *`ProxyNaming`*.
- **Why:** `ExhaustedProxyName` (producer `BuildExhaustedPlaceholder`, consumer `ResolveLeafProxyName`) and,
  since TASK-098, `PulldownFaceName`/`SplitFaceName` (producer `CreateButtonData`, consumer
  `GetLivePanelItemNames`) are cross-cutting state: live items built earlier in the session carry them in
  `Name`.
- **Evidence:** `ProxyNamingTests` pins the byte-exact formats.
- **Rejected:** —
- **Superseded entries:** —

## ButtonBuildContext · per-build values travel as one record
- **Date / task:** TASK-077 (QC-08).
- **Rule now:** `ribbon.md` › *`ButtonBuildContext`*.
- **Why:** The readonly record struct (`PanelName`, `ModuleGuid`, `AssemblyPath`, `IsDark`, `ModuleIconDir`,
  `RibbonState`) replaced 5–6 loose parameters threaded through `BuildButton`/`CreateButtonData`/
  `BuildExhaustedPlaceholder`/`FinishButton`/`BuildStack`/`BuildPulldownItem` (peaking at 10 params);
  TASK-057 had once added three parameters solely to reach a leaf. `For` performs derivations `BuildButton`
  used to do per button — equivalent because the theme cannot change mid-build on the UI thread. Pre-TASK-077
  these ran under the per-button catch (T-03-08 one-bad-button isolation), hence keeping `For` inside a catch
  in `BuildPanel`. `SyncModuleButtons` Step 7 builds the record from its own `isDark`/`moduleIconDir`/
  `ribbonState` locals — one derivation per sync pass, shared with the restore path.
- **Evidence:** —
- **Rejected:** Giving `ResolveAvailability` the context — `RegisterModuleButtons` iterates walker leaves with
  no `RibbonState`/icon state; building one there would be noise.
- **Superseded entries:** —

## Known quirk · pulldown ResourceLink `availability:` allocates an unused slot
- **Date / task:** preserved byte-for-byte by TASK-088; backlog tech-debt task holds fix options.
- **Rule now:** `ribbon.md` › *Known quirk*.
- **Why:** `BuildPulldownItem`'s link case never sets `AvailabilityClassName`, but `RegisterModuleButtons`
  (previously `RegisterButton`) calls `ResolveAvailability` for it on every reload. A refactor must not change
  registration behaviour.
- **Evidence:** Re-checked in source 2026-11: link case still has no `AvailabilityClassName`.
- **Rejected:** Fixing it inside the refactor.
- **Superseded entries:** —

## RibbonSyncReport · sync outcomes classified, presentation caller-owned
- **Date / task:** TASK-106 (also TASK-065 for the no-per-button-dialogs rule; TASK-104 for the
  approximate-placement tier).
- **Rule now:** `ribbon.md` › *`RibbonSyncReport`*.
- **Why:** `SyncModuleButtons` returns a Revit-free `RibbonSyncReport` (`Ribbon/RibbonSyncReport.cs`) with
  three honesty tiers: `Applied` (incl. new/renamed dropdown items — deliberately tier 1),
  `ApproximatelyPlaced`, `RestartRequired`. `ModuleLoader.ReloadModule` returns the report (null on failed
  reload); `ReloadAll` returns the list. `App.ReloadModule(guid, uiApp, publishNotice)` defaults to publishing
  (single-module Management-dialog path); `DevReloadHandler` passes `false` and publishes the batch once.
  Log-line pairing is TASK-106 AC#4 — the Log pane is the developer surface. Notice text: tier-2 section
  ("Working now — final position applies after a Revit restart") always precedes tier-3 ("Applies only after a
  Revit restart"); module-id prefixes appear only when >1 module in the batch carries advisories. The RV1-F
  updater (UP-05) consumes the same report for its "update installed" UX.
- **Evidence:** `RibbonSyncReportTests` pins `ComposeNoticeLines`.
- **Rejected:** Per-button dialogs (TASK-065); a second outcome channel for the updater.
- **Superseded entries:** —

## A panel belongs to one module (TASK-150, decision-016, 2026-12-09)

- **Rule changed:** `ribbon-highlight.md` no longer carries the "panel shared by two modules" badge limitation.
  Panels are no longer shared: `PanelOwnership` (Revit-free, session-long) records each (tab, panel) owner;
  `PanelPlan` and `BuildModuleRibbon` skip a second module's panel of the same name with a Warning naming both.
- **Why:** module-naming.md said panels merge by name, `RibbonConfig` said a panel belongs to one module, and
  nothing enforced either; one module's disable or failed reload could hide another module's buttons (03 CQ-12).
- **Evidence:** `PanelPlanTests` (conflict, same-module reuse, other-tab, session claim).
- **Rejected:** merging by name with reference-counted panel ownership (decision-016's alternative).
- **Superseded entries:** the shared-panel badge limitation (TASK-064 era).

## 2026-12-09: dropdown resource-link items honour `availability:` (TASK-097)

- Removed the "Known quirk" entry: BuildPulldownItem's link case now sets AvailabilityClassName through
  ResolveAvailability, like push items and top-level links, so the slot RegisterModuleButtons reserved on reload is
  now used. An absent key resolves to DocumentOpen, which matches Revit's default for an empty class, so
  unannotated links behave as before. Pinned in-Revit by RibbonIntegrationTests.AssertDropdownLinkAvailability
  (the fixture's split button gained a no-document link).

## 2026-12-11: a panel-level diff against what was built (TASK-192)

- **Change:** `RibbonSyncPlanner` (Revit-free) decides every sync against `ModuleRibbonState.Materialised`;
  `SyncModuleButtons` only carries the plan out, so Enable, a retry, an update and a rollback share it and the
  loader no longer carries "the ribbon before" (`RibbonBeforeUpdate`, `RebuildModule` deleted). New panels are
  built in session; removed ones hidden and shown again.
- **Correction:** the platform-limits entry said the item-name registry was session-wide in effect (and a
  ModuleLoader comment said "globally"). An in-Revit test moved a panel to another tab: its button was built
  there under the same name with no error, on 2025.5, 2026.5 and 2027.3. The registry is per panel.
- **Review find:** a sync that threw part-way left the kept panels' baseline at the old version, so a rollback
  planned nothing. Each action is now guarded and the baseline written in a `finally`; pinned in-Revit by
  `Reload_WhenOneChangeThrows_…` through the `RibbonBuilder.FaultForTest` seam.
- **Rejected:** an Output notice for a clean panel add (TASK-106: nothing when all applied).

## 2026-12-13: the dead AdWindows reflection is deleted (TASK-197)
- **Change:** `RemoveButtonFromPanel`, `RemovePanel` and `CleanRevitPanelCache` had no callers (audit CQ-44), so
  they and the rule bullet that guarded `RemoveButtonFromPanel`'s walk are gone. The bullet now says nothing removes
  a ribbon item or panel: the append-only name registry is why hiding replaced removal.
