---
id: TASK-066
title: >-
  Dispose the embedded-resource stream in ThemeManager.LoadThemeDictFromResource
  (QC-04)
status: Done
assignee: []
created_date: '2026-07-02 21:21'
updated_date: '2026-07-03 08:23'
labels:
  - route-to-v1
  - bug
milestone: m-14
dependencies: []
references:
  - plans/route-to-v1/02-code-quality-and-architecture.md
priority: low
ordinal: 64000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Icons/ThemeManager.cs:278-283 obtains GetManifestResourceStream and passes it to XamlReader.Load without a using — a stream is abandoned to finalisation on every dark/light theme toggle, inconsistent with the disciplined disposal everywhere else (IconResolver.LoadFromStream, App.LoadEmbeddedIcon). XamlReader.Load reads synchronously, so disposing after load is safe.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The resource stream is disposed via using; theme swap behaviour unchanged in dark/light toggle
- [x] #2 A quick sweep confirms no other GetManifestResourceStream call site leaks
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
using var added in ThemeManager.LoadThemeDictFromResource (XamlReader.Load is synchronous). AC#2 sweep found App.LoadEmbeddedIcon leaking too (contrary to the review's assumption) — fixed in the same commit (BitmapCacheOption.OnLoad decodes fully at EndInit so disposal is safe); IconResolver's two call sites already used using. Theme-toggle behaviour queued in the consolidated smoke checklist (doc-001 item 5). No rules change needed beyond the code comments.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
QC-04 fixed: both leaking GetManifestResourceStream call sites (ThemeManager theme-dict load per toggle, App.LoadEmbeddedIcon at startup) now dispose via using. All other call sites confirmed clean.
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
