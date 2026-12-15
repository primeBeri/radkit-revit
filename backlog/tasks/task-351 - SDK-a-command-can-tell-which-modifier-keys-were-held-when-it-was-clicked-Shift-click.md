---
id: TASK-351
title: >-
  SDK: a command can tell which modifier keys were held when it was clicked
  (Shift-click)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-15T12:07:57Z'
updated_date: '2026-12-15T17:53:56Z'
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
- [x] #1 A RadKitCommandBase command can read whether Shift, Ctrl and Alt were held when its ribbon button was clicked, including for an item in a pulldown or split button
- [x] #2 The new members are in PublicAPI.Unshipped and documented in command-authoring.md, with a note on how Revit's own Shift-click behaviour interacts
- [x] #3 In-Revit or smoke evidence on every year: a Shift-click and a plain click reach the command differently
- [x] #4 The SDK.Testing fake runs a command as if Shift-clicked (in Revit, through RevitCommandRunner), and a command's decision on the keys is testable headless (CommandModifierKeys loads without Revit; the context types cannot, load wall)
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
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

Evidence (2026-12-15):
- Headless 1956/0 (the key mapping; WPF-compatible values).
- In-Revit 65/65 on 2025, and on 2026/2027 everything but TASK-352's test, which this branch didn't touch. The new tests passed on every year: the fake, the null context and the default member, plus the dispatch test (keys through ResolveAndInitialize).
- Smoke leg 351-1 (RC-83), 13 checks a year, PASS on 2025, 2026 and 2027: a first run with Shift let go at once; plain, Shift, Ctrl and Shift+Ctrl; a later Shift let go at once; Tool One in a pulldown with Shift and with Ctrl; the Split Demo face with Shift.
- Not driven by the leg (three attempts): a click during Wall, and the split drop-down's item. RC-83 step 5 and MANUAL-CHECKS hand them to the owner. The docs don't claim them.

Review: the direction check found SaveCommand's [Transaction] misplaced; fixed. Production readiness found no Critical issues. Its fixes were applied:
- the enum takes WPF's values;
- split and quick-release cases;
- leg hardening;
- the dispatch test;
- the mechanism wording;
- the fake's stale headless claim.

Smoke-window record: RC-83 PASS on 2025.5, 2026.5 and 2027.3.

By hand (owner, 2026, 2026-12-15): a Shift-click of Split Demo's drop-down item reports Shift (pass). During Wall, Revit disables the RAD·kit tab (and most add-ins), so there is no click to read: documented as Revit's rule in command-authoring.md; RC-83 step 5 now covers only the drop-down item. The owner's question about keeping a button active became an Ideas spike.

Correction (2026-12-15, TASK-352): the '65/65 on 2025' above is wrong. That 2025 run's report was garbled (copies of one result in place of others: TASK-354). Reload_ANewPanel threw on every year, 2025 included. TASK-351's own tests passed on 2026 and 2027, where the lists are clean.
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

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A RAD·kit command can now tell which modifier keys were held when its button was clicked. This is pyRevit's Shift-click, and the Pick port (TASK-350.02) needs it.

**SDK** (frozen at 1.0):
- `CommandModifierKeys` is a `[Flags]` enum: `None`, `Alt` = 1, `Control` = 2, `Shift` = 4. These are WPF's values, so a cast between the two keeps each key.
- `IRevitCommandContext.ModifierKeys` is a default interface member returning `None`, so existing implementations still compile (compatibility.md › Interface growth). `NullRevitCommandContext` returns `None`.
- SDK.Testing: `FakeRevitCommandContext.ModifierKeys` is settable.

**Core:**
- `ModifierKeySnapshot` reads Win32 `GetKeyState`: the keys as of the click, not of the moment the command runs.
- `RadKitCommandProxy.Execute` reads it as its first statement and hands it through `ResolveAndInitialize` to `RevitCommandContext`.

**Tests:**
- Headless: the mapping, and the values match WPF's.
- In-Revit: the fake, the null context, the default member on an older-style implementation, and the keys through the real dispatch (a probe command in RibbonFixtureModule). The context types can't load headless, so AC#2 was reworded: a command's decision is tested headless on the enum, and the whole command in Revit with the fake.

**Smoke:** AlphaModule's Hello logs the keys it saw. Leg 351-1 (RC-83) clicks with real input, 13 checks a year, and passes on 2025, 2026 and 2027:
- the first run, with Shift let go at once;
- plain, Shift, Ctrl, and Shift+Ctrl;
- a later click with Shift let go at once;
- a pulldown item with Shift and with Ctrl;
- a split button's face with Shift.

A click during Wall and the split drop-down's item couldn't be driven from UI Automation. They are the owner's, by hand (RC-83 step 5), and the docs don't claim them.

**Docs:** command-authoring.md › Modifier keys (Shift-click); compatibility.md; commands.md (read the keys first, and why); the smoke README (also: legs run under strict mode); a history entry.

**Also fixed on the branch:**
- `SaveCommand` regained its `[Transaction]`, which the direction check caught.
- `FakeRevitCommandContext` no longer claims it can be created headless.

**Found and triaged:** DRAFT-002 became TASK-352 (Bug Fixes, must-v1). `RibbonIntegrationTests.Reload_ANewPanel_IsBuiltOnItsOwn…` matches `TrackedButtons` as `(PushButton, …)`, but it is `(RibbonButton, …)`. It fails in Revit on 2026 and 2027, and this branch doesn't touch it.
<!-- SECTION:FINAL_SUMMARY:END -->
