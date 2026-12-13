using System;
using System.Collections.Generic;

namespace RadKit.Revit.SDK.Ui;

/// <summary>
/// No-op <see cref="IRadKitUiService"/>: what <see cref="RadKitCommandBase.Ui"/> returns when no UI service
/// is available, as when a command runs outside the RAD·kit proxy (TASK-185). It shows nothing and answers
/// every prompt as if the user cancelled it, the path a command must handle anyway.
/// </summary>
/// <remarks>
/// <see cref="Confirm"/> returns <see langword="false"/>; the <c>Ask*</c> and <c>Select*</c> methods, and
/// <see cref="IRadKitUiService.Choose"/>, <see cref="IRadKitUiService.PickFile"/> and
/// <see cref="IRadKitUiService.PickFolder"/> (their interface defaults), return <see langword="null"/>;
/// <see cref="Alert"/> does nothing; <see cref="BeginProgress"/> returns a scope that counts nothing and is never
/// cancelled. Use <see cref="Instance"/>.
/// </remarks>
public sealed class NullRadKitUiService : IRadKitUiService
{
    /// <summary>Gets the shared singleton <see cref="NullRadKitUiService"/> instance.</summary>
    public static readonly NullRadKitUiService Instance = new();

    private NullRadKitUiService() { }

    /// <inheritdoc/>
    public IReadOnlyList<T>? SelectFromList<T>(SelectFromListOptions<T> options) => null;

    /// <inheritdoc/>
    public bool Confirm(string message, string title = "RAD·kit", string okText = "OK", string cancelText = "Cancel")
        => false;

    /// <inheritdoc/>
    public void Alert(string message, string title = "RAD·kit") { }

    /// <inheritdoc/>
    public string? AskForString(string prompt, string? initial = null, string title = "RAD·kit") => null;

    /// <inheritdoc/>
    public T? AskForOneItem<T>(IReadOnlyList<T> items, Func<T, string>? display = null, string title = "RAD·kit",
        string? prompt = null) => default;

    /// <inheritdoc/>
    public double? AskForNumber(double min, double max, double initial, string title = "RAD·kit", string? prompt = null)
        => null;

    /// <inheritdoc/>
    public IProgressScope BeginProgress(string title, int max, bool cancellable = false, bool indeterminate = false)
        => new NullProgressScope(max);

    private sealed class NullProgressScope(int maximum) : IProgressScope
    {
        public int Maximum { get; } = maximum;
        public bool Cancelled => false;
        public void Step() { }
        public void Report(int value) { }
        public void Dispose() { }
    }
}
