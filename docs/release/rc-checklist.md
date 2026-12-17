# RAD·kit release-candidate checklist (template)

The written, repeatable RC smoke for V1-30 (TASK-146). Two kinds of run use it:

- **Smoke windows** (decision-018). A code task is Done when it merges with its headless tests; its manual Revit
  legs run in the next window: **1** in P1, **2a** and **2b** in P2, **2c** in P3 (`docs/roadmap.md`). A window
  runs every leg listed in [the per-task index](#per-task-smoke-window-legs) since the previous window.
- **Release candidates.** Each `1.0.0-rc.N` runs every step below, on the [run matrix](#run-matrix), against the
  candidate's own bundle and packages. Promotion needs every step passing on every year, or a criterion's
  downgrade recorded as an owner decision in `docs/decisions/` (06 §8.4).

Results go in the backlog doc **RC record** (doc-008, `backlog doc view doc-008`), never in this file: one section per
smoke window and one per candidate, a row per step and a column per year, each cell `PASS`, `FAIL` or
`not run (reason)`. A failing leg becomes a draft, `Found while: smoke window N` (or `rc.N`), naming the task
and the step. A release threat (data loss, a start-up crash, a privacy leak, a Met criterion broken) goes to
the owner at once.

## Who runs a step

- **Claude** runs everything a script, the log, the files, UI Automation or rvt-mcp can reach
  (`revit-manual-test-checklist` › *Running it yourself*). Scripted legs come first:
  `pwsh tools/smoke/Invoke-RadKitSmoke.ps1` (`tools/smoke/README.md`).
- **Owner** steps need human eyes or hands: a clean VM, a second Windows profile, an account (nuget.org,
  GitHub settings), a judgement of look and feel, or an anonymous browser. They go to the owner's
  `MANUAL-CHECKS.md` step by step, with paste-ready commands and a result line per year.

Each step says who runs it, whether its code has landed, and which criteria and task ACs it exercises.
**Expect** quotes the log line (`%APPDATA%\RadKit\Revit\Logs\radkit-{year}-YYYYMMDD.log`) or the UI text exactly;
`{…}` marks a value. Text marked *(text set by TASK-x)* is not built yet. When that task lands, replace the mark
with the real text.

**Debug lines** appear only with `developer-mode: true` in `%APPDATA%\RadKit\Revit\config.huml`. A step that
relies on one says so, and gives a file check that works without it.

## Run matrix

decision-010 sets the floors, written out in [the floor decision record](../decisions/2026-12-09-minimum-point-release-per-year.md) (TASK-147); decision-020 sets what each candidate runs.

| Year | Floor | Each candidate runs | Notes |
|---|---|---|---|
| 2025 | 2025.5 | the latest 2025 point release | builds before .5 are unsupported |
| 2026 | 2026.5 | the latest 2026 point release | builds before .5 are unsupported |
| 2027 | 2027 (first release) | the latest 2027 point release | Core runs in the default context; native add-in isolation is post-1.0 (decision-022, TASK-218) |

Each candidate also runs **one year's floor**, rotating: rc.1 the 2025 floor, rc.2 the 2026 floor, rc.3 the
2027 floor, then round again. A run on a build that is both the latest and the floor counts for both. Every
year's floor runs at least once before 1.0.0, in this rotation or in a smoke window. A floor that never ran is
marked untested in the release notes (TASK-146 AC#8, moved from TASK-147).

Record each Revit build per run: `(Get-Item "C:\Program Files\Autodesk\Revit {year}\Revit.exe").VersionInfo.FileVersion`,
for example `26.5.…`. The point release is the second field.

## Preconditions

| # | Check | Expect |
|---|---|---|
| P-1 | `%APPDATA%\RadKit\Revit\config.huml` keeps `modules-directory` at its default, which holds `{year}` | the log shows `Loading modules from …\RadKit\Revit\{year}\Modules` with the running year |
| P-2 | No Revit is running when a step starts one (every year writes the same daily log) | `Get-Process Revit` returns nothing |
| P-3 | For RC runs: the candidate's `RADkit.bundle-{version}.zip`, its per-year module zips, and the SHA-256 of each are listed in the record | hashes match the GitHub prerelease assets |
| P-4 | Sources are ready: a path-source folder (P-5), a UNC share for RC-41, and the public test repository (decision-012) for the GitHub legs | each source answers Modules › Update all |
| P-5 | The path-source folder holds every year's module zips (CI's `module-packages` artifact, or `-t:RadKitPack`) plus `RADkit.bundle-{version}.zip` | `{id}-{version}-revit2025.zip`, `…-revit2026.zip`, `…-revit2027.zip` |
| P-6 | The dev deploy and the bundle are never active together: remove `Addins\{year}\RadKit.addin` while testing the bundle (`docs/installation.md`) | one RAD·kit tab |

## Steps

Run every step on 2025, 2026 and 2027 unless it says otherwise.

### Build, tiers and scripted legs

#### RC-01 · Standard verification on the candidate commit (V1-28)
*Runs:* Claude · *Code:* landed
1. Run `AGENTS.md` › *Standard verification* on the tagged commit. **Expect:** for each year, `0 Warning(s)`,
   `0 Error(s)`, the headless suite `failed: 0` with no skipped test, and `dotnet format` exit 0. The CI run of the
   tag shows every check green.

#### RC-02 · In-Revit tier counts and builds (V1-29)
*Runs:* Claude · *Code:* landed (runner year switch); TRX and build number from TASK-110 AC#12 · *Tasks:* TASK-110 AC#7, TASK-154 AC#3, TASK-181 AC#4
1. With the Load Once clicker running, run `pwsh tools/run-integration-tests.ps1 -Configuration "Debug R25"`,
   then `"Debug R26"` and `"Debug R27"`. **Expect:** for each year, `In-Revit report OK: {N} results, {N} distinct tests, every one
   of {N} expected tests reported.` (the counters alone can count a copied result, TASK-354), then `Test Run Successful.` with
   `Total tests: {N}` equal to `Passed: {N}`: no failed, skipped or ignored test. Record the count and the Revit build.

#### RC-03 · Scripted start-up update legs (V1-11, V1-06)
*Runs:* Claude · *Code:* landed (TASK-162, TASK-217, TASK-287) · *Tasks:* TASK-162 AC#4 and legs 1-6, TASK-287
1. Run `pwsh tools/smoke/Invoke-RadKitSmoke.ps1 -ReportPath $env:TEMP\rc-smoke.md`. **Expect:** every
   `162-*` row and the `year` row `PASS` on each year. Paste the table into the record.
2. Run it again with `-LegFile tools/smoke/legs/task-287.ps1`: a rollback held open keeps the module out, and the
   next start finishes it. **Expect:** the `287-1` row and the `year` row `PASS` on each year.
3. Run `pwsh tools/pack-bundle.ps1`, then the smoke with `-LegFile tools/smoke/legs/task-110.ps1` (TASK-234).
   **Expect:** `110-A`, `110-B`, `110-C` and the `year` row `PASS` on each year: the scripted parts of RC-10, RC-13
   and RC-50 on this machine.
4. Run it with `-LegFile tools/smoke/legs/task-312.ps1`: a module that has shown its window (BetaModule's, a plain
   `Window`) is updated in session by Add from zip file. **Expect:** the `312-1` row and the `year` row `PASS` on each year.
5. Run it with `-LegFile tools/smoke/legs/task-039.ps1`: About › Copy Diagnostics saves and copies the support report.
   **Expect:** the `039-1` row and the `year` row `PASS` on each year.
6. Run it with `-LegFile tools/smoke/legs/task-346.ps1`: Module Management's Update all says when nothing is offered,
   opens Update Modules with the offer ticked, and Reload all reloads every module with the window open.
   **Expect:** the `346-1` row and the `year` row `PASS` on each year.
7. Run it with `-LegFile tools/smoke/legs/task-349.ps1`: Core's panel is Output Log, Modules, Links and About; the
   Modules menu's Reload all asks first, Update all answers from the sources, and after either the Modules face still
   opens Module Management; Links lists its seven items, and RAD·kit Help Documentation opens `/help/` in the browser.
   **Expect:** the `349-1`, `349-2` and `year` rows `PASS` on each year. Close the browser tab it leaves.
8. Run it with `-LegFile tools/smoke/legs/task-360.ps1`: Links › Open Logs Folder opens the logs folder in the file manager
   (Explorer or its replacement), and the leg closes that window. **Expect:** the `360-1` and `year` rows `PASS` on each year.

#### RC-04 · Bug bar (V1-31)
*Runs:* Claude · *Code:* landed (TASK-149) · *Tasks:* TASK-149 AC#4
1. Run `backlog task list --type bug --exclude-status Done --plain`. **Expect:** no High-priority or data-loss bug
   (`pwsh tools/roadmap-status.ps1` › *Bug bar*).

### Install, replace, uninstall, side by side

#### RC-10 · First install from the bundle, and the unsigned prompt (V1-02, decision-003)
*Runs:* owner, on a clean VM · *Code:* landed · *Tasks:* TASK-110 AC#2, TASK-155 AC#3, TASK-195 AC#2 ·
*Pre-check:* RC-03 step 3's `110-A` loads the bundle on this machine first; the prompt and the clean VM stay the owner's
1. Extract `RADkit.bundle-{version}.zip` to `%APPDATA%\Autodesk\ApplicationPlugins\RADkit.bundle\`.
2. Start Revit. **Expect:** the dialog **Security - Unsigned Add-In** naming RAD·kit, with **Always Load**,
   **Load Once** and **Do Not Load**. Choose **Always Load**, as the user guide says (TASK-195).
3. **Expect:** the RAD·kit tab with the Core panel. The log shows
   `Core startup complete: {N} steps succeeded`. About (Core panel) shows the dialog **RAD·kit** with
   `Version {version}. {n} modules loaded, 0 failed.`
4. Restart Revit. **Expect:** no unsigned-add-in prompt this time.
5. Run Modules, Modules › Update all and About. **Expect:** each opens; no error dialog.

#### RC-11 · Replace with a newer bundle (V1-02)
*Runs:* owner, on the clean VM after RC-10 · *Code:* landed
1. With Revit closed, delete `RADkit.bundle` and extract the next version's zip (a build with a higher version).
2. Start Revit. **Expect:** About shows the new version. `%APPDATA%\Autodesk\Revit\Addins\{year}` holds no
   `RadKit*.addin`.

#### RC-12 · Uninstall (V1-02)
*Runs:* owner, on the clean VM · *Code:* landed
1. With Revit closed, delete `%APPDATA%\Autodesk\ApplicationPlugins\RADkit.bundle`.
2. Start Revit. **Expect:** no RAD·kit tab, no add-in load-error dialog, no `RadKit*.addin` under
   `%APPDATA%\Autodesk\Revit\Addins\{year}` or `%PROGRAMDATA%\Autodesk\Revit\Addins\{year}`.

#### RC-13 · Side by side (V1-03)
*Runs:* Claude · *Code:* landed (TASK-081, TASK-111) · *Tasks:* TASK-110 AC#3-4 · *Scripted:* two years at once,
the default config rewritten (RC-03 step 3, `110-B`); the three-year start and step 2 stay manual
1. Rename `config.huml` aside, so each year starts from the default config. Start 2025, 2026 and 2027 together.
   **Expect:** one `Loading modules from …\RadKit\Revit\{year}\Modules` line per year, each with its own year. Each year
   writes its own `radkit-{year}-YYYYMMDD.log`, whose first line names that Revit and its process (TASK-231, TASK-100). Year-scoped
   state lands under that year only: `{year}\Modules`, `{year}\Staging`, `{year}\disabled-modules.txt`, and the
   shadow copies under `%TEMP%\RadKit\ShadowCopy\{year}\{pid}` in the user's TEMP, not Revit's per-session
   `%TEMP%\{guid}\` (TASK-233); a later start of that year removes an ended session's folder.
2. Disable a module in 2026's Module Management. **Expect:** `Module disabled: {id}` in the log; its GUID is in
   `2026\disabled-modules.txt` only; 2025 and 2027 still list it Active after a restart.
3. Re-enable it and restore `config.huml`.

#### RC-14 · Revit 2027 runtime (N-58, N-63)
*Runs:* Claude on 2027 · *Code:* landed (TASK-154, TASK-155) · *Tasks:* TASK-154 AC#3, TASK-155 AC#3
1. Install the bundle (or use RC-10's VM). Start 2027. **Expect:** Bootstrap and Core load from
   `RADkit.bundle\Contents\2027\`; `Core startup complete: {N} steps succeeded`.
2. Core runs in the default load context, with no native add-in isolation in 1.0 (decision-022). Start 2027 with the
   machine's other add-ins installed. **Expect:** they and RAD·kit all start, and the RAD·kit log has no
   `FileLoadException` and no `[ERR]` line.
3. RC-02's `Debug R27` run is the 2027 in-Revit tier.

### Loader and fault isolation

#### RC-20 · Compatibility gate (V1-05)
*Runs:* Claude · *Code:* landed (TASK-127, TASK-168, TASK-125); the payload cross-check is TASK-166's · *Tasks:* TASK-125 AC#6, TASK-166
1. Install a module's 2026 build in `2025\Modules`. **Expect:** the module in Error in Module Management with
   `Incompatible module: Module assembly '{file}' is built against RevitAPI {version} (Revit 2026); running Revit is 2025. Install the module's Revit 2025 build.`
2. Install a module whose `min-core-version` is above the running Core. **Expect:**
   `Incompatible module: Module requires RAD·kit Core {version} or newer ('min-core-version'); …`, naming both versions.
3. Install a module built on a newer SDK minor (a copy of a module whose `RadKit.Revit.SDK` reference is one minor
   above Core's) in `Modules`. **Expect:** Error with `Incompatible module: Module assembly '{file}' is built against
   RadKit.Revit.SDK {x.y}; this RAD·kit has SDK {a.b}. Install a build of the module for RAD·kit {a.b}, or update RAD·kit.`
   Offer its zip through Module Management › Add › Add from zip file…. **Expect:** `{file}: Failed — …` with the same
   reason and `Nothing was installed.`
4. Offer a wrong-year update on a source and run Modules › Update all, or install it from file. **Expect:** refused
   before any unload, naming `RevitAPI {version} (Revit {year})` and the running year; the installed module stays
   Active and its folder unchanged. A payload whose `module.huml` version differs from the
   catalogue entry is rejected naming both versions *(text set by TASK-166)*.

#### RC-21 · Fault isolation at start-up (V1-06)
*Runs:* Claude · *Code:* landed (TASK-145, TASK-162, TASK-214, TASK-216) · *Tasks:* TASK-145 AC#5, TASK-214 AC#2, TASK-216 AC#2-3
1. Install `ThrowingFixtureModule` (its `OnLoad` throws) beside the usual modules; restart. **Expect:** it is in
   Error; every other module `Module loaded: {id} v{version}`; `Core startup complete: {N} steps succeeded`.
2. Break `config.huml`'s syntax; restart. **Expect:** `config.huml: {Problem}` warnings, defaults applied, every
   module loaded. Restore the file.
3. Stage a corrupt update: a `Staging\{guid}` folder whose `module.huml` does not parse. **Expect:**
   `Staged update {guid} quarantined to {dir}: {reason}`; the installed version stays and loads.
4. Install a probe module declaring 25 tabs, one panel each, and a probe whose panel name is blank. **Expect:**
   the blank probe in Error (`panel 1 in tab '{tab}': 'name' is required`). The tab probe builds until the limit, then logs one Error per refused panel,
   `Ribbon: skipped panel {panel} of module {id}: {reason}`. The reason is `tab '{tab}' would exceed Revit's limit of 20 custom
   tabs per session (other add-ins' tabs count against it)`, whether RAD·kit's plan or Revit refused the panel.
   The tab probe stays Active, and its Module Management row lists one line per refused panel,
   `Panel '{panel}' on tab '{tab}' was not added to the ribbon: {reason}.` *(TASK-214; Claude's UIA leg)*. Reload the
   tab probe: no new Error, no restart notice and no second line for a refused panel *(TASK-306)*.
   Every other module is Active. Remove the probes.
5. Optional: point `modules-directory` at an unreachable drive. **Expect:**
   `Core startup complete with problems: 1 step(s) failed, 6 skipped` (EnsureModulesDirectory fails; reconcile, load,
   resolve, commit and both developer-mode steps are skipped); the Core panel and About still work.
6. Fill Revit's 20 custom tabs before RAD·kit starts: a scratch add-in, loaded first (its `.addin` named to sort just
   before `RadKit.addin`), creates tabs until Revit refuses one. Restart. **Expect:** no RAD·kit tab; one Warning
   `Core: tab 'RAD·kit' would exceed Revit's limit of 20 custom tabs per session (other add-ins' tabs count against
   it), so Core's buttons are in panel RAD·kit on the Add-Ins tab instead`; Add-Ins › RAD·kit holds Output Log,
   Modules (its menu: Reload all, Update all…), Links and About. Each module whose tab was refused stays Active and
   its row names the limit. Remove the scratch add-in *(TASK-216; Claude's UIA leg)*.

#### RC-22 · Private dependencies and the platform rule (V1-18, decision-024)
*Runs:* Claude · *Code:* landed (TASK-126, TASK-181, TASK-220) · *Tasks:* TASK-181 AC#4, TASK-220
1. Deploy `PrivateDepFixtureModule` (`/p:RadKitDeployModule=true`). **Expect:** Active; it calls into its
   private dependency; the copy loads from its shadow copy, not from another add-in.
2. Deploy a module that ships a platform assembly newer than Revit's runtime. **Expect:** one Warning per newer copy,
   `Module ships {assembly} {version}, newer than Revit's .NET runtime ({runtime}): it loads its own copy, …`;
   the module is Active and a reload collects the old load context.

#### RC-23 · A module built on the 0.9.1 SDK loads (V1-27)
*Runs:* Claude · *Code:* lands with TASK-131 · *Tasks:* TASK-131 AC#5
1. Build AlphaModule against the nuget.org `RadKit.Revit.SDK` 0.9.1 package and install it. **Expect:**
   `Module loaded: {id} v{version}` and its buttons run, on 2025 and 2026. On 2027: Error naming the RevitAPI
   year, because 0.9.1 has no 2027 build.

### Updates

#### RC-30 · Start-up notice and the 6 h throttle (V1-07)
*Runs:* Claude · *Code:* landed (TASK-156) · *Tasks:* TASK-156 AC#5
1. Put an update on a path source, delete `%APPDATA%\RadKit\Revit\{year}\UpdateCache\last-check.stamp`, then start Revit.
   **Expect:** the Output block **Updates available** listing it; the log line
   `Update check: {n} update(s) available.` (any failed source is named after it); the stamp file written. With one source down, the line is a
   Warning naming the source.
2. Restart within 6 h. **Expect:** no source is called. With `developer-mode: true`, the Debug line
   `Update check skipped — last check is within the throttle interval`. Without it, the stamp's
   `LastWriteTime` is unchanged.

#### RC-31 · Update all (V1-08)
*Runs:* Claude (ribbon and dialogs through UI Automation) · *Code:* landed (TASK-159) · *Tasks:* TASK-159 AC#5
1. One path source offers updates for two Active modules, an Error module with no loaded code (its entry type is
   missing), an Error module that threw in `OnLoad`, a Disabled module, a module whose `min-core-version` needs a newer
   Core, and that Core's bundle. Delete the stamp and start Revit. **Expect:** the notice and the log line
   `Update check: 6 update(s) available. 1 module update(s) available after the RAD·kit Core restart.`
2. Hold a file open in one Active module's folder (read share, as an editor does) and run **Modules › Update all**.
   **Expect:** the Updates window lists the same rows as the notice, all ticked; in the *When* column the Disabled and
   the no-code Error rows say `installs without loading it`, the `OnLoad` Error row and Core
   `applies at the next Revit start`, and the Core-dependent row, greyed and not tickable,
   `after the Core restart (needs RAD·kit Core {x})`.
3. **Update** with every row ticked. **Expect:** one result row per item, and one Update Modules Output block with the same lines. The free Active module is updated; the held one logs
   `'{id}': its folder could not be moved aside, perhaps because a file in it is open (…). The update is staged and applies when Revit restarts.`
   and is loaded again at its old version; `'{id}' updated to {v}; it stays disabled until you enable it.`;
   `'{id}' updated to {v}; press Retry in Module Management, or restart Revit, to load it.`; `'{id}' (Error) still has code loaded from
   its last start, so the update is staged and applies when Revit restarts.`; no `.journal` left in `Staging`.
4. Run **Update all** again, then **About**. **Expect:** both say `RAD·kit Core {x} is staged; restart Revit to apply it.`;
   no Core row is offered; `last-check.stamp.recheck` exists in the year's `UpdateCache`. The two modules staged in
   step 3 (the held Active one, the `OnLoad` Error one) are not offered again: the notes say
   `'{id}' {v} is already staged; it applies at the next Revit start.` (TASK-243).
5. Restart within 6 h. **Expect:** `bootstrap.log`: `Core update applied`; both staged module updates applied; the check
   runs despite the stamp (`Update check: 1 update(s) available.`) and the marker is gone; Update all offers the
   Core-dependent module as an ordinary row; About shows the new Core with no staged line.

#### RC-32 · Update one, Core only, Error only (V1-09)
*Runs:* Claude (the Updates window through UI Automation; its check boxes are named after their rows) · *Code:* landed
(TASK-160) · *Tasks:* TASK-160 AC#2
1. One path source offers updates for two Active modules, an Error module with no loaded code, and a newer Core. Run
   **Modules › Update all**. **Expect:** the Updates window, Core first, every row ticked, and
   `Save your model first. Active modules are unloaded and reloaded during the update.`
2. Tick one Active module only and **Update**. **Expect:** one result row, `Updated` with `'{id}' updated to {v}.`; the
   other two modules and Core stay at their old versions; **Close** closes the window.
3. **Update all** again: the updated module is no longer offered. Tick Core only. **Expect:**
   `Nothing is unloaded now.`; after **Update**, one result row, `Staged for restart` with
   `RAD·kit Core {x} is installed at the next Revit start.`; `Staging\core` exists; no `Module loaded`, `Module unloaded`
   or `UpdateModule:` log line.
4. **Update all** again: the staged Core is not offered. Tick the Error module only. **Expect:**
   `Nothing is unloaded now.`; one result row, `Updated` with `'{id}' updated to {v}; press Retry in Module Management, or
   restart Revit, to load it.`; the other Active module still at its old version.
5. The Output window holds the same lines as the three result lists (`{name}: {result} — {detail}`); no ERR or FTL log line.

#### RC-33 · Rollback of an in-session update (V1-11)
*Runs:* Claude · *Code:* lands with TASK-163 · *Tasks:* TASK-163 AC#1
1. Offer an update whose `OnRevitStartup` throws; install it in session. **Expect:** the old version restored and
   reloaded, outcome RolledBack in the Output block; the log line
   `UpdateModule: updated '{id}' failed to load ({error}) — restoring the previous version` for an `OnLoad` throw
   *(the OnRevitStartup text set by TASK-163)*.

#### RC-34 · Core self-update on a bundle install (V1-10, V1-11)
*Runs:* owner, on the clean VM · *Code:* lands with TASK-164 · *Tasks:* TASK-164 AC#3, AC#6 (a)
1. Offer an older Core bundle on the path source. **Expect:** Update all offers no Core; staged by hand (copy an older
   Core's year payload to `Staging\core\`) and restarted, the Output shows once, in a **RAD·kit Core update** block:
   `Warning: A staged RAD·kit Core update was not installed: the staged Core {old} is not newer than the installed
   Core {installed}. Revit started with the existing Core.` The next start shows nothing.
2. Stage a Core that fails to start (one that cannot load will do). Restart twice. **Expect:** at the first,
   `bootstrap.log` in `%APPDATA%\RadKit\Revit\{year}\Staging\` records `The updated Core did not start; the previous
   Core is restored at the next start.`; at the second, the previous Core runs and the Output shows once
   `Warning: RAD·kit Core {new} did not start, so {previous} was restored.`, the log has `RAD·kit Core {new} did not
   install or start` (TASK-255), and Update all offers {new} once more with a note that it failed before. Stage it
   again and let it fail: after that, Update all shows no Core row and a note that {new} is not offered.
   Then delete `Staging\core.failed-versions` before RC-35, which needs that Core offered.
3. Kill Revit mid-apply of a Core update; restart. **Expect:** `Core update apply failed mid-way ({reason}) — restoring the previous version.`
   or a clean `Core update applied ({n} file(s)).` Never a half-applied Core.

#### RC-35 · rc.N → rc.N+1 self-update (V1-10)
*Runs:* Claude on the dev machine, owner on the VM · *Code:* landed (stage and apply); outcome texts from TASK-164 · *Tasks:* TASK-164 AC#6 (b)
1. On an rc.N bundle install, put rc.N+1's bundle on a path source. Run **Modules › Update all**. **Expect:** in the Output,
   `Downloading RAD·kit Core {version} from {source}…` then `RAD·kit Core {version} staged — it will be applied when Revit restarts.`
2. Restart. **Expect:** `bootstrap.log`: `Core update applied ({n} file(s)).` then `The updated Core started; the previous
   version's backup was removed.`; the Output shows once `RAD·kit Core {rc.N+1} was installed, replacing {rc.N}.`; About shows rc.N+1.
3. Repeat from the public test repository (decision-012), where the bundle is a normal release. **Expect:** as in
   steps 1-2.

### Sources and first install

#### RC-40 · A path source holding every year (V1-14)
*Runs:* Claude · *Code:* landed; notes from TASK-170 · *Tasks:* TASK-170 AC#2-3
1. Point a source at P-5's folder. Run Modules › Update all on each year. **Expect:** only the running year's module zip
   and the Core bundle are offered.
2. Add a `RADkit.bundle-{version}.huml` sidecar with `release-notes`. **Expect:** its first notes line in the
   start-up notice and the full notes on the Core row *(text set by TASK-170)*.
3. Put a misnamed `.zip` in the folder. **Expect:** one Information-level warning naming the file (TASK-169).

#### RC-41 · UNC sources, two profiles (V1-15, V1-13)
*Runs:* owner (second Windows profile) · *Code:* lands with TASK-157 · *Tasks:* TASK-157 AC#1
1. A UNC source readable by both profiles, a read-only share, and an unreachable share. **Expect:** each profile
   lists the share's updates; the read-only share installs.
2. With the unreachable share and a blocked GitHub host: **Expect:** Revit stays responsive; the check answers
   within 10 s, with one warning per failing source, and the progress window appears within 1 s
   *(text set by TASK-157)*.

#### RC-42 · GitHub source (V1-16)
*Runs:* Claude, against the public test repository · *Code:* partly landed; hardening from TASK-167 · *Tasks:* TASK-123 AC#2-7, TASK-158 AC#5, TASK-261 AC#4
1. A `github-repo` source on the public test repository, whose module release is published by the module template's
   `release.yml` (push a tag `{id}/v{version}`; TASK-261). **Expect:** the workflow publishes a release `{id} {version}`
   with a zip per year and the tag's message as notes; the start-up check lists the update; Update all installs
   it and stages the Core bundle.
2. Check twice within the hour. **Expect:** one releases request per check per source, then
   `Update source {name}: releases unchanged (304, served from cache)`. That is a Debug line, so it needs `developer-mode: true`;
   without it, read a proxy capture. Record `X-RateLimit-Remaining` before and after.
3. Exhaust the unauthenticated limit, or block the host with a 403. **Expect:** the cached catalogue, with one warning naming
   the source *(text set by TASK-167)*.
4. A repository with more than 30 releases. **Expect:** each module's newest asset is offered.
5. Behind the Windows system proxy. **Expect:** it works, or the admin guide states the limitation.
6. Install an update. **Expect:** the download through `browser_download_url` follows GitHub's redirect, and the
   Output block reports the module updated.

#### RC-43 · First install (V1-17)
*Runs:* Claude (folder, GitHub), owner (UNC under the second profile) · *Code:* lands with TASK-168 · *Tasks:* TASK-168 AC#5
1. From a folder, a UNC share and a GitHub asset (downloaded by a browser, so it carries the Mark of the Web), use
   **Module Management > Add > Add from zip file…**. **Expect:** `{id}: Staged for restart — {version} is installed when
   Revit {year} next starts.` in the Output and the dialog; after the restart the module is Active.
2. Try a zip whose GUID is installed under another id, one whose id is installed with another GUID, and one whose
   `Modules\{id}` folder exists. **Expect:** `Failed — '{id}' cannot be installed: …`, naming both modules (or the
   folder), and `Nothing was installed.`; nothing appears under `Staging\`.
3. Install a newer zip of an installed module. **Expect:** it is updated there and then, as Update all does, and
   `Modules\` has no second folder for it.
4. Install another year's build of a module. **Expect:** refused, naming its RevitAPI version and the running year.
5. After a check that offers a module update, open Module Management. **Expect:** that row says
   `Update available {version}` with **Update**, which opens Updates with only that module checked.

### Developer loop

#### RC-50 · Rebuild and reload with no unload timeout (V1-24)
*Runs:* Claude, in a Revit session where rvt-mcp has run **no** script · *Code:* landed · *Tasks:* TASK-110 AC#8 ·
*Scripted:* one module, two rounds (RC-03 step 3, `110-C`); "Reload all" for two modules stays manual
1. With `developer-mode: true`, rebuild a deployed module while Revit runs; accept the reload prompt. Repeat for
   two modules at once ("Reload all"). **Expect:** the module reloads, its buttons run, and the log has no
   `ALC for module {id} did not unload within timeout.`

#### RC-51 · Recovery from Error (dev loop)
*Runs:* Claude · *Code:* landed (TASK-105) · *Tasks:* TASK-105 AC#6
1. With `developer-mode: true`, break a deployed module's `module.huml` and press its row's **Reload** in Module
   Management. **Expect:** the row is in Error with the parse reason, and its button reads **Retry**.
2. Fix the manifest and rebuild (rewrite the DLL), and accept the Developer Reload prompt. **Expect:**
   `ReloadModule: {id} reloaded from Error`; the row is Active with **Reload**, with no restart; its buttons run; and
   switching the theme gives its pulldown and split items the other theme's icons.

#### RC-52 · Ribbon hot reload: add and remove a panel
*Runs:* Claude (`leg192`, UIA, developer mode) · *Code:* TASK-192 · *Tasks:* TASK-192 AC#4
1. Add a panel with one push button to Alpha's `module.huml`, rewrite its DLL and accept **Developer Reload**.
   **Expect:** the log reads `built new panel '<panel>' on tab '<tab>'`; the button is on the ribbon and runs; Alpha's
   other panels are untouched. No Output notice, as every change applied (TASK-106).
2. Remove the panel the same way. **Expect:** `hid panel '<panel>' on tab '<tab>': no longer declared`, its button
   is gone, the other panels stay.
3. On one year, after step 1, switch the Revit theme. **Expect:** the new button's icon switches with the rest.

### Author onramp

#### RC-60 · Template timed run (V1-21)
*Runs:* owner, on a clean VM · *Code:* lands with TASK-035 · *Tasks:* TASK-035 AC#2
1. Prepare the VM: Revit 2025, 2026 and 2027, the pinned .NET SDK, the bundle installed with the publisher prompt
   answered, a cold NuGet cache, no IDE. Time from `dotnet new radkit-family …` to the sample button working
   in Revit 2026, Revit launch excluded. **Expect:** 10 minutes or less; record the time. A dry run happens
   in window 2b.

#### RC-61 · Template suites and the in-Revit harness (V1-21, V1-29)
*Runs:* Claude · *Code:* lands with TASK-035, TASK-184 · *Tasks:* TASK-035 AC#3-4, TASK-184 AC#4
1. `pwsh tools/ci/Test-ModuleTemplate.ps1` (CI's `module-template` job runs it on every PR): it generates a family
   with a second sub-module, a standalone `--wpf` variant and a bad id, from the candidate's packages. **Expect:**
   every check PASS: locked restore, a warning-free Release build, the headless suite, the zips and the format
   check on every year.
2. In a generated repository, from the `.RevitTests` folder, `dotnet test -c "Release R2x"` on each year.
   **Expect:** all pass; the year's journal says Viewer mode on 2025 and 2026. On 2027 it says `[Jrn.ViewerMode] 0`: Revit 2027 has
   no Viewer mode (TASK-258), so that is expected, not a failure.

#### RC-62 · Module AGENTS.md agent run and a 2026 click (V1-22)
*Runs:* Claude (agent run), owner (the click) · *Code:* lands with TASK-183 · *Tasks:* TASK-183 AC#4
1. Copy the model ID and the prompt from `src/RadKit.Revit.Templates/agent-run.md`, not from memory, and follow its
   setup: a fresh instantiation, the agent started there with nothing else in its context, adding the
   "Selection Count" command. **Expect:** what its *Expect* lists; the headless suite passes for every year.
2. Deploy to 2026 and click the new button. **Expect:** it runs and writes its output. Record the model ID, the
   prompt and the result in the RC record.

#### RC-63 · Per-year module zips installed through a path source (V1-18)
*Runs:* Claude · *Code:* lands with TASK-182 · *Tasks:* TASK-182 AC#4, TASK-035 AC#6
1. Give a generated module a NuGet dependency its command uses, deploy it at 0.1.0 with a Release build, raise
   `version` and pack it with the one pack command (`dotnet build <module>.csproj -t:RadKitPack`,
   `docs/conventions/module-csproj.md`). **Expect:** `{id}-{version}-revit2025.zip`, `…-revit2026.zip` and
   `…-revit2027.zip`, each holding the dependency. Each installs through a path source on its year (Update
   Modules), and loads Active with its private dependency; its button still runs.

### Release and documents

#### RC-70 · Anonymous resolution (V1-34)
*Runs:* owner (anonymous browser) · *Code:* lands with TASK-128, TASK-148 · *Tasks:* TASK-148 AC#2, TASK-128 AC#7, TASK-151 AC#2, TASK-270
0. On rc.1, and again on 1.0.0, with `Version` and `docs/release/notes/{Version}.md` on master: run `release.yml`
   on master of the **public** repository with `publish` ticked (decision-021: the private one refuses to publish;
   TASK-128 AC#7; a dry run first is free). **Expect:** guard, checks, package,
   release and NuGet jobs green; tag `v{Version}`; a GitHub release with `RADkit.bundle-{Version}.zip` and the
   notes, a prerelease for rc.1 and not for 1.0.0; the packages on nuget.org. Record the run's URL.
1. On rc.1, and again on 1.0.0, in a private browser window, open each of these. **Expect:** each resolves anonymously.
   - the GitHub release and its assets;
   - the nuget.org package pages. **Expect also:** each of the three (`RadKit.Revit.SDK`, `RadKit.Revit.SDK.Testing`,
     `RadKit.Revit.Templates`) shows the reserved-prefix tick. Claude can read it as `verified` from
     `https://azuresearch-usnc.nuget.org/query?q=packageid:{id}&prerelease=true`;
   - each `PackageProjectUrl` and `RepositoryUrl` in the nupkgs;
   - the `PackageContents.xml` CompanyDetails URL;
   - the issue tracker or stated reporting route.
2. *Claude*, on 1.0.0 and every later stable release, never on a release candidate: once the tag exists, open the
   pull request that [Public API › At each stable release](../conventions/compatibility.md#public-api) describes.
   - In `RadKit.Revit.SDK` and `RadKit.Revit.SDK.Testing`, move `PublicAPI.Unshipped.txt`'s lines into
     `PublicAPI.Shipped.txt`; drop each `*REMOVED*` line and the Shipped line it names; leave Unshipped holding only
     `#nullable enable`.
   - In `Directory.Build.props`, set `RadKitApiBaselineVersion` to the released version, and `Version` to the next
     patch with a `-dev` tag (after 1.0.0: `1.0.1-dev`).

   **Expect:** CI green on the pull request, including the API version policy and `Test-CiGuards.ps1`. Merge it
   before any pull request that changes public API: until then the policy still compares with the previous release,
   so it can't tell that a new addition needs a new minor. If the step is skipped, the build fails as soon as
   `Version` moves past the release, with an error saying the step after that release was skipped.

#### RC-71 · Clean-VM read-through of the documents (V1-37, V1-39)
*Runs:* owner, on the clean VM · *Code:* lands with TASK-195, TASK-042 · *Tasks:* TASK-195 AC#6
1. Follow the user and admin guides as written, on 2025, 2026 and 2027. **Expect:** every path, command and
   claim matches 1.0, including the unsigned-prompt section (decision-003).

### UI and should-v1 legs (run those that have landed)

#### RC-80 · SelectFromList wrappers and dark templates
*Runs:* owner (look and feel), Claude (opens the dialogs) · *Code:* landed · *Tasks:* TASK-048 AC#4
The rows each wrapper builds are automated in the in-Revit tier (`SelectFromListWrapperIntegrationTests`, RC-02). The
window is not: a modal dialog can't be driven there (TASK-048's decision).
1. *Claude:* with the sample model open, call Core's `SelectViews`, `SelectSheets` and `SelectLevels` through an rvt-mcp
   script (Core's `RadKitUiService`, by reflection), and then a `SelectFromList` with groups `All` and `Doors` and
   `DefaultGroup = "Doors"`. *Owner:* look at each. **Expect:** sheets read `{number} — {name}`; levels show the
   elevation in the model's units; the grouped list opens on Doors; its drop-down reads `(All groups)`, `All`, `Doors`,
   and filters.
2. Toggle the Revit theme. **Expect:** TextBox and ComboBox templates are readable in dark and light.

#### RC-81 · Output window recovery
*Runs:* Claude, each year: `Invoke-RadKitSmoke.ps1 -LegFile tools\smoke\legs\task-133.ps1` (leg 133-1) · *Code:* TASK-133 · *Tasks:* TASK-133 AC#4-5
1. Open the Output window. **Expect:** its title bar has the pin, Maximise and Close, and no Minimise button.
2. Minimise it with Win+Down, switch applications and back, then press the ribbon's Output button. **Expect:** it comes back
   at its earlier size (maximised if it was) and active.
3. Minimise it again, then run a command that writes output. **Expect:** it comes back without taking focus from Revit.
4. Minimise it again, then run a failing command. **Expect:** it comes back on the Output tab, showing the traceback.

#### RC-82 · Landed should-v1 legs (V1-12, V1-19, V1-45, V1-46, V1-47)
*Runs:* as each says · *Tasks:* TASK-170, TASK-116 AC#3, TASK-171 AC#4, TASK-172 AC#4, TASK-175, TASK-295 AC#4, TASK-193 AC#1, TASK-199, TASK-274 AC#4, TASK-117 AC#1-2
1. Release notes (TASK-170): open the Updates window with a GitHub update and a path update with a sidecar. **Expect:**
   each row shows the installed and new versions, the source name and the notes, collapsed by default; a row
   with no notes says `no release notes` *(text set by TASK-170)*.
2. Download progress and cancel (TASK-116 AC#3, owner): download from a throttled source (a slow SMB share or a
   throttling proxy). **Expect:** a progress window; Revit repaints and stays responsive; Cancel leaves the
   installed version *(text set by TASK-116)*.
3. Remove a module (TASK-171 AC#4, Claude: `tools/smoke/legs/task-171.ps1`): remove an Active and an Error module
   (the Throwing fixture). **Expect:** each confirmation reads `Remove {name} {version} from Revit {year}?`; the Output
   says `{name} {version}: removed. Its settings stay in …, shared by every Revit year.`; both rows go, both folders
   leave `{year}\Modules` at once (into `Staging\removed\`), and after a restart neither loads and `removed\` is empty.
4. Same-year instances (TASK-172 AC#4, Claude): install the Happy fixture 1.0.0 and stage 1.1.0 carrying the fixture's
   `slow-startup` marker (a file holding the seconds to wait, e.g. `150`). Start Revit 2026 (A); once its log shows
   `slow-startup marker, waiting`, A is inside its start-up update window: start a second Revit 2026 (B).
   **Expect:** B logs `Another Revit 2026 is applying or confirming updates` and loads 1.1.0; A confirms the update;
   afterwards 1.1.0 is installed, with no quarantine, journal error or missing shadow file. Then stage a Core
   (copy the installed `RadKit.Revit.Core.dll` into `Staging\core\`) while one Revit 2026 runs and start another:
   **Expect:** `bootstrap.log` says the staged Core is left for a later start, and the second Revit's Output window
   says `A RAD·kit Core update is waiting: another Revit 2026 is running (pid …). Close every other Revit 2026, then
   restart Revit to install it.` *(TASK-241)*; a start with no other Revit 2026 applies it.
5. Machine policy (TASK-175). (a) *Claude:* as a standard user, write `%PROGRAMDATA%\RadKit\Revit\config.huml`
   with `updates: "allow"` and a source, then start Revit. **Expect:** the log warns that the file `belongs to
   {user}, so it is not used and updates are off`; the source is not listed; Update all
   says `Updates are turned off on this computer`. Delete `%PROGRAMDATA%\RadKit` afterwards. (b) *Owner (elevated):*
   deploy the file with the `installation.md` script, holding a path source and `updates: "notify"`, then start Revit.
   **Expect:** no warning; Update all lists the source's updates (the machine source beneath the user's own) in a
   dialog that installs nothing. Change it to `updates: "off"`, with `check-for-updates: true` in the user's file:
   **Expect:** no `Update check` line at start-up, and Update all says updates are turned off. Then remove
   `%PROGRAMDATA%\RadKit` and copy a file there with a plain elevated `Copy-Item` (no script) into a new folder:
   **Expect:** `icacls` shows the owner as Administrators, and the file is honoured (no warning).
   (c) Add from zip file… (TASK-295, decision-032). *Claude:* with (a)'s planted file, click Add › Add from zip file… in
   Module Management. **Expect:** a dialog saying the administrator has turned it off, naming the machine file; no
   file picker. *Owner (elevated):* deploy `updates: "notify"` without `install-from-file:`. **Expect:** the same
   dialog. Add `install-from-file: "allow"`. **Expect:** the file picker opens.
6. SelectFromList at scale (TASK-193 AC#1): run a sheet picker on a model with 2,000 sheets. **Expect:** the list
   opens in 1 s or less, and the filter settles within 300 ms of the last keystroke.
7. Pulldown face icons (TASK-199): toggle the Revit theme. **Expect:** each pulldown's face icon switches with
   the theme, as its items do.
8. Output written outside a command (TASK-274, Claude): run a command that writes, then write 30 lines outside a
   command from two channels in turn (an rvt-mcp script through Core's `CoreOutputChannel`); switch Output→Log→Output
   twice; run another command, then write once more outside a command. **Expect:** the command rows stay, with at most
   5 "outside a command" rows; Last command shows the command each time, never a line written outside it; the
   command run after the tab switches appears (capture continues).
9. A Core update removes what the new Core dropped (TASK-117, Claude): on a dev deploy, add a dummy
   `RadKit.Obsolete117.dll` named in `Addins\{year}\RadKit.deployed-files.txt` and an unlisted `Unlisted117.dll`; stage a
   newer Core (this candidate's `Contents/{year}`, version raised) and start Revit. **Expect:** `bootstrap.log` says
   `Removed 1 file(s) the new Core no longer installs: RadKit.Obsolete117.dll`; that file is gone and off the list, the
   unlisted one stays; the new Core starts and confirms (no `core.apply` left). Then rebuild the dev deploy: it takes the
   bundle's list back with no unexpected removal.
#### RC-83 · Shift-click
*Runs:* Claude, each year: `Invoke-RadKitSmoke.ps1 -LegFile tools\smoke\legs\task-351.ps1` (leg 351-1) · *Code:* TASK-351 · *Tasks:* TASK-351 AC#4
Each run of AlphaModule's Hello command shows its alert and logs `HelloCommand ran with modifier keys "…"`.
1. As the first click after Revit starts, Shift-click Hello Alpha, letting go of Shift at once. **Expect:** `"Shift"`.
2. Click it plainly, then with Shift, Ctrl, and Shift and Ctrl held. **Expect:** `"None"`, `"Shift"`, `"Control"`,
   `"Control, Shift"`. Then Shift-click it letting go at once. **Expect:** `"Shift"`.
3. Open More Tools2 and click Tool One, once with Shift, once with Ctrl. **Expect:** `"Shift"`, then `"Control"`.
4. Shift-click Split Demo's face. **Expect:** `"Shift"`.
5. *Owner, by hand (the leg can't drive it):* open Split Demo's drop-down and Shift-click its Hello. **Expect:** `"Shift"`
   (the log, or the Log tab).

## Per-task smoke-window legs

Every manual or smoke-window leg a task names (06 §3 and §4; decision-018). It runs in the first window after the
task merges, and again on each candidate through its step. The *Window* column is the earliest one.

| Task | Leg | Step | Window |
|---|---|---|---|
| TASK-035 | AC#2 timed template run; AC#4 in-Revit suite; AC#6 per-year zips | RC-60, RC-61, RC-63 | 2b |
| TASK-048 | AC#4 typed wrappers, group drop-down, dark templates | RC-80 | post-v1 task: as steps on each candidate |
| TASK-105 | AC#6 recovery from Error | RC-51 | 2a |
| TASK-110 | AC#2 bundle on 2025; AC#3-4 year-scoped state and side by side; AC#7 in-Revit counts; AC#8 reload | RC-10, RC-13, RC-02, RC-50 | 1 |
| TASK-114 | AC#1 a signed bundle loads with no publisher prompt | RC-10 (step 2 then expects no prompt) | post-v1 (decision-003) |
| TASK-116 | AC#3 throttled download | RC-82 | 2a |
| TASK-123 | AC#2-7 GitHub source | RC-42 | 2a (public test repository) |
| TASK-125 | AC#6 compatibility gate | RC-20 | 2a |
| TASK-128 | AC#7 recorded dispatch runs | RC-70 | rc.1 |
| TASK-131 | AC#5 a 0.9.1-built AlphaModule | RC-23 | rc.1 |
| TASK-133 | AC#5 Output window recovery | RC-81 | 2a |
| TASK-145 | AC#5 21st tab and blank panel | RC-21 | 1 |
| TASK-146 | AC#8 floors (from TASK-147) | [Run matrix](#run-matrix) | every candidate |
| TASK-148 | AC#2 anonymous resolution | RC-70 | rc.1 |
| TASK-150 | `RevitHost.WhenReady` deferred start-up; a second module declaring a claimed panel is skipped with one Warning | RC-21 (step 1's modules) | 1 |
| TASK-153 | AC#2 window 2c runs on the stable Huml.Net | every step of window 2c | 2c |
| TASK-154 | AC#3 2027 in-Revit tier and smokes | RC-02, RC-14 | 1 |
| TASK-155 | AC#3 the R2027 bundle component | RC-10, RC-14 | 1 |
| TASK-156 | AC#5 start-up notice and throttle | RC-30 | 1 |
| TASK-157 | AC#1 unreachable sources | RC-41 | 2a |
| TASK-158 | AC#5 GitHub 304 with no hang (developer mode) | RC-42 | 1 |
| TASK-159 | AC#5 update all | RC-31 | 2a |
| TASK-160 | AC#2 update one, Core only, Error only | RC-32 | 2a |
| TASK-161 | reload with a button diff; disable and enable; developer-mode reload; in-session Update all | RC-50, RC-13 | 1 |
| TASK-162 | AC#4 and legs 1-6, start-up rollback | RC-03 | 1 |
| TASK-163 | AC#1 in-session rollback | RC-33 | 2a |
| TASK-164 | AC#3 throwing Core restored; AC#6 (a) and (b) | RC-34, RC-35 | 2a |
| TASK-165 | Bootstrap hand-off from Addins, from the bundle, and applying a staged Core | RC-10, RC-35 | 1 |
| TASK-168 | AC#5 first install from a folder, UNC and GitHub | RC-43 | 2a |
| TASK-170 | release notes on every row; the sidecar | RC-40, RC-82 | 2c |
| TASK-171 | AC#4 remove a module | RC-82 | 2a |
| TASK-172 | AC#4 same-year instances | RC-82 | 2a |
| TASK-175 | AC#2-3 machine policy: a planted file refused (Claude); notify and off from a deployed file (owner) | RC-82 | 2a |
| TASK-295 | AC#4 Add from zip file… under the machine policy: blocked by a planted file (Claude); notify blocks, `install-from-file: "allow"` permits (owner) | RC-82 | 2a |
| TASK-181 / TASK-126 | AC#4 private dependency loads Active | RC-22 | 1 |
| TASK-182 | AC#4 zips through a path source | RC-63 | 2b |
| TASK-183 | AC#4 agent run and the 2026 click | RC-62 | rc.1 (dry run in 2b) |
| TASK-261 | AC#4 release.yml's first real publish | RC-42 | 2a (public test repository) |
| TASK-274 | AC#4 output outside a command keeps commands; Last command unmoved; tab switches | RC-82 | 2a |
| TASK-287 | a rollback still open keeps the module out, leg 287-1 | RC-03 | 1 |
| TASK-312 | a module that showed its window updates in session, leg 312-1 | RC-03 | 1 |
| TASK-325 | the same with module event handlers run in that window (Refresh clicked), leg 312-1 | RC-03 | 1 |
| TASK-327 | the same with rows bound to a module view model that implements `INotifyPropertyChanged`, leg 312-1 | RC-03 | 1 |
| TASK-039 | About shows the versions; Copy Diagnostics saves and copies the report, leg 039-1 | RC-03 | 1 |
| TASK-346 | AC#4 Module Management's Update all and Reload all, leg 346-1 | RC-03 | 1 |
| TASK-349 | Core's panel, the Modules face after Reload all and Update all, the Links menu, legs 349-1 and 349-2 | RC-03 | 1 |
| TASK-360 | Links › Open Logs Folder opens the logs folder, leg 360-1 | RC-03 | 1 |
| TASK-105 | AC#6 Error, fix and rebuild, prompt, Active; the theme switch after it | RC-51 | 1 |
| TASK-214 | AC#2 a refused panel's note on the Active row | RC-21 | 1 |
| TASK-216 | AC#2-3 Core's panel on Add-Ins when the 20 tabs are taken | RC-21 step 6 | 1 |
| TASK-117 | AC#1-2 a Core update deletes only owned files the new Core dropped | RC-82 | 2a |
| TASK-184 | AC#4 template in-Revit project | RC-61 | 2b |
| TASK-192 | AC#4 add-panel and remove-panel reloads | RC-52 | 2a |
| TASK-193 | AC#1 measurement at 2,000 sheets | RC-82 | 2a |
| TASK-195 | AC#6 clean-VM read-through | RC-71 | 2c |
| TASK-199 | the reproduction in Revit | RC-82 | 2a |
| TASK-203 | AC#5 settings dialog | (add a step when it lands) | post-v1 |
| TASK-220 | a newer platform copy loads privately with one Warning | RC-22 | 1 |
| TASK-008 | AC#5 command palette | (add a step when it lands) | post-v1 |
| TASK-351 | AC#4 Shift-click, Ctrl-click and a pulldown item | RC-83 | rc.1 |

A new task with a manual leg adds its row here, and a step if none covers it, in the same PR (decision-018).
