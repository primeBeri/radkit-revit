---
name: huml-dotnet
description: Use when reading, writing, or parsing HUML configuration in C# via the Huml.Net library (Huml.Net 0.2.x). Triggers on `using Huml.Net`, `HumlSerializer.Deserialize`, `HumlOptions`, `HumlConverter`, or any code touching .huml files from C#. Covers which options object to use, number and Guid handling, and POCO constraints.
---

# Huml.Net — RadKit C# reference

**Package:** `Huml.Net`, pinned in [`Directory.Packages.props`](Directory.Packages.props) — read the
pin there rather than trusting a version written here. **Spec support:** HUML v0.2 (v0.1 deprecated).
Targets net8.0–net10.0, zero external dependencies.

HUML *syntax* and `module.huml` authoring gotchas live in `.claude/rules/huml.md`; the
**"decide the failure mode"** rule for new schema fields, lenient converters and error messages live in
`.claude/rules/huml-schema.md` (both auto-load with the files they cover); the Huml.Net version history
is in `.claude/history/rules/huml.md`. This skill only covers calling the library from C#.

---

## Pick the options object — don't build one

`HumlOptions` carries the naming policy and converters. Getting it wrong is silent: a missing
converter changes a field's failure mode, and two parsers of the same file drifting apart is the
bug `ManifestHuml` exists to prevent. Choose by *what you are parsing*:

| Parsing | Use | Why |
|---|---|---|
| `module.huml` — `ModuleManifest`, `UpdateSidecar`, anything sharing the manifest format | **`ManifestHuml.Options`** (`Loader/ManifestHuml.cs`) | The single source: kebab-case + `LenientEnumConverterFactory`. `ModuleLoader` and the update-staging reconciler both parse `module.huml`; they must never diverge. |
| `config.huml` — `CoreConfig`, and the machine config — `MachineConfig` | `ConfigLoader.KebabCaseOptions` (internal) | Plain kebab-case, no converters: neither has a `Guid` or a lenient enum. |
| A module's settings file | `ModuleSettingsStore.Options` (default options, untyped tree) | Keys are written by `SettingsTree`, which owns the naming; no policy here. |
| A genuinely new model/format | A new `static readonly HumlOptions` beside its loader | Huml.Net reads a `Guid` itself; see the failure-mode rule in `huml-schema.md` before adding an enum. |

**Never construct `HumlOptions` inline at a call site for an existing format.** `ManifestHuml`'s doc
comment states it directly: *"Add any future manifest converter HERE, not at a call site."*
Adding a converter to `ManifestHuml.Options` reaches every manifest parser at once; adding it at one
call site silently splits the format in two.

```csharp
using HumlApi = Huml.Net.HumlSerializer;   // NOT Huml.Net.Huml — renamed in 0.2.0-beta.1

var manifest = HumlApi.Deserialize<ModuleManifest>(humlText, ManifestHuml.Options)!;
```

Real call sites, all on this shape: `Loader/ModuleLoader.cs` (`KebabCaseOptions` is an alias for
`ManifestHuml.Options`), `Updates/UpdateStaging.cs`, `Updates/FileSystemSource.cs`,
`Config/ConfigLoader.cs`, and the headless tests in `src/RadKit.Revit.SDK.Tests/`.

---

## API surface

```csharp
T      model = HumlApi.Deserialize<T>(string huml, HumlOptions? opts = null);
string huml  = HumlApi.Serialize<T>(T value, HumlOptions? opts = null);
               HumlApi.Populate<T>(string huml, T target, HumlOptions? opts = null);
```

The static facade is **`Huml.Net.HumlSerializer`** and the converter write context is
**`HumlWriterContext`** — both renamed in `0.2.0-beta.1`. If you see `Huml.Net.Huml` or
`HumlSerializerContext` anywhere, it is pre-beta code that no longer compiles.

Core writes HUML in two places: `ModuleSettingsStore.Save`, through the serialiser, and
`ConfigLoader.WriteDefaults`, a commented literal. The SDK's pack target writes the release-notes sidecar by hand
(`RadKitWritePackSidecar` in `RadKit.Revit.SDK.targets`).

Huml.Net also ships property attributes (key-name override, ignore, per-property converter, enum
member naming). **RAD·kit uses one, `[HumlIgnore]`**, on the `CoreConfig` members only the machine config may
set; never remove it, or a user's `config.huml` could set them. Everything else binds by the kebab-case policy.
Check the package for any other attribute's exact name before reaching for one.

---

## POCO requirements

Measured on 0.2.0, the first stable release (2026-12-17). **A Huml.Net bug or limitation is filed as an issue on
[primeBeri/huml-dotnet](https://github.com/primeBeri/huml-dotnet/issues), with a repro, before or alongside any
workaround here; a workaround names its issue in a comment, so it can go when the fix ships.**

- `init`-only setters and positional records bind, but keep `{ get; set; }` on RAD·kit's public models: they
  are frozen API, and a setter changed to `init` breaks modules that set it.
- Nested POCOs, `List<T>`, `Dictionary<string, T>`, primitives, enums, `TimeSpan`, `Guid`, `Uri` and `Version`
  bind natively, and a conversion error names the bad value as written (#63), with key, line and column; so does an
  exception a converter throws, wrapped in `HumlDeserializeException` with the original as `InnerException`.
- An integer property refuses a literal with a decimal point or exponent (`2025.0`, `1e3`), as System.Text.Json
  does: a module's manifest then fails to load, and `config.huml` falls back to every default
  (`HumlValueErrorTests`). `SettingsTree`, RAD·kit's own module-settings binder, follows
  the same rule: that one key keeps its default (TASK-384).
- Date and time types read hand-written ISO 8601 (`2026-12-10T10:00:00Z`); a `DateTimeOffset` needs `Z` or an
  offset.
- Untyped trees (`Dictionary<string, object?>`): `nan`/`inf` read as `double`, and an integer is a `long`, or a
  `ulong` above `long.MaxValue`. Match both (`HumlScalar.Value` too): a `Value: long` pattern misses the `ulong`.
- An empty root writes `{}` or `[]`. A header-only file (what rc.1 wrote) is still a parse error: keep reading it
  as empty.
- Static caches hold collectible-ALC types weakly (#58), so a module type no longer roots its ALC. Load Huml.Net
  from Core's context, never the module's, and drop any `HumlOptions` holding module converters on unload.
- A converter's `Read` sees only the node: no key, target type or options, and no "leave unset" (#59, planned
  for 0.2.1). For "unset" on `T?`, register a converter for `T?` itself; an exact match beats the nullable unwrap.

RadKit uses `HumlNamingPolicy.KebabCase` everywhere (`min-core-version` → `MinCoreVersion`). Don't
override with `[HumlProperty]` unless deliberately deviating.

---

## Writing a converter

Reference implementation: [`Loader/LenientEnumConverter.cs`](src/RadKit.Revit.Core/Loader/LenientEnumConverter.cs).
Derive from `HumlConverter<T>`, implement `Read(HumlNode)`, and make `Write(HumlWriterContext, T)` a
no-op if only deserialisation is needed.

Two things that reference implementation gets right and a fresh one usually doesn't:

- **Name the offending value and `node.Line` in the exception.** `ModuleLoader` folds the message
  into the module's user-facing `ErrorMessage`, so a context-free `FormatException` reaches the module
  author as noise.
- **Throwing is a design decision, not a default.** A converter that throws makes the field
  *hard-fail the whole module*. That is correct for identity fields (`guid`) and wrong for cosmetic
  ones — read the "decide the failure mode" rule in `huml-schema.md` first, and use
  `LenientEnumConverterFactory` for anything advisory.

A converter registered for `T` now also applies to `T?` — do **not** add a `CanConvert` override to
work around nullable resolution; that workaround is obsolete.

---

## Serialisation

RadKit is effectively **read-only for HUML**. The only write path is `ConfigLoader.WriteDefaults`,
which uses a hand-built string literal rather than `HumlApi.Serialize`. If you add a programmatic
write path, check that the serialiser's inline-vs-multiline formatting matches the hand-authored
style in `src/modules/*/module.huml` before committing.
