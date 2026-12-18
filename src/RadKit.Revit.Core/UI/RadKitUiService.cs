using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Autodesk.Revit.DB;
using RadKit.Revit.SDK.Ui;

namespace RadKit.Revit.Core.UI;

/// <summary>
/// Core implementation of <see cref="IRadKitUiService"/> — builds and shows the themed RAD·kit
/// dialogs (PyRevit <c>forms.*</c> equivalents) on behalf of modules. Registered as a
/// process-wide singleton in <c>App.OnStartup</c> and resolved through
/// <see cref="RadKit.Revit.SDK.IRadKitServiceProvider.GetService{T}"/>.
/// </summary>
/// <remarks>
/// Every method must run on Revit's UI thread (inside <c>IExternalCommand.Execute</c>). Dialogs
/// are owned by the Revit main window and shown modally with <see cref="Window.ShowDialog"/>.
/// </remarks>
internal sealed class RadKitUiService : IRadKitUiService
{
    /// <summary>What <see cref="SelectFromList{T}"/> shows: the rows and the window's settings.</summary>
    internal sealed record ListRequest(SelectionListModel Model, string Title, string? Prompt, string ButtonText,
        bool MultiSelect, bool ShowFilter, string? GroupSelectorTitle, string? DefaultGroup);

    private readonly Func<ListRequest, IReadOnlyList<SelectionListModel.Row>?> _showList;

    public RadKitUiService() : this(showList: null) { }

    /// <summary>
    /// A service whose list dialogs go to <paramref name="showList"/> instead of the modal window, which returns the
    /// chosen rows or <see langword="null"/> for a cancel. The in-Revit tests read through it the rows the typed
    /// wrappers build from a real model (TASK-048).
    /// </summary>
    internal RadKitUiService(Func<ListRequest, IReadOnlyList<SelectionListModel.Row>?>? showList)
        => _showList = showList ?? ShowListWindow;

    /// <inheritdoc/>
    public IReadOnlyList<T>? SelectFromList<T>(SelectFromListOptions<T> options)
    {
        if (options is null) throw new ArgumentNullException(nameof(options));

        var rows = options.Items.Select(item => new SelectionListModel.Row(
            item!,
            options.DisplaySelector(item) ?? string.Empty,
            options.SubLabelSelector?.Invoke(item),
            options.IsPreChecked?.Invoke(item) ?? false,
            options.ElementIdSelector?.Invoke(item)?.Value,
            options.GroupSelector?.Invoke(item)));

        var chosen = _showList(new ListRequest(new SelectionListModel(rows), options.Title, options.Prompt,
            options.ButtonText, options.MultiSelect, options.ShowFilter, options.GroupSelectorTitle, options.DefaultGroup));
        return chosen?.Select(r => (T)r.Item).ToList();
    }

    private static IReadOnlyList<SelectionListModel.Row>? ShowListWindow(ListRequest request)
    {
        var window = new SelectFromListWindow(request.Model, request.Title, request.Prompt, request.ButtonText,
            request.MultiSelect, request.ShowFilter, request.GroupSelectorTitle, request.DefaultGroup);
        SetOwner(window);
        return DialogChrome.ShowModal(window) == true ? window.SelectedRows : null;
    }

    /// <inheritdoc/>
    public bool Confirm(string message, string title = "RAD·kit", string okText = "OK", string cancelText = "Cancel")
    {
        var window = new AlertWindow(message, title, okText, cancelText);
        SetOwner(window);
        return DialogChrome.ShowModal(window) == true;
    }

    /// <inheritdoc/>
    public void Alert(string message, string title = "RAD·kit")
    {
        var window = new AlertWindow(message, title, "OK", cancelText: null);
        SetOwner(window);
        DialogChrome.ShowModal(window);
    }

    /// <inheritdoc/>
    public string? AskForString(string prompt, string? initial = null, string title = "RAD·kit")
    {
        var box = DialogChrome.TextBox(initial);
        var window = new AskValueWindow(title, prompt, box);
        SetOwner(window);
        return DialogChrome.ShowModal(window) == true ? box.Text : null;
    }

    /// <inheritdoc/>
    public T? AskForOneItem<T>(IReadOnlyList<T> items, Func<T, string>? display = null,
        string title = "RAD·kit", string? prompt = null)
    {
        var result = SelectFromList(new SelectFromListOptions<T>
        {
            Items = items,
            DisplaySelector = display ?? (static x => x?.ToString() ?? string.Empty),
            Title = title,
            Prompt = prompt ?? "Select one item:",
            ButtonText = "OK",
            MultiSelect = false,
            ShowFilter = items.Count > 8,
        });
        return result is { Count: > 0 } ? result[0] : default;
    }

    // -----------------------------------------------------------------------
    // Typed wrappers (override the SDK default interface methods). Core enriches the
    // sub-labels with information it can compute from the Revit model (sheet number,
    // unit-formatted level elevation) — the SDK defaults are the Revit-free fallback.
    // -----------------------------------------------------------------------

    /// <inheritdoc/>
    public IReadOnlyList<View>? SelectViews(IReadOnlyList<View> views, string title = "Select Views",
        bool multiSelect = true, string? prompt = null)
        => SelectElements(views, title, multiSelect, prompt,
            v => v.Name, v => v.ViewType.ToString(), v => v.Id);

    /// <inheritdoc/>
    public IReadOnlyList<View>? SelectViewTemplates(IReadOnlyList<View> templates, string title = "Select View Templates",
        bool multiSelect = true, string? prompt = null)
        => SelectElements(templates, title, multiSelect, prompt,
            v => v.Name, subLabel: null, v => v.Id);

    /// <inheritdoc/>
    public IReadOnlyList<ViewSheet>? SelectSheets(IReadOnlyList<ViewSheet> sheets, string title = "Select Sheets",
        bool multiSelect = true, string? prompt = null)
        => SelectElements(sheets, title, multiSelect, prompt,
            s => $"{s.SheetNumber} — {s.Name}", subLabel: null, s => s.Id);

    /// <inheritdoc/>
    public IReadOnlyList<Level>? SelectLevels(IReadOnlyList<Level> levels, string title = "Select Levels",
        bool multiSelect = true, string? prompt = null)
        => SelectElements(levels, title, multiSelect, prompt,
            l => l.Name, FormatElevation, l => l.Id);

    /// <summary>Shared builder for the element-typed wrappers above.</summary>
    private IReadOnlyList<T>? SelectElements<T>(IReadOnlyList<T> items, string title, bool multiSelect, string? prompt,
        Func<T, string> display, Func<T, string?>? subLabel, Func<T, ElementId?> id)
        => SelectFromList(new SelectFromListOptions<T>
        {
            Items = items,
            Title = title,
            MultiSelect = multiSelect,
            Prompt = prompt,
            DisplaySelector = display,
            SubLabelSelector = subLabel,
            ElementIdSelector = id,
        });

    /// <summary>
    /// Formats a level's elevation in its own model's length display units: not the active document's, which may be
    /// another model or none (TASK-048). Falls back to the raw internal value (feet) if formatting fails.
    /// </summary>
    private static string? FormatElevation(Level level)
    {
        try
        {
            return UnitFormatUtils.Format(level.Document.GetUnits(), SpecTypeId.Length, level.Elevation, forEditing: false);
        }
        catch
        {
            // Fall through to the raw value below.
        }
        return level.Elevation.ToString("0.##", CultureInfo.InvariantCulture);
    }

    /// <inheritdoc/>
    public double? AskForNumber(double min, double max, double initial,
        string title = "RAD·kit", string? prompt = null)
    {
        var slider = new Slider
        {
            Minimum = min,
            Maximum = max,
            Value = Math.Clamp(initial, min, max),
            MinWidth = 260,
        };
        var valueLabel = DialogChrome.Text(slider.Value.ToString("0.##", CultureInfo.InvariantCulture), dimmed: true);
        valueLabel.Margin = new Thickness(0, 6, 0, 0);
        slider.ValueChanged += (_, _) =>
            valueLabel.Text = slider.Value.ToString("0.##", CultureInfo.InvariantCulture);

        var panel = new StackPanel();
        panel.Children.Add(slider);
        panel.Children.Add(valueLabel);

        var window = new AskValueWindow(title, prompt ?? "Choose a value:", panel);
        SetOwner(window);
        return DialogChrome.ShowModal(window) == true ? slider.Value : null;
    }

    /// <inheritdoc/>
    public int? Choose(string prompt, IReadOnlyList<UiChoice> choices, string title = "RAD·kit")
    {
        var window = new ChooseWindow(title, prompt, choices); // checks its arguments before building anything
        SetOwner(window);
        return DialogChrome.ShowModal(window) == true ? window.ChosenIndex : null;
    }

    // The Windows file dialogs are not themed; RevitWindowOwner.ShowModal makes them modal to Revit's frame, and
    // PickerFolder drops a start folder they would throw on.

    /// <inheritdoc/>
    public string? PickFile(string? filter = null, string title = "Open", string? initialDirectory = null)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Title = title, CheckFileExists = true, Multiselect = false };
        if (filter is not null)
            dialog.Filter = filter; // ArgumentException for a malformed filter, as documented
        if (PickerFolder.Usable(initialDirectory) is { } start)
            dialog.InitialDirectory = start;
        return RevitWindowOwner.ShowModal(dialog) == true ? dialog.FileName : null;
    }

    /// <inheritdoc/>
    public string? PickFolder(string title = "Select a folder", string? initialDirectory = null)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = title, Multiselect = false };
        if (PickerFolder.Usable(initialDirectory) is { } start)
            dialog.InitialDirectory = start;
        return RevitWindowOwner.ShowModal(dialog) == true ? dialog.FolderName : null;
    }

    /// <inheritdoc/>
    public IProgressScope BeginProgress(string title, int max, bool cancellable = false, bool indeterminate = false)
    {
        var window = new ProgressWindow(title, cancellable, indeterminate);
        SetOwner(window);
        window.Show(); // modeless — the command keeps running and drives the scope
        return new ProgressScope(window, max);
    }

    private static void SetOwner(Window window) => RevitWindowOwner.Apply(window);
}
