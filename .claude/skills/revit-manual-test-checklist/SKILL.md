---
name: revit-manual-test-checklist
description: Baseline Revit smoke checklist for RAD·kit, on every installed Revit year — startup, ribbon, module discovery, command run, unload/reload — and how to run it yourself (launch Revit, read logs, query the ribbon and loader in-process via rvt-mcp). Use whenever a change needs a Revit smoke, to record a structured pass/fail result, or to decide which checks truly need the user.
argument-hint: 'Optional year (2025 | 2026 | 2027) or focus, for example: ribbon only'
---

# Revit Manual Smoke Checklist

The smoke tier in `AGENTS.md` › *Build & Test Commands*. **You run it** (below), narrowed to what the
change touches plus the change's own checks. Every supported year ships, so a change that touches startup,
loading, ribbon or UI is smoked on **each** of them; say which years were run.

**Release candidates and smoke windows** use the full checklist, `docs/release/rc-checklist.md`: numbered
steps (RC-xx) with the exact expected text, the run matrix, and the per-task leg index. Record results in the
backlog doc *RC record* (doc-008). A task with a new manual leg adds its row there (decision-018).

**Assumption:** every path below takes `config.huml`'s default `modules-directory`, which holds `{year}`, so each
year scans `%APPDATA%\RadKit\Revit\{year}\Modules`. A literal year there makes one year scan another's folder;
check the `Loading modules from …` log line first.

## Running it yourself

Proven on 2026-12-08 on 2025.5, 2026.5 and 2027.3 (step 4a on 2027.3). Revit 2025, 2026 and 2027 are installed at
`C:\Program Files\Autodesk\Revit {year}\Revit.exe`.

**Scripted legs first:** `pwsh tools\smoke\Invoke-RadKitSmoke.ps1` runs the encoded legs (TASK-162's start-up
update legs; `-LegFile` for the others in `tools\smoke\legs\`, e.g. `task-110.ps1`: bundle, side by side, developer
reload) on every year and prints the PASS/FAIL table for the RC record. For a change, pass `-Leg` with the legs it
touches; run every leg file at release candidates and smoke windows. New repeatable legs belong there
(`tools\smoke\README.md`); the steps below are the manual recipe it automates, for legs not encoded yet.

1. **Build and deploy** with that year's Revit closed: `dotnet build RadKit.Revit.sln -c "Release R2x"`, then each changed sample under `src/modules/` (not in the solution).
   The sample modules (`src/modules/AlphaModule`, `BetaModule`) are not in the solution: build their csproj
   with the same configuration when the change touches them, or the smoke runs the stale deployed copy.
2. **Arrange the state** with PowerShell: fixtures from
   `src\RadKit.Revit.SDK.IntegrationTests\bin\<config>\net10.0-windows\Fixtures` into `{year}\Modules`, or
   staged under `{year}\Staging\{guid}` with an edited `module.huml` version. HappyFixture's
   `throw-on-startup` and `fail-fast-on-startup` marker files make a staged copy fail on cue.
3. **Launch** `Start-Process … -PassThru`, note the line count of each `Logs\radkit-{year}-*.log` first, then poll
   the new lines (a loop inside one PowerShell call) until `Core startup complete` appears; read the
   `[WRN]`/`[ERR]` lines and the `Staged update "{guid}" …` lines (each start-up update's outcome text).
   An unsigned build stops start-up at Revit's **"Security - Unsigned Add-In"** prompt. In the same loop,
   click **Load Once**, never *Always Load*, which is a lasting trust change: `Add-Type` a small user32
   helper that finds that window title in the Revit PID (`EnumWindows`), then the `Load Once` child
   (`EnumChildWindows`), and sends it `BM_CLICK` (`0x00F5`). Run the same loop beside the in-Revit suite.
4. **Look inside**: `revit_list_available_targets`, then `revit_switch_target pid:<n>` with `verify: false`
   (no document is needed for reads), then `revit_send_code_to_revit`. The ribbon is
   `Autodesk.Windows.ComponentManager.Ribbon` (find `AdWindows` among the loaded assemblies; tabs → panels →
   `Source.Items`). Core's state is reachable by reflection on the loaded `RadKit.Revit.Core` assembly
   (`GetProperty(..., NonPublic)`, not `dynamic`, which cannot bind Core's internal types).
   Read only: never post a write through it. To drive a RAD·kit dialog from such a script, open it as the product
   does, `w.Dispatcher.BeginInvoke(() => w.ShowDialog())`, never `w.Show()`: its OK sets `DialogResult`, which throws
   on a modeless window and ends Revit (TASK-375). **Never judge unload in a session where rvt-mcp has run a
   script:** from then on every module's unload times out, start-up-loaded ones included (TASK-154).
4a. **Run a command without rvt-mcp** (unload, reload and in-session update legs): launch Revit with a model
   on the command line (`Revit.exe "C:\Temp\…\sample.rvt"`, a scratch copy; at Home the ribbon is not in the
   UI Automation tree), find the tab as a UIA `Button` named after the tab, `Invoke` it, then `Invoke` the
   button. A split button or pulldown is two UIA buttons of the same name: the arrow (`Toggle`) and the face (`Invoke`).
   Its menu opens in a top-level `Popup` window, and only its first opening in a session shows invokable item buttons:
   `tools/smoke/legs/task-349.ps1` finds Core's items by automation id. The command's TaskDialog is a top-level window `RAD·kit - <title>`:
   its buttons are Win32 children (e.g. `&Close`) clicked with `BM_CLICK`, and its text is a UIA `Text` element.
   Modules › Update all opens a WPF window titled `Update Modules` instead: tick rows with UIA `TogglePattern` on the
   `CheckBox` named after the row, `Invoke` the `Update` and `Close` buttons, and read the result rows as `Text`. A module command's pick list (`IRadKitUiService`) is a child `Window` of Revit's main window: in a single-select list `Select()` the `ListItem` named after the row (`SelectionItemPattern`), then `Invoke` `OK`; a pulldown item runs by `Invoke` on its `Button`, inside the `ListItem` of the same name (selecting the `ListItem` does nothing), so pick the element by control type, not by name alone; a menu opened a second time has no buttons, so a second item in the same session runs through rvt-mcp with `PostCommand` of its ribbon id, for a command that changes nothing in the model only. A command waiting in Revit's pick (`PickObject`, `PickElementsByRectangle`) is cancelled by posting `WM_KEYDOWN`/`WM_KEYUP` `VK_ESCAPE` to the focus window of Revit's UI thread (`GetGUIThreadInfo`); UIA cannot read Revit's status bar, so the command's own log line is the evidence that it reached the pick. Every window Revit owns (the Output window, a toast, a dialog) is a child of Revit's main window in UIA, not of the desktop root. A command that throws leaves Revit's own `#32770` failure dialog up, which holds the next command and the exit: `BM_CLICK` its `Close` child. A WPF element with no UIA pattern (the Output toast) ignores posted mouse messages: raise its event in-process through rvt-mcp. Close each dialog before the next click: UIA reaches the ribbon under a modal dialog, so a
   second click re-enters the command. A developer-mode reload is triggered by rewriting the module DLL.
5. **Close** with `Process.CloseMainWindow()` and `WaitForExit`, which shuts Revit down cleanly. A crash leg
   (`fail-fast-on-startup`) ends the process by itself. Then check the files (`Staging`, journals,
   `*.backup-*`, quarantine, the installed `module.huml`). If Revit won't close, read the tail of the newest
   journal (`%LOCALAPPDATA%\Autodesk\Revit\Autodesk Revit {year}\Journals`) before suspecting RAD·kit: another
   add-in's "External Tool Failure" dialog can hold the close (Enscape's `OnShutdown` on 2025, TASK-165). A leg that
   changed the scratch model holds the close at Revit's `Save File` task dialog, which shows UIA no buttons: send it
   `TDM_CLICK_BUTTON` (`0x466`) with `IDNO` (7).
6. **Record** the result on the task and in TASK-146's smoke-window record, per year.

**Hand to the user only** what this can't reach: something only visible while it happens (a ribbon flicker
during start-up), a dialog you can't drive (a licence prompt), another
machine or user profile (a clean VM, a UNC share under a second account), or a judgement about look and
feel. Put it in `MANUAL-CHECKS.md` step by step, with paste-ready commands and a result line per year.

## When to use

- Startup, loader/manifest, ribbon, dialogs/panes, theming, hot-reload, updater or packaging changes.
- Before a release, on every year.

## Per-year facts

| | Revit 2025 / 2026 / 2027 |
|---|---|
| Build configuration | `Debug R25` / `R26` / `R27` (+ `Release`); plain `Debug` = 2026 |
| Add-in deploy (post-build) | `%APPDATA%\Autodesk\Revit\Addins\{year}\` |
| Modules folder | `%APPDATA%\RadKit\Revit\{year}\Modules` |

No Revit install is needed to build (the API comes from NuGet reference assemblies); one is needed to run.
Logs: `%APPDATA%\RadKit\Revit\Logs`.

## Steps (per year)

1. **Build and deploy**: close that year's Revit, then
   `dotnet build RadKit.Revit.sln -c "Debug R25"` (or `"Debug R26"` / `"Debug R27"`); confirm 0 warnings and that
   `RadKit.addin` plus Core binaries are in that year's Addins folder. A module from a family repo
   deploys to that year's Modules folder from its own `Debug R2x` build.
2. **Startup**: launch Revit, open any model. No add-in load error dialog, no unhandled-exception
   dialog; the RAD·kit Output/Log shows startup without errors.
3. **Ribbon**: the RAD·kit tab appears with the expected panels and buttons; icons render (no blanks)
   in both dark and light themes — toggle the Revit theme once.
4. **Modules**: the **Modules** button lists the expected modules as loaded; none in error unless the
   test expects it (e.g. a module built for the other year is rejected with "Incompatible module").
5. **Command**: run at least one module command from the ribbon; it completes, and its Output appears;
   an element link in the Output selects and zooms to the element.
5a. **Dialogs** (a change to `UI/` or `IRadKitUiService`): the RC checklist's RC-80 — the typed SelectFromList
   wrappers, the group drop-down with its `(All groups)` entry, and the dark TextBox/ComboBox templates in both themes.
6. **Unload/reload**: in Modules, **Reload** a module (or disable/enable it); its buttons return and its
   command still runs. With `developer-mode: true` in `config.huml`, rebuild the module while Revit runs and
   confirm the reload prompt and the hot-reload.
7. **Close Revit**: no error on exit.

## Record the outcome

- Environment: Revit year and update (e.g. 2026.5), build configuration, modules under test.
- Per step: pass / fail / not run (with reason). Unload/reload not exposed in this build is "not run",
  never "pass".
- Evidence for failures: Output/Log text, log file excerpt, screenshot.
- Next action for each failure, and which years still need a run.
