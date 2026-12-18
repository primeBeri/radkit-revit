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
