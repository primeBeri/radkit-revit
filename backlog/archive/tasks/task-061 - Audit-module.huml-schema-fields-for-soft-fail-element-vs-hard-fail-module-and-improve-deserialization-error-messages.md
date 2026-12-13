---
id: TASK-061
title: >-
  Audit module.huml schema fields for soft-fail-element vs hard-fail-module, and
  improve deserialization error messages
status: Done
assignee: []
created_date: '2026-07-01T14:13:00Z'
updated_date: '2026-12-07T09:13:40Z'
labels:
  - huml
  - robustness
  - tech-debt
milestone: m-7
dependencies:
  - TASK-060
references:
  - src/RadKit.Revit.SDK/ModuleManifest.cs
  - src/RadKit.Revit.SDK/Config/ButtonConfig.cs
  - src/RadKit.Revit.SDK/Config/PulldownItem.cs
  - src/RadKit.Revit.SDK/Config/PanelConfig.cs
  - src/RadKit.Revit.SDK/Config/RibbonConfig.cs
  - src/RadKit.Revit.Core/Loader/ModuleLoader.cs
  - .claude/rules/huml.md
modified_files:
  - src/RadKit.Revit.Core/Loader/LenientEnumConverter.cs
  - src/RadKit.Revit.Core/Loader/HighlightModeConverter.cs
  - src/RadKit.Revit.Core/Loader/ModuleLoader.cs
  - src/RadKit.Revit.Core/Loader/GuidConverter.cs
  - src/RadKit.Revit.SDK/ModuleManifest.cs
  - src/RadKit.Revit.SDK/Config/ButtonConfig.cs
  - src/RadKit.Revit.SDK/Config/PulldownItem.cs
  - src/RadKit.Revit.SDK/Config/RibbonConfig.cs
  - src/RadKit.Revit.SDK.Tests/ModuleManifestDeserializationTests.cs
  - src/RadKit.Revit.SDK.Tests/ModuleLoaderTests.cs
  - src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj
  - src/RadKit.Revit.SDK.Tests/TestData/module-with-invalid-status.huml
  - src/RadKit.Revit.SDK.Tests/TestData/module-with-invalid-log-level.huml
  - src/RadKit.Revit.SDK.Tests/TestData/module-with-invalid-button-type.huml
  - .claude/rules/huml.md
priority: low
ordinal: 59000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** `.claude/rules/huml.md` now documents a rule ("When adding or editing a module.huml schema field: decide the failure mode") requiring every schema field to have a deliberate soft-fail-the-element vs hard-fail-the-module decision — but the rule was only just written, prompted by discovering `ModuleHighlightMode.Highlight` had silently defaulted to hard-fail (as every native-enum field does, whether intended or not) with no field-specific error message reaching the module author. No systematic audit of the EXISTING schema against this rule has been done.

**Outcome:** Walk every field on `ModuleManifest`, `ButtonConfig`, `PulldownItem`, `PanelConfig`, `RibbonConfig` (and any other module.huml-mapped POCO in `src/RadKit.Revit.SDK/`) and, for each, explicitly classify it as soft-fail (cosmetic/advisory — apply a safe default + warning, module keeps loading) or hard-fail (structural/identity — a bad value can't be safely defaulted, module correctly lands in `ModuleState.Error`). Record the classification in each field's doc comment. Where a field is currently hard-failing but should soft-fail (mirroring the `highlight` fix from its own dedicated task), convert it using the same pattern established there (`string?` + manual `TryParse` helper, or a custom `HumlConverter<T>`).

**Also improve deserialization error messages generally**, not just for `highlight`: confirm every `SetError(record, ..., ex)` call site in `ModuleLoader.LoadModule` surfaces the specific, actionable detail from the underlying exception (field name, bad value, allowed values) to whatever the module author actually sees (Output window / Module Management dialog / log), not just a generic wrapper string with the real detail buried in a raw stack trace only visible in the file sink.

**Depends on** the `highlight`-specific soft-fail task landing first — it's the worked example this audit should generalize from.

Ref: `.claude/rules/huml.md`'s failure-mode rule section (added alongside this task).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Every field on ModuleManifest, ButtonConfig, PulldownItem, PanelConfig, and RibbonConfig has an explicit soft-fail/hard-fail classification recorded in its doc comment
- [x] #2 Any field reclassified from hard-fail to soft-fail during this audit is converted to actually soft-fail (safe default + warning, module keeps loading), following the pattern established by the highlight fix
- [x] #3 Any field that should remain hard-fail is left as-is, with the doc comment explicitly stating why (identity/structural field, unsafe to default)
- [x] #4 Every SetError call site in ModuleLoader.LoadModule surfaces the specific field/value detail from the underlying exception to the module author, not just a generic wrapper message
- [x] #5 A findings summary (which fields were reclassified, which were confirmed as correctly hard-fail) is captured in the task's final summary or a .claude/rules/ update
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Shared `LenientEnumConverterFactory` (`Loader/LenientEnumConverter.cs`, new) replaces the bespoke `HighlightModeConverter` (deleted) — a single `HumlConverterFactory` producing `LenientEnumConverter<TEnum>` (non-nullable, fixed fallback) or `LenientNullableEnumConverter<TEnum>` (nullable, falls back to null) per requested enum type. Both build their accepted-name map via `HumlNamingPolicy.KebabCase.ConvertName` over `Enum.GetValues<TEnum>()`, kept in lockstep with Huml.Net's own native `EnumNameCache` mapping. Registered in `ModuleLoader.cs`'s `KebabCaseOptions.Converters` alongside `GuidConverter`.

Two fields reclassified from implicit hard-fail to soft-fail: `ModuleManifest.Status` (→ `Development` fallback) and `ModuleManifest.LogLevel` (→ `null`/absent fallback, via the nullable-returning converter so "invalid" maps to the field's own "omitted" semantic rather than a confusable fixed member). `Highlight` (TASK-060) was refactored into the same factory, unchanged behaviour.

`ButtonConfig`/`PulldownItem.Type` was audited and deliberately KEPT hard-fail (user decision during planning) — it is the structural discriminator with no safe default. Instead, `ModuleLoader.LoadModule`'s Step-1 catch (and the shadow-copy/assembly-load/OnLoad catches) now fold `ex.Message` into `record.ErrorMessage` (not just `record.Error`), because `ModuleManagementDialog.BuildModuleRow` renders only `ErrorMessage` — previously the rich `HumlDeserializeException` detail (field + bad value + line) was discarded from the one surface an author actually looks at, visible only in the Serilog file sink / Output Log pane. `GuidConverter.Read` was also upgraded to throw a message naming the bad value + line (was a context-free `Guid.Parse` `FormatException`) so a malformed `guid` — which stays hard-fail — is diagnosable through the same enriched path.

Every field on `ModuleManifest`, `ButtonConfig`, `PulldownItem`, `RibbonConfig`/`PanelConfig` now carries an explicit soft-fail/hard-fail classification in its doc comment, including the rationale. Caught and fixed a pre-existing doc discrepancy: both `Availability` doc comments claimed the omitted-field default was `"always"`; the actual `AvailabilityPresetParser.TryParse` default is `"document-open"` — code was already correct, only the docs were wrong.

One gap surfaced during the audit but out of scope for this task: `MinCoreVersion` is classified hard-fail (a compatibility gate) but is not actually enforced anywhere in `Validate()` — filed as TASK-062 rather than fixed inline (this task was about failure-mode classification of enum fields + error-message surfacing, not adding new validation logic).

Tests: 16 new headless xUnit tests (module-level invalid status/log-level fixtures, a hard-fail button-type fixture + deserialize-throws test, valid-member round-trip theories for Status/LogLevel/Highlight, and a `ModuleLoaderTests` case proving the enriched `ErrorMessage` actually reaches the field the dialog binds). Full suite: 199/199 passing (183 pre-existing + 16 new). Full solution build: 0 warnings, 0 errors.

`.claude/rules/huml.md`: added the missing `log-level` schema row (previously undocumented entirely), updated `status`/`highlight`/`type` rows and the highlight-overrides section, replaced the "decide the failure mode" rule's converter guidance to recommend `LenientEnumConverterFactory` as the preferred mechanism over one-bespoke-converter-per-enum, added the nullable-converter mitigation note for the None-vs-absent trade-off, and replaced the "still deferred" closing paragraph with the full audit findings table.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:13:40Z

---

P0b backlog rewrite (2026-12 audit): archived because its milestone, m-7 M-Docs, is retired (02 m-7 verdict and H-11; 06 §2 row 0a and §5). The task is Done; nothing replaces it.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
**What changed:** Completed the schema-wide audit `.claude/rules/huml.md`'s "decide the failure mode" rule called for, and closed the error-message gap TASK-060 flagged as follow-up work.

**Audit (AC #1/#3):** every field on `ModuleManifest`, `ButtonConfig`, `PulldownItem`, `RibbonConfig`/`PanelConfig` now has an explicit soft-fail/hard-fail classification in its doc comment. Two native-enum fields were reclassified from *implicit* hard-fail to *deliberate* soft-fail: `ModuleManifest.Status` (→ `Development` + warning) and `ModuleManifest.LogLevel` (→ `null`/absent + warning). `ButtonConfig`/`PulldownItem.Type` was audited and *kept* hard-fail by explicit decision (structural discriminator, no safe default exists) — documented as such rather than converted.

**Mechanism (AC #2):** built a shared `LenientEnumConverterFactory` (`Loader/LenientEnumConverter.cs`) using Huml.Net 0.2.0-beta.2's `HumlConverterFactory` — the feature filed as [primeBeri/huml-dotnet#30](https://github.com/primeBeri/huml-dotnet/issues/30) during TASK-060, anticipating exactly this broader audit. One factory now serves `Status`, `LogLevel`, and `Highlight` via two small generics (`LenientEnumConverter<TEnum>` / `LenientNullableEnumConverter<TEnum>`), replacing and deleting the TASK-060 bespoke `HighlightModeConverter`. Adding a future soft-fail enum is one branch in the factory, not a new class.

**Error surfacing (AC #4):** every exception-bearing `SetError` call site in `ModuleLoader.LoadModule` (manifest parse, shadow copy, assembly-load/instantiate, `OnLoad`) now folds the underlying exception's message into `record.ErrorMessage` — the field `ModuleManagementDialog` actually renders. Previously only a generic wrapper string reached that dialog; the actionable detail (field name, bad value, line/column) was reachable only via the Serilog file sink. `GuidConverter` was also upgraded to produce a diagnosable message on a malformed GUID.

**Findings (AC #5):** recorded as a table in `.claude/rules/huml.md` (superseding the old "still deferred" note). No field needed to move soft-fail → hard-fail. One incidental gap surfaced (`MinCoreVersion` is classified hard-fail but not actually validated anywhere) — filed as TASK-062 rather than fixed inline, since it's a missing-validation gap, not a failure-mode reclassification. A pre-existing doc/code discrepancy on `Availability`'s default value ("always" documented vs. "document-open" actual) was also caught and fixed (doc only — code was already correct).

**Tests:** 16 new headless xUnit tests. Full suite 199/199 passing. Full solution build 0 warnings/errors.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
