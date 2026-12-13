# History: .claude/rules/output-window.md

Split out of `.claude/rules/wpf.md` on 2026-11-08, then condensed into rules-plus-history form the
same day. Entries hold the narrative, task IDs and reasoning removed from the rule file, near-verbatim
where it carried reasoning.

## OutputHistory ring buffer · Revit-free, command-keyed model
- **Date / task:** TASK-29
- **Rule now:** output-window.md › *Keep the Output model POCO-only*, *`OutputHistory` — the single
  Output store*
- **Why:** the Output-window v2 master/detail buffer is a pure POCO ring (`OutputHistory` holding
  `OutputCommandBlock`s, `src/RadKit.Revit.Core/Output/`), behind the same Revit-free wall as
  `OutputBlockState`/`OutputEntry`, so it is unit-tested headless. Lazy flush is delegated: it owns
  one `OutputBlockState`; the block is created + enrolled on the first `AppendEntry` after
  `BeginCommand` — identical semantics to the then-`CoreOutputChannel`. The running command is
  `Current` (also at the tail of `Blocks`), closed by `EndCommand`. Truncation rendered via
  `OutputBlockText.TruncationMarker(n)`.
- **Evidence:** `OutputHistoryTests`.
- **Note:** the old rule said "the whole `Output/` folder is Revit-free"; as of 2026-11-08
  `CoreOutputChannel.cs` (`using Autodesk.Revit.DB`) and `OutputState.cs` (`using System.Windows`)
  are not, so the rule now names the POCO classes explicitly.
- **Superseded entries:** —

## OutputPane extraction · from the OutputWindow god-object
- **Date / task:** TASK-30
- **Rule now:** output-window.md › *Subscription lifecycle* (Detach, never Unloaded)
- **Why:** the Output tab's rendering moved into `OutputPane : DockPanel`
  (`src/RadKit.Revit.Core/UI/OutputPane.cs`); since TASK-31 it is the detail half of
  `OutputTabView`. At TASK-30 the pane held an `OutputState.OutputEntries.CollectionChanged`
  subscription (that collection was later deleted by TASK-31); releasing it on `Unloaded` would
  silently stop capture whenever the Log tab was shown, because `OutputWindow.SwitchTab` swaps
  `_tabContent.Child`. Element links: the `ElementLink` click handler calls
  `RevitElementSelection.SelectAndShow(idValue)` directly — the window's old `SelectElementInRevit`
  forwarder was removed; the raw `long` id keeps Revit out of the closure.
- **Evidence:** no headless test (WPF/Revit-bound); manual Revit Output smoke — light/dark render,
  element-link click-through, auto-show, Copy/Export/Clear, Log-tab no-regress.
- **Superseded entries:** —

## LogPane extraction · finishes the god-object decomposition
- **Date / task:** TASK-49
- **Rule now:** output-window.md › *Subscription lifecycle*
- **Why:** the Log tab's content moved into `LogPane : DockPanel`
  (`src/RadKit.Revit.Core/UI/LogPane.cs`) as a pure behaviour-preserving move — no change to
  filtering, sort, auto-scroll or the DataGrid Option-B template choices in `wpf.md`. Unlike
  `OutputPane`, it `+=`-subscribes to `OutputState.LogEntries.CollectionChanged` in its own ctor (after
  prefilling via `RefreshLogFilterChoices` + `PopulateLogPane`), so its `Detach()` actually
  unsubscribes. Ctor build order mirrors the old `BuildLogTab` + ctor-prefill: combos set
  `SelectedIndex = 0` before `SelectionChanged` is attached (no premature `PopulateLogPane`); the
  `DataGrid` (assigning `_logView`) is built before the trailing `PopulateLogPane()`.
- **Evidence:** manual Revit Output/Log smoke — filters, sort, severity badges, auto-scroll,
  Open-Log-File, dark/light toggle, and the load-bearing one: repeated tab switches do not stop log
  capture.
- **Superseded entries:** —

## Master/detail Output tab · `OutputTabView` / `OutputCommandList`
- **Date / task:** TASK-31 (also TASK-52)
- **Rule now:** output-window.md › *`OutputHistory` — the single Output store*, *Subscription
  lifecycle*, *Rendering*
- **Why:** the Output tab became `OutputTabView : Grid` — master `OutputCommandList` (left) + detail
  `OutputPane` (right), split by a `GridSplitter`; `OutputWindow` hosts `new OutputTabView()`.
  - Single store: `OutputState.History` (constructed at `DefaultSize` 20) replaced the flat stream;
    **`OutputState.OutputEntries` was deleted** because entries carry no block id, so a flat list
    can't be sliced per command. Removed: per-channel `OutputBlockState`, `FlushStartIfPending`, and
    the `CommandStart`/`CommandEnd` marker entries (enum members now reserved/unused). Header/footer
    derived at render time in `OutputPane.RenderBlockInto`; the footer end-timestamp is reconstructed
    as `StartedAt + Elapsed` (the live end time isn't kept).
  - TASK-52 dropped the former ignored `duration` parameter from `CoreOutputChannel.EndCommand`; the
    proxy keeps its `Stopwatch` only for the structured `{Elapsed}ms` log line.
  - Events (`BlockStarted`/`EntryAppended`/`BlockEnded`/`BlockEvicted`/`Cleared`) are System-only and
    headless-tested; because `OutputState` mutates inside `InvokeOnUiThread`, subscribers get them on
    the UI thread.
  - Prefill + subscribe synchronously: `EnsureVisibleForOutput` runs *after* the `AppendOutput` that
    fired the un-heard events; the prefill snapshot covers them, and with no dispatcher yield the
    single UI thread partitions the stream cleanly.
  - Full render on structural events is cheap at ≤20 blocks and avoids fragile incremental
    top-`Section` splicing; `EntryAppended` → `AppendLive` O(1) into the open block's `Section`.
  - `RenderAll` cursor capture: the shared inline-cursor fields get clobbered by the older blocks
    rendered after the open one.
  - Auto-advance (AC #3): `BlockStarted` → `AdvanceToNewest` for Last command (the pinned "Last
    command" row stays highlighted, not the new per-block row), `RerenderAll` for All commands,
    `Ignore` for a pinned block. `BlockStarted` fires before the ring-eviction loop, so on a full
    ring the started-handler briefly re-renders an extra block and `BlockEvicted` then re-renders the
    pruned ring — harmless, both synchronous before any layout pass.
  - Pinned-block eviction → `FallBackToLastCommand` (a pinned view of a gone block would be stale).
  - Element links in history (AC #5) replay through the same `RenderEntryInto` → `Hyperlink` path
    with the raw `long` id — satisfied by construction.
- **Evidence:** `OutputViewSelectionTests` (reducer), `OutputHistoryTests` (events); UI by manual
  smoke — the five ACs plus regressions: silent command pops nothing, Clear keeps the Log tab,
  subscriptions survive tab switches.
- **Rejected:** incremental top-`Section` splicing for structural events; marshalling in the UI.
- **Superseded entries:** TASK-30's per-pane `OutputEntries` subscription (`OutputPane.Detach()` is
  now a no-op kept for host symmetry).

## Save all/current and Clear all · model-based serialisation
- **Date / task:** TASK-32
- **Rule now:** output-window.md › *Rendering* (Save bullets), *`OutputHistory`* (Clear re-arm)
- **Why:** toolbar became Copy / Save all / Save current / Clear all. Copy stays `FlowDocument` text
  (WYSIWYG of the current view); Save serialises the model via `Output/OutputHistoryText`
  (`All(history)` / `Block(block)`), reusing `OutputBlockText.StartHeader/EndFooter/TruncationMarker`.
  Save current resolves from `_currentMode` (stored by `ShowView`): Last → newest, Pinned → that
  block, All → null (disabled). `UpdateToolbarState` gates Copy/Save all/Clear all on
  `OutputState.HasOutput`.
- **AC#4 Clear re-arm:** if `Current` is open when `Clear()` runs, the block is dropped but the
  command kept running via `_pending.Begin(Title, StartedAt)`, so the next write opens a fresh block
  (next sequence id, original `StartedAt`). Without it `_pending` stays `_started=true`,
  `TryFlushStart()` returns false and every post-clear write is dropped (and `EndCommand` fires no
  `BlockEnded`). Trigger: module `output.Clear()` mid-execution (`CoreOutputChannel.Clear` →
  `OutputState.ClearOutput` → `History.Clear`); the toolbar button can't be clicked mid-run (Revit
  holds the UI thread).
- **Evidence:** `OutputHistoryTextTests`; `OutputHistoryTests` (`Clear_WhileRunning_*`).
- **Rejected:** Save from the `FlowDocument` (holds only the current view).
- **Superseded entries:** —

## Shared line layout · `OutputLineLayout` replaces hand-maintained twins
- **Date / task:** TASK-53
- **Rule now:** output-window.md › *Rendering* (`OutputLineLayout.Resolve` bullet)
- **Why:** `OutputHistoryText` and `OutputPane.RenderEntryInto` were twins of the same attribution +
  inline-composition state machine, pinned only by `OutputHistoryTextTests`. Both now call
  `OutputLineLayout.Resolve(entry, atLineStart, out next)`, returning a medium-neutral
  `OutputSegment` (`Kind`, `Prefix`, `Text`, `ElementId`, `ContinuesOpenLine`, `ClosesOpenLineFirst`,
  `EndsLine`). Shared rules: `[Module] [Command] ` prefix (line-start only, omitted when both empty)
  and inline composition (`Inline` leaves the line open; the next `Line` continues it un-prefixed).
  Three intended Save-only divergences stay in `OutputHistoryText`: oldest-first (chronological
  transcript vs newest-first All view), `Separator` as a visible `────…` rule (vs ~blank line in
  Copy), `ElementLink` with ` (id: N)` (vs label-only on screen).
- **Evidence:** `OutputLineLayoutTests` (first headless coverage of these rules);
  `OutputHistoryTextTests` pins the integrated text.
- **Superseded entries:** —

## Config-driven history size · lazy `History`
- **Date / task:** TASK-33
- **Rule now:** output-window.md › *`OutputHistory`* (lazy-creation bullet)
- **Why:** `CoreConfig.OutputHistorySize` (HUML `output-history-size`, default 20) sizes the ring;
  `App.OnStartup` calls `OutputState.Instance.ConfigureHistorySize(_config.OutputHistorySize)` right
  after `ConfigLoader.Load`, before any output. The clamp lives only in `OutputHistory`, matching
  `LogBufferSize`. `History` is lazy because the Serilog sink touches `OutputState.Instance` for
  `LogEntries` during startup, before `ConfigureHistorySize`. Lazy `??=` needs no lock — `History` is
  only created/accessed on the UI thread.
- **Evidence:** AC#4 (default/custom/clamp) headless-tested in `CoreConfigTests`.
- **Rejected:** eager field initialiser (bakes in `DefaultSize`).
- **Superseded entries:** —

## Never block the write path · ordered posted queue
- **Date / task:** 2026-12-07, TASK-158 (audit CQ-01)
- **Rule now:** output-window.md › *Keep the Output model POCO-only* (never-block bullet; `OutputState`
  STA-tested), *Subscription lifecycle* (drain bullet); updater.md › the sync-over-async bullet
- **Why:** `InvokeOnUiThread` used a blocking `Dispatcher.Invoke` off the UI thread. Update Modules
  blocks the UI thread in `GetAwaiter().GetResult()`; `ConfigureAwait(false)` puts the continuations
  on the thread pool, and their Serilog lines (source failures, the dev-mode GitHub 304 Debug line)
  reach `OutputWindowSink` → `AppendLog` → `Invoke`: each thread waits on the other, with no timeout.
- **Evidence:** `OutputStateDispatchTests` (STA, real dispatcher behind `IUiDispatcher`). Today's
  `Invoke` failed all four (bounded timeouts). Plain `BeginInvoke` failed two: a worker's output
  posted before the UI thread's `EndCommand` was applied after it and dropped (no open block), and a
  throwing subscriber escaped. The FIFO queue that the UI thread drains before its own write passes all four.
- **Rejected:** plain `BeginInvoke`/`InvokeAsync` (cross-thread order, escaping exceptions);
  `Invoke` with a timeout (still stalls the worker, and drops on expiry); reporting drain failures
  through Serilog (re-enters the queue — `Trace` instead).
- **Superseded entries:** "`CoreOutputChannel` and `OutputState` … don't move logic into them that
  needs a headless test" — `OutputState` is now STA-tested through its seam.
## 2026-12-10: output outside a command; a channel's Clear (TASK-186)

- **What happened:** a write with no command running was dropped while the window still opened, empty, and a
  module's `Clear()` emptied every module's history. Now it opens an ad hoc block (decision-029) and `Clear()`
  removes only the channel's own open block (`ClearOwn`).
- **Found in review:** a command that wrote nothing left `OutputBlockState` armed, so the next out-of-command write
  opened a never-closed block under its title (`TryEnd` now disarms); and `ClearOwn` first reused `BlockEvicted`,
  which the Last-command view ignores by design (eviction is always the oldest), so the view kept showing the
  cleared block. Fixed with a separate `BlockRemoved` event.
- **Rejected:** one shared ad hoc block for every channel (it would break "`Clear()` clears only your own");
  log-only for out-of-command writes (the module meant the user to see them).
- **Open:** writes outside a command can crowd out command history (MANUAL-CHECKS §2 item 4; draft).

## 2026-12-10: ad hoc blocks get their own share; Last command follows commands (TASK-274)

- **What happened:** the TASK-186 "Open" item. Two channels writing in turn outside a command made one block per
  write, so a burst evicted every command from the 20-block ring and each new block moved the Last-command view;
  a chatty channel's single block hid its newest lines past the 5000-entry keep-head cap.
- **Decided (owner, MANUAL-CHECKS §2 item 4, as recommended):** ad hoc blocks are kept apart in a share of 5
  (`AdHocCapacity`), each kind evicting only its own oldest; "Last command" shows `LastCommandBlock` (the newest
  command block, else the newest block, so the window never opens empty). Claude's call on top: a full ad hoc
  block rolls over to a fresh one, so the newest lines stay visible.
- **Rejected:** one open ad hoc block per channel (interleaving channels in time is what the user reads); making the
  share configurable (no one asked; `output-history-size` keeps its meaning, now counting commands only).

## 2026-12-10: a bounded posted drain, and Log writes coalesced past the cap (TASK-213)

- **What happened:** found by TASK-158's review. The posted write queue was unbounded, and one posted drain ran until
  the queue was empty. A module logging per element from `Parallel.ForEach` could outpace the UI thread: memory grew,
  and the drain held Revit's UI thread past the end of the burst.
- **Measured (fake dispatcher, `OutputStateDispatchTests`):** before the change, 2,000 log writes gave 2,000 `Add`s
  and 1,500 `Remove`s, and each removal makes `LogPane` reconcile in full. A write made during a drain posted its own
  Normal-priority drain, because the flag was cleared before draining.
- **Decided:**
  - **A bounded drain.** A posted drain applies at most 256 writes or 15 ms, then re-posts at Background priority.
  - **The flag stays set until the batch ends.** It is then cleared and the queue checked again: the same Dekker
    argument, applied at the end instead of the start.
  - **Log entries wait in their own queue, trimmed to the cap**, so 2,000 writes now give exactly 500 `Add`s.
  - **UI-thread writes still drain fully,** for ordering.
- **Rejected:**
  - Lowering the first post's priority: output from an idle queue should appear at once.
  - A hard cap on queued Output writes: `OutputHistory` already caps each block (`EntryCap`), and dropping output
    the module wrote is a different decision from coalescing a ring the user can't see past.
- **Review (Pass 1):** the first version's Log flush looped until its queue was empty, so a writer logging
  steadily still held the UI thread (C1). The flush now applies at most a cap's worth of entries and queues itself
  again behind the waiting writes. Also fixed:
  - `EnsureVisibleForOutput` posted once per worker write; it now keeps one pending post.
  - The drain budget is injectable, so the count tests no longer depend on the wall clock.
  - A failed post no longer strands Log-only writers.
  - The inline-`Post` fallback at shutdown no longer recurses once per batch.

## TASK-200 (2026-12-13): only kept entries are announced

A command writing past the 5,000-entry cap raised `EntryAppended` for every dropped entry, so the pane rendered and
queued a scroll for each line the history did not keep (audit CQ-27). `OutputCommandBlock.Add` now reports whether it
kept the entry; `OutputHistory` raises `EntryAppended` only then, and `BlockTruncated` once, on the first dropped entry.
The pane shows an uncounted notice while the block runs (its count would go stale, since no event follows) and the
counted marker when the block's end re-renders it (`OutputBlockText.TruncationNotice`). `AppendLive` keeps at most one
scroll pending, as `LogPane` already did. Checked in Revit 2025, 2026 and 2027 with 5,010 entries: one live notice, line
4,999 shown and line 5,000 not, "…10 entries truncated" after the end.
