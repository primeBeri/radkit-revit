# Decision record — Core dependency isolation (MV-11, TASK-082)

**Date:** 2026-07-04 · **Status:** Decided — defer to Revit 2027's native model; status quo for V1
**Update 2026-12-08 (TASK-109):** 2027 was measured. The status quo holds on all three years in 1.0, and native isolation moves to after 1.0. See [2026-12-08 Revit 2027 isolation and TFM](2026-12-08-revit-2027-isolation-and-tfm.md) (decision-022).
**Register:** MV-11 (route-to-v1 report 03 §2) · **Spike:** TASK-082

## Problem

`RadKit.Revit.Core.dll` deploys its NuGet dependencies beside itself into `Addins\{year}\`
(Serilog + sinks, Huml.Net, Material.Icons(.WPF), Nice3point.Toolkit/Extensions, WPF-UI at
runtime via Default-ALC load). All of them load into **Revit's default AssemblyLoadContext** —
process-wide, shared with every other installed add-in. Any co-installed add-in shipping a
different version of the same library enters a first-load-wins race (classic Revit DLL-hell).
RadKit isolates its *modules'* dependencies meticulously (collectible `ModuleLoadContext` per
module) but leaves its *own* exposed.

## Options compared

### 1 · Status quo (chosen for V1)

Dependencies stay in the default context. Risk is real but bounded: Serilog's API surface is
famously stable across majors; Huml.Net is obscure (collision essentially impossible); the
Nice3point libraries are ubiquitous in the Revit ecosystem *because* they are version-tolerant;
Material.Icons.WPF and WPF-UI are less common in other add-ins. Mitigations already shipped:
central pins + per-year lockfiles (QC-12/MV-02), a deliberately small dependency surface.

### 2 · Nice3point.Toolkit isolation — NOT AVAILABLE any more

The Toolkit's `AssemblyLoadContext`-based add-in isolation (isolated context for classes derived
from its `ExternalCommand`/`ExternalApplication`) **was removed in Toolkit 2026.0.0** — the
author's stated reason being that isolation "will be moved to Revit itself" (the 2027 native
model). **Empirically verified during this spike:** neither Toolkit **2026.1.0** nor
**2025.2.0** (both pinned by this repo) contains any load-context/isolation types — the 2025.x
line received the same removal in its later releases. Two consequences:

- The option is moot going forward — building on it would mean pinning an old Toolkit line.
- **Risk retired for the R25 build:** RadKit's `App : ExternalApplication` does *not* get
  silently isolated on Revit 2025 with Toolkit 2025.2.0. Had it (as in early 2025.0.x), the
  module ALC whitelist would have broken catastrophically — see the constraint below.

### 3 · Hand-rolled Core ALC

Load Core + its deps into RadKit's own isolated context. Structurally incompatible with the
current module contract (next section) unless the whitelist is redesigned to delegate to *Core's*
context instead of Default — a deep, risky rework: `RadKitCommandProxy` slot types are
instantiated **by Revit** from the default context (the AppDomain-backed `CommandRegistry`
exists precisely because dispatch crosses contexts), WPF resource lookup walks
`Application.Current` (app scope, default context), and every `InternalsVisibleTo`/test seam
assumes one Core identity. Cost far exceeds the bounded status-quo risk, immediately before the
platform solves it natively.

### 4 · Wait for Revit 2027's native isolation model ✅ RECOMMENDED

Revit 2027 (.NET 10) introduces explicit, platform-side add-in isolation declared in the
`.addin` manifest (`PublicAssemblies`, `ClientIdDependency`, `ContextNameDependency`) — the
platform owns the context graph and type-identity bridging, which is exactly the part a
hand-rolled solution cannot do cleanly. The Toolkit dropped its own isolation in anticipation.
Adopting the native model is part of the already-scheduled Revit 2027 assessment (PV-12,
route-to-v1 report 03 §4 — calendared ~Q4 2026 when the 2027 SDK is stable and the
2025/2026 .NET 10 retrofit lands).

## The hard constraint — WPF-UI / SDK Default-ALC sharing (AC #2)

`ModuleLoadContext.DelegateToDefaultPrefixes` (`Loader/ModuleLoadContext.cs`) delegates
`RadKit.Revit.SDK`, `Nice3point.Revit`, `Wpf.Ui`, the WPF stack, and the BCL to the **Default
ALC** to preserve type identity across the module boundary. (Update 2026-12-08, TASK-181 and TASK-220:
the list is now `DefaultContextPolicy.ContractPrefixes`; Revit's .NET platform also always comes from
Default, and any other package the module ships, `Microsoft.Extensions.*` included, loads from the
module's folder; decision-024.) Two load-bearing dependents:

- **The SDK contract**: a module's `IRadKitModule` must be the *same `System.Type`* as Core's —
  that only holds if both resolve the SDK from one shared context.
- **WPF-UI split-scope theming** (`.claude/rules/wpf.md`): the ThemesDictionary lives at
  `Application.Current.Resources` (app scope) and module windows resolve `Wpf.Ui` types via the
  Default ALC. One `Wpf.Ui.dll` instance, in the default context, is an assumption baked into
  both Core's theming and every module window.

Any isolation of Core that moves the SDK/WPF-UI/Toolkit assemblies out of the default context
breaks both unless the whitelist redirects to Core's context — which is the option-3 rework.
Isolating *only* the leaf dependencies (Serilog, Huml.Net, Material.Icons.WPF) would be
technically possible but buys little: they are the least collision-prone part of the surface
(Serilog aside), and it still forks Core's identity story into two contexts.

## Decision

**Status quo for V1; adopt Revit 2027's native isolation model under PV-12.** No implementation
follow-up is warranted now. Interim policy:

- Keep Core's dependency surface minimal — every new Core PackageReference is DLL-hell surface;
  prefer SDK/BCL solutions where reasonable.
- If a real-world collision is reported before 2027 adoption (most likely candidate: Serilog),
  the tactical fix is pinning/upgrading to the colliding add-in's major, not isolation.
- PV-12 reassessment task tracks the 2027 work (backlog: TASK-109).

## Sources

- [Nice3point/RevitToolkit — Readme](https://github.com/Nice3point/RevitToolkit) and
  [releases](https://github.com/Nice3point/RevitToolkit/releases) (isolation removed in
  2026.0.0, "moved to Revit itself"); assembly inspection of Toolkit 2025.2.0 / 2026.1.0
  (this spike, 2026-07-04): no load-context types in either.
- [Autodesk forum — "Nice3PointPlugin doesn't create a separate context"](https://forums.autodesk.com/t5/revit-api-forum/nice3pointplugin-doesn-t-create-a-separate-context/td-p/13428981)
- Route-to-v1 report 03 (`plans/route-to-v1/03-multi-version-and-deployment.md`) §1/§2 —
  Revit 2027 isolation model summary (PublicAssemblies/ClientIdDependency/ContextNameDependency).
