namespace RadKit.Revit.SDK;

/// <summary>
/// No-op implementation of <see cref="IOutputChannel"/> used as a safe fallback
/// when no real output surface is available (e.g. during testing or when a command
/// is invoked outside the RAD·kit proxy).
/// </summary>
/// <remarks>
/// All methods are empty; nothing is written or stored.
/// Use <see cref="Instance"/> rather than constructing a new instance.
/// </remarks>
public sealed class NullOutputChannel : IOutputChannel
{
    /// <summary>Gets the shared singleton <see cref="NullOutputChannel"/> instance.</summary>
    public static readonly NullOutputChannel Instance = new();

    private NullOutputChannel() { }

    /// <inheritdoc/>
    public void WriteLine(string message) { }

    /// <inheritdoc/>
    public void Write(string message) { }

    /// <inheritdoc/>
    public void Clear() { }

    /// <inheritdoc/>
    public void WriteHeader(string title) { }

    /// <inheritdoc/>
    public void WriteSeparator() { }

    /// <inheritdoc/>
    public void WriteElementLink(long id, string? label = null) { }
}
