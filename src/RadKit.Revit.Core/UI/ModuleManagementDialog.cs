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
    /// Stored so RefreshRow can update only the affected row without a full rebuild. Each row keeps its own record, so
    /// a duplicate folder's row (same GUID) is never redrawn from the other's (TASK-300).
    /// </summary>
    private readonly List<(ModuleRecordState Record, TextBlock Badge, StackPanel ActionPanel, FrameworkElement Row, TextBlock NameVersion)> _rowControls = new();

    /// <summary>One operation at a time: refuses a double click or an overlapping operation (D-06), and greys the top bar
    /// and the rows' buttons out while one runs (TASK-368).</summary>
    private readonly ModuleManagementBusy _busy;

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

        // DockPanel — the top bar at the top, the scroll area fills the rest
        var dock = new DockPanel();

        // The top bar (TASK-366): the sorts on the left; Add, Reload all and Update all on the right.
        var topBar = ModuleManagementTopBar.Build(new ModuleManagementTopBar.Actions(
            SortByName: () => { _sortMode = SortMode.Name; RebuildRows(); },
            SortByState: () => { _sortMode = SortMode.State; RebuildRows(); },
            AddFromZipFile: InstallFromFile,
            AddFromSources: InstallAvailable,
            ReloadAll: ReloadAll,
            UpdateAll: () => OpenUpdates(onlyModule: null)));
        DockPanel.SetDock(topBar, Dock.Top);
        dock.Children.Add(topBar);
        _busy = new ModuleManagementBusy(topBar, () => _rowControls.Select(c => (UIElement)c.ActionPanel));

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
            _rowControls.Add((record, badge, actionPanel, row, nameVersion));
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
            RunOperation(() => App.Current!.ReloadModuleAt(record.DirectoryPath, _uiApp), record); // by folder (TASK-304)

        // Disable / Enable — an Error module can be disabled from the row that owns its GUID (TASK-290)
        var disableEnableBtn = RowButton(model.ToggleIcon, model.ToggleLabel, model.ToggleTooltip,
            Wpf.Ui.Controls.ControlAppearance.Caution, struck: model.ToggleIconStruck);
        disableEnableBtn.IsEnabled = model.CanToggle;
        disableEnableBtn.Click += (_, _) =>
        {
            if (record.State == ModuleState.Disabled)
                RunOperation(() => App.Current!.EnableModule(record.Manifest!.Guid, _uiApp), record);
            else
                RunOperation(() => App.Current!.DisableModule(record.Manifest!.Guid), record);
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
            var updateBtn = RowButton(ModuleManagementTopBar.UpdateIcon, "Update", model.UpdateTooltip!,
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
        MaterialIconKind icon, string name, string tooltip, Wpf.Ui.Controls.ControlAppearance appearance, bool struck = false)
    {
        var button = new Wpf.Ui.Controls.Button { Margin = new Thickness(2, 0, 2, 0), Padding = new Thickness(6, 4, 6, 4) };
        DialogChrome.SetAppearance(button, appearance);
        DialogChrome.SetIcon(button, icon, name, tooltip, struck);
        return button;
    }

    // -----------------------------------------------------------------------
    // RunOperation — executes a lifecycle operation with re-entrance guard
    //   and greys the window's buttons out during the operation (D-06, T-10-04/05, TASK-368)
    // -----------------------------------------------------------------------

    private void RunOperation(Action operation, ModuleRecordState affected)
    {
        // Belt-and-suspenders double-click guard (T-10-04); greys the top bar and every row out (D-06, T-10-05, TASK-368)
        if (!_busy.TryEnter())
            return;
        App.Current!.IsOperationInProgress = true;

        try
        {
            // Synchronous — modal dialog runs on Revit API thread; no Dispatcher.Invoke needed.
            operation();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "ModuleManagementDialog: operation failed for module {ModuleId}", affected.IdOrFolder);
        }
        finally
        {
            // Refresh only the affected rows (D-07), then enable the rows as they are now
            RefreshRows(affected);
            _busy.Exit();
            App.Current!.IsOperationInProgress = false;
        }
    }

    // -----------------------------------------------------------------------
    // InstallFromFile — picks a module zip and installs it (TASK-168)
    //   Outside RunOperation: the flow holds App.IsOperationInProgress itself, and refuses while it is set.
    // -----------------------------------------------------------------------

    private void InstallFromFile()
    {
        if (_busy.IsBusy)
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
        if (picker.ShowDialog(this) != true || !_busy.TryEnter())
            return;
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
            _busy.Exit();
            ReloadModules();
        }
    }

    private void InstallAvailable()
    {
        if (!_busy.TryEnter())
            return;
        try
        {
            Commands.InstallAvailableFlow.Run(App.Current!, _uiApp, this);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "ModuleManagementDialog: Available modules failed");
            TaskDialog.Show(Commands.InstallAvailableFlow.Title, $"The install stopped: {ex.Message}");
        }
        finally
        {
            _busy.Exit();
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
        if (_busy.IsBusy || App.Current is not { } app)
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
        // The question's dialog is owned by Revit's window, so this one stays clickable: grey it out meanwhile (TASK-368).
        if (!_busy.TryEnter())
            return;
        bool confirmed;
        try
        {
            confirmed = confirm.Show() == TaskDialogResult.Yes;
        }
        finally
        {
            _busy.Exit(); // RunOperation below holds it again
        }
        if (!confirmed)
            return;
        var deleteData = offerData && confirm.WasVerificationChecked();

        Updates.RemovalResult? result = null;
        string? dataProblem = null;
        RunOperation(() =>
        {
            result = app.RemoveModule(record.DirectoryPath);
            if (result.Outcome != Updates.RemovalOutcome.Refused && deleteData)
                dataProblem = app.DeleteModuleData(id);
        }, record);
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
    /// every available update checked, Update all (TASK-346), as the ribbon's Modules › Update all opens it. The flow says when
    /// there is nothing to update or updates are turned off, and opens nothing then.
    /// </summary>
    private void OpenUpdates(Guid? onlyModule)
    {
        if (!_busy.TryEnter())
            return;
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
            _busy.Exit();
            ReloadModules();
        }
    }

    /// <summary>
    /// Reload all (TASK-346): the ribbon's Modules › Reload all, which asks the user to save first. Holds
    /// <see cref="App.IsOperationInProgress"/> while it runs, as <see cref="RunOperation"/> does, then rebuilds every row:
    /// any module may have changed state, and the reload replaces them all.
    /// </summary>
    private void ReloadAll()
    {
        if (App.Current is not { } app || !_busy.TryEnter())
            return;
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
            _busy.Exit();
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

    /// <summary>Redraws every row that shows <paramref name="moduleGuid"/>, each from its own record (TASK-300): a
    /// duplicate folder shows the GUID twice. ModuleLoader mutates the records in place, so each is current.</summary>
    private void RefreshRow(Guid moduleGuid)
    {
        foreach (var index in ModuleRowModel.RowsShowing([.. _rowControls.Select(e => e.Record)], moduleGuid))
            RefreshRow(_rowControls[index]);
    }

    /// <summary>Redraws <paramref name="record"/>'s own row and every row showing its GUID: a record with no GUID (its
    /// module.huml never parsed, TASK-304) is shown by its own row only.</summary>
    private void RefreshRows(ModuleRecordState record)
    {
        var records = _rowControls.Select(e => e.Record).ToList();
        var rows = ModuleRowModel.RowsShowing(records, record.Manifest?.Guid ?? Guid.Empty).ToHashSet();
        rows.Add(records.FindIndex(r => ReferenceEquals(r, record)));
        foreach (var index in rows.Where(i => i >= 0).Order())
            RefreshRow(_rowControls[index]);
    }

    private void RefreshRow(
        (ModuleRecordState Record, TextBlock Badge, StackPanel ActionPanel, FrameworkElement Row, TextBlock NameVersion) entry)
    {
        var record = entry.Record;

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
