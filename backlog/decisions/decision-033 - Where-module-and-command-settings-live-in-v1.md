---
updated_date: '2026-12-16T11:21:38Z'
id: decision-033
title: Where module and command settings live in v1
date: '2026-12-16T02:06:13Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
TASK-350.04: pyRevit's Tab Colouring keeps about five options in pyRevit's central Settings window. RAD·kit's port needs a home for them, and the question is wider: where do a module's and a command's settings live in v1? Options and the spike's findings: docs/planning/2026-12-16-tab-colouring-spike.md.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
Accepted by the owner (2026-12-16), option B: for v1 a module stores its settings with the SDK's GetSettings<T>/SaveSettings<T> (shipped; module-settings.md), and offers a settings command of its own, such as 'Tab Colouring Settings…' beside the toggle. No new SDK contract before the 1.x freeze.

The owner's reasoning: modules own their settings. pyRevit for RAD·kit is an optional install and must not be forced on users, so RAD·kit's own settings hold only settings for RAD·kit's core functionality, and a module's settings stay with that module. A central RAD·kit settings window stays post-v1 (m-5) and must keep that split.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
Each module builds its own settings window (Core's IRadKitUiService dialogs help). A later central window can present the same settings objects without moving them. Settings are shared across Revit years, as module-settings.md says.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
A. Per command: each command with options opens its own window, storage left to it. B. The SDK's module settings, edited by the module's own settings command (proposed). C. A central RAD·kit settings window with pages contributed by modules: one place for users, but a new SDK contract and Core window, frozen for 1.x if added before 1.0.
<!-- SECTION:ALTERNATIVES:END -->

