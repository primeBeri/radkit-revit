---
id: TASK-086
title: >-
  Typed module settings: GetSettings<T>/SaveSettings<T> over the data directory,
  without pinning the module ALC (PY-04)
status: Done
assignee:
  - '@claude'
created_date: '2026-07-02T21:24:00Z'
updated_date: '2026-12-10T07:06:21Z'
labels:
  - route-to-v1
  - sdk
  - should-v1
milestone: m-13
dependencies: []
references:
  - plans/route-to-v1/01-pyrevit-intent.md
priority: medium
ordinal: 31800
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-25 (Should-v1). IRadKitServiceProvider.GetDataDirectory() returns a raw path, so every module hand-rolls path joining, file I/O and a serialiser. Add GetSettings<T>() and SaveSettings<T>(T) against {dataDir}/settings.huml, the compiled analogue of pyRevit's script.get_config/save_config. Keep the SDK surface Revit-free and the POCO constraints consistent with .claude/rules/huml.md.

Constraints: (1) This adds SDK public surface, so it must land before the 1.0.0 API baseline (TASK-131) or wait for 1.1 (versioning.md:18-25). (2) The SDK package has no Huml.Net dependency; keep it that way and let Core serialise. Huml.Net holds static per-Type caches (e.g. PropertyDescriptor's ConcurrentDictionary keyed by Type), and a module POCO type cached by Core's Default-ALC serialiser would pin the collectible module ALC (.claude/rules/loader.md). Choose a design that cannot pin, for example a cache-free path or serialising inside the module's context, and prove it. (3) The data directory is shared across Revit years by policy, so the settings file is too. Document this.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A module can round-trip a settings POCO with one call each way, with no paths or serialisers in module code.
- [x] #2 A missing or corrupt settings file degrades gracefully: defaults are returned, a warning is logged and the module does not fail.
- [x] #3 Headless unit tests cover round-trip, missing-file and malformed-file cases, each seen failing first.
- [x] #4 A headless unload test (the ModuleUnloadCollectionTests pattern) proves that a module which used GetSettings/SaveSettings still collects after unload.
- [x] #5 FakeRadKitServiceProvider supports the new members headlessly, and existing IRadKitServiceProvider implementers do not break (default interface members or a separate interface).
- [x] #6 Documented in the module-authoring guide with an example, including the settings file location shared across Revit years.
- [x] #7 Merged before the 1.0.0 API baseline is committed, or re-milestoned to 1.1 by owner decision.
- [x] #8 The XML docs say that the data directory is shared across Revit years and processes, and settings are written atomically (03 CQ-50).
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
> **Execution:** via `Radberi-PlanExecute`. Self-approved under the owner's standing delegation.

# TASK-086: Typed module settings, GetSettings<T> and SaveSettings<T>

**Design: no ALC pinning.** Huml.Net keeps static caches keyed by `Type`: PropertyDescriptor, EnumNameCache,
PolymorphicMetadataCache, ConverterCache and the deserialiser's IEnumerableInterfaceCache. Their `ClearCache`
methods are internal. A module POCO passed to `HumlSerializer` would therefore pin the module's collectible ALC.

Core never hands Huml.Net a module type. Instead:
- **Load:** Huml.Net parses `settings.huml` into BCL shapes (`Dictionary<string, object?>`, `List<object?>`,
  scalars). Core's `SettingsTree` then maps those onto the POCO with plain, uncached reflection.
- **Save:** the same mapping runs in reverse.
- **Why it cannot pin:** reflection state lives on the module's own `RuntimeType`, so it is collected with the
  module's ALC. AC#4 proves this with a real module.

This is recorded as a decision, with the alternative: a public cache-clear API in Huml.Net, called on unload.
That is rejected because it needs a release of the other library before the freeze and clears Core's own caches
on every unload.

**Rules:** `huml.md` (kebab-case keys), `huml-schema.md`, `loader.md` (ALC, test seams), `testing.md`;
`docs/conventions/compatibility.md`. **Skills:** Radberi-TDD, huml-dotnet.

**Task 1:** SDK contract (AC#5, AC#8)
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:**
- Add default interface members to `IRadKitServiceProvider`:
  - `T GetSettings<T>() where T : class, new() => new T();`
  - `void SaveSettings<T>(T settings) where T : class { }`
- Existing implementers keep compiling. Without an override, an implementer keeps no settings, and the docs say
  so. `NullRadKitServiceProvider` relies on the defaults.
- XML docs cover:
  - the file, `{data directory}/settings.huml`;
  - that it is shared across Revit years and processes;
  - that a save is atomic (temporary file, then replace) and the last writer wins;
  - that the POCO needs public get/set properties of the supported types;
  - that keys are kebab-case;
  - that a missing file gives defaults, and a corrupt file gives defaults plus a warning;
  - that a save failure throws `IOException`.
- `FakeRadKitServiceProvider`:
  - `GetSettings<T>` returns a copy of the last saved or seeded value, or `new T()`; `SaveSettings` stores a copy.
  - Add `WithSettings<T>(T)` to seed a value.
- Update PublicAPI and InterfaceGrowthTests (the new members are defaults, so nothing abstract is added).
**Acceptance Criteria:**
- A headless test shows an implementer that doesn't override getting defaults; the fake round-trips a copy.
- PublicAPI Unshipped lists the new members, and no abstract member is added.

**Task 2:** Core settings store (AC#1–3)
**Complexity:** Complex
**Skills:** Radberi-TDD, huml-dotnet
**Description:**
- `Core/Services/SettingsTree.cs` maps a POCO to and from the BCL tree, with uncached reflection on every call.
  - Supported property types: string, bool, the integral and floating types, decimal, enums (by name), Guid,
    DateTimeOffset (ISO 8601), TimeSpan, `Nullable<>` of those, `List<T>`/`T[]`/`IList<T>`, nested POCOs and
    `Dictionary<string, T>`.
  - Keys are kebab-case on save. On load, a key matches a property by its normalised name (case and `-`/`_`
    ignored).
  - On load: an unknown key is ignored; a value of the wrong type keeps the property's default and is reported as
    a warning naming the key.
  - On save: an unsupported property type throws `NotSupportedException` naming the property.
  - Null values are left out on save.
- `Core/Services/ModuleSettingsStore.cs` handles the file:
  - **Load:** a missing file gives `new T()` and a Debug line. A parse failure gives `new T()` and a Warning;
    the file is left as it is, so nothing is lost.
  - **Save:** serialise the tree, write `settings.huml.tmp` in the same directory, then
    `File.Move(tmp, path, overwrite: true)`.
- `RadKitServiceProvider` overrides both members.
- Add an internal seam for the data root so tests never write to the real `%APPDATA%` (`loader.md` test seams).
**Acceptance Criteria:**
- Headless tests, each seen failing first, cover:
  - a round trip of every supported type, including nested and list values;
  - a missing file;
  - a malformed file;
  - a wrong-type value;
  - unknown keys;
  - no temporary file left behind;
  - an unsupported type rejected on save.
- Module code needs no paths and no serialiser: one call each way.

**Task 3:** Unload proof (AC#4)
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:**
- HappyFixtureModule gains a settings POCO with an enum, a list and a nested object. Following the existing
  `ThrowOnStartupMarker` pattern, a marker file beside the DLL makes `OnLoad` call `SaveSettings`, then
  `GetSettings`, and log the result.
- A `ModuleUnloadCollectionTests` case stages the marker, points the data root at the test's temp folder, loads
  the module, checks the settings file, unloads it and asserts the ALC was collected.
**Acceptance Criteria:**
- The test fails on a design that hands the POCO to Huml.Net. Show this once, with a throwaway spike, and record
  it on the task.
- The test passes with `SettingsTree`.

**Task 4:** Documentation (AC#6, AC#8)
**Complexity:** Standard
**Skills:** None
**Description:**
- Module-authoring guide: a section with an example covering the settings POCO, the file location shared across
  years, last-writer-wins and the supported types.
- compatibility.md: the new members.
- Decision record for the design.
- Template: an optional one-line mention in the template's AGENTS.md, if it fits.
**Acceptance Criteria:**
- The guide's example compiles as written (cross-checked against a test).

**Task 5:** Validation
- Standard verification on every year.
- In-Revit suite on 2026.
- Smoke legs on every year.
- Revit check: a module saving settings in two Revit years shares one file. It can be read via the log and the file.

**Task 6:** End-of-plan review: a Direction Check per Complex task, then Pass 1, then Pass 2 if the diff is over
200 lines.

**Task 7:** Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
AC#4 evidence (2026-12-10): UnloadModule_AfterTheModuleSavedAndReadItsSettings_CollectsTheAlc passes with SettingsTree. Spike: one added call HumlSerializer.Serialize(settings, typeof(T), Options) in ModuleSettingsStore.Save made the same test fail ('did not collect'), so the test detects the Huml.Net static-cache pin; spike reverted.

Pass 1 (Radberi-ProductionReadiness): 4 Important, 8 Minor, all fixed in 2f32d52.
- I-1: NaN, ±Inf, decimal and a large ulong are written as text. Huml.Net cannot read them into an untyped tree, so one such value lost the whole file.
- I-2: an unparseable file is copied aside before a save can replace it.
- I-3: a save keeps the keys its class lacks. This was an owner call, built as recommended: decision-030 and MANUAL-CHECKS §2 item 5. The fake now has one merged slot.
- I-4: the data directory goes through PathContainment, and an id of '.', '..' or one ending in a dot or space is rejected.
Out of scope: DRAFT-002 (ids with forbidden file-name characters) and DRAFT-003 (loader tests that create data folders in the real %APPDATA%). The in-Revit suite on 2026 passed 40/40 and smoke legs 162-1..5 passed on 25/26/27, both on 28c5d9e. Pass 1 changes no loader or startup path beyond the containment call.

Re-check and Pass 2:
- Re-check follow-ups fixed in d61177d. The merge retries a busy read rather than dropping other keys; a header-only file loads quietly; the docs say top-level.
- Pass 2: 12 simplifications applied in eedb3db, with no behaviour change.
- Learning capture: one line in .claude/rules/testing.md ('a fixture module loaded in a collectible ALC logs only text') plus a history entry.

Validation at eedb3db: standard verification passed on R25/R26/R27 (1169 tests each, zero warnings, format clean).

In-Revit evidence is from earlier commits:
- The in-Revit suite on 2026 (40/40) and smoke legs 162-1..5 on all three years ran at 2f32d52.
- The later commits change only the store's and mapper's internals; no Revit start-up or loader path, so they were not re-run.

Minor call, the Revit check 'two years share one file': not run in Revit. Sharing holds by construction: the data root is %APPDATA%\RadKit\Revit\Data\{id}, with no year in it. No in-repo module calls the settings API, so a Revit run would need a test-only module change. Headless tests cover concurrent sessions: a held reader and a held file.

AC#7: the 1.0 baseline (TASK-131) is not yet committed; the new members are in PublicAPI.Unshipped.

Triage: DRAFT-002 became TASK-275 (should-v1, m-20, 31825). DRAFT-003 became TASK-276 (should-v1, m-20, 33650).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:45Z

---

P0b backlog rewrite (2026-12 audit): update (no ALC pinning; freeze-gate item; 06 AC#8). Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Typed module settings: `IRadKitServiceProvider.GetSettings<T>()` and `SaveSettings<T>(T)`. One call each way, with no path or serialiser in module code, stored in `settings.huml` in the module's data directory.

**What changed**
- **SDK:** two default interface members, so existing implementers keep compiling and keep nothing. Full XML docs cover:
  - supported types;
  - kebab-case keys;
  - the file shared by every Revit year and process;
  - atomic writes;
  - what happens with a missing, empty or unparseable file;
  - the exceptions a save can throw.

  The members are in PublicAPI.Unshipped, landing before the 1.0 baseline (TASK-131).
- **Core:** `SettingsTree` maps the object to and from plain dictionaries, lists and scalars with uncached reflection, so no module type enters Huml.Net's static per-type caches, which would pin the collectible ALC (decision-030). `ModuleSettingsStore` handles the file:
  - **Save:** writes a unique temporary file, flushes it to disk, then moves it into place, retrying for about 2 s while another Revit session holds the file. It keeps the top-level keys the saving class lacks, so a second settings class, or a newer module version in another Revit year, keeps its values. That was an owner decision, built as recommended (MANUAL-CHECKS §2 item 5).
  - **Load:** never throws. An unparseable file is copied aside before a save can replace it; a bad value keeps its default with a warning naming the key.
  - **Values Huml.Net can't read back untyped:** NaN, infinities, every decimal, and a ulong above long are stored as text.
- **Path safety:** the data directory goes through `PathContainment`. A manifest id of `.`, `..`, or one ending in a dot or space is now invalid.
- **SDK.Testing:** `FakeRadKitServiceProvider` keeps one merged in-memory set of keys, as the real file does, and has `WithSettings`.
- **Docs:**
  - `docs/conventions/module-settings.md` is a new guide. Its example is compiled by `ModuleSettingsGuideTests`.
  - compatibility.md, the design spec, command-authoring.md and the template's AGENTS.md are updated.
  - decision-030 records the design.
- **Rules:** one line in `.claude/rules/testing.md`, because a fixture logging a module enum pinned its ALC through the headless `LogCapture`.

**Verification**
- **Standard verification** passed on R25, R26 and R27: 1169 tests each, zero warnings, format clean. The floor is raised to 1169.
- **The unload proof:** `UnloadModule_AfterTheModuleSavedAndReadItsSettings_CollectsTheAlc` uses a fixture with an enum, a list, an array, a dictionary and a nested class of its own types. A spike that handed the object to Huml.Net made it fail.
- **Revit tiers**, run at 2f32d52: the in-Revit suite on 2026 passed 40/40, and smoke legs 162-1..5 passed on all three years. Later commits touch only the store's and mapper's internals.
- **Reviews:** a Direction Check, then Pass 1 (4 Important and 8 Minor findings, all fixed), a re-check (4 minor, fixed) and Pass 2 (12 simplifications, applied).

**Risks and follow-ups**
- Keys no module version uses any more stay in the file, where loading ignores them.
- Nested classes are written whole, so a key a newer version adds inside one is lost when an older version saves. This is documented.
- Not run in Revit: a check that two years share one file. No in-repo module calls the API, and the shared path holds by construction.
- Triage:
  - TASK-275 (should-v1): ids with characters Windows forbids in file names.
  - TASK-276 (should-v1): loader tests that create folders in the real %APPDATA%.
<!-- SECTION:FINAL_SUMMARY:END -->
