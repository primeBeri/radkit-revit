---
id: TASK-117
title: >-
  Before the 1.0 bootstrap and config freeze: owned-file sync for the Core
  apply, and remove the deprecated store-url
status: Done
assignee:
  - '@claude'
created_date: '2026-07-05T10:56:00Z'
updated_date: '2026-12-10T13:34:14Z'
labels:
  - updater
  - route-to-v1
  - should-v1
milestone: m-4
dependencies: []
priority: medium
type: task
ordinal: 32100
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
(1) CoreStagedUpdate.Apply overlays the payload (src/RadKit.Revit.Bootstrap/CoreStagedUpdate.cs:27-33), so files a new Core drops linger and can hide missing-runtime bugs (the same class as TASK-112). The apply runs inside RadKit.Revit.Bootstrap, which is never self-updated (:35-36, :141). Every 1.x install therefore keeps the 1.0 apply semantics until the bundle is reinstalled (V1-44), so this change must land before 1.0 or it will never reach self-updated installs. The install directory is the folder holding Bootstrap.dll (Bootstrap.cs:27). In a dev deploy that is %APPDATA%\Autodesk\Revit\Addins\{year}\, shared with other add-ins, so the sync may delete only files RAD·kit installed.

(2) CoreConfig.StoreUrl (CoreConfig.cs:22, :116-119) has been deprecated since TASK-091. Remove it before 1.0.0 so the frozen config.huml schema (V1-27) does not carry a dead key. 0.9.x files containing store-url still parse, because Huml.Net skips unknown keys by default (UnmappedMemberHandling = Skip) and ConfigLoader.cs:22 does not override it. Record this change to docs/decisions/2026-07-05-update-sources-model.md:34 ("remove post-V1") as an owner decision.

Related: the Bootstrap-to-Core contract (TASK-165; its AC#7 binding rule) and the restart-path rollback (TASK-162) both touch CoreStagedUpdate; TASK-177 AC#4 drops store-url from the core-config.md example. Both halves of this task are on the freeze-gate list; the owned-file apply is Bootstrap code, so it reaches installs only through a bundle reinstall.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The Core payload carries an owned-file manifest. The bootstrap deletes only files listed in the previous manifest and absent from the new one, and never deletes RadKit.Revit.Bootstrap.dll, RadKit.addin or unlisted files.
- [x] #2 Deletions are journaled and restored by the backup-done recovery path, the same as overwrites (headless CoreStagedUpdateTests).
- [x] #3 The manifest format is part of the V1-44 Bootstrap-to-Core contract document.
- [x] #4 store-url is removed from CoreConfig, its Normalize branch and CoreConfigTests; a headless test shows a 0.9.x config.huml containing store-url still loads with every other value intact; core-config.md and the decision record are updated.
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
**Design (decided here):**
- **One manifest name, already in use:** `RadKit.deployed-files.txt`. The dev deploy writes it in `Addins\{year}\` since TASK-112
  (bare file names, one per line). Since this task, the build also writes it into Core's output, and the bundle carries
  it in `Contents/{year}/`. So the payload's copy is the new manifest, and the installed copy (from the dev deploy or a
  previous bundle) is the previous one.
- **Deletions are** names in the previous manifest, absent from the new one and from the payload, existing as files.
  Only bare file names count (no separators, no `..`, not rooted). Never `RadKit.Revit.Bootstrap.dll`, `RadKit.addin` or
  the manifest itself. With no previous manifest, or none in the payload, nothing is deleted.
- **Journal:** `delete={name}` lines after `step=begin`, before the backup. Deleted files are backed up with the
  overwrite set before `backup-done`, so every restoring path (`backup-done`, `copy-done` unconfirmed, `start-failed`,
  the in-process failure) brings them back. Step lines and the reader are unchanged (they filter on `step=`).
- **A failed delete** (AV, indexer) is not fatal. It is logged, and the name is appended to the installed manifest, so
  the next update retries it (the TASK-112 rule).

**Task 1:** Bootstrap owned-file sync
**Complexity:** Complex
**Skills:** Radberi-TDD
**Description:** `src/Shared/CoreStagingLayout.cs` gets `OwnedFilesManifestName` and `JournalDeletePrefix`.
`src/RadKit.Revit.Bootstrap/CoreStagedUpdate.cs` → `ApplyValidated`: compute the deletions (a pure internal static, so
it can be tested), journal them, back them up, delete them after the overlay and before `copy-done`. Headless tests go
in `CoreUpdateTests.cs` (`CoreStagedUpdateTests`). Rules: `updater-core.md`, `testing.md`.
**Acceptance Criteria:**
- Seen red, then green:
  - (a) a dropped listed file is deleted, backed up and journalled;
  - (b) an unlisted file is untouched, and so are a listed Bootstrap dll, `RadKit.addin` and the manifest;
  - (c) no previous manifest, or none in the payload, deletes nothing;
  - (d) entries that are not bare names are ignored;
  - (e) `backup-done` recovery restores a deleted file;
  - (f) an unconfirmed start (`copy-done`) restores a deleted file;
  - (g) a locked file survives, and its name stays listed in the installed manifest.
- Existing Core-apply tests still pass.

**Task 2:** The build and the bundle produce the manifest
**Complexity:** Standard
**Skills:** None
**Description:**
- The Core csproj gets a target after `GenerateAddinManifest` that writes `$(TargetDir)RadKit.deployed-files.txt` from
  the same runtime set as `DeployAddin` (one item definition, shared). The dev deploy's `RemoveStaleAddinFiles` is
  unchanged and still writes the `Addins` copy itself.
- `tools/pack-bundle.ps1` copies the manifest, requires it, and checks that it lists exactly `Contents/{year}`'s files
  other than itself.

Rules: `build.md`, `build-release.md`.
**Acceptance Criteria:**
- Each year's bundle contains the manifest, and the pack's consistency check passes.
- The dev deploy is unchanged: the `Addins` list is still written by `RemoveStaleAddinFiles`.

**Task 3:** Remove store-url
**Complexity:** Standard
**Skills:** Radberi-TDD, huml-dotnet
**Description:**
- Remove `CoreConfig.StoreUrl` and its `Normalize` branch, and update `CoreConfigTests`.
- Add a test that a 0.9.x `config.huml` with `store-url` loads with every other value intact.
- Regenerate the golden corpus (`RADKIT_UPDATE_GOLDEN=1`). `full-config.huml` keeps `store-url`, as the 0.9.x key.
- Docs: `core-config.md`, the decision record `docs/decisions/2026-07-05-update-sources-model.md` (removed by TASK-117,
  under roadmap r1 and the standing delegation; the owner can reverse it at the freeze gate), and the design spec
  sample.

Rules: `huml-schema.md`.
**Acceptance Criteria:** TASK-117 AC#4.

**Task 4:** Contract and rule documents
**Complexity:** Standard
**Skills:** None
**Description:**
- `docs/conventions/compatibility.md` › Bootstrap to Core: an owned-file manifest row, and `delete=` lines in the
  journal row (AC#3).
- `.claude/rules/updater-core.md`: replace "The overlay leaves dropped files behind (accepted)", with a history entry.
- The `CoreStagedUpdate` remarks.
- `BootstrapContractTests` pins the new constants.

**Task 5:** Validation
- Standard verification on R25/R26/R27.
- The bundle tier: `pack-bundle.ps1` with a fake AppData.
- A Revit smoke on 2025, 2026 and 2027:
  - with the branch deployed, add a dummy `RadKit.Obsolete117.dll` listed in the `Addins` manifest, and an unlisted
    `Unlisted117.dll`;
  - stage the branch's Core built as `1.0.0-test.2` (that year's `Contents/{year}`);
  - start Revit. **Expect:** `bootstrap.log` names the deletion; the obsolete dll is gone and the unlisted one stays;
    Core starts and confirms.
  - Afterwards, restore the dev deploy.
- Record the result in the RC record and the checklist (RC-82).

**Task 6:** End-of-plan review: it has a Complex task, so Pass 1 by the `Radberi-ProductionReadiness` agent.
**Task 7:** Learning capture (may be empty): the `updater-core.md` sweep.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implemented: 888515e (Bootstrap sync), 204a94d (build/bundle manifest), cb04b12 (store-url), 12c6c7a (contract docs), 8e332e5 + b2956fb (Pass 1 fixes). Design: the owned-file manifest is TASK-112's RadKit.deployed-files.txt, now also written into Core's TargetDir by GenerateOwnedFileManifest and carried in Contents/{year} by pack-bundle.ps1 (which checks it lists exactly the payload). Bootstrap: deletions = installed list minus staged list and payload, matched to the install dir's real entries (never File.Exists: Windows aliases), never the Bootstrap, any *.addin or the manifest, nothing without both lists; journalled as delete= lines after step=begin and backed up before backup-done, so every restore path brings them back; the installed list is rewritten as staged names the payload placed plus failed deletes. Pass 1 (Radberi-ProductionReadiness): Important #1 trailing-dot alias deleted RadKit.addin (reproduced in a red test, fixed); #2 huml.md sweep miss (fixed); #3 list self-enforced + no *.addin (done); #5-#7 done; #4 declined (consistent with the overwrite set); re-check confirmed. Out of scope: DRAFT-002 -> TASK-281 (dev-deploy list aliasing/collisions; Mop-up, post-v1). store-url removal recorded in the decision record as decided under roadmap r1 and the standing delegation, reversible at the freeze gate. Verification: standard R25/R26/R27 on b2956fb (1267/1267 each, 0 warnings, samples, format); bundle tier (pack-bundle: manifest OK each year; a phantom name fails the pack); Revit smoke RC-82.9 on 25.5/26.5/27.3, run on the final Bootstrap.

Comments:
--------------------------------------------------
#1 - 2026-12-07 09:12 (UTC)
P0b backlog rewrite (2026-12 audit): update (owned-file Core apply and store-url removal before the freeze), m-7 -> m-4. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-001.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:52Z

---

P0b backlog rewrite (2026-12 audit): update (owned-file Core apply and store-url removal before the freeze), m-7 -> m-4. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-001.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Two freeze-gate items, landed before 1.0 because the Bootstrap is never self-updated.

**A Core update now removes the files the new Core no longer installs.** Before, the apply overlaid the payload, so dropped files lingered for every 1.x install.
- The owned-file manifest is TASK-112's RadKit.deployed-files.txt. Core's build now writes it into its output, and the bundle carries it in Contents/{year}; pack-bundle checks that it lists exactly the payload.
- The Bootstrap deletes a file only when the installed list names it, the staged list and the payload do not, and the name is a real entry of the install directory. It never deletes the Bootstrap, any .addin or the manifest, and it deletes nothing without both lists.
- Deletions are journalled (delete=) and backed up before backup-done, so every restore path brings them back.
- The installed list is rewritten as what the payload placed. A file that cannot be deleted now stays listed, and the next update retries it.

**store-url is gone from CoreConfig.** A 0.9.x config.huml carrying it loads with every other value intact and no warning. The decision record, core-config.md and the design spec are updated.

The contract (compatibility.md › Bootstrap to Core) gains the manifest row and the delete= journal lines, pinned by BootstrapContractTests.

Review: Pass 1 found that Windows resolves 'RadKit.addin.' to RadKit.addin, so a damaged list could delete RAD·kit's entry. This was reproduced red and fixed; the re-check confirmed it. Out of scope: TASK-281 (the dev deploy's own list, dev installs only).

Verification: standard verification on R25/R26/R27; the bundle tier; a Revit smoke on 2025, 2026 and 2027 (RC-82.9) on the final Bootstrap.
<!-- SECTION:FINAL_SUMMARY:END -->
