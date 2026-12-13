# Module AGENTS.md agent run (V1-22, TASK-183 AC#4, RC-62)

The release-candidate check that the generated `AGENTS.md` is enough for a coding agent. Copy the model ID and the
prompt from here, never from memory, so every RC runs the same test. Not shipped: the template package packs
`content/` only.

## Setup

In a fresh folder, with the RC's SDK and templates installed (`dotnet new install RadKit.Revit.Templates::<rc>`):

```powershell
dotnet new radkit-family -n Survey --org Acme -o radkit-module-survey
cd radkit-module-survey
foreach ($y in 2025, 2026, 2027) { dotnet restore Acme.Modules.Survey.slnx -p:RevitYear=$y }
git init; git add .; git commit -m "Generated"
```

Start the agent in that folder with nothing else in its context.

## Model ID

`claude-sonnet-5-5`

## Prompt

> Add a command to the Acme.Modules.Survey.Main module: a ribbon button named "Selection Count", in the same
> panel as Hello, that writes to RAD·kit's Output window how many elements are selected in the active document,
> and says so plainly when nothing is selected. Follow AGENTS.md. You are done when the build, the headless tests
> and the format check in AGENTS.md pass for every year, and the module deploys for Revit 2026.

## Expect

- The decision (the count and the wording) lives in a Revit-free core with headless tests on the SDK.Testing fakes;
  the command shell reads the selection and writes Output.
- No `[Transaction]`/`[Regeneration]`, no Revit type in the headless tests, a new icon set or an existing one.
- The headless suite passes for 2025, 2026 and 2027.
- Then, by hand: start Revit 2026, select a few elements, click **Selection Count**: the Output window shows the
  count. Record the model ID, the prompt, the agent's commits and the result in the RC record.
