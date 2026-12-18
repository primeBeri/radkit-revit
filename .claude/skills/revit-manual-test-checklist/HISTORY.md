# revit-manual-test-checklist: history

Why the skill says what it says. See `.claude/history/README.md` for what goes here.

## TASK-383 (2026-12-18): a pulldown item runs by Invoke on its Button

Step 4a said UIA clicks on a pulldown item do nothing, so a leg had to `PostCommand` the item through rvt-mcp. That
was wrong. A UIA dump of the opened Spy pulldown (pyRevit module, Revit 2026.5) shows three elements with the
item's name: a `ListItem` (`SelectionItem` only), the `Button` inside it (`Invoke`) and a `Text`. The leg found the
first by name, the `ListItem`, and its `Select()` does nothing. `Invoke` on the `Button` ran the command through the
ribbon on 2025.5, 2026.5 and 2027.3 (its log line and "completed"). The other observation behind the old sentence, an
item with no button inside, was a menu opened for the second time in a session, which `tools/smoke/legs/task-349.ps1`
already describes. Kept: `PostCommand` through rvt-mcp for a second item in the same session.

## TASK-394 (2026-12-18): owned windows, the toast's click, and the save prompt

The toast smoke first looked for the toast and the Output window among the desktop root's children and found
neither, though both were up: UIA lists a window Revit owns under Revit's main window (`drive392.ps1` had already
allowed for that). Throw Test's own failure dialog (`#32770`, "[RadKit] Command failed — see the Output window")
then held the next command and the close until the run was killed; its `Close` is a Win32 child. A click posted to
the toast (`WM_MOUSEMOVE`, `WM_LBUTTONDOWN`/`UP`, 649 ms after it appeared) did nothing, because WPF reads the real
cursor; real input (`SendInput`, `SetCursorPos`) moves the owner's pointer and needs their OK. Raising the toast's own
`MouseLeftButtonUp` in-process through rvt-mcp ran the real handler, and the Output window opened pinned to the
block on all three years. CreateDemo edits the scratch model, so the close stopped at the `Save File` task dialog,
whose buttons UIA does not expose; `TDM_CLICK_BUTTON` with `IDNO` answered it.
