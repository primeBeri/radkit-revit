---
id: TASK-349
title: 'Core ribbon redesign: Output Log, Modules split, About, Links'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-15T12:07:16Z'
updated_date: '2026-12-16T11:21:55Z'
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
- [x] #1 The Core panel shows Output Log, Modules (split), About and Links (pulldown), large, in that order, with the items and icons the description lists, theme-tracked in both themes
- [x] #2 The Modules split button's face always opens the Modules window (not synchronised to the last item); Reload all and Update all behave as in the Modules window
- [x] #3 Every Links item opens its target; the documentation items open the Pages site's Help and Developer sections
- [x] #4 On the Add-Ins fallback panel (TASK-216: no tab left) the same buttons appear
- [x] #5 The smoke legs, rc-checklist steps and docs that name the old buttons (Reload Modules, Update Modules, Open Folders) are updated, and the legs pass on every year
- [x] #6 TASK-115 is closed as covered by this task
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

Pass 2: taken C1 (PulldownButtonData, no cast), C2 (no Ribbon./Icons. qualifiers in the new code), C3, D1 (https test reads the layout's URLs), P2, P3. Left: C4 (MarkRenderer flattening changes console order), D2, P1 (Wait-SmokeLog nudges the mouse), P4.
Validation (on c8fa18d + Pass 2): standard verification R25/R26/R27, 0 warnings, headless 2032/2032 each; format clean; strict docs build no issues. Smoke on 2025.5, 2026.5, 2027.3, all PASS: 349-1, 349-2 (Help opens /help/, no failure dialog), 346-1, 312-1, 039-1; 349-1/349-2 again on 2026 after Pass 2. Fallback (AC#4) on 2026 with the TASK-216 scratch tab-filler probe: 14/14, Add-Ins › RAD·kit holds OutputLog, Modules (face), About, Links and none of the old buttons; Module Management opens from it. Captures in both themes on every year (artifacts/task-349, main checkout, not committed). Learning capture: nothing new; the split/pulldown UI Automation quirk is in the revit-manual-test-checklist skill and tools/smoke/README.md. Drafts: DRAFT-002 promoted to TASK-360 (Bug Fixes, low). Human-only: clicking each remaining Links item once is offered in MANUAL-CHECKS (optional).

Owner's look (2026-12-16): liked; About first or last as a visual anchor. Follow-up: TASK-367 (Claude's call: last).
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
RAD·kit's own ribbon panel is now four large buttons: Output Log, Modules, About and Links.

## What changed
- **Modules** is a split button. Its face opens Module Management, and its menu holds **Reload all** and **Update all…**.
  - The split is not synchronised, so the face always opens Module Management, even after a menu item has run.
- **About** shows the Signal Yellow RAD·kit tile.
- **Links** is a pulldown with seven items:
  - RAD·kit Repo;
  - RAD·kit Help Documentation and RAD·kit Developer Documentation (the Pages site's Help and Developer sections);
  - Report Bugs (GitHub Issues);
  - Open Modules Folder and Open Logs Folder;
  - About HUML.
- The old Reload Modules, Update Modules and Open Folders buttons are gone. Their 1×1 and hand-made icons are replaced by Icon Helper icons in both themes.
- **The panel is described by a Revit-free layout** (`Ribbon/CorePanelLayout.cs`), so the headless suite pins:
  - its order, kinds, names and tooltips;
  - that every icon is embedded in all four variants;
  - that every command class exists in Core (read from metadata, never loaded);
  - which page each link opens, and that the documentation URLs sit under `mkdocs.yml`'s `site_url`.
- **App builds Core's panel from the layout**, on the RAD·kit tab or on the Add-Ins fallback panel.
  - Each top-level item and each menu item is added in its own try, with a `Core ribbon:` warning on failure.
  - The split's sync flag and theme tracking are set before its items are added.
  - `ThemeManager.TrackCore` takes any `RibbonButton`, so menu faces and items follow theme switches.
- **The Icon Helper's `mark` command** also renders the About tile, with new `rect` support.
- **User text names the new path.** The crash-marker notice, Error recovery and the update notice now say "Modules › Reload all" / "Modules › Update all". The Updates window ("Update Modules") and the reload confirmation ("Reload Modules") keep their titles.
- **Docs follow:**
  - installation (a Core panel section);
  - distribution, module publishing, core-config;
  - the module templates' README and AGENTS;
  - the rc-checklist (RC-03 step 7, the fallback step, the update steps);
  - the smoke README and the manual-test skill (how UI Automation drives a split button or pulldown);
  - the assets README;
  - the CHANGELOG.
- **TASK-115 is covered.** Update all has its own icon, and its tooltip names RAD·kit Core and module updates.

## Smoke
New legs `tools/smoke/legs/task-349.ps1`:
- **349-1:** the panel's order; the Modules menu; Reload all asks first and a cancel reloads nothing; then the face still opens Module Management.
- **349-2:** Update all answers from the sources; then the face still opens Module Management; Links lists its seven items; Help opens `/help/`.

Each leg opens each menu once per Revit session, because Revit exposes a menu's items as invokable buttons only at the first opening. Legs 312 and 346 now pick the split's face (the Invoke pattern) over its arrow, which has the same name.

## Review
- **Pass 1:** two Important findings, both fixed.
  - Each link command declares its own `[Transaction]`.
  - A failing menu item no longer drops the rest or leaves the face synchronised.
  - Also fixed: the link → URL mapping is pinned headless; the Process is disposed; the face check was shown failing with the flag flipped.
- **Pass 2:** clarity edits taken (C1–C3, D1, P2, P3). The MarkRenderer flattening and the `Wait-SmokeLog` swap were left, because each changes visible behaviour for little gain.
<!-- SECTION:FINAL_SUMMARY:END -->
