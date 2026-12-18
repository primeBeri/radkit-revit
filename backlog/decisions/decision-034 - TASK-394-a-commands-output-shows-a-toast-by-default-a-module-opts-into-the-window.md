---
id: decision-034
title: >-
  TASK-394: a command's output shows a toast by default; a module opts into the
  window
date: '2026-12-18T13:27:34Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
The Output window opened on every write, so a one-line success notice (Tab Colouring's 'on') put a large window over Revit that had to be dismissed by hand, worst on one monitor. module.huml is frozen at 1.0 (TASK-131), so the key and its default had to be settled before the baseline.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
module.huml gains output: toast | window, at module level, on a push button and on a dropdown item; a command's unset value inherits its module's, then Core's default, toast (owner, 2026-12-18). A misspelt value warns at load and reads as unset, so it inherits. A command that throws, or ends Failed having written output, opens the window whatever is set. Writes outside a command follow the module's value (owner, 2026-12-18); Core's own crash marker opens the window. config.huml's always-open-output (default false) opens the window for every command.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
Existing modules change behaviour without editing their manifest: a successful command now shows a toast instead of the window, so a report that must be read sets output: window. An older Core ignores the key (unknown keys are ignored), so a module that sets it still loads there and keeps the old window. The toast is a new non-activating window on Revit's frame; its click pins the Output window to that block.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
Default window (today's behaviour, every module opts into toasts): rejected, as the jarring case is the common one. Ad hoc writes always toast, or always open the window: rejected for following the module's own choice. A typo reading as toast rather than inheriting: rejected, so a typo on one button cannot override its module's window.
<!-- SECTION:ALTERNATIVES:END -->

