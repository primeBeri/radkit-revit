---
paths:
  - "**/Output/**"
  - "**/Output*.cs"
  - "**/LogPane.cs"
---

# Output window rules — RadKit

Output/Log model and panes. General WPF rules (theming, code-only windows) live in `wpf.md`;
DataGrid/ComboBox templates in `wpf-templates.md`. Story behind these rules: `.claude/history/rules/output-window.md`.

## Keep the Output model POCO-only

- Never add an `Autodesk.Revit.*` or `System.Windows.*` type to `OutputHistory`,
  `OutputCommandBlock`, `OutputBlockState`, `OutputEntry`, `OutputBlockText`, `OutputHistoryText`,
  `OutputLineLayout` or `OutputViewSelection` — a Revit type puts these headless-tested types behind the
  `RevitAPI.dll` load wall, and a WPF one makes them need an STA thread. (`CoreOutputChannel` in the same folder is Revit-bound; don't move
  logic into it that needs a headless test. `OutputState` is WPF-only and STA-tested through its
  `IUiDispatcher` seam.)
- Never block in `OutputState`'s write path; worker writes are posted, a UI-thread write drains the queue through its
  own write only and leaves later ones behind input (TASK-294; `OutputStateDispatchTests`).
- Keep a posted drain bounded (`MaxDrainBatch`, `DrainBudget`) and its re-post behind input, and keep `_drainPosted` set
  until the batch ends: a drain per write at normal priority starves Revit's input (TASK-213).
- Queue every write that can change which block the next write lands in (begin, end, a clear) through
  `InvokeChangingTheOpenBlock`: a worker's write to a full command block is counted at enqueue, sound only while no
  such change is queued (TASK-338).
- Carry element-link ids as raw `long`; resolve to Revit only on click
  (`RevitElementSelection.SelectAndShow`), so no Revit object is captured or retained by history.

## `OutputHistory` — the single Output store

- `OutputState.History` is the only Output model; blocks own their entries. Don't reintroduce a
  flat entry stream or `CommandStart`/`CommandEnd` marker entries (those enum members are reserved
  and unused) — headers/footers are derived from block metadata at render time
  (`OutputBlockText.StartHeader`/`EndFooter`).
- `CoreOutputChannel` stays a thin forwarder into `OutputState` → `History` inside
  `InvokeOnUiThread`; `EndCommand(outcome)` takes no duration (elapsed is derived from the block).
- Lazy flush is delegated to the history's single `OutputBlockState`: a block is created on the
  first `AppendEntry` after `BeginCommand`, so a silent command enrols nothing. Commands are
  sequential (one open at a time); don't add interleave handling without a design.
- Two independent caps: the ring (`Math.Clamp(size, 1, 1000)`, default 20) counts **command** blocks and
  evicts the oldest command; ad hoc blocks have their own share (`AdHocCapacity`, 5), so each kind evicts
  only its own oldest (TASK-274). The per-block `EntryCap` (default 5000) is **keep-head** for a command —
  later entries only bump `TruncatedCount` — while a full ad hoc block rolls over to a fresh one.
- `Sequence` stays monotonic across `Clear()` — it is the block identity the master list keys on.
- `Clear()` (the window's button) and `ClearOwn()` (a channel's `IOutputChannel.Clear()`, its own open
  block only) must re-arm a running command (`_pending.Begin(Title, StartedAt)`), so the next write
  opens a fresh block — otherwise every post-clear write and the `BlockEnded` are silently dropped;
  an ad hoc block is not re-armed. Pinned by `OutputHistoryTests` (`Clear_WhileRunning_*`) and
  `OutputOutsideACommandTests`.
- A write with no command running is never dropped: it opens an ad hoc block for its channel
  (`IsAdHoc`, no outcome, no footer), ended by the next `BeginCommand` or another channel's write
  (TASK-186). Only an appended entry may open the window, so it never opens empty. A channel is its
  (module id, command name) pair. "Last command" shows `LastCommandBlock` (the newest command block, else
  the newest block): pass it to the reducer's start/entry/end events and render it in the pane, so an ad hoc
  block never moves that view (TASK-274). `EndCommand` disarms a silent command, or the next write would open
  an unclosed block under its title.
- `ClearOwn` raises `BlockRemoved`, not `BlockEvicted`: eviction is always the oldest block of its kind,
  never one the Last-command view shows, so that view ignores it; a removal is the newest, which it must re-render.
- `OutputState.History` must stay lazily created (`_history ??= …`): the Serilog sink touches
  `OutputState.Instance` before `App.OnStartup` calls `ConfigureHistorySize`, so an eager
  initialiser bakes in the default size. `ConfigureHistorySize` is a no-op once `History` exists;
  the clamp lives only in `OutputHistory` (the config POCO carries none).

## Subscription lifecycle — the load-bearing rules

- Release subscriptions in `Detach()`, called from `OutputWindow.OnClosed`, **never on `Unloaded`**:
  `SwitchTab` swaps `_tabContent.Child`, so the inactive tab's content fires `Unloaded` on every
  switch and output/log capture would silently stop while the other tab is shown.
- `OutputTabView` owns every `OutputHistory` subscription; `OutputCommandList` and `OutputPane`
  are passive renderers driven by direct calls (`OutputPane.Detach()` is a deliberate no-op).
  `LogPane` owns its own `OutputState.LogEntries` subscription, so its `Detach()` really
  unsubscribes. `OnClosed` must call both `_outputTabView.Detach()` and `_logPane.Detach()`.
- Prefill and subscribe in one synchronous stretch — no `await`/`InvokeAsync` between snapshotting
  `History.Blocks` and `+=` — so a window created mid-stream by `EnsureVisibleForOutput` misses and
  duplicates nothing.
- History events are raised inside `InvokeOnUiThread`'s drain, so subscribers are already on the UI
  thread; don't add marshalling in the UI. A subscriber that throws is logged to `Trace` and does
  not reach the writer.
- `LogPane` ctor order: set the level combo's `SelectedIndex = 0` before attaching `SelectionChanged`,
  and build the `DataGrid` (assigning `_logView`) before the trailing `PopulateLogPane()`.
- The Module and Command combos belong to `LogFilterCombos` (TASK-054): change their items or selection only through it,
  whose own changes never re-filter, or the two drop-downs rebuild each other.

## Rendering

- Full re-render (`OutputPane.ShowView`) on structural events (`BlockStarted`/`Ended`/`Evicted`/
  `Cleared`, selection change); incremental `AppendLive` only on `EntryAppended` — a full render
  per entry is O(n²) for chatty commands. Route event → action through the pure
  `OutputViewSelection` reducer, not ad-hoc branches. `EntryAppended` is for kept entries only; a block past
  `EntryCap` raises `BlockTruncated` once, and its end's re-render shows the count (TASK-200).
- `RenderAll` renders newest-first, so the open block renders first; capture its inline cursor
  (`_openOutputParagraph`/`_atStartOfOutputLine`) and `_currentBlock` then and restore them after
  the loop, or the next `AppendLive` lands in an older block.
- Auto-advance only in the "Last command" view; never hijack a pinned block. If the pinned block is
  evicted, fall back to Last command (`FallBackToLastCommand`).
- `OutputHistoryText` (Save) and `OutputPane.RenderEntryInto` (screen) must both go through
  `OutputLineLayout.Resolve` for prefix and inline-composition rules — never re-implement them in
  either consumer.
- Save-only divergences belong in `OutputHistoryText`, not the shared model: blocks oldest-first,
  `Separator` as a visible `────` rule, `ElementLink` with ` (id: N)`.
- Save all/current serialise the **model** (`OutputHistoryText`), never the `FlowDocument` (it only
  holds the current view); Copy stays `FlowDocument` text. Save current resolves from
  `_currentMode`: All → disabled.

## Verification

The panes have no headless test. After changing them, run the manual Revit Output/Log smoke and
include the load-bearing regression: repeated tab switches do not stop output or log capture.
