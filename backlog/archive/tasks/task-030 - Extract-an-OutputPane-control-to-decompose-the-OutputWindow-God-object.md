---
id: TASK-030
title: Extract an OutputPane control to decompose the OutputWindow God object
status: Done
assignee: []
created_date: '2026-06-21 21:07'
updated_date: '2026-06-28 20:02'
labels: []
milestone: m-12
dependencies: []
modified_files:
  - src/RadKit.Revit.Core/UI/OutputPane.cs
  - src/RadKit.Revit.Core/UI/OutputWindow.cs
  - src/RadKit.Revit.Core/UI/DialogChrome.cs
  - .claude/rules/wpf.md
priority: high
ordinal: 32000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** `OutputWindow` is ~1,754 lines holding 8+ responsibilities. The master/detail rework cannot be built cleanly without separating output rendering from the window shell, so the architecture review's Phase 3 decomposition is done here as part of the feature rather than as a separate chore.

**Outcome:** Extract output rendering (FlowDocument build, inline-sequence tracking, element links) into an `OutputPane` type owned by `OutputWindow`; the window becomes a thinner host.

**Handoff context:** Preserve all existing behaviour — element-link click-through, auto-show, theming in light/dark. The Log tab is out of scope for this task (its own extraction can follow). Pair with the `OutputHistory` model from the model task.

**Estimate:** ~2 ideal-dev-days.

Ref: `.Analysis/Review_20260621.md` §2.3 (God object), Phase 3.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Output rendering (FlowDocument, inline cursor, element links) lives in a dedicated OutputPane type, not inline in OutputWindow
- [x] #2 OutputWindow's output-related code is materially reduced and the window hosts the pane
- [x] #3 Element-link click-through and auto-show behaviour are preserved
- [x] #4 The manual Revit smoke for the Output tab passes in light and dark mode
- [x] #5 No regression in the Log tab
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-06-26 14:36
---
Implementation complete and builds clean (full solution 0/0; headless suite 95/95). Extracted Output rendering into `OutputPane : DockPanel` (new `src/RadKit.Revit.Core/UI/OutputPane.cs`): RichTextBox/FlowDocument, inline-cursor + current-block state, Copy/Export/Clear toolbar, AppendOutputEntry/EnsureBlock/InsertBlockAtTop/AppendAttributionRun, the OutputEntries subscription, and a local error brush. `OutputWindow` now hosts `new OutputPane()` and shed ~270 lines. `MakeToolbarButton` moved to `DialogChrome` (shared with the Log tab); `MakeReadOnlyRichTextBox` moved into OutputPane. Element-link clicks call `RevitElementSelection.SelectAndShow` directly. Unsubscribe is via `OutputPane.Detach()` from `OutputWindow.OnClosed` (NOT Unloaded — SwitchTab reparents the pane). Public surface (`ShowOrActivate`, `EnsureVisibleForOutput`) unchanged. DoD: rules note added to `.claude/rules/wpf.md`; Log-pane extraction logged as TASK-049 (m-7); no HUML change.

AC #1/#2 verified from code. **AC #3 (element-link click-through + auto-show), #4 (Output smoke light/dark), #5 (no Log regression) require the manual Revit 2026 smoke** — left unchecked pending that run. Status kept In Progress until the smoke passes.
---

created: 2026-06-26 19:28
---
Manual Revit 2026 smoke passed: auto-show (#1) OK; dark/light repaint (#3 theming) OK; Copy/Export/Clear (#4) OK; Log tab no-regression + switch-back (#5) OK. Element-link click-through (#3) fires correctly — the only existing demo commands delete the elements they target, so live selection/zoom can't be *shown*, but the navigation path works. Follow-up: add an AlphaModule demo command that creates a few elements and emits their ids as output links so click-through can be demonstrated against live elements (see new task). Marking Done.
---
<!-- COMMENTS:END -->
