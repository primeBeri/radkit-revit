---
paths:
  - "**/Commands/**"
  - "**/RadKitCommand*.cs"
  - "**/ProxySlot*.cs"
---

# Command rules — RadKit

Author-facing guidance (functional core / imperative shell, `RadKitCommandBase` members, selection and
transaction rules of thumb, the fakes library): `docs/conventions/command-authoring.md` — don't restate
it here. Background and task IDs: `.claude/history/rules/commands.md`.

## Dispatch

- Keep cross-ALC resolution (registry lookup → module ALC → command type → `CommandActivator` →
  initialise) in `RadKitCommandProxy.ResolveAndInitialize`; never inline it back into `Execute`.
  `Execute` takes an `ExternalCommandData` that cannot be constructed in a test, so the seam is the only
  way `RibbonIntegrationTests` can drive real dispatch.
- `IRadKitCommandInitializer.Initialize` has exactly two touch-points — the explicit implementation in
  `RadKitCommandBase` and the call in `RadKitCommandProxy.Execute`. When widening it, update both; never
  add an overload to dodge the compile break (the break is the invariant's test).

## `IRevitCommandContext` is orchestration-only

- Never introduce `IDocument`/`IElement`/`ISelection`-style wrappers; surface `Document`, `Element`,
  `ElementId`, `Transaction`, `TransactionStatus` concrete. Wrapping the versioned Revit object model is
  an unbounded liability and buys no testability (native-backed types cannot be faked headless anyway).
- Keep `System.Windows.*` out of every SDK signature.
- Never try to make the context fakeable with a fake `Document`; testability lives in the pure
  functional core (worked example `SDK.Tests/Examples/SelectionMath.cs`). Keep that example Revit-free.
- Keep both `SelectedIds` (immutable snapshot) and live `Selection`; dropping `Selection` pushes authors
  back to `UiApplication.ActiveUIDocument.Selection`.

## `RevitCommandContext` (Core)

- Keep it `internal sealed`, storing only the `UIApplication` and the click's modifier keys; resolve
  `ActiveUIDocument` lazily on every accessor and never cache the `UIDocument` — the active document can change
  mid-command.
- Read the modifier keys (`ModifierKeySnapshot.Current()`) as the first statement of `RadKitCommandProxy.Execute`:
  `GetKeyState` moves on only as the UI thread reads input, so anything before the read that pumps messages (a dialog,
  a progress window, a Dispatcher frame) lets a quick user's key-up through, and the command sees a plain click.
- Never write a headless test that constructs it; it needs a live `UIApplication`.
- `NullRevitCommandContext` (the default before `Initialize`) must keep **throwing**
  `InvalidOperationException` from `UiApplication` and `RunTransaction`; a silent fake would mask a
  command invoked outside the proxy.

## SDK doc-comment `cref`s

Fully-qualify `System.InvalidOperationException`, `Autodesk.Revit.DB.Element`,
`Autodesk.Revit.DB.ElementId` and `Autodesk.Revit.DB.TransactionStatus` in SDK XML-doc `cref`s: Revit's
`Autodesk.Revit.Exceptions.InvalidOperationException` and namespace overlaps make them ambiguous
(CS0419, an error here). `Document` needs no qualification.

## Proxy-slot exhaustion is non-fatal

The pools in `RadKitProxySlots.cs` (256 command / 256 link / 256 availability) are a global ceiling across
**all** modules; keep the link pool at least as large as the command pool (TASK-238). `ProxyTypePool.Assign*Slot` returns `Type?`; `null` means exhausted.

- Handle `null` at every call site; never silence it with `!`. Primary command/link slot → build a
  disabled placeholder via `RibbonBuilder.BuildExhaustedPlaceholder` with a Warning naming pool, module,
  panel and button. Re-register and availability → skip or soft-degrade.
- Availability overflow returns `string.Empty` (Revit's default availability) with a warning, not a
  placeholder — availability is secondary. Never return `null`: the `AvailabilityClassName` setter
  rejects it.
- Disable placeholders through `AvailabilityClassName` = `NeverAvailable` and `className` =
  `PoolExhaustedCommand` — standalone Core classes, not pool slots, so a placeholder costs zero slots.
  Never use `RibbonItem.Enabled` (unverified in Revit's host).
- Name placeholders via `ProxyNaming.ExhaustedProxyName` (slot-free, so it never collides in the
  append-only name registry; see `ribbon.md`).

## Slot pool spec and headless counters

- Pool prefixes and counts live in Revit-free `ProxySlotPoolSpec`. `ProxyTypePool`'s static constructor
  throws on the first missing slot type — at Revit startup — so change the spec and regenerate
  `RadKitProxySlots.cs` together; `ProxySlotDriftTests` enforces the pairing headless.
- Put dedup, capacity and utilisation/threshold logic in `ProxySlotCounter`, not `ProxyTypePool`:
  loading `ProxyTypePool` JIT-loads `RevitAPIUI.dll` (its slot types derive from `RadKitCommandProxy`).
  Keep `ProxySlotCounter` and `ProxySlotPoolSpec` free of `Autodesk.Revit.*`/`System.Windows.*`.
- The startup audit (`ProxyTypePool.LogUtilisation`, end of `RibbonBuilder.BuildAll`) warns above 80 %
  utilisation or after a refusal, naming the largest users, since the module that filled the pool may not be the
  one greyed out; test the decision via `ProxySlotCounter.ExceedsThreshold`, `Refused` and `LargestUsers`.
