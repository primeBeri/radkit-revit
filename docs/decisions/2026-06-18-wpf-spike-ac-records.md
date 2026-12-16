# WPF spike AC records — TASK-1.11 and TASK-1.12

Acceptance-criteria evidence for the two **accepted** WPF spikes. Both decisions are settled and
their live rules are in [`.claude/rules/wpf.md`](../../.claude/rules/wpf.md); this file keeps the
evidence that produced them without it being resident in context on every WPF edit.

Reversed and rolled-back WPF decisions live separately in
[`2026-06-18-wpf-superseded-spikes.md`](2026-06-18-wpf-superseded-spikes.md).

---

## 1. TASK-1.11 (2026-06-17) — WPF-UI split-scope theming — GO

Reverses the TASK-1.6 no-go. **Live rule:** the split-scope pattern (ThemesDictionary at app scope,
ControlsDictionary at window scope) and the `ControlAppearance.Primary` prohibition — both in
`wpf.md`.

| AC | Result | Notes |
|---|---|---|
| #1 Controls render styled (no type errors) | ✅ | Core and module windows both render |
| #2 Dark/light backgrounds update on live theme toggle | ✅ | `ThemeManager.SwapWpfUiThemeDict` in `OnThemeChanged` |
| #3 Revit dialogs / other windows unaffected | ✅ | ControlsDictionary implicit styles confined to window scope |
| #4 Code-only (no XAML) | ✅ | All controls constructed in C# |
| #5 Module ALC boundary (BetaModule) | ✅ | `Wpf.Ui` in `DelegateToDefaultPrefixes`; no type-identity exception |

---

## 2. TASK-1.12 (2026-06-18) — DataGrid for the Log pane — GO with Option B

**Live rules:** the DataGrid-in-Revit gotcha list, the sort-indicator `ControlTemplate` requirement,
and `ApplyComboBoxTheme` — all in `wpf.md`.

### Options evaluated

- **Option A** — `Wpf.Ui.Controls.DataGrid`, ControlsDictionary merged into `grid.Resources`
  (per-element, Pattern B scope).
- **Option B** — plain `System.Windows.Controls.DataGrid` + `SetResourceReference` /
  `DynamicResourceExtension` theming. **Chosen.**

| AC | Result | Notes |
|----|--------|-------|
| #1 renders, theme-aware, no XamlParseException on tab switch | ✅ B / ❌ A | A crashed immediately on tab switch: `ExceptionCode=0xe0434352` in `LoadTemplateXaml`. B confirmed in dark + light mode. |
| #2 headers pixel-aligned with data rows | ✅ | DataGrid shares one internal column layout — free by construction. |
| #3 row virtualisation | ✅ | `VirtualizationMode.Recycling`, `DockPanel` fill child (bounded height). Real buffer cap is 500; virtualisation verified responsive. |
| #4 ComboBox regression root cause | ✅ documented | See below. |
| #5 decision recorded | this document | |

### Why Option B won

Plain `DataGrid`'s default Aero2 template resolves brushes via `SystemColors` / theme
`DynamicResource` — reachable. `Wpf.Ui.Controls.DataGrid`'s internal templates use `StaticResource`
against WPF-UI brush keys; merging the ControlsDictionary at element scope (`grid.Resources`) does
not put those keys at the scope the template searches, so it still crashes with `0xe0434352` on
first measure. Element-scope merging cannot fix a `StaticResource` lookup — that is the general
lesson, and it is why Option A is not retryable with a different merge point.

### ComboBox regression root cause (AC #4)

The `ComboBox` background appeared white in dark mode even with
`SetResourceReference(BackgroundProperty, "RadBackgroundBrush")`. Root cause: Revit's WPF host does
**not** update `SystemColors` (e.g. `SystemColors.WindowBrush`) when the Revit theme toggles, and the
Aero2 `ComboBox` template uses `{DynamicResource {x:Static SystemColors.WindowBrush}}` for part of
its chrome — so the lookup resolves to OS light-mode white rather than the RadKit dark brush.

This was **not** caused by the DataGrid or by any per-element ControlsDictionary merge: the
sibling-scope merge (grid alongside combos under the same `DockPanel`) is safe. The regression only
reproduced when a ControlsDictionary was merged at an **ancestor** scope of the plain
`ComboBox`/`TextBox` — the constraint that governed Pattern A vs Pattern B scope choice.

*Update, 2026-12-16 (TASK-299):* the cause was WPF-UI's `DefaultIconFontSize` missing at app scope, not the templates'
`StaticResource` lookups. Seeded (TASK-298), a window-scope merge over plain `ComboBox`/`TextBox`/`DataGrid` lays out in
Revit 2025, 2026 and 2027, so Pattern B is now a look choice.

Fixed by `ApplyComboBoxTheme`, which replaces the Aero2 template with a code-only template bound
entirely to `Rad*Brush` keys, eliminating the `SystemColors` dependency.
