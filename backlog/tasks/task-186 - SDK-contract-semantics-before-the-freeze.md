---
id: TASK-186
title: SDK contract semantics before the freeze
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:29Z'
updated_date: '2026-12-10T06:08:04Z'
labels:
  - should-v1
milestone: m-13
dependencies:
  - TASK-150
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: enhancement
ordinal: 31700
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-25 and V1-27: several SDK semantics are undocumented or awkward to freeze: `IOutputChannel` writes outside a command and the scope of `Clear()`, the `ElementId`-only element link, `GetManifest()` returning mutable schema types, and `IRadKitLogger`'s missing warning-with-exception overload (03 CQ-21, CQ-22, CQ-48).

- **Tier (after decisions):** should-v1 · V1-25, V1-27 · Size M · Phase P2, before the freeze gate · Owner legs: the owner decides AC#1 and AC#3
- **Depends on:** N-34. On the freeze-gate list (SDK surface)
- **Decisions applied:** none
- **Source:** 06 §3 N-36 (03 CQ-21, CQ-22, CQ-48)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 `IOutputChannel` semantics are decided and documented, and behaviour matches (headless `OutputHistory` tests), covering writes outside a command (an ad hoc block or one log line, and no empty window popping up) and the scope of `Clear()`
- [x] #2 `WriteElementLink(long)` is added, with the `ElementId` overload kept as a default interface method
- [x] #3 `GetManifest()` returns a snapshot, and whether the schema types stay public and mutable is decided (`EditorBrowsable(Never)`, or internal)
- [x] #4 `IRadKitLogger` gains `Warning(Exception, …)` and `IsEnabled` as default interface methods, and the `EventTracker` templates stop concatenating exception text (tests)
- [x] #5 It lands before the 1.0.0 baseline, or moves to 1.1 by owner decision
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
> **Execution:** via `Radberi-PlanExecute`. Self-approved under the owner's standing delegation.

# TASK-186: SDK contract semantics before the freeze

**Owner legs.** AC#1 and AC#3 are the owner's to decide: MANUAL-CHECKS §2 item 4 (a, b, c). The recommended answers are built here, and stay reversible until the 1.0 baseline. Version 1.0.0 is a major, so the `IOutputChannel` change below is allowed. Only RAD·kit's own types implement `IOutputChannel`.

**Rules:** `output-window.md`, `testing.md`, `commands.md`; `docs/conventions/compatibility.md`.

**Task 1:** `IOutputChannel.WriteElementLink(long)` (AC#2)
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:**
- **The interface.** `void WriteElementLink(long id, string? label = null)` becomes the abstract member. The `ElementId` overload becomes a default interface member, `=> WriteElementLink(id?.Value ?? -1, label)`, so an implementer names no Revit type.
- **Implementers:** CoreOutputChannel, NullOutputChannel and FakeOutputChannel.
- **Bookkeeping:** update the InterfaceGrowthTests pins and PublicAPI.Unshipped.
- **Docs:** `compatibility.md` records the 1.0 break for implementers.
- **Tests:**
  - **Headless:** a test double that implements only the `long` overload constructs and records the link, which proves it is behind no load wall. The ElementId DIM is checked in the in-Revit tier, since `ElementId` needs RevitAPI.

**Task 2:** `IRadKitLogger`: `Warning(Exception, …)` and `IsEnabled` (AC#4)
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- **The interface.** Both are default interface members:
  - `Warning(ex, message, args)` by default appends `" ({ExceptionType}: {ExceptionMessage})"` to the template, with the values passed as arguments, never concatenated.
  - `IsEnabled(RadKitLogLevel)` returns true by default.
- **Overrides:**
  - SerilogLogger forwards the exception to Serilog, and answers `IsEnabled` from its level.
  - NullLogger: `IsEnabled` is false.
  - FakeRadKitLogger records the exception.
- **EventTracker** stops concatenating exception text: `_log.Warning(ex, "...")`.
- **Tests:** headless, for each implementation and for EventTracker.

**Task 3:** Output outside a command and `Clear()` scope (AC#1, decision §2 item 4a and 4b)
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:** in `OutputHistory`:
- **A write with no command begun** opens an **ad hoc block** (`OutputCommandBlock.IsAdHoc`, titled with the channel's name).
- **Its lifetime:** later writes from the same (module, name) append to it. A command's BeginCommand, or a write from another channel, ends it. It never gets a "Command …" footer: OutputPane and OutputHistoryText skip the footer for ad hoc blocks.
- **The empty window cannot occur any more:** every write now lands, so `EnsureVisibleForOutput` always has something to show.
- **`CoreOutputChannel.Clear()`** clears only its own (module, name) block: the current command's or the ad hoc one. A running command is re-armed, as `Clear()` already does. The window's Clear button keeps `ClearOutput()`.
- **Docs:** the `IOutputChannel` XML docs state both semantics, and writes during another command's run; so does `output-window.md`.
- **Tests:** headless `OutputHistoryTests` for each case.

**Task 4:** `GetManifest()` returns a snapshot (AC#3, decision §2 item 4c)
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- `RadKitServiceProvider.GetManifest()` returns a deep copy, so changing it, ribbon lists included, changes nothing in Core.
- The schema types stay public (decision record).
- **Tests:** headless.

**Task 5:** Validation
- Standard verification on all three years.
- The in-Revit tier on 2026: the ElementId DIM, and output from a command.
- The smoke legs on every installed year.
- MANUAL-CHECKS: an optional human glance at an ad hoc block in the Output window.

**Task 6:** End-of-plan review. Pass 1 by the agent; Pass 2 if the diff is over 200 lines.

**Task 7:** Learning capture.
<!-- SECTION:PLAN:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Settles four SDK semantics before the 1.0.0 public-API baseline (03 CQ-21, CQ-22, CQ-48). The next release from master is 1.0.0; `IOutputChannel` implementers change (compatibility.md).

**What changed**
- **Element links (AC#2).** `IOutputChannel.WriteElementLink(long id, string? label)` is now the member implementers write. The `ElementId` overload is a default interface member that forwards to it. `FakeOutputChannel` no longer names `ElementId`, so it runs in headless tests, and a functional core may take `IOutputChannel`. A fixture compiled with Revit references (`HappyFixtureModule.OutputProbe`) proves the interface call works headless.
- **Logging (AC#4).** `IRadKitLogger` gains default members `Warning(Exception, …)` and `IsEnabled(level)`.
  - `SerilogLogger` implements both; `IsEnabled` respects the module's level and Serilog's global level.
  - `EventTracker` logs the exception object and a structured count instead of concatenated text.
  - `NullLogger` and `FakeRadKitLogger` follow suit; the fake gains `MinimumLevel`.
- **Output outside a command, and `Clear()` (AC#1, decision-029).**
  - A write with no command running is no longer dropped while an empty window opens. It goes into an ad hoc block named for its channel: no outcome or footer, listed as "outside a command". The next command, or another channel's write outside a command, ends it.
  - `IOutputChannel.Clear()` clears only the channel's own open block (`OutputHistory.ClearOwn`, new `BlockRemoved` event). The window's Clear button still clears everything.
- **Manifest (AC#3, decision-028).** `GetManifest()` returns a deep copy (`ManifestSnapshot`, a JSON round trip). A test walks every public property of the full golden-corpus manifest. The schema types stay public and settable. `FakeRadKitServiceProvider.GetManifest` returns a copy too.
- **Owner decisions.** Taken as recommended in MANUAL-CHECKS §2 item 4 (a, b, c), and reversible before the baseline. A follow-up question on crowding out command history is listed there and tracked as TASK-274.

**Review**
- The Direction Check found two bugs, both fixed with tests:
  - a silent command left the lazy-flush state armed, so the next write outside a command opened a block that never closed;
  - `ClearOwn` went unrendered in the Last-command view.
- Pass 1 found no Critical issues. Fixed: I1 (`IsEnabled` ignored Serilog's global level), I2 (no headless proof of the interface call), and M1–M9 (docs, fake alignment, unused usings). I3 went to the owner.
- Pass 2: three simplifications applied; the `SubLabel` switch was skipped (WPF code with no headless tests).

**Verification**
- Standard verification on 2025, 2026 and 2027: 1128 tests on each year (floor raised from 1097 to 1128), zero warnings, format clean.
- One unrelated flake on R26, StagingLockTests, already tracked as TASK-266; this occurrence is noted there.
- In-Revit suite on 2026: 40/40, including `WriteElementLink_AnElementId_ForwardsItsValueToTheLongOverload`.
- Smoke legs 162-1..5 and the year-state leg: PASS on all three years.

**Follow-ups**
- TASK-274: writes outside a command crowding out command history; waits on the owner.
- TASK-266: notes added.
- TASK-045: notes added (`FakeOutputChannel` is now headless).
- TASK-273: a duplicate of TASK-266, archived.
<!-- SECTION:FINAL_SUMMARY:END -->
