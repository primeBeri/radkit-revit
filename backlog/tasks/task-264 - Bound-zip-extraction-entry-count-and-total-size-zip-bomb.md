---
id: TASK-264
title: 'Bound zip extraction: entry count and total size (zip bomb)'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T02:31:44Z'
updated_date: '2026-12-11T15:15:15Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
ordinal: 33590
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-168 (Pass 1, out of scope, pre-existing). UpdateStaging.ExtractZipContained has no bound on entry count or uncompressed size; Install from file now lets a user-picked zip reach it, besides configured sources. Add limits (e.g. 10 000 entries, a few hundred MB) that fail with a clear reason and remove the partial extraction.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 Extraction stops past a bounded entry count and total uncompressed size, with a reason naming the limit, and removes the partial extraction (headless test)
- [ ] #2 Update downloads and Install from file share the bound
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Summary

Zip extraction had no bound on entry count or decompressed size, and Install from file lets a user-picked zip reach it. Module zips (updates and Install from file) and Core bundles now extract through one helper, `BoundedZipExtraction`, within `ZipExtractionLimits`:
- **10,000 entries**, checked before anything is written.
- **1 GB decompressed.** This is above the 512 MB download cap, so any zip that may be downloaded can expand beyond its own size.
- The bytes are counted as they are written, not taken from the headers, which the zip's author wrote. A chunk that would pass the limit is never written.

A zip over either limit fails with the reason, for example "the zip holds 12,000 entries; RAD·kit extracts at most 10,000 from one zip.". The callers already remove the partial `.tmp-*` extraction when it throws. Install from file shows the reason followed by "Nothing was installed.".

**Scope call:** the task named only the module extraction. The Core bundle stager had the same unbounded `ExtractToFile` loop and also reads from configured sources, so it uses the same helper. No `ExtractToFile` is left in `src`.

**Rule:** `updater.md` gains one line: extract zips only through `BoundedZipExtraction`.

## Verification

- New tests, seen failing before the stagers used the helper:
  - module zips over the entry and byte limits, with the exact reason and nothing left in the staging root;
  - Install from file over a limit;
  - a zip exactly at both limits, which is staged;
  - a Core bundle over each limit (a theory);
  - the bounded copy stopping before the passing chunk.
- Standard verification on 2025, 2026 and 2027: 1741/1741 each, 0 warnings, format clean.
- No Revit smoke: headless staging logic, covered end to end.
<!-- SECTION:FINAL_SUMMARY:END -->
