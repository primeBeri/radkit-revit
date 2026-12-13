---
id: m-3
title: "RV1-H — Diagnostics and Supportability"
---

## Description

Should-v1 (docs/audit/2026-12/00-v1-definition.md V1-36; decision-011 split RV1-H): one-click support diagnostics, and logs that are findable and correct. A "Copy Diagnostics" action collects versions (Core, Bootstrap, Revit build, .NET runtime), modules with id, GUID, version, state and error, paths, configured sources, proxy-slot use, recent unload outcomes, recent warnings and errors, and the last bootstrap apply outcome (TASK-039). Open Log File opens the current instance's file when several Revit instances run, and each log says which Revit wrote it (TASK-100). Headless seams for logging and the Log pane (docs/audit/2026-12/06-roadmap.md N-51) come with them.

Closes before rc.1; anything still open then slips as Should-v1 (docs/audit/2026-12/06-roadmap.md §2).

Declarative event hooks moved to Post-v1 (TASK-6, Ideas) per decision-011: they add SDK surface and can ship in a 1.x minor. A startup notice naming failed modules is Post-v1 polish (TASK-096, Post-V1 — Search & Settings), not part of this milestone.
