using System;
using System.Collections.Concurrent;
using System.IO;
using RadKit.Revit.Core.Config;
using RadKit.Revit.Core.Loader;
using RadKit.Revit.Core.Logging;
using RadKit.Revit.Core.Output;
using RadKit.Revit.SDK;
using Serilog.Events;

namespace RadKit.Revit.Core.Services;

/// <summary>
/// Concrete IRadKitServiceProvider scoped to a single module.
/// Injected into modules via IRadKitModule.OnLoad().
/// </summary>
internal sealed class RadKitServiceProvider : IRadKitServiceProvider
{
    private readonly ModuleManifest _manifest;
    private readonly IRadKitLogger _logger;
    private readonly string _dataDirectory;

    /// <summary><c>%APPDATA%\RadKit\Revit\Data</c>: every module's data directory, shared by every Revit year.</summary>
    public static string DefaultDataRoot => DataRootOverride ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RadKit", "Revit", "Data");

    /// <summary>
    /// Test seam (TASK-276), ambient like <c>RadKitCommandProxy.CommandActivator</c>: the headless suite sets it once, in a
    /// module initializer, to a folder of its own, so no test writes module data into the real profile. Never set in
    /// production.
    /// </summary>
    internal static string? DataRootOverride { get; set; }

    /// <param name="dataRoot">The folder holding the modules' data directories; <see langword="null"/> is
    /// <see cref="DefaultDataRoot"/>.</param>
    public RadKitServiceProvider(ModuleManifest manifest, CoreConfig config, string? dataRoot = null)
    {
        _manifest = manifest;

        // Resolve per-module minimum log level (per D-09 from CONTEXT.md)
        var resolvedLevel = manifest.LogLevel.HasValue
            ? (LogEventLevel)(int)manifest.LogLevel.Value
            : (config.DeveloperMode
                ? LogEventLevel.Verbose
                : LogEventLevel.Information);

        _logger = new SerilogLogger(manifest.Id, resolvedLevel);
        // Contained: a manifest field names a folder that is written (loader-gate.md).
        _dataDirectory = PathContainment.ResolveContained(
            dataRoot ?? DefaultDataRoot,
            manifest.Id, "module data directory");
        Directory.CreateDirectory(_dataDirectory);
        _settings = new ModuleSettingsStore(_dataDirectory, _logger);
    }

    private readonly ModuleSettingsStore _settings;

    // One store per named file (TASK-279); names that differ only in case are one file on Windows, so one store.
    private readonly ConcurrentDictionary<string, ModuleSettingsStore> _named = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc/>
    public T GetSettings<T>() where T : class, new() => _settings.Load<T>();

    /// <inheritdoc/>
    public void SaveSettings<T>(T settings) where T : class => _settings.Save(settings);

    /// <inheritdoc/>
    public T GetSettings<T>(string name) where T : class, new() => Named(name).Load<T>();

    /// <inheritdoc/>
    public void SaveSettings<T>(T settings, string name) where T : class => Named(name).Save(settings);

    private ModuleSettingsStore Named(string name)
    {
        var fileName = ModuleSettingsName.FileFor(name); // throws before any file is touched
        return _named.GetOrAdd(name, _ => new ModuleSettingsStore(_dataDirectory, _logger, fileName));
    }

    public IRadKitLogger GetLogger() => _logger;
    /// <summary>A snapshot of the module's manifest: changing it changes nothing in RAD·kit (TASK-186).</summary>
    public ModuleManifest GetManifest() => ManifestSnapshot.Of(_manifest);
    public string GetDataDirectory() => _dataDirectory;

    /// <inheritdoc/>
    public IOutputChannel GetOutputChannel(string commandName)
        => new CoreOutputChannel(_manifest.Id, commandName);

    /// <inheritdoc/>
    public T? GetService<T>() where T : class => CoreServices.Get<T>();
}
