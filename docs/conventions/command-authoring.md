# Command authoring — functional core, imperative shell

This guide is for **module authors** writing RAD·kit commands. It explains how to structure a
command so its logic can be unit-tested headless (no running Revit), using the thin
`IRevitCommandContext` the framework injects.

> Maintainer-facing design rationale lives in [`.claude/rules/commands.md`](https://github.com/primeBeri/radkit-revit/blob/master/.claude/rules/commands.md).
> Module identity/naming lives in [`module-naming.md`](module-naming.md). UI/threading rules live in
> [`.claude/rules/wpf.md`](https://github.com/primeBeri/radkit-revit/blob/master/.claude/rules/wpf.md).

## The two layers

A Revit command mixes two very different kinds of code:

- **Imperative shell** — talks to Revit: reads the active document and selection, pulls values off
  `Element`s, runs transactions, writes output. It can only run inside Revit. Don't unit-test it.
- **Functional core** — the actual decisions/calculations. If you keep it as pure `static` functions
  that take **plain data** (ids as `long`, doubles, strings, your own records) and return plain data,
  it runs in a headless xUnit process with zero Revit types. **This is what you test.**

`Document`, `Element`, `ElementId` and friends are native-backed — they cannot be constructed or
faked outside a running Revit process. So the way to get tests is **not** to fake Revit; it is to
push the decisions into a core that never touches Revit in the first place.

## What `RadKitCommandBase` gives you

Derive from `RadKitCommandBase` and override `Run`. Five members are ready when `Run` is called. All
are null-object-defaulted, so you never null-check them; outside the RAD·kit proxy they do nothing
(`Ui` answers every prompt as cancelled):

| Member | Type | Use it for |
|--------|------|-----------|
| `Output` | `IOutputChannel` | User-facing results, headers, element links |
| `Log` | `IRadKitLogger` | Structured logging (`Log.Info("…{Id}", id)`) |
| `Ui` | `IRadKitUiService` | Dialogs and forms: `Ui.Confirm(…)`, `Ui.SelectFromList(…)`, progress |
| `Services` | `IRadKitServiceProvider` | Other framework services (`Services.GetService<T>()`), the manifest, the data directory |
| `Context` | `IRevitCommandContext` | Document/selection handles + transaction runner |

`Context` **abstracts orchestration, not the model.** You still use concrete `Document` / `Element`
directly — the context just tells you *which* document, *what* is selected, and runs a *named*
transaction for you.

**Every module command runs under `TransactionMode.Manual`** (and `RegenerationOption.Manual`). Revit runs
RAD·kit's proxy command, which runs yours, so a `[Transaction]` or `[Regeneration]` attribute on your command has no
effect: don't add one. Open and commit transactions yourself, usually with `Context.RunTransaction`.

### `IRevitCommandContext` members

| Member | Use it for |
|--------|-----------|
| `HasActiveDocument` | Guard before touching the document; return `Result.Cancelled` if false |
| `ActiveDocument` / `ActiveUiDocument` | The concrete `Document` / `UIDocument` (null when nothing is open) |
| `SelectedIds` | An **immutable snapshot** of selected `ElementId`s — feed this to your pure core |
| `Selection` | The live `Selection` handle — only when you need to **change** the selection or pick |
| `RunTransaction(name, doc => …)` | Run model edits in one named undo-able transaction |
| `ModifierKeys` | The keys held as the button was clicked (`CommandModifierKeys`: Shift, Control, Alt), for a Shift-click variant |
| `UiApplication` | Escape hatch for anything not covered — re-couples you to Revit; avoid in testable code |

### `IRadKitUiService` members (`Ui`)

Use these instead of `TaskDialog` or WPF of your own. RAD·kit shows every dialog modal to Revit's window, and builds
all but the two pickers itself, themed to Revit's light or dark UI; the pickers are the standard Windows dialogs.
Every one runs on Revit's UI thread, inside `Run`. **A cancelled dialog returns `null`** (`false` for `Confirm`):
Cancel, Escape and the close box all cancel, so handle that path first.

| Member | Shows | Returns |
|--------|-------|---------|
| `Alert(message, title)` | A message with OK | Nothing |
| `Confirm(message, title, okText, cancelText)` | A message with two buttons | `true` for OK |
| `Choose(prompt, choices, title)` | One command link per choice, one click to choose | The chosen index |
| `AskForString` / `AskForNumber` / `AskForOneItem` | A text box / a slider / a one-pick list | The value |
| `SelectFromList(options)` and `SelectViews`/`SelectSheets`/`SelectLevels`/`SelectViewTemplates` | A filterable checklist | The chosen items |
| `PickFile(filter, title, initialDirectory)` | The Windows Open dialog, one existing file | Its full path |
| `PickFolder(title, initialDirectory)` | The Windows folder dialog | Its full path |
| `BeginProgress(title, max, …)` | A progress bar, optionally cancellable | A scope: `Step()`, `Cancelled` |

A choice is text, or a `UiChoice` with a dimmed detail line beneath it; plain strings convert, and a `string[]`
converts when spread: `[.. names]`. `PickFile`'s filter comes first and is the Windows file-dialog filter,
`"Excel workbooks (*.xlsx)|*.xlsx|All files (*.*)|*.*"`; to give only a title, name it: `PickFile(title: "Open
rooms")`. A start folder that is gone (an offline share, say) is ignored, so passing back a remembered folder is safe.
Asking in a Revit-free core keeps the whole exchange testable with `FakeRadKitUiService`, which rejects what RAD·kit
rejects:

```csharp
public static (int What, string Folder)? AskForExport(IRadKitUiService ui)
{
    var what = ui.Choose("Export what?", ["Sheets", new UiChoice("Views", "every view placed on a sheet")]);
    if (what is null)
        return null; // cancelled
    var folder = ui.PickFolder("Export to");
    return folder is null ? null : (what.Value, folder);
}
```

## The shape to follow

```csharp
public class CountSelectionCommand : RadKitCommandBase
{
    protected override Result Run(ExternalCommandData data)
    {
        // ── Shell: guard + extract primitives ───────────────────────────────
        if (!Context.HasActiveDocument)
        {
            Output.WriteLine("Open a document first.");
            return Result.Cancelled;
        }

        // Snapshot selection → plain longs. Nothing Revit-typed crosses into the core.
        var ids = Context.SelectedIds.Select(id => id.Value).ToList();

        // ── Core: pure decision, unit-tested headless ───────────────────────
        var summary = SelectionMath.Summarise(ids);   // static, POCO in/out

        // ── Shell: present + (optionally) write back ────────────────────────
        Output.WriteHeader("Selection");
        Output.WriteLine($"{summary.Total} selected, {summary.Distinct} distinct.");

        // Model edits go through one named transaction; the name shows in undo history.
        // Context.RunTransaction("Tag selection", doc => { /* … */ });

        return Result.Succeeded;
    }
}
```

The pure core and its headless test ship as a worked example in the test project:
`src/RadKit.Revit.SDK.Tests/Examples/SelectionMath.cs` + `SelectionMathTests.cs` — plain xUnit, no
`StaFact`, no Revit types.

## Rules of thumb

- **Guard with `HasActiveDocument`.** Reading `ActiveDocument` when nothing is open returns `null`;
  `RunTransaction` / `UiApplication` on the null-object context throw.
- **Read selection via `SelectedIds`, not `Selection`.** The snapshot is immutable and is exactly what
  your pure core wants. Use `Selection` only to *set* the selection or run an interactive pick.
- **All model edits go through `Context.RunTransaction(name, …)`.** It starts a named transaction,
  commits on success, and on an exception rolls back and re-throws so the framework can route the
  traceback to the Output window. Never swallow that exception, and never leave edits outside a
  transaction.
- **Choose how your output is shown with `output:` in `module.huml`**, not in code. By default a command that
  succeeds shows a toast: a small notice on Revit's frame with its first line, which opens the Output window
  at that output when clicked. Set `output: "window"` on the module, or on one button or dropdown item, when
  the user must read or act on the output (a report, element links to click). A command that throws, or
  returns `Result.Failed` after writing, always opens the window, and the user can turn toasts off with
  `always-open-output` in `config.huml` ([manifest reference](module-manifest.md#top-level-fields)).
- **Never transact from inside a dialog callback.** Gather the user's choice, close the dialog, *then*
  run the transaction (see the `IRadKitUiService` notes in `.claude/rules/ui-service.md`).
- **Keep `Document`/`Element` out of your core.** Project to `long`/`double`/`string`/records in the
  shell; let the core decide; apply the result back in the shell. That boundary is what makes the
  logic testable.
- **`UiApplication` is a last resort.** Anything you reach for there is, by definition, not
  headless-testable.

### Modifier keys (Shift-click)

`Context.ModifierKeys` says which modifier keys were held as the command's button was clicked: a flags value of
`CommandModifierKeys` (`None`, `Shift`, `Control`, `Alt`). It works the same for a pulldown's item and for a split
button's face and drop-down items. Use it as pyRevit uses Shift-click, for an alternative behaviour of the same command, such as adding to
the selection instead of replacing it:

```csharp
var mode = PickMode.From(Context.ModifierKeys);   // the core decides: Shift adds to the selection
```

- **Decide in the core.** Hand the `CommandModifierKeys` value to your pure core, which maps it to a mode. The enum loads
  without Revit, so that decision is tested headless; the context itself is not (*Testing with the fakes library*).
- **Test the whole command** in Revit as if Shift-clicked:
  `RevitCommandRunner.Run(cmd, uiApp, new CommandRunOptions { Context = new FakeRevitCommandContext { ModifierKeys = CommandModifierKeys.Shift } })`.
- **Prefer Shift and Ctrl.** Releasing Alt puts Revit's ribbon into key-tip mode. A Shift- or Ctrl-click of an add-in's ribbon
  button or a pulldown's item, and a Shift-click of a split button's face, run the command as a plain click does (smoke
  leg 351-1 on 2025, 2026 and 2027); so does a Shift-click of a split button's drop-down item (by hand, 2026).
- **There is no click during a Revit command.** While Wall or another command or edit mode runs, Revit disables add-in
  buttons, RAD·kit's included (*"When no other commands or edit modes are active in Revit, registered external commands
  are enabled"*, the Revit API guide's External Commands page); `IExternalCommandAvailability` can't override that.
- **Mark the button, and say so in the tooltip.** End the button's `text` with ` ●` (`text: "Pick ●"`), the dot pyRevit
  puts on its Shift-click buttons, and give the variant in the tooltip, e.g. *Shift-click to add to the selection*:
  nothing else shows the user the variant exists. Mark only the commands that read `ModifierKeys`; a headless test that
  compares the marked buttons in `module.huml` with those commands keeps the two in step.
- RAD·kit reads the keys before it does anything else for the command, so a first run, which loads it, still sees the
  click's keys, also when the user lets go of the key at once (leg 351-1). A command
  run another way sees the keys held at that moment: a Revit keyboard shortcut that includes Shift or Ctrl always reports
  them, and so may Repeat Last Command or a run started by another add-in or `PostCommand`.

A command that remembers a choice between runs, such as the last folder, keeps it in the module's settings:
`docs/conventions/module-settings.md`.

## Testing with the fakes library

`RadKit.Revit.SDK.Testing` ships fakes for the SDK abstractions so you can drive your core in xUnit:
`FakeRadKitUiService` (scriptable answers — `Confirm`, `AskForString`/`AskForNumber`/`Choose`/`PickFile`/
`PickFolder` queues with a default each, `SelectFromList` strategy), `FakeRadKitLogger`, `FakeProgressScope`, and `FakeRadKitServiceProvider`.
These are **headless-safe**: pass them to a Revit-free core that takes `IRadKitUiService` /
`IRadKitLogger` plus primitives (e.g. `bool hasActiveDocument`), and assert on the recorded calls and
the return value. Worked example: `src/RadKit.Revit.SDK.Tests/Examples/`.

`FakeOutputChannel` is headless-safe too (TASK-186): a core may take `IOutputChannel`, write text and
`WriteElementLink(long)`, and the test asserts on the fake's `Entries`. `FakeRevitCommandContext` is
**integration-tier only**: it constructs headless, but every member that names a Revit type (`ActiveDocument`,
`SelectedIds`, `RunTransaction`, the `Set*` helpers) runs only inside Revit. Keep `IRevitCommandContext` out of
your headless-tested core; pass primitives instead. The full headless-testing constraints are in
[`.claude/rules/testing.md`](https://github.com/primeBeri/radkit-revit/blob/master/.claude/rules/testing.md).

To test the imperative shell itself, run the command inside Revit with `RevitCommandRunner.Run`: it
initialises the command with these fakes, as the proxy would, and returns its result, message, output and
log. See [`integration-testing.md`](integration-testing.md) › *In-Revit tests in a module repository*. Worked
examples: the module template's `HelloCommandTests` (`dotnet new radkit-family`), and RAD·kit's own
[`CommandRunnerIntegrationTests`](https://github.com/primeBeri/radkit-revit/blob/master/src/RadKit.Revit.SDK.IntegrationTests/CommandRunnerIntegrationTests.cs),
which link an element through `Output` and drive a command through the context's `SetSelectedIds` and
`SetTransactionResult`.
