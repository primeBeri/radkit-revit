---
id: TASK-087
title: >-
  UI-service edges: command-link Choose, file/folder pickers; refit the samples
  off raw TaskDialog (PY-05)
status: Done
assignee:
  - '@claude'
created_date: '2026-07-02T21:24:00Z'
updated_date: '2026-12-10T10:52:42Z'
labels:
  - route-to-v1
  - sdk
  - should-v1
milestone: m-13
dependencies: []
references:
  - plans/route-to-v1/01-pyrevit-intent.md
priority: medium
ordinal: 31900
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-25 (Should-v1). Both samples bypass the service the SDK provides: HelloCommand (AlphaModule.cs:55) and BetaCommand (BetaModule.cs:64) call raw TaskDialog.Show, which teaches newcomers the unsmoothed path at the place they copy from. IRadKitUiService also stops short of the two dialogs Revit developers hand-roll most: a command-link chooser and file/folder pickers (pyRevit's pick_file/pick_folder and CommandSwitchWindow). Add Choose(...), PickFile and PickFolder with Revit/BCL-only signatures (no System.Windows.* in SDK signatures), and refit both samples. These are SDK surface additions, so they land before the 1.0.0 API baseline (TASK-131) or wait for 1.1.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 IRadKitUiService gains a command-link Choose and PickFile/PickFolder with Revit/BCL-only signatures. FakeRadKitUiService stays headless-constructable, and the default-interface-member rule is respected where Revit types appear.
- [x] #2 Both sample commands use the UI service instead of raw TaskDialog.Show.
- [x] #3 Headless tests cover the fakes' scripted behaviour for the new members, seen failing first.
- [x] #4 The members are documented (XML docs gate) and shown in the module-authoring guide.
- [x] #5 Standard verification passes for every supported Revit year. A manual 2026 smoke of Choose, PickFile and PickFolder is listed for the user.
- [x] #6 Merged before the 1.0.0 API baseline is committed, or re-milestoned to 1.1 by owner decision. If it lands after 1.0.0, the new members are default interface members, so that TASK-131's API check passes and third-party implementers do not break.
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
> **Execution:** This plan is implemented via `Radberi-PlanExecute`. Worktree `RadKit-s55` (a sibling of the main checkout), branch `feat/task-087-ui-edges`.

**Design (self-approved under the owner's delegation):**
- `Choose`, `PickFile` and `PickFolder` are **default interface members** answering "cancelled" (`null`). `InterfaceGrowthTests` stays unchanged, and no implementer breaks, before or after 1.0. The fake, the null service and Core override them.
- `int? Choose(string prompt, IReadOnlyList<UiChoice> choices, string title = "RAD·kit")` returns the chosen index, or `null` if cancelled.
  - `UiChoice` is a sealed record `(string Text, string? Detail = null)` with an implicit conversion from `string`, so `Ui.Choose("Next?", ["Export", new("Print", "to the default printer")])` works.
  - It returns an index, not `T?`: a generic `T?` returns `0` on cancel for an enum.
- `string? PickFile(string? filter = null, string title = "Open", string? initialDirectory = null)`. `filter` is the Windows file-dialog filter, `"Excel workbooks (*.xlsx)|*.xlsx"`.
- `string? PickFolder(string title = "Select a folder", string? initialDirectory = null)`.
- BCL-only signatures: no `System.Windows.*` (`ui-service.md`).

**Task 1:** SDK contract: the three members, `UiChoice`, the fake and the null service
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:**
- `src/RadKit.Revit.SDK/Ui/IRadKitUiService.cs`: the three default members, with full XML docs covering the return on cancel, the filter format, UI thread only, and that the default answers "cancelled".
- `src/RadKit.Revit.SDK/Ui/UiChoice.cs`: the new public record.
- `NullRadKitUiService`: inherits the defaults; update its remarks.
- `FakeRadKitUiService`: scripted answers mirroring `AskForString`:
  - `ChooseResults` (`Queue<int?>`) and `ChooseDefault`;
  - `PickFileResults`/`PickFileDefault` and `PickFolderResults`/`PickFolderDefault`;
  - each call recorded in `Calls`.
- PublicAPI Unshipped for the SDK and SDK.Testing.
- Rules: `ui-service.md`, `testing.md`; `docs/conventions/compatibility.md` › Interface growth.
**Acceptance Criteria:**
- Headless tests, seen failing first:
  - the fake's scripted and default answers, and the recorded calls, for all three;
  - an implementer that overrides only the pinned abstract members gets `null` from all three;
  - `NullRadKitUiService` returns `null`;
  - the `UiChoice` implicit conversion.
- `InterfaceGrowthTests` is unchanged and passes. The fake stays Revit-free.

**Task 2:** Core: `ChooseWindow` and the pickers
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- `src/RadKit.Revit.Core/UI/ChooseWindow.cs`: code-only, Pattern B, like `AlertWindow`.
  - The prompt, then one command-link button per choice: the text, with `Detail` dimmed beneath.
  - A Cancel button; Escape cancels.
  - A `ScrollViewer` for long lists.
  - Owned via `RevitWindowOwner`.
- `RadKitUiService`:
  - `Choose` throws `ArgumentException` for an empty list, and `ArgumentNullException` for a null prompt or list.
  - `PickFile` uses `Microsoft.Win32.OpenFileDialog` (`CheckFileExists`); `PickFolder` uses `Microsoft.Win32.OpenFolderDialog`.
  - Both are shown modally to Revit's active window.
- Core holds only strings, so no module type is captured.
- Rules: `ui-service.md`, `wpf.md`, `wpf-templates.md` (no `ControlAppearance.Primary`).
**Acceptance Criteria:**
- Argument validation tested headless if `RadKitUiService` constructs headless; otherwise covered in the in-Revit check (Task 5).
- Build is warning-free on all three years.

**Task 3:** Refit the samples off raw `TaskDialog.Show` (AC#2)
**Complexity:** Standard
**Skills:** None
**Description:**
- AlphaModule `HelloCommand` derives from `RadKitCommandBase` and calls `Ui.Alert("Hello from AlphaModule v2!", "Alpha")`.
- BetaModule `BetaCommand` derives from `RadKitCommandBase` and becomes a small showcase:
  - `Ui.Choose` between "Pick a file", "Pick a folder" and "Just say hello";
  - then `PickFile`/`PickFolder`/`Alert`, writing the result to `Output`.
- No manifest change.
**Acceptance Criteria:**
- No `TaskDialog.Show` remains in either sample.
- Both build on all three years.

**Task 4:** Documentation (AC#4)
**Complexity:** Standard
**Skills:** None
**Description:**
- `docs/conventions/command-authoring.md`: a "Dialogs" section listing every `Ui` member with a short example, including `Choose`, `PickFile` and `PickFolder` and the cancelled-is-null rule.
- The fakes paragraph names the new scripted answers.
- The template README/AGENTS mention only if they list the UI members.
**Acceptance Criteria:**
- The guide's example matches the signatures (compiled by a test in `Examples/` if cheap).

**Task 5:** Validation
- Standard verification on every year; raise the test-count floor.
- In-Revit suite on 2026; smoke legs on every year.
- **In-Revit check, run myself on 2026:** drive BetaCommand through UI Automation (`tools/smoke/README.md` › Driving Revit unattended):
  - Choose shows its three links;
  - picking a file and a folder returns its path to Output;
  - Cancel and Escape give the cancelled path;
  - AlphaModule's Hello shows the themed alert.
- Only the dark/light **look** goes to MANUAL-CHECKS, which needs human eyes, plus the AC#5 2026 smoke step if the UIA drive cannot reach a dialog.

**Task 6:** End-of-plan review: a Direction Check on Task 1, then Pass 1 (`Radberi-ProductionReadiness`), then Pass 2 if the diff is over 200 lines.

**Task 7:** Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
AC#5: the 2026 smoke of Choose/PickFile/PickFolder was run by Claude, not listed for the owner: a UIA drive (Beta's tour, Alpha's alert) on 2025/2026/2027, which also proved the pickers' modality (owner chain, frame and Output window disabled then enabled). Only human-eyes checks (theme look, second-monitor placement, focus flicker on close) are in MANUAL-CHECKS. AC#6: lands before the 1.0.0 baseline (TASK-131 open); the members are default interface members either way. Minor calls: kept PickFile's filter first (Pass 1 M3 pushback, reason in the summary); left the leftover gamma-module fixture in the 2025 Modules folder (pre-existing, the gate rejects it as designed).

Owner manual check, 2026-12-10 (MANUAL-CHECKS §3 item 5): Pass (dark and light theme; the folder picker on the second monitor). Beta for 2026 had first to be redeployed from master: item 4's test zip had replaced it with an older 1.0.1 build without the chooser.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:46Z

---

P0b backlog rewrite (2026-12 audit): update (freeze-gate item). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-004.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Summary

`IRadKitUiService` gains the two dialogs Revit developers hand-roll most, a command-link chooser and file/folder pickers, and both sample modules now use the service instead of raw `TaskDialog.Show` (V1-25, PY-05).

**SDK, additive only.** These are three default interface members that answer "cancelled" (`null`). `InterfaceGrowthTests` is unchanged, and no existing implementer breaks, before or after 1.0.
- `int? Choose(string prompt, IReadOnlyList<UiChoice> choices, string title = "RAD·kit")` returns the chosen index. `UiChoice(Text, Detail?)` is a new sealed record with an implicit conversion from `string`.
- `string? PickFile(string? filter = null, string title = "Open", string? initialDirectory = null)`.
- `string? PickFolder(string title = "Select a folder", string? initialDirectory = null)`.
- `FakeRadKitUiService` scripts all three (`ChooseResults`/`ChooseDefault`, `PickFileResults`/…, `PickFolderResults`/…). It **rejects what Core rejects**: an empty or null choice list, a choice with no text, a scripted index outside the choices, and a filter with an odd number of `|` parts (as WPF does). A module's test therefore fails where Revit would. `NullRadKitUiService` inherits the defaults.

**Core**
- **The chooser.** `ChooseWindow` is code-only Pattern B: one command link per choice (bold text, dimmed detail, with a UIA name), Cancel, Escape, and scrolling past 420 px.
- **The pickers** are the standard Windows dialogs, shown through the new `RevitWindowOwner.ShowModal`:
  - a hidden host owned by Revit's frame and centred on it;
  - **every visible, enabled window on the UI thread disabled while it is open, as `Window.ShowDialog` does** (the frame, floating panes, the Output window, module windows), and that list re-enabled afterwards;
  - the focus handed back to the window that was active.
- **Why `ShowModal`.** A bare `CommonDialog.ShowDialog()` owns itself to whatever window is active, which left Revit clickable mid-command.
- **Start folder.** `PickerFolder.Usable` drops a start folder Windows would throw on, such as an offline share.

**Samples.** Alpha's Hello uses `Ui.Alert`. Beta's Hello tours `Choose` (pick a file, pick a folder, say hello); a cancelled choice or picker cancels the command.

**Docs**
- `docs/conventions/command-authoring.md` has a new *`IRadKitUiService` members* section: a table, the cancelled-is-null rule, the `UiChoice` and filter formats, and an example pinned to a test (`TheGuidesExample_IsThisCode`).
- `ui-service.md` loads for the new files and states the picker rules; a history entry is added.

**Learning capture.** The sample modules are not in `RadKit.Revit.sln`, so the standard verification never compiled them; CI builds them in its own step. `AGENTS.md`'s verification loop now restores and builds both, as does the smoke checklist's deploy step. There is a history entry in `.claude/history/claude-md.md`.

**Review**
- **Direction Check (Task 1):** passed, with its minor notes fixed.
- **Pass 1 (Production Readiness):**
  - three Important findings fixed: picker ownership, the unusable start folder, and the fake being laxer than Core;
  - the re-check found the pickers disabled only the frame, and that is fixed too;
  - minors fixed.
  - **Pushed back on:** putting `PickFile`'s title first. With the filter first, the analogy mistake `PickFile("Open rooms")` throws, loudly, in the fake and in Revit. With the title first, the opposite mistake would silently filter nothing. The docs show `PickFile(title: "…")`.
- **Pass 2 (simplification):** five of six suggestions applied (the `ShowModal` setup inside its `try`, `CentreOn`, the unused parameter, `ChooseWindow` tidies). The fully qualified Core names in the tests are kept for readability.

## Drafts

- **DRAFT-002 → TASK-277**, *Themed ScrollBar for the UI-service dialogs in dark theme*: Mop-up, post-v1, ordinal 91700. It is cosmetic and predates this task (`SelectFromListWindow` has the same scrollbar).

## Test plan

- **Standard verification**, R25/R26/R27: locked restore, a warning-free build, **1196** headless tests passing on each year (floor 1196), the samples built, and `dotnet format` clean.
- **In-Revit suite**, 2026: 40/40, at e11609d. The later changes touch only UI paths that the suite does not exercise.
- **Smoke legs** (`Invoke-RadKitSmoke.ps1`): PASS on 2025, 2026 and 2027, at e11609d.
- **UIA drive of the new dialogs in Revit**, on all three years at 9f35921, and again on 2026 at the final commit. It covers:
  - the chooser's three links (by UIA name) plus Cancel, with Cancel and Escape both cancelling;
  - PickFolder and PickFile: titled, **owned by Revit's frame**, with **the frame and the Output window disabled while open and enabled after**; pick and cancel return the path or `cancelled`;
  - Beta's hello alert, Alpha's themed alert, the commands completed in the log, and no error lines.
  - On 2025 the log has one error line, which is unrelated: a leftover `gamma-module` fixture in the 2025 Modules folder that requires Revit 2026, rejected by the compatibility gate as designed.
- **Owed to the owner (human eyes, in MANUAL-CHECKS):**
  - the chooser's look in the light and dark themes;
  - picker placement with Revit on a second monitor and not maximised;
  - no other application flashing to the front when a picker closes.
<!-- SECTION:FINAL_SUMMARY:END -->
