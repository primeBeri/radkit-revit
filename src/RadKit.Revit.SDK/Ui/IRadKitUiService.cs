using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace RadKit.Revit.SDK.Ui;

/// <summary>
/// Reusable, themed UI components provided by RAD·kit Core and callable from modules —
/// the rough equivalent of PyRevit's <c>forms.*</c> helpers. A module reaches this service
/// via <see cref="IRadKitServiceProvider.GetService{T}"/> (or
/// <see cref="RadKitCommandBase.Services"/> inside a command).
/// </summary>
/// <remarks>
/// The dialogs are built and shown by Core (in the default <c>AssemblyLoadContext</c>), so
/// modules do not need to construct any WPF themselves — sidestepping the collectible-ALC
/// pack-URI limitation that forces module windows to be code-only. Every method must be
/// called on Revit's UI thread (i.e. from within <see cref="Autodesk.Revit.UI.IExternalCommand.Execute"/>).
/// </remarks>
public interface IRadKitUiService
{
    /// <summary>
    /// Shows a themed checkbox-list picker (PyRevit <c>forms.SelectFromList</c> equivalent).
    /// </summary>
    /// <typeparam name="T">The type of item being selected.</typeparam>
    /// <param name="options">Items, display/label selectors, and dialog options.</param>
    /// <returns>
    /// The chosen items, or <see langword="null"/> if the user cancelled or closed the dialog.
    /// An empty (non-null) list means the user confirmed with nothing selected.
    /// </returns>
    IReadOnlyList<T>? SelectFromList<T>(SelectFromListOptions<T> options);

    /// <summary>Shows a themed confirmation dialog with a confirm and a cancel button.</summary>
    /// <param name="message">The message body.</param>
    /// <param name="title">The window title.</param>
    /// <param name="okText">Text of the confirm button.</param>
    /// <param name="cancelText">Text of the cancel button.</param>
    /// <returns><see langword="true"/> if the user clicked the confirm button; otherwise <see langword="false"/>.</returns>
    bool Confirm(string message, string title = "RAD·kit", string okText = "OK", string cancelText = "Cancel");

    /// <summary>Shows a themed information dialog with a single dismiss button.</summary>
    /// <param name="message">The message body.</param>
    /// <param name="title">The window title.</param>
    void Alert(string message, string title = "RAD·kit");

    /// <summary>Prompts for a single line of text.</summary>
    /// <param name="prompt">The prompt shown above the input box.</param>
    /// <param name="initial">Optional initial text.</param>
    /// <param name="title">The window title.</param>
    /// <returns>The entered string, or <see langword="null"/> if cancelled.</returns>
    string? AskForString(string prompt, string? initial = null, string title = "RAD·kit");

    /// <summary>Prompts the user to choose exactly one item from a drop-down.</summary>
    /// <typeparam name="T">The type of item being selected.</typeparam>
    /// <param name="items">The items to choose from.</param>
    /// <param name="display">Optional label selector; defaults to <see cref="object.ToString"/>.</param>
    /// <param name="title">The window title.</param>
    /// <param name="prompt">Optional prompt shown above the drop-down.</param>
    /// <returns>The chosen item, or <see langword="default"/> if cancelled.</returns>
    T? AskForOneItem<T>(IReadOnlyList<T> items, Func<T, string>? display = null, string title = "RAD·kit", string? prompt = null);

    /// <summary>Prompts for a number via a slider bounded by <paramref name="min"/> and <paramref name="max"/>.</summary>
    /// <param name="min">The minimum selectable value.</param>
    /// <param name="max">The maximum selectable value.</param>
    /// <param name="initial">The initial value.</param>
    /// <param name="title">The window title.</param>
    /// <param name="prompt">Optional prompt shown above the slider.</param>
    /// <returns>The chosen value, or <see langword="null"/> if cancelled.</returns>
    double? AskForNumber(double min, double max, double initial, string title = "RAD·kit", string? prompt = null);

    /// <summary>
    /// Opens a progress window and returns a scope to drive it. Wrap your work loop in a
    /// <c>using</c> block; dispose closes the window.
    /// </summary>
    /// <param name="title">The window title / caption.</param>
    /// <param name="max">The maximum progress value (the number of work items).</param>
    /// <param name="cancellable">When <see langword="true"/>, shows a Cancel button that sets <see cref="IProgressScope.Cancelled"/>.</param>
    /// <param name="indeterminate">When <see langword="true"/>, shows an animated indeterminate bar instead of percentage progress.</param>
    /// <returns>A live <see cref="IProgressScope"/>.</returns>
    IProgressScope BeginProgress(string title, int max, bool cancellable = false, bool indeterminate = false);

    // -----------------------------------------------------------------------
    // Choosers and pickers (TASK-087; pyRevit CommandSwitchWindow, pick_file, pick_folder).
    //
    // Default interface members that answer "cancelled": an implementer written before them keeps compiling and
    // loading (docs/conventions/compatibility.md, Interface growth). RAD·kit's own service shows the dialogs.
    // -----------------------------------------------------------------------

    /// <summary>
    /// Shows <paramref name="choices"/> as command links under <paramref name="prompt"/>, one click to choose
    /// (pyRevit <c>CommandSwitchWindow</c> equivalent). A string converts to a <see cref="UiChoice"/>, so
    /// <c>Ui.Choose("Export what?", ["Sheets", new("Views", "every view on the sheets")])</c> works.
    /// </summary>
    /// <param name="prompt">The question shown above the links.</param>
    /// <param name="choices">The links, in order. RAD·kit's service rejects an empty list, a null choice and a choice
    /// with null text.</param>
    /// <param name="title">The window title.</param>
    /// <returns>
    /// The index of the chosen link in <paramref name="choices"/>, or <see langword="null"/> if the user cancelled
    /// (Cancel, Escape or closing the window). An implementer that does not override this returns
    /// <see langword="null"/>.
    /// </returns>
    /// <exception cref="T:System.ArgumentNullException"><paramref name="prompt"/> or <paramref name="choices"/> is null
    /// (RAD·kit's service).</exception>
    /// <exception cref="T:System.ArgumentException"><paramref name="choices"/> is empty, or holds a null choice or a
    /// choice with null text (RAD·kit's service).</exception>
    /// <remarks>Call on Revit's UI thread, inside a command, like every member here.</remarks>
    int? Choose(string prompt, IReadOnlyList<UiChoice> choices, string title = "RAD·kit") => null;

    /// <summary>
    /// Shows the Windows Open dialog for one existing file (pyRevit <c>forms.pick_file</c> equivalent), modal to
    /// Revit's window. The filter comes first: <c>PickFile("Open rooms")</c> passes a title where the filter goes, and
    /// throws; name it, <c>PickFile(title: "Open rooms")</c>.
    /// </summary>
    /// <param name="filter">
    /// The Windows file-dialog filter: pairs of a label and patterns, separated by <c>|</c>, such as
    /// <c>"Excel workbooks (*.xlsx)|*.xlsx|All files (*.*)|*.*"</c>. <see langword="null"/> shows every file.
    /// </param>
    /// <param name="title">The dialog title.</param>
    /// <param name="initialDirectory">The folder the dialog opens in. <see langword="null"/>, or a folder that is not a
    /// full path to an existing folder (an offline share, say), lets Windows choose.</param>
    /// <returns>
    /// The full path of the chosen file, or <see langword="null"/> if the user cancelled. An implementer that does
    /// not override this returns <see langword="null"/>.
    /// </returns>
    /// <exception cref="T:System.ArgumentException"><paramref name="filter"/> is not in the form above (RAD·kit's service).</exception>
    /// <remarks>Call on Revit's UI thread, inside a command, like every member here.</remarks>
    string? PickFile(string? filter = null, string title = "Open", string? initialDirectory = null) => null;

    /// <summary>Shows the Windows folder dialog (pyRevit <c>forms.pick_folder</c> equivalent), modal to Revit's window.</summary>
    /// <param name="title">The dialog title.</param>
    /// <param name="initialDirectory">The folder the dialog opens in. <see langword="null"/>, or a folder that is not a
    /// full path to an existing folder (an offline share, say), lets Windows choose.</param>
    /// <returns>
    /// The full path of the chosen folder, or <see langword="null"/> if the user cancelled. An implementer that does
    /// not override this returns <see langword="null"/>.
    /// </returns>
    /// <remarks>Call on Revit's UI thread, inside a command, like every member here.</remarks>
    string? PickFolder(string title = "Select a folder", string? initialDirectory = null) => null;

    // -----------------------------------------------------------------------
    // Typed convenience wrappers (PyRevit forms.select_views / select_sheets / …).
    //
    // These are default interface methods, not abstract members, deliberately: an abstract
    // member naming Autodesk.Revit.DB.View / ViewSheet / Level would force every implementer
    // — including the "Fully Revit-free" FakeRadKitUiService — to declare a Revit-typed
    // signature, which makes the fake un-constructable in the headless test runner (see
    // .claude/rules/testing.md). As DIMs they live in this SDK assembly and the fake inherits
    // them unchanged; Core's RadKitUiService overrides them to enrich the sub-labels.
    // -----------------------------------------------------------------------

    /// <summary>Shows a picker over the supplied <see cref="Autodesk.Revit.DB.View"/>s.</summary>
    /// <param name="views">The views to choose from.</param>
    /// <param name="title">The window title.</param>
    /// <param name="multiSelect">When <see langword="true"/> (default), allows multiple selection.</param>
    /// <param name="prompt">Optional prompt shown above the list.</param>
    /// <returns>The chosen views, or <see langword="null"/> if cancelled.</returns>
    IReadOnlyList<View>? SelectViews(IReadOnlyList<View> views, string title = "Select Views",
        bool multiSelect = true, string? prompt = null)
        => SelectFromList(new SelectFromListOptions<View>
        {
            Items = views,
            Title = title,
            MultiSelect = multiSelect,
            Prompt = prompt,
            DisplaySelector = v => v.Name,
            SubLabelSelector = v => v.ViewType.ToString(),
            ElementIdSelector = v => v.Id,
        });

    /// <summary>Shows a picker over the supplied view templates (<see cref="Autodesk.Revit.DB.View"/>s where <c>IsTemplate</c> is true).</summary>
    /// <param name="templates">The view templates to choose from.</param>
    /// <param name="title">The window title.</param>
    /// <param name="multiSelect">When <see langword="true"/> (default), allows multiple selection.</param>
    /// <param name="prompt">Optional prompt shown above the list.</param>
    /// <returns>The chosen view templates, or <see langword="null"/> if cancelled.</returns>
    IReadOnlyList<View>? SelectViewTemplates(IReadOnlyList<View> templates, string title = "Select View Templates",
        bool multiSelect = true, string? prompt = null)
        => SelectFromList(new SelectFromListOptions<View>
        {
            Items = templates,
            Title = title,
            MultiSelect = multiSelect,
            Prompt = prompt,
            DisplaySelector = v => v.Name,
            ElementIdSelector = v => v.Id,
        });

    /// <summary>Shows a picker over the supplied <see cref="Autodesk.Revit.DB.ViewSheet"/>s.</summary>
    /// <param name="sheets">The sheets to choose from.</param>
    /// <param name="title">The window title.</param>
    /// <param name="multiSelect">When <see langword="true"/> (default), allows multiple selection.</param>
    /// <param name="prompt">Optional prompt shown above the list.</param>
    /// <returns>The chosen sheets, or <see langword="null"/> if cancelled.</returns>
    IReadOnlyList<ViewSheet>? SelectSheets(IReadOnlyList<ViewSheet> sheets, string title = "Select Sheets",
        bool multiSelect = true, string? prompt = null)
        => SelectFromList(new SelectFromListOptions<ViewSheet>
        {
            Items = sheets,
            Title = title,
            MultiSelect = multiSelect,
            Prompt = prompt,
            DisplaySelector = s => s.Name,
            SubLabelSelector = s => s.SheetNumber,
            ElementIdSelector = s => s.Id,
        });

    /// <summary>Shows a picker over the supplied <see cref="Autodesk.Revit.DB.Level"/>s.</summary>
    /// <param name="levels">The levels to choose from.</param>
    /// <param name="title">The window title.</param>
    /// <param name="multiSelect">When <see langword="true"/> (default), allows multiple selection.</param>
    /// <param name="prompt">Optional prompt shown above the list.</param>
    /// <returns>The chosen levels, or <see langword="null"/> if cancelled.</returns>
    IReadOnlyList<Level>? SelectLevels(IReadOnlyList<Level> levels, string title = "Select Levels",
        bool multiSelect = true, string? prompt = null)
        => SelectFromList(new SelectFromListOptions<Level>
        {
            Items = levels,
            Title = title,
            MultiSelect = multiSelect,
            Prompt = prompt,
            DisplaySelector = l => l.Name,
            ElementIdSelector = l => l.Id,
        });
}
