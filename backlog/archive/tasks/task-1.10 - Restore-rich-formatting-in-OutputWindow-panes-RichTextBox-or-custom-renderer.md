---
id: TASK-1.10
title: Restore rich formatting in OutputWindow panes (RichTextBox or custom renderer)
status: Done
assignee: []
created_date: '2026-06-16 23:28'
updated_date: '2026-06-17 21:16'
labels:
  - framework
  - ui
milestone: m-0
dependencies:
  - TASK-1.2
modified_files:
  - src/RadKit.Revit.Core/UI/OutputWindow.cs
  - .claude/rules/wpf.md
parent_task_id: TASK-1
priority: low
ordinal: 2500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The Output and Log panes in `OutputWindow` currently use a plain read-only `TextBox` — chosen to give text selectability/copyability (TASK-1.2 feedback). This sacrifices the rich formatting originally designed:

**Output pane — lost:**
- Accent-coloured header lines (`── Title ──` in `RadAccentBrush`)
- Styled separator rules (1px `Border` with `RadBorderBrush`)
- Per-entry `[Module] [Command]` prefix visually distinct from the message body

**Log pane — lost:**
- Severity badge colour coding per level (VRB=grey, DBG=silver, INF=blue, WRN=orange, ERR/FAT=red)
- Column-aligned fixed-width layout (timestamp | badge | module | command | message)

**Goal:** Restore rich formatting while keeping full text selectability and copy.

**Options to evaluate at implementation time:**
1. **`FlowDocument` + `RichTextBox`** — append `Paragraph`/`Run`/`Inline` elements with `Foreground` set per entry kind; `RichTextBox` is selectable. More complex but gives pixel-perfect control.
2. **Per-row selectable `TextBox`** — one `IsReadOnly TextBox` per log row inside the row `StackPanel`, covering the message column (most useful column to copy). Timestamp/badge/module rendered as `TextBlock`. Selection is per-cell, not cross-row.
3. **Custom selection overlay** — keep `TextBlock` rendering for colours but overlay a transparent `TextBox` for copy. Complex and fragile.

Option 1 (`RichTextBox` with `FlowDocument`) is most likely the right approach. Key constraint: all document manipulation must happen on the UI thread; `FlowDocument` objects must not be shared across threads (build new `Run`/`Paragraph` elements on the dispatcher, same pattern as current `Dispatcher.InvokeAsync` writes).

**Note on the Log pane:** When TASK-1.7 (sortable column headings) is implemented, it should use the same rich-formatting approach chosen here so the two features compose consistently.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 #1 Output pane: Header entries render in RadAccentBrush; Separator entries render as a styled rule; attribution prefix is visually distinct from message text
- [x] #2 #2 Log pane: Each row's severity badge is colour-coded by level (VRB/DBG/INF/WRN/ERR/FAT) using the same literal-brush palette as the original design
- [x] #3 #3 Text in both panes remains selectable and copyable (cross-entry selection desirable)
- [x] #4 #4 Theme changes (dark/light) still repaint the panes correctly via RadKitTheme brush references
- [x] #5 #5 Filter, Clear, and auto-scroll all continue to work as before
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-06-17 18:53
---
**Approach update (2026-06-17 — TASK-1.11 GO):** Option 1 (`FlowDocument` + `RichTextBox`) is now the confirmed approach — no need to evaluate at implementation time. Use `Wpf.Ui.Controls.RichTextBox` as the container (available in WPF-UI 4.3.0) rather than `System.Windows.Controls.RichTextBox`. The FlowDocument content generation (`Run`/`Paragraph` with explicit `Foreground` brushes for severity colours) is unchanged — WPF-UI styling applies to the container chrome only. This task can proceed independently of TASK-10; the WPF-UI port in TASK-10 will then style the already-correct RichTextBox container. Severity badge colours (`SolidColorBrush` literals for VRB/DBG/INF/WRN/ERR/FAT) remain as explicit content-level colours — not `Rad*Brush` keys and not WPF-UI `ControlAppearance` (those are for interactive controls, not inline text colour).
---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## What changed

Replaced both plain read-only `TextBox` panes in `OutputWindow` with `Wpf.Ui.Controls.RichTextBox` backed by a `FlowDocument`, restoring all rich formatting while preserving full text selection and copy.

**Single file changed:** `src/RadKit.Revit.Core/UI/OutputWindow.cs`

### Output pane
- **Header entries** (`OutputEntryKind.Header`) → accented `Run("── Title ──")` with `SetResourceReference(TextElement.ForegroundProperty, "RadAccentBrush")` + `FontWeight = SemiBold`.
- **Separator entries** → `BlockUIContainer(Border { Height = 1 })` with `SetResourceReference(BackgroundProperty, "RadBorderBrush")` — a genuine styled rule, not dashes.
- **Attribution prefix** (`[Module] [Command]`) → a dedicated `Run` with `RadAccentBrush`, visually distinct from the body.
- **Inline composition** preserved via `_openOutputParagraph` cursor: `Inline` entries append `Run`s to an open `Paragraph`; `Line` and structural entries close it.

### Log pane
- Each entry renders as one `Paragraph` with column-aligned `Run`s: `HH:mm:ss | BADGE | [Module] | [Command] | message`.
- Severity badges (`VRB`/`DBG`/`INF`/`WRN`/`ERR`/`FAT`) are bold with frozen `SolidColorBrush` literals (grey / silver / blue / orange / red / bright-red). These are content-level colours — not `Rad*Brush` keys and not `ControlAppearance`.
- Log pane uses `FlowDocument.PageWidth = 4096` to prevent soft line-wrap; horizontal scroll enabled.

### Infrastructure
- `ThemeManager.ApplyWpfUiControls(this)` is now the first line of the constructor, merging the WPF-UI ControlsDictionary at window scope.
- Theme repaint is fully automatic — all structural colours use `SetResourceReference` against `Rad*Brush` keys at app scope; no per-window `OnThemeChanged` handler needed.

### DoD
- **DoD #1** — rich-text pane pattern added to `.claude/rules/wpf.md`.
- **DoD #2** — log incremental-append optimisation deferred to TASK-11 (M-Docs milestone).
- **DoD #3** — no HUML changes; `.claude/rules/huml.md` untouched.

**Build:** 0 errors, 0 warnings (`dotnet build RadKit.Revit.sln`).
<!-- SECTION:FINAL_SUMMARY:END -->
