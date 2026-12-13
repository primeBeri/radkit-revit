# History: `.claude/rules/templates.md`

## 2026-12-10, TASK-035 (the module template)

Created with the template. What each line came from:

- **`--author` is reserved.** The spec (docs/audit/2026-12/05 §2.4) named the option `--author`. `dotnet new radkit-family
  --author Acme` failed with "'--author' is not a valid option": `dotnet new` keeps `--author` as a filter, and the
  host file's `longName: "author"` was rendered as `--param:author`. Renamed `--org` (short `-au`).
- **Import order.** The first Test-ModuleTemplate run failed `dotnet format` with IMPORTS in `HelloLogicTests.cs`:
  `using Acme.Modules...` sorts before `using RadKit...`, while the template source (`TemplateAuthor...`) sorted
  after it. Any order a template file commits is wrong for some author names; a project-level `<Using>` removes the
  line from the files.
- **`IOutputChannel` in the core.** The first core took `IOutputChannel`, and the headless tests failed with
  FileNotFoundException for RevitAPI 26.0.4.0 from the test class's constructor: `FakeOutputChannel` implements
  `WriteElementLink(ElementId)`. Spec 05 G-02 already said so; the template now returns a `HelloResult`.
- **Folder install is cached.** Editing `dotnet new install <folder>` content and instantiating again used the
  old symbols until the folder was installed again.
- **Content applies to RAD·kit's tree.** The content folder carries a generated repository's root files;
  `.editorconfig` has `root = true`, so it cuts the folder off from RAD·kit's own style settings.
- **The golden corpus.** HumlGoldenCorpusTests scans every `module.huml` under `src/`; the template's is tokenised
  (`min-revit-version: RADKIT_MIN_REVIT` does not parse), so it is excluded there and checked filled-in by
  `ModuleTemplateTests` instead.

- **Source names inside identifiers.** After Pass 1 moved the bad-id guard into the module csproj, its target
  `RadKitTemplateModuleIdInvalid` was generated as `RadKitBad.MainIdInvalid` (MSB5016, invalid character '.'):
  `TemplateModule` is the source name. Renamed `RadKitModuleIdNotPlain`.

- **Version tokens in every file.** The pack first replaced only in `*.props`, `*.huml`, `*.json` and `*.md`; Pass 1
  (M2) added a scan failing on a leftover, and Pass 2 replaced both with one loop over every staged file but the PNGs,
  writing only a file that changed.

- **AGENTS.md commands run in CI (TASK-183 AC#2).** The first run failed on `dotnet new install
  RadKit.Revit.Templates::<version>`: it exits 1 when that version is already installed, so the line carries
  `--force`. The in-Revit test block is the one marked `# Needs Revit`.

Rejected: a `.sln` with per-project configuration blocks. `dotnet sln add` into a `.sln` with custom configurations
was unverified (spec 05 §2.4); the `.slnx` maps by name, and the Test-ModuleTemplate run shows radkit-submodule's
projects building in every `Release R2x` with nothing added by hand.
