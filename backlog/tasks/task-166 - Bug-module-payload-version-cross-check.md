---
id: TASK-166
title: 'Bug: module payload version cross-check'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:51Z'
updated_date: '2026-12-10T04:14:13Z'
labels:
  - must-v1
milestone: m-4
dependencies:
  - TASK-125
references:
  - docs/audit/2026-12/06-roadmap.md
priority: high
type: bug
ordinal: 31100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
A downloaded module payload is not checked against the catalogue entry that offered it, so a mislabelled zip can install a different or older version than the one shown (V1-31, V1-05).

- **Tier (after decisions):** must-v1 (bug) · V1-31, V1-05 · Size S · Phase P2 · Owner legs: none
- **Depends on:** TASK-125, whose gate it extends at the same `CheckInstallable` call sites (N-07 AC#1 → TASK-125 → N-11, D-17)
- **Decisions applied:** none
- **Source:** 06 §3 N-11 (04 T-11, DS-07, R6; 05 R-07)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A payload whose `module.huml` version differs from the catalogue entry is rejected before any unload, and the message names both versions (headless)
- [x] #2 On the update path, a payload that is not strictly newer than the installed module is rejected (headless)
- [x] #3 The installed module is untouched in every rejection, and the rejection appears in the same Output block
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [ ] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [ ] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [ ] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [ ] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [ ] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
> **Execution:** This plan is implemented via `Radberi-PlanExecute`. Self-approved under the owner's standing delegation.

# TASK-166: module payload version cross-check

**Task 1:** The staging check on the payload's version
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- **Signature.** `UpdateStaging.StageFromZip(Guid expectedGuid, Stream zipContent, SemVersion? offeredVersion = null, string? installedVersion = null)`.
- **Where the check runs.** In `PromoteTmpToStaged`, after the GUID check and before `CheckInstallable`. Nothing is staged and no earlier staged content is replaced.
  - **AC1:** the payload's `module.huml` version must equal `offeredVersion`. The message names both versions.
  - **AC2:** the payload's version must be strictly newer than `installedVersion`, when that parses. An unparseable installed version is not checked, because Compare never offers one.
- **The call site.** `UpdateModulesFlow.ApplyUpdates` passes `update.Entry.Version` and the freshly snapshotted `record.Manifest.Version`, so a hot-reload since the check counts.
- **Failure handling.** A throw is caught by the item's catch and reported as Failed in the same Output block (AC3). It happens before `ApplyStagedModule`, so there is no unload.
- **Install from file** passes neither version: a file chosen on purpose may reinstall or downgrade (TASK-168). This is a minor call, to be recorded.
- **Rules:** `updater.md`, `loader-gate.md`.
- **Tests:** headless, in UpdateStagingTests:
  - an offered-version mismatch, which names both versions;
  - an equal payload and an older payload, which are each rejected;
  - an unparseable installed version, which stages;
  - in each rejection, an earlier staged update survives untouched and the installed folder is untouched.

**Acceptance Criteria:**
- The three task ACs, each with a headless test seen failing first.

**Task 2:** Validation. Run the standard verification on all three years and raise the test-count floor. No Revit tier: the check is pre-unload staging code, and the flow's catch is unchanged.

**Task 3:** End-of-plan review. The plan has three or fewer Standard tasks, so it is an inline self-review against `updater.md`.

**Task 4:** Learning capture. Probably nothing to record.
<!-- SECTION:PLAN:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## TASK-166: module payload version cross-check

**Problem.** A downloaded module was not checked against the catalogue entry that offered it. A mislabelled zip could install a different version, or an older one, than the one shown (V1-31, V1-05).

**Change.**
- **New parameters.** `UpdateStaging.StageFromZip` now takes the offered version and the installed version.
- **Where the check runs.** In `PromoteTmpToStaged`, after the GUID check and before the compatibility gate. That is before anything is staged, and so before any unload. The downloaded `module.huml` must:
  - declare the version it was offered as. On a mismatch the message names both: "it was offered as 1.2.0, but the downloaded module.huml declares 1.3.0";
  - be newer than the installed version: "the downloaded version 1.2.0 is not newer than the installed 1.5.0".
- **The call site.** Update Modules passes `update.Entry.Version` and the installed version from a fresh loader snapshot, so a hot-reload since the check counts.
- **On rejection.** The installed module and any earlier staged update stay untouched. The item is reported as Failed in the same Output block, through the existing per-item catch.
- **Rule.** `rules/updater.md` updated (the StageFromZip line).

**Minor calls:**
- Install from file passes no versions: a file the user chose on purpose may reinstall or downgrade (TASK-168).
- An installed version that does not parse is not compared: the update check never offers one.

**Tests.** Headless (count 1066 → 1071):
- a mislabelled payload, which names both versions;
- the installed version again, and an older one, which are each rejected;
- in each rejection, the installed folder and the earlier staged update are byte-identical afterwards;
- the offered newer version stages, including when the installed version is unparseable.

**Test plan, run in this session:**
- Standard verification on 2025, 2026 and 2027: builds warning-clean, headless 1071/1071 on each, format clean.
- No Revit tier: the check is pre-unload staging code, and the flow's catch is unchanged.

**Review.** Inline self-review against `rules/updater.md`, since this is a one-task Standard plan; no findings.

**Drafts:** none.
<!-- SECTION:FINAL_SUMMARY:END -->
