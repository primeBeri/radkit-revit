using System;

namespace RadKit.Revit.SDK;

/// <summary>
/// No-op implementation of <see cref="IRadKitLogger"/> used as a safe fallback
/// when no real logger is available (e.g. during testing or when a command
/// is invoked outside the RAD·kit proxy).
/// </summary>
/// <remarks>
/// All methods are empty; nothing is written or stored.
/// Use <see cref="Instance"/> rather than constructing a new instance.
/// </remarks>
public sealed class NullLogger : IRadKitLogger
{
    /// <summary>Gets the shared singleton <see cref="NullLogger"/> instance.</summary>
    public static readonly NullLogger Instance = new();

    private NullLogger() { }

    /// <inheritdoc/>
    public void Trace(string message, params object[] args) { }

    /// <inheritdoc/>
    public void Debug(string message, params object[] args) { }

    /// <inheritdoc/>
    public void Info(string message, params object[] args) { }

    /// <inheritdoc/>
    public void Warning(string message, params object[] args) { }

    /// <inheritdoc/>
    public void Error(string message, params object[] args) { }

    /// <inheritdoc/>
    public void Error(Exception ex, string message, params object[] args) { }

    /// <inheritdoc/>
    public void Fatal(string message, params object[] args) { }

    /// <inheritdoc/>
    public void Fatal(Exception ex, string message, params object[] args) { }

    /// <inheritdoc/>
    public void Warning(Exception ex, string message, params object[] args) { }

    /// <summary>Returns <see langword="false"/>: nothing is written.</summary>
    public bool IsEnabled(RadKitLogLevel level) => false;
}
