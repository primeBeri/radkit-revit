# Superseded WPF spikes — archived from `.claude/rules/wpf.md`

Two WPF decisions that were **reversed or rolled back**. They were kept in `.claude/rules/wpf.md`
as "do not try this again" references, but that file loads into context whenever WPF code is
touched, and superseded content is not guidance. Archived here so the reasoning stays findable
without being resident.

The live rules are in `.claude/rules/wpf.md`: the split-scope pattern (§"Go/no-go: WPF-UI — GO")
and the Log-pane `DataGrid` decision (§"Go/no-go: DataGrid for the Log pane — TASK-1.12 spike").

---

## 1. TASK-1.6 spike (2026-06-16) — no-go, corrected by TASK-1.11

TASK-1.6 recorded a no-go because AC #3 (per-window dark/light switching) failed. The
recorded root cause was wrong — it attributed the failure to StaticResource usage inside
WPF-UI control templates. The actual cause was scope: TASK-1.6 loaded ThemesDictionary at
**window scope**, but WPF-UI templates resolve brushes via **DynamicResource**, which walks
element → window → **application** scope. Brushes were never at app scope, so the lookups
fell through to Light-mode defaults.

**Superseded by** TASK-1.11 (2026-06-17), which established the split-scope pattern and
reversed the no-go to GO.

---

## 2. FlowDocument Table columnar pattern — Log pane — ROLLED BACK (TASK-1.7 / TASK-1.12)

> **This approach was attempted and rolled back (2026-06-18).**
> The Log pane uses a plain `DataGrid` confirmed working in the TASK-1.12 spike.

Two fundamental problems were found:

- `GridLength(1, Star)` in `FlowDocument.Table` requires a fixed `PageWidth` as reference;
  without it the Message column collapses to near-zero.
- An external `Grid` header and the internal `Table` live in separate coordinate systems —
  pixel-precise alignment is not achievable.

The original content below is retained as a "do not try this again" reference.

~~When a pane needs aligned, sortable columns use a WPF `Table` inside the `FlowDocument`
rather than monospace padded `Paragraph`s. This gives real pixel-width columns and works
within the existing read-only `RichTextBox` + `FlowDocument` pattern (no `DataGrid`/`ListView`).~~

### Why not header buttons for narrow columns?

`Wpf.Ui.Controls.Button` has non-zero `MinWidth` and internal padding that fights widths
below ~50 px. The Time (65 px) and Level (36 px) sort headers are too narrow for WPF-UI
buttons; building five per-control `MergedDictionaries` entries is also wasteful. Use
**hand-rolled `Border` + `TextBlock`** for header cells (same approach as the tab strip):

```csharp
var cell = new Border { Padding = new Thickness(1, 3, 4, 3), Cursor = Cursors.Hand, Child = sp };
cell.SetResourceReference(Border.BackgroundProperty, "RadBackgroundBrush");
cell.MouseLeftButtonDown += (_, _) => OnLogHeaderClicked(colEnum);
Grid.SetColumn(cell, i);
headerGrid.Children.Add(cell);
```

### Column widths

| Column  | Width (GridLength) | Note |
|---------|-------------------:|------|
| Time    | 65 px              | `HH:mm:ss` — 8 chars in Consolas 11 |
| Lvl     | 36 px              | 3-char badge (`VRB`…`FAT`) |
| Module  | 140 px             | `[ModuleId]` |
| Command | 110 px             | `[CommandName]` or empty |
| Message | `1*`               | fills remaining viewport width |

These widths appear in two places that must stay in sync:

1. `PopulateLogPane()` — `Table.Columns` (`GridLength` values)
2. `BuildLogTab()` — `headerGrid.ColumnDefinitions` (`GridLength` values)

### Header / Table alignment

The `RichTextBox` uses `FlowDocument.PagePadding = new Thickness(8)`.  The header `Grid`
sits above the RTB in the DockPanel; give it `Margin = new Thickness(8, 0, 8, 0)` to align
column 0's left edge with the Table's left edge.

### Scroll behaviour

The Message column is `*` (star) so no `PageWidth = 4096` or horizontal scroll bar is
needed. Call `MakeReadOnlyRichTextBox(wrapLines: true)` for the Log pane.

### Sort

Store `_logSortColumn` (enum) and `_logSortAscending` (bool). In `PopulateLogPane()`, after
filtering, apply `OrderBy`/`OrderByDescending` with a `Func<LogEntry, object>` key selector
(boxing value types is fine — all key types implement `IComparable`). `System.Linq` is
required (`using System.Linq;`).
