namespace RadKit.Revit.SDK;

/// <summary>
/// No-op <see cref="IRadKitServiceProvider"/>: the default <see cref="RadKitCommandBase.Services"/> holds until
/// the RAD·kit proxy initialises the command, so a command invoked outside the proxy (directly by Revit, or
/// constructed in a test) never meets a <see langword="null"/> provider (TASK-185).
/// </summary>
/// <remarks>
/// It hands out <see cref="NullLogger.Instance"/>, <see cref="NullOutputChannel.Instance"/>, an empty manifest
/// and an empty data directory, and has no services: <see cref="GetService{T}"/> returns <see langword="null"/>.
/// Use <see cref="Instance"/>.
/// </remarks>
public sealed class NullRadKitServiceProvider : IRadKitServiceProvider
{
    /// <summary>Gets the shared singleton <see cref="NullRadKitServiceProvider"/> instance.</summary>
    public static readonly NullRadKitServiceProvider Instance = new();

    private NullRadKitServiceProvider() { }

    /// <inheritdoc/>
    public IRadKitLogger GetLogger() => NullLogger.Instance;

    /// <summary>Returns a new, empty manifest on every call, so no caller can change what another sees.</summary>
    public ModuleManifest GetManifest() => new();

    /// <summary>Returns an empty string: there is no module, so there is no data directory.</summary>
    public string GetDataDirectory() => string.Empty;

    /// <inheritdoc/>
    public IOutputChannel GetOutputChannel(string commandName) => NullOutputChannel.Instance;

    /// <summary>Returns <see langword="null"/>: no service is registered.</summary>
    public T? GetService<T>() where T : class => null;
}
