using System;
using System.Collections.Generic;
using RadKit.Revit.SDK;

namespace RadKit.Revit.SDK.Testing;

/// <summary>
/// In-memory <see cref="IRadKitLogger"/> that records every call for assertion in a headless test.
/// Fully Revit-free — safe to use in the headless runner.
/// </summary>
public sealed class FakeRadKitLogger : IRadKitLogger
{
    private readonly List<FakeLogEntry> _entries = new();

    /// <summary>
    /// The lowest level <see cref="IsEnabled"/> reports as written; <see cref="RadKitLogLevel.Verbose"/> (every level)
    /// by default. Set it to test a core's branch for a quieter log. Every call is still recorded, whatever its level.
    /// </summary>
    public RadKitLogLevel MinimumLevel { get; set; } = RadKitLogLevel.Verbose;

    /// <summary>True when <paramref name="level"/> is at or above <see cref="MinimumLevel"/>.</summary>
    public bool IsEnabled(RadKitLogLevel level) => level >= MinimumLevel;

    /// <summary>Every log call made so far, in order.</summary>
    public IReadOnlyList<FakeLogEntry> Entries => _entries;

    /// <inheritdoc/>
    public void Trace(string message, params object[] args) => Add(RadKitLogLevel.Verbose, null, message, args);
    /// <inheritdoc/>
    public void Debug(string message, params object[] args) => Add(RadKitLogLevel.Debug, null, message, args);
    /// <inheritdoc/>
    public void Info(string message, params object[] args) => Add(RadKitLogLevel.Information, null, message, args);
    /// <inheritdoc/>
    public void Warning(string message, params object[] args) => Add(RadKitLogLevel.Warning, null, message, args);
    /// <inheritdoc/>
    public void Warning(Exception ex, string message, params object[] args) => Add(RadKitLogLevel.Warning, ex, message, args);
    /// <inheritdoc/>
    public void Error(string message, params object[] args) => Add(RadKitLogLevel.Error, null, message, args);
    /// <inheritdoc/>
    public void Error(Exception ex, string message, params object[] args) => Add(RadKitLogLevel.Error, ex, message, args);
    /// <inheritdoc/>
    public void Fatal(string message, params object[] args) => Add(RadKitLogLevel.Fatal, null, message, args);
    /// <inheritdoc/>
    public void Fatal(Exception ex, string message, params object[] args) => Add(RadKitLogLevel.Fatal, ex, message, args);

    /// <summary>True if any recorded entry at <paramref name="level"/> contains <paramref name="substring"/> in its template.</summary>
    public bool Contains(RadKitLogLevel level, string substring) =>
        _entries.Exists(e => e.Level == level && e.Message.Contains(substring, StringComparison.Ordinal));

    /// <summary>Discards all recorded entries.</summary>
    public void Clear() => _entries.Clear();

    private void Add(RadKitLogLevel level, Exception? ex, string message, object[] args)
        => _entries.Add(new FakeLogEntry(level, message, args ?? Array.Empty<object>(), ex));
}

/// <summary>A single recorded <see cref="FakeRadKitLogger"/> call. <see cref="Message"/> is the raw template (not rendered).</summary>
public sealed record FakeLogEntry(RadKitLogLevel Level, string Message, object[] Args, Exception? Exception);
