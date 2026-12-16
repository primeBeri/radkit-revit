# Changelog

What changes in each RAD·kit release, newest first. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow [Semantic Versioning](https://semver.org/):
what 1.x keeps stable for modules and administrators is in
[docs/conventions/compatibility.md](docs/conventions/compatibility.md).

## [1.0.0] — unreleased

The first stable release.

**Migrating from 0.9.x:** 0.9.x was a preview with no supported installed base. Install 1.0 in its place
([installation](docs/installation.md)), and rebuild your modules against `RadKit.Revit.SDK` 1.0.

**Supported Revit versions:** 2025.5 and later, 2026.5 and later, and 2027 ([requirements](docs/installation.md#requirements)).

### Added

- **One bundle for every supported year.** A per-user Autodesk ApplicationPlugins bundle, with no administrator
  rights needed. Each Revit year loads its own component, and Revit's unsigned add-in prompt is explained in the
  installation guide.
- **Modules.** Each module has its own collectible load context, so it can be reloaded, updated, disabled and removed
  while Revit runs. A module is described by `module.huml`: its identity, compatibility and ribbon. A module that
  fails stays out of the way of the others, and says why in **Modules**.
- **Ribbon from configuration.** Tabs, panels, push buttons, pulldowns, split buttons, stacks, slide-outs and
  resource links, with icons for the light and dark themes and per-button availability.
- **RAD·kit's own panel.** **Output Log**; **Modules**, which opens Module Management, with **Reload all** and
  **Update all…** in its menu; **Links** to the repository, the documentation, bug reports, the Modules and Logs
  folders, and HUML; and **About**, last. A Modules or Logs folder that is not set or does not exist is named in a
  message, instead of Explorer opening some other folder.
- **Module Management.** Every module's state with Reload, Retry, Disable, Enable, Update and Remove. Its **Add** menu
  holds **Add from zip file…**, for a module's zip, and **Add from sources…**, which lists the modules your update
  sources offer that are not installed, with version, source and release notes, and installs the one you choose.
- **Updates.** Update sources on a folder, a network share or a GitHub repository. **Modules › Update all** lists each
  module and RAD·kit's Core with versions, source and release notes, and applies those chosen. Each Revit year
  updates its own Core, and a Core that fails to start is rolled back.
- **Administration.** A machine-wide `config.huml` sets sources and the update policy for every user of a computer
  ([distribution guide](docs/distribution.md)).
- **Output and Log window.** Each command's output in its own block, element links that select and zoom, and
  RAD·kit's log with filtering. **About › Copy Diagnostics** writes a report to send with a question.
- **For module authors.** The `RadKit.Revit.SDK` package (commands, dialogs, settings, output, logging), the
  `RadKit.Revit.SDK.Testing` fakes and in-Revit test harness, `dotnet new` templates for a family of modules, icon
  generation at build time, and per-year packing ([start here](docs/conventions/module-authoring.md)).

### Security

- RAD·kit and its modules run with your full rights inside Revit, every configured source is trusted, and 1.0 is not
  signed. Read the [trust model](docs/trust-model.md) before you install modules or add sources, and
  [SECURITY.md](SECURITY.md) to report a problem.

[1.0.0]: https://github.com/primeBeri/radkit-revit/releases
