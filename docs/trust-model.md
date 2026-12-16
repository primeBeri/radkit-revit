# RAD·kit's trust model: what you are trusting when you install it

This page is for users who install RAD·kit and modules, and for the administrators who look after their
machines. It says what RAD·kit protects, what it does not, and how to set it up safely.

## Everything runs at full trust

RAD·kit Core and **every module run with your full rights inside the Revit process**, like any other Revit
add-in. A module can do anything you can do: read and write your files, use the network, change the
model.

- **Module isolation is not a sandbox.** Each module loads in its own collectible `AssemblyLoadContext` so
  that it can be **unloaded and reloaded** (hot-reload, updates). That is its only purpose. It does not
  limit what the module may do.
- **Install modules only from sources you trust**, as you would any Revit add-in.

## Update sources are trusted by configuration

The `sources::` list in `config.huml` (`%APPDATA%\RadKit\Revit\config.huml`, see
[core-config](conventions/core-config.md)) names where updates come from: a `github-repo` source or a
`path` source (a local or network folder). **Any source you configure is trusted.**

- **Modules.** A source can install any module that passes RAD·kit's identity and compatibility checks:
  - the update's manifest carries the GUID of the module it replaces;
  - the module is built for the running Revit year;
  - its `min-core-version`, if any, is met.

  **RAD·kit 1.0 checks no module signature and no file hash.** Signature and hash checks are planned
  for after 1.0.
- **Core itself.** Any configured source can also supply a Core bundle, which **replaces Core at the next
  Revit start**. Before applying it, the Bootstrap checks only that:
  - `RadKit.Revit.Core.dll` is present;
  - it targets the running Revit year (its RevitAPI major version);
  - the installed Bootstrap meets the minimum Bootstrap version it declares.

  Nothing checks who built it.
- **A zip you install yourself is trusted too.** Module Management's **Add › Add from zip file…** applies the same
  identity and compatibility checks as an update and nothing more: no signature or hash is checked, and the
  "downloaded from the internet" mark on a zip does not carry over to the files extracted from it. Install only
  zips you trust.
- **The default is no sources.** A new `config.huml` has an empty `sources` list, so RAD·kit makes no
  update traffic until someone adds a source. `check-for-updates: false` turns off the automatic check at
  start-up and leaves the manual one.

### For module authors

Publish from a GitHub repository with **immutable releases** turned on. Then a release asset cannot be
swapped after you publish it, even by someone who later gains write access to the repository.

## Guidance for administrators

- **Whoever can write these locations can run code in Revit as the user:**
  - the per-year modules folder (`%APPDATA%\RadKit\Revit\{year}\Modules`);
  - `config.huml`;
  - any folder a `path` source names.

  For the first two this is no escalation: anyone who can write a user's `%APPDATA%` can already run code
  as that user.
- **A shared `path` source must be writable only by its publisher** (an administrator or a release
  account), and readable by everyone else. Whoever can write it can push a module, or a replacement Core,
  to every user who has it configured.
- **To stop update traffic for every user of a computer**, set `updates: "off"` in the machine config
  (`%PROGRAMDATA%\RadKit\Revit\config.huml`, [core-config](conventions/core-config.md#machine-config)); users cannot
  override it. Its `sources` are trusted like a user's, for every user of the computer.
- **The machine config is honoured only when Administrators or SYSTEM own it and no other account may change it.**
  Any user can create files under `%PROGRAMDATA%`; a file another user planted, or a link to a file users can write,
  turns updates off with a warning and adds no source. Deploy it so that
  only administrators can write it ([installation](installation.md#enterprise--all-user-deployment-guidance-only)).
- **All-user installs** (`%PROGRAMDATA%`) should not self-update: set `updates: "off"` there; see
  [installation](installation.md).
- **Proxies and GitHub's rate limit:** see [GitHub sources behind a proxy or a shared address](installation.md#github-sources-behind-a-proxy-or-a-shared-address).

## Releases are unsigned in 1.0

RAD·kit 1.0's Bootstrap, Core and modules carry **no publicly trusted code signature**. Revit therefore
shows its *"publisher could not be verified"* prompt the first time it loads RAD·kit, and you choose
**Always Load**. Releases come from the project's GitHub releases page; download them only from there.
Signing with a publicly trusted certificate is planned for after 1.0.

## Resource links run with your rights

A ribbon button of type `resource-link` opens its URL with Windows' default handler, as if you had typed it
into the Run box. The allowed schemes include `http`, `https`, `mailto` and **`file:`**. A `file:` link can
open, or start, any file your account can reach. Links come from module manifests, so they are trusted
exactly as far as the module is. Schemes that install software (`ms-appinstaller`) are blocked.

## Logs record your user name and document title

While a RAD·kit command runs, each line written to the log file records:

- the **Revit user name** (`Application.Username`, often your Autodesk sign-in);
- the **title of the active document**.

Log files are in `%APPDATA%\RadKit\Revit\Logs` by default. **Review a log, or anything copied from it,
before you share it.** A switch to omit or hash these fields is planned for after 1.0.
