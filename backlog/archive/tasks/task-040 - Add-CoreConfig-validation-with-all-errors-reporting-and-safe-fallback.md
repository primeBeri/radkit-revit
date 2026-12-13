---
id: TASK-040
title: Add CoreConfig validation with all-errors reporting and safe fallback
status: Done
assignee: []
created_date: '2026-06-21 21:08'
updated_date: '2026-07-03 08:32'
labels: []
milestone: m-14
dependencies: []
priority: medium
ordinal: 42000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
**Why:** A malformed `config.huml` currently throws and fails the whole plugin load (first-error fatal), and there is no schema doc. The settings work is the natural home for hardening config handling. (Distributed here from the architecture review.)

**Outcome:** A `CoreConfig.Validate()` mirroring `ModuleManifest.Validate()` (reports every problem at once), graceful fallback to defaults on invalid config rather than failing load, plus a documented schema.

**Estimate:** ~1.5 ideal-dev-days.

Ref: `.Analysis/Review_20260621.md` §7.2.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 CoreConfig.Validate reports all problems at once rather than first-error-fatal
- [x] #2 Invalid config falls back to defaults and surfaces the errors instead of failing plugin load
- [x] #3 A config schema is documented under docs/conventions
- [x] #4 Unit tests cover valid, multi-error and fallback cases
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
CoreConfig.Validate() (pure) + internal ApplyFallbacks() share one Normalize(bool) pass — checks: blank modules-directory, log-buffer-size < 1, blank log-directory while log-to-file true. OutputHistorySize deliberately NOT range-checked (OutputHistory's clamp is the single source of truth per the TASK-033 rule). ConfigLoader.Load(path, out problems): parse failure → whole-default fallback (file left untouched), field problems → per-field fallback; old single-arg Load kept as delegating overload. App.OnStartup logs problems AFTER AppLog.Initialize (config loads before logging is up — logging inside the loader would be dropped; this ordering constraint is documented in ConfigLoader's doc comment). Default paths extracted to CoreConfig.DefaultModulesDirectoryRaw/DefaultLogDirectoryRaw shared by WriteDefaults and CreateDefault (no drift; TASK-081 will year-scope in one place). Schema doc: docs/conventions/core-config.md. Suite 247 green.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
config.huml can no longer fail plugin load: parse failures fall back to full defaults, invalid fields fall back individually, and every problem is reported at once as startup warnings. Schema documented under docs/conventions/core-config.md; 6 new headless tests.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
