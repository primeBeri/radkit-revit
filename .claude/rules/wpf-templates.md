---
paths:
  - "**/UI/**"
  - "**/*Window.cs"
  - "**/*Pane.cs"
---

# WPF control-template rules — RadKit

Templates for the controls that keep their own look under the window's WPF-UI dictionary (`wpf.md`). Revit never
updates `SystemColors` on theme toggle, and the Aero2 templates paint from `SystemColors`, so setting `Background`
alone has no visible effect on them. Background: `.claude/history/rules/wpf.md`.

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

## ComboBox and TextBox — WPF-UI's templates (TASK-375)

- Create them with `DialogChrome.ThemedComboBox()` / `ApplyComboBoxTheme` and `DialogChrome.TextBox()`, which set the
  `Rad*Brush` colours and **no** template: the window's WPF-UI dictionary supplies one that paints them. Don't
  bring back a code-built template; the old ones are described in `.claude/history/rules/wpf.md`.
- Never name a `DialogChrome` factory `ComboBox()` or `CheckBox()` — it shadows the type (CS0119).
- A borderless transparent read-only label `TextBox` (`SelectFromListWindow.BuildLabelPanel`) takes
  `DialogChrome.KeepOwnLook`, not `DialogChrome.TextBox()`: WPF-UI's input style adds a 24 px minimum height and an
  accent underline, and the bound `Background` would override its transparency.

## ScrollBar — `DialogChrome.ThemeScrollBars`

- `SelectFromListWindow` and `ChooseWindow` keep `DialogChrome.ThemeScrollBars(this)`: a key in the window's own
  resources beats the merged WPF-UI one, so they keep the thin themed bar (`DialogScrollBarTests`), and their
  `ScrollViewer` keeps WPF's template, since WPF-UI's lays this opaque bar over the content (`wpf.md`). Its thumb uses
  `ScrollThumbBrushKey`, not `RadBorderBrush`, which is under 3:1 on the background. Other windows take WPF-UI's
  scrollbar, which follows the theme too.
