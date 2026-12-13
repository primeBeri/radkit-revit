---
id: TASK-258
title: >-
  In-Revit harness: Revit 2027 ignores /viewer, so in-Revit tests run in a
  licensed session there
status: Done
assignee:
  - '@claude'
created_date: '2026-12-10T00:11:35Z'
updated_date: '2026-12-11T14:29:19Z'
labels:
  - should-v1
  - bug
milestone: m-19
dependencies: []
priority: medium
ordinal: 33540
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Found while: TASK-035 (AC#4, the generated .RevitTests on each year, 2026-12-10).

Evidence: ricaun.RevitTest.Console launched Revit 2027 with '"C:\Program Files\Autodesk\Revit 2027\Revit.exe" /language ENU /viewer' (RadKit.InRevit.runsettings' RICAUN_REVITTEST_CONSOLE_PROCESS_ARGUMENTS), but the 2027 journal (journal.0116) records '[Jrn.ViewerMode] 0' and 'License mode: User'. The same project on 2025 and 2026 records 'Autodesk Revit 202x.5 is in viewer mode' and '[Jrn.ViewerMode] 1'. The test passed on all three years.

Impact: on 2027 the harness's guarantee (RadKit.InRevit.runsettings, docs/conventions/integration-testing.md: 'no licence is checked out, and nothing can be saved') does not hold: a test that saved would succeed, and each run takes a licence. The in-Revit suites are read-only by rule, so nothing was written.

To find out: whether Revit 2027 dropped or renamed the /viewer switch, or honours it only without a valid licence; what the harness should do on 2027 (another switch, a guard that fails a save, or a documented exception). Also check RAD·kit's own in-Revit suite on 2027 (tools/run-integration-tests.ps1), which uses the same mechanism.

Also seen: Revit 2027 shows the unsigned-add-in prompt for RvtMcp (rvt-mcp's plugin, not RAD·kit) at each launch, which blocks an unattended run until answered (Load Once).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 The docs that promise Viewer mode (AGENTS.md, CONTRIBUTING.md, README.md, docs/conventions/integration-testing.md and testing.md, .claude/rules/integration-testing.md, the Radberi-TDD skill, the module template's runsettings and README) say it holds on 2025 and 2026 only, and that 2027 runs need a signed-in Revit licence
- [ ] #2 On 2027 the read-only guarantee is enforced another way: a save from an in-Revit test fails that test with a message naming the cause, proved in Revit 2027
- [ ] #3 The harness either stops passing /viewer on 2027 or the docs say why passing it is harmless
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Triage (TASK-035 finishing): Bug Fixes, should-v1, Medium. The in-Revit tier stays read-only by convention, but on 2027 it runs licensed rather than in Viewer mode; TASK-184 AC#4 waits on it.

Owner, 2026-12-10: Revit 2027 removed Viewer mode. Confirmed in this machine's journals: the in-Revit runs of 2026-12-10 launched with /viewer show [Jrn.ViewerMode] 1 and 'License mode: Demo' on 2025 (journal.0164-0165) and 2026 (0488-0489), but [Jrn.ViewerMode] 0 and 'License mode: User' on 2027 (0165-0166). So on 2027 there is no free route: in-Revit tests take the signed-in user's licence and can save. Bears on TASK-113 (a CI runner for 2027 needs a licensed, signed-in user) and on the clean-VM RC runs.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
## Summary

**Found:** Autodesk removed Viewer mode in Revit 2027 ([support article](https://www.autodesk.com/support/technical/article/caas/sfdcarticles/sfdcarticles/Viewer-mode-is-missing-for-Revit-2027.html), and the 2027 release notes). Revit 2027 ignores `/viewer`. Reproduced on 2027.3: started with `/language ENU /viewer`, as the harness does, its journal records `License mode: User` and `[Jrn.ViewerMode] 0`.

So on 2027, an in-Revit run takes a licence, and a save would succeed. No other switch exists, and the harness can't bring the mode back.

**Minor call: document it everywhere the promise was made.** These now say "2025 and 2026 only", and that on 2027 read-only tests are the only guard:
- the run settings and the testing targets;
- `integration-testing.md` (a callout in "how it is enforced") and `testing.md`;
- the `integration-testing` rule and `run-integration-tests.ps1`;
- `RevitSmokeTests`;
- the template's AGENTS.md and README;
- the RC checklist: a 2027 journal saying `[Jrn.ViewerMode] 0` is expected, and it no longer cites DRAFT-004;
- the harness spike decision: a dated correction, since its 2027.3 runs were not in Viewer mode.

**Owner decision filed:** a save guard is possible on every year (`DocumentSaving`, `DocumentSavingAs` and `DocumentSynchronizingWithCentral` are cancellable). The harness has no hook of its own, though, so it would be new public API in SDK.Testing. That is TASK-322 (Ideas, post-v1); the risk is low, because sample models open from copies.

**Also seen** (not RAD·kit's): Revit 2027 asks about rvt-mcp's unsigned add-in at each start, which blocks an unattended run until it is answered.

## Verification

- Standard verification on 2025, 2026 and 2027: 0 warnings, 1734/1734 each, AlphaModule and BetaModule clean, format clean.
- `Test-ModuleTemplate.ps1 -Years 2026`: every check passed (template content changed).
- Revit 2027.3: the `/viewer` launch above, journal read.
- Review: an inline self-review (docs and comments only). A grep for "Viewer mode" found no other statement of the promise.
<!-- SECTION:FINAL_SUMMARY:END -->
