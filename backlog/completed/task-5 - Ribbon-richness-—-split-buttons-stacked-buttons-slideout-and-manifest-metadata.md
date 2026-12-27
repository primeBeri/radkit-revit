---
id: TASK-5
title: >-
  Ribbon richness — split buttons, stacked buttons, slideout, and manifest
  metadata
status: Done
assignee: []
created_date: '2026-06-15T21:47:00Z'
updated_date: '2026-12-09T03:22:24Z'
labels:
  - framework
  - ribbon
milestone: m-2
dependencies: []
modified_files:
  - src/RadKit.Revit.SDK/Config/ButtonType.cs
  - src/RadKit.Revit.SDK/Config/ButtonConfig.cs
  - src/RadKit.Revit.SDK/Config/PulldownItem.cs
  - src/RadKit.Revit.SDK/Config/ModuleHighlightMode.cs
  - src/RadKit.Revit.SDK/ModuleManifest.cs
  - src/RadKit.Revit.Core/Ribbon/RibbonBuilder.cs
  - src/RadKit.Revit.Core/Ribbon/AdWindowsBridge.cs
  - src/RadKit.Revit.Core/Loader/ModuleLoader.cs
  - src/modules/AlphaModule/module.huml
  - src/modules/BetaModule/module.huml
  - src/RadKit.Revit.SDK.Tests/TestData/sample-module.huml
  - src/RadKit.Revit.SDK.Tests/ModuleManifestDeserializationTests.cs
  - src/RadKit.Revit.SDK.Tests/ModuleManifestValidationTests.cs
  - >-
    src/RadKit.Revit.SDK.IntegrationTests/Fixtures/RibbonFixtureModule/module.huml
  - src/RadKit.Revit.SDK.IntegrationTests/RibbonIntegrationTests.cs
  - .claude/rules/huml.md
priority: medium
ordinal: 3000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Expand the ribbon builder to support the full set of button patterns used by real-world Revit tools, and round out module manifest metadata.

**Ribbon additions (all are HUML config + RibbonBuilder work, no module API changes):**
- **Split button (A4):** Primary action + dropdown of related actions (SplitButtonData). Most-used pattern in dense toolbars.
- **Split-push button:** Variant where the dropdown arrow is separate from the primary click area.
- **Stacked buttons (A5):** 2 or 3 small buttons stacked vertically in a panel column (RibbonPanel.AddStackedItems). Common when space is tight.
- **Panel slideout (A8/A14):** Expandable area at the bottom of a panel, revealed by clicking the panel's corner arrow. Additional low-priority buttons live here.

**Manifest metadata round-out (A15):**
- Per-button `help-url` field → sets Revit's built-in help link on the button tooltip
- Per-button tooltip image (image path or Material Symbol name)
- Module-level `highlight: true` / badge (e.g. "New") to flag recently added tools in the ribbon

**HUML schema** and SDK POCOs (ButtonConfig, PulldownItem, RibbonConfig) will need extending for each new type. Detail at implementation time — spike against Revit API docs before committing schema.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Split button type supported in module.huml with primary command and dropdown items
- [x] #2 Stacked button layout (2 or 3 items) supported in module.huml panel config
- [x] #3 Panel slideout area supported; buttons declared in slideout section appear behind the panel expand arrow
- [x] #4 Per-button help-url field wires to Revit's built-in tooltip help link
- [x] #5 Module highlight/badge field surfaces a visual indicator on the ribbon button
- [x] #6 All new button types survive a hot-reload without errors
- [x] #7 AlphaModule and BetaModule manifests updated to demonstrate at least one new type each
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Implemented per approved plan (C:\Users\<user>\.claude\plans\plan-task-5-please-pure-fairy.md).

SDK schema (POCO, kebab keys map automatically):
- ButtonType.cs: added SplitButton, Stack, Slideout.
- ButtonConfig.cs: added `Stacked` (List<ButtonConfig>) and `HelpUrl`.
- PulldownItem.cs: added `HelpUrl`.
- New ModuleHighlightMode.cs (None/New/UpdateAvailable); ModuleManifest.Highlight added.
- ModuleManifest.ValidateRibbon() (non-fatal, separate from the fatal Validate()): split needs >=1 item, stack needs 2-3 children, <=1 slideout/panel, help-url must be absolute http/https, push needs command, link needs url. ModuleLoader logs these as warnings.

Core ribbon (RibbonBuilder.cs):
- Extracted CreateButtonData (returns RibbonItemData; registers proxy/link slots) + FinishButton (tracks icons, populates pulldown/split children from the live button per G-03).
- BuildButton: Push/Link/Pulldown/Split via CreateButtonData+AddItem; Stack via BuildStack -> AddStackedItems(2|3) reading live refs from the return; Slideout is a no-op in BuildButton.
- BuildPanel: intercepts the Slideout marker -> panel.AddSlideOut() once (warns on a 2nd); runs ApplyModuleHighlight post-pass.
- help-url wired via ApplyHelpUrl -> RibbonItemData.SetContextualHelp(ContextualHelp(Url)) on Push/Link/Pulldown/Split + pulldown items.
- RegisterButton extended for SplitButton (= pulldown items) and Stack (recurse children); Slideout no-op.
- Hot-reload kept opaque: GetProxyNameForButton returns null for composites (documented); ApplyModuleHighlight re-applied in RebuildModule + SyncModuleButtons.

Module highlight: AdWindowsBridge.SetPanelHighlight reflects Autodesk.Internal.Windows.HighlightMode (confirmed members None/New/Updated; UpdateAvailable -> Updated) and degrades to no-badge on failure.

Headless tests (xUnit, all 161 green): sample-module.huml gained a 2nd panel (split + stack + slideout + trailing push) + help-url + module highlight; ModuleManifestDeserializationTests asserts the new fields; ModuleManifestValidationTests covers ValidateRibbon (stack 1/4, split 0 items, non-http help-url, two slideout markers, valid ribbon, and Validate() ignores ribbon).

In-Revit (NUnit, RibbonIntegrationTests): RibbonFixtureModule gained split/stack/slideout; new test Ribbon_CompositeButtons_SurviveReloadWithoutErrors asserts they build and persist across ReloadModule. Not run here (requires launching Revit).

Demo manifests: AlphaModule (split + stack + help-url + highlight:new), BetaModule (split + slideout). Docs: .claude/rules/huml.md extended (new types table, help-url, highlight, hot-reload caveat).

Out of scope (follow-ups): per-button tooltip-image (deferred per user); diffable removal of composites on reload; theme-tracking composite PARENT icons; per-button highlight override; deep nesting in stacks.
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-06-29 21:27
---
Code-complete and headless-tested (161/161 xUnit green; full solution builds clean). Remaining gate: in-Revit verification — run `pwsh tools/run-integration-tests.ps1` (new RibbonIntegrationTests.Ribbon_CompositeButtons_SurviveReloadWithoutErrors) and the manual Revit 2026 smoke (split dropdown + sync, 2/3 stacked 16px buttons, slideout behind the expand arrow, help-url link, module New badge, reload-survival, theme toggle).
---

created: 2026-06-29 21:39
---
In-Revit integration suite green: 11/11 passed (incl. Ribbon_CompositeButtons_SurviveReloadWithoutErrors). AC #1/#2/#3/#6 verified (split+stack+slideout build and survive reload without errors); AC #7 done. AlphaModule now demonstrates ALL new features: split (AlphaSplit), stack (AlphaStack), slideout (marker + 2 buttons), help-url (HelloBtn), module highlight (highlight: new). AC #4 (help-url link) and #5 (New badge) are wired + headlessly validated but are visual-only — left unchecked pending the manual Revit smoke (hover HelloBtn for the help link; confirm the New badge on Alpha's buttons).
---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Added ribbon richness to the RadKit framework — split buttons, stacked buttons (2–3), panel slideouts, per-button help-url, and a module-level highlight badge — as pure HUML-config + RibbonBuilder work (no module-facing API change).

Schema (SDK POCOs): ButtonType gained SplitButton/Stack/Slideout; ButtonConfig gained Stacked + HelpUrl; PulldownItem gained HelpUrl; new ModuleHighlightMode + ModuleManifest.Highlight; non-fatal ModuleManifest.ValidateRibbon() (split ≥1 item, stack 2–3, ≤1 slideout/panel, http/https help-url) logged as warnings by ModuleLoader.

Builder (RibbonBuilder): shared CreateButtonData/FinishButton; split via SplitButtonData (face-synced), stack via AddStackedItems(2|3) reading live refs from the return (G-03, 16px icons), slideout via a flat-list marker → panel.AddSlideOut(); help-url via SetContextualHelp; highlight via AdWindowsBridge.SetPanelHighlight (reflects Autodesk.Internal.Windows.HighlightMode, degrades to no-badge). Hot-reload keeps composites opaque (like pulldowns) and re-registers child proxies + re-applies highlight.

Verification: full solution builds clean; headless xUnit 161/161; in-Revit NUnit 11/11 (incl. composite-survives-reload); manual Revit smoke confirmed by user — New badges render and the help link works. AlphaModule demonstrates all five features; BetaModule shows split + slideout; .claude/rules/huml.md updated.

Follow-ups (out of scope): per-button tooltip-image (deferred); diffable composite removal on reload; theme-tracking composite parent icons; per-button highlight override; deep nesting in stacks.
<!-- SECTION:FINAL_SUMMARY:END -->
