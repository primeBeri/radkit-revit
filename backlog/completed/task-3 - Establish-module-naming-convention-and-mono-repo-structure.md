---
id: TASK-3
title: Establish module naming convention and mono-repo structure
status: Done
assignee: []
created_date: '2026-06-15T21:46:00Z'
updated_date: '2026-12-13T00:36:00Z'
labels:
  - framework
  - docs
milestone: m-1
dependencies: []
modified_files:
  - docs/conventions/module-naming.md
  - CLAUDE.md
  - docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md
  - .claude/rules/huml.md
priority: high
ordinal: 2300
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Define and document the canonical naming convention for RADkit modules — covering HUML id, C# assembly/namespace, and repo structure. This decision must be made before the PyRevit Tools repo is created (TASK-3) as it sets the pattern all future modules follow.

**Agreed design intent:**
- Drop "Revit" from module identity (redundant in a Revit plugin system)
- Support grouped module families (e.g. PyRevitTools has sub-modules: Project, Analysis, DrawingSet, Modify, Selections, Toggles) that share a ribbon tab but are separate assemblies updated independently
- A mono-repo houses a module family; individual sub-modules are separate .csproj files within it
- Alpha/beta modules stay isolated in their own assembly — production modules are clean
- Community/third-party authors use their own author segment

**Convention to define:**
| Concern | Convention | Example |
|---------|-----------|---------|
| HUML `id` | `{author}.{family}.{submodule}` (kebab-case) | `pyrevit.tools.project` |
| C# namespace | `{Author}.Modules.{Family}.{SubModule}` | `PyRevit.Modules.Tools.Project` |
| Assembly name | matches namespace root | `PyRevit.Modules.Tools.Project.dll` |
| Repo name | `radkit-module-{family}` | `radkit-module-pyrevit-tools` |
| Ribbon tab | Declared in HUML `tab` field; shared tabs merged automatically | `"PyRevit Tools"` |

**Deliverable:** A short CONTRIBUTING.md / convention doc in the main repo (or a Backlog document) covering the above, plus any updates to CLAUDE.md and the module.huml schema reference.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Convention document exists covering HUML id format, C# namespace, assembly name, and repo naming
- [x] #2 Grouped module family pattern is documented with a concrete example (e.g. PyRevitTools family)
- [x] #3 Mono-repo structure (one repo, multiple .csproj sub-modules) is documented with directory layout
- [x] #4 CLAUDE.md is updated to reference the convention
- [ ] #5 The convention is applied consistently in the first PyRevit Tools repo (TASK-3)
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Docs-only task. Four files touched:
1. CREATE docs/conventions/module-naming.md — canonical convention reference (AC #1, #2, #3)
2. MODIFY CLAUDE.md — Coding Conventions + Solution Structure + Architecture sections (AC #4)
3. MODIFY docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md — rewrite Module Identity + Solution Structure sections
4. MODIFY .claude/rules/huml.md — update id/assembly/entry-type examples in scalar table; add cross-link

AC #5 (convention applied in first PyRevit Tools repo) deferred to TASK-4 — cannot be verified here. No code changes; no Alpha/Beta module renames; loader already accepts any conforming names.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Docs-only change — no code modified, no behaviour change, no module renames.

## What was done

**Created** `docs/conventions/module-naming.md` — the canonical convention reference (AC #1, #2, #3). Covers:
- Why (drop "Revit", families, GUID as identity key)
- Full naming table: family member (`{author}.{family}.{submodule}`, `{Author}.Modules.{Family}.{SubModule}`) and standalone (`{author}.{module}`, `{Author}.Modules.{Module}`) with two-segment fallback
- Worked examples: `pyrevit.tools.project` / `PyRevit.Modules.Tools.Project.*` and `acme.roomsync` / `Acme.Modules.RoomSync.*`
- Grouped module family section with full `module.huml` head for PyRevit Tools Project sub-module (AC #2)
- Mono-repo directory layout for `radkit-module-pyrevit-tools` (AC #3)
- Runtime note: convention is authoring-only; loader resolves by assembly+entry-type+guid

**Modified** `CLAUDE.md` (AC #4):
- Solution Structure: replaced the stale `RadKit.Revit.Modules.Architecture.RoomSync/` example with the real `AlphaModule`/`BetaModule` test modules; noted production families live in separate repos; added `docs/conventions/` to the tree
- Architecture: extended the "Module identity" bullet with a link to the convention doc
- Coding Conventions: replaced "modules use their own namespace freely" / "No enforced naming prefix" with the `{Author}.Modules.{Family}.{SubModule}` convention summary and the exemption note for sample modules

**Modified** `docs/superpowers/specs/2026-03-16-rad-revit-plugin-system-design.md`:
- `### Module Identity`: rewrote Human ID and Namespaces bullets to the new convention; dropped "entirely the developer's choice" / "does not enforce or recommend"; added link to convention doc as authoritative source
- Solution Structure: replaced the `RadKit.Revit.Modules.Architecture.RoomSync/` example subtree with the real `AlphaModule`/`BetaModule` entries plus a note about production families
- Module Manifest example: updated `id`, `assembly`, `entry-type`, and `tab` values to match the new standalone convention (`acme.roomsync`, `Acme.Modules.RoomSync.dll`, etc.); corrected `min-revit-version` to int (was quoted string)

**Modified** `.claude/rules/huml.md`:
- Added cross-link to `docs/conventions/module-naming.md` under the schema header
- Updated `id` row: now shows both family (`pyrevit.tools.project`) and standalone (`acme.roomsync`) forms
- Updated `assembly` row: worked examples (`PyRevit.Modules.Tools.Project.dll` / `Acme.Modules.RoomSync.dll`)
- Updated `entry-type` row: worked examples with the `*ModuleEntry` suffix pattern

## AC #5 — Deferred to TASK-4
"Convention applied in the first PyRevit Tools repo" cannot be closed here — the repo does not exist yet. TASK-4 must apply and verify the naming convention in practice.
<!-- SECTION:FINAL_SUMMARY:END -->
