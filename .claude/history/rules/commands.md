# History: .claude/rules/commands.md

The rule file is the "why is it shaped this way / what must not regress" note for the command-dispatch path
and the SDK command surface; author-facing guidance is `docs/conventions/command-authoring.md`.

## Dispatch · `ResolveAndInitialize` is a testability seam
- **Date / task:** TASK-027.
- **Rule now:** `commands.md` › *Dispatch*.
- **Why:** The resolve → load-type-from-module-ALC → instantiate → (initialise) block was extracted from
  `RadKitCommandProxy.Execute` into `internal static ResolveAndInitialize(entry, moduleInfo, UIApplication,
  out CoreOutputChannel?)`. `Execute` still owns the shell (logging scope, `CurrentUiApplication`,
  `BeginCommand`/`EndCommand`, the try/catch, the final `instance.Execute(commandData,…)`). `Execute` cannot be
  driven from a test: `ExternalCommandData` has no public constructor and `commandData.Application` is
  dereferenced immediately. The seam lets `RibbonIntegrationTests` exercise real cross-ALC resolution and
  then invoke the resolved command with a `null` command-data fixture.
- **Evidence:** The extract was a pure move; guarded by the headless suite plus a manual ribbon click.
  `ResolveAndInitialize` later also became a `PathContainment` call site (QC-06, see `loader.md`).
- **Rejected:** —
- **Superseded entries:** —

## SDK surface · `IRevitCommandContext` is orchestration-only
- **Date / task:** TASK-023.
- **Rule now:** `commands.md` › *`IRevitCommandContext` is orchestration-only*.
- **Why:** The context abstracts only active document/UIDocument handles, a selection snapshot plus live
  `Selection` escape hatch, and a named-transaction runner. "No wrappers" was the task's hard line: the Revit
  API is enormous and versioned. The SDK already surfaced concrete Revit types
  (`IOutputChannel.WriteElementLink(ElementId,…)`, `RadKitCommandBase.Run(ExternalCommandData)`), so this was
  consistent, not a new precedent. Real `Document`/`Element`/`ElementId` are native-backed and cannot be
  constructed or faked headless (the Win-error-126 wall), so the context buys the imperative-shell /
  functional-core seam instead; the worked example is `SDK.Tests/Examples/SelectionMath.cs` +
  `SelectionMathTests.cs` (plain xUnit, no `StaFact`). Both `SelectedIds` and `Selection` are exposed at the
  cost of one extra property.
- **Evidence:** —
- **Rejected:** `IDocument`/`IElement`/`ISelection` wrappers; a fake `Document`.
- **Superseded entries:** —

## Core · `RevitCommandContext` resolves the document lazily; null-object throws
- **Date / task:** TASK-023.
- **Rule now:** `commands.md` › *`RevitCommandContext` (Core)*.
- **Why:** Lives at `src/RadKit.Revit.Core/Commands/RevitCommandContext.cs`, built by the proxy from
  `commandData.Application`. Lazy resolution mirrors the proxy's Output-window element-link click handler
  (`CurrentUiApplication` comment in `RadKitCommandProxy.cs`) and the cross-ALC
  `CommandRegistry.CurrentUiApplication` store. `RadKitCommandBase.Context` defaults to
  `NullRevitCommandContext.Instance` (analogue of `NullOutputChannel`): `HasActiveDocument == false`,
  null/empty document/selection members, but `UiApplication`/`RunTransaction` throw because there is no
  session to back them.
- **Evidence:** —
- **Rejected:** Caching the `UIDocument`; a silently-returning fake.
- **Superseded entries:** —

## Initialize · two-touch-point invariant
- **Date / task:** TASK-023.
- **Rule now:** `commands.md` › *Dispatch* (second bullet).
- **Why:** `IRadKitCommandInitializer.Initialize` was widened a second time (it previously gained
  `IRadKitServiceProvider`) to add `IRevitCommandContext context`. No module implements or calls it
  (infrastructure, explicit-impl, invisible on derived command types). Sites:
  `src/RadKit.Revit.SDK/RadKitCommandBase.cs`, `src/RadKit.Revit.Core/Commands/RadKitCommandProxy.cs`.
- **Evidence:** The compile break at those two sites is the test.
- **Rejected:** Overloads.
- **Superseded entries:** —

## SDK docs · `cref` ambiguity
- **Date / task:** TASK-023 era.
- **Rule now:** `commands.md` › *SDK doc-comment `cref`s*.
- **Why:** `Autodesk.Revit.Exceptions.InvalidOperationException` clashes with
  `System.InvalidOperationException` in XML-doc `cref` resolution (CS0419, treated as an error);
  `Element`/`ElementId`/`TransactionStatus` resolve ambiguously too.
- **Evidence:** Build error CS0419.
- **Rejected:** —
- **Superseded entries:** —

## Proxy slots · exhaustion is non-fatal
- **Date / task:** TASK-036 (AC#4); placeholder naming TASK-076.
- **Rule now:** `commands.md` › *Proxy-slot exhaustion is non-fatal*.
- **Why:** `Assign*` used to throw `InvalidOperationException`; the throw bubbled to `RibbonBuilder.BuildPanel`'s
  per-button catch and silently dropped the button with no warning. Placeholders point at two standalone Core
  classes — `PoolExhaustedCommand : IExternalCommand` (defensive `TaskDialog` if ever clicked) and
  `NeverAvailable : IExternalCommandAvailability` (`IsCommandAvailable => false`) — shared by every
  placeholder, so one overflow never starves the rest (AC#4). Placeholder name format
  `{guid:N}_Exhausted_{panel}_{button}`. `RibbonItem.Enabled` was unused anywhere in the repo and its
  reliability in Revit's host unverified. Call sites forced by nullable refs: `CreateButtonData` push/link,
  `BuildPulldownItem` push/link, `RegisterModuleButtons`, `ResolveLeafProxyName` (post-RV1-B names).
- **Evidence:** The nullable-ref compile is the AC#4 test.
- **Rejected:** Throwing; `RibbonItem.Enabled`; a placeholder for availability overflow (availability is
  secondary; keep the button working).
- **Superseded entries:** —

## Proxy slots · pool spec drift guard
- **Date / task:** TASK-075; pool resizing TASK-056.
- **Rule now:** `commands.md` › *Slot pool spec and headless counters*.
- **Why:** `ProxyTypePool`'s cctor resolves every slot type from `ProxySlotPoolSpec` and throws on the first
  miss at Revit static-init. `ProxySlotDriftTests` parses the generated `RadKitProxySlots.cs` (linked into the
  test project's TestData as `RadKitProxySlots.generated.txt`) and asserts each pool declares exactly
  `0000..count-1` in the spec's namespace, so drift fails headless instead of as a Revit startup crash.
- **Evidence:** `ProxySlotDriftTests`.
- **Rejected:** —
- **Superseded entries:** —

## Proxy slots · counters extracted to `ProxySlotCounter`
- **Date / task:** TASK-036 era.
- **Rule now:** `commands.md` › *Slot pool spec and headless counters*.
- **Why:** Loading `ProxyTypePool` JIT-loads `RevitAPIUI.dll` (slot types derive from `RadKitCommandProxy`).
  Dedup cache, capacity cap and utilisation/threshold maths moved to the Revit-free POCO
  `Commands/ProxySlotCounter.cs`; `ProxyTypePool` is a thin wrapper (three counters + three `Type[]`).
  `LogUtilisation` logs one Information line per pool and a Warning when `used/total > 0.80`.
- **Evidence:** `ProxySlotCounterTests` (incl. `ExceedsThreshold`).
- **Rejected:** —
- **Superseded entries:** —

## Modifier keys · read first in `RadKitCommandProxy.Execute`
- **Date / task:** 2026-12-15, TASK-351.
- **Rule now:** `commands.md` › *`RevitCommandContext` (Core)*, the second bullet.
- **Why:** `GetKeyState` reports a key as of the last input message the UI thread read, so the keys are those of the
  click only if nothing pumps messages before the read. Reading them as `Execute`'s first statement keeps any later
  dialog or Dispatcher frame from letting a quick user's key-up through.
- **Evidence:** smoke leg 351-1 on 2025, 2026 and 2027: a first run (which loads the command) and a later click, each
  with Shift let go at once, report Shift. The production-readiness review corrected the first wording, which blamed
  a module's first load (an assembly load pumps no messages).
- **Rejected:** `GetAsyncKeyState` (the keyboard now, not at the click); WPF's `Keyboard.Modifiers` (the same queue
  state, but WPF in Core's read path for nothing).
- **Superseded entries:** —
