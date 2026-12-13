---
id: TASK-1.8
title: Add Export button to OutputWindow Output pane
status: Done
assignee: []
created_date: '2026-06-16 23:23'
updated_date: '2026-06-18 20:01'
labels:
  - framework
  - ui
milestone: m-0
dependencies:
  - TASK-1.2
  - TASK-10
modified_files:
  - src/RadKit.Revit.Core/UI/OutputWindow.cs
parent_task_id: TASK-1
priority: low
ordinal: 8000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Add an **Export** button to the Output pane toolbar in `OutputWindow` (`src/RadKit.Revit.Core/UI/OutputWindow.cs`), next to the existing Clear button.

Clicking Export saves the current contents of `_outputTextBox.Text` to a plain-text file chosen by the user, or copies it to the clipboard — decide at implementation time which is more useful for a single-click action (a `SaveFileDialog` with a sensible default name, or clipboard copy with a toast-like `ToolTip` / `TaskDialog` confirmation).

**Suggested approach (SaveFileDialog):**
- Show a `Microsoft.Win32.SaveFileDialog` with `Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*"`, `DefaultExt = ".txt"`, `FileName = $"radkit-output-{timestamp:yyyy-MM-dd-HHmm}.txt"`.
- Write `_outputTextBox.Text` using `File.WriteAllText(path, text, Encoding.UTF8)`.
- No notification on success; let the OS shell confirm (the file is open in Explorer automatically with `UseShellExecute = true` if desired).

**Constraints:**
- Button must be placed in the Output-tab toolbar alongside Clear — not a separate panel.
- Do not add an Export button to the Log pane; the Log pane has its own open-log-file action (TASK-1.9).
- If `_outputTextBox.Text` is empty, the button should be disabled or show a tooltip explaining there is nothing to export.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 #1 An Export button appears in the Output-pane toolbar next to Clear
- [x] #2 #2 Clicking Export opens a SaveFileDialog with a timestamped default filename
- [x] #3 #3 The exported file contains the current Output pane text verbatim (UTF-8)
- [x] #4 #4 The button is disabled (or shows a tooltip) when the Output pane is empty
- [x] #5 #5 The Log pane is unaffected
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
**Approach update (2026-06-17 — TASK-1.11 GO):** The Export button should be `Wpf.Ui.Controls.Button` with `ControlAppearance.Secondary` (not plain `System.Windows.Controls.Button`), consistent with the WPF-UI port in TASK-10. Do TASK-10 first so the window already has ControlsDictionary merged when this button is added. Do not use `ControlAppearance.Primary` (accent colour unsupported in Revit host — see `.claude/rules/wpf.md`).
---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Added both Copy (clipboard) and Export (SaveFileDialog → timestamped UTF-8 .txt) buttons to the Output pane toolbar, ordered [Copy] [Export] [Clear]. Plain text is read from the FlowDocument via TextRange. Both buttons are disabled when OutputEntries is empty and re-enabled in OnOutputEntriesChanged. Used the new MakeToolbarButton helper (ControlAppearance.Secondary, per-control ControlsDictionary merge). Export wraps File.WriteAllText in try/catch with MessageBox on failure. MakeToolbarButton helper documented in .claude/rules/wpf.md.
<!-- SECTION:FINAL_SUMMARY:END -->
