---
updated_date: '2026-12-08T19:20:43Z'
title: >-
  A module's own copies load privately, except the contract and Revit's .NET
  platform
id: decision-024
date: '2026-12-08T18:50:35Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
decision-014 let a module ship System.* and Microsoft.* packages, but delegated each such name to the Default ALC whenever Default could serve it at the referenced version or higher (TASK-181). Deciding per name by what Default holds can split a package family across the two contexts, and fail deep in module code (InvalidCast/MissingMethod) instead of at load. Revit's TPA list includes the ASP.NET Core shared framework, so most Microsoft.Extensions.* names are held there. The owner chose 'a module always uses the copies it ships' on 2026-12-08 (TASK-220). The TASK-220 review then showed that the Revit API and the shared libraries expose platform types in their public API (RevitAPI's ElementType.GetPreviewImage returns System.Drawing.Bitmap; Nice3point.Revit.Extensions returns ImmutableDictionary): a module's own newer System.Drawing.Common would bind a different Bitmap and fail with MissingMethodException at the call. Platform assemblies therefore stay shared, like the contract.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
A module's ALC delegates to the Default ALC (1) the contract names (DefaultContextPolicy.ContractPrefixes), (2) Revit's .NET platform, the assemblies of the Microsoft.NETCore.App and Microsoft.WindowsDesktop.App shared frameworks on the TPA list (RuntimePlatform), whenever the TPA copy is at least as new as the copy the module ships, and (3) names the module does not ship. A shipped platform copy newer than Revit's runtime serves every reference to that name in the module, with a Warning; the gate is keyed on the shipped copy, never on each reference, so one module never holds two copies of a name. Every other assembly the module ships loads from the module's folder, even when Default holds the same name (for example ASP.NET Core's Microsoft.Extensions.* on Revit's TPA list).
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- The result depends only on the module's files and the process's TPA list, never on which other add-ins loaded first; the loader no longer reads Default's loaded assemblies.
- A module's copy of a platform assembly is not loaded while Revit's runtime can satisfy the reference (logged at Debug), so platform security fixes arrive with Revit's runtime.
- A module shipping a platform assembly newer than Revit's runtime (current Microsoft.Extensions.* packages bring System.Text.Json and friends from the next .NET) gets its own copy for every reference to it, logged as a Warning: it works, but a platform type it exchanges with the Revit API or Core (System.Drawing.Bitmap) is then a different type. Delegating instead would fail mid-command, since the runtime's binder refuses a higher reference.
- A module's own packages, Microsoft.Extensions.* included, are its own to keep current, and may sit in memory beside a copy Default holds.
- ContractSurfaceTests reads the shared assemblies' public signatures and fails when one names an assembly that is neither contract nor platform; it found AdskRcManaged (Autodesk ReCap), now a contract name.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Keep decision-014's per-name version rule for every System.*/Microsoft.* name and document 'keep a package family on one version' (option b in TASK-220).
- Load every shipped non-contract name privately (TASK-220's first cut): breaks the platform types the Revit API exposes.
- Always delegate platform names (TASK-220's second cut): a reference newer than Revit's runtime then fails mid-command.
- Keep a hand-written list of framework names the shared surface exposes: rejected, the TPA list's folder gives the whole platform with no list to maintain.
<!-- SECTION:ALTERNATIVES:END -->

