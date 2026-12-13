---
id: TASK-11
title: >-
  OutputWindow log pane — incremental append optimisation (deferred from
  TASK-1.10)
status: To Do
assignee: []
created_date: '2026-06-17 21:16'
updated_date: '2026-06-27 11:24'
labels:
  - framework
  - ui
  - tech-debt
milestone: m-12
dependencies:
  - TASK-1.10
priority: low
ordinal: 10000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Deferred from TASK-1.10 (rich-formatting restoration).

The log pane's `OnLogEntriesChanged` handler currently rebuilds the entire `FlowDocument` on every `CollectionChanged` event (including the `Add` case). This is correct and simple — the 500-entry ring buffer means full rebuilds are bounded — but it could be optimised for the incremental case.

**Deferred scope:**
- `NotifyCollectionChangedAction.Add` → append only the new `LogEntry` rows (filtered) to `_logRtb.Document.Blocks`, instead of clearing and replaying all 500. This mirrors the Output pane's already-incremental `AppendOutputEntry` pattern.
- `NotifyCollectionChangedAction.Remove` (ring-buffer eviction) → remove the corresponding `Paragraph` block. Requires maintaining a mapping from `LogEntry` → `Paragraph` (e.g. a parallel `List<Paragraph>` or `Dictionary`).

**Why deferred:** The ring buffer cap (500 entries) keeps full-rebuild cost negligible in practice. The mapping structure needed for Remove handling adds complexity that isn't justified until profiling shows it matters.

**Constraint:** Any solution must still handle filter changes correctly — a filter change always requires a full rebuild (there is no incremental path when the filter set changes).
<!-- SECTION:DESCRIPTION:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-06-21 21:09
---
Re-homed from M01 to M05. Likely superseded by the OutputHistory ring-rebuild rendering (TASK-029 / TASK-030): full rebuild on selection at a 20-command cap removes the need for incremental append. Re-evaluate when the master/detail rework lands; close as obsolete if confirmed.
---

author: Claude
created: 2026-06-27 11:24
---
Obsolete — archiving. Verified against current `OutputWindow.cs`: the Log pane is no longer a `FlowDocument`/`RichTextBox`, so the premise of this task (`OnLogEntriesChanged` rebuilding the entire FlowDocument; needing a `LogEntry`→`Paragraph` map for Remove) no longer exists. The TASK-1.12 spike migrated the Log pane to a virtualised `DataGrid` bound to an `ICollectionView` (`CollectionViewSource` over `OutputState.LogEntries`). That already delivers exactly the deferred optimisation, for free: `Add` appends a row and `Remove` (ring eviction) removes a row incrementally, with row virtualisation (`VirtualizationMode.Recycling`); `OnLogEntriesChanged` now only reconciles filter choices + queues an O(1) auto-scroll (it explicitly notes "the ICollectionView auto-tracks ObservableCollection changes — no full rebuild needed"), and filter changes call `_logView.Refresh()` (`PopulateLogPane`). Note: superseded by the TASK-1.12 Log-pane DataGrid migration, not by the OutputHistory/master-detail work (TASK-29/30/31) that the earlier comment speculated — that was the Output pane; the Log pane is independent. No code change required.
---
<!-- COMMENTS:END -->
