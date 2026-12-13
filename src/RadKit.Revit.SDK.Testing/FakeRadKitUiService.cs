using System;
using System.Collections.Generic;
using System.Linq;
using RadKit.Revit.SDK.Ui;

namespace RadKit.Revit.SDK.Testing;

/// <summary>
/// Scriptable, window-free <see cref="IRadKitUiService"/> for headless tests. Pre-set the result
/// properties / answer queues, then assert on <see cref="Calls"/> afterwards. Fully Revit-free.
/// </summary>
public sealed class FakeRadKitUiService : IRadKitUiService
{
    private readonly List<FakeUiCall> _calls = new();

    /// <summary>Every UI call made so far, in order.</summary>
    public IReadOnlyList<FakeUiCall> Calls => _calls;

    /// <summary>The value <see cref="Confirm"/> returns. Defaults to <see langword="true"/>.</summary>
    public bool ConfirmResult { get; set; } = true;

    /// <summary>How <see cref="SelectFromList{T}"/> resolves. Defaults to <see cref="SelectFromListBehaviour.Cancel"/> (returns null).</summary>
    public SelectFromListBehaviour SelectFromListBehaviour { get; set; } = SelectFromListBehaviour.Cancel;

    /// <summary>How <see cref="AskForOneItem{T}"/> resolves. Defaults to <see cref="AskItemBehaviour.Cancel"/>.</summary>
    public AskItemBehaviour AskForOneItemBehaviour { get; set; } = AskItemBehaviour.Cancel;

    /// <summary>Scripted answers for successive <see cref="AskForString"/> calls. When empty, <see cref="AskForStringDefault"/> is used.</summary>
    public Queue<string?> AskForStringResults { get; } = new();

    /// <summary>Fallback answer for <see cref="AskForString"/> once <see cref="AskForStringResults"/> is exhausted.</summary>
    public string? AskForStringDefault { get; set; }

    /// <summary>Scripted answers for successive <see cref="AskForNumber"/> calls. When empty, <see cref="AskForNumberDefault"/> is used.</summary>
    public Queue<double?> AskForNumberResults { get; } = new();

    /// <summary>Fallback answer for <see cref="AskForNumber"/> once <see cref="AskForNumberResults"/> is exhausted.</summary>
    public double? AskForNumberDefault { get; set; }

    /// <summary>Scripted answers for successive <see cref="Choose"/> calls: the chosen index, or <see langword="null"/> to
    /// cancel. When empty, <see cref="ChooseDefault"/> is used.</summary>
    public Queue<int?> ChooseResults { get; } = new();

    /// <summary>Fallback answer for <see cref="Choose"/> once <see cref="ChooseResults"/> is exhausted. Defaults to
    /// <see langword="null"/> (cancelled).</summary>
    public int? ChooseDefault { get; set; }

    /// <summary>Scripted answers for successive <see cref="PickFile"/> calls. When empty, <see cref="PickFileDefault"/> is used.</summary>
    public Queue<string?> PickFileResults { get; } = new();

    /// <summary>Fallback answer for <see cref="PickFile"/> once <see cref="PickFileResults"/> is exhausted. Defaults to
    /// <see langword="null"/> (cancelled).</summary>
    public string? PickFileDefault { get; set; }

    /// <summary>Scripted answers for successive <see cref="PickFolder"/> calls. When empty, <see cref="PickFolderDefault"/> is used.</summary>
    public Queue<string?> PickFolderResults { get; } = new();

    /// <summary>Fallback answer for <see cref="PickFolder"/> once <see cref="PickFolderResults"/> is exhausted. Defaults to
    /// <see langword="null"/> (cancelled).</summary>
    public string? PickFolderDefault { get; set; }

    /// <summary>The most recent scope returned by <see cref="BeginProgress"/>, if any.</summary>
    public FakeProgressScope? LastProgress { get; private set; }

    /// <inheritdoc/>
    public IReadOnlyList<T>? SelectFromList<T>(SelectFromListOptions<T> options)
    {
        _calls.Add(new FakeUiCall(nameof(SelectFromList), options.Title));
        return SelectFromListBehaviour switch
        {
            SelectFromListBehaviour.SelectNone => new List<T>(),
            // A single-select list answers with one row, as RAD·kit's does.
            SelectFromListBehaviour.SelectAll when !options.MultiSelect => options.Items.Take(1).ToList(),
            SelectFromListBehaviour.SelectAll => options.Items.ToList(),
            SelectFromListBehaviour.SelectFirst => options.Items.Count > 0 ? new List<T> { options.Items[0] } : new List<T>(),
            _ => null,
        };
    }

    /// <inheritdoc/>
    public bool Confirm(string message, string title = "RAD·kit", string okText = "OK", string cancelText = "Cancel")
    {
        _calls.Add(new FakeUiCall(nameof(Confirm), message));
        return ConfirmResult;
    }

    /// <inheritdoc/>
    public void Alert(string message, string title = "RAD·kit")
        => _calls.Add(new FakeUiCall(nameof(Alert), message));

    /// <inheritdoc/>
    public string? AskForString(string prompt, string? initial = null, string title = "RAD·kit")
    {
        _calls.Add(new FakeUiCall(nameof(AskForString), prompt));
        return AskForStringResults.Count > 0 ? AskForStringResults.Dequeue() : AskForStringDefault;
    }

    /// <inheritdoc/>
    public T? AskForOneItem<T>(IReadOnlyList<T> items, Func<T, string>? display = null, string title = "RAD·kit", string? prompt = null)
    {
        _calls.Add(new FakeUiCall(nameof(AskForOneItem), prompt ?? title));
        return AskForOneItemBehaviour switch
        {
            AskItemBehaviour.First => items.Count > 0 ? items[0] : default,
            AskItemBehaviour.Last => items.Count > 0 ? items[^1] : default,
            _ => default,
        };
    }

    /// <inheritdoc/>
    public double? AskForNumber(double min, double max, double initial, string title = "RAD·kit", string? prompt = null)
    {
        _calls.Add(new FakeUiCall(nameof(AskForNumber), prompt ?? title));
        return AskForNumberResults.Count > 0 ? AskForNumberResults.Dequeue() : AskForNumberDefault;
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Rejects what RAD·kit's service rejects (a null prompt or list, an empty list, a null choice or choice text), and
    /// throws <see cref="T:System.InvalidOperationException"/> when the scripted answer is not an index into
    /// <paramref name="choices"/>, so a test fails where Revit would.
    /// </remarks>
    public int? Choose(string prompt, IReadOnlyList<UiChoice> choices, string title = "RAD·kit")
    {
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(choices);
        if (choices.Count == 0)
            throw new ArgumentException("Choose needs at least one choice.", nameof(choices));
        for (var i = 0; i < choices.Count; i++)
            if (choices[i]?.Text is null)
                throw new ArgumentException($"Choice {i} is null or has no text.", nameof(choices));

        _calls.Add(new FakeUiCall(nameof(Choose), prompt));
        var answer = ChooseResults.Count > 0 ? ChooseResults.Dequeue() : ChooseDefault;
        if (answer is { } index && (index < 0 || index >= choices.Count))
            throw new InvalidOperationException(
                $"The scripted Choose answer {index} is not an index into the {choices.Count} choices offered.");
        return answer;
    }

    /// <inheritdoc/>
    /// <remarks>Rejects a filter RAD·kit's service rejects (an odd number of <c>|</c>-separated parts, such as a
    /// title passed where the filter goes), so a test fails where Revit would.</remarks>
    public string? PickFile(string? filter = null, string title = "Open", string? initialDirectory = null)
    {
        if (!string.IsNullOrEmpty(filter) && filter.Split('|').Length % 2 == 1)
            throw new ArgumentException(
                $"'{filter}' is not a file-dialog filter: pairs of a label and patterns, separated by '|'.", nameof(filter));
        _calls.Add(new FakeUiCall(nameof(PickFile), title));
        return PickFileResults.Count > 0 ? PickFileResults.Dequeue() : PickFileDefault;
    }

    /// <inheritdoc/>
    public string? PickFolder(string title = "Select a folder", string? initialDirectory = null)
    {
        _calls.Add(new FakeUiCall(nameof(PickFolder), title));
        return PickFolderResults.Count > 0 ? PickFolderResults.Dequeue() : PickFolderDefault;
    }

    /// <inheritdoc/>
    public IProgressScope BeginProgress(string title, int max, bool cancellable = false, bool indeterminate = false)
    {
        _calls.Add(new FakeUiCall(nameof(BeginProgress), title));
        return LastProgress = new FakeProgressScope(max);
    }
}

/// <summary>How <see cref="FakeRadKitUiService.SelectFromList{T}"/> resolves in a test.</summary>
public enum SelectFromListBehaviour
{
    /// <summary>Return <see langword="null"/> (user cancelled).</summary>
    Cancel,
    /// <summary>Return an empty list (confirmed with nothing checked).</summary>
    SelectNone,
    /// <summary>Return every item.</summary>
    SelectAll,
    /// <summary>Return only the first item.</summary>
    SelectFirst,
}

/// <summary>How <see cref="FakeRadKitUiService.AskForOneItem{T}"/> resolves in a test.</summary>
public enum AskItemBehaviour
{
    /// <summary>Return <see langword="default"/> (user cancelled).</summary>
    Cancel,
    /// <summary>Return the first item.</summary>
    First,
    /// <summary>Return the last item.</summary>
    Last,
}

/// <summary>A single recorded <see cref="FakeRadKitUiService"/> call: the method name and a salient argument (message/prompt/title).</summary>
public sealed record FakeUiCall(string Method, string? Detail);
