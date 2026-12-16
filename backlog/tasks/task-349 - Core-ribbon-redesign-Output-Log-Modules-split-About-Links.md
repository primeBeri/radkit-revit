---
id: TASK-349
title: 'Core ribbon redesign: Output Log, Modules split, About, Links'
status: In Progress
assignee:
  - '@claude'
created_date: '2026-12-15T12:07:16Z'
updated_date: '2026-12-16T02:58:17Z'
labels:
  - ribbon
  - icons
  - must-v1
milestone: m-23
dependencies:
  - TASK-344
  - TASK-346
  - TASK-348
priority: medium
type: enhancement
ordinal: 41600
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner action (2026-12-15): rework the Core panel, built by hand in `App.CreateCoreRibbonPanel`, into four large buttons. Owner decisions:
- Icons are the closest Material.Icons glyphs to the Material Symbols the owner named. All of them exist in Material.Icons 3.0.2.
- The About button uses the Signal Yellow tile (`docs/assets/radkit-icon.svg`). This is an exception to the assets README's rule that ribbon icons are not logos, and this task amends that rule.

The four buttons:
1. **Output Log:** push button, with today's icon (console).
2. **Modules:** split button, Puzzle. Its face always opens the Modules window. Its items are Reload all (Refresh) and Update all (TrayArrowDown), with the behaviours from TASK-346.
3. **About:** push button, with the Signal Yellow tile.
4. **Links:** pulldown, Link. Its items:
   - RAD·kit Repo (CubeOutline);
   - RAD·kit Help Documentation (FileDocumentOutline): the Pages site's Help section, TASK-348;
   - RAD·kit Developer Documentation (FileDocumentOutline): its Developer section;
   - Report Bugs (Bug): the repository's GitHub Issues;
   - Open Modules Folder and Open Logs Folder (FolderOpen);
   - About HUML (Link): huml.io.

It replaces today's Reload Modules, Update Modules and Open Folders buttons, and covers TASK-115 (a distinct Update Modules icon).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The Core panel shows Output Log, Modules (split), About and Links (pulldown), large, in that order, with the items and icons the description lists, theme-tracked in both themes
- [ ] #2 The Modules split button's face always opens the Modules window (not synchronised to the last item); Reload all and Update all behave as in the Modules window
- [ ] #3 Every Links item opens its target; the documentation items open the Pages site's Help and Developer sections
- [ ] #4 On the Add-Ins fallback panel (TASK-216: no tab left) the same buttons appear
- [ ] #5 The smoke legs, rc-checklist steps and docs that name the old buttons (Reload Modules, Update Modules, Open Folders) are updated, and the legs pass on every year
- [ ] #6 TASK-115 is closed as covered by this task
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
# TASK-349 plan: Core ribbon redesign (self-approved, owner's standing delegation)

> **Execution:** via `Radberi-PlanExecute`. Worktree `RadKit-s349`, branch `feat/task-349-core-ribbon`.

**Task 1:** The icons
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- Generate the Material glyphs into `src/RadKit.Revit.Core/Resources`, each at 16 and 32 px, light and dark:
  - Puzzle, Refresh, TrayArrowDown, Link, CubeOutline, FileDocumentOutline, Bug, FolderOpen.
  - Run `dotnet run --project tools/RadKit.Revit.IconHelper -- generate … --output src/RadKit.Revit.Core/Resources`.
- The About tile:
  - Extend `MarkRenderer` to draw `rect` (`x`, `y`, `width`, `height`, `rx`).
  - `mark` also writes `about_{16|32}_{D|L}.png` from `radkit-icon-16.svg` (16 px) and `radkit-icon.svg` (32 px). The tile is the same in both themes.
- Embed the new PNGs in Core's csproj, and drop `reload_32`, `about_32` (both 1×1), `modules_16` and `folder_16`.
- Tests first: `MarkRendererTests` asserts rect support and that Core's committed `about_*` match a fresh render, as the placeholder test does.
- Amend `docs/assets/README.md`: the About tile is the second exception to "ribbon icons are not logos".
**Acceptance Criteria:**
- Every icon the layout names exists as an embedded resource at both sizes and in both themes (Task 2's test).
- A stale about icon fails a test that names the command which regenerates it.

**Task 2:** The Core panel as a Revit-free layout, and the ribbon built from it
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:**
- New `Ribbon/CorePanelLayout.cs`, with no Revit types. Its items, in order:
  1. Output Log: push, `console`.
  2. Modules: split, `puzzle`. Items: Modules (face), Reload all (`refresh`), Update all… (`trayarrowdown`).
  3. About: push, `about`.
  4. Links: pulldown, `link`. Items:
     - RAD·kit Repo (`cubeoutline`);
     - RAD·kit Help Documentation (`filedocumentoutline`);
     - RAD·kit Developer Documentation (`filedocumentoutline`);
     - Report Bugs (`bug`);
     - Open Modules Folder (`folderopen`);
     - Open Logs Folder (`folderopen`);
     - About HUML (`link`).
- Each item carries its name, text, tooltip, icon and command class name. Write the class name as `"RadKit.Revit.Core.Commands." + nameof(X)`, never `typeof`, which would load RevitAPIUI headless.
- New `CoreLinks` (Revit-free) holds the URLs:
  - the repo;
  - `{site}/help/` and `{site}/developer/`;
  - the repo's `/issues`;
  - https://huml.io/.
- New `Commands/CoreLinkCommands.cs`: an abstract `CoreLinkCommand : IExternalCommand` with `protected abstract string Url`, opening it with `UseShellExecute`. One sealed subclass per link.
- `App.CreateCoreRibbonPanel` builds from the layout:
  - large buttons only;
  - the split's `IsSynchronizedWithCurrentItem = false`;
  - every face and item tracked for theme switches (`ThemeManager.TrackCore` widened from `PushButton` to `RibbonButton`).
  - The Add-Ins fallback panel uses the same path.
- Remove the Reload Modules, Update Modules and Open Folders buttons and `LoadEmbeddedIcon`.
- Headless tests:
  - the order and kinds;
  - every icon embedded, 4 variants each;
  - every link https, with the docs URLs under `mkdocs.yml`'s `site_url` and their pages present in `docs/`;
  - names unique.
- Rules: `ribbon.md`, `icons.md`, `commands.md`, `testing.md`.
**Acceptance Criteria:**
- TASK-349 AC#1–4, AC#2 judged in Revit: after Reload all is run from the dropdown, the face still opens Modules. If Revit follows the last item even when not synchronised, reset `CurrentButton` after each item runs.

**Task 3:** User-facing text and docs that name the old buttons
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- Strings that tell the user to press a button that no longer exists now say **Modules › Reload all** or **Modules › Update all**, tests first:
  - `ErrorRecovery` (82–83);
  - `ModuleLoadMarkers` (217, 224);
  - `UpdatePolicyText` (20);
  - `UpdateResults` ("use Reload Modules or restart Revit");
  - any other user string the grep finds.
- The Updates window keeps its title "Update Modules", and the reload confirmation keeps "Reload Modules": they are windows, not buttons, and leg 346-1 finds them by those titles. Code comments are updated where they name the ribbon button.
- Docs: `installation.md`, `distribution.md`, `module-publishing.md`, `core-config.md`, the templates' README and AGENTS, `rc-checklist.md` (RC-03, the TASK-216 fallback step and the update steps), the `revit-manual-test-checklist` skill, `ribbon.md`, and `CorePanelPlacement`'s comment.
**Acceptance Criteria:**
- No user-facing string or user doc tells the user to press Reload Modules, Update Modules or Open Folders.

**Task 4:** Validation
- Standard verification on R25, R26 and R27, the format check, and the strict docs build.
- Smoke on 2025, 2026 and 2027:
  - legs 039-1, 312-1 and 346-1, which click About and Modules; fix the legs if the split face's UI Automation name differs;
  - a new leg 349-1: the panel's four buttons in order; Modules opens the window; Reload all and Update all from the dropdown; afterwards the face still opens Modules; each Links item is listed;
  - captures of the panel in both themes.
- A Links item that opens a browser is checked by its command's log line, not by opening a browser.
- Commit.

**Task 5:** End-of-plan review. It has a Complex task, so Pass 1 is the `Radberi-ProductionReadiness` agent.

**Task 6:** Learning capture (may be empty). Close TASK-115 as covered by this task (AC#6).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Found at TASK-344 (2026-12-15): Core's about_32.png and reload_32.png are 1x1 px images, so About and Reload show no icon; folder_16.png and modules_16.png are hand-made (not the Icon Helper). TASK-344 regenerated only the Icon Helper's glyphs; this redesign should give these buttons real icons.

From TASK-348 (2026-12-16): the Links menu's two documentation items point at https://primeberi.github.io/radkit-revit/help/ (RAD·kit Help Documentation) and https://primeberi.github.io/radkit-revit/developer/ (RAD·kit Developer Documentation). Both are section index pages (docs/help/index.md, docs/developer/index.md), so the URLs stay put when pages are added.

Pass 1 (Radberi-ProductionReadiness): no Critical, two Important, five Minor. Fixed: I1, [Transaction]/[Regeneration] on each sealed link command (not inherited from the abstract base), and leg 349-2 now runs Links › RAD·kit Help Documentation and checks 'Links: opened …/help/' with no External Command Failure dialog. I2, the split's IsSynchronizedWithCurrentItem and the face's theme tracking are set right after AddItem, each menu item is added in its own try (warning 'Core ribbon: the {Button} item of {Menu} could not be added'), and a split whose first item fails adds no others. M1, each link's URL is on its layout item (CoreItem.Link) and CoreLinkCommand reads it by class name; a new test pins text → URL. M2, the Process from Process.Start is disposed. M3, a negative run on 2026 with the flag flipped to true: 349-1 FAILed with 'face runs ReloadModules; window: False' (the face check now reads the item from the face's automation id, and clicks the face only when it runs Module Management). M4, MarkRenderer's nested loops braced. M5, rebase before the PR. Out of scope, a draft: OpenModulesFolder/OpenLogsFolder have no try/catch around Process.Start. TASK-115: the Update all tooltip now names RAD·kit Core and module updates.
<!-- SECTION:NOTES:END -->
