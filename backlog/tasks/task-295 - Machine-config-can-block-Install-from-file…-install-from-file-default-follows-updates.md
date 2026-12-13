---
id: TASK-295
title: >-
  Machine config can block Install from file… (install-from-file:, default
  follows updates:)
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T23:59:27Z'
updated_date: '2026-12-12T11:25:36Z'
labels:
  - should-v1
milestone: m-4
dependencies: []
priority: medium
ordinal: 33160
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
decision-032 (owner, 2026-12-10). TASK-175's machine policy governs only the configured update sources; Install from file… in Module Management still installs any zip under notify or off. Add install-from-file: "allow" | "off" to MachineConfig; absent, it follows updates: (allow: allowed; notify, off: blocked). Code: Config/MachineConfig.cs, ConfigLoader.ApplyMachineConfig (+ the policy on CoreConfig), Updates/UpdatePolicyText.cs, Commands/InstallFromFileFlow.cs. Rules: updater.md, huml-schema.md. Policy, not enforcement: a user can still unzip into their own modules-directory (the docs keep pointing to AppLocker/WDAC).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The machine config's install-from-file: takes allow or off; absent, it follows updates: (allowed under allow, blocked under notify and off); an unknown value blocks with a warning naming the file; a user's config cannot set it (headless tests)
- [x] #2 Blocked, Install from file… shows a dialog saying the computer's administrator has turned it off, naming the machine config file; no file picker opens and nothing is staged (headless test on the decision)
- [x] #3 docs/conventions/core-config.md (machine-config table and the 'does not govern' list) and docs/installation.md describe the key, and keep the note that this is policy, not enforcement
- [x] #4 Smoke-window leg, listed in TASK-146's checklist (decision-018), on 2025, 2026 and 2027: notify without the key blocks Install from file…; notify with install-from-file: "allow" permits it
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
**Design calls (minor, recorded on the task):**
- `MachineConfig.InstallFromFile` (string?, key `install-from-file`). `ConfigLoader.ApplyMachineConfig` resolves it
  into `CoreConfig.InstallFromFileAllowed` (`[HumlIgnore]`, default true without a machine file):
  - `allow` → allowed; `off` → blocked.
  - Absent or blank: follows the resolved `updates:` (Allow → allowed; Notify or Off → blocked).
  - An unknown value → blocked, with a warning naming the file (fails closed, like `updates:`).
  - Every fail-closed branch (untrusted file, unreadable file) blocks it too: those set the update policy to Off,
    and the key cannot be trusted either.
- Pure decision and text in `UpdatePolicyText`:
  - `InstallFromFileAllowed(CoreConfig)`.
  - `InstallFromFileTurnedOff`: "Installing modules from a file is turned off on this computer by its administrator,
    in {machine path}. Ask your administrator to install the modules you need."
- Module Management checks it **before** the file picker and shows the text in a TaskDialog. `InstallFromFileFlow.Install`
  refuses too (NotApplied with the same text), as defence in depth for any later caller.
- The policy is not enforcement: the docs keep the AppLocker/WDAC note.
Tasks: 1 key + resolution + decision/text (headless); 2 dialog check before the picker + flow refusal; 3 docs + RC-82; 4 validation (3 years; Claude UIA leg with a planted file on every year; owner: trusted notify +/- allow); 5 inline self-review; 6 learning capture.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Calls: the resolved value is CoreConfig.InstallFromFileAllowed ([HumlIgnore]); every fail-closed branch (untrusted, unreadable) blocks it too; blank = absent; the dialog asks before its picker and InstallFromFileFlow.Install refuses too (defence in depth). Golden corpus regenerated (new properties; full machine fixture sets the key). AC#4: Claude's half (a planted, untrusted file blocks; dialog names the file; no picker; log warns) PASS on 2025/2026/2027 via UIA; the trusted half (notify blocks, notify + allow permits) needs elevation: owner, MANUAL-CHECKS item 8 (kit: C:\Temp\radkit-task175, new -Policy notify-allow). Review: inline self-review, nothing to change. Learning capture: nothing to record.

Owner check 2026-12-12 (MANUAL-CHECKS section 3 item 8, elevated, Revit 2026): PASS. Policy notify: Install from file is refused with the machine-config message and no picker; notify-allow: the picker opens; reset done.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The machine config (%PROGRAMDATA%\RadKit\Revit\config.huml) gains install-from-file: allow | off (decision-032). Absent, it follows updates: (allowed under allow, turned off under notify and off). An unknown value turns it off with a warning naming the file, and an untrusted or unreadable machine file turns it off as it turns updates off. A user's own file cannot set it. Turned off, Module Management's Install from file… shows 'Installing modules from a file is turned off on this computer by its administrator, in {machine file}' before any file picker, and InstallFromFileFlow refuses too. Docs (core-config.md machine table and the 'policy, not enforcement' list; installation.md) and RC-82 step 5(c) updated. Verification: standard on 2025/2026/2027 (1508 tests each, 0 warnings, format clean); UIA leg with a planted file PASS on all three years. Owed to the owner (elevated, about 5 minutes): MANUAL-CHECKS item 8.
<!-- SECTION:FINAL_SUMMARY:END -->
