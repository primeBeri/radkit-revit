---
paths:
  - "**/Ribbon/RibbonBuilder.cs"
  - "**/Ribbon/AdWindowsBridge.cs"
  - "**/Config/ButtonConfig.cs"
  - "**/Config/PulldownItem.cs"
  - "**/ModuleManifest.cs"
---

# Ribbon highlight badges ("New"/"Updated")

Background: `.claude/history/rules/wpf.md` (TASK-058/064). Walker and naming rules: `ribbon.md`.

- `ButtonConfig.Highlight`/`PulldownItem.Highlight` stay **nullable**: `null` inherits the module
  default, an explicit value — including `None` — overrides it. A non-nullable field cannot express
  explicit suppression.
- Enum fields deserialize via the project-wide kebab-case naming policy; don't add a custom converter.
- `BuildProxyNameToHighlightMap` must enumerate through `RibbonLeafWalker` (same command/url gates as
  the build path) and store an entry for **every** buildable leaf, even when the effective value is
  `None` — so explicit suppression is distinguishable from "no entry".
- Composite pulldown/split parent faces are not individually addressable; they inherit the module
  default through the fallback in `AdWindowsBridge.ApplyResolvedHighlight`.
- Match AdWindows items with the existing `AdWindowsIdMatchesButtonId`; add no new reflection surface
  outside `AdWindowsBridge`'s existing accessors.
- In `ApplyModuleHighlight`, evaluate the all-`None` fast path on the walker **before** building any
  map — otherwise every module pays `ProxyTypePool.Assign*` slot costs. Build the map once per module
  (pass `OwnedPanels`), not once per panel.
- A panel belongs to one module (decision-016, `PanelOwnership`), so a badge never spans two modules'
  items; never reintroduce shared panels without re-solving the badge (proxy names carry no module GUID).
- `RibbonBuilder`/`AdWindowsBridge` are not headless-testable; the `Highlight` deserialization is
  (`ModuleManifestDeserializationTests`; multi-word kebab mapping in `HumlConverterDirectTests`).
