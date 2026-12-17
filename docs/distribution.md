# Distributing RAD·kit and modules in an office

For the BIM manager or IT administrator who gives RAD·kit and its modules to a team. It covers where to put the
zips, how to name them, how users find them, and how to keep that safe. Installing RAD·kit on one computer is in
[installation.md](installation.md). Every config key is in [core-config.md](conventions/core-config.md). Read the
[trust model](trust-model.md) first: a source you give users can install code on their computers.

## How users get updates

Each user's RAD·kit checks its **update sources** at Revit start-up and whenever they run **Modules › Update all**. A source
is a folder (a local path or a UNC share) or a GitHub repository. A source offers:

- **updates to modules the user already has**, in **Modules › Update all** and the start-up notice;
- **modules the user does not have yet**, in **Modules › Add › Add from sources…**, with their version, source and release
  notes. A source never installs a new module on its own: the user chooses **Install** there (or installs the zip with
  **Add › Add from zip file…**). Both follow the `install-from-file` policy;
- **RAD·kit Core updates.** Each Revit year has its own Core. Update all in Revit 2026 updates only 2026's Core,
  so a user of several years updates in each of them
  ([Core self-update](installation.md#core-self-update-one-revit-year-at-a-time)).

Sources come from each user's `%APPDATA%\RadKit\Revit\config.huml` and from the machine config,
`%PROGRAMDATA%\RadKit\Revit\config.huml`, which an administrator controls. The machine config can also set the update
policy for every user ([installation.md](installation.md#enterprise--all-user-deployment-guidance-only)). The default
user config has no sources, so nothing is offered until you add one.

## A share for the office

One flat folder on a file server serves every user and every Revit year:

```
\\server\RadKit\
  RADkit.bundle-1.0.0.zip
  roomsync-1.2.0-revit2025.zip
  roomsync-1.2.0-revit2026.zip
  roomsync-1.2.0-revit2027.zip
  roomsync-1.2.0-revit2026.huml          (optional sidecar)
```

- **Keep it flat.** A source reads the `.zip` files at the top of the folder only. Zips in subfolders are not seen.
  Other files (readme, checksums) are ignored.
- **Name every zip by the rules.** A module's zip is `{id}-{version}-revit{year}.zip`, exactly as its author packed
  it. RAD·kit's own release is `RADkit.bundle-{version}.zip`. The name is how a source knows what a file is before
  opening it, so never rename a zip. Both rules are fixed for every 1.x release
  ([asset names](conventions/compatibility.md#asset-names)).
- **A misnamed zip is skipped**, and each check writes one Information line naming it to each user's RAD·kit log
  (`%APPDATA%\RadKit\Revit\Logs`). If a module is not offered, look there first.
- **Sidecar (optional).** A `.huml` file with the zip's name (`roomsync-1.2.0-revit2026.huml`) can carry `guid`, `id`,
  `version`, `release-notes`, `min-core-version`, `min-revit-version` and `max-revit-version`, so the update list
  shows notes and compatibility before anything is downloaded. Without one, RAD·kit reads them from the zip after
  download. A sidecar that does not parse is logged and ignored, and the zip is still offered. A RAD·kit bundle can
  have one too (`RADkit.bundle-1.0.0.huml`), holding only `release-notes`: the Update Modules window shows them on
  the Core row, which otherwise says "No release notes".
- **Old versions can stay.** A source offers each module's highest version that suits the user's Revit year and
  Core, and only when it is newer than the one installed.

### Publish safely

- **Copy, then rename.** A user's check can read a zip while you are still copying it. Copy under a name that does
  not end in `.zip` (`roomsync-1.2.0-revit2026.zip.part`), then rename it when the copy has finished. A half-written
  zip fails its checks, and a RAD·kit bundle that fails to install twice is not offered again in that year
  ([installation.md](installation.md#core-self-update-one-revit-year-at-a-time)).
- **Only administrators may write to the share.** Users need read access only. Anyone who can write to the folder can
  install code on every computer that uses it, because RAD·kit checks no signatures in 1.0
  ([trust model](trust-model.md)).
- **Test first.** Install a new version from its zip on one computer, in each Revit year you use, before you copy it
  to the share.

### Point users at it

Add the share to the machine config (every user of the computer) or to each user's config:

```huml
sources::
  - ::
    type: "path"
    location: "\\\\server\\RadKit"
    name: "Office"
```

In HUML, a backslash inside quotes is written twice. So `\\server\RadKit` becomes `"\\\\server\\RadKit"`: the four
backslashes are the two at the start of the UNC path. A single backslash is an escape HUML does not know, so the
whole file fails to parse: RAD·kit warns and runs on the defaults (a user config) or ignores the file (the machine
config). Environment variables are expanded (`%USERPROFILE%\RadKit Store`). The
location must be a full path, and it may not hold the `{year}` token: one folder serves every year.

## RAD·kit's own releases

To give users new RAD·kit versions, either add RAD·kit's release repository as a source:

```huml
sources::
  - ::
    type: "github-repo"
    repo: "primeBeri/radkit-revit"
```

or download each `RADkit.bundle-{version}.zip` from its GitHub release and copy it onto your share as above. The share
is the better choice for an office. GitHub allows 60 requests an hour from one public IP address, shared by everyone
behind it. Each user's start-up check costs one per GitHub source (at most once every 6 hours per Revit year), and
every **Update all** costs another. A share has no limit and keeps the downloads inside your network
([GitHub sources behind a proxy](installation.md#github-sources-behind-a-proxy-or-a-shared-address)).

A RAD·kit release marked as a prerelease on GitHub is not offered. On a share, every correctly named zip is offered,
so copy only the releases you intend people to install.

## A module from another repository

A module author's GitHub releases work the same way: add `type: "github-repo"` with their `repo:`, or mirror their
zips onto your share. You can mix both kinds of source.

## Turning updates off or down

| You want | Do this |
|---|---|
| No update offers at all | Leave `sources` empty in the user and machine configs |
| No automatic check at start-up, but **Modules › Update all** still works | The user sets `check-for-updates: false` |
| Users are told about updates and you install them | Machine config: `updates: "notify"` |
| No self-updates at all (the usual choice for an all-user install) | Machine config: `updates: "off"` |
| No **Add from zip file…** | Machine config: `install-from-file: "off"` (`updates: "notify"` or `"off"` turns it off already; `install-from-file: "allow"` keeps it) |

The machine config is honoured only when Administrators or SYSTEM own it and nobody else can change it
([deploying it](installation.md#enterprise--all-user-deployment-guidance-only)). The policy is advice to RAD·kit,
not enforcement: a user can still unzip a module into their own modules folder. Use AppLocker or WDAC where that
matters.

## When something is not offered

1. Open the user's RAD·kit log for today (**Open Log File** in the Output window) and search for the source's name.
   A source that cannot be read is named with the reason, and a misnamed zip has its own line.
2. Check the zip's name against the rule, and its Revit year against the user's.
3. Check its `min-core-version` against the user's Core version (**About**). A module that needs a newer Core is
   offered once that Core update is installed.
4. A module the user does not have is listed in **Modules › Add › Add from sources…**, not in Update all. A row there
   that says why it cannot be installed names the sources involved: two sources offering different modules under one
   id, or a module that is an installed one under another id.
5. An update that downloaded as another module is not offered again in that year (a note in Update Modules names it)
   until `module.refused-entries` is deleted from that year's `Staging` folder.
