---
paths:
  - "**/UI/**"
  - "**/*Window.cs"
  - "**/*Pane.cs"
  - "**/*Dialog.cs"
  - "**/Icons/ThemeManager.cs"
  - "**/Loader/ModuleLoadContext.cs"
---

# WPF rules — RadKit

Theming, WPF-UI scoping and window construction. Split out: control templates (DataGrid, ComboBox,
TextBox) in `wpf-templates.md`; the `IRadKitUiService` dialogs in `ui-service.md`; icon cache and
hot-refresh in `icons.md`; ribbon highlight badges in `ribbon-highlight.md`; Output/Log window model
in `output-window.md`. Background for every rule: `.claude/history/rules/wpf.md`.

## WPF-UI split scope

- Merge the WPF-UI **ThemesDictionary** (`Theme/Dark.xaml`/`Light.xaml`) at `Application.Current.Resources`
  only, via `ThemeManager.MergeInitialWpfUiTheme` / `SwapWpfUiThemeDict` (in-place `dicts[idx] = next`) —
  control templates' `DynamicResource` lookups walk up to app scope.
- Merge the **ControlsDictionary** (`Wpf.Ui.xaml`) at window or element scope, never app scope — its
  implicit styles would restyle Revit's own controls.
- Core window: call `ThemeManager.ApplyWpfUiControls(this)` **before** adding any control, then
  `SetResourceReference(BackgroundProperty, "RadBackgroundBrush")`.
- Module window: Core's `ThemeManager` is unreachable across the ALC; merge
  `pack://application:,,,/Wpf.Ui;component/Resources/Wpf.Ui.xaml` into `Resources.MergedDictionaries`
  directly (Wpf.Ui resolves from the Default ALC) and use `Rad*Brush` keys for chrome.
- `WpfUiSplitScopeTests` pins the split; don't move either dictionary to "simplify".
- Keep `WpfUiIconFontSize.Ensure` in `MergeInitialWpfUiTheme` and `ApplyWpfUiControls`: with a WPF-UI dictionary at app
  scope, every `SymbolIcon` (a scrollbar's arrows) reads `DefaultIconFontSize` there, and without it the first one
  ends Revit (`WpfUiIconFontSizeTests`).

## Never use `ControlAppearance.Primary`

Revit never seeds WPF-UI's accent palette, so Primary renders charcoal-on-dark / near-white-on-light.
Use `Secondary` (default), `Info`, `Success`, `Caution` or `Danger`, set through `DialogChrome.SetAppearance` (or
`DialogChrome.Button`): WPF-UI's own coloured fills fail 4.5:1 text contrast, so it pairs them with white text on deeper
shades (TASK-324). If a brand accent is ever needed, seed `Application.Current.Resources["SystemAccentColor"]` once after
`MergeInitialWpfUiTheme`. `WpfAppearanceConventionTests` fails on any Primary in `src`, and on any other `Appearance =`.

## Pattern A vs Pattern B — a look choice, not a crash rule

Merging the ControlsDictionary at an **ancestor** of a plain WPF `ComboBox`/`TextBox`/`DataGrid` restyles it with
WPF-UI's templates. That used to crash Revit on first measure (a tab switch), but the cause was WPF-UI's
`DefaultIconFontSize` missing at app scope, which RAD·kit seeds since TASK-298: seeded, these controls lay out under a
window-scope merge on every year (TASK-299, `WpfUiIntegrationTests`). Keep each window's pattern; moving a Pattern B
window to Pattern A restyles its plain controls, which is the owner's call.

- **Pattern A** (window has only Buttons/TextBlocks/Borders/ScrollViewer, e.g.
  `ModuleManagementDialog`): `ThemeManager.ApplyWpfUiControls(this)` at window scope. A ScrollViewer is safe only
  with the icon size seeded (above): its scrollbar's arrows are WPF-UI icons. A button's `ContextMenu` of `MenuItem`s is
  safe too, found through its placement target (TASK-366, `WpfUiIntegrationTests`).
- **Pattern B** (window mixes WPF-UI buttons with plain `ComboBox`/`TextBox`, e.g. Output/Log, all
  `IRadKitUiService` dialogs): merge the ControlsDictionary **on each button element** — use
  `DialogChrome.MakeToolbarButton` — and theme everything else via `Rad*Brush` resource references
  and the code-only templates in `wpf-templates.md`. Don't call `ApplyWpfUiControls` on these windows
  or panes: it would restyle their plain controls.
- Never use WPF-UI `FluentWindow`/`TitleBar` on a Pattern B window — they merge the ControlsDictionary at
  window scope. `OutputWindow`'s custom title bar is `WindowStyle=None` + `WindowChrome`, with every
  caption control `WindowChrome.SetIsHitTestVisibleInChrome(true)`; custom non-client chrome in
  Revit's owned-window host needs manual verification (fallback: default OS chrome + tab-strip pin).

## Code-only windows

- Module windows must be code-only — no XAML, no `InitializeComponent()`: a collectible ALC breaks
  `pack://application:,,,/{Module};component/` resolution and the window throws at runtime.
- Build a module window as a plain `new Window { ... }`, never a subclass of a WPF type: WPF keeps a shown class for
  the session, so the module can't unload (`NoSampleModuleOrTemplateDefinesAWpfSubclass`).
- Bind a module window to module objects only when every object on the binding path implements
  `INotifyPropertyChanged` and the bound property's type is not the module's (nor a nullable or array of one): text,
  numbers, `bool`, `DateTimeOffset`. `ItemsSource` may be bound or set to a collection of such objects, each item shown
  through `DisplayMemberPath` or explicit columns. Core clears the UI thread's `DataBindEngine` caches before
  unload (TASK-327); a window on a thread of its own is not covered. Anything that makes WPF describe a module type pins
  the module for the session through `TypeDescriptor`: a source without `INotifyPropertyChanged`, a module enum
  property, a module object shown as `Content` or as an item without `DisplayMemberPath`, a DataGrid's
  `AutoGenerateColumns` (the `…StillPinsTheAlc_AfterTheRelease` tests). Handlers are always fine.
- Core windows may use XAML but stay code-only for consistency.
- Give a Core window its owner with `RevitWindowOwner.Apply`, never `Process.MainWindowHandle`: on Revit 2027 that
  is at times a short-lived window, and a window closes with its owner (Modules opened nothing).
- Keep a check box's model in step through `Checked`/`Unchecked`, not `Click`, and give a content-less control an
  `AutomationProperties.Name`: UI Automation's Toggle (screen readers, the smoke legs) raises no `Click`.

## Rich-text panes

- Use plain `System.Windows.Controls.RichTextBox` + `FlowDocument`, never `Wpf.Ui.Controls.RichTextBox`
  (it needs a window-scope ControlsDictionary — see Pattern B).
- A read-only `RichTextBox` containing `Hyperlink`s must set `IsReadOnly = true` **and**
  `IsDocumentEnabled = true`, or `Hyperlink.Click` never fires ("Locate works but Output links do
  nothing" is this flag).
- Theme-aware runs/rules use `SetResourceReference` against app-scope `Rad*Brush` keys so they repaint
  on theme toggle; separators are a `BlockUIContainer(Border{Height=1})` with `RadBorderBrush`, not dashes.
- Severity badge colours are literal frozen `SolidColorBrush` fields (content colours), not `Rad*Brush`
  keys and not `ControlAppearance`.
- Set `FlowDocument.PageWidth = 4096` only for column-aligned, non-wrapping panes; use `PagePadding`
  for inner padding.

## Element selection from modeless UI goes through an `ExternalEvent`

The Output window is modeless (`Show()`), so a click handler runs outside Revit's API context:
calling `Selection.SetElementIds`/`ShowElements` there throws, and a swallowing `catch` turns it into
a silent no-op. Route every select/zoom through `RevitElementSelection.SelectAndShow(long?)`, whose
`ExternalEvent` is created in `App.OnStartup` (the only phase `ExternalEvent.Create` is allowed); the
handler uses its `Execute(UIApplication)` argument. Element ids in output/history stay raw `long`,
never `Element`/`ElementId`.

## Shared WPF assemblies and the ALC whitelist

- `"Wpf.Ui"` is in `DefaultContextPolicy.ContractPrefixes` so Core and modules share one `Wpf.Ui.Controls.*` type
  identity. Don't add further WPF-toolkit prefixes without a spike proving the toolkit works in Revit.
- `Wpf.Ui` is a plain `PackageReference` that deploys with Core. Never reintroduce
  `ExcludeAssets="runtime"`/`Private="false"` on it — a fresh install then crashes on the first WPF-UI
  control (see `build-release.md`, bundle section).
- `Material.Icons.WPF` (in-window glyphs via `DialogChrome.Icon(MaterialIconKind, size)`) is Core-only
  and not shared with modules — no whitelist entry.
