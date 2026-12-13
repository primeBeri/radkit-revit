---
id: TASK-042
title: Document the trust model for users and admins (V1-37)
status: Done
assignee:
  - '@claude'
created_date: '2026-06-21T21:09:00Z'
updated_date: '2026-12-09T03:42:33Z'
labels:
  - docs
  - security
  - route-to-v1
  - must-v1
milestone: m-22
dependencies: []
priority: high
ordinal: 21800
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Why: RAD·kit Core and every module run at full trust inside Revit's process. The collectible AssemblyLoadContext exists so modules can be unloaded; it does not reduce their privileges. Update sources are trusted by configuration (docs/decisions/2026-07-05-update-sources-model.md:112-117; design spec Security section :606-610). None of this appears in the user or admin documents (docs/installation.md, README.md), and V1-37 makes it a 1.0 release blocker. Points kept from the 2026-06-21 security review (git-ignored, so not in clones; §2.5): full trust is the normal model for Revit add-ins, but it must be stated; anyone who can write %APPDATA% can already run code as the user, so that is no escalation; log lines written while a command runs carry the Revit user name and the document title (RadKitCommandProxy.cs:68-73; AppLog.cs:53-55).

Scope: documentation only. The opt-in signed-module spike (old AC#2-3) is split into a Post-v1 task in m-6 (TASK-204). The review's §6 item 2 (a switch to omit or hash User/Document in logs) is a separate Post-v1 task (TASK-202).
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A trust section, in docs/installation.md or a new page linked from README.md and installation.md, says that RAD·kit Core and every module run at full trust inside Revit, that module isolation exists only so modules can be unloaded, and that users should install modules only from sources they trust.
- [x] #2 It says that update sources are trusted by configuration. A path or github-repo source can install any module that passes the GUID and compatibility checks. 1.0 checks no module signature or hash; both are planned for after 1.0.
- [x] #3 Admin guidance: whoever can write the per-year Modules folder, config.huml or a configured share can run code in Revit; publish modules from a share that only the publisher can write; turn update traffic off with an empty sources list (until V1-19 ships a policy setting).
- [x] #4 It says that 1.0 ships unsigned (decision-003): Bootstrap, Core and modules carry no publicly trusted signature, so Revit shows its unsigned add-in prompt, where the user chooses "Always Load"; public signing is planned after 1.0 (TASK-114).
- [x] #5 It says that log lines written while a command runs record the Revit user name (Application.Username) and the active document title (RadKitCommandProxy.cs:68-73; output template AppLog.cs:53-55), so logs and Copy Diagnostics output should be reviewed before sharing.
- [x] #6 The text agrees with installation.md and core-config.md, README.md links it, and SECURITY.md (V1-35) points to it once that file exists.
- [x] #7 It says that any configured source can supply a Core bundle that replaces Core at the next start, checked only for the presence of Core.dll and its RevitAPI major (CoreStagedUpdate.cs:107-118); that path-source shares must be writable by administrators only, and why; and that module authors should enable immutable releases on GitHub (04 E-05).
- [x] #8 It says that resource links, including file: links, run with the user's full rights (03 CQ-45; 01 L-15).
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (CLAUDE.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
Plan 2026-12-09 (Claude, owner-delegated overnight run). Documentation only, one Standard task:
1. Write docs/trust-model.md covering AC#1–5, #7 and #8. Every claim was checked against the current source on 2026-12-09:
   - RadKitCommandProxy.cs:68-73 pushes User/Document;
   - AppLog.cs:53-55 holds the template;
   - CoreStagedUpdate.RejectionReason checks Core.dll, the RevitAPI major and the Bootstrap floor;
   - the ResourceLinkCommand allowlist includes file;
   - CoreConfig.Sources defaults to [];
   - no hash or signature check exists in Updates/Loader/Bootstrap.
2. AC#6: link it from README.md and installation.md, and reconcile installation.md's "Unsigned builds" and "Enterprise" notes with it. SECURITY.md does not exist yet: TASK-196 (which depends on this task) gets an AC to point at the page.
3. Validation: the standard verification (docs only, but the DoD requires it), a betterleaks scan, and an inline self-review against the ACs. Then PR.
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Every claim was checked against the source on 2026-12-09. The line numbers cited in the ACs have drifted, so the page cites none.
- RadKitCommandProxy.cs:68-73 pushes User (Application.Username) and Document (the active title).
- AppLog.cs:53-55 holds the file template [user:{User}] [doc:{Document}].
- CoreStagedUpdate.RejectionReason checks only for Core.dll, the RevitAPI major and the Bootstrap floor (TASK-165 added the last, so the page names three checks where AC#7 names two).
- UpdateStaging.CheckStaged matches the manifest GUID; ModuleCompatibilityGate checks the year and min-core-version.
- The ResourceLinkCommand allowlist includes file, and ms-appinstaller is excluded.
- CoreConfig.Sources defaults to [], so there is no update traffic by default.
- No hash or signature check exists in Updates, Loader or the Bootstrap.

'Copy Diagnostics' does not exist yet, so the page says 'a log, or anything copied from it'. AC#6's SECURITY.md half is already TASK-196 AC#2 (that file does not exist yet). Verification: standard R25/R26/R27 709/709 each, 0 warnings, format 0; betterleaks clean. Learning capture: nothing to record (docs only).
<!-- SECTION:NOTES:END -->

## Comments

<!-- COMMENTS:BEGIN -->
created: 2026-12-07T09:12:42Z

---

P0b backlog rewrite (2026-12 audit): rescope to the trust note only (signature spike split off), m-6 -> RV1-I. Sources: docs/audit/2026-12/02-backlog-triage.md and 06-roadmap.md §4; changed by decision-003.

---
<!-- COMMENTS:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Adds docs/trust-model.md, the 1.0 trust note for users and admins (V1-37), and links it from the README, installation.md and core-config.md.

The page covers:
- full trust, with module isolation existing only for unloading;
- update sources trusted by configuration, what the module and Core checks are, and that 1.0 checks no signature or hash;
- the empty-sources default; admin guidance on who can write what, and on path shares writable only by the publisher;
- GitHub immutable releases for module authors;
- unsigned 1.0 releases and Always Load;
- resource links (file: included) running with the user's rights;
- the user name and document title in the logs.

Every claim was checked against the current source. installation.md's enterprise note now says how to turn updates off. Tests: standard verification on all three years (docs only).
<!-- SECTION:FINAL_SUMMARY:END -->
