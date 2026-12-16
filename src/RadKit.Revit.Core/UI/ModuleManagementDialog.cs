using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Autodesk.Revit.UI;
using Material.Icons;
using RadKit.Revit.Core.Icons;
using RadKit.Revit.Core.Loader;
using Serilog;

// Constructed entirely in code — no XAML/InitializeComponent().
// WPF resolves pack URIs only for assemblies in the default ALC.
// RadKit.Revit.Core runs in the host ALC so XAML would technically work here,
// but code-only is the established pattern across this codebase (D-01).
namespace RadKit.Revit.Core.UI;

/// <summary>
/// Modal dialog listing all installed RAD·kit modules with state badges and
/// per-row action buttons (Reload, Disable/Enable, Open).
/// Must be shown via ShowDialog() on the Revit API thread — lifecycle methods
/// (ReloadModule, DisableModule, EnableModule) are called synchronously.
/// </summary>
internal sealed class ModuleManagementDialog : Window
{
    // -----------------------------------------------------------------------
    // Fields
    // -----------------------------------------------------------------------

    private readonly UIApplication _uiApp;

    /// <summary>
    /// Live snapshot of modules taken at construction time.
    /// The ModuleRecordState objects in this list are the same instances held by
    /// ModuleLoader — their State/ErrorMessage fields are updated in-place by
    /// lifecycle operations, so this list reflects current state after each action.
    /// </summary>
    private readonly List<ModuleRecordState> _modules;

    /// <summary>Container StackPanel holding all module row elements.</summary>
    private readonly StackPanel _rowsPanel = new();

    /// <summary>
    /// Per-row UI handles for in-place refresh (D-07).
    /// Stored so RefreshRow can update only the affected row without a full rebuild.
    /// </summary>
    private readonly List<(Guid Guid, TextBlock Badge, StackPanel ActionPanel, FrameworkElement Row, TextBlock NameVersion)> _rowControls = new();

    /// <summary>Re-entrance guard — prevents double-click and overlapping operations (D-06).</summary>
    private bool _operationInProgress;

    private enum SortMode { Name, State }
    private SortMode _sortMode = SortMode.Name;

    // -----------------------------------------------------------------------
    // Constructor
    // -----------------------------------------------------------------------

    public ModuleManagementDialog(UIApplication uiApp)
    {
        _uiApp = uiApp;
        _modules = App.Current!.ModuleLoader.Modules.ToList();

        // Window properties
        Title = "RAD·kit — Module Management";
        Width = 700;
        Height = 480;
        MinWidth = 500;
        MinHeight = 300;
        ResizeMode = ResizeMode.CanResizeWithGrip;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "RadBackgroundBrush");

        // Merge WPF-UI ControlsDictionary at window scope before any controls are constructed
        // so implicit styles are in place when controls enter the visual tree (split-scope pattern).
        // Safe here because this dialog has no plain ComboBox/TextBox — see .claude/rules/wpf.md.
        ThemeManager.ApplyWpfUiControls(this);

        // Outer border
        var border = new Border
        {
            Padding = new Thickness(16),
            BorderThickness = new Thickness(1),
        };
        border.SetResourceReference(Border.BorderBrushProperty, "RadBorderBrush");

        // DockPanel — sort bar at top, scroll area fills remainder
        var dock = new DockPanel();

        // Sort bar: wraps, so its buttons stay reachable at the window's minimum width
        var sortBar = new WrapPanel
        {
            Orientation = Orientation.Horizontal,
        };
        DockPanel.SetDock(sortBar, Dock.Top);

        // Icon buttons with tooltips (TASK-347): text took too much room. Each keeps its action's name for UI Automation.
        var sortByNameBtn = TopBarButton(MaterialIconKind.SortAlphabeticalAscending, "Sort by name",
            "Sort by name: list the modules by name", leftGap: 0);
        sortByNameBtn.Click += (_, _) =>
        {
            _sortMode = SortMode.Name;
            RebuildRows();
        };

        var sortByStateBtn = TopBarButton(MaterialIconKind.SortVariant, "Sort by state",
            "Sort by state: group the modules by their state", leftGap: 0);
        sortByStateBtn.Click += (_, _) =>
        {
            _sortMode = SortMode.State;
            RebuildRows();
        };

        // Install from file (TASK-168): a module zip from a local, UNC or downloaded location.
        var installBtn = TopBarButton(MaterialIconKind.FolderZipOutline, "Install from file…",
            "Install from file…: install a module from its zip file", leftGap: 16);
        installBtn.Click += (_, _) => InstallFromFile();

        // Available modules (TASK-174): what the configured sources offer that is not installed.
        var availableBtn = TopBarButton(MaterialIconKind.CloudDownloadOutline, "Available modules…",
            "Available modules…: install a module that your update sources offer", leftGap: 0);
        availableBtn.Click += (_, _) => InstallAvailable();

        // Reload all and Update all (TASK-346): the ribbon's Reload Modules and Update Modules, where modules are managed.
        var reloadAllBtn = TopBarButton(MaterialIconKind.Reload, "Reload all",
            "Reload all: unload every module, rescan the modules folder and load them again. Save your model first.", leftGap: 16);
        reloadAllBtn.Click += (_, _) => ReloadAll();

        var updateAllBtn = TopBarButton(MaterialIconKind.Update, "Update all…",
            "Update all…: open Update Modules with every available update ticked", leftGap: 0);
        updateAllBtn.Click += (_, _) => OpenUpdates(onlyModule: null);

        sortBar.Children.Add(sortByNameBtn);
        sortBar.Children.Add(sortByStateBtn);
        sortBar.Children.Add(installBtn);
        sortBar.Children.Add(availableBtn);
        sortBar.Children.Add(reloadAllBtn);
        sortBar.Children.Add(updateAllBtn);
        dock.Children.Add(sortBar);

        // Scroll area
        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = _rowsPanel,
        };
        dock.Children.Add(scroll);

        border.Child = dock;
        Content = border;

        RebuildRows();

        // Clear the delegate when the dialog is dismissed — prevents RefreshRow being called
        // on a disposed WPF window (T-11-04).
        Closed += (_, _) => { if (App.Current is not null) App.Current.OnModuleStateChanged = null; };

        // Subscribe to FSW-triggered reload notifications so the affected row auto-refreshes
        // without user interaction when developer mode fires a reload outside RunOperation (INT-04).
        App.Current!.OnModuleStateChanged = guid => RefreshRow(guid);
    }

    // -----------------------------------------------------------------------
    // RebuildRows — full list rebuild (used for sort changes and initial load)
    // -----------------------------------------------------------------------

    private void RebuildRows()
    {
        _rowsPanel.Children.Clear();
        _rowControls.Clear();

        // Sort modules according to current sort mode
        IEnumerable<ModuleRecordState> sorted = _sortMode == SortMode.Name
            ? _modules.OrderBy(r => r.Manifest?.Name ?? string.Empty,
                               StringComparer.OrdinalIgnoreCase)
            : _modules.OrderBy(r => (int)r.State);

        foreach (var record in sorted)
        {
            var (row, badge, actionPanel, nameVersion) = BuildModuleRow(record);

            // Guid may be default(Guid) for Error-state modules with null Manifest —
            // that is acceptable because their action buttons are all disabled and
            // RunOperation is never invoked for them (G-07).
            _rowControls.Add((record.Manifest?.Guid ?? Guid.Empty, badge, actionPanel, row, nameVersion));
            _rowsPanel.Children.Add(row);
        }
    }

    // -----------------------------------------------------------------------
    // BuildModuleRow — constructs a single module row
    // -----------------------------------------------------------------------

    /// <summary>The row model for <paramref name="record"/> (TASK-168 AC#7): every row text and enabled flag comes from it.</summary>
    private static ModuleRowModel ModelFor(ModuleRecordState record) =>
        ModuleRowModel.From(record,
            record.Manifest is { } manifest ? App.Current?.OfferedModuleVersions.GetValueOrDefault(manifest.Guid) : null,
            ownsGuid: App.Current?.ModuleLoader.OwnsGuid(record) ?? true);

    private (FrameworkElement Row, TextBlock Badge, StackPanel ActionPanel, TextBlock NameVersion) BuildModuleRow(ModuleRecordState record)
    {
        var model = ModelFor(record);
        var rowBorder = new Border
        {
            Padding = new Thickness(8, 6, 8, 6),
            BorderThickness = new Thickness(0, 0, 0, 1),
        };
        rowBorder.SetResourceReference(Border.BorderBrushProperty, "RadBorderBrush");

        var grid = new Grid();
        // Col 0: name/version — stretches
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        // Col 1: state badge — fixed 90px
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
        // Col 2: action buttons — auto
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        // -------------------------------------------------------------------
        // Col 0: name / version (with optional error message)
        // -------------------------------------------------------------------
        var nameVersionText = new TextBlock
        {
            Text = model.Title,
            FontWeight = FontWeights.SemiBold,
        };
        nameVersionText.SetResourceReference(TextBlock.ForegroundProperty, "RadForegroundBrush");

        var nameStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        nameStack.Children.Add(nameVersionText);
        AddDetailLines(nameStack, model);
        UIElement nameElement = nameStack;

        Grid.SetColumn(nameElement, 0);
        grid.Children.Add(nameElement);

        // -------------------------------------------------------------------
        // Col 1: state badge
        // -------------------------------------------------------------------
        var badge = new TextBlock
        {
            Text = model.StateText,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(4, 0, 4, 0),
        };
        ApplyStateBadge(badge, model.State);
        Grid.SetColumn(badge, 1);
        grid.Children.Add(badge);

        // -------------------------------------------------------------------
        // Col 2: action buttons
        // -------------------------------------------------------------------
        var actionPanel = BuildActionPanel(record, model);
        Grid.SetColumn(actionPanel, 2);
        grid.Children.Add(actionPanel);

        rowBorder.Child = grid;
        return (rowBorder, badge, actionPanel, nameVersionText);
    }

    /// <summary>The row's detail lines under its title, from the model: the offered update, the failure reason, the
    /// repair hint and the ribbon notes. Replaces any lines already there, so a refreshed row says what the model says now.</summary>
    private static void AddDetailLines(StackPanel nameStack, ModuleRowModel model)
    {
        while (nameStack.Children.Count > 1)
            nameStack.Children.RemoveAt(nameStack.Children.Count - 1);
        foreach (var detail in new[] { model.UpdateText, model.FailureReason, model.RepairHint, model.Notes })
        {
            if (detail is null)
                continue;
            var detailText = new TextBlock
            {
                Text = detail,
                FontSize = 10,
                TextWrapping = TextWrapping.Wrap,
            };
            detailText.SetResourceReference(TextBlock.ForegroundProperty, "RadDimmedForegroundBrush");
            nameStack.Children.Add(detailText);
        }
    }

    // -----------------------------------------------------------------------
    // ApplyStateBadge — sets the state badge foreground colour
    // -----------------------------------------------------------------------

    private static void ApplyStateBadge(TextBlock badge, ModuleState state)
    {
        switch (state)
        {
            // Theme keys, so each reads at 4.5:1 in both themes and repaints on a toggle (TASK-340).
            case ModuleState.Active:
                badge.SetResourceReference(TextBlock.ForegroundProperty, "RadSuccessTextBrush");
                break;

            case ModuleState.Error:
                badge.SetResourceReference(TextBlock.ForegroundProperty, "RadErrorTextBrush");
                break;

            case ModuleState.Disabled:
                // Greyed out via theme reference
                badge.SetResourceReference(TextBlock.ForegroundProperty, "RadDimmedForegroundBrush");
                break;

            default:
                badge.SetResourceReference(TextBlock.ForegroundProperty, "RadForegroundBrush");
                break;
        }
    }

    // -----------------------------------------------------------------------
    // BuildActionPanel — constructs the three action buttons for a module row
    // -----------------------------------------------------------------------

    private StackPanel BuildActionPanel(ModuleRecordState record, ModuleRowModel model)
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
        };

        // Reload when Active; Retry when in Error and a reload would retry it (TASK-105)
        var reloadBtn = RowButton(model.ReloadIcon, model.ReloadLabel, model.ReloadTooltip, Wpf.Ui.Controls.ControlAppearance.Info);
        reloadBtn.IsEnabled = model.CanReload;
        reloadBtn.Click += (_, _) =>
            RunOperation(() => App.Current!.ReloadModule(record.Manifest!.Guid, _uiApp), record.Manifest!.Guid);

        // Disable / Enable — an Error module can be disabled from the row that owns its GUID (TASK-290)
        var disableEnableBtn = RowButton(model.ToggleIcon, model.ToggleLabel, model.ToggleTooltip,
            Wpf.Ui.Controls.ControlAppearance.Caution);
        disableEnableBtn.IsEnabled = model.CanToggle;
        disableEnableBtn.Click += (_, _) =>
        {
            if (record.State == ModuleState.Disabled)
                RunOperation(() => App.Current!.EnableModule(record.Manifest!.Guid, _uiApp), record.Manifest!.Guid);
            else
                RunOperation(() => App.Current!.DisableModule(record.Manifest!.Guid), record.Manifest!.Guid);
        };

        // Open — always enabled; opens module folder in Explorer
        var openBtn = RowButton(MaterialIconKind.FolderOpenOutline, "Open", "Open: show this module's folder in Explorer",
            Wpf.Ui.Controls.ControlAppearance.Secondary);
        openBtn.IsEnabled = model.CanOpen;
        openBtn.Click += (_, _) => UiActionGuard.Run("Open module folder", () =>
        {
            // UseShellExecute = true is required on .NET 8 (G-01)
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{record.DirectoryPath}\"",
                UseShellExecute = true,
            });
        }, openBtn);

        // Update — only when the latest check offered a newer version (TASK-168 AC#9). Outside RunOperation: the
        // Updates flow holds App.IsOperationInProgress itself, and refuses while it is set.
        if (model.CanUpdate)
        {
            var updateBtn = RowButton(MaterialIconKind.ArrowUpCircleOutline, "Update", model.UpdateTooltip!,
                Wpf.Ui.Controls.ControlAppearance.Success); // never Primary: unreadable in Revit (wpf.md)
            updateBtn.Click += (_, _) => OpenUpdates(model.Guid);
            panel.Children.Add(updateBtn);
        }

        panel.Children.Add(reloadBtn);
        panel.Children.Add(disableEnableBtn);
        panel.Children.Add(openBtn);

        // Remove (TASK-171): every row, whatever its state, by its own folder. Danger, never Primary (wpf.md).
        var removeBtn = RowButton(MaterialIconKind.DeleteOutline, "Remove", "Remove: take this module out of this Revit year",
            Wpf.Ui.Controls.ControlAppearance.Danger);
        removeBtn.IsEnabled = model.CanRemove;
        removeBtn.Click += (_, _) => RemoveModule(record, model);
        panel.Children.Add(removeBtn);

        return panel;
    }

    /// <summary>A row's icon button (TASK-347): <see cref="DialogChrome.SetIcon"/> on the window-scope WPF-UI controls.</summary>
    private static Wpf.Ui.Controls.Button RowButton(
        MaterialIconKind icon, string name, string tooltip, Wpf.Ui.Controls.ControlAppearance appearance)
    {
        var button = new Wpf.Ui.Controls.Button { Margin = new Thickness(2, 0, 2, 0), Padding = new Thickness(6, 4, 6, 4) };
        DialogChrome.SetAppearance(button, appearance);
        DialogChrome.SetIcon(button, icon, name, tooltip);
        return button;
    }

    /// <summary>A top-bar icon button (TASK-347); <paramref name="leftGap"/> separates the groups.</summary>
    private static Wpf.Ui.Controls.Button TopBarButton(MaterialIconKind icon, string name, string tooltip, double leftGap)
    {
        var button = new Wpf.Ui.Controls.Button { Margin = new Thickness(leftGap, 0, 8, 8), Padding = new Thickness(8, 6, 8, 6) };
        DialogChrome.SetAppearance(button, Wpf.Ui.Controls.ControlAppearance.Secondary);
        DialogChrome.SetIcon(button, icon, name, tooltip);
        return button;
    }

    // -----------------------------------------------------------------------
    // RunOperation — executes a lifecycle operation with re-entrance guard
    //   and disables all action buttons during the operation (D-06, T-10-04/05)
    // -----------------------------------------------------------------------

    private void RunOperation(Action operation, Guid affectedGuid)
    {
        // Belt-and-suspenders double-click guard (T-10-04)
        if (_operationInProgress)
            return;

        _operationInProgress = true;
        App.Current!.IsOperationInProgress = true;

        // Disable all action panels before starting (D-06, T-10-05)
        foreach (var (_, _, actionPanel, _, _) in _rowControls)
            actionPanel.IsEnabled = false;

        try
        {
            // Synchronous — modal dialog runs on Revit API thread; no Dispatcher.Invoke needed.
            operation();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "ModuleManagementDialog: operation failed for module {Guid}", affectedGuid);
        }
        finally
        {
            // Refresh only the affected row (D-07)
            RefreshRow(affectedGuid);

            // Re-enable all action panels
            foreach (var (_, _, actionPanel, _, _) in _rowControls)
                actionPanel.IsEnabled = true;

            _operationInProgress = false;
            App.Current!.IsOperationInProgress = false;
        }
    }

    // -----------------------------------------------------------------------
    // InstallFromFile — picks a module zip and installs it (TASK-168)
    //   Outside RunOperation: the flow holds App.IsOperationInProgress itself, and refuses while it is set.
    // -----------------------------------------------------------------------

    private void InstallFromFile()
    {
        if (_operationInProgress)
            return;
        // decision-032: the machine config may turn it off. Said before the picker, so nothing is chosen in vain.
        if (App.Current is { } app && !Updates.UpdatePolicyText.InstallFromFileAllowed(app.Config))
        {
            TaskDialog.Show(Commands.InstallFromFileFlow.Title, Updates.UpdatePolicyText.InstallFromFileTurnedOff);
            return;
        }

        var picker = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Install a RAD·kit module",
            Filter = "Module zip (*.zip)|*.zip",
            CheckFileExists = true,
        };
        if (picker.ShowDialog(this) != true)
            return;

        _operationInProgress = true;
        try
        {
            var result = Commands.InstallFromFileFlow.Install(App.Current!, _uiApp, picker.FileName);
            TaskDialog.Show(Commands.InstallFromFileFlow.Title, result.Line);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "ModuleManagementDialog: Install from file failed");
            TaskDialog.Show(Commands.InstallFromFileFlow.Title, $"The install stopped: {ex.Message}");
        }
        finally
        {
            _operationInProgress = false;
            ReloadModules();
        }
    }

    private void InstallAvailable()
    {
        if (_operationInProgress)
            return;
        _operationInProgress = true;
        try
        {
            Commands.InstallAvailableFlow.Run(App.Current!, _uiApp, this);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "ModuleManagementDialog: Available modules failed");
            TaskDialog.Show(Commands.InstallAvailableFlow.Title, $"Available modules stopped: {ex.Message}");
        }
        finally
        {
            _operationInProgress = false;
            ReloadModules();
        }
    }

    /// <summary>
    /// Remove (TASK-171): asks first, then removes the row's own folder through <see cref="App.RemoveModule"/> inside
    /// <see cref="RunOperation"/>, writes the outcome to the Output window, and redraws the rows. The shared-settings
    /// check box (AC#3) is offered only when the module owns its GUID and id alone: a duplicate's id names another
    /// module's settings.
    /// </summary>
    private void RemoveModule(ModuleRecordState record, ModuleRowModel model)
    {
        if (_operationInProgress || App.Current is not { } app)
            return;
        var year = app.RunningRevitYear;
        var id = record.Manifest?.Id ?? string.Empty;
        var offerData = app.ModuleLoader.OwnsIdentity(record);
        var confirm = new TaskDialog(ModuleRemovalText.Title)
        {
            MainInstruction = ModuleRemovalText.Question(model.Title, year),
            MainContent = ModuleRemovalText.Explanation(year),
            CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No,
            DefaultButton = TaskDialogResult.No,
        };
        if (offerData)
            confirm.VerificationText = ModuleRemovalText.DeleteDataOption;
        if (confirm.Show() != TaskDialogResult.Yes)
            return;
        var deleteData = offerData && confirm.WasVerificationChecked();

        Updates.RemovalResult? result = null;
        string? dataProblem = null;
        RunOperation(() =>
        {
            result = app.RemoveModule(record.DirectoryPath);
            if (result.Outcome != Updates.RemovalOutcome.Refused && deleteData)
                dataProblem = app.DeleteModuleData(id);
        }, model.Guid);
        if (result is null)
            return; // RunOperation logged the exception

        var refused = result.Outcome == Updates.RemovalOutcome.Refused;
        var dataDirectory = offerData ? System.IO.Path.Combine(app.ModuleDataRoot, id) : null;
        var channel = new Output.CoreOutputChannel("Core", ModuleRemovalText.Title);
        channel.BeginCommand(ModuleRemovalText.Title);
        channel.WriteLine(ModuleRemovalText.Result(model.Title, result, deleteData, dataProblem, dataDirectory));
        channel.EndCommand(refused ? "Not removed." : "Removed.");

        if (!refused)
            _modules.Remove(record);
        RebuildRows(); // by record, not GUID: a duplicate's row shares its GUID with another
        if (refused)
            TaskDialog.Show(ModuleRemovalText.Title, $"{model.Title} was not removed: {result.Message}");
    }

    /// <summary>
    /// Opens the Updates window: with only <paramref name="onlyModule"/> checked, a row's Update (TASK-168 AC#9), or with
    /// every available update checked, Update all (TASK-346), as the ribbon's Update Modules opens it. The flow says when
    /// there is nothing to update or updates are turned off, and opens nothing then.
    /// </summary>
    private void OpenUpdates(Guid? onlyModule)
    {
        if (_operationInProgress)
            return;

        _operationInProgress = true;
        try
        {
            Commands.UpdateModulesFlow.Run(App.Current!, _uiApp, onlyModule);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "ModuleManagementDialog: Update failed for {Modules}", onlyModule?.ToString() ?? "every module");
        }
        finally
        {
            _operationInProgress = false;
            ReloadModules();
        }
    }

    /// <summary>
    /// Reload all (TASK-346): the ribbon's Reload Modules, which asks the user to save first. Holds
    /// <see cref="App.IsOperationInProgress"/> while it runs, as <see cref="RunOperation"/> does, then rebuilds every row:
    /// any module may have changed state, and the reload replaces them all.
    /// </summary>
    private void ReloadAll()
    {
        if (_operationInProgress || App.Current is not { } app)
            return;

        _operationInProgress = true;
        app.IsOperationInProgress = true;
        try
        {
            Commands.ReloadAllFlow.Run(app, _uiApp);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "ModuleManagementDialog: Reload all failed");
            TaskDialog.Show(Commands.ReloadAllFlow.Title, $"Reload all stopped: {ex.Message}");
        }
        finally
        {
            app.IsOperationInProgress = false;
            _operationInProgress = false;
            ReloadModules();
        }
    }

    /// <summary>Takes a fresh snapshot of the loader's modules and rebuilds every row: an operation outside
    /// <see cref="RunOperation"/> may have changed any of them.</summary>
    private void ReloadModules()
    {
        _modules.Clear();
        _modules.AddRange(App.Current!.ModuleLoader.SnapshotModules()); // the same records, so in-place refreshes still apply
        RebuildRows();
    }

    // -----------------------------------------------------------------------
    // RefreshRow — in-place update of a single row after an operation (D-07)
    // -----------------------------------------------------------------------

    private void RefreshRow(Guid moduleGuid)
    {
        // Find the row control entry for this module
        var entryIndex = _rowControls.FindIndex(e => e.Guid == moduleGuid);
        if (entryIndex < 0)
            return;

        var entry = _rowControls[entryIndex];

        // Find the corresponding ModuleRecordState in the snapshot list.
        // ModuleLoader mutates the record in-place — same object reference.
        var record = _modules.FirstOrDefault(r => r.Manifest?.Guid == moduleGuid);
        if (record is null)
            return;

        // Update name/version text, badge text and colour
        var model = ModelFor(record);
        entry.NameVersion.Text = model.Title;
        if (entry.NameVersion.Parent is StackPanel nameStack)
            AddDetailLines(nameStack, model);
        entry.Badge.Text = model.StateText;
        ApplyStateBadge(entry.Badge, model.State);

        // Rebuild the action panel buttons in-place (Disable↔Enable toggle state may change).
        // BuildActionPanel returns a StackPanel whose children have it as their logical parent.
        // We must detach them from that intermediate panel before adding to entry.ActionPanel —
        // WPF throws InvalidOperationException if you add an element that already has a logical parent.
        entry.ActionPanel.Children.Clear();
        var refreshedPanel = BuildActionPanel(record, model);
        var newButtons = refreshedPanel.Children.Cast<UIElement>().ToList();
        refreshedPanel.Children.Clear();
        foreach (var btn in newButtons)
            entry.ActionPanel.Children.Add(btn);
    }
}
