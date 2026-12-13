---
id: m-6
title: "Post-V1 — Module Store, Catalogue & CLI"
---

## Description

Post-1.0 ecosystem work, out of scope for 1.0 (docs/audit/2026-12/00-v1-definition.md:148-149). Likely a separate sub-project.

- a Store browsing UI over a curated remote catalogue (DRAFT-1);
- a build-time module.huml check (the old `radkit validate`), as an MSBuild target or CLI verb, if load-time messages prove insufficient. RADKIT000-003 check only the Revit year and API/SDK references; RADKIT004 (split from TASK-125) reads only min-core-version;
- a `radkit` CLI, only if the module template and the SDK MSBuild targets leave a real gap;
- seeding default modules for all users (PV-11);
- opt-in signed-module enforcement (`require-signed-modules` spike, split from TASK-042);
- verifying the staged Core's publisher and restricting Core bundles (docs/audit/2026-12/06-roadmap.md N-61);
- further source types such as a generic HTTPS index (V1-20, Post-v1 by decision-006).

Already delivered elsewhere: the update-source model and pipeline (RV1-F: TASK-091/092/094/095). 1.0 work, not here: first install from a zip (V1-17) and the catalogue list (V1-48), organisation-wide sources and policy (V1-19), the module packaging target (V1-18), Copy Diagnostics (V1-36) and the trust-model documentation (V1-37, TASK-042).
