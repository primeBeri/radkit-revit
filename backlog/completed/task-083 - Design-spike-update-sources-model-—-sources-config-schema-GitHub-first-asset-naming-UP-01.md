---
id: TASK-083
title: >-
  Design spike: update sources model — sources:: config schema, GitHub-first,
  asset naming (UP-01)
status: Done
assignee: []
created_date: '2026-07-02 21:23'
updated_date: '2026-07-05 09:57'
labels:
  - route-to-v1
  - spike
milestone: m-4
dependencies: []
references:
  - plans/route-to-v1/04-update-mechanism.md
  - >-
    backlog/drafts/draft-1 -
    Module-Store-IModuleSource-abstraction-and-radkit-CLI.md
priority: high
ordinal: 81000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Decide the update-source shape before any download code: replace the single store-url string with a sources:: list in config.huml (type discriminator: github-repo / path), define the catalogue entry model ({guid, id, version, revitYear, notes, assetRef}), commit to the {id}-{version}-revit{year}.zip asset naming as the per-year filter, and resolve the sidecar question — GitHub sources read release metadata directly (tag = version, body = notes, no sidecar); HUML sidecars remain only for dumb file-server/UNC sources. Record GitHub specifics (rate limits → cache the check; auth for private repos deferred). Output: a short design note + the config schema, unblocking UP-02.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The sources:: config.huml schema is specified (types, fields, defaults, backwards handling of the old store-url)
- [x] #2 The catalogue entry model and the per-Revit-year asset-selection rule are specified
- [x] #3 The GitHub-native vs HUML-sidecar decision is recorded per source type, with rate-limit/auth notes
- [x] #4 Design note reviewed and referenced by the IModuleSource implementation task
<!-- AC:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. Read existing config/loader/versioning surface (done: CoreConfig, ConfigLoader, App.OnStartup, SemVersion via RV1-C comment, spec §Module Store & Updater, draft-1).
2. Write design note docs/decisions/2026-07-05-update-sources-model.md covering: sources:: config schema (github-repo/path discriminator, store-url deprecation), catalogue entry model, {id}-{version}-revit{year}.zip asset rule + core bundle asset rule, GitHub-native vs HUML-sidecar decision per source, rate-limit caching, auth deferral, id-vs-guid matching decision.
3. Reference the note from TASK-091 and update rules (.claude/rules/updater.md created when code lands; note referenced from huml.md if schema fields land here — they land in TASK-091).
<!-- SECTION:PLAN:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Design note delivered: docs/decisions/2026-07-05-update-sources-model.md. Decisions: (1) sources:: list in config.huml with flat UpdateSourceConfig POCO (type: github-repo | path), soft-skip invalid entries, check-for-updates flag defaulting true, store-url deprecated with warning (property kept for parse compat, removal post-V1); (2) catalogue entry model {id, guid?, SemVersion version, revitYear, notes, assetRef, sourceName, compat fields} with {id}-{version}-revit{year}.zip parsing anchored from the right (prerelease-safe), highest-version-per-id collapse, and the core bundle asset rule RADkit.bundle-{version}.zip for UP-06; (3) GitHub-native metadata (asset name = version authority, body = notes, prerelease excluded, ETag + 6h cache for the 60/h unauth rate limit, auth deferred post-V1) vs optional HUML sidecar for path sources only; (4) identity: match by id pre-download, verify GUID post-download before swap. Note referenced from TASK-091. DoD: decisions live in the decision doc (rules file .claude/rules/updater.md will be created when code lands in TASK-091); no new tech debt (store-url removal is recorded in the note; TASK-107/114 already track the known deferrals); no HUML schema fields changed by this spike (they land with TASK-091).
<!-- SECTION:FINAL_SUMMARY:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Capture any non-obvious architectural decisions or gotchas in the relevant `.claude/rules/` file (skip if the decision is obvious from the code)
- [x] #2 Log any deferred scope or tech debt as a task against the M-Docs — Documentation & Rules milestone
- [x] #3 Update `.claude/rules/huml.md` if any HUML schema fields or Huml.Net usage patterns were added or changed
<!-- DOD:END -->
