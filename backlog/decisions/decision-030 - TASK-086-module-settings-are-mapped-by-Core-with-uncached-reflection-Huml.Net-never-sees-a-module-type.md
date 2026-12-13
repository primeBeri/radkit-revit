---
updated_date: '2026-12-10T06:45:45Z'
id: decision-030
title: >-
  TASK-086: module settings are mapped by Core with uncached reflection;
  Huml.Net never sees a module type
date: '2026-12-10T06:23:29Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
TASK-086 adds GetSettings<T>/SaveSettings<T> over {data directory}/settings.huml. Huml.Net holds static caches keyed by Type (PropertyDescriptor, EnumNameCache, PolymorphicMetadataCache, ConverterCache, the deserialiser's IEnumerableInterfaceCache); their ClearCache methods are internal. Huml.Net loads in the Default ALC, so a module's settings type passed to HumlSerializer stays referenced after the module unloads and pins its collectible ALC. A spike proved it: one HumlSerializer.Serialize(settings, typeof(T)) call made ModuleUnloadCollectionTests' settings case fail.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
Core's SettingsTree maps the module's object to and from Dictionary<string, object?>, List<object?> and scalars with plain reflection on every call, keeping nothing; Huml.Net reads and writes only those BCL shapes. Keys are kebab-case on save and matched on load by letters and digits alone. Supported types are documented in docs/conventions/module-settings.md; others are rejected on save. Values Huml.Net cannot read back into an untyped tree (NaN, infinities, every decimal, a ulong above long) are written as text.

One settings file per module, shared by every Revit year: a save keeps the file's top-level keys that the class does not have (owner decision delegated, built as recommended; MANUAL-CHECKS §2). An unparseable file is copied aside before a save can replace it.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
No ALC pinning, proved by UnloadModule_AfterTheModuleSavedAndReadItsSettings_CollectsTheAlc. Huml.Net attributes on a settings class have no effect, and the supported types are RAD·kit's list, not Huml.Net's. Settings calls reflect each time: fine for settings, which are read once and saved rarely. SettingsTree must never gain a cache.

Keeping other keys means two settings classes can share the file and an older module version in one year does not delete keys its newer version added in another; the cost is that a key no version uses stays in the file (load ignores it). Reversing it later (replace on save) is a behaviour change, not a format change.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
A public cache-clear API in Huml.Net called on module unload: needs a release of the other library before the freeze, clears Core's own caches on every unload, and a missed cache would still pin. Serialising inside the module's ALC: Huml.Net is shared from the Default ALC, so its caches are the same. JSON via System.Text.Json: also caches per type, and settings files would break the HUML-over-JSON convention.

Replacing the file on every save: simpler, but deletes the keys of a second settings class and of a newer module version in another Revit year (Pass 1, I-3). One file per settings class: avoids the merge, but splits one module's settings and needs a file-name rule per class.
<!-- SECTION:ALTERNATIVES:END -->

