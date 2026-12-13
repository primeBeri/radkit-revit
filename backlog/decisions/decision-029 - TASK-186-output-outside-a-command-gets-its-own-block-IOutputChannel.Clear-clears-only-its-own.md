---
id: decision-029
title: >-
  TASK-186: output outside a command gets its own block; IOutputChannel.Clear
  clears only its own
date: '2026-12-10T05:44:45Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
TASK-186 AC#1 (03 CQ-21). A channel from GetOutputChannel used with no command running (an event handler, OnRevitStartup) had its writes silently dropped by OutputHistory while CoreOutputChannel still opened the Output window, empty. IOutputChannel.Clear() emptied the whole history, every module's blocks included. The owner decides the semantics (MANUAL-CHECKS §2 items 4a and 4b); the recommendation is built and reversible before the 1.0 baseline.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
A write with no command running opens an ad hoc block named for its channel (OutputCommandBlock.IsAdHoc: no outcome, no footer, listed as 'outside a command'). The channel's later writes join it; the next command, or another channel's write outside a command, ends it. A write during some other command lands in that command's block, attributed to its own channel. IOutputChannel.Clear() clears only the channel's own open block (OutputHistory.ClearOwn); the window's Clear button still clears everything.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
Nothing a module writes is lost, and the window never opens empty. One module can no longer wipe another's results. A command that called Clear() at its start to empty the window now clears only its own (empty) block: the window's button is the way to clear everything.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
Log only: an out-of-command write becomes one Information line in the Log tab and never opens the Output window. Rejected as the default: a module that writes to Output means the user to see it.
<!-- SECTION:ALTERNATIVES:END -->

