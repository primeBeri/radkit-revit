---
id: TASK-063
title: >-
  Fix lenient-enum integer branch (always throws) + direct converter tests
  (QC-01, QC-20)
status: Done
assignee: []
created_date: '2026-07-02 21:20'
updated_date: '2026-07-03 08:11'
labels:
  - route-to-v1
  - bug
milestone: m-14
dependencies: []
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
priority: high
ordinal: 61000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The TASK-060/061 lenient converters' integer-scalar branch calls Enum.IsDefined(typeof(TEnum), long) against int-backed enums, which throws ArgumentException for ANY integer value — so `status: 2` hard-fails the whole manifest parse, defeating the soft-fail purpose. Both LenientEnumConverter and LenientNullableEnumConverter are affected (src/RadKit.Revit.Core/Loader/LenientEnumConverter.cs:64-69, :134-139). The branch is untested because all soft-fail fixtures use string values; add direct converter tests (including GuidConverter) so this class of bug is caught at the converter level.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 An integer scalar with a valid ordinal (e.g. status: 2) deserialises to the corresponding enum value without throwing, in both the non-nullable and nullable converters
- [x] #2 An out-of-range integer logs the standard soft-fail warning and returns the fallback (None / Development / null) instead of aborting the manifest parse
- [x] #3 Direct unit tests exist for GuidConverter, LenientEnumConverter and LenientNullableEnumConverter covering string, integer (valid + out-of-range), null and wrong-node-kind inputs
- [x] #4 Full headless suite green
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Fixed both converters' integer branch: replaced Enum.IsDefined(typeof(TEnum), long) with a Dictionary<long, TEnum> built via Convert.ToInt64(member) in each ctor (underlying-type-safe for any enum backing type). Added HumlConverterDirectTests (18 tests): direct HumlScalar/HumlSequence node construction (public ctors confirmed on Huml.Net 0.2.0-beta.2) for GuidConverter + both lenient converters, plus a full-pipeline manifest test with status/highlight/log-level as integer scalars proving Huml routes ScalarKind.Integer into the converters. huml.md updated with the Enum.IsDefined gotcha. No tech debt created. Suite: 217 passed / 0 failed.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
QC-01 fixed: integer scalars (e.g. `status: 2`) now soft-fail/resolve correctly in LenientEnumConverter and LenientNullableEnumConverter instead of throwing ArgumentException and aborting the manifest parse. QC-20 closed: direct converter-boundary tests exist for all three custom converters (string, integer valid/out-of-range, null, wrong-node-kind) plus an end-to-end integer-scalar pipeline test. Commit on feat/rv1-a-hygiene-sweep.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
