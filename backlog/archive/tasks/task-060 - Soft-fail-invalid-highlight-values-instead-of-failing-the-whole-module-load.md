---
id: TASK-060
title: Soft-fail invalid highlight values instead of failing the whole module load
status: Done
assignee: []
created_date: '2026-07-01 14:13'
updated_date: '2026-07-01 16:25'
labels:
  - ribbon
  - huml
  - robustness
milestone: m-2
dependencies: []
references:
  - src/RadKit.Revit.SDK/Config/ModuleHighlightMode.cs
  - src/RadKit.Revit.SDK/ModuleManifest.cs
  - src/RadKit.Revit.SDK/Config/ButtonConfig.cs
  - src/RadKit.Revit.SDK/Config/PulldownItem.cs
  - src/RadKit.Revit.Core/Loader/ModuleLoader.cs
  - src/RadKit.Revit.Core/Commands/AvailabilityPreset.cs
  - .claude/rules/huml.md
modified_files:
  - src/RadKit.Revit.Core/Loader/HighlightModeConverter.cs
  - src/RadKit.Revit.Core/Loader/ModuleLoader.cs
  - src/RadKit.Revit.SDK.Tests/ModuleManifestDeserializationTests.cs
  - src/RadKit.Revit.SDK.Tests/TestData/module-with-invalid-highlight.huml
  - src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj
  - Directory.Packages.props
  - .claude/rules/huml.md
priority: medium
ordinal: 43000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** `ModuleHighlightMode` (module-level `highlight:` on `ModuleManifest`, and the per-button/per-item overrides added in TASK-058 on `ButtonConfig`/`PulldownItem`) is a plain C# enum deserialized natively by Huml.Net — no custom converter. An unrecognised value (e.g. `highlight: "updated"` instead of `"update-available"`) throws `HumlDeserializeException` during Step 1 of `ModuleLoader.LoadModule` (deserializing the ENTIRE manifest), before `Validate()`/`ValidateRibbon()` or the ribbon builder's own per-button error isolation ever run. The result: a typo in one purely cosmetic badge field takes the WHOLE module down (`ModuleState.Error`, no ribbon at all), exactly like a typo in `guid` or `entry-type` would — even though `highlight` doesn't affect any functional behaviour.

**Established precedent to mirror:** `availability` on `ButtonConfig`/`PulldownItem` is a plain `string?`, parsed later by `AvailabilityPresetParser.TryParse` (`src/RadKit.Revit.Core/Commands/AvailabilityPreset.cs`) — an unrecognised preset logs `Log.Warning` and falls back to `"document-open"`, and the button still works. `highlight` should degrade the same way: fall back to `None` (no badge) with a clear warning, and the rest of the module (and that specific button) should still load and function normally.

**Also fix the error message for this field.** Even before this task's fallback lands, confirm `SetError`'s message actually surfaces the specific field/value/allowed-values detail to the module author (Output window / Module Management dialog) — `HumlDeserializeException.Message` already names the field and bad value clearly; today only the generic `"Failed to parse module.huml"` wrapper reaches the user-facing surfaces, with the specific detail only visible in the raw Serilog file sink.

**Context:** Discovered via a real production log while validating TASK-058: `[line 52, col 23] Key 'highlight': Value "updated" is not a valid member of enum 'ModuleHighlightMode'.` Ref: `.claude/rules/huml.md`'s "When adding or editing a module.huml schema field: decide the failure mode" section, which this task is the first worked instance of.

**Note:** achieving soft-fail for a currently-native-enum field requires either (a) converting `Highlight` to a `string?` + manual `TryParse`-style helper (mirrors `AvailabilityPresetParser` exactly), or (b) a custom `HumlConverter<ModuleHighlightMode>` registered in `ModuleLoader.cs`'s `KebabCaseOptions.Converters` that catches an unrecognised value and returns `None` instead of throwing. Pick whichever keeps the existing `ModuleHighlightMode?`-nullable-override design from TASK-058 intact.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 An invalid highlight value at the module level (ModuleManifest.Highlight) logs a clear warning naming the bad value and falls back to None, without failing the module's load
- [x] #2 An invalid highlight value on an individual button or dropdown item (the TASK-058 per-button/per-item override) logs a clear warning and suppresses that button's own badge (the same observable behaviour as an explicit "none" override), without failing the module's load or affecting any other button
- [x] #3 The warning message names the offending field, the invalid value, and the allowed values (none/new/update-available)
- [x] #4 A module with a valid manifest otherwise still loads and builds its ribbon normally when only a highlight value is invalid
- [x] #5 Existing valid highlight values (module-level and per-button) continue to deserialize and apply exactly as before (TASK-037/TASK-058 behaviour unchanged)
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Custom `HumlConverter<ModuleHighlightMode>` (`HighlightModeConverter`, `Loader/HighlightModeConverter.cs`),
registered in `ModuleLoader.cs`'s `KebabCaseOptions.Converters` alongside `GuidConverter` — not a
string+parser rewrite. Investigated whether huml-dotnet has STJ parity here (source available locally,
web search): STJ has the identical `JsonConverter<TEnum>`-vs-`TEnum?` limitation, and its fix
(`JsonConverterFactory`) has no huml-dotnet equivalent yet — but verified directly in huml-dotnet's
`HumlConverterT.cs`/`ConverterCache.cs` that a subclass overriding `CanConvert` to accept both
`ModuleHighlightMode` and `ModuleHighlightMode?` dispatches correctly today (no upstream fix needed),
since `ConverterCache.TryGet` calls `CanConvert` polymorphically. This keeps `ModuleHighlightMode` a
real enum everywhere — zero changes to `ModuleManifest`/`ButtonConfig`/`PulldownItem`/`RibbonBuilder`/
`AdWindowsBridge` — smaller footprint than the originally-planned string+parser mirror of
`AvailabilityPresetParser`. Trade-off surfaced and accepted: the converter's `Read()` can't return an
actual null for a value-type T, so an invalid per-button/per-item value is indistinguishable from an
explicit "none" (both become `ModuleHighlightMode.None`) — AC #2 was amended from "inherits module
default" to "suppresses that button's own badge" to reflect this. New test fixture
`module-with-invalid-highlight.huml` + 2 new deserialization tests confirm the reported bug
(`highlight: "updated"`) no longer throws.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Follow-up: huml-dotnet shipped HumlConverterFactory + automatic Nullable<T> converter unwrapping in 0.2.0-beta.2, directly fixing https://github.com/primeBeri/huml-dotnet/issues/30 (the issue filed as this task's companion action). Bumped Directory.Packages.props Huml.Net to 0.2.0-beta.2 and removed HighlightModeConverter's CanConvert override (now redundant — the library auto-unwraps Nullable<ModuleHighlightMode> for the plain HumlConverter<ModuleHighlightMode> registration). Updated .claude/rules/huml.md's version-history and 'decide the failure mode' sections to record the fix and warn against re-adding a CanConvert override on 0.2.0-beta.2+. Full solution build (0 warnings/errors) and full headless suite (183/183) reverified after both the version bump and the converter simplification.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
**What changed:** New `HighlightModeConverter : HumlConverter<ModuleHighlightMode>`
(`src/RadKit.Revit.Core/Loader/HighlightModeConverter.cs`), registered in `ModuleLoader.cs`'s
`KebabCaseOptions.Converters` alongside the existing `GuidConverter`. It overrides `CanConvert` to
match both `ModuleHighlightMode` (module-level `ModuleManifest.Highlight`) and `ModuleHighlightMode?`
(the TASK-058 per-button/per-item overrides on `ButtonConfig`/`PulldownItem`), and its `Read()`
recognises `"none"`/`"new"`/`"update-available"`, logging a `Log.Warning` (naming the bad value,
allowed values, and HUML line number) and returning `ModuleHighlightMode.None` for anything else —
instead of Huml.Net's native enum deserialization throwing `HumlDeserializeException` and aborting
the entire manifest parse.

**Why:** `highlight: "updated"` (a typo for `"update-available"`) was taking a module's ENTIRE load
down over one cosmetic badge field — reported via a real production log while validating TASK-058.

**Design investigation (at the user's request):** checked whether this is a feature gap between
huml-dotnet and System.Text.Json, since huml-dotnet aims for STJ parity. Confirmed via web search
that STJ has the *identical* limitation (`JsonConverter<TEnum>` doesn't auto-apply to `TEnum?`) and
its general fix (`JsonConverterFactory`) has no huml-dotnet equivalent — a real, narrow parity gap,
not needed for this one-concrete-type case but worth a companion upstream issue for
[TASK-061](task-061)'s broader audit (drafting separately, not part of this task). For this task,
verified directly in the huml-dotnet source that overriding `CanConvert` in a converter subclass
works correctly today — `ConverterCache.TryGet` dispatches to it polymorphically — no upstream
change needed.

**Design pivot during planning:** originally planned a string+parser rewrite (mirroring
`AvailabilityPresetParser`) before confirming the converter route was viable; the converter is
smaller-footprint (zero changes to `RibbonBuilder`/`AdWindowsBridge`/the SDK POCOs' types) but has one
real trade-off, surfaced and accepted: `Read()` cannot return an actual C# `null` for a value-type
`T`, so an *invalid* per-button/per-item value is indistinguishable from an *explicit* `"none"` once
inside the converter — both become `ModuleHighlightMode.None`. **AC #2 was amended** from "falls back
to inheriting the module-level default" to "suppresses that button's own badge (same as explicit
none)" to match what's actually achievable — the only way to preserve the finer distinction would
have been the string+parser route.

**Tests:** New fixture `module-with-invalid-highlight.huml` (module-level AND per-button invalid
`highlight: "updated"`) + 2 new xUnit tests confirming deserialization succeeds (no throw) and both
fall back to `ModuleHighlightMode.None`. Also fixed a pre-existing Markdown formatting bug in
`huml.md` from the TASK-058 edit (the `availability` section's trailing description line had gotten
separated from its table). Full headless suite: 183/183 passing (181 existing + 2 new). Full solution
build: 0 warnings, 0 errors. `RibbonBuilder`/`AdWindowsBridge` remain untouched and untestable
headlessly (same wall as TASK-058) — manual in-Revit verification steps are documented in the plan
but not exercised in a live session this pass.

**Docs:** `.claude/rules/huml.md` — updated the `highlight` field row, the TASK-058 overrides
subsection (noting the invalid-collapses-to-none behaviour), and the "decide the failure mode" rule's
option #2 with the full `CanConvert`/nullable/STJ-parity writeup as a worked example for future
schema-field decisions (feeds directly into TASK-061).
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
