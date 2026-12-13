---
id: TASK-088
title: Unify the 5+ manifest leaf-walks into one enumerator (QC-07)
status: Done
assignee: []
created_date: '2026-07-02 21:24'
updated_date: '2026-07-04 10:23'
labels:
  - route-to-v1
  - refactor
milestone: m-15
dependencies:
  - TASK-076
  - TASK-077
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
priority: medium
ordinal: 86000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The tab → panel → button → (Stack children / Pulldown+SplitButton Items) type-switch walk is hand-reimplemented at least five times in RibbonBuilder (RegisterButton, BuildProxyNameToIconMap, BuildProxyNameToHighlightMap, FlattenButtonKeys, GetProxyNameForButton); the icon and highlight maps are an already-diverged copy-pair. A new ButtonType — or any change to composite-child enumeration — must be replicated across all walks in lockstep or behaviour silently diverges. Replace with one IEnumerable<(string Panel, ButtonConfig Leaf)> enumerator (or visitor); the passes become projections. Preserve proxy-slot assignment ordering/idempotency exactly. Hooks (RV1-H) and the updater will only add more consumers — do this before they land.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 One shared enumerator yields every trackable leaf exactly once; the five walks are rewritten as projections over it
- [x] #2 Slot-assignment ordering and idempotency are unchanged (asserted via ProxySlotCounter-level tests)
- [x] #3 The QC-03 presence gates live in exactly one place after the rewrite
- [x] #4 Headless suite green; in-Revit ribbon build/reload integration tests pass
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Remaining hand-rolled walks after TASK-064: `RegisterButton` (+ its two triple-loop call sites in RebuildModule / SyncModuleButtons Step 5), `FlattenButtonKeys`, `GetProxyNameForButton` (+ `FindButton`). Plan:

1. **Widen the walker projection**: `RibbonLeaf` gains `Command`, `Url`, `Availability` (nullable strings) so the re-registration pass can be a projection without touching ButtonConfig/PulldownItem again. Add `RibbonLeafWalker.EnumerateTopLevel(ribbon)` — the shared tab→panel→button traversal yielding `(PanelName, ButtonConfig)` — and build `EnumerateBuildableLeaves` on it. Add `TryProjectLeaf(panelName, ButtonConfig)` exposing the single gate/type-switch for one top-level button (used by the diff path).
2. **RegisterButton → RegisterModuleButtons(ribbon, record)**: one walker pass — Assign slot per leaf (skip null = exhausted, no availability registration, matching today), RegisterProxy/RegisterUrl + ResolveAvailability. Replaces the triple loops at both call sites. Ordering = declaration order, identical to today (verified against the current recursion).
3. **FlattenButtonKeys** → projection over `EnumerateTopLevel` (top-level keys only, all types — the diff's semantics, NOT the buildable-leaf set).
4. **GetProxyNameForButton** → `TryProjectLeaf` + `ResolveLeafProxyName`. NOTE deliberate fix: for an exhausted-pool button this now returns the placeholder composite name (previously null), so the diff can hide/restore exhausted placeholders like any other button — consistent with how the icon/highlight maps already treat them. Everything else byte-identical (composites still return null / opaque to the diff).
5. **Tests**: extend RibbonLeafWalkerTests — declaration-order pin across mixed top-level/stack/pulldown shapes (slot-assignment order = enumeration order), Command/Url/Availability projections, EnumerateTopLevel semantics, TryProjectLeaf gates; idempotency is already pinned at ProxySlotCounter level (dedup cache tests).
6. Update walker doc comment + `.claude/rules/` (new ribbon.md consolidating the RV1-B decisions with pointers from commands.md), build + suite green. In-Revit leg (AC#4) batched into the consolidated RV1-B session (doc-002).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
All manifest walks are now projections over `RibbonLeafWalker` (the five originally cited: icon map + highlight map were unified in TASK-064; this task folded RegisterButton→`RegisterModuleButtons`, `FlattenButtonKeys`, `GetProxyNameForButton` + `FindButton`). Walker surface: `EnumerateTopLevel` (gate-free top-level key universe for the diff), `EnumerateBuildableLeaves` (gated, slot-consuming set, declaration order), `TryProjectDirectLeaf` (diff per-key projection). `RibbonLeaf` widened with Command/Url/Availability. Gates live solely in `VisitButton` (AC#3); declaration-order pinned by new walker test, idempotency already pinned in ProxySlotCounterTests (AC#2). Deliberate change: GetProxyNameForButton resolves exhausted placeholders to their composite name (was null) so the diff can hide/restore them — documented in .claude/rules/ribbon.md. Pre-existing dropdown-link availability inconsistency found and preserved; recorded as TASK-097 (recommend defer). DoD: ribbon.md created (also covers TASK-076/077 decisions); commands.md stale RegisterButton refs updated; no HUML changes. Headless 262 green; AC#4's in-Revit leg batched into the consolidated session (doc-002).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
author: Claude (RV1-A delivery)
created: 2026-07-03 08:45
---
Head start from RV1-A (TASK-064): the icon and highlight map traversals are ALREADY unified on the Revit-free `RibbonLeafWalker.EnumerateBuildableLeaves` (Ribbon/RibbonLeafWalker.cs), gate-pinned by RibbonLeafWalkerTests. Remaining walks to fold in: RegisterButton, FlattenButtonKeys, GetProxyNameForButton — extend the walker (it may need a richer leaf projection or a raw-leaf variant for those consumers) rather than adding a parallel enumerator.
---

author: Claude (RV1-B delivery)
created: 2026-07-03 15:58
---
High-effort automated review of the branch diff produced 3 verified findings, all fixed in a follow-up commit: (1) CONFIRMED pre-existing stack-gate mismatch — VisitButton now applies BuildStack's stack-level gates (2–3 children, all-or-nothing sibling validity) via StackIsBuildable, closing a phantom proxy-slot/registry leak the old RegisterButton recursion shared; pinned by 4 new headless tests (the previous walker test had pinned the buggy over-yield and was corrected). (2) ButtonBuildContext.For derivation moved back under a catch in BuildPanel (T-03-08 isolation). (3) SyncModuleButtons Step 7 constructs the context from the method's existing locals. Final: 266 headless green, build 0/0, format clean. Rules updated in .claude/rules/ribbon.md.
---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
RibbonLeafWalker is the single manifest walk (EnumerateTopLevel / EnumerateBuildableLeaves / TryProjectDirectLeaf); RegisterButton→RegisterModuleButtons projection; QC-03 gates in exactly one place incl. the review-found stack-level gates; declaration-order + idempotency pinned headless. In-Revit leg verified 2026-07-04: integration suite green + manual reload/diff/disable-enable smoke passed (doc-002 items 1, 4–9). Smoke session also surfaced the pre-existing composite hot-reload gap — fixed as TASK-098 on the same branch.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
