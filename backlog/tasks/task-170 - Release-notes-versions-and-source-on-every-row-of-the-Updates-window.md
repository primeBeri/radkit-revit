---
id: TASK-170
title: Release notes, versions and source on every row of the Updates window
status: Done
assignee:
  - '@claude'
created_date: '2026-12-07T09:10:58Z'
updated_date: '2026-12-13T03:16:17Z'
labels:
  - should-v1
milestone: m-4
dependencies:
  - TASK-160
references:
  - docs/audit/2026-12/06-roadmap.md
priority: medium
type: enhancement
ordinal: 40400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
V1-12: users should see what an update changes before they apply it. The startup notice shows no notes for Core, and the new Updates window (N-05) needs notes on each row.

- **Tier (after decisions):** should-v1 · V1-12 · Size M · Phase P2-P3 · Owner legs: none
- **Depends on:** N-05. AC#2's sidecar is on the freeze-gate list (asset surface)
- **Decisions applied:** none
- **Source:** 06 §3 N-14 (04 T-16, UL-13; 02 G-19; 01 P-D09)
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Each row shows the installed and new versions, the source name and the full notes (the GitHub body, or the sidecar's `release-notes`), collapsed by default
- [x] #2 The Core row shows its source and notes; for a path source an optional `RADkit.bundle-{version}.huml` sidecar supplies the notes, otherwise the row says ‘no release notes’
- [x] #3 The startup notice prints the first notes line for Core, as it already does for modules (`App.cs:322-333`)
- [x] #4 A Revit-free line composer is headless-tested with and without notes
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
1. UpdateRow composes the notes: Notes (trimmed, null when blank), NotesText ('No release notes'), FirstNotesLine (first line with text); the start-up notice uses FirstNotesLine. 2. FileSystemSource reads an optional RADkit.bundle-{version}.huml beside a bundle (UpdateSidecar, release-notes only), not for a bundle at or below the running Core. 3. UpdatesWindow: under each row, a themed WPF-UI toggle (one shared controls dictionary) showing the notes, collapsed by default, or a dimmed 'No release notes'. Not an Expander: its stock template paints from SystemColors. 4. Docs: compatibility.md Schemas and Asset names, updater-sources.md. Tests first (UpdateNotesTests, FileSystemSourceTests).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
AC#3 was already met (App.cs printed the first line of row.Core?.Notes too); it now goes through UpdateRow.FirstNotesLine, which also skips a blank first line (a GitHub body starting with a newline printed nothing). Source name and versions were already columns (TASK-160). Red: UpdateNotesTests did not compile (no Notes/NotesText/FirstNotesLine); green: 98/98 in the notes, source, selection and planner tests; headless 1920/0; format clean; Core R25/R27 0 warnings. Smoke on 2026.5 Release R26 (Light): built UpdatesWindow in-process via reflection with a Core row from 'Office share' carrying two lines of notes: notes Collapsed, toggle click -> Visible (31.9 px, both lines), toggle relabelled 'Hide release notes' and painted #B3FFFFFF (as Cancel in Light), notes #1C1C1C on #F5F5F5; theme left on Light. Minor calls: the sidecar is read for release-notes only (a bundle's version and years come from its name and payload, so a second source of truth would only disagree); 2025/2027 not smoked (same code; WPF-UI Secondary buttons are proven on both themes by TASK-193); a full path-source leg with a real bundle sidecar is RC-40/RC-82 in rc-checklist.md.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Each update shows what it changes before it is applied.

- Updates window: under every row, a 'Show release notes' toggle reveals the full notes (the GitHub release body, or the path source's sidecar release-notes), collapsed by default; a row without notes says 'No release notes'. Versions and the source name were already columns. The toggle is a themed WPF-UI button sharing one controls dictionary across rows, not an Expander (whose stock template ignores Revit's theme).
- Core from a path source: an optional RADkit.bundle-{version}.huml beside the bundle supplies its release-notes (only that key is read; not opened for a bundle at or below the running Core). A sidecar that does not parse is logged and never drops the bundle.
- UpdateRow composes the notes (Notes, NotesText, FirstNotesLine), headless-tested with and without notes; the start-up notice uses FirstNotesLine for Core and modules alike, skipping a blank first line.
- compatibility.md (frozen asset surface) and updater-sources.md describe the bundle sidecar.
<!-- SECTION:FINAL_SUMMARY:END -->
