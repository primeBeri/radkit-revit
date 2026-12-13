using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RadKit.Revit.SDK;

namespace RadKit.Revit.SDK.Testing;

/// <summary>
/// In-memory <see cref="IOutputChannel"/> that records every write for assertion in a headless test.
/// Fully Revit-free: it implements the <see cref="long"/> <c>WriteElementLink</c>, and the <c>ElementId</c>
/// overload is the interface's default, which forwards here (TASK-186). A default member is reached only through the
/// interface: a test calling the <c>ElementId</c> overload writes <c>((IOutputChannel)fake).WriteElementLink(id)</c>.
/// </summary>
public sealed class FakeOutputChannel : IOutputChannel
{
    private readonly List<FakeOutputEntry> _entries = new();

    /// <summary>Every write recorded so far, in order. <see cref="Clear"/> empties this list (matching pane semantics).</summary>
    public IReadOnlyList<FakeOutputEntry> Entries => _entries;

    /// <summary>The concatenation of all <c>Write</c>/<c>WriteLine</c> text (each <c>WriteLine</c> terminated by a newline).</summary>
    public string Text => string.Concat(_entries
        .Where(e => e.Kind is FakeOutputKind.Write or FakeOutputKind.WriteLine)
        .Select(e => e.Kind == FakeOutputKind.WriteLine ? e.Text + Environment.NewLine : e.Text));

    /// <summary>The text of each <c>WriteLine</c> call, in order.</summary>
    public IReadOnlyList<string> Lines => _entries
        .Where(e => e.Kind == FakeOutputKind.WriteLine)
        .Select(e => e.Text)
        .ToList();

    /// <inheritdoc/>
    public void WriteLine(string message) => _entries.Add(new FakeOutputEntry(FakeOutputKind.WriteLine, message));
    /// <inheritdoc/>
    public void Write(string message) => _entries.Add(new FakeOutputEntry(FakeOutputKind.Write, message));
    /// <inheritdoc/>
    public void Clear() => _entries.Clear();
    /// <inheritdoc/>
    public void WriteHeader(string title) => _entries.Add(new FakeOutputEntry(FakeOutputKind.Header, title));
    /// <inheritdoc/>
    public void WriteSeparator() => _entries.Add(new FakeOutputEntry(FakeOutputKind.Separator, string.Empty));

    /// <inheritdoc/>
    public void WriteElementLink(long id, string? label = null)
        => _entries.Add(new FakeOutputEntry(FakeOutputKind.ElementLink,
            string.IsNullOrEmpty(label) ? id.ToString(CultureInfo.InvariantCulture) : label)
        { ElementIdValue = id });
}

/// <summary>The kind of a recorded <see cref="FakeOutputChannel"/> write.</summary>
public enum FakeOutputKind
{
    /// <summary>A <see cref="IOutputChannel.Write"/> call (no trailing newline).</summary>
    Write,
    /// <summary>A <see cref="IOutputChannel.WriteLine"/> call.</summary>
    WriteLine,
    /// <summary>A <see cref="IOutputChannel.WriteHeader"/> call.</summary>
    Header,
    /// <summary>A <see cref="IOutputChannel.WriteSeparator"/> call.</summary>
    Separator,
    /// <summary>A <c>WriteElementLink</c> call: <see cref="FakeOutputEntry.Text"/> is the label (or the id), <see cref="FakeOutputEntry.ElementIdValue"/> the id.</summary>
    ElementLink,
}

/// <summary>A single recorded <see cref="FakeOutputChannel"/> write.</summary>
public sealed record FakeOutputEntry(FakeOutputKind Kind, string Text)
{
    /// <summary>The element id value of an <see cref="FakeOutputKind.ElementLink"/> write; <see langword="null"/> for every other kind.</summary>
    public long? ElementIdValue { get; init; }
}
