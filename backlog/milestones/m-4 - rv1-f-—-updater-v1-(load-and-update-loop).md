---
id: m-4
title: "RV1-F — Updater v1 (load and update loop)"
---

## Description

Route-to-v1 milestone F: Core and every installed module can be checked and updated from inside Revit, all at once or one at a time, without freezing Revit, with staging and rollback so that a failed update never leaves things worse than before (docs/audit/2026-12/00-v1-definition.md: V1-05, V1-06 with RV1-E, V1-07 to V1-17, V1-19, V1-44 to V1-48).

Delivered: sources:: config with path (local folder or UNC) and github-repo sources (docs/conventions/core-config.md:17); notify-only, throttled startup check; crash-safe staging, journal and quarantine; in-session module swap with backup until Active; stage-time compatibility gate; Core self-update staged by Core and applied by the bootstrap (TASK-7/083/091/092/094/095/106/122/124).

Remaining Must-v1: update all, including Error and Disabled modules, with staged-Core sequencing (V1-08); update one (V1-09); a never-downgrade Core apply with failures surfaced (V1-10); rollback when the new version fails to load on the restart path, for modules and Core (V1-11); a non-blocking source check with a bounded warning (V1-13); GitHub source hardening and the live check (V1-16, TASK-123); install from a module zip (V1-17, decision-005); the SDK-reference gate at load and stage (V1-05, TASK-125); a frozen Bootstrap-to-Core contract (V1-44).

Should-v1: release notes and source in the confirm dialog (V1-12); stage-time RevitAPI-major check (TASK-142); owned-file Core apply and store-url removal before the 1.0 freeze (TASK-117); download progress and cancel (V1-45, TASK-116); remove a module (V1-46); same-year instance lock (V1-47); catalogue install list (V1-48, decision-005); organisation-wide sources and policy through a read-only %PROGRAMDATA% overlay (V1-19, decision-007).

Not in 1.0: legacy 0.9.x state migration (V1-43; decision-001, there is no 0.9.x installed base) and public signing (V1-04, TASK-114; decision-003, 1.0 ships unsigned). Tracked elsewhere: the RC acceptance runs for V1-14/15 in the RV1-E release-candidate record, on Revit 2025, 2026 and 2027 (decision-004).

Out of scope (Post-v1): Module Store UI and remote catalogue (m-6), generic HTTPS URL source (V1-20, decision-006), private-repo authentication, prerelease channels, in-session Core hot-swap, user-initiated downgrade.
