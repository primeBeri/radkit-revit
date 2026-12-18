# Core configuration — `config.huml`

**Path:** `%APPDATA%\RadKit\Revit\config.huml`
**POCO:** [`src/RadKit.Revit.Core/Config/CoreConfig.cs`](https://github.com/primeBeri/radkit-revit/blob/master/src/RadKit.Revit.Core/Config/CoreConfig.cs)
**Loader:** [`src/RadKit.Revit.Core/Config/ConfigLoader.cs`](https://github.com/primeBeri/radkit-revit/blob/master/src/RadKit.Revit.Core/Config/ConfigLoader.cs)

The file is auto-generated with defaults on first run. Keys are kebab-case (HUML convention —
see [`.claude/rules/huml.md`](https://github.com/primeBeri/radkit-revit/blob/master/.claude/rules/huml.md) for HUML syntax).

## Schema

| Key | Type | Default | Purpose |
|-----|------|---------|---------|
| `modules-directory` | string (path) | `%APPDATA%\RadKit\Revit\{year}\Modules` | Directory scanned for modules at startup. Environment variables and the `{year}` token are expanded after parse, then the path is made canonical: a full path with backslashes, no `.`, `..` or doubled separator, no trailing separator (TASK-235). Created automatically if missing. |
| `check-for-updates` | bool | `true` | Checks the configured `sources` for module/core updates at startup (async, fail-silent, never blocks Revit). Governs only the automatic check. A user may turn it off; only the [machine config](#machine-config)'s `updates:` can turn it off for everyone. |
| `sources` | list | `[]` | Update sources (RV1-F). Each entry: `type: "github-repo"` with `repo: "owner/name"`, or `type: "path"` with `location:` (a fully qualified local or UNC dir; env vars expanded, **no** `{year}` token — the per-year filter is the asset name). Optional `name:` label. Invalid entries are skipped with a warning. **Every source listed is trusted** to install modules and replace Core ([trust model](../trust-model.md)). Design: [docs/decisions/2026-07-05-update-sources-model.md](https://github.com/primeBeri/radkit-revit/blob/master/docs/decisions/2026-07-05-update-sources-model.md). |
| `developer-mode` | bool | `false` | Enables the dev-mode file watcher (DLL hot-reload prompts, silent icon refresh). A rebuilt module in Error prompts too, and accepting retries it (TASK-105). Zero overhead when off. |
| `log-buffer-size` | int | `10000` | Maximum log entries buffered in memory for the Output window's Log pane. |
| `log-to-file` | bool | `true` | Writes structured Serilog output to a rolling file sink. |
| `log-directory` | string (path) | `%APPDATA%\RadKit\Revit\Logs` | Directory for log files. Environment variables and the `{year}` token are expanded after parse. |
| `output-history-size` | int | `20` | Number of command blocks kept in the Output window's history ring. Values outside **[1, 1000]** are clamped by `OutputHistory` (not a validation error). Output written outside a command (from an event handler or `OnRevitStartup`) is kept apart, in up to 5 more blocks, so it never pushes out a command. |
| `always-open-output` | bool | `false` | Opens the Output window for every command that writes output, whatever its module's `output:` key says. Off, a command whose module (or button) asks for `toast` shows a small notice on Revit's frame instead, which opens the window at that output when clicked. A command that throws, or ends failed having written output, opens the window either way. |

## The `{year}` token & side-by-side Revit versions (MV-03, TASK-081)

The path fields support a **`{year}`** token that resolves to the **running Revit's version year**
(from `Application.VersionNumber`) at load time — so this one shared `config.huml` serves Revit
2025, 2026 and 2027 side by side, each host resolving its own modules directory. The auto-generated
default uses the token; never bake a year literal into the default.

**Give each Revit year a modules directory of its own** (keep `{year}` in the path); one shared between years is
unsupported. A module is built for one year, so another year refuses it as incompatible, and each year's start-up
removes the modules directory's leftover `.radkit-incoming-*` and `.radkit-consumed-*` folders under its own year's
lock only: it could remove an update another year is copying in at that moment, and that update then fails and is undone (TASK-285).

Year-scoped per-user state (each Revit year is fully independent):

- **Modules directory** — `%APPDATA%\RadKit\Revit\{year}\Modules` (via the token).
- **Shadow copies** — `%TEMP%\RadKit\ShadowCopy\{year}\{pid}\…` under the user's TEMP (not Revit's per-session
  `%TEMP%\{guid}\`, TASK-233), one folder per Revit process. Startup
  cleanup only sweeps the running year's subtree, and in it only the folders of processes that have ended,
  so neither another Revit version nor a second Revit of the same year is disturbed (TASK-172).
- **Disabled modules** — `%APPDATA%\RadKit\Revit\{year}\disabled-modules.txt`. **Behaviour
  change:** disabling a module applies to that Revit year only (module sets differ per year).
  A year with no file of its own starts with every module enabled. The pre-MV-03 un-scoped
  `%APPDATA%\RadKit\Revit\disabled-modules.txt` is never read (TASK-111), and can be deleted.
  Two Revits of one year can disable and enable modules at the same time: each change takes the list's lock
  (`disabled-modules.txt.lock`, there only while a change runs), so neither loses the other's. A list that cannot be
  read is left as it is and the change is logged as not made (TASK-301).
- **Staging** — `%APPDATA%\RadKit\Revit\{year}\Staging`: updates and installs waiting for the next start
  (`{guid}` folders), the staged Core (`core`), the quarantine, and the Bootstrap's log. Each year stages and
  applies only its own.
- **Update cache** — `%APPDATA%\RadKit\Revit\{year}\UpdateCache`: each GitHub source's last release listing with
  its ETag, re-requested conditionally and served when GitHub does not answer.
- **Crash-on-load markers** — `%LOCALAPPDATA%\RadKit\Revit\{year}\Loading\{guid:N}-{pid}` (local, never
  roaming: a process id means nothing on another machine), one while a module's `OnLoad` or `OnRevitStartup`
  runs (TASK-178). One left by a Revit that stopped keeps that module version out (in Error, named in the Output
  window at each such start) until **Modules › Reload all** tries it again. A marker whose Revit is still running is that
  session's, not a crash.

**Deliberately shared across years** (policy decision, TASK-081):

- **Module data directories** — `%APPDATA%\RadKit\Revit\Data\{module-id}` — module
  settings/state survive a Revit upgrade. Modules needing year-specific state must subdivide
  their own data directory.
- **Log directory** — `%APPDATA%\RadKit\Revit\Logs`; the files are per year,
  `radkit-{year}-{yyyyMMdd}.log`, and a second Revit of the same year rolls to `_001` (TASK-231, TASK-100). Each year
  keeps its seven newest files; start-up deletes files with the old, yearless name (`radkit-{yyyyMMdd}.log`) once they are
  more than a week old (TASK-317).
- **`config.huml` itself.**

## Failure modes (TASK-040)

A broken `config.huml` **never prevents RAD·kit from loading**:

- **File missing** → a default file is generated and used.
- **File cannot be parsed** (malformed HUML) → the entire default configuration is used in memory;
  the on-disk file is left untouched so you can fix it (or delete it to regenerate). The parser
  message is logged as a warning at startup.
- **Individual invalid values** → that field falls back to its default; all problems are reported
  at once (never first-error-fatal), as startup warnings in the log:
  - `modules-directory` blank → default path.
  - `log-buffer-size` < 1 → `10000`.
  - `log-directory` blank while `log-to-file: true` → default path.
  - invalid `sources` entry (unknown type, malformed repo, a blank location, or a location that
    is not fully qualified after env-var expansion, such as `store` or `C:store`) → that entry is
    skipped with a warning; valid entries still load.
  - two or more usable `sources` entries with the same display name → one warning naming each
    shared name (TASK-177). Give each source a distinct `name:`; downloads are still routed by name
    until TASK-237.

Validation lives in `CoreConfig.Validate()` (pure report) / `CoreConfig.ApplyFallbacks()`
(report + per-field reset), mirroring `ModuleManifest.Validate()`'s all-errors-at-once style.

## Machine config

**Path:** `%PROGRAMDATA%\RadKit\Revit\config.huml` (TASK-175, decision-007)
**POCO:** [`src/RadKit.Revit.Core/Config/MachineConfig.cs`](https://github.com/primeBeri/radkit-revit/blob/master/src/RadKit.Revit.Core/Config/MachineConfig.cs)

An administrator sets update sources and an update policy for every user of a computer in this file. RAD·kit reads it
at each Revit start and never writes it. One file serves every Revit year. It has three keys; any other key is skipped.

| Key | Type | Default | Purpose |
|-----|------|---------|---------|
| `sources` | list | `[]` | Sources added **beneath** each user's own, in the same form as the user's `sources`. A source the user also lists is listed once. An invalid entry is skipped with a warning naming this file. |
| `updates` | string | `allow` | `allow`: the user's config decides. `notify`: checks run and list updates (the start-up notice and Modules › Update all), but nothing is installed; the administrator installs updates. `off`: no start-up check, whatever the user's `check-for-updates` says, and Modules › Update all checks nothing. A user's own file cannot set it. |
| `install-from-file` | string | follows `updates` | `allow` or `off`: whether **Add › Add from zip file…** in Module Management may install a zip the user chose (TASK-295, decision-032). Absent, it follows `updates`: allowed under `allow`, turned off under `notify` and `off`. Turned off, the menu item says the administrator has turned it off and names this file; no file is picked or staged. An unknown value turns it off with a warning naming this file. A user's own file cannot set it. |

`updates:` governs Modules › Update all and the start-up check; `install-from-file:` governs Add from zip file…. They are
policy, not enforcement. Neither stops:
- **A user installing code in their own profile by hand:** unzipping a module into their `modules-directory`, or an
  add-in into their own `Addins` folder. The policy only stops RAD·kit installing it. To stop that, use application
  control such as AppLocker or WDAC.
- **Updates already staged** before the policy changed: what a user chose to install is still applied at the next
  start. The policy governs checks and new installs.

**Precedence.** The user's sources come first, then the machine's. The policy comes from the machine file only. A user
may still be stricter (`check-for-updates: false` stops their own start-up check), never looser.

**The file is trusted only when Administrators or SYSTEM own it and no other account may change it** (TrustedInstaller
may too), as for a file an elevated script, Intune or a GPO deploys. Any user can create files under `%PROGRAMDATA%`,
and this file's sources install code for every user of the computer.

**It fails closed.** Each of these logs a warning at start-up and sets the policy to `off`; the user's own config
still applies:
- a file that cannot be read or parsed (its sources are not used);
- a file owned by anyone else, or that another account may change (not used at all);
- an `updates:` value other than `allow`, `notify` or `off`.

A policy an administrator wrote is meant to restrict, so a typo must not open updates to every user. A missing file
changes nothing.

```huml
%HUML v0.2.0
# %PROGRAMDATA%\RadKit\Revit\config.huml: read by every user's RAD·kit, written only by an administrator.
updates: "notify"
sources::
  - ::
    type: "path"
    location: "\\\\server\\RadKit Modules"
    name: "Practice store"
```

All-user deployment: [installation](../installation.md#enterprise--all-user-deployment-guidance-only).

## Example

```huml
%HUML v0.2.0
# RAD·kit Core Configuration
modules-directory: "%APPDATA%\\RadKit\\Revit\\{year}\\Modules"
check-for-updates: true
sources::
  - ::
    type: "github-repo"
    repo: "owner/repository"
  - ::
    type: "path"
    # Fully qualified, with every backslash doubled: "\\\\" in HUML is the two leading "\\" of a UNC path.
    location: "\\\\server\\share\\RadKit Modules"
    name: "Office share"
developer-mode: true
log-buffer-size: 10000
log-to-file: true
log-directory: "%APPDATA%\\RadKit\\Revit\\Logs"
output-history-size: 50
always-open-output: false
```
