---
updated_date: '2026-12-08T17:46:32Z'
title: >-
  TASK-109: net10.0-windows for every Revit year (the Bootstrap stays net8 on
  2025 and 2026), and the 2027 build matrix
id: decision-023
date: '2026-12-08T17:21:28Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
TASK-109 AC#3; decision-010 sent the net8 versus net10 question here.

Nice3point's 2027 packages ship only net10.0-windows: a net8 project fails restore with NU1202. decision-010 makes the .NET 10 runtime the floor (2025.5+, 2026.5+, 2027).

Measured:
- net10 builds against the 2025 and 2026 packages had 0 warnings.
- They ran on 2025.5 and 2026.5: start-up, modules Active, dispatch. The in-Revit suite was not run on those two years.
- net8-built modules loaded beside the net10 Core with one IRadKitModule identity. The target framework is not part of assembly identity.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
- net10.0-windows on every year for: the SDK, SDK.Testing, Core, both test projects, the fixtures, the sample modules, the template, module projects, and the Icon Helper (net10.0).
- The Bootstrap stays net8.0-windows on 2025 and 2026; 2027's API package forces net10 there. It references only the Revit API and can never be replaced in 1.x. On a build below the floor it still loads and shows a floor message (TASK-165).
- 2027 API pins follow the lowest-stable-line policy: RevitAPI, RevitAPIUI and AdWindows at 2027.0.x. The Toolkit and Extensions have a RevitAPI reference of 27.0 or lower, or a recorded reason why not.
- The 2027 build matrix:
  - Debug R27 and Release R27, REVIT2027, packages.2027.lock.json, obj\2027 and the Addins\2027 deploy;
  - a 2027 package group, with the old !='2025' group narrowed to =='2026';
  - a 2027 CI leg and an R2027 bundle component;
  - the runner's -Configuration 'Debug R27'.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- TASK-155 makes the switch, and both TFMs go on the freeze-gate list; the freeze gate confirms them.
- Module authors get one TFM and one template. A net8 module project or test project must retarget to net10 to take a 1.0 SDK or SDK.Testing package (NU1202). Modules already built for net8 still load; keep one net8-built fixture in the in-Revit tier to prove it.
- TASK-155 also runs the in-Revit suite on net10 on 2025.5 and 2026.5.
- Builds below 2025.5 and 2026.5 get the Bootstrap's floor message, not a raw load error. TASK-110 and N-27 state the floor.
- The .NET 10 class-library APIs become available (C# 14 already was, via LangVersion latest). Guidance that says '.NET 8' is swept in TASK-155.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- net8.0-windows for 2025 and 2026, with net10.0-windows for 2027. Rejected: two TFMs for authors and the template, #if around BCL differences, and an out-of-support TFM, all to serve builds below the floor.
- The SDK multi-targets net8 and net10. Rejected: there is no installed base to protect (decision-001), and it doubles the per-year SDK package matrix.
- The Bootstrap on net10 everywhere. Rejected: it can never be replaced, and on net8 it can report the floor instead of failing silently.
<!-- SECTION:ALTERNATIVES:END -->

