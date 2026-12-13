---
id: TASK-4
title: PyRevit Tools module — repo setup and first Wipe command ports
status: Done
assignee:
  - primeBeri
created_date: '2026-06-15T21:47:00Z'
updated_date: '2026-12-13T00:36:01Z'
labels:
  - module
  - pyrevit-tools
milestone: m-1
dependencies: []
references:
  - >-
    https://github.com/pyrevitlabs/pyRevit/tree/develop/extensions/pyRevitTools.extension/pyRevit.tab/Project.panel/Wipe.pulldown
modified_files:
  - PyRevit.Modules.Tools.Project/ProjectModuleEntry.cs
  - PyRevit.Modules.Tools.Project/module.huml
  - PyRevit.Modules.Tools.Project/PyRevit.Modules.Tools.Project.csproj
  - PyRevit.Modules.Tools.Project/Wipe/WipeUnusedViewTemplatesCommand.cs
  - PyRevit.Modules.Tools.Project/Wipe/WipeUnusedFiltersCommand.cs
  - PyRevit.Modules.Tools.Project/Wipe/WipeUnusedViewsCommand.cs
  - PyRevit.Modules.Tools.Project/Wipe/WipeAllConstraintsCommand.cs
  - PyRevit.Modules.Tools.Analysis/AnalysisModuleEntry.cs
  - PyRevit.Modules.Tools.Analysis/module.huml
  - PyRevit.Modules.Tools.Analysis/PyRevit.Modules.Tools.Analysis.csproj
priority: high
ordinal: 2400
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Create the radkit-module-pyrevit-tools repository and ship the first sub-module (Project) with a handful of ported Wipe commands.

This is a permanent first-party module family with long-term intent to grow alongside RADkit's feature set and eventually engage the PyRevit community (not as a replacement but as a symbiotic project sharing tools bidirectionally).

**Repo structure (mono-repo):**
```
radkit-module-pyrevit-tools/
  PyRevitTools.Project/          # first sub-module
    PyRevitTools.Project.csproj
    module.huml
    src/
      ProjectModuleEntry.cs      # IRadKitModule
      Wipe/
        WipeUnusedViewsCommand.cs
        WipeUnusedFamiliesCommand.cs
        WipeUnusedFiltersCommand.cs
        ...
  PyRevitTools.Analysis/         # placeholder .csproj, no commands yet
  README.md
```

**First Wipe commands to port (3–5 from pyRevit Project panel):**
Choose simple, document-scoped operations with no complex UI or state — e.g.:
- Wipe Unused Views
- Wipe Unused Filters
- Wipe Unused View Templates
- Wipe All Constraints (or similar)

Each command should:
- Inherit RadKitCommandBase
- Declare `availability: "document-open"` in module.huml
- Show a TaskDialog confirmation before wiping
- Report results via `Output.WriteLine()` (count of items removed)
- Log the operation via `Log.Info()`

**Dependencies:** Naming convention (TASK-2.3 naming task), M1 complete (RadKitCommandBase + Output window), M2.1 (availability declarations).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 radkit-module-pyrevit-tools repo exists with the agreed mono-repo structure
- [x] #2 PyRevitTools.Project sub-module builds against RadKit.Revit.SDK without errors
- [x] #3 module.huml follows the agreed naming convention (HUML id, tab name, availability declarations)
- [x] #4 At least 3 Wipe commands are ported and functional in Revit 2026
- [x] #5 Each Wipe command confirms with a TaskDialog before executing
- [x] #6 Each Wipe command reports the count of removed items via Output.WriteLine()
- [x] #7 Each Wipe command uses availability: document-open so the button is disabled with no active document
- [x] #8 The module hot-reloads correctly via the RADkit developer mode watcher
- [x] #9 Sub-module assemblies (Analysis, etc.) exist as placeholder projects with module.huml stubs
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
New repo: C:\\src\\radkit-module-pyrevit-tools\n\n**Structure delivered:**\n- Directory.Build.props, .gitignore, README.md (with pyRevit attribution + GPL-3 note), RadKit.Module.PyRevitTools.sln\n- PyRevit.Modules.Tools.Project: ProjectModuleEntry + 4 Wipe commands under Wipe/\n- PyRevit.Modules.Tools.Analysis: placeholder AnalysisModuleEntry + stub module.huml\n\n**SDK path:** `..\\..\\RadKit\\src\\RadKit.Revit.SDK\\RadKit.Revit.SDK.csproj` (two levels up from sub-module dir to the repositories folder\\, then into RadKit). Production: swap for NuGet package.\n\n**Deploy:** Both sub-modules build clean (0 warnings, 0 errors) and deploy to %APPDATA%\\RadKit\\Revit\\2026\\Modules. config.huml updated from 2025→2026. Alpha/Beta module csprojs also updated to 2026.\n\n**Wipe commands:**\n- WipeUnusedViewTemplatesCommand: in-use set from ViewTemplateId of non-template views\n- WipeUnusedFiltersCommand: in-use set from View.GetFilters() across all views incl. templates; AreGraphicsOverridesAllowed() guard\n- WipeUnusedViewsCommand: conservative exclusions (Internal/ProjectBrowser/SystemBrowser/Schedule/Legend/DrawingSheet ViewTypes, active view, dependents, sheet-placed via Viewport + ScheduleSheetInstance)\n- WipeAllConstraintsCommand: document-wide OST_Constraints, strong TaskDialog warning, default No\n\n**ACs #4 and #8** need manual Revit verification.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
All 9 ACs verified. 4 Wipe commands confirmed functional in Revit 2026 (Unused View Templates, Unused Filters, Unused Views, All Constraints — each with TaskDialog confirm, Output reporting, and document-open availability). Hot-reload via the developer-mode watcher confirmed working. Repo at radkit-module-pyrevit-tools, both sub-modules deployed to %APPDATA%\\RadKit\\Revit\\2026\\Modules.
<!-- SECTION:FINAL_SUMMARY:END -->
