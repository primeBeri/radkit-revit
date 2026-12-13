---
id: TASK-175
title: Machine-level config overlay and update policy
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:11:08Z'
updated_date: '2026-12-10T23:59:31Z'
labels:
  - should-v1
milestone: m-4
dependencies: []
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: feature
ordinal: 32300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-19: a BIM manager needs to set update sources and policy for every user on a machine. decision-007 chooses a read-only `%PROGRAMDATA%` overlay beneath each user's `config.huml`, with policy fields that users cannot override. Its schema is on the freeze-gate list.

- **Tier (after decisions):** should-v1 · V1-19 · Size M · Phase P2, before the freeze gate · Owner legs: none
- **Depends on:** none (OD-6 is decided by decision-007)
- **Decisions applied:** decision-007 (the overlay is confirmed; AC#5 adds an all-user deployment example)
- **Source:** 06 §3 N-19 (04 T-21, DS-14; 02 G-23; 01 P-D06, P-E07)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 When a read-only `%PROGRAMDATA%\RadKit\Revit\config.huml` exists, its sources merge beneath the user's
- [x] #2 A policy key in the machine file (proposed `updates:`, with off, notify or allow) governs Update Modules and the startup check, and the user's config cannot override it
- [x] #3 A malformed machine file never stops start-up: it is logged, and the user config still applies
- [x] #4 Headless tests cover merge order and policy precedence in the Revit-free `ConfigLoader`
- [x] #5 The admin guide documents the file, its keys, its precedence and an all-user deployment example (for example GPO or Intune), replacing `installation.md:55-56` together with N-48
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
**Design (Claude's calls, recorded on the task):**
- **The file.** `%PROGRAMDATA%\RadKit\Revit\config.huml` is read-only to RAD·kit: never generated or written. It is
  shared by every Revit year, like the user file.
- **Its keys are only `sources::` and `updates:`.** Its own POCO is `MachineConfig`, so the frozen machine schema stays
  as small as possible. Other keys are skipped (Huml.Net's default) and documented as ignored. `updates:` in a
  user's file is not read; that's the "cannot override" rule.
- **Merge.** The effective sources are the user's, then the machine's beneath them. A machine source equal to a user
  source (same type, and the same repo or location, case ignored) is listed once. Machine entries are validated and
  soft-skipped like the user's, with messages naming the machine file. Locations get env-var expansion, no `{year}`.
- **Policy.** `updates:` takes `allow` (the default when absent), `notify` or `off`.
  - `off`: no start-up check, whatever the user's `check-for-updates` says. Update Modules says updates are turned off
    on this computer and checks nothing.
  - `notify`: the start-up check runs as the user's `check-for-updates` allows. Its notice says the administrator
    installs updates. Update Modules checks and lists the updates in a dialog, with no install and no Core staging.
  - Users can still be stricter (`check-for-updates: false` stops their own start-up check).
  - Install from file… is not governed (AC#2 names Update Modules and the start-up check). Documented.
- **Fail-closed.** A machine file that exists but cannot be read or parsed, or an unknown `updates:` value, logs a
  warning and sets the policy to `off`; an unparseable file also contributes no sources. The rest of the user's config
  applies (AC#3). An admin who wrote a policy meant to restrict; a typo must not open updates to every user.

**Task 1:** The overlay and the policy in `ConfigLoader`
**Complexity:** Complex (a frozen schema; config never fails start-up)
**Skills:** Radberi-TDD, huml-dotnet
**Description:**
- `Config/MachineConfig.cs` (POCO) and the `UpdatePolicy` enum.
- `CoreConfig.UpdatePolicy`, `[HumlIgnore]` so a user file cannot set it.
- `ConfigLoader.Load(…, machineConfigPath)`. An optional path; null means no machine file, so existing callers and
  tests never read the real ProgramData. `ConfigLoader.DefaultMachineConfigPath` is new.
- Headless `MachineConfigTests`:
  - merge order and dedupe;
  - policy values and precedence (a user `updates:` is ignored);
  - fail-closed on a malformed file and on an unknown value;
  - a missing file means `allow` with no change;
  - an invalid machine source is soft-skipped, naming the machine file.

Rules: `huml-schema.md`, `huml.md`.
**Acceptance Criteria:** TASK-175 AC#1, #3, #4. AC#2's precedence is proven headless. The user-only path is unchanged
(the golden corpus is untouched).

**Task 2:** The policy governs Update Modules and the start-up check
**Complexity:** Standard
**Skills:** Radberi-TDD
**Description:**
- `App` passes `DefaultMachineConfigPath`.
- `StartUpdateCheck` skips on `off`. The notice's last line under `notify` comes from a Revit-free text helper.
- `UpdateModulesFlow`: on `off`, a dialog and nothing checked. On `notify`, check, then a dialog listing the updates,
  with no window and no apply.
- Wording lives in one Revit-free `UpdatePolicyText`, covered by headless tests.

Rules: `commands.md`, `updater.md`, `ui-service.md`.
**Acceptance Criteria:** TASK-175 AC#2, in Revit (Task 4).

**Task 3:** Documentation (AC#5)
- `core-config.md`: a machine-file section (path, keys, precedence, fail-closed).
- `installation.md`'s enterprise section: replace "Disable self-updates…post-V1 (PV-11)" with the machine file and an
  all-user example. That's a GPO Files preference, or an Intune Win32 app / PowerShell script copying the file to
  `%PROGRAMDATA%\RadKit\Revit\`, with ACLs read-only to users.
- `trust-model.md`'s admin guidance.
- `compatibility.md` › Schemas: the machine file's schema is frozen.
- The decision-007 record's consequences note the keys chosen.

**Task 4:** Validation
- Standard verification on R25/R26/R27.
- A Revit smoke on 2025, 2026 and 2027 (RC-82 step 5), with a machine file written to `%PROGRAMDATA%` and removed
  afterwards:
  - (a) a path source plus `updates: off`: Update Modules says off; no start-up check line in the log.
  - (b) `updates: notify`: Update Modules lists without an install window.
  - (c) a malformed file: a warning, and the policy is off.
- The source order is checked in-process through rvt-mcp (the machine source after the user's).

**Task 5:** End-of-plan review: it has a Complex task, so Pass 1 by the `Radberi-ProductionReadiness` agent.
**Task 6:** Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Claude's calls: (1) the machine file is read-only to RAD·kit, never generated, and shared by every year; only sources and updates are read. (2) updates: allow|notify|off; notify lists but never installs; Install from file and updates already staged are not governed (documented; AppLocker/WDAC for the rest). (3) Fail-closed: unreadable/unparseable file, unknown value, or a file not owned by Administrators/SYSTEM or that another account may change -> Off with a warning. The trust rule was not in the task: any user can create files under ProgramData, so without it one user could add a source for every other user (code execution as them); it is checked on the open handle (owner + DACL), and Pass 1 extended it from owner-only to who may write (hard/sym links). Pass 1 (review175): I1 null literals threw out of Load (fixed: merge inside the try, null-safe Validate); I2 owner-only check (fixed: DACL); I3 deploy script (hardened, then N1/N2: stops on failure, takeown, removes planted links); I4 doc promise removed; M1-M3, M6, M7 fixed; M4, M5 declined (cosmetic; see PR). Pass 2: S1-S4, S6 applied, S5 skipped. Drafts: DRAFT-002 archived as a duplicate of TASK-266 (note appended there); DRAFT-003 promoted to TASK-282 (m-19, should-v1, bug, 33596). Verification at ea137d8: standard R25/R26/R27 1320/1320 each, 0 warnings, samples, format. Revit 2025.5/2026.5/2027.3: a planted user-owned machine file refused with the warning, no update check; 2026 in process: policy Off with only the user's source, Update Modules off dialog (UIA), notify (policy set in memory) lists alpha-module 1.0.0 -> 1.2.0 with no install and nothing staged. Owner leg RC-82 5(b) (elevated deployment) is in MANUAL-CHECKS §3 item 7. Learning capture: nothing to record (the trust rule lives in tests, code remarks, the trust model and core-config.md).

Owner's manual check (MANUAL-CHECKS §3 item 7, 2026-12-10, re-run with scripts after inconsistent first attempts, caused by Revit staying open, the 6-hour start-up throttle and the user config listing the same store): reset pass; notify via the docs script pass (start-up notice and Update Modules list without installing, no warning); off pass; a plain elevated copy without the script is owned by BUILTIN\Administrators on this PC and trusted, pass; clean-up done. Follow-up: decision-032 / TASK-295 block Install from file… under the policy.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
A BIM manager can now set update sources and an update policy for every user of a computer (V1-19, decision-007).

`%PROGRAMDATA%\RadKit\Revit\config.huml` is read at each Revit start and never written. It has two keys:
- `sources`: added beneath each user's own, listed once if the user also has them.
- `updates`: `allow` (default), `notify` (checks list updates; nothing installs) or `off` (no start-up check whatever the user's `check-for-updates`; Update Modules checks nothing).

A user's own file cannot set the policy.

The file is honoured only when Administrators or SYSTEM own it and no other account may change it, checked on the open handle. Any user can create files under ProgramData, and this file's sources install code for every user, so a planted file or a link to a user-writable file must never add a source.

Every failure is fail-closed (policy off, with a warning), and the user's config still applies:
- an unreadable file;
- a null literal;
- an unknown policy value;
- an untrusted file.

Install from file and updates already staged are not governed (documented).

Docs:
- core-config.md has a Machine config section.
- installation.md has a hardened all-user deployment script (Intune/GPO/elevated) and the deployments it refuses.
- The trust model, compatibility.md (schema, fail-closed enum) and decision-007 are updated.
- The machine schema joins the golden corpus.

Verification: standard verification on R25/R26/R27, plus new headless tests (MachineConfigTests, UpdatePolicyTextTests, the machine config in the golden corpus). A Revit smoke on 2025, 2026 and 2027, with the Update Modules dialogs driven through UIA. The elevated deployment leg is the owner's (RC-82 5b).
<!-- SECTION:FINAL_SUMMARY:END -->
