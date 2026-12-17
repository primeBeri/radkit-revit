using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using RadKit.Revit.SDK;

namespace RadKit.Revit.SDK.Testing;

/// <summary>
/// In-memory <see cref="IRadKitServiceProvider"/> for headless tests. Hands out fake logger/output
/// channels and a small type-keyed service registry (use <see cref="Register{T}"/> to wire, e.g.,
/// a <see cref="FakeRadKitUiService"/>). Fully Revit-free.
/// </summary>
public sealed class FakeRadKitServiceProvider : IRadKitServiceProvider
{
    private readonly Dictionary<Type, object> _services = new();

    /// <summary>The logger returned by <see cref="GetLogger"/>. Defaults to a fresh <see cref="FakeRadKitLogger"/>.</summary>
    public IRadKitLogger Logger { get; set; } = new FakeRadKitLogger();

    /// <summary>The manifest returned by <see cref="GetManifest"/>. Defaults to an empty manifest.</summary>
    public ModuleManifest Manifest { get; set; } = new();

    /// <summary>
    /// The path <see cref="GetDataDirectory"/> returns, created when it is called, as RAD·kit guarantees the data
    /// directory exists. Defaults to a fresh folder of this fake's own under the temp directory, so tests running in
    /// parallel never share files; a test that writes there can delete it when done.
    /// </summary>
    public string DataDirectory { get; set; } =
        Path.Combine(Path.GetTempPath(), "RadKit.SDK.Testing", Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Factory backing <see cref="GetOutputChannel"/>. Defaults to the SDK's <see cref="NullOutputChannel"/>, which
    /// discards. To capture output, set it to <c>_ =&gt; output</c> with a <see cref="FakeOutputChannel"/>, which
    /// is headless-safe.
    /// </summary>
    public Func<string, IOutputChannel> OutputChannelFactory { get; set; } = _ => NullOutputChannel.Instance;

    // One slot for every settings class, as RAD·kit keeps one settings file per module: a save overlays its keys and
    // keeps the others, and each class reads the keys it shares with the rest.
    private readonly JsonObject _settings = new(new JsonNodeOptions { PropertyNameCaseInsensitive = true });
    private static readonly JsonSerializerOptions SettingsJson = new() { PropertyNameCaseInsensitive = true };

    /// <summary>
    /// Seeds the settings <see cref="GetSettings{T}()"/> returns, as if the module had saved them. Returns this provider
    /// for chaining.
    /// </summary>
    public FakeRadKitServiceProvider WithSettings<T>(T settings) where T : class
    {
        SaveSettings(settings);
        return this;
    }

    /// <summary>
    /// A new <typeparamref name="T"/> holding the saved or seeded values for its properties, and its defaults for the
    /// rest. Like RAD·kit, it hands out a copy, so changing it changes nothing until it is saved. Held in memory: no file.
    /// </summary>
    /// <remarks>
    /// The copy is made with System.Text.Json, so this fake does not check RAD·kit's rules for a settings class: a
    /// property type RAD·kit rejects on save (an <see cref="object"/>, a <c>HashSet</c>) passes here. Keep to the
    /// supported types listed on <see cref="IRadKitServiceProvider.GetSettings{T}()"/>. And where two settings classes
    /// share a property name with different types, this throws <see cref="JsonException"/>; RAD·kit keeps that
    /// property's default and logs a warning.
    /// </remarks>
    public T GetSettings<T>() where T : class, new()
        => _settings.Count == 0 ? new T() : _settings.Deserialize<T>(SettingsJson)!;

    /// <summary>
    /// Overlays <paramref name="settings"/>' properties on the saved values, keeping the values other settings classes
    /// saved, as RAD·kit's settings file does. Held in memory: no file. A null <paramref name="settings"/> throws
    /// <see cref="System.ArgumentNullException"/>, as RAD·kit does.
    /// </summary>
    public void SaveSettings<T>(T settings) where T : class => Overlay(_settings, settings);

    private static void Overlay<T>(JsonObject target, T settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var saved = JsonSerializer.SerializeToNode(settings, SettingsJson)!.AsObject();
        foreach (var (name, value) in saved.ToList())
        {
            saved.Remove(name); // a node has one parent: detach it before it joins the saved set
            target[name] = value;
        }
    }

    // The named files (settings.{name}.huml), each its own set of keys; names that differ only in case are one file.
    private readonly Dictionary<string, JsonObject> _named = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The settings saved or seeded under <paramref name="name"/>, as <see cref="GetSettings{T}()"/> gives the unnamed
    /// ones: a copy, with defaults for the rest. Held in memory: no file. A name RAD·kit rejects throws here too.
    /// </summary>
    public T GetSettings<T>(string name) where T : class, new()
        => _named.TryGetValue(CheckName(name), out var saved) && saved.Count > 0
            ? saved.Deserialize<T>(SettingsJson)!
            : new T();

    /// <summary>
    /// Overlays <paramref name="settings"/>' properties on the values saved under <paramref name="name"/>, as
    /// <see cref="SaveSettings{T}(T)"/> does for the unnamed ones; other names are untouched. Held in memory: no file.
    /// A name RAD·kit rejects throws here too, and so does a null <paramref name="settings"/>, as in RAD·kit; neither
    /// stores anything.
    /// </summary>
    public void SaveSettings<T>(T settings, string name) where T : class
    {
        CheckName(name);
        ArgumentNullException.ThrowIfNull(settings);
        if (!_named.TryGetValue(name, out var saved))
            _named[name] = saved = new JsonObject(new JsonNodeOptions { PropertyNameCaseInsensitive = true });
        Overlay(saved, settings);
    }

    /// <summary>RAD·kit's rule for a settings file name, with its message: 1 to 64 ASCII letters, digits, '-' or '_'.</summary>
    private static string CheckName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (name.Length is 0 or > 64 || !name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
            throw new ArgumentException(
                $"A settings file name is 1 to 64 characters, each an ASCII letter, a digit, '-' or '_'; '{name}' is not.",
                nameof(name));
        return name;
    }

    /// <summary>
    /// Seeds the settings <see cref="GetSettings{T}(string)"/> returns for <paramref name="name"/>, as if the module had
    /// saved them there. Returns this provider for chaining.
    /// </summary>
    public FakeRadKitServiceProvider WithSettings<T>(T settings, string name) where T : class
    {
        SaveSettings(settings, name);
        return this;
    }

    /// <summary>Registers <paramref name="implementation"/> so <see cref="GetService{T}"/> returns it. Returns this provider for chaining.</summary>
    public FakeRadKitServiceProvider Register<T>(T implementation) where T : class
    {
        _services[typeof(T)] = implementation;
        return this;
    }

    /// <inheritdoc/>
    public IRadKitLogger GetLogger() => Logger;
    /// <summary>
    /// A copy of <see cref="Manifest"/>, as RAD·kit hands a module a copy: changing what this returns changes nothing
    /// a later call sees. Set up the test's manifest through <see cref="Manifest"/>.
    /// </summary>
    public ModuleManifest GetManifest()
        => JsonSerializer.Deserialize<ModuleManifest>(JsonSerializer.SerializeToUtf8Bytes(Manifest))!;
    /// <inheritdoc/>
    public string GetDataDirectory() => Directory.CreateDirectory(DataDirectory).FullName;
    /// <inheritdoc/>
    public IOutputChannel GetOutputChannel(string commandName) => OutputChannelFactory(commandName);
    /// <inheritdoc/>
    public T? GetService<T>() where T : class => _services.TryGetValue(typeof(T), out var s) ? (T)s : null;
}
