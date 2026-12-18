# History: .claude/rules/wpf.md

Covers `.claude/rules/wpf.md` and the files split out of it on 2026-11-08 (rules-plus-history
condensation): `wpf-templates.md` (DataGrid/ComboBox/TextBox templates), `ui-service.md`
(`IRadKitUiService`), `icons.md` (icon cache, PNG hot-refresh, icon re-derivation, dropdown icons) and
`ribbon-highlight.md` (per-button highlight badges). Before the split, `wpf.md` was 691 lines / ~47 KB
with paths `**/UI/**`, `**/Icons/**`, `**/*Window.cs`, `**/*Pane.cs`, `**/*Dialog.cs`; the union of the
new files' paths covers all of those. Output/Log window model rules had already moved to
`output-window.md` before this split.

## Split · wpf.md broken into five path-scoped files
- **Date / task:** 2026-11-08 · rules-plus-history harness adoption
- **Rule now:** `wpf.md` (theming/scope/windows), `wpf-templates.md`, `ui-service.md`, `icons.md`, `ribbon-highlight.md`
- **Why:** 47 KB loaded on every UI edit; code tours and narrative read like current instructions.
- **Evidence:** —
- **Rejected:** keeping one file (over budget); folding icon/highlight rules into `ribbon.md` (owned separately, and icon rules also govern `Icons/**` and the dev-mode watcher).
- **Superseded entries:** —

## WPF-UI go/no-go · GO with the split-scope pattern
- **Date / task:** 2026-06-17 · TASK-1.11 re-spike (reverses TASK-1.6 no-go)
- **Rule now:** `wpf.md` › WPF-UI split scope
- **Why:** WPF-UI (lepoco/wpfui 4.3.0) controls can produce correct dark/light visuals in Revit's WPF host only if ThemesDictionary (`Theme/Dark.xaml`/`Light.xaml`, ~280 brush keys) sits at `Application.Current.Resources` — `DynamicResource` in control templates walks up to app scope — and ControlsDictionary (`Wpf.Ui.xaml`, templates + ~38 implicit styles) sits at each RadKit window's `Resources`, so implicit styles are confined to the window and cannot affect Revit's own controls. ThemesDictionary is merged once in `App.OnStartup()` via `ThemeManager.MergeInitialWpfUiTheme(isDark)` and swapped atomically on every `ThemeChanged` via `ThemeManager.SwapWpfUiThemeDict` (in-place `dicts[idx] = next`).
- **Evidence:** `WpfUiSplitScopeTests`; AC records in `docs/decisions/2026-06-18-wpf-spike-ac-records.md`.
- **Rejected:** the TASK-1.6 no-go, archived in `docs/decisions/2026-06-18-wpf-superseded-spikes.md`.
- **Superseded entries:** TASK-1.6 no-go.

The removed code samples were: Core window — `ThemeManager.ApplyWpfUiControls(this)` first, then `SetResourceReference(BackgroundProperty, "RadBackgroundBrush")`, then `new Wpf.Ui.Controls.Button { Content = "Save", Appearance = ControlAppearance.Secondary }`. Module window — `Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Wpf.Ui;component/Resources/Wpf.Ui.xaml", UriKind.Absolute) })` because module windows cannot call Core's `ThemeManager` across the ALC boundary; `Wpf.Ui` resolves via the Default ALC (`DelegateToDefaultPrefixes`).

## Accent colour · never use ControlAppearance.Primary
- **Date / task:** 2026-06-17 · TASK-1.11 (reaffirmed TASK-1.8/1.9, TASK-30)
- **Rule now:** `wpf.md` › Never use `ControlAppearance.Primary`
- **Why:** Primary uses the Windows system accent brush. Revit does not call WPF-UI's `WindowsThemeManager`, so the accent palette is never seeded from the OS: dark mode renders a charcoal Primary button (low-contrast dark-on-dark), light mode a near-white one (nearly invisible).
- **Evidence:** visual check in Revit during the spike. Escape hatch if a brand accent is required: `Application.Current.Resources["SystemAccentColor"] = Color.FromRgb(0x00, 0x78, 0xD4);` once after `MergeInitialWpfUiTheme` (not currently used anywhere in `src/`).
- **Rejected:** —
- **Superseded entries:** —

## Code-only windows · no XAML in modules
- **Date / task:** 2026 · M1 (ALC design)
- **Rule now:** `wpf.md` › Code-only windows
- **Why:** collectible `AssemblyLoadContext` breaks pack-URI resolution for assemblies loaded outside the Default ALC; any module window loading `pack://application:,,,/ModuleId;component/` throws at runtime. Build with `StackPanel`/`Grid`/`Border`/`TextBlock` in C#. Core windows are not collectible and could use XAML, but code-only keeps consistency.
- **Evidence:** also recorded in user memory `feedback_wpf_alc_no_xaml`.
- **Rejected:** —
- **Superseded entries:** —

## Rich-text pane · plain RichTextBox, not WPF-UI's
- **Date / task:** 2026-06 · TASK-1.10 (OutputWindow)
- **Rule now:** `wpf.md` › Rich-text panes
- **Why:** `Wpf.Ui.Controls.RichTextBox` + `ApplyWpfUiControls` in a window that also has plain `ComboBox`/`TextBox` applies WPF-UI implicit styles to all standard control types in the window. In Revit's host those templates fail (`XamlParseException` in `LoadTemplateXaml`, `ExceptionCode=0xe0434352`) because `StaticResource` lookups in the BAML-compiled template cannot reach across scope boundaries to WPF-UI brush keys. The crash appears only on first measure (e.g. tab switch), not at construction. WPF-UI chrome is irrelevant for read-only panes (`BorderThickness = 0`, `Rad*Brush` colours); only the `FlowDocument` matters.
- **Evidence:** manual Revit repro.
- **Rejected:** —
- **Superseded entries:** —

Removed pane details now derivable from `OutputPane`/`LogPane` (and covered by `output-window.md`): `FlowDocument.PagePadding` replaces `TextBox.Padding`; header/attribution runs use `run.SetResourceReference(TextElement.ForegroundProperty, "RadAccentBrush")`; severity badge brushes `_brushVrb … _brushFat` (now in `LogPane.cs`); separator `new BlockUIContainer(new Border { Height = 1 })` + `RadBorderBrush`; inline composition via an `_openOutputParagraph` cursor (`Inline` entries append `Run`s, `Line`/structural entries close it); full rebuild on filter change for the old FlowDocument Log pane (superseded by the DataGrid + `ICollectionView` below).

## Pattern A vs Pattern B · window-scope vs per-control ControlsDictionary
- **Date / task:** 2026 · TASK-10 (Pattern B helper from TASK-1.8/1.9; helper moved to `DialogChrome` TASK-30)
- **Rule now:** `wpf.md` › Pattern A vs Pattern B
- **Why:** Pattern A (`ModuleManagementDialog`) is safe only with Buttons/TextBlocks/Borders/ScrollViewer; plain `Button`/`ScrollViewer` pick up WPF-UI implicit styles automatically and `Wpf.Ui.Controls.Button` with `Appearance` gives semantic colour. Pattern B (OutputWindow) merges on the button element because a window-scope merge crashes ComboBox/TextBox template loads (same root cause as the rich-text entry). The `MakeToolbarButton(string content, int minWidth = 64)` helper was originally a private static in `OutputWindow` (TASK-1.8/1.9) and now lives in `DialogChrome` as `public static`, used by `OutputPane` and `LogPane`.
- **Evidence:** TASK-1.12 scope finding: an **ancestor**-scope merge breaks a plain ComboBox/TextBox; a **sibling**-scope merge is safe.
- **Rejected:** —
- **Superseded entries:** the note that "`TextBox` retains partial Aero2 theming — `Background` may show Windows default in dark mode" was fixed by TASK-15 (see TextBox entry).

## Custom title bar · WindowChrome, not FluentWindow
- **Date / task:** 2026 · M2.6
- **Rule now:** `wpf.md` › Pattern A vs Pattern B (last bullet)
- **Why:** the keep-on-top pin lives beside min/max/close. `OutputWindow` uses `WindowStyle=None` + `ResizeMode=CanResize` + `WindowChrome` (CaptionHeight 32, ResizeBorder 6), its own title bar (title + pin `ToggleButton` + min/max/close `Button`s), each `SetIsHitTestVisibleInChrome(true)`. Caption buttons use a code-built `ControlTemplate` (Border + ContentPresenter; hover → `RadBorderBrush`, close hover → red, pin checked → `RadAccentBrush`). Maximised state insets the root by 7 px (WindowChrome content overflow) and swaps the maximise glyph. WPF-UI `FluentWindow`/`TitleBar` were rejected because they merge ControlsDictionary at window scope and crash the Log tab's plain ComboBoxes.
- **Evidence:** spike status at the time: custom non-client chrome in Revit's owned-window host needs manual verification; fallback is a tab-strip pin with default OS chrome.
- **Rejected:** `FluentWindow`/`TitleBar`.
- **Superseded entries:** —

## Output blocks and auto-show · moved to output-window.md
- **Date / task:** 2026 · M2.5/M2.6, superseded by TASK-29/30/31
- **Rule now:** `output-window.md` (history model, `OutputPane`); `wpf.md` keeps only the ExternalEvent and `IsDocumentEnabled` rules.
- **Why:** M2.6 text said each command's output is a FlowDocument `Section` inserted at `Blocks[0]`, with `CoreOutputChannel.BeginCommand`/`EndCommand` lazy flush via `OutputBlockText`/`OutputBlockState`, and an `EnsureBlock()` implicit top block. At 2026-11-08 `EnsureBlock`/`Blocks.Insert` no longer exist: `OutputPane` appends sections in newest-first order from `OutputHistory`, and `OutputBlockState` is owned by `OutputHistory`. Kept warning (now in `output-window.md`/`testing.md`): don't put unit-tested logic on `CoreOutputChannel` — it references `ElementId`, so loading it needs `RevitAPI.dll` (`FileNotFoundException` headless). `OutputWindow.EnsureVisibleForOutput()` creates+shows the window on the Output tab when hidden and no-ops when visible (no focus theft); `CoreOutputChannel.Core` is never invoked, so framework writes don't pop the window.
- **Evidence:** grep of `src/` on 2026-11-08.
- **Rejected:** —
- **Superseded entries:** M2.6 "per-command output blocks" bullet.

## Element links · ExternalEvent + IsDocumentEnabled
- **Date / task:** 2026 · M2.5 (linkify), TASK-30 (ExternalEvent fix)
- **Rule now:** `wpf.md` › Rich-text panes, › Element selection from modeless UI
- **Why:** `IOutputChannel.WriteElementLink(ElementId, label?)` renders a `RadAccentBrush` `Hyperlink` (`OutputEntryKind.ElementLink`; id on `OutputEntry.ElementIdValue` as raw `long`, so buffered history holds no Revit references). Two independent failures were found: (1) the window is modeless, so a click runs outside the API context; `SetElementIds`/`ShowElements` threw `Autodesk.Revit.Exceptions.InvalidOperationException` ("Cannot execute this API outside of the API context"), historically swallowed by a `catch`, so clicks silently did nothing. Fix: `RevitElementSelection` records the id and raises an `ExternalEvent` (same bridge pattern as `DevReloadHandler`), created by `RevitElementSelection.Initialize()` in `App.OnStartup`; the handler uses `Execute(UIApplication)`, not `CommandRegistry.CurrentUiApplication`. (2) a read-only `RichTextBox` makes hyperlinks inert unless `IsDocumentEnabled = true` (`OutputPane.MakeReadOnlyRichTextBox`). The Locate button (a real `Button`) was unaffected by (2), hence the diagnostic "Locate works but links don't".
- **Evidence:** manual Revit repro.
- **Rejected:** —
- **Superseded entries:** —

## ALC whitelist and Wpf.Ui deployment
- **Date / task:** 2026-06 · TASK-1.11 (whitelist), TASK-093 (deployment)
- **Rule now:** `wpf.md` › Shared WPF assemblies
- **Why:** `"Wpf.Ui"` was added to `DelegateToDefaultPrefixes` (`ModuleLoadContext.cs`) so module windows can reference `Wpf.Ui.Controls.*` without type-identity exceptions. `Wpf.Ui.dll` previously carried `ExcludeAssets="runtime" Private="false"`, keeping it out of every build output; dev machines ran on stale pre-flag copies in `Addins\{year}` and a fresh install crashed on the first WPF-UI control. Since TASK-093 it is a plain `PackageReference` deployed beside `RadKit.Revit.Core.dll`. `Material.Icons.WPF` (M2.6) is Core-only with runtime included.
- **Evidence:** fresh-install crash.
- **Rejected:** further third-party WPF toolkit prefixes without a spike.
- **Superseded entries:** —

## Log pane · FlowDocument Table rolled back
- **Date / task:** 2026-06-18 · TASK-1.7 / TASK-1.12
- **Rule now:** `wpf-templates.md` › DataGrid
- **Why:** columnar Log pane via FlowDocument `Table` was attempted and rolled back; full write-up in `docs/decisions/2026-06-18-wpf-superseded-spikes.md`.
- **Evidence:** —
- **Rejected:** FlowDocument Table.
- **Superseded entries:** —

## Log pane · plain DataGrid, never Wpf.Ui DataGrid
- **Date / task:** 2026-06-18 · TASK-1.12
- **Rule now:** `wpf-templates.md` › DataGrid
- **Why:** `Wpf.Ui.Controls.DataGrid` templates resolve WPF-UI brush keys via `StaticResource`, which no element-scope merge can satisfy — crash on first measure (`0xe0434352` in `LoadTemplateXaml`); not retryable with another merge point. Options compared, AC evidence and the ComboBox regression root cause: `docs/decisions/2026-06-18-wpf-spike-ac-records.md`. Sort indicator: default Aero2 `DataGridColumnHeader` arrow is hard-coded `#444`, invisible on `RadBackgroundBrush` `#2D2D2D`; template is root `Border` (`TemplateBinding Background/BorderBrush`) → `DockPanel` with a right-docked `TextBlock "SortArrow"` (`Collapsed`, `TemplateBinding Foreground`) + `ContentPresenter`, two triggers on `SortDirectionProperty` (`Ascending` → "▲", `Descending` → "▼", both `Visible`). Now `LogPane.BuildColumnHeaderTemplate` (was `OutputWindow`). Virtualisation preconditions: default `EnableRowVirtualization=true` + `VirtualizationMode.Recycling` + `ScrollViewer.CanContentScroll=true`. `CollectionViewSource` with `Filter = o => PassesLogFilter((LogEntry)o)` and `_logView.Refresh()` replaced the manual `Blocks.Clear()` rebuild; the view auto-tracks new entries.
- **Evidence:** manual Revit repro; AC records above.
- **Rejected:** `Wpf.Ui.Controls.DataGrid`; FlowDocument Table.
- **Superseded entries:** "Full-rebuild on filter change" rich-text bullet (for the Log pane).

## ComboBox · code-only template, relocated to DialogChrome
- **Date / task:** 2026 · TASK-1.12 era (OutputWindow), relocated TASK-15
- **Rule now:** `wpf-templates.md` › ComboBox
- **Why:** Aero2 `ComboBox` paints the collapsed chrome from `SystemColors.WindowBrush`; Revit never updates `SystemColors` on theme toggle, so `SetResourceReference(BackgroundProperty, "RadBackgroundBrush")` has no visible effect. The fix replaces the template with one bound to `TemplateBinding`/`DynamicResource Rad*Brush`. Structure: root `Grid` (one cell, three layers) → `Border "OuterBorder"` (visual only, `IsHitTestVisible=false`) containing a `DockPanel` with `Border "ArrowBorder"` (Dock.Right, 18 px, left separator, transparent, "▾" `TextBlock` with `TemplateBinding Foreground`) and `ContentPresenter "ContentSite"` (SelectionBoxItem); `ToggleButton` (transparent template, `Focusable=false`, `ClickMode=Press`, `IsChecked` TwoWay → `IsDropDownOpen`); `Popup "PART_Popup"` (`IsOpen` TwoWay → `IsDropDownOpen`, `Placement=Bottom`) → `Border` (DynRes `RadBackgroundBrush`/`RadBorderBrush`) → `ScrollViewer` (MaxHeight → MaxDropDownHeight) → `ItemsPresenter`. Triggers: `IsEnabled=false` → `OuterBorder.Opacity 0.5`; `IsDropDownOpen=true` → `ArrowBorder.Background = RadBorderBrush`. `BuildComboBoxItemStyle()`: `Border "ItemBorder"` (transparent, Padding 6 3), `IsHighlighted` → `RadBorderBrush`, Foreground DynRes `RadForegroundBrush`. `ApplyComboBoxTheme` sets Foreground/Background/BorderBrush resource references plus `Template` and `ItemContainerStyle`. Without the `ToggleButton` the ComboBox rendered correctly but was unresponsive: `ComboBox` relies on the template's toggle, not its own `OnMouseLeftButtonDown`, to set `IsDropDownOpen`. TASK-15 moved `ApplyComboBoxTheme`/`BuildComboBoxTemplate`/`BuildComboBoxItemStyle` from `OutputWindow` to `DialogChrome` (`internal static`), behaviour-identical, so `SelectFromList`'s group drop-down can reuse it via `DialogChrome.ThemedComboBox()`; naming the factory `ComboBox()` shadowed the type (CS0119).
- **Evidence:** manual Revit repro of the unresponsive ComboBox.
- **Rejected:** `SetResourceReference` alone.
- **Superseded entries:** —

## TextBox · dark-mode template
- **Date / task:** 2026 · TASK-15
- **Rule now:** `wpf-templates.md` › TextBox
- **Why:** same `SystemColors` root cause as ComboBox. `DialogChrome.BuildTextBoxTemplate()` (applied in `DialogChrome.TextBox()`): root `Border` `TemplateBinding`s Background/BorderBrush/BorderThickness/Padding around a `ScrollViewer` named `PART_ContentHost` (WPF hosts the editable text/caret there). Triggers: `IsEnabled=false` → Opacity 0.5; `IsKeyboardFocused=true` → BorderBrush DynRes `RadAccentBrush`. Fixed the `SelectFromListWindow` filter box and `AskValueWindow` (`AskForString`). The borderless transparent label `TextBox`es in `SelectFromListWindow.BuildLabelPanel` were deliberately left on Aero2.
- **Evidence:** manual Revit check.
- **Rejected:** —
- **Superseded entries:** the TASK-10 note that TextBox `Background` may show Windows default in dark mode.

## IRadKitUiService · Core-owned dialogs for modules
- **Date / task:** 2026 · M2.5 (typed wrappers + grouping TASK-15)
- **Rule now:** `ui-service.md`
- **Why:** modules cannot reference Core (not whitelisted) and their windows must be code-only, so PyRevit-`forms`-style dialogs live in Core behind an SDK interface. The SDK is whitelisted, so `IRadKitUiService` is the same `System.Type` in both ALCs and Core's implementation is handed over without proxying. Resolution: `IRadKitServiceProvider.GetService<T>()` → `CoreServices.Get<T>()`; the `RadKitUiService` singleton is registered in `App.OnStartup`; `RadKitCommandBase.Services` is injected by the proxy via the widened `IRadKitCommandInitializer.Initialize`. The window is constructed and `ShowDialog()`-ed by Core code in the default ALC, so pack-URI/WPF-UI resolution never happens from the collectible ALC. Generics: items are opaque `object` (`SelectionListModel.Row.Item`); window modal and released on close. Dialogs are owned by `Process.GetCurrentProcess().MainWindowHandle`. `SelectFromList` used a hand-rolled `CheckBox`/`Border` row list to avoid Aero2 template surprises. Progress pump: a long command blocks the dispatcher, so `ProgressScope.Step/Report` call `Dispatcher.Invoke(() => {}, DispatcherPriority.Background)`. TASK-15: typed wrappers (`SelectViews`/`SelectViewTemplates`/`SelectSheets`/`SelectLevels`) as default interface methods so `FakeRadKitUiService` inherits them; Core overrides enrich sub-labels (sheet number; level elevation via `UnitFormatUtils.Format` against the active document's units, falling back to raw feet). Grouping: `SelectFromListOptions.GroupSelector`/`GroupSelectorTitle`/`DefaultGroup` (PyRevit parity); `Row.Group`; `ApplyFilter(text, group)` ANDs both; `Groups()` returns distinct first-seen; drop-down shown when any row has a group. M2.6 refinements: OK/Cancel on their own row; regex toggle right of the search box (glyph `Magnify`↔`Regex` + accent tint); placeholder is an overlay `TextBlock` tracking the mode; `SelectFromListOptions.ElementIdSelector` drives a per-row Locate button; multi-select labels are read-only transparent `TextBox`es (selectable), toggling stays on the checkbox.
- **Evidence:** `SelectionListModelTests` (headless); typed wrappers verified manually in Revit.
- **Rejected:** abstract Revit-typed members on the interface.
- **Superseded entries:** the old cross-reference "line 442's keep `System.Windows.*` out of SDK signatures" (a stale line number) — the rule itself still holds.

## IconResolver cache
- **Date / task:** 2026-07-03 · TASK-037
- **Rule now:** `icons.md` › `IconResolver` cache
- **Why:** both resolve methods are the chokepoint for all 7 ribbon-icon call sites at the time (`ThemeManager.OnThemeChanged`, `RibbonBuilder` build/sync/rebuild, `App.cs`'s Core panel build). Two `ConcurrentDictionary<string, BitmapImage>` fields so eviction is trivial (embedded Core resources can't change at runtime). `LoadFromStream` already froze bitmaps for Revit ribbon cross-thread safety, so cached entries are immutable. Misses are not cached by deliberate choice over caching the miss/placeholder pairing — keeps placeholder behaviour byte-for-byte unchanged and picks up icons added mid-session. Eviction `ClearModuleCache(moduleIconDir)` removes keys prefixed by the directory and is called inside `ThemeManager.ClearModule`, which already runs on both hot-reload paths before re-resolve, so invalidation can't drift from `_tracked` and no `RibbonBuilder` call site needed editing. `IconResolver` is WPF-only (no `Autodesk.Revit.*`), so it runs headless under `[StaFact]`.
- **Evidence:** `IconResolverTests` (reuse / frozen / no extra disk read after cache / placeholder unchanged / eviction / `ResolveCore` reuse); `docs/decisions/2026-07-03-icon-cache-and-hot-refresh.md`.
- **Rejected:** caching at call sites; caching misses.
- **Superseded entries:** —

## Dev-mode PNG hot-refresh and pending sets
- **Date / task:** 2026-07-03 · TASK-037 follow-up; TASK-065 (QC-02); INT-01/INT-02
- **Rule now:** `icons.md` › Developer-mode `*.png` hot-refresh
- **Why:** with the cache, nothing else would invalidate an icon-only edit, so `DeveloperModeWatcher` also watches `*.png` (`_fsw.Filters.Add("*.png")`). Pipelines: `*.dll` → 800 ms debounce → `DevReloadHandler` ExternalEvent → confirmation `TaskDialog` → `ModuleLoader.ReloadModule`; `*.png` → 800 ms debounce → `IconRefreshHandler` → `ThemeManager.RefreshModuleIcons(dir)` silently (cosmetic, no ALC change). `RefreshModuleIcons` evicts and re-applies `Image`/`LargeImage` to tracked buttons without touching tracking (contrast `ClearModule`). Both handlers share the `IExternalEventHandler` + `SetPending`/`RemovePending` + locked pending-set shape and are created in `App.OnStartup`. TASK-065: the watcher debounces per module but `Raise()` coalesces, so a solution rebuild touching several modules kept only the last `SetPending`; now a `HashSet` drained in `Execute` with one combined prompt ("N modules were rebuilt… Reload all"). INT-01's in-progress guard leaves the queue alone (modules remain rebuilt on disk). INT-02: `App.DisableModule` calls `CancelPendingTimer`, which now cancels both timers and (TASK-065) `RemovePending` on both handlers — belt and braces with the Active re-check.
- **Evidence:** not headless-testable (`Autodesk.Revit.UI`-bound, same wall as `ModuleLoader`; see `loader.md`); manual check with `developer-mode: true`.
- **Rejected:** a shared pipeline for DLL and PNG; a single pending field.
- **Superseded entries:** —

## Icon renames · re-derive from the manifest
- **Date / task:** 2026-07 · TASK-037 follow-up (traversal moved to `RibbonLeafWalker` TASK-064)
- **Rule now:** `icons.md` › Reload paths re-derive icons
- **Why:** `ModuleRibbonState.TrackedButtons` is populated once by `FinishButton` and not refreshed when a `(PanelName, ButtonName)` key survives reload, so reading `IconName` from it discarded renamed `icon:` values forever. `RibbonBuilder.BuildProxyNameToIconMap(ribbon, moduleGuid)` walks the current manifest and maps live item name → icon; live name is the proxy-slot `Type.FullName` (`ProxyTypePool.AssignCommandSlot`/`AssignLinkSlot`, idempotent) or the exhausted-placeholder composite `{moduleGuid:N}_Exhausted_{panel}_{button}` (so pool-exhausted buttons don't drop out of tracking). Originally excluded Pulldown/SplitButton items; TASK-057 added them. Both `SyncModuleButtons` (then "Step 8") and `RebuildModule` look up by `btn.Name`, drop tracking if removed, and write the fresh tuple back so the mirror list stops drifting.
- **Evidence:** manual Revit check (change `icon:`, reload both paths, toggle theme).
- **Rejected:** reading the `TrackedButtons` snapshot.
- **Superseded entries:** —

## Dropdown item icons
- **Date / task:** 2026 · TASK-057
- **Rule now:** `icons.md` › Reload paths (dropdown bullets)
- **Why:** `PulldownItem.Icon` existed in the schema but `RibbonBuilder.BuildPulldownItem` never read it. Pure wiring, no new mechanism or HUML change: `BuildPulldownItem` gained `isDark`/`moduleIconDir`/`ribbonState`; `ApplyIcons(childData, item.Icon, isDark, moduleIconDir, small: false)` before `AddPushButton`; the returned `PushButton` is tracked via `TrackPulldownItem(RibbonItem?, string? icon, string moduleIconDir, ModuleRibbonState)` (no-op without icon) on both real-slot and exhausted-placeholder paths — which also fixed the placeholder path passing dummy `icon: null, isDark: false, moduleIconDir: ""`. `BuildProxyNameToIconMap` gained a Pulldown/SplitButton case keyed like `RegisterButton`'s dropdown slots (same pool); without it the item dropped from tracking on first hot-reload, reintroducing the TASK-037 stale-icon bug. (Since TASK-077 these per-build values travel in `ButtonBuildContext` — see `ribbon.md`.)
- **Evidence:** manual: `AlphaModule`'s `module.huml` already had `icon:` on dropdown items, previously silently dropped.
- **Rejected:** —
- **Superseded entries:** —

## Per-button highlight badges
- **Date / task:** 2026 · TASK-058; TASK-064 (QC-03 slot leak, map-once); TASK-099 (`UpdateAvailable` → `Updated`)
- **Rule now:** `ribbon-highlight.md`
- **Why:** the "New"/"Updated" badge was module-wide (`ModuleManifest.Highlight`, applied via `AdWindowsBridge` reflection into `Autodesk.Windows`). `ButtonConfig`/`PulldownItem` gained nullable `Highlight` (`ModuleHighlightMode?`); nullability is load-bearing for AC #4 (explicit `highlight: none` suppresses even with a module default). Enums deserialize natively via `HumlNamingPolicy.KebabCase` (then `UpdateAvailable` ← `"update-available"`, now `Updated` ← `"updated"`), mirroring `ModuleManifest.Highlight` rather than the manually parsed `Availability` string. `BuildProxyNameToHighlightMap(ribbon, moduleGuid, moduleDefault)` shares `RibbonLeafWalker.EnumerateBuildableLeaves` and `ResolveLeafProxyName` with the icon map; pre-TASK-064 versions leaked proxy slots for soft-skipped buttons (push without `command:`, link without `url:`), and the highlight map had no gates at all. Composite parents use a different naming scheme (`{moduleGuid:N}_Pulldown_{panel}_{name}` / `_Split_`) and ACs scoped "top-level" to push/resource-link. `AdWindowsBridge.SetPanelHighlight`/`ApplyHighlightToItem` were replaced by `ApplyPanelHighlight`/`ApplyResolvedHighlight`, reusing `AdWindowsIdMatchesButtonId` (from `RemoveButtonFromPanel`) and existing `GetAwPanel`/`Highlight`/`Items` fetches so TASK-038's Revit-version guard covers it. TASK-064: `ApplyModuleHighlight` single-panel signature delegates to an `IReadOnlyList<RibbonPanel>` overload; reload loops pass `ribbonState.OwnedPanels`; fast path before map building means zero `ProxyTypePool.Assign*` calls in the common case.
- **Evidence:** `RibbonLeafWalkerTests` (gates); `ModuleManifestDeserializationTests` (TASK-058 also closed a kebab-case multi-word gap, then pinned via `"update-available"`; after TASK-099 the multi-word mapping is pinned by a synthetic enum in `HumlConverterDirectTests`). `BuildProxyNameToHighlightMap` itself calls `ProxyTypePool`, which JIT-loads `RevitAPIUI.dll`, so not headless.
- **Rejected:** non-nullable field; keeping the old flat panel-apply alongside.
- **Superseded entries:** —

## Shared-panel highlight limitation · accepted
- **Date / task:** 2026 · TASK-058
- **Rule now:** `ribbon-highlight.md` (known limitation bullet)
- **Why:** previously a module with default `None` early-returned and never disturbed a sibling's badges in a shared tab+panel. With per-button overrides it must walk the whole panel, and unrecognised sibling items fall back to `None`, possibly clearing the sibling's badge. Proxy-slot names don't embed the owning module GUID, so no cheap ownership test without a redesign. Accepted as an explicit product decision for a narrow edge case.
- **Evidence:** — (also noted in `RibbonBuilder.cs` doc comment).
- **Rejected:** solving it inside TASK-058.
- **Superseded entries:** —

## Window owner: Revit's frame, not Process.MainWindowHandle
- **Date / task:** 2026-12-09 · TASK-250 (the 2026-12 audit's CQ-56, rated Low there)
- **Rule now:** `wpf.md` › Code-only windows (owner bullet)
- **Why:** on Revit 2027.3, RAD·kit > Modules intermittently opened nothing, with no error logged. The process's
  window list before and after the click showed `Process.MainWindowHandle` was a visible, unowned, untitled window
  that was destroyed soon after; .NET returns the first such window in Z-order, which on 2027 is not always the frame.
  Module Management, Output & Log and the UI service's dialogs were owned by it, and a WPF window closes with its
  owner. Revit `TaskDialog`s (Update Modules) were unaffected because Revit owns them. Found by the TASK-159 ribbon
  leg on 2027; the scratch smoke harness had the same flaw when reading the ribbon.
- **Evidence:** `WindowOwnerIntegrationTests` (in-Revit, 2025/2026/2027: the owner is `uiapp.MainWindowHandle`, a
  window titled "Autodesk Revit"; the title search finds the same frame). Symptom re-test: Modules opened and stayed
  open, owned by the frame, in three fresh 2027 sessions.
- **Rejected:** fixing only the harness (it would have hidden the product bug); a retry around `ShowDialog`.
- **Superseded entries:** —

## Check boxes: sync on Checked/Unchecked, and name them for UI Automation
- **Date / task:** 2026-12-09 · TASK-160
- **Rule now:** `wpf.md` › Code-only windows (check-box bullet)
- **Why:** TASK-160's Updates window first kept its selection in step through `CheckBox.Click`. Its AC#2 leg drives
  the window through UI Automation, and `TogglePattern.Toggle` goes through `ToggleButton.OnToggle`, which sets
  `IsChecked` without raising `Click`: a box would show ticked while the selection stayed unticked. A content-less
  `CheckBox` also has an empty UIA name, so neither the leg nor a screen reader could tell the rows apart.
  `SelectFromListWindow` already synced on `Checked`/`Unchecked`.
- **Evidence:** the AC#2 leg (one module, Core only, the Error module only) on 2025/2026/2027 after the change:
  the boxes toggled by name and the results matched the ticks.
- **Rejected:** having the leg click by screen position (still misses a screen reader's Toggle).
- **Superseded entries:** —

## The pickers are modal to every Revit window (TASK-087)
- **Date / task:** 2026-12-10 · TASK-087 (`IRadKitUiService.PickFile` / `PickFolder`)
- **Rule now (`ui-service.md`):** show a `Microsoft.Win32` common dialog through `RevitWindowOwner.ShowModal`; pass a
  picker's start folder through `PickerFolder.Usable`.
- **Why:** `CommonDialog.ShowDialog()` with no owner owns itself to `GetActiveWindow()`: a progress window, a floating
  pane, or (Revit in the background) a hidden window, so Revit stayed clickable mid-command. `ShowDialog(Window)` takes
  only a WPF owner and disables only that owner, while `Window.ShowDialog` disables every enabled window on the thread.
  `ShowModal` gives the dialog a hidden host owned by Revit's frame (centred on it, so the dialog opens over Revit),
  disables the thread's visible, enabled windows and re-enables that list, then returns the focus to the window that
  was active (the host cannot take it, so Windows would pass it to another application). The Windows dialogs throw
  for some unusable start folders (an offline share), so `PickerFolder` passes one only when it is a full path that
  exists.
- **Evidence:** a UIA drive (Beta's tour) on 2025/2026/2027: each picker's owner chain reaches the frame; the frame
  and the Output window are disabled while it is open and enabled after.
- **Rejected:** owning the dialog to a hidden Revit-owned host alone (the dialog disables only the host);
  `ShowDialog(this)` as in `ModuleManagementDialog` (that works only from a WPF window already modal over Revit);
  disabling only the frame (floating panes, the Output window and module windows stayed live; Pass 1 re-check).
- **Superseded entries:** —

## 2026-12-11: the Primary rule enforced (TASK-296)

TASK-168 AC#9 added a Primary Update button to Module Management despite the rule; the owner found it unreadable in
both themes. A source scan test (`WpfAppearanceConventionTests`) now fails on `ControlAppearance.Primary` outside a
comment; the button uses `Success`.

## 2026-12-11: WPF-UI's icon size seeded at app scope (TASK-298)

Found while driving TASK-171 in Revit 2026: Module Management with 8 modules (enough rows to scroll) ended Revit. The
journal named `Wpf.Ui.Controls.SymbolIcon`'s constructor. Measured in a disposable Revit through rvt-mcp: WPF-UI 4.3's
`FontIcon` constructor sets `FontSize` from `UiApplication.Current.Resources["DefaultIconFontSize"]`. `UiApplication`
uses the application's resources once they hold a WPF-UI dictionary, which Core's own start-up theme merge makes true,
and the key lives in the controls dictionary, which the split scope keeps at window scope. So the value was null and
the first `SymbolIcon` (the vertical scrollbar's arrows; also a plain ComboBox or TextBox under the dictionary) threw
inside layout. A short window never scrolled, which is why six modules never showed it.

Fix: seed that one key (16.0, WPF-UI's own value, pinned by a test) at app scope, only when absent. It carries no
style, so Revit's own controls are untouched. Headless test: with the theme merged at app scope and the key removed, a
scrolling window throws; seeded, it lays out. In-Revit test seen failing without the seeding, passing with it.
Rejected: replacing the ScrollBar style per window (other icon-bearing templates would still crash). Whether Pattern
B's crash had the same cause was left open; TASK-299 settled it (next entry).

## Pattern B's crash was the missing icon size (TASK-299)

Pattern B's rule said a plain ComboBox, TextBox or DataGrid under a window-scope ControlsDictionary crashes Revit on
first measure (`XamlParseException`, `0xe0434352`), and blamed `StaticResource` lookups in WPF-UI's templates. TASK-299
tested it in Revit: a window with the dictionary at window scope and those three controls, laid out on a tab switch and
a drop-down. With the key removed and the dictionary merged by hand (no seeding), Revit 2026 threw at the ComboBox and
TextBox tab: `XamlParseException` from `SymbolIcon`'s constructor, inner `ArgumentException: '' is not a valid value for
property 'FontSize'`, TASK-298's signature. With the window's own set-up seeding it (`ApplyWpfUiControls`), the same
window laid out on 2025.5, 2026.5 and 2027.3. The rule now says Pattern B is a look choice: WPF-UI would restyle the
plain controls. Moving the Pattern B windows to Pattern A is left to the owner (an Ideas draft). Untested, so unchanged:
`Wpf.Ui.Controls.DataGrid`'s own templates (`wpf-templates.md`).

## A module's own WPF class pins its ALC for the session (TASK-312)

Found while on TASK-223: BetaModule, whose info window was `class BetaWindow : Window`, could not be updated or
reloaded in session once the window had been shown; the unload timed out and the update was staged for restart. A heap
dump showed Beta's `LoaderAllocator` rooted by two of WPF's process-wide statics: `GlobalEventManager`'s `DTypeMap`,
holding the `DependencyObjectType` of `BetaWindow` (a type cache, which the assembly scrubber never covered), and a
`SafeSecurityHelper._assemblies` copy that WPF re-filled after the scrub. WPF registers a `DependencyObject` class
once and never removes it, so nothing can release the first safely.

The owner chose C plus B. C: module windows are a plain `Window` built in code, as Beta's now is. With that change
smoke leg 312-1 updates Beta in session on 2025, 2026 and 2027, so the re-filled assembly cache alone did not hold
it; the leg fails against the subclass. B: when an unload times out, a read-only look at `DependencyObjectType`'s
registry names the module's own classes in the update message, the row's note and the retry refusal. Rejected:
scrubbing the type caches by reflection (other caches keep the type objects; an unsafe state for the rest of the
session), and a second assembly-scrub pass, unneeded once the plain-Window Beta unloaded every time.

## A binding to a module type pins the module; handlers do not (TASK-325)

TASK-312's leg proved a plain `Window` with no handlers or bindings lets a module unload. TASK-325 gave Beta's window
a Click handler, a Loaded handler and a `{Binding}` to a module `INotifyPropertyChanged` view model: it pinned on 2025,
2026 and 2027, and `WpfTypeCachePins` named nothing. A heap dump taken by the leg on 2026 right after the unload timed
out (`dotnet-dump collect --type Heap`, then `gcroot` on each `LoaderAllocator`) showed the unloading allocator's only
non-handle roots: `MS.Internal.Data.DataBindEngine` (per UI thread) → `AccessorTable` →
`Dictionary<AccessorTableKey, AccessorInfo>` → `RuntimeType` of `BetaModule.BetaInfoViewModel` → `LoaderAllocator`.
No handler closure appeared on any chain; with the binding removed and both handlers kept, leg 312-1 passes. WPF ages
an `AccessorTable` entry out only after about ten later clean-ups, each run only when a new accessor is added, so in a
quiet session the entry stays. The rule: no binding to a module type. A Core clean-up of that table before unload,
like `WpfAssemblyCacheScrubber`, is the follow-up that would lift it.

## Binding to a module view model, narrowed rather than lifted (TASK-327, 2026-12-12)

`WpfAssemblyCacheScrubber` now clears the UI thread's `DataBindEngine` `_accessorTable` and `_valueConverterTable`
entries that name a module type. Headless tests bind a `TextBlock` to a fixture view model in a bare collectible ALC: a
string or int property pins without the release (canary) and collects with it, OneWay and OneTime. The first attempt
(branch `fix/task-327-binding-cache-scrub`) bound a module enum on a class without `INotifyPropertyChanged`. Each clean-up
exposed a further holder: the binding engine, then `ReflectTypeDescriptionProvider`'s static property caches (a source
without `INotifyPropertyChanged`), then `TypeDescriptor`'s provider table (keyed by the enum, for its converter). After
three such fixes the owner chose option (b): keep the binding-engine clean-up, allow only an `INotifyPropertyChanged`
view model's .NET-typed properties, and keep "no" for the rest. `BoundThroughAModuleEnumProperty_StillPinsTheAlc_AfterTheRelease`
fails if .NET stops holding the enum. Beta's Refreshed and Count rows bind again, and leg 312-1 checks it in Revit.
The convention test `NoSampleModuleOrTemplateBindsInCode` was dropped: Beta's binding is now the documented form.
The Pass 1 review ran 16 binding scenarios in a throwaway WPF process against the branch's Core. With the release, the
module collected through `DataContext` inheritance, a nested `Parent.Name` (both INPC), TwoWay editing, `ItemsSource`
of module rows shown through `DisplayMemberPath` or explicit DataGrid columns, and a `DateTimeOffset` property. It still
pinned with a module object as `Content`, as items without `DisplayMemberPath`, under DataGrid `AutoGenerateColumns`,
and from a source without INPC. Hence the path-and-final-type wording. Content and non-INPC have limit tests.

## TASK-199 (2026-12-13): a pulldown's face icon did not switch theme

Reproduced on Revit 2026.5 by switching the theme through `UIThemeManager.CurrentTheme` and measuring each ribbon
item's large image (alpha-weighted luminance): in Dark, every push button and dropdown item repainted (177/255), and
AlphaModule's More Tools2 face stayed at 28. Tracking took only `PushButton`, and the reload maps held leaves only, so a
face (`ProxyNaming.PulldownFaceName`, no proxy slot) was never tracked. Now the one store takes `RibbonButton` (the base
of both); the build path tracks a pulldown face, and the walker names faces for the reload maps. After the fix the face
switches both ways on 2025, 2026 and 2027, and after an AlphaModule reload on 2026. Split-button faces are left out:
their face is the current item, already tracked, and measured switching (Split Demo 177 / 28).

## TASK-193: `SelectFromList` at scale (`ui-service.md`, the rows line)

Measured in Revit 2026.5 with 2,000 sheet-like rows, each with a Locate button: the window took 21.4 s to open (16.4 s
in the constructor) and re-filtered on every keystroke. Each row's `DialogChrome.Button` merged a new instance of
WPF-UI's controls dictionary, so the dictionary was parsed 2,000 times. The list is now a virtualising `ItemsControl`
(`RowList`) whose rows are built in code as they are realised and bound to `Row`, which notifies `Checked` and
`IsSelected`; the Locate buttons share one dictionary instance; the filter applies 150 ms after the typing pauses, and
a bulk button pressed inside that window applies it first. After: open 222 / 260 / 251 ms and the filter settled
144 / 116 / 130 ms after the last key (2026 / 2025 / 2027). The binding is to Core's own `Row`, never the module's item,
so it pins no module ALC. The shared dictionary is made in the window's constructor body: as a field initialiser it
ran before `Window`'s constructor had registered the `pack://` scheme and threw `UriFormatException` headless.

## TASK-375 (2026-12-17): one pattern, WPF-UI at window scope (`wpf.md`, `wpf-templates.md`)

Pattern B (a WPF-UI dictionary merged on each button, code-built ComboBox and TextBox templates elsewhere) existed
because a window-scope merge crashed plain controls in Revit; TASK-299 found the cause was the missing icon size, not
the controls. The owner then chose WPF-UI's look for every Core window, from captures in Revit 2026.5: today's look,
plain WPF-UI, and WPF-UI with compact rows (`artifacts/task-375`, the third column). Retired: `NewControlsDictionary`,
the shared row and toggle dictionaries (TASK-193's cost is gone, not just shared), `BuildTextBoxTemplate`,
`BuildComboBoxTemplate` and `BuildComboBoxItemStyle` (described above), `ThemeManager.ApplyWpfUiControls` (now the
WPF-only `WpfUiControls.Apply`, since `ThemeManager`'s Revit-typed fields keep it out of the headless tests).

Compact rows, measured: WPF-UI's check box is a 20 px box with `MinHeight` 32 and padding 11,5,11,6, so a selection
row grew from 22 to 38 px. A 16 px box (`CheckBoxWidth`/`CheckBoxHeight`, dynamic resources) with an 11 px tick
(`CheckBoxIconSize`), and no minimum height, width or padding on the control, gives 22 px again. The first attempt set
those on the boxes after the window was built: the list rebuilt its rows and they were lost, and its labels (read-only
TextBoxes) took WPF-UI's input style (`MinHeight` 24, an accent underline), which kept rows at 30 px. The template's
"no content -> `MinWidth` 30" trigger beats a style setter but not a local value, hence `ListCheckBox()`, and a rebuilt row loses values set later.
Read-only views (those labels, the Output `RichTextBox`, the Log `DataGrid`) keep their own look: WPF-UI's implicit
styles are empty wrappers `BasedOn` the real one, so a test must walk `BasedOn` to tell.

## TASK-392 (2026-12-18): a ticked WPF-UI check box that leaves its window ends Revit (`wpf.md`)

Shift-click Pick (the pyRevit port's favourites, a `SelectFromList` with ticked rows) ended Revit 2026.5. WPF-UI 4.3.0's
check box template begins a `SlideIn` storyboard when `IsChecked` turns true: a `DoubleAnimation` on the tick
`SymbolIcon`'s `Tag` (an `object` property, default null), held at its end. A row the virtualising list removes leaves
the window; the window-scoped dictionary's implicit style no longer applies, so the box takes Aero2's template, and
clearing the old one re-evaluates the animated `Tag` against its null base value: `ArgumentNullException
'defaultDestinationValue'` out of `VirtualizingStackPanel.OnCleanUp`. The first one escaped `ShowDialog` (the command
failed); the window stayed up, and the next cleanup threw on Revit's own dispatcher under the error dialog: fatal. The
Updates window met the same exception the same morning when its results view cleared the ticked rows (logged, as
"Update failed", by Modules). The headless reproduction is the filter (a new `ItemsSource`): the panel's delayed
cleanup after a scroll never ran headless. Fix: `ListCheckBox(window)` takes the window's style as a local value, which
a tree change does not touch. Rejected: recycling containers (the panel still removes them), stopping the animation
(the template's, not ours).
