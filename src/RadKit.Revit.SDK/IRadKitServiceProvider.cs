namespace RadKit.Revit.SDK;

/// <summary>
/// Service locator injected into modules during <see cref="IRadKitModule.OnLoad"/>.
/// Provides access to framework services scoped to the calling module.
/// </summary>
public interface IRadKitServiceProvider
{
    /// <summary>
    /// Gets a structured logger pre-configured with this module's ID as a log property.
    /// </summary>
    IRadKitLogger GetLogger();

    /// <summary>
    /// Gets the strongly-typed manifest deserialized from this module's <c>module.huml</c>.
    /// </summary>
    /// <remarks>
    /// Each call returns a new copy: changing it, ribbon lists included, changes nothing in RAD·kit. Read
    /// what you need once in <see cref="IRadKitModule.OnLoad"/> rather than calling this per command.
    /// </remarks>
    ModuleManifest GetManifest();

    /// <summary>
    /// Gets the module's data directory path, in the roaming profile (e.g., <c>%APPDATA%\RadKit\Revit\Data\{moduleId}\</c>).
    /// Use this directory to persist module-specific files; for settings, <see cref="GetSettings{T}()"/> and
    /// <see cref="SaveSettings{T}(T)"/> need no path.
    /// The directory is guaranteed to exist when this method is called.
    /// </summary>
    /// <remarks>
    /// One directory serves every Revit year and every running Revit process: a file here is shared by Revit 2025,
    /// 2026 and 2027, and two Revit sessions open at once can both be writing it. Under a roaming profile it also
    /// follows the user to other machines.
    /// </remarks>
    string GetDataDirectory();

    /// <summary>
    /// Reads the module's settings from <c>settings.huml</c> in its data directory. One call, no path and
    /// no serialiser: declare a class with public get/set properties and their defaults, and read it.
    /// </summary>
    /// <typeparam name="T">
    /// The settings class: a public parameterless constructor and public get/set properties of string, bool, a
    /// number type, an enum, <see cref="System.Guid"/>, <see cref="System.DateTimeOffset"/>,
    /// <see cref="System.TimeSpan"/>, a nullable of these, a list or array of a supported type, a
    /// <c>Dictionary&lt;string, …&gt;</c> of one, or another such class. Keys in the file are the property names in
    /// kebab-case (<c>LastFolder</c> is <c>last-folder</c>). Get-only properties, including collections, are not
    /// saved. A dictionary loads with an ordinal key comparer, whatever the default's was.
    /// </typeparam>
    /// <returns>
    /// The saved settings, or a new <typeparamref name="T"/> with its defaults when nothing has been saved. A file
    /// that cannot be parsed also gives the defaults, with a warning in the log naming a copy kept beside it
    /// (<c>settings.huml.unreadable-…</c>), because the next save replaces it. A value that cannot be set, because it
    /// is of the wrong type or the property's setter rejects it, keeps that property's default, with a warning naming
    /// its key. Keys the class does not have are ignored.
    /// </returns>
    /// <remarks>
    /// <para>The file is shared by every Revit year and every running Revit process (see
    /// <see cref="GetDataDirectory"/>): settings saved in Revit 2026 are read in Revit 2025, and when two sessions
    /// save, the last save wins. Each call reads the file again, so read once and keep the object. The file is plain
    /// text: keep no secrets in it.</para>
    /// <para>An implementer that does not override this keeps no settings: it returns a new
    /// <typeparamref name="T"/>.</para>
    /// </remarks>
    T GetSettings<T>() where T : class, new() => new T();

    /// <summary>
    /// Saves <paramref name="settings"/> to <c>settings.huml</c> in the module's data directory. The file's
    /// top-level keys that <typeparamref name="T"/> does not have are kept: they belong to the module's other settings
    /// classes, or to its newer version in another Revit year. A nested class's keys are written whole. The write is
    /// atomic: a reader sees the old file or the new one, never a partial one.
    /// </summary>
    /// <param name="settings">The settings object; see <see cref="GetSettings{T}()"/> for the supported property
    /// types. A <see langword="null"/> value is saved as null, and loads as null.</param>
    /// <exception cref="System.ArgumentNullException"><paramref name="settings"/> is null. Nothing is written.</exception>
    /// <exception cref="System.NotSupportedException">A property's type is not supported, two properties would share a
    /// key, or the object contains itself; the message names the property. Nothing is written.</exception>
    /// <exception cref="System.IO.IOException">The file could not be written. A save waits, on the calling thread, up to
    /// about two seconds for another Revit session that is reading the file; a program that keeps it open longer causes
    /// this.</exception>
    /// <exception cref="System.UnauthorizedAccessException">The file or its folder may not be written.</exception>
    /// <remarks>An implementer that does not override this keeps no settings: the call does nothing.</remarks>
    void SaveSettings<T>(T settings) where T : class { }

    /// <summary>
    /// Reads the module's settings from a named file, <c>settings.{name}.huml</c>, beside <c>settings.huml</c> in its
    /// data directory. It behaves as <see cref="GetSettings{T}()"/> does, on a file of its own.
    /// </summary>
    /// <remarks>
    /// <para>Use a named file only for a clean break: when a settings class must change a key's type or meaning, and
    /// an older version of the module, still serving another Revit year, keeps the old shape. Name the file by the
    /// shape's version (<c>"v2"</c>) or by the Revit year. The two versions then keep their own values instead of undoing
    /// each other's on every save. For anything else keep to <see cref="GetSettings{T}()"/>: one file, shared by every
    /// version and every Revit year.</para>
    /// <para>An implementer that does not override this keeps no settings and does not check
    /// <paramref name="name"/>: it returns a new <typeparamref name="T"/>.</para>
    /// </remarks>
    /// <typeparam name="T">The settings class, as for <see cref="GetSettings{T}()"/>.</typeparam>
    /// <param name="name">The file's name: 1 to 64 characters, each an ASCII letter, a digit, <c>-</c> or <c>_</c>.
    /// Names that differ only in case name the same file.</param>
    /// <returns>The saved settings, or a new <typeparamref name="T"/> with its defaults, as for
    /// <see cref="GetSettings{T}()"/>.</returns>
    /// <exception cref="System.ArgumentNullException"><paramref name="name"/> is null.</exception>
    /// <exception cref="System.ArgumentException"><paramref name="name"/> is not a valid name. Nothing is read.</exception>
    T GetSettings<T>(string name) where T : class, new() => new T();

    /// <summary>
    /// Saves <paramref name="settings"/> to a named file, <c>settings.{name}.huml</c>, beside <c>settings.huml</c> in
    /// the module's data directory. It behaves as <see cref="SaveSettings{T}(T)"/> does, on a file of its own: the
    /// unnamed file and other names are untouched.
    /// </summary>
    /// <remarks>See <see cref="GetSettings{T}(string)"/> for when to use a named file. An implementer that does not
    /// override this keeps no settings and does not check <paramref name="name"/>: the call does nothing.</remarks>
    /// <param name="settings">The settings object, as for <see cref="SaveSettings{T}(T)"/>.</param>
    /// <param name="name">The file's name, as for <see cref="GetSettings{T}(string)"/>.</param>
    /// <exception cref="System.ArgumentNullException"><paramref name="name"/> or <paramref name="settings"/> is null;
    /// the name is checked first. Nothing is written.</exception>
    /// <exception cref="System.ArgumentException"><paramref name="name"/> is not a valid name. Nothing is written.</exception>
    /// <exception cref="System.NotSupportedException">As for <see cref="SaveSettings{T}(T)"/>.</exception>
    /// <exception cref="System.IO.IOException">As for <see cref="SaveSettings{T}(T)"/>.</exception>
    /// <exception cref="System.UnauthorizedAccessException">As for <see cref="SaveSettings{T}(T)"/>.</exception>
    void SaveSettings<T>(T settings, string name) where T : class { }

    /// <summary>
    /// Gets an output channel scoped to this module and the given command name.
    /// Each invocation returns a fresh channel carrying <c>(moduleId, commandName)</c>
    /// metadata so that entries in the Output pane are correctly attributed.
    /// </summary>
    /// <param name="commandName">
    /// The human-readable name of the command (typically the ribbon button label).
    /// </param>
    IOutputChannel GetOutputChannel(string commandName);

    /// <summary>
    /// Gets a shared service by type. Extensibility point for future framework services.
    /// Returns <c>null</c> if no service of type <typeparamref name="T"/> is registered.
    /// </summary>
    /// <remarks>
    /// Core registers its services (today <see cref="Ui.IRadKitUiService"/>) before any module loads, so
    /// they resolve from <see cref="IRadKitModule.OnLoad"/> onwards, at Revit start-up and on every reload.
    /// Both <c>OnLoad</c> and <c>OnRevitStartup</c> run at start-up before Revit's window exists, so a
    /// dialog shown from either appears without it. At start-up, show it from the callback you pass to
    /// <see cref="RevitHost.WhenReady"/> in <see cref="IRadKitModule.OnRevitStartup"/>, which runs once Revit
    /// has started.
    /// </remarks>
    T? GetService<T>() where T : class;
}
