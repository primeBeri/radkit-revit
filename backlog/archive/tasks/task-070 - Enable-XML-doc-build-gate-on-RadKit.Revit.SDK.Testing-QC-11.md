---
id: TASK-070
title: Enable XML-doc build gate on RadKit.Revit.SDK.Testing (QC-11)
status: Done
assignee: []
created_date: '2026-07-02 21:21'
updated_date: '2026-07-03 08:38'
labels:
  - route-to-v1
  - dx
milestone: m-14
dependencies: []
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
priority: low
ordinal: 68000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The SDK sets GenerateDocumentationFile=true, which with the inherited TreatWarningsAsErrors makes full XML-doc coverage a build gate on the public surface (CS1591). SDK.Testing — an equally module-author-facing public surface (fakes, behaviour enums) — has no such gate, so authors get no IntelliSense docs on the fakes they test against. Bring it to parity; document any member CS1591 then flags.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 GenerateDocumentationFile=true on RadKit.Revit.SDK.Testing.csproj
- [x] #2 Every public member of the Testing library has an XML doc comment; solution builds clean
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
GenerateDocumentationFile=true added to SDK.Testing csproj (comment explains the CS1591+TreatWarningsAsErrors gate). Build surfaced ZERO CS1591 violations — the public surface was already fully documented, so this is purely locking the door and shipping the IntelliSense XML alongside the DLL. No rules change needed.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
QC-11 closed: SDK.Testing now has the same XML-doc build gate as the SDK; surface was already fully documented, so the gate landed with zero fixes needed.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
