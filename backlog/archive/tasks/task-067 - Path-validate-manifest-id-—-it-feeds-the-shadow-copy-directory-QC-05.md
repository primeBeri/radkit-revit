---
id: TASK-067
title: Path-validate manifest id — it feeds the shadow-copy directory (QC-05)
status: Done
assignee: []
created_date: '2026-07-02 21:21'
updated_date: '2026-07-03 08:23'
labels:
  - route-to-v1
  - security
milestone: m-14
dependencies: []
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
  - src/RadKit.Revit.SDK/ModuleManifest.cs
  - src/RadKit.Revit.Core/Loader/ShadowCopyHelper.cs
priority: medium
ordinal: 65000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
ShadowCopyHelper.Copy builds the shadow destination from Manifest.Id (Path.Combine(root, $"{moduleId}-{timestamp}")), but Validate() only checks Id for non-blank — no separator/rooted/traversal guard, unlike the Assembly field. The assembly containment check anchors on the possibly-escaped shadow path, so it cannot catch an escape one level up. Within the trusted-module boundary, but the containment guarantee doesn't actually hold and a mistyped id is a realistic non-malicious trigger for stray writes outside %TEMP%\RadKit\ShadowCopy.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Validate() rejects an id containing path separators, traversal segments or a rooted path, with a clear message naming the offending value; the module lands in Error state
- [x] #2 A test proves the shadow-copy destination stays under the shadow root for hostile id values
- [x] #3 Alpha/Beta sample manifests and all existing validation tests still pass
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Validate() rejects Id where Id != Path.GetFileName(Id) || Path.IsPathRooted(Id), message names the value and explains it feeds the shadow-copy dir; module lands in Error via the existing Validate→SetError path. Defence in depth: ShadowCopyHelper.Copy resolves its destination through the new PathContainment.ResolveContained (shared with TASK-068) and throws before any write. Tests: 5-case hostile-id theory + dotted-id regression in ModuleManifestValidationTests; 3-case hostile-id throw test in ShadowCopyTests. Alpha/Beta manifests unaffected (dotted plain names). Rules: loader.md containment section, huml.md id row. Suite 234 green.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
QC-05 fixed: manifest id is now path-validated at Validate() (primary gate, clear per-field error) and the shadow-copy destination is containment-checked at Copy() (defence in depth via the shared PathContainment helper). Hostile ids can no longer write outside the shadow root.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
