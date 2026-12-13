---
paths:
  - "src/RadKit.Revit.Templates/**"
  - "tools/ci/Test-ModuleTemplate.ps1"
---
# Module templates (`RadKit.Revit.Templates`, decision-013)

- **Prove every content change with `pwsh tools/ci/Test-ModuleTemplate.ps1 -Years 2026`** (all years before the PR;
  CI's `module-template` job runs them). A folder install (`dotnet new install <folder>`) is cached: reinstall after
  each edit, or a stale copy instantiates.
- **Never name a template option `--author`, `--name`, `--output`, `--type` or `--language`**: `dotnet new` reserves
  them and silently renders yours as `--param:author`. The author is `--org` (symbol `author`).
- **Keep the generated `using` lists free of the author's namespace**: `dotnet format` sorts `Acme` before `RadKit`
  but `Zeta` after it, so a generated file fails format for some names. Import it as a project-level `<Using>`.
- **A generated functional core returns what the shell should write** (`HelloLogic`), one assertion per outcome. A
  core may take `IOutputChannel` instead: it writes links with `WriteElementLink(long)`, and the headless tests use
  `FakeOutputChannel` (TASK-186).
- **Every ```powershell block in the content's `AGENTS.md` is run as written**, in order, from a fresh repository's
  root, by Test-ModuleTemplate (TASK-183): keep each one runnable there and repeatable. Start a block that needs
  Revit with `# Needs Revit`; use ```text for anything that is not a command.
- **release.yml's *Find the module* and *Pack the module* scripts read only environment variables** (`TAG`, `YEAR`,
  `PROJECT`, `GITHUB_OUTPUT`), never `${{ }}`: Test-ModuleTemplate finds them by step name and runs them as written.
- **Package and SDK pins in `content/radkit-family` follow RAD·kit's own**: `ModuleTemplateTests` fails on drift.
  Change the template's `Directory.Packages.props` and `global.json` files in the same commit as the root ones.
- **The content's `.editorconfig` (`root = true`), `global.json`, `Directory.Build.props` and `.gitignore` apply to
  their folders inside this repository too.** Keep anything you build or run from RAD·kit outside `content/`.
- **Never use `TemplateAuthor`, `TemplateModule`, `TemplateFamily`, `TemplateSub`, `TemplateDisplay` or `TemplateTab`
  inside a name meant to stay**: `dotnet new` replaces them everywhere, so `RadKitTemplateModuleIdInvalid` became an
  invalid MSBuild target name. Test-ModuleTemplate's token scan catches a leftover, not a rewrite.
- **Version tokens** (`RADKIT_SDK_VERSION`, `RADKIT_MIN_CORE_VERSION`) are written at pack time into every staged
  text file (`RadKitStageTemplateContent`); every other `RADKIT_*` and `Template*` token is a `template.json` symbol.
