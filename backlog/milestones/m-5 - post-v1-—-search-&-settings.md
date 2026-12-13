---
id: m-5
title: "Post-V1 — Search & Settings"
---

## Description

Post-1.0 user-experience polish, out of scope for 1.0 (docs/audit/2026-12/00-v1-definition.md, "Out of scope"):

- a command palette that finds and runs any loaded command by name, including commands with no ribbon button (TASK-8, palette only);
- a unified settings dialog for the common config.huml fields (sibling task split from TASK-8);
- a global setting to suppress New/Updated highlight badges (TASK-059);
- a once-per-session startup notice listing config.huml fallbacks and modules in Error (TASK-096, widened with the old TASK-8 AC#4).

These do not belong here: update notifications (shipped in RV1-F, TASK-7); Copy Diagnostics (TASK-039, V1-36); and Module Management's 1.0 actions (update one V1-09, install from file V1-17, remove V1-46). The settings dialog may host Module Management as a page but must not retire it.
