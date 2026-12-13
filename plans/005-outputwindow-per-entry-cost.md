# Plan 005: Eliminate per-log-entry O(n) work on the UI thread in OutputWindow

> **Executor instructions**: Follow this plan step by step. Run every
> verification command and confirm the expected result before moving to the
> next step. If anything in the "STOP conditions" section occurs, stop and
> report — do not improvise. When done, update the status row for this plan
> in `plans/README.md`.
>
> **Drift check (run first)**: `git diff --stat 1fac21d..HEAD -- src/RadKit.Revit.Core/UI/OutputWindow.cs`
> If `OutputWindow.cs` changed since this plan was written, compare the
> "Current state" excerpts against the live code before proceeding; on a
> mismatch, treat it as a STOP condition.

## Status

- **Priority**: P2
- **Effort**: S
- **Risk**: LOW
- **Depends on**: plans/001 (green test gate)
- **Category**: perf
- **Planned at**: commit `1fac21d`, 2026-06-19

## Why this matters

Every single log entry that arrives does **O(n)** work on the WPF UI thread, where
n is the whole log buffer (default `log-buffer-size: 10000`, per
`ConfigLoader.cs`). `OutputWindow.OnLogEntriesChanged` fires once per appended
entry and does two full-buffer passes:

1. `RefreshLogFilterChoices()` → `RefreshComboFromEntries(...)` iterates the
   **entire** `OutputState.Instance.LogEntries` buffer to rebuild the set of
   distinct module/command values — twice (once per combo) — on every entry
   (`OutputWindow.cs:1296-1326`, `:1321` is the `foreach` over all entries).
2. `_logView.Cast<object>().LastOrDefault()` materialises and walks the **entire
   filtered view** just to find the last item to scroll to (`:1027`).

During bursty logging (startup, a module dumping diagnostics, a command logging in
a loop) this is effectively O(n²) over the burst, all on the UI thread, causing
visible lag in the Output window while it is open. The window is closed most of the
time, so this is not catastrophic — but the fix is cheap and removes a sharp edge.
The collection-changed event already carries the new item(s), so the full scans are
avoidable.

## Current state

- `src/RadKit.Revit.Core/UI/OutputWindow.cs:1019-1030` — the per-entry handler:
  ```csharp
  private void OnLogEntriesChanged(object? sender, NotifyCollectionChangedEventArgs e)
  {
      RefreshLogFilterChoices();                       // full-buffer scan ×2 (see below)

      Dispatcher.InvokeAsync(() =>
      {
          var last = _logView.Cast<object>().LastOrDefault();   // materialises whole filtered view
          if (last is not null) _logGrid.ScrollIntoView(last);
      }, DispatcherPriority.Background);
  }
  ```
- `:1296-1326` — `RefreshLogFilterChoices` → `RefreshComboFromEntries`, which does
  `foreach (var entry in OutputState.Instance.LogEntries)` over the full buffer,
  building distinct values into a per-call `HashSet` and appending new combo items.
  It is **idempotent and additive** — re-scanning only ever appends not-yet-seen
  values (the dedup `HashSet` is rebuilt from the combo's current items each call).
- The `NotifyCollectionChangedEventArgs e` already exposes `e.Action` and
  `e.NewItems` — the appended `LogEntry` objects — so the new values can be derived
  from `e.NewItems` instead of the whole buffer for the common `Add` case.
- The Log pane uses an `ICollectionView` (`_logView`) over the observable
  `LogEntries` collection; it auto-tracks additions (no manual rebuild). The
  `LastOrDefault()` is only to scroll the newest visible row into view.

**Conventions to match:**
- The file is code-only WPF; keep edits in that style.
- `RefreshComboFromEntries` already takes a `Func<LogEntry,string?>` selector and
  mutates the combo on the UI thread — preserve that contract; only change *what it
  iterates*.
- Preserve current selection behaviour (the method re-selects the active filter or
  falls back to "All") — do not regress it.

## Commands you will need

| Purpose    | Command                                                                 | Expected               |
|------------|-------------------------------------------------------------------------|------------------------|
| Build Core | `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj`           | 0 warnings             |
| Tests      | `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj`  | `Passed! - Failed: 0`  |

> Note: `OutputWindow` is a WPF window exercised manually in Revit; there is no
> automated UI test harness. This plan's correctness check is a build + a focused
> manual smoke test in Revit (see Test plan). Do not invent a brittle UI test.

## Scope

**In scope** (the only files you should modify):
- `src/RadKit.Revit.Core/UI/OutputWindow.cs` (the two hot paths only)
- `plans/README.md` (status row)

**Out of scope** (do NOT touch):
- `OutputState.cs` / the ring buffer — its capacity and append logic are unchanged.
- The filter predicate `PassesLogFilter` and the DataGrid/ComboBox theming — those
  are correct and load-bearing (see `.claude/rules/wpf.md`). Do not refactor them.
- The full decomposition of `OutputWindow.cs` (it is a 1403-LOC god object) — that
  is a separate, larger effort, deliberately not in this plan.
- The Output pane (`OnOutputEntriesChanged`) — only the **Log** pane's per-entry
  handler is in scope.

## Steps

### Step 1: Make combo-choice refresh incremental for the common Add case

Add an overload (or optional parameter) to `RefreshComboFromEntries` that takes the
specific new entries to consider instead of always scanning the whole buffer. Then
in `OnLogEntriesChanged`, when `e.Action == NotifyCollectionChangedAction.Add` and
`e.NewItems` is non-null, pass only the new items; otherwise (Reset/Remove/initial)
fall back to the full-buffer scan.

Target shape — keep the existing full-scan method as the fallback and add a
new-items path:

```csharp
private void OnLogEntriesChanged(object? sender, NotifyCollectionChangedEventArgs e)
{
    if (e.Action == NotifyCollectionChangedAction.Add && e.NewItems is not null)
        RefreshLogFilterChoices(e.NewItems.OfType<LogEntry>());
    else
        RefreshLogFilterChoices();   // Reset/Remove (ring-buffer eviction): full reconcile

    ScrollNewestIntoView(e);         // see Step 2
}
```

Update `RefreshLogFilterChoices` / `RefreshComboFromEntries` so the incremental
overload iterates only the supplied entries (still appending any genuinely-new
distinct value to the combo — the dedup set is the combo's current items, exactly
as today). The no-argument overload keeps the full-buffer scan for the
Reset/eviction case. Do not change the selection-restore logic.

**Verify**: `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj` → 0 warnings.

### Step 2: Stop materialising the whole filtered view to scroll

Replace `_logView.Cast<object>().LastOrDefault()` with a scroll to the actual newest
entry from the event args. For the `Add` case, the last of `e.NewItems` is the
newest entry; scroll to it directly (the DataGrid will no-op if it is filtered out).
For non-Add cases, scroll to the buffer's last entry via index, not by materialising
the view.

```csharp
private void ScrollNewestIntoView(NotifyCollectionChangedEventArgs e)
{
    Dispatcher.InvokeAsync(() =>
    {
        object? target =
            e.Action == NotifyCollectionChangedAction.Add && e.NewItems is { Count: > 0 }
                ? e.NewItems[e.NewItems.Count - 1]
                : OutputState.Instance.LogEntries.Count > 0
                    ? OutputState.Instance.LogEntries[OutputState.Instance.LogEntries.Count - 1]
                    : null;
        if (target is not null) _logGrid.ScrollIntoView(target);
    }, DispatcherPriority.Background);
}
```

This removes the per-entry `Cast<object>()` enumeration of the filtered view.

**Verify**: `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj` → 0 warnings.

### Step 3: Build clean and confirm no other references regressed

**Verify**:
- `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj` → 0 warnings.
- `grep -n "Cast<object>().LastOrDefault" src/RadKit.Revit.Core/UI/OutputWindow.cs`
  → no matches.
- `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj` → green
  (no test directly covers this file; this confirms nothing else broke).

## Test plan

- No automated UI test exists for `OutputWindow`; do not add a brittle one.
- **Manual smoke test in Revit 2026** (record the result in the PR description):
  1. Build & deploy, launch Revit, open the RAD·kit Output window, switch to the
     Log pane.
  2. Trigger a burst of log entries (load/reload the Alpha + Beta sample modules,
     or run the Alpha "ThrowTest" command which logs then throws).
  3. Confirm: the Module and Command filter combos still populate with the distinct
     module/command values; selecting a filter still works; the grid auto-scrolls
     to the newest row; no visible lag during the burst.
- Verification of "no regression elsewhere": `dotnet test …` green.

## Done criteria

- [ ] `OnLogEntriesChanged` uses `e.NewItems` for the Add case and only falls back
      to a full scan on Reset/Remove
- [ ] The per-entry `Cast<object>().LastOrDefault()` is gone
      (`grep` returns nothing)
- [ ] Combos still populate and filter correctly (manual smoke test passed — noted in PR)
- [ ] `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj` → 0 warnings
- [ ] `dotnet test …` exits 0
- [ ] No files outside the in-scope list modified (`git status`)
- [ ] `plans/README.md` status row updated

## STOP conditions

Stop and report if:

- `OnLogEntriesChanged` / `RefreshComboFromEntries` no longer match the "Current
  state" excerpts (drift).
- Removing the full scan changes combo contents in the manual test (a distinct
  value goes missing) — that means an eviction/Reset path also needs the full
  reconcile; verify the fallback branch covers it before proceeding.
- The ring buffer turns out **not** to raise `Add` with `NewItems` populated (e.g.
  it raises `Reset` on every append). In that case the incremental path never
  triggers — report; the optimisation depends on `Add`+`NewItems` being raised.

## Maintenance notes

- If the Log pane later gains features that change which rows are visible
  independent of appends (e.g. server-side paging), revisit the scroll-to-newest
  logic — scrolling to an evicted/filtered item is a no-op today but assumptions
  may change.
- A reviewer should confirm the Reset/Remove fallback still does a full reconcile,
  since the ring buffer evicts the oldest entry once it is full — that eviction
  must not leave a stale combo entry selected (the existing selection-restore logic
  handles "selected value gone" → falls back to "All").
- This is a targeted hot-path fix, not the `OutputWindow` decomposition; that
  remains a separate opportunity (tech-debt, ~1400 LOC god object).
</content>
