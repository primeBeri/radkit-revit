# Installing RAD·kit

RAD·kit ships as an Autodesk **ApplicationPlugins bundle** — one artefact that serves Revit 2025.5+,
2026.5+ and 2027 (each Revit loads only its own component, gated by `PackageContents.xml`). The install
is **per-user and needs no admin rights**, which is what lets the future updater apply updates
without elevation.

If you look after RAD·kit for a team, [distribution.md](distribution.md) covers the office share, sources and
update policy.

## Requirements

| Revit | Supported | Why |
|---|---|---|
| 2025 | 2025.5 and later | Earlier 2025 releases run add-ins on .NET 8; RAD·kit needs .NET 10 |
| 2026 | 2026.5 and later | The same: .NET 10 arrived in 2026.5 |
| 2027 | every release | |

On an earlier point release RAD·kit does not start, and Revit shows a RAD·kit message at start-up: *"RAD·kit needs
Revit 2025.5 / 2026.5 or later. This Revit runs .NET 8.0; RAD·kit needs .NET 10. Update Revit, then start it
again."* Updating Revit is the fix; nothing else needs to change. The floor follows the .NET release that Autodesk
moves Revit onto (decision-010).

## Install (per-user — recommended)

1. Download `RADkit.bundle-{version}.zip` from the release (or build it: `pwsh tools/pack-bundle.ps1`).
2. Extract it so that this folder exists:

   ```
   %APPDATA%\Autodesk\ApplicationPlugins\RADkit.bundle\
     PackageContents.xml
     Contents\2025\...
     Contents\2026\...
     Contents\2027\...
   ```

3. Start Revit 2025, 2026 or 2027 — the RAD·kit ribbon tab appears. Each Revit year loads only the
   matching `Contents\{year}` component.

   The tab's **Core** panel holds RAD·kit's own buttons:
   - **Output Log**.
   - **Modules** opens Module Management. Its menu has **Reload all** and **Update all…**.
   - **About**.
   - **Links**: the repository, this documentation, bug reports, the Modules and Logs folders, and HUML.

   When other add-ins have taken all of Revit's custom tabs, the same buttons are in a **RAD·kit** panel on the Add-Ins tab.

### The unsigned add-in prompt

RAD·kit 1.0 is not signed with a publicly trusted certificate (decision-003), so the first time each Revit year
starts with it, Revit stops at a **Security - Unsigned Add-In** prompt naming RAD·kit. It offers three choices:

- **Always Load:** load RAD·kit now and at every later start of this Revit year. Choose this for normal use.
- **Load Once:** load it for this session only; the prompt returns at the next start.
- **Do Not Load:** start Revit without RAD·kit.

Revit records **Always Load** for one Revit year, under RAD·kit's add-in id (in the registry, under
`HKEY_CURRENT_USER\Software\Autodesk\Revit\Autodesk Revit {year}\CodeSigning`). So each year you use asks once.
The id does not change between RAD·kit versions, so neither installing a newer bundle nor a Core self-update brings the
prompt back. Choose **Always Load** only for a bundle you got from RAD·kit's releases or from your IT department: see
the [trust model](trust-model.md).

> **Before you install modules or add update sources,** read the [trust model](trust-model.md). RAD·kit
> and its modules run with your full rights inside Revit, and any configured source is trusted. To report a security
> problem, see [SECURITY.md](https://github.com/primeBeri/radkit-revit/blob/master/SECURITY.md).

## Uninstall

Delete `%APPDATA%\Autodesk\ApplicationPlugins\RADkit.bundle`. That removes the add-in manifest
and all binaries in one step — there is no separately-registered `.addin` left behind, so no
orphaned load can occur. User data (module settings under `%APPDATA%\RadKit\Revit\Data`, config,
logs) is deliberately left in place; delete `%APPDATA%\RadKit` too for a full clean.

## Upgrade in place

Replace the `RADkit.bundle` folder contents with the new version's (delete the old folder,
extract the new zip) **while Revit is closed** — Revit locks the loaded DLLs. The bundle's
`ProductCode`/`UpgradeCode` GUIDs are stable across versions. Your modules, settings and config are outside the bundle
and are kept.

## Which version is running

**RAD·kit > About** is the authoritative answer, per Revit year: it names the Core version that year's Revit is
running, and says when an update is waiting. Don't go by `AppVersion` in `PackageContents.xml`: it names the bundle
last unzipped, and a Core self-update (below) updates one year's Core without changing it.

## Recover by reinstalling

If RAD·kit no longer starts in a Revit year (its tab is missing, or Revit reports an add-in error) and the
[troubleshooting](#troubleshooting) steps don't explain it, reinstall the bundle: close every Revit, delete
`%APPDATA%\Autodesk\ApplicationPlugins\RADkit.bundle`, and extract the newest `RADkit.bundle-{version}.zip` as in
[Install](#install-per-user--recommended). That replaces every year's Core and the Bootstrap. Your modules, their
settings, `config.huml` and the logs are under `%APPDATA%\RadKit` and are kept. A Core self-update still waiting in a
year's `Staging` folder may then apply at that year's next start: if you reinstalled to get away from it, delete
`%APPDATA%\RadKit\Revit\{year}\Staging\core` first.

## Core self-update: one Revit year at a time

Each supported Revit year has its own RAD·kit Core. **RAD·kit > Modules > Update all** in Revit 2026 updates the
2026 Core only, and likewise for 2025 and 2027. If you use several years, run Update all in each of them;
they all read the same update sources. A staged Core update is installed the next time that year's Revit
starts with no other Revit of the same year open; until then, each start says so in the Output window and names
the Revit to close. **About** shows the version running in that year, and says
when an update is waiting. If an updated Core fails to start, the previous one is put back at the next start
and the Output window says so (decision-026). A Core version that failed to install or start is offered once more,
with a note saying it failed before; after a second failure that year's Revit no longer offers it, and a later
version is offered once one is published. To offer it again, delete `core.failed-versions` in
`%APPDATA%\RadKit\Revit\{year}\Staging\`. A Core release that does not support a year is not offered in that
year's Revit, and the update list says why: a `path` source reads which years each bundle carries, and a bundle from
GitHub is refused when an update check finds no payload for the year, and is not offered again
(`core.unsupported-versions` in the same folder).

## Developer loop vs installed bundle — don't run both

Building the solution deploys a **second** copy of the add-in to
`%APPDATA%\Autodesk\Revit\Addins\{year}\` (the fast developer loop). Revit loads add-ins from
*both* locations, and both manifests carry the same `ClientId` — with a bundle installed **and**
a dev deploy present, Revit will refuse or double-load the add-in. On a dev machine, use one or
the other: remove `Addins\{year}\RadKit.addin` while testing the bundle (moving just the
`.addin` file is enough — the DLLs are inert without it), or delete the bundle while developing.

`Addins\{year}\` is shared with other add-ins, so the dev deploy cannot simply mirror it. Instead it
keeps `Addins\{year}\RadKit.deployed-files.txt`, the names of the files it placed there, and on each
deploy deletes the listed files Core no longer produces (TASK-112). It never touches a file it did not
list, and it deletes only plain `.dll`, `.json` and `.addin` names, never a short 8.3 name or one ending in a dot,
which Windows would resolve to another file (TASK-281). A file Revit holds open is reported as a build warning and
retried on the next deploy, so build once more after closing Revit. The first deploy with this list only starts it:
remove anything older by hand, once.

One clash the list cannot see: if another add-in keeps a file directly in `Addins\{year}\` under the same name as
one of Core's (a shared dependency such as `Wpf.Ui.dll`), the dev deploy overwrites it and lists it as RAD·kit's,
and a later deploy that no longer produces that file deletes it. This affects dev deploys only; an installed bundle
has a folder of its own. Keep such an add-in's dependencies in its own subfolder.

## Enterprise / all-user deployment (guidance only)

For IT-managed machines the **same bundle** can be deployed all-user to
`%PROGRAMDATA%\Autodesk\ApplicationPlugins\RADkit.bundle` (admin-writable location; Revit reads
both). For proxies and GitHub's rate limit, see [GitHub sources behind a proxy or a shared address](#github-sources-behind-a-proxy-or-a-shared-address). Two caveats:

- **Set sources and the update policy for every user** in the machine config,
  `%PROGRAMDATA%\RadKit\Revit\config.huml` ([its keys, precedence and failure rules](conventions/core-config.md#machine-config)).
  For an all-user install, set `updates: "off"`: the updater cannot and should not write to ProgramData. Set
  `updates: "notify"` to have users told about updates you then install centrally. Under either, **Install from
  file…** is turned off too; set `install-from-file: "allow"` to keep it. This is policy, not enforcement: a user can
  still unzip a module into their own modules folder, so use AppLocker or WDAC to stop that. The
  [trust model](trust-model.md#guidance-for-administrators) has the rest of the admin guidance.
- From **Revit 2027** the all-user location moves to `Program Files` and the platform gains a
  native add-in isolation model — the all-user path will be revisited then (PV-12).

This path is documented but not productised for V1: no installer is provided, and updates in
all-user installs are the IT department's responsibility (replace the bundle centrally). Every way to turn updates
off or down, user and machine, is in one table in [distribution.md](distribution.md#turning-updates-off-or-down).

**Deploying the machine config.** RAD·kit honours the file only when Administrators or SYSTEM own it and nobody else
may change it, so deploy it from an elevated context: an Intune platform script or Win32 app (both run as SYSTEM), a
GPO computer start-up script, or a GPO *Files* preference. This PowerShell copies a prepared file and leaves the
folders writable only by administrators and SYSTEM, even where a user created `%PROGRAMDATA%\RadKit` first:

```powershell
# Run elevated, or as SYSTEM (Intune, a GPO computer start-up script). It stops at the first failure.
$ErrorActionPreference = 'Stop'
$root = Join-Path $env:ProgramData 'RadKit'
$dir = Join-Path $root 'Revit'
$file = Join-Path $dir 'config.huml'
function Invoke-Checked { & $args[0] @($args | Select-Object -Skip 1); if ($LASTEXITCODE) { throw "$($args[0]) failed: $LASTEXITCODE" } }
foreach ($p in $root, $dir) {   # a link a user planted would send the copy into their own folder
    $item = Get-Item -LiteralPath $p -Force -ErrorAction SilentlyContinue
    if ($item -and $item.LinkType) { $item.Delete() }
}
New-Item -ItemType Directory -Force $dir | Out-Null
Invoke-Checked takeown /F $root /A /R /D Y                    # take over anything a user created first
Invoke-Checked icacls $root /inheritance:r /grant:r '*S-1-5-32-544:(OI)(CI)F' '*S-1-5-18:(OI)(CI)F' '*S-1-5-32-545:(OI)(CI)RX'
Invoke-Checked icacls "$root\*" /reset /T                      # children inherit only those rights
if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file -Force }
Copy-Item '\\server\it\radkit\config.huml' $file          # copy, never move
Invoke-Checked icacls $file /setowner '*S-1-5-32-544'
icacls $file                                                  # shows the result: Administrators, SYSTEM, Users (RX)
```

`S-1-5-32-544` is Administrators, `S-1-5-18` SYSTEM and `S-1-5-32-545` Users, who may only read. The script removes
the inherited right by which any user can create files under `%PROGRAMDATA%`, takes ownership of any folder or file a
user made there first, and replaces the file rather than writing into it, so it never keeps a user's owner or rights.
Run as SYSTEM, `Copy-Item` reads the share as the computer account: grant *Domain Computers* read on it, or write the
file's contents from the script itself. Each user's next Revit start reads the file; its warnings, if any, are in the
RAD·kit log, naming the account that made the file untrusted. Deployments the check refuses, by design:
- **A move instead of a copy** (`Move-Item`, an Explorer drag on the same drive) keeps the source's owner and rights.
- **Copy tools that keep rights:** `robocopy /SEC` or `/COPYALL` and `xcopy /O` bring the share's permissions, often
  *Domain Users* with Modify. Copy without them, or run the script after.
- **A hardening baseline that grants another group write on `%PROGRAMDATA%`:** run the script, which removes inherited
  rights.

## GitHub sources behind a proxy or a shared address

A `github-repo` source lists releases from `api.github.com`. A download goes to `github.com`, which redirects
it to `release-assets.githubusercontent.com`. Allow all three hosts for HTTPS.

- **Proxy.** RAD·kit uses the .NET default proxy. If `HTTPS_PROXY`, `HTTP_PROXY` or `ALL_PROXY` is set in the
  environment Revit starts with, that proxy is used, and `NO_PROXY` lists the hosts that bypass it. With none of
  them set, the user's Windows proxy settings apply (*Settings › Network & internet › Proxy*, including a setup
  script).
- **A proxy that asks for credentials is not supported in 1.0.** RAD·kit sends none, so such a proxy refuses
  its requests: the check names the source as not checked, or as listed from its last answer. Use a `path`
  source on a share instead.
- **Rate limit.** GitHub allows 60 unauthenticated API requests an hour per public IP address, and everyone
  behind one office address or proxy shares them. Each check costs one request per GitHub source, and two once
  a repository has more than 100 releases. Each user's start-up check runs at most once every 6 hours per Revit
  year, and **Modules › Update all** checks each time it is used. When GitHub refuses, RAD·kit lists the releases
  from its last answer and logs one warning naming the time the limit resets. For a large office, mirror the
  release zips to a UNC share (`\\server\radkit`) and give users a `path` source on it instead: one copy, no
  limit, and nothing leaves the network.

## Modules

Modules are not part of the bundle. They install per-user, per-year to
`%APPDATA%\RadKit\Revit\{year}\Modules\{module}\` (see `docs/conventions/module-naming.md`).

Module Management's buttons are icons: hover over one to see its name, which is the name this guide uses, and what it
does. Its top bar holds Sort by name and Sort by state on the left, and **Add**, **Reload all** and **Update all…** on
the right; **Add** opens a menu with **Add from zip file…** and **Add from sources…**. Each module's row holds **Update**
(when one is offered), **Reload** (**Retry** for a module in Error), **Enable** or **Disable** (the same play icon, struck
through), **Open** and **Remove**.

**Install a module your update sources offer:** in that year's Revit, open **RAD·kit > Module Management** and choose
**Add › Add from sources…**. It lists each module your sources offer for this Revit year that is not installed, with its
version, source and release notes; **Install** downloads it and installs it as Add from zip file does, below. A row
that cannot be installed says why, naming the sources.

**Install a module from its zip:** in that year's Revit, open **RAD·kit > Module Management**, choose **Add › Add from zip file…**
and pick the module's zip for that year, from a local folder, a network share or your Downloads. A module zip holds
`module.huml` at its root or inside one folder. A new module is installed when Revit next starts; the Output window
says so. Before anything is staged, the zip is checked:

- its `module.huml` must be valid, and the module must suit this Revit year and this Core, including the Revit
  year its assembly was built for;
- a module keeps its GUID and id for life: a zip whose GUID is installed under another id, or whose id is installed
  with another GUID, is refused, naming both modules;
- a new module's folder, `Modules\{id}`, must not exist already.

A zip of a module you already have (the same GUID and id) installs as an update, there and then, as
**Update all** does. A zip of the version you already have, or of an older one, asks first: **Reinstall** or **Install
an older version**, naming the versions. **No** leaves the module as it is; after **Yes** the result says
**Reinstalled** or **Downgraded**, not Updated. Reinstalling is also how you repair a damaged module, and a module whose `module.huml` no
longer reads: reinstall it from its zip. Once a source offers a newer version, the module's row says **Update available** with an **Update** button.

**Reload or update every module at once:** Module Management's **Reload all** does what the ribbon's
**Modules › Reload all** does: after asking you to save your model, it unloads every module, rescans the `Modules` folder and loads them again.
**Update all…** opens **Update Modules** with every available update ticked, RAD·kit Core included; nothing is installed
until you press **Update**, and when there is nothing to update it says so. One update starts unticked: a module
version that stopped Revit here before (RAD·kit rolled it back at the next start). Its note says which call was
running; tick it only if its release notes say that is fixed.

An update whose download turns out to be another module (a GitHub release can only be checked once it is
downloaded) fails with a line naming its source, and that year's Revit stops offering that download while the
installed module is the same one: the next-best source's version of the module is offered instead, and a note names
the refused one. To try it again, for instance once the source has fixed its release, delete
`module.refused-entries` in `%APPDATA%\RadKit\Revit\{year}\Staging\`.

**Remove a module:** in that year's Revit, open **RAD·kit > Module Management** and choose **Remove** on its row,
whatever its state (Active, Disabled or Error). After you confirm, the module is unloaded, its buttons are hidden
(restart Revit to free their place on the ribbon), and its folder leaves `Modules` for
`%APPDATA%\RadKit\Revit\{year}\Staging\removed\`, which the next start deletes. A staged update of it is discarded,
so it is not reinstalled. Other Revit years keep their own copy: remove it in each year you use.

- If a file in its folder is open (an Explorer preview, an editor), the removal finishes when Revit next starts; the
  module stays unloaded until then.
- A folder reported as a **Duplicate module** (a copy of another module's folder) is removed on its own: the other
  module keeps running, and no settings are offered for deletion, as they are the other module's. Such a folder, or
  one whose `module.huml` never read, cannot wait for the next start: if a file in it is open, close it and remove
  it again.
- Its settings, in `%APPDATA%\RadKit\Revit\Data\{id}`, are shared by every Revit year, so they are kept unless you tick
  **Also delete its settings** in the confirmation.
- Without Revit, delete `%APPDATA%\RadKit\Revit\{year}\Modules\{module}` while that year's Revit is closed.

## Troubleshooting

**RAD·kit's own log** is `%APPDATA%\RadKit\Revit\Logs\radkit-{year}-{yyyyMMdd}.log`, one per Revit year and day; a
second Revit of the same year writes `…_001.log`. **Open Log File** in the Output window opens the one this Revit writes.
Start there: each session's first line names its Revit version and build, the RAD·kit Core version and the process id,
and each start logs the modules folder it scans, each module's outcome and `Core startup complete`.

**A module that fails at every load** shows *Error* in **RAD·kit > Modules**, with the reason beside it. Fix the cause
and press **Retry**, or press **Disable** to keep it out: it stays disabled across restarts until you **Enable** it.

**To ask for help, send a diagnostics report.** **RAD·kit > About > Copy Diagnostics** copies a report to the clipboard
and saves it as `radkit-diagnostics-{year}-{yyyyMMdd-HHmmss}.txt` in the logs folder. It names the Core, Bootstrap, Revit
and .NET versions, RAD·kit's folders and config files, the update policy, this Revit's log file, each update source's name
and type, each module's id, GUID, version, state and error, the proxy-slot pools' use, recent unloads, the last 20
warnings and errors, and the last lines of `bootstrap.log`. It holds your local folder paths. Sources are listed without
their repository or share path, and a quoted warning shows one as `[path source 'name']`; the log keeps the full text.
Read the report before you send it.

**Revit's journal says `API_ERROR { : Assembly version conflict in some references in RadKit.Revit.Bootstrap.dll`.**
This is expected and harmless, and Revit writes the same entry for its own add-ins. Revit lists every reference whose
version differs from the one it has already loaded, and RAD·kit's always differ:

- `RevitAPI` and `RevitAPIUI`: RAD·kit is built against an early release of the year (for example 26.0.4), and your
  Revit has its updates (26.5). Revit API references are compatible within a year.
- On 2025 and 2026, `System.*` 8.0 against the loaded 10.0: the entry assembly targets .NET 8, so that a Revit
  without .NET 10 can still load it and say what is missing.

The entry can appear more than once in one journal. A real start-up failure looks different: Revit shows an add-in error dialog, or RAD·kit's log has no `Core startup complete`.
