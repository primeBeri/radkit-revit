---
id: decision-028
title: >-
  TASK-186: the manifest schema types stay public and settable; GetManifest
  returns a copy
date: '2026-12-10T05:44:34Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
TASK-186 AC#3 (03 CQ-21): GetManifest() returned Core's own ModuleManifest, whose schema types (ModuleManifest, RibbonConfig, PanelConfig, ButtonConfig, PulldownItem; about 90 public API lines) are public with setters, so a module could change Core's ribbon model. The owner decides whether they stay public and mutable (MANUAL-CHECKS §2 item 4c, recommendation built, reversible before the 1.0 baseline).
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
They stay public and settable. GetManifest() returns a deep copy on every call (ManifestSnapshot, a JSON round trip), so nothing a module does to it reaches Core.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
No breaking change at 1.0 for authors who read GetManifest().Name or .Version. Huml.Net keeps the setters it needs. The copy costs a serialisation per call, so authors read the manifest once in OnLoad. ManifestSnapshotTests walks every public property of the full golden-corpus manifest, so a property the round trip cannot copy fails a test.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
EditorBrowsable(Never) on the setters: hides them from IntelliSense only; still public API. Making the ribbon types internal: a breaking change for no author benefit, and Huml.Net would need internal access.
<!-- SECTION:ALTERNATIVES:END -->

