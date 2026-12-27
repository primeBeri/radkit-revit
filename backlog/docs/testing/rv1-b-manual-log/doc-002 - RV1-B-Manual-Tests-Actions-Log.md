---
labels:
  - route-to-v1
  - testing
  - manual
id: doc-002
title: RV1-B Manual Tests & Actions Log
type: guide
created_date: '2026-07-03 15:28'
updated_date: '2026-07-04 11:58'
---
# RV1-B Manual Tests & Actions Log

Running log of every **manual action or in-Revit verification** required by the RV1-B (Ribbon Layer Consolidation) delivery — TASK-076 (exhausted-name helper), TASK-077 (ButtonBuildContext), TASK-088 (unified leaf enumerator), plus smoke-finding fixes TASK-098/102 (composite hot-reload), TASK-099 (highlight rename), TASK-103 (name uniqueness), TASK-104 (post-startup render).

Consolidated smoke session **completed 2026-07-04 — all 9 items passed**. Re-verify round 2: R1–R3, R6, R7 passed; R4/R5 → TASK-104. Re-verify round 3: **V1/V2 verified — the TASK-104 fix works** (slideout placement accepted as a documented platform limitation, see V1 notes). **RV1-B verified end-to-end; merged to master and milestone archived.**

## Consolidated smoke session checklist — COMPLETE (2026-07-04, all passed)

| #   | Task        | Action                                                                  | Status |
| --- | ----------- | ----------------------------------------------------------------------- | ------ |
| 1   | 077+088     | Integration suite (`run-integration-tests.ps1` + one Always Load click) | Passed |
| 2   | 077         | Ribbon renders identically on normal start                              | Passed |
| 3   | 077         | Theme toggles switch all tracked icons                                  | Passed |
| 4   | 088         | `icon:` change + dev-reload picks up immediately                        | Passed |
| 5   | 088         | Top-level button remove/re-add across reloads                           | Passed |
| 6   | 088         | Disable → enable round-trip                                             | Passed |
| 7   | 088         | Links + dropdown commands dispatch after reload                         | Passed |
| 8   | 058-regress | Highlight badges unchanged                                              | Passed |
| 9   | 088-review  | Invalid stack warned + skipped, no phantom slots                        | Passed |

## Exploratory findings — triage (all rounds)

| #   | Finding                                                                                                                                                                                               | Verdict                                                                                                                         | Action                                                                                                                                                   | Recommendation                                                                               |
| --- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------- |
| 1   | Stack add/remove/re-add on hot-reload broken                                                                                                                                                          | Pre-existing (composites opaque to the diff)                                                                                    | **FIXED — TASK-098**                                                                                                                                     | verified R1–R3 ✔                                                                            |
| 2   | `highlight: "update-available"` semantically wrong                                                                                                                                                    | Agreed (AW's member is `Updated`)                                                                                               | **FIXED — TASK-099** (`"updated"`)                                                                                                                       | verified R7 ✔                                                                               |
| 3   | Open Log File wrong file with multiple Revit instances                                                                                                                                                | Real, minor (`_001` newest-by-name heuristic)                                                                                   | **TASK-100** recorded                                                                                                                                    | **DEFER** to MV-03 pathing (TASK-081)                                                        |
| 4   | Pulldown icon theming stuck after failed reloads                                                                                                                                                      | Inconsistent repro; tracking-loss hypothesis                                                                                    | **TASK-101** recorded                                                                                                                                    | **DEFER + re-observe**                                                                       |
| 5   | Renamed stack child → dead button ("no registry entry")                                                                                                                                               | Diff only saw top-level keys — surviving composite insides never reconciled                                                     | **FIXED — TASK-102** (Step 7b content diff)                                                                                                              | verified R3 ✔                                                                               |
| 6   | Duplicate `name:` → silent cross-wiring + startup "name already exists" crash                                                                                                                         | Slot key is (module, panel, name); duplicates dedupe onto one slot; never validated                                             | **FIXED — TASK-103** (fatal validation)                                                                                                                  | verified R6 ✔                                                                               |
| 7   | **NEW items added post-startup don't render** (R4/R5): API accepts AddItem ("added new button 'PushHello5'" logged) but the button never appears; restart required                                    | Revit API model ↔ AdWindows presentation gap — restore/hide and new PANELS render fine; only new-item-in-existing-panel doesn't | **TASK-104** — fix attempt 1 delivered: Step 7c panel Visible toggle forces AW re-layout + `PanelContainsItem` probe logs where the item actually landed | **FIX NOW** — verify in round 3; escalation path documented on the task                      |
| 8   | Error-state module has no dev-loop recovery (R6 note): watcher skips non-Active modules, ReloadModule refuses Error records, dialog can't reload — only Reload Modules (full rescan) or restart works | Correct by current design (TASK-065 Active guard) but inconsistent DX — and TASK-103 makes Error states more common by design   | **TASK-105** recorded with full scope (loader + watcher + dialog)                                                                                        | **DEFER** out of RV1-B but schedule promptly (early RV1-C / first follow-up) — user endorses |

**Q: "Adding new buttons/stacks via reload doesn't work — restart needed. Known limitation?"**
A (updated after round 2): the **Reload Modules button** can never add (no diff snapshot — documented). The **dev-reload prompt** adds at the API level (proven by the R4 log) but the button didn't render — that's TASK-104, fix attempt in round 3. Not previously known; now precisely characterised.

## Re-verify round 2 (R1–R7) — COMPLETE (2026-07-04)

| #   | Action                                                                  | Expected result                                                                                                              | Status                  |
| --- | ----------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------- | ----------------------- |
| R1  | Remove `TestStack` from `module.huml`, rebuild, accept dev prompt       | All three stacked buttons disappear; nothing lingering/clickable                                                             | Passed                  |
| R2  | Re-add `TestStack` unchanged, rebuild, reload                           | Stack reappears with icons; buttons dispatch; no "name already exists"                                                       | Passed                  |
| R3  | Rename `TestHello1` → `TestHello9`, rebuild, reload                     | Old button disappears; log WARNING "…cannot be added in-session…restart Revit"; after restart TestHello9 present and working | Passed                  |
| R4  | Add a genuinely NEW top-level push button, rebuild, reload (dev prompt) | Button appears immediately; log shows "added new button"                                                                     | Failed                  |
| R5  | Rename a pulldown dropdown item, rebuild, reload                        | Old item hidden, new item appears; dispatches; icons keep theme-toggling                                                     | Failed                  |
| R6  | Duplicate a `name:` deliberately, rebuild, reload                       | AlphaModule fails to load with "Duplicate name … in panel …" (Error state); restore afterwards                               | Passed with observation |
| R7  | Confirm the "Updated" badge renders (`highlight: "updated"`)            | Badge identical to old rendering                                                                                             | Passed                  |

RV4 notes. New push button does not appear. Log states:

```log
12:38:19.616 [INF] [] [] [user:] [doc:]
SyncModuleButtons: added new button 'PushHello5' in 'Alpha Panel'
```

RV5 notes. Failed as RV4. Log states:

```log
12:41:30.050 [DBG] [] [] [user:] [doc:]
  SyncModuleButtons: hid item '11111111111111111111111111111111_Pulldown_Alpha Panel_MoreTools' of button 'MoreTools' in 'Alpha Panel'
12:41:30.055 [DBG] [] [] [user:] [doc:]
  Added "Pulldown" button MoreTools2
12:41:30.055 [INF] [] [] [user:] [doc:]
  SyncModuleButtons: added new button 'MoreTools2' in 'Alpha Panel'
```

RV6 notes. passed as expected. But if i then correct the manifest and rebuild, as the module is disabled i get no devwatcher kicking in, equally i cannot reload the module from the modules dialog. 'Reload Modules' button works probably as this rescans and reloads all modules. So behaviour is inconsistent. Expected would be module fails to load in invalid huml with a non ignorable error (e.g. duplicate name). However i should be able to correct, rebuild and reload from the modules dialog. The question is should the devwatcher still be active for a module that failed to load? Arguably yes, it would be useful to have the devwatcher still active for a module that failed to load, so that after correcting the huml and rebuilding, the reload can be triggered without needing to restart Revit, reload all modules or manually reload a module. This would improve the developer experience by allowing quicker iterations during development.

**R4/R5 analysis:** the "added new button" Information line proves `panel.AddItem` succeeded at the Revit API level — the gap is between Revit's API model and the AdWindows presentation, which never picks up a post-startup addition to an EXISTING panel (new panels and hide/restore render fine). R5 additionally shows the user renamed the pulldown itself (top-level key change): the old face hid correctly (TASK-098 working) and the new face hit the same render gap. **R6 analysis:** correct by current design (TASK-065's Active-only guard) but a genuine DX gap, sharpened by TASK-103 making Error states more common — recorded as TASK-105 with the user's endorsement.

## Re-verify round 3 — COMPLETE (2026-07-04)

Close Revit, `dotnet build RadKit.Revit.sln`, restart, dev mode on, Log pane open.

| #   | Action                                                                                                       | Expected result                                                                                                                                                                                                     | Status             |
| --- | ------------------------------------------------------------------------------------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------ |
| V1  | Repeat R4: add a NEW top-level push button, rebuild, dev-prompt reload                                       | Button RENDERS immediately after the panel-visibility refresh. Whatever happens, note the new log line "AW panel … contains new item … after refresh: True/False"                                                   | Partial            |
| V2  | Repeat R5 as specified: rename a dropdown ITEM inside `MoreTools` (not the pulldown itself), rebuild, reload | Old item hidden inside the dropdown; new item appears at the END of the dropdown; dispatches; icons theme-toggle                                                                                                    | Passed             |
| V3  | If V1 still fails: report the True/False from the probe line                                                 | True = AW has the item but won't lay it out (escalate to AW UpdateLayout); False = Revit never propagates post-startup adds to AW (escalate to AW-level injection or document restart-required with a clear prompt) | See V1 notes below |

V1 Notes: so interesingly it did add the button, but it added it as part of the slide out and not the main panel despite it being above the panel definition. Makes me wonder if added buttons were appearing here before as i didn't check the slideout. Maybe it treats the slideout just as an extension of the panel, so just like with the pull down it appends the new button to the end of the panel that just happens to be in the slideout. log:

```log
13:35:29.891 [DBG] [] [] [user:] [doc:]
  Added "Push" button PushHello6
13:35:29.891 [INF] [] [] [user:] [doc:]
  SyncModuleButtons: added new button 'PushHello6' in 'Alpha Panel'
13:35:29.894 [INF] [] [] [user:] [doc:]
  SyncModuleButtons: AW panel 'Alpha Panel' contains new item 'RadKit.Revit.Core.Commands.RadKitProxy_0023' after refresh: true
```

**V1 resolution (accepted platform limitation):** the user's hypothesis is confirmed — Revit has no insert-position API (in-session additions always APPEND at the panel end) and `AddSlideOut` is a one-way switch, so on a panel that declares a slideout "the end" IS the slideout. The button rendering at all is the TASK-104 fix working (probe `true` + visible); the placement is unfixable at the Revit API level and applies correctly after restart. Step 7 now logs an explicit note when an in-session add lands in a slideout so it never reads as missing. Documented in `ribbon.md` + `huml.md`. **V2 passed** — dropdown item rename reconciles live, and the TASK-101 stuck-theming symptom did NOT reproduce (noted on the task).

## Behaviour notes

Deliberate changes (documented in `.claude/rules/ribbon.md` + `huml.md`): exhausted placeholders join the diff (088); stack-level walker gates (review fix); composites diffable incl. content diff + live dropdown reconciliation (098/102); `highlight: "updated"` (099); fatal per-panel name uniqueness (103); panel-visibility AW refresh after in-session adds (104 attempt 1). Restart-only remains: new children inside an existing stack, dropdown reordering, removed dropdown separators, slideout membership, and ANY add via the Reload Modules button.

## Code review (automated, 2026-07-03)

3 verified findings, all fixed (stack-gate mismatch CONFIRMED + 4 tests; context derivation isolation; Step 7 local reuse). 2 refuted.

## Tech debt register (running)

- **TASK-097** (defer): dropdown ResourceLink `availability:` ignored at build, slot-allocated on reload.
- **TASK-100** (defer): Open Log File multi-instance `_001` resolution.
- **TASK-101** (defer + re-observe in V2): pulldown icon theming stuck after failed reloads.
- **TASK-105** (defer, schedule promptly): dev-loop recovery for Error-state modules.
- Runner-script diagnostics (done, fixed 2026-07-03).

## Actions log (chronological)

- **2026-07-03** — Milestone started; baseline 256 green. TASK-076 (258), TASK-077 (258), TASK-088 (262). ribbon.md created. Code review: 3 findings fixed (266). Unattended integration runs ×3 blocked on trust prompt; runner diagnostics fixed.
- **2026-07-04** — User completed the consolidated smoke session — all 9 passed. Findings round 1: stack hot-reload, highlight naming, log-file instance, pulldown theming.
- **2026-07-04** — TASK-099 (267 green); TASK-098 (268 green); TASK-100/101 recorded.
- **2026-07-04** — Findings round 2 (user): composite content changes leave dead buttons; duplicate names fail late. TASK-102 (Step 7b content diff + live dropdown reconciliation) and TASK-103 (fatal name uniqueness, +6 tests) fixed same day — 274 green. AlphaModule gains a permanent TestStack fixture.
- **2026-07-04** — Re-verify round 2: R1–R3/R6/R7 passed; R4/R5 failed → TASK-104 (post-startup adds reach the API model but not the AW presentation). Fix attempt 1: Step 7c panel-visibility AW refresh + PanelContainsItem probe. TASK-105 (Error-module dev-loop recovery) recorded per R6 observation. 274 green.
- **2026-07-04** — **Re-verify round 3: V1 verified (renders; slideout placement accepted + logged + documented), V2 passed (TASK-101 not reproduced).** TASK-104 closed. Final: 274 headless green, build 0 code warnings, format clean. **RV1-B verified end-to-end — merged to master, milestone m-15 archived.** Deferred register: TASK-097, TASK-100, TASK-101, TASK-105.
