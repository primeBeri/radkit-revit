---
id: TASK-081
title: >-
  Year-scope runtime state: shadow root, modules dir, disabled store; decide
  data-dir policy (MV-03)
status: Done
assignee: []
created_date: '2026-07-02 21:23'
updated_date: '2026-07-04 20:34'
labels:
  - route-to-v1
milestone: m-17
dependencies: []
references:
  - plans/route-to-v1/03-multi-version-and-deployment.md
priority: high
ordinal: 79000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Side-by-side Revit 2025+2026 actively clashes today: ShadowCopyHelper.CleanStale() deletes EVERY subdirectory of the shared %TEMP%\RadKit\ShadowCopy at each startup (wiping the other version's in-use copies); one config.huml hardcodes a 2026 modules dir literal; the disabled-modules list and per-module data dirs are un-year-scoped. Derive the year at runtime from application.VersionNumber: shadow root and CleanStale scoped per year; modules-directory resolved per year (support a {year} token in config.huml so one shared config stays valid); disabled store year-scoped (document the per-year-disable trade-off). Decide and document the data-dir policy (recommended: keep shared so user settings survive a Revit upgrade). Note migration for existing installs. Related: TASK-041 (shadow cleanup) and TASK-043 (DisabledModulesStore seam) — coordinate, don't duplicate.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Shadow copies live under a per-year subtree and CleanStale only touches the running version's subtree
- [x] #2 The modules directory resolves per running Revit year at load time; a {year} token in config.huml is honoured; the generated default no longer bakes a year literal
- [x] #3 Disabled-modules state is year-scoped; the behaviour change is documented
- [x] #4 Data-directory policy decided, documented, and implemented consistently
- [x] #5 Headless tests cover the year-derivation and token expansion; two-version coexistence is described in a manual verification note
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. ShadowCopyHelper: Copy/CleanStale gain int? revitYear — year-scoped root %TEMP%\RadKit\ShadowCopy\{year}; CleanStale(null) no-ops (no information → delete nothing); Copy(null) keeps legacy root (headless tests unaffected).
2. ConfigLoader.Load gains int? revitYear; expands a {year} token in modules-directory/log-directory; null year leaves the token literal. CoreConfig default modules dir becomes %APPDATA%\RadKit\Revit\{year}\Modules (token, not literal).
3. DisabledModulesStore: year-scoped default path %APPDATA%\RadKit\Revit\{year}\disabled-modules.txt via FileDisabledModulesStore(int? year, explicit-path test ctor); one-time read-fallback to the legacy un-scoped file so existing disables survive the upgrade.
4. Data dirs: DECISION — keep shared (%APPDATA%\RadKit\Revit\Data\{id}) so user settings survive a Revit upgrade; document.
5. App.OnStartup: parse the Revit year FIRST, thread it into ConfigLoader.Load, CleanStale, ModuleLoader (already), FileDisabledModulesStore.
6. Headless tests: year-scoped shadow root + scoped CleanStale isolation; {year} token expansion incl. null-year and generated-default cases; disabled-store fallback migration.
7. Docs: core-config.md ({year} token), migration note, data-dir policy; .claude/rules/loader.md year-scoping section. Two-version coexistence manual note → doc-004 deferred section (no Revit 2025 here).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Delivered on feat/rv1-d-multi-version (one commit with TASK-041 — same file). Decisions captured in .claude/rules/loader.md ('Year-scoped runtime state') + docs/conventions/core-config.md ('{year} token & side-by-side'): CleanStale(null) deletes NOTHING (unscoped root contains the year subtrees); {year} token left literal when the year is unknown (never guess); disabled store year-scoped WITH legacy read-fallback migration so pre-MV-03 disables survive; data dirs deliberately shared. App resolves the year in step 0 (before config load — token needs it). Headless coverage: year-scoped Copy, CleanStale isolation (fake years 902x so real state is untouched), null-year no-op, token expansion (both years + literal), generated-default keeps the token in the FILE while resolving in memory, disabled-store fallback + scoped-file-wins. 351/351. AC#5's manual half (real two-version coexistence) recorded in doc-004 as deferred — no Revit 2025 on this machine.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Year-scoped runtime state shipped: shadow root %TEMP%\RadKit\ShadowCopy\{year} with CleanStale scoped to the running year (null year cleans NOTHING — the unscoped root contains the year subtrees); {year} token in config.huml path fields resolved from the running Revit (generated default uses the token; unknown year leaves it literal); disabled store year-scoped with one-time legacy read-fallback; data dirs deliberately shared (policy documented). App resolves the year in OnStartup step 0. Headless: 11 new tests, suite 351/351. In-Revit: the integration session ran the production startup (year-scoped CleanStale/Copy/store) with all 11 tests green — note ricaun redirects %TEMP% per run, so the session's shadow writes land in the sandbox temp (recorded in doc-004). Real two-version coexistence needs Revit 2025 → TASK-110. Migration notes in docs/conventions/core-config.md; rules in .claude/rules/loader.md. Follow-ups: TASK-111 (legacy fallback sunset). Bonus fix: headless tests now delete their shadow copies (877 leaked dirs swept; post-run leak count 0) — production CleanStale no longer sweeps the unscoped root for them.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
