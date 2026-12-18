---
paths:
  - "**/Ribbon/**"
---

# Ribbon rules — RadKit

Proxy-slot pools and exhaustion: `commands.md`. Icon cache and hot-reload icon maps: `icons.md`.
Highlight badges: `ribbon-highlight.md`. Background, task IDs and rejected designs: `.claude/history/rules/ribbon.md`.

## Revit platform limits the ribbon layer is built around

- Revit's ribbon item-name registry is **append-only for the session, per panel**: a name added to a panel
  once can never be added to it again ("The name already exists"), so hide (`Visible = false`), never
  rebuild; another panel takes the name (`Reload_APanelMovedToAnotherTab…`).
- Panels and panel items cannot be removed, only hidden; ribbon state therefore persists for the session.
- Items always **append** at the panel end (no insert-position API); after `AddSlideOut` the panel end
  *is* the slideout, so an in-session add lands inside it.
- A post-startup `panel.AddItem` is invisible until AdWindows re-lays out: after any in-session add,
  toggle the owning panel's `Visible` false → true (step 6 of `SyncModuleButtons`).
  `AdWindowsBridge.PanelContainsItem` is the diagnostic probe.
- `PulldownButton.AddPushButton` does work post-startup, so dropdown items can be built live;
  new children inside an existing stack cannot.

## `AdWindowsBridge` reflection degrades, never throws

- Wrap every reflection site into `Autodesk.Windows` internals so a miss returns `false`/`null`/no-op,
  never an exception escaping a reload (internals change between years); warn with `RevitVersionLabel`.
- Guards add catch/attribution only. The class is behind the load wall: smoke it per year. Nothing removes a
  ribbon item or panel (the name registry is append-only): hide it instead.

## `RibbonLeafWalker` is the only manifest walk

Never hand-roll another tab → panel → button → (stack children / dropdown items) traversal; project over
`Ribbon/RibbonLeafWalker.cs`. Pick the surface by consumer semantics:

| Surface | Use for |
|---|---|
| `EnumeratePanels` | the hot-reload planner's panel universe — every `(tab, panel)`, duplicates included |
| `EnumerateTopLevel` | the hot-reload diff key universe — every top-level button (of a ribbon, or of one panel), composites/markers as opaque keys, no gates |
| `EnumerateBuildableLeaves` | anything that consumes proxy slots or mirrors the built ribbon (icon/highlight maps, `RegisterModuleButtons`) |
| `TryProjectDirectLeaf` | the diff's per-key projection; null for composites, markers, gate failures |
| `EnumerateButtonLeaves` | one button's leaves (dropdown content diff) |

- The presence gates live only in `VisitButton`'s type-switch; change it in lockstep with
  `CreateButtonData`/`BuildPulldownItem` (pinned by `RibbonLeafWalkerTests`).
- **Stack gates are stack-level, all-or-nothing** (`StackIsBuildable`, mirroring `BuildStack`): 2–3
  children; a nested Stack/Separator/Slideout invalidates the stack; Pulldown/SplitButton children are
  always valid (pool exhaustion still yields placeholder data). Without this, an invalid stack's valid
  siblings leak phantom slot assignments and `CommandRegistry` entries.
- Slot-assignment order equals walker order (declaration order, DFS, children in place of their parent);
  never reorder the walk.
- When a consumer needs a field the leaf lacks, widen `RibbonLeaf`; never give it a reference to the
  underlying `ButtonConfig`/`PulldownItem` (consumers would re-diverge on per-type access).
- Keep the walker free of `Autodesk.Revit.*`/`System.Windows.*` (headless-tested; see `testing.md`).

## Hot-reload sync (`SyncModuleButtons`)

Every ribbon change after startup (reload, Reload all, Enable, a retry, an update or rollback) goes through
`SyncModuleButtons`, which only carries out `RibbonSyncPlanner`'s plan. Put every new keep/hide/build decision in
the planner, with a headless test (`RibbonSyncPlannerTests`), never in the executor. The executor guards
each action (one that throws is `RestartRequired`, the rest go on) and baselines kept panels in a `finally`.

- Diff against `ModuleRibbonState.Materialised` (what was built, per `(tab, panel)`), never a manifest: record a
  panel only where built (`Own`) or synced. A refused panel is absent and a failed button is out of its panel's
  baseline (`RibbonSyncPlanner.Built`), so the next sync retries either; a limit never lifts, so its refusal is
  remembered (`Refused`). A panel declared twice in a tab is one, merged config.
- A panel no longer declared is hidden whole, its items untouched; declared again, it is shown and diffed
  against the config it was hidden with. Build only new panels (`BuildModuleRibbon(…, only)`): re-entering a
  built panel collides in the name registry. A new panel Revit refuses otherwise is `RestartRequired`.

- A top-level key owns the **set** of live item names `GetLivePanelItemNames` gives (stack → each child,
  pulldown/split → its face, markers and gate failures → none). The button rules (hide a removed key;
  restore, build, or for a mix restart an added one; content-diff a survivor) are pinned in `RibbonSyncPlannerTests`.
- `RestoreItemIconAndTracking` must recurse into a restored pulldown/split face's `GetItems()`, or the
  dropdown icons stay stuck on the last theme. Dropdowns are reconciled inside the live face
  (`SyncDropdownContents`: new items append; reordering and removed separators need a restart).
- Log `SyncModuleButtons: added new button …` at Information on each in-session add, saying when it
  lands in a slideout, so "my button didn't appear" is diagnosable.

## `name:` uniqueness is fatal at load

The slot key is `(module, panel-name, name)` — tab not included — so every non-blank name in a panel
(top-level, stack children, dropdown items) must be unique. `ModuleManifest.Validate()` rejects
duplicates as a module `Error` (fatal tier, not `ValidateRibbon`'s soft tier): duplicates cross-wire
dispatch onto one slot and throw "The name already exists" at startup.

## `ProxyNaming` owns every slot-free live-item name

`ExhaustedProxyName`, `PulldownFaceName` and `SplitFaceName` live only in `Ribbon/ProxyNaming.cs`; never
format these names inline. Live items built earlier in the session carry these names, so a format change
breaks icon/highlight/diff matching until Revit restarts (`ProxyNamingTests` pins the formats).
Exhausted placeholders resolve through `ResolveLeafProxyName`, so the diff can hide/restore them too.

## `ButtonBuildContext` carries per-build values

- Build it once per panel via `ButtonBuildContext.For(record, panelName, assemblyPath)` inside
  `BuildPanel`'s catch — `BuildModuleRibbon` has no surrounding try, so an escaping derivation
  exception would abort the module's whole ribbon.
- `SyncModuleButtons` constructs the record directly from its own locals, shared with the restore path,
  so the two cannot drift.
- Add a new per-build value to the record and `For`; never thread it back as a loose parameter.
- Leave `ResolveAvailability`'s narrow signature alone: `RegisterModuleButtons` calls it from walker
  leaves and has no context.

## `RibbonSyncReport` — the ribbon layer classifies, callers present

- Classify every sync outcome as `Applied`, `ApproximatelyPlaced` (works now, appended at panel end or
  in the slideout — never call it restart-required) or `RestartRequired` (partial composites, new stack
  children, failed adds or changes, a new panel Revit refuses or that no application can build, an added slideout,
  a removed separator or slideout). Key markers by type and occurrence: they share the blank name.
  Plan nothing for what is never built: a report claims a change. A top-level separator has no name or API item
  (`AddSeparator` returns nothing), so it can never be hidden: one removed in session stays until a restart.
- Never present from the ribbon layer and never show per-button dialogs. Publish through
  `RibbonSyncNotice.Publish(reports)`: one coalesced Output block per batch, shown as a toast (TASK-394), nothing
  when all outcomes are `Applied`.
- A batch caller must pass `publishNotice: false` to `App.ReloadModuleAt`, aggregate the reports and
  publish once (as `DevReloadHandler` does), or a multi-module reload spams N notices.
- Pair every `report.Add` with a log line; adding a sync outcome means adding both.
- Notice text comes from `RibbonSyncReport.ComposeNoticeLines` (pinned in `RibbonSyncReportTests`).
- The updater consumes this same report; never add a second outcome channel.
