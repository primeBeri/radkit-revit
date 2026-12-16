---
paths:
  - "**/UI/**"
  - "**/*Window.cs"
  - "**/*Pane.cs"
---

# WPF control-template rules — RadKit

Code-only templates that make plain WPF controls theme correctly in Revit's host (Pattern B, see
`wpf.md`). Revit never updates `SystemColors` on theme toggle, and the Aero2 templates paint from
`SystemColors`, so setting `Background` alone has no visible effect. Background:
`.claude/history/rules/wpf.md`.

## DataGrid

- Use plain `System.Windows.Controls.DataGrid`, never `Wpf.Ui.Controls.DataGrid` — its templates use
  `StaticResource` for WPF-UI brushes and crash on first measure (`0xe0434352`) at any merge scope.
- Don't retry a `FlowDocument` `Table` for the Log pane; it was tried and rolled back
  (`docs/decisions/2026-06-18-wpf-superseded-spikes.md`).
- A `ColumnHeaderStyle` must include a code-built `ControlTemplate` with a sort-arrow `TextBlock`
  whose `Foreground` is a `TemplateBinding` (see `LogPane.BuildColumnHeaderTemplate`) — the Aero2
  arrow is hard-coded `#444` and invisible on dark `RadBackgroundBrush`.
- That template must also carry `Thumb`s named `PART_LeftHeaderGripper`/`PART_RightHeaderGripper`
  (cursor `SizeWE`): `DataGridColumnHeader` resizes columns only through them (`LogPaneUiTests`).
- In a `Style.Setter` use `new Setter(prop, new DynamicResourceExtension("RadXBrush"))` — `Setter` has
  no `SetResourceReference`, and a static value won't repaint on theme toggle.
- Keep the grid a fill child of a `DockPanel`; never wrap it in an outer `ScrollViewer`/`StackPanel`
  (unbounded height defeats row virtualisation).
- The level badge column is a `DataGridTemplateColumn` with `SortMemberPath = nameof(LogEntry.Level)`
  so it sorts by severity, not badge text.
- Filter through a `CollectionViewSource` view (`Filter` + `Refresh()`), not by clearing and rebuilding rows.

## ComboBox — `DialogChrome.ApplyComboBoxTheme` / `ThemedComboBox()`

- Theme every plain `ComboBox` through `DialogChrome.ApplyComboBoxTheme(combo)` (or create it with
  `DialogChrome.ThemedComboBox()`); never rely on `SetResourceReference(BackgroundProperty, …)` alone.
- The template's transparent `ToggleButton` (`IsChecked` TwoWay → `IsDropDownOpen`, `ClickMode=Press`,
  `Focusable=false`, above `OuterBorder` in Z-order) is mandatory: without it the ComboBox renders but
  ignores clicks, because `ComboBox` opens via the template's toggle, not its own mouse handler.
  `OuterBorder` stays `IsHitTestVisible=false`.
- The `Popup` must be named `PART_Popup` with `IsOpen` TwoWay → `IsDropDownOpen`.
- Never name a `DialogChrome` factory `ComboBox()` — it shadows the type and breaks
  `ComboBox.SelectionBoxItemProperty`-style accesses in the template builder (CS0119).

## TextBox — `DialogChrome.TextBox()` / `BuildTextBoxTemplate`

- Create editable text boxes through `DialogChrome.TextBox()`; its root `Border` `TemplateBinding`s
  `Background`/`BorderBrush`/`BorderThickness`/`Padding`, so the dark-mode background finally paints.
- The template's `ScrollViewer` must be named `PART_ContentHost` — without it the box renders but
  cannot be edited.
- Don't route borderless transparent read-only label `TextBox`es (e.g.
  `SelectFromListWindow.BuildLabelPanel`) through `DialogChrome.TextBox()` — the bound `Background`
  overrides their transparency. Leaving them on Aero2 is safe because they are transparent.

## ScrollBar — `DialogChrome.ThemeScrollBars`

- Call `DialogChrome.ThemeScrollBars(this)` in every Pattern B window that scrolls (Aero2's scrollbar paints from
  `SystemColors`, so it stays light in the dark theme; TASK-277). Its thumb uses `ScrollThumbBrushKey`, not
  `RadBorderBrush`, which is under 3:1 on the background (`DialogScrollBarTests`).
