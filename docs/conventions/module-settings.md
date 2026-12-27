# Module settings: `GetSettings<T>` and `SaveSettings<T>`

A module keeps its own settings, such as the last folder used or a default unit, with one call each way. It needs
no path, no file handling and no serialiser (TASK-086):

```csharp
public enum SyncUnits { Millimetres, Metres }

public sealed class RoomSyncSettings
{
    public string LastFolder { get; set; } = "";
    public SyncUnits Units { get; set; } = SyncUnits.Millimetres;
    public List<string> RecentProjects { get; set; } = new();
}

public sealed class RoomSyncModule : IRadKitModule
{
    private IRadKitServiceProvider _services = NullRadKitServiceProvider.Instance;
    private RoomSyncSettings _settings = new();

    public void OnLoad(IRadKitServiceProvider services)
    {
        _services = services;
        _settings = services.GetSettings<RoomSyncSettings>(); // defaults the first time
    }

    public void Remember(string folder)
    {
        _settings.LastFolder = folder;
        _services.SaveSettings(_settings);
    }
}
```

`ModuleSettingsGuideTests` runs this example's classes headless, so the guide stays true.

## The settings class

- **Shape:** a public parameterless constructor, and public get/set properties with their defaults.
- **Supported property types:**
  - `string`, `bool` and the number types;
  - an enum (stored by name), `Guid`, `DateTimeOffset` and `TimeSpan`;
  - a nullable of any of those;
  - a list or array of a supported type, or a `Dictionary<string, …>` of one;
  - another class of the same shape.
- **Rejected on save:** an unsupported type, two properties that would share a key (`Url` and `URL`), or an
  object that contains itself. `SaveSettings` throws `NotSupportedException`, naming the property, before anything
  is written.
- **Keys:** the file uses the property names in kebab-case. `LastFolder` becomes `last-folder`. On load, a key
  matches whatever its case or separators.
- **Not saved:** get-only properties, including `public List<string> Recent { get; } = new();`. Give a collection a
  setter.
- **Nulls** are saved as `null` and load as `null`, not as the property's default.
- **Integers** load only from a number written without a decimal point or exponent (`3`, not `3.0` or `1e3`), as
  System.Text.Json does. A file edited by hand to hold one keeps that property's default, with a warning naming the
  key; `float`, `double` and `decimal` take either form.
- **Dictionaries** load with an ordinal key comparer, whatever the default's comparer was.
- **Changing the class later is safe:**
  - an added property takes its default until it is saved;
  - a removed property's key is ignored on load and kept on save (see *One shared file per module*);
  - a renamed property starts from its default, so keep the old name if users would miss the old value.

## The file

- **Where it lives:** `settings.huml` in the module's data directory, `%APPDATA%\RadKit\Revit\Data\{module id}\`.
- **It is shared** by every Revit year and every running Revit process. Settings saved in Revit 2026 are read in
  Revit 2025, and when two open sessions save, the last save wins.
- **One shared file per module.** A save keeps the top-level keys its class does not have, so two settings classes in one
  module can share the file, and an older version of the module in one Revit year does not delete top-level keys its
  newer version, in another year, added. Two classes that share a property name share its value. A key no version
  uses any more stays in the file, ignored.
  - **Nested classes are written whole:** a key a newer version adds inside one (`export.format`) is lost when an
    older version saves. Add new settings at the top level, or as a new top-level class property.
  - **Never change an existing key's type or meaning; add a new key instead** (`units` stays a string, and the
    new structured form is `unit-system`). Every version that knows a key reads and writes it. If a newer version
    in Revit 2027 changed its type, an older version still serving Revit 2025 (say, one capped by
    `max-revit-version`) would read the new value as unreadable, fall back to its default, and write its own shape
    back on the next save. The two versions would then undo each other's value on every save. Removing a key is
    safe: it stays in the file for the versions that still use it. If a new key cannot do it, use a named file (below).
- **Each call to `GetSettings` reads the file again**, so read once, keep the object, and save when it changes.
- **It is plain text** in the roaming profile: keep no secrets in it.
- **Saves are atomic.** A temporary file is written beside the old one and then moved over it, so a reader never
  sees half a file. A save waits, on the calling thread, up to about two seconds while another Revit session reads
  the file. If it still cannot write, for instance because another program holds the file open, it throws
  `IOException`, or `UnauthorizedAccessException` when the folder may not be written.
- **`GetSettings` never fails the module:**
  - with no file, it returns the defaults;
  - while another program holds the file, such as a virus scan or a sync client, it waits, on the calling thread, up
    to about two seconds. If it still cannot read the file, it returns the defaults with a warning;
  - if the file is empty or can't be parsed, it returns the defaults with a warning. An unparseable file is first
    copied to `settings.huml.unreadable-{time}` beside it, named in the warning, because the next save replaces it;
  - a value that can't be set keeps that property's default, with a warning naming its key. That covers a value of
    the wrong type, and one that your property's setter rejects.

## A named file, for a clean break

`GetSettings<T>(name)` and `SaveSettings<T>(settings, name)` read and write `settings.{name}.huml` beside
`settings.huml`, with the same rules as the unnamed file: atomic saves, defaults on a missing or unreadable file, and
the top-level keys of other classes kept. Each name is a file of its own; the unnamed file and other names are
untouched.

- **When:** a settings class must change shape in a way old and new versions cannot share, and an older version of
  the module still serves another Revit year (one capped by `max-revit-version`). Give the new shape its own file,
  named by its version (`"v2"`) or by the Revit year (`"revit2027"`), and the two versions stop undoing each other.
- **Carrying the old values across:** a missing file and one holding the defaults read the same, so keep a marker
  property in the new class (`CopiedFromV1`, below). While it is false, copy what users would miss from the old class,
  set it and save. Don't test for the file instead: `FakeRadKitServiceProvider` keeps named files in memory, so a test
  would copy on every load.
- **When not:** everything else. A named file is shared only by the versions that use that name, so a value saved
  by one is not seen by versions that use another file. Prefer a new key in the shared file.
- **A name** is 1 to 64 characters, each an ASCII letter, a digit, `-` or `_`: never a path, a dot or an extension.
  Anything else throws `ArgumentException` (null throws `ArgumentNullException`) before a file is touched. Names that
  differ only in case are the same file.

```csharp
var layout = services.GetSettings<LayoutV2>("v2");   // settings.v2.huml, services as given to OnLoad
if (!layout.CopiedFromV1)                             // the first time: carry the old values across
{
    layout.Columns = services.GetSettings<LayoutV1>().Columns;
    layout.CopiedFromV1 = true;
    services.SaveSettings(layout, "v2");
}
```

## Tests and test doubles

- **`FakeRadKitServiceProvider`** (SDK.Testing) keeps settings in memory, one set of keys for the module as the
  real file does: `GetSettings` returns a copy with the saved values. Seed it with `WithSettings(...)`. It copies
  with System.Text.Json, so it does not reject the types Core rejects: keep to the list above. It keeps each named
  file apart (`WithSettings(settings, name)` seeds one) and rejects the names Core rejects, with the same message.
  Saving a null settings object throws `ArgumentNullException`, as in Core, and stores nothing.
- **An `IRadKitServiceProvider` you implement yourself** inherits defaults that keep nothing: `GetSettings`
  returns a new object and `SaveSettings` does nothing, and neither checks a settings file name.

## Why Core does not hand your class to Huml.Net

Core gives Huml.Net only plain dictionaries and lists, and maps them to your class itself, keeping nothing
(decision-030). That mapping is what makes the rules above hold: one unreadable value costs only its own key, keys
match by their letters alone, and a save keeps the keys your class doesn't have. `ModuleUnloadCollectionTests`
proves that a module that used its settings still unloads.

It began as a workaround: before 0.2.0-rc.2, Huml.Net's static caches kept any type they saw alive, so your class in
one of them would have kept your module loaded after an unload or hot reload. rc.2 holds such types weakly
(huml-dotnet #58), so that reason has gone, but the mapping stays for the rules above.
