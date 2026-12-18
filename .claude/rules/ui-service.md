---
paths:
  - "**/Ui/**"
  - "**/UI/RadKitUiService.cs"
  - "**/UI/SelectFromList*.cs"
  - "**/UI/SelectionListModel.cs"
  - "**/UI/FuzzyFilter.cs"
  - "**/UI/Progress*.cs"
  - "**/UI/AlertWindow.cs"
  - "**/UI/AskValueWindow.cs"
  - "**/UI/ChooseWindow.cs"
  - "**/UI/PickerFolder.cs"
  - "**/UI/RevitWindowOwner.cs"
  - "**/FakeRadKitUiService.cs"
  - "**/Services/**"
---

# Core-provided module dialogs — `IRadKitUiService`

Modules reach Core's `SelectFromList`/`Alert`/`Confirm`/`Choose`/`AskFor*`/`PickFile`/`PickFolder`/progress dialogs through the SDK
interface `IRadKitUiService` (`RadKitCommandBase.Ui`, or `Services.GetService<IRadKitUiService>()`); the window is built and
shown by Core in the Default ALC, which is why it is exempt from the module code-only rule. Theming
is WPF-UI at window scope, with compact list check boxes (`wpf.md`). Background: `.claude/history/rules/wpf.md`.

## Contract (SDK `Ui/`)

- Keep `System.Windows.*` out of SDK signatures — only BCL/POCO/`Autodesk.Revit.DB` types; WPF lives
  in Core.
- Revit-typed helpers (`SelectViews`/`SelectViewTemplates`/`SelectSheets`/`SelectLevels`) must be
  **default interface methods**, never abstract members — an abstract Revit-typed member would force
  the Revit-free `FakeRadKitUiService` to declare it and become un-constructable headless
  (`testing.md`). Core's `RadKitUiService` overrides them for richer sub-labels.
- Core must never name the caller's `T`: `SelectFromList<T>` holds items as opaque `object` and only
  invokes caller delegates, so a module-private `T` doesn't pin the collectible ALC.

## Behaviour

- Show every dialog modally through `DialogChrome.ShowModal`, never bare `ShowDialog()`, owned by Revit's main window
  handle. `ShowModal` closes a window whose frame faulted; left open, it throws again on Revit's dispatcher and ends
  Revit (TASK-393; `DialogChromeModalTests` enforces it). Gather the result, close the dialog, **then** transact —
  never run a Revit transaction from a dialog handler.
- Show a `Microsoft.Win32` file or folder dialog through `RevitWindowOwner.ShowModal`, never bare `ShowDialog()`:
  a common dialog disables only its owner, so `ShowModal` disables every window on the thread, as WPF does.
- Pass a picker's start folder through `PickerFolder.Usable`: Windows throws for some unusable folders.
- New `IRadKitUiService` members are default interface members answering "cancelled" (`InterfaceGrowthTests`);
  `FakeRadKitUiService` must reject what Core rejects, so a module's test fails where Revit would.
- `ProgressScope.Step/Report` must pump the dispatcher
  (`Dispatcher.Invoke(() => {}, DispatcherPriority.Background)`) — the command blocks the UI thread,
  so without it the bar never repaints and Cancel never registers.
- Keep filter/grouping logic in the WPF-free `SelectionListModel` + `FuzzyFilter`
  (`SelectionListModelTests`); the window only renders it.
- Select the group drop-down by **index** (0 = "All" → null filter), never by text — a real group can
  be named "All".
- `SelectFromList` rows are hand-rolled `CheckBox`/`Border` rows, built as they come into view in a virtualising list and
  bound to `Row`; don't swap in a `DataGrid`, build every row up front, or give a row's button a WPF-UI dictionary
  of its own (the window holds the one): 2,000 rows took 21 s to open (TASK-193, `SelectFromListWindowTests`).
- A Locate button must cancel the dialog and go through `RevitElementSelection.SelectAndShow`
  (`wpf.md` › ExternalEvent rule).
- The Revit-typed wrappers cannot be tested headless — verify them manually in Revit.
