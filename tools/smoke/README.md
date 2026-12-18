# Scripted Revit smoke (TASK-217)

`Invoke-RadKitSmoke.ps1` runs smoke legs against a real Revit, one year at a time. For each year it builds and deploys
that year's configuration, then runs each leg in four steps:

1. **Arrange.** Install or stage the integration-test fixtures in the real per-year `Modules` and `Staging` folders,
   with an edited version, marker files and an optional ribbon.
2. **Run.** Start Revit on a scratch copy of the fixture model. The runner clicks **Load Once** on the
   unsigned-add-in prompt. It never clicks *Always Load*, which would be a lasting trust change.
3. **Read.** Read the session's own RAD·kit log lines, the files the leg names and the ribbon.
4. **Close and clean.** Close Revit with `CloseMainWindow`, then remove everything the leg made.

It prints a Markdown table, PASS or FAIL per leg and year, ready to paste into the RC record as step RC-03 of `docs/release/rc-checklist.md` (TASK-146). Each failed
check follows the table, with what was seen.

```powershell
pwsh tools\smoke\Invoke-RadKitSmoke.ps1                               # every leg, 2025, 2026 and 2027
pwsh tools\smoke\Invoke-RadKitSmoke.ps1 -Year 2026 -Leg 162-4 -SkipBuild
pwsh tools\smoke\Invoke-RadKitSmoke.ps1 -ReportPath $env:TEMP\smoke.md   # also write the table to a file
```

Close every Revit first, of any year: the build deploys into `Addins\{year}`, a leg starts its own Revit, and every
year writes the same daily RAD·kit log, so another Revit's lines would mix into a leg's. A run refuses to start beside one.
PowerShell 7 is required (the files are UTF-8 and the tab name is `RAD·kit`).
A year without a Revit install is reported as `not run`. The exit code is 1 when any check fails.

## Legs

The default leg file is `legs\task-162.ps1`: TASK-162's start-up update legs 1–5. Leg 6, *Core startup complete* with
every step succeeded, is checked on every start. `legs\task-207.ps1` (run it with `-LegFile`) holds leg 207-1, and
`legs\task-110.ps1` TASK-110's legs (run `pwsh tools\pack-bundle.ps1` first for 110-A). `legs\task-312.ps1` builds
BetaModule and drives Revit's UI to update it in session after its window was shown. `legs\task-039.ps1` clicks
About › Copy Diagnostics and reads the report it saves and copies. `legs\task-133.ps1` (RC-81) builds AlphaModule and
minimises the Output window three times, bringing it back by the ribbon, by output and by a failing command.
`legs\task-351.ps1` (RC-83) builds AlphaModule and clicks its Hello button with real mouse and keyboard input, holding
Shift or Ctrl: Revit must stay in the foreground, so leave the machine alone while it runs. `legs\task-346.ps1` holds
your `config.huml` for a leg-only update source, then drives Module Management's Update all (nothing offered; then
Beta one patch up, ticked, cancelled) and Reload all (confirmed; every module reloaded, the rows back).
`legs\task-349.ps1` holds it the same way and drives Core's panel. A split button's or pulldown's menu can be
driven only at its first opening in a session, so each of its two legs opens each menu once.
Every start opens a model, so Revit must be signed in to an Autodesk account; signed out, every leg times out.

| Leg | Arrange | Checks |
|---|---|---|
| 162-1 | Happy 1.0.0 installed, 1.0.1 staged with `throw-on-startup` | rolled back, 1.0.0 installed, quarantined, nothing left |
| 162-2 | Happy 1.0.3 installed, the Throwing fixture staged as Happy 1.0.4 | rolled back before the ribbon, which is built once; 1.0.3 loads |
| 162-3 | Happy 1.0.0 installed, 1.0.3 staged | applied, 1.0.3 installed, nothing quarantined or left |
| 162-4 | Happy 1.0.3 installed, 1.0.4 staged with `fail-fast-on-startup` | start 1 dies, keeping its journal and backup; start 2 restores 1.0.3 |
| 162-5 | Happy 1.0.3 with a panel installed, 1.0.4 without it staged, with `throw-on-startup` | start 1 builds the panel and asks for no restart (TASK-310); start 2 shows it too |
| 207-1 | the Throwing fixture installed (OnLoad throws) | its failure logged once; its ALC released or, pinned, kept tracked; notes the start-up time the release took |
| 110-A | the built bundle copied to `ApplicationPlugins`, the dev `RadKit.addin` held aside | Core runs from `RADkit.bundle\Contents\{year}`; the year's Modules scanned; the Core panel; add-in back, bundle gone |
| 110-B | `config.huml` held aside; another installed year started beside it | the config rewritten with `{year}`; each year scans its own Modules into its own log; the user's config as before |
| 110-C | `config.huml` held and rewritten with `developer-mode: true`; Happy installed | two DLL rewrites each prompt and reload (three `Module loaded`), no unload timeout; the user's config as before |
| 304-1 | `config.huml` held and rewritten with `developer-mode: true`; Happy installed with a `module.huml` no GUID can be read from | at start-up its `module.huml` fails to parse; fixed and its DLL rewritten, the developer reload prompt appears, is accepted, and the module loads; `config.huml` back byte for byte |
| 304-2 | Happy installed with a ribbon panel and a `module.huml` no GUID can be read from | at start-up no panel; fixed, its Module Management row says to fix it and press Retry, Retry loads it, the row names it, and its panel is on the ribbon |
| 312-1 | BetaModule built and installed, a copy one patch version up zipped | after its window is shown, its Refresh button clicked (a module Click handler, TASK-325, updating two rows bound to a module view model, TASK-327) and the window closed, Add from zip file updates it in session: no unload timeout, the new version installed, Beta's folder restored |
| 039-1 | nothing; the year's installed modules | About names the Revit and .NET versions; Copy Diagnostics says the report is on the clipboard and saved; the saved file has every section and names this Revit's log file; the clipboard holds the same text |
| 133-1 | AlphaModule built and installed | the Output window's title bar has no Minimise; minimised (as Win+Down does): the ribbon button restores and activates it, Create Demo's output restores it without taking Revit's focus, ThrowTest restores it from the Log tab onto the Output tab; the save prompt is answered "don't save" |
| 343-1 | AlphaModule built and installed | the Output window's Roll up toggle (UI Automation) leaves only its title bar and Roll down brings back its height; rolled up: the ribbon button rolls it down and activates it, Create Demo's output rolls it down without taking Revit's focus, ThrowTest rolls it down; the save prompt is answered "don't save" |
| 346-1 | BetaModule built and installed; `config.huml` held and rewritten with one empty `path` source | Update all with nothing offered says all are up to date and opens no Updates window; with Beta one patch up on the source, the Updates window ticks it, and cancelling installs and stages nothing; Reload all asks to save, unloads Alpha and Beta and loads the folder again, and the window lists them again; while each dialog is up the top bar is greyed out, and enabled once it closes (TASK-368); `config.huml` back byte for byte |
| 349-1 | `config.huml` held and rewritten with one empty `path` source | Core's panel is Output Log, Modules, Links, About in order; Modules' menu is Modules, Reload all, Update all…; Reload all asks first, and cancelling reloads nothing; then the Modules face still opens Module Management; no `Core ribbon:` warning |
| 349-2 | as 349-1 | Update all from the menu says everything is up to date; then the Modules face still opens Module Management; Links lists RAD·kit Repo, the Help and Developer documentation, Report Bugs, the two folders and About HUML; RAD·kit Help Documentation runs and logs that it opened `/help/`, with no failure dialog (a browser tab is left open) |
| 360-1 | as 349-1 | Links › Open Logs Folder logs that it opened the logs folder, and a new window titled Logs appears (Explorer, or the machine's replacement file manager); the leg closes that window |
| 351-1 | AlphaModule built and installed | Hello Alpha clicked with real input: first with Shift let go at once, then plainly, with Shift, Ctrl, Shift+Ctrl, and a Shift let go at once; Tool One in More Tools2 with Shift and with Ctrl; Split Demo's face with Shift (the split drop-down's item is RC-83's by-hand step). Each run logs the keys it saw (`"Shift"`, `"None"`, `"Control"`, `"Control, Shift"`, …); Revit must stay in front (a click is skipped, failing, if not) |

To add a leg, add an entry `@{ Id; Title; Run = { param($Paths, $Configuration, $Result) ... } }` to a leg file. It
uses the module's arrange helpers (`Install-SmokeFixture`, `Publish-SmokeStagedUpdate`) and session helpers
(`Invoke-SmokeSession`, `Start-SmokeRevit`). It records its checks with `Add-SmokeCheck` and `Test-SmokeLog`, and
gets, from `Invoke-SmokeSession -Result`, two checks on each start: Revit got ready and closed by `CloseMainWindow` (a
timeout or a kill fails the leg), and *Core startup complete* with every step succeeded. Pass a different leg file with `-LegFile`.
Legs run under `Set-StrictMode -Version Latest`: wrap a result in `@()` before reading `.Count` (an empty one is `$null`),
and give every hashtable each key the leg reads.

## What a leg can read

- **Log:** `Invoke-SmokeSession` returns `.Log`, the lines this session added to its year's `%APPDATA%\RadKit\Revit\Logs\radkit-{year}-*.log`.
  The log is shared across years and sessions, so never search the whole file.
- **Files:** `Get-InstalledSmokeVersion` and `Get-SmokeInstalledDirectory`; `Get-SmokeUpdateFiles` (the staged copy, journal,
  backups, temp and incoming copies, by kind) and `Get-SmokeUpdateLeftovers` (the same as one list, checked by
  `Test-SmokeNoLeftovers`); `Get-SmokeQuarantine` (entries made since a time, by the timestamp Core puts in their name);
  `Get-SmokeLoadMarkers` (a fixture's crash-on-load markers under `%LOCALAPPDATA%\RadKit\Revit\{year}\Loading`).
- **Order:** `Get-SmokeLogIndex` gives a line's index in `.Log`, to check that one event came before another.
- **Ribbon:** `Invoke-SmokeSession -ReadTab 'RAD·kit'` returns `.Panels`. This read goes through UI Automation and
  writes nothing:
  - It invokes the tab's `Button` to select the tab.
  - Each panel is then the element whose AutomationId is `CustomCtrl_%{tab}%{panel}`, and each item is
    `CustomCtrl_%CustomCtrl_%{tab}%{panel}%{item}`.
  - The ribbon is in the UIA tree only with a model open, which every session ensures.

  In an interactive Claude session, rvt-mcp gives the same read in-process (`revit-manual-test-checklist` › *Running it
  yourself*, step 4): `Autodesk.Windows.ComponentManager.Ribbon`, tabs → panels → `Source.Items`, read only.

## Ribbon images in each theme (TASK-356)

`Save-RibbonImage.ps1` saves a ribbon tab as a PNG on one year, in the light and the dark theme, for a visual check of
icons. TASK-345, TASK-347 and TASK-349 use it for their checks. It runs the deployed build, so build the year first,
along with any sample module the check needs:

```powershell
dotnet build RadKit.Revit.sln -c "Release R26"
pwsh tools\smoke\Save-RibbonImage.ps1 -Year 2026 -Tab 'RAD·kit Test' -OutDirectory $env:TEMP\ribbon   # ribbon-2026-light.png, ribbon-2026-dark.png
```

- **Theme.** The theme lives in `%APPDATA%\Autodesk\Revit\Autodesk Revit {year}\Revit.ini`, under `[AppFrame]`:
  - `Theme=1` is light and `Theme=0` is dark.
  - 2026 and later also have `FollowSystemColorTheme`, which is set to 0 so Windows' theme doesn't win.
- **Encoding.** The file is UTF-16 LE with a BOM, so `Set-SmokeRevitTheme` writes it in its own encoding. `Set-Content`
  would change the encoding.
- **Restoring the file.**
  - The user's file is held aside with `Save-SmokeHeld`. `Restore-SmokeHeld` puts it back byte for byte after Revit
    has exited, whether the run passed or failed: Revit rewrites the file on exit.
  - If a run is killed, the next smoke run restores the file.
- **Capture.** No real input is used: the tab is selected through UI Automation, and the window is captured with
  `PrintWindow` (`PW_RENDERFULLCONTENT`). The image keeps the top `-Height` pixels (230 by default, the ribbon at 100%
  scaling).
- **An open menu** (a pulldown's or split button's) is not in that image. Its items sit in the main window's UIA tree but
  are drawn in a `Popup` window of their own: open the menu (`Toggle`), find an item's `Button`, walk up
  `TreeWalker.RawViewWalker` to the first ancestor with a `NativeWindowHandle`, and `PrintWindow` that (TASK-350.09).
- **A module's WPF window** (a Settings window, its colour picker) is not a top-level UIA child of the Revit process:
  find it as a `Descendants` element of `ControlType.Window` and its title. UIA `Invoke` ignores modality, so close a
  child dialog before invoking its parent's buttons, or the parent acts under it (TASK-350.10).
- **While Revit is busy** (a command's long loop on the UI thread), a UIA `FindAll` can throw "Unrecognized error":
  treat it as "not there yet" and poll again, or the leg ends with a modal dialog left open and Revit will not close
  (TASK-403).
- **Result.** Each theme's line reads OK when all three hold, and the exit code is 1 otherwise:
  - the image was saved;
  - the tab has panels;
  - the image shows the theme asked for, judged by its mean brightness (`Get-SmokeImageTheme`).

  The session's RAD·kit warnings and errors follow the line, each with its time and message.
- **In a leg.** Call `Save-SmokeRibbonImage -Paths -Tab -Theme -Path`, which returns the same result.

## Driving Revit unattended (TASK-110)

- **TaskDialogs:**
  - Revit prefixes each caption with the add-in name (`RAD·kit - RAD·kit — Developer Reload`), so match a substring.
  - Command links are not UIA buttons. Post `TDM_CLICK_BUTTON` (`0x0466`) to the `#32770` window, with the
    `TaskDialogResult` ID as wParam (`CommandLink1` = 1001).
- **ExternalEvents** (developer reload, icon refresh) run only after window input. While waiting, post
  `WM_MOUSEMOVE` to the main window; otherwise the prompt first appears at close and blocks it.
- **Temp:** each Revit session runs with its own `%TEMP%\{guid}\`, which Revit leaves behind; RAD·kit's shadow
  copies go under the user's TEMP instead, `%TEMP%\RadKit\ShadowCopy\{year}\{pid}` (TASK-233). The process's module
  list says which copy a session loaded.
- **Module Management rows** are siblings in one container: pair a row's text and buttons by screen position.

## Safety

The legs touch only the fixtures' own GUIDs, the `a026…` series:

- A run refuses to start if one of them is already installed, staged or marked as loading.
- After each leg, pass or fail, `Clear-SmokeState` removes the fixtures, staged copies, journals, backups, the fixtures'
  load markers (a leg that ends Revit inside a fixture leaves one, TASK-330), the quarantine entries made during the
  leg, and the scratch models.
- A cleanup check then confirms that nothing is left. If something is, the year stops, so no later leg runs over it.
- After each year, a `year` row compares the names in `Modules`, `Staging` and `quarantine` with the list taken before
  the year; folders the run created and left empty are removed first. A FAIL there can also be Core itself: any
  Revit start applies your own pending `Staging\{guid}` update and sweeps old `.tmp-*` / `.radkit-incoming-*` /
  `.radkit-consumed-*` leftovers. Read the entry the row names.
- Your own modules stay installed and load as usual during the run.
- TASK-110's legs change your own files: the `RadKit.addin` of the year and `config.huml`. Each moves the file into
  `%TEMP%\radkit-smoke-held\` with a note of its path (`Save-SmokeHeld`) and puts it back when the leg ends
  (`Restore-SmokeHeld`). `Save-RibbonImage.ps1` does the same with the year's `Revit.ini`. Every run first restores anything a killed run left held, and says so. 110-A refuses
  when you already have a `RADkit.bundle` in `ApplicationPlugins`: it never moves your install.
- Outside the harness's reach: Revit's recent-files list gains the `%TEMP%\radkit-smoke-*.rvt` paths, and each
  leg-4 crash adds a Windows Error Reporting entry.
