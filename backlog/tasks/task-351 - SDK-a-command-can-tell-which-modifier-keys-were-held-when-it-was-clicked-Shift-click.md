---
id: TASK-351
title: >-
  SDK: a command can tell which modifier keys were held when it was clicked
  (Shift-click)
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-15T12:07:57Z'
updated_date: '2026-12-15T16:18:49Z'
labels:
  - sdk
  - pyrevit
  - must-v1
milestone: m-24
dependencies: []
priority: medium
type: feature
ordinal: 41705
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while planning the pyRevit Pick port (2026-12-15). pyRevit gives a command an alternative behaviour when it is Shift-clicked; its Pick tools, for example, add to the selection. A RAD·kit command cannot tell which modifier keys were held when its button was clicked. The Pick port needs this, so the owner chose that it forces the question.

This is new SDK surface: it falls under compatibility.md's freeze, and it has to be designed before 1.0's baseline (TASK-131).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 A RadKitCommandBase command can read whether Shift, Ctrl and Alt were held when its ribbon button was clicked, including for an item in a pulldown or split button
- [ ] #2 The new members are in PublicAPI.Unshipped and documented in command-authoring.md, with a note on how Revit's own Shift-click behaviour interacts
- [ ] #3 In-Revit or smoke evidence on every year: a Shift-click and a plain click reach the command differently
- [ ] #4 The SDK.Testing fake runs a command as if Shift-clicked (in Revit, through RevitCommandRunner), and a command's decision on the keys is testable headless (CommandModifierKeys loads without Revit; the context types cannot, load wall)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Design (researched 2026-12-15):
- **SDK:** a `[Flags] enum CommandModifierKeys { None = 0, Shift = 1, Control = 2, Alt = 4 }`, and
  `IRevitCommandContext.ModifierKeys`, a **default interface member** returning `None`.
  - It's a default member because compatibility.md › *Interface growth* requires one: authors implement this interface, and SDK 2026.0.9.1 is already published.
  - It's our own enum, not WPF's `ModifierKeys`, because commands.md says to keep `System.Windows.*` out of every SDK signature.
- **Core:** the proxy reads the keys at the very top of `RadKitCommandProxy.Execute`, before it resolves the module or loads assemblies, which can take time. It uses Win32 `GetKeyState`, which gives the key state as of the last input message the UI thread read: the click itself, not the moment Execute runs. This is the same approach pyRevit takes.
  - The snapshot goes through `ResolveAndInitialize` into `RevitCommandContext`.
  - The mapping is a pure function, `Read(Func<int, short>)`, so it can be tested headless.
- **SDK.Testing:** `FakeRevitCommandContext.ModifierKeys { get; set; }`, usable headless (no Revit types). `RevitCommandRunner` already accepts `CommandRunOptions.Context`.
Tasks: 1 SDK contract + Core capture (Complex); 2 SDK.Testing fake; 3 AlphaModule log line + smoke leg 351-1 on every year; 4 docs; 5 CI; 6 ProductionReadiness Pass 1; 7 learning capture. Self-approved under the owner's delegation (2026-12-15: 'Lets implement shift click for V1').
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-15: the owner made every v1 action must-v1 and asked for Shift-click in v1.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-15T12:24:43Z

---

Paused by the owner at plan Task 1-2 (2026-12-15). Done, uncommitted in worktree RadKit-s351: the SDK enum CommandModifierKeys, the default member IRevitCommandContext.ModifierKeys, the Null and Fake overrides, Core's ModifierKeySnapshot (GetKeyState) read first in RadKitCommandProxy.Execute, headless mapping tests, and in-Revit tests in CommandRunnerIntegrationTests. Solution builds at 0 warnings. Resume from: read the headless suite's result, then Task 3 (AlphaModule log line and smoke leg 351-1), Task 4 (docs), and AC#2's rewording (the context types can't load headless, so the decision is tested on the enum and the fake in Revit).

---

created: 2026-12-15T15:14:06Z

---

Resumed from: headless suite read (1955/0), Task 3 next.

---
<!-- COMMENTS:END -->
