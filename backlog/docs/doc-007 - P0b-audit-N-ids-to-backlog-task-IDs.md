---
id: doc-007
title: 'P0b: audit N-ids to backlog task IDs'
type: other
created_date: '2026-12-07T09:12:28Z'
updated_date: '2026-12-07T09:12:29Z'
---
# P0b: audit N-ids to backlog task IDs

The 2026-12 audit (`docs/audit/2026-12/06-roadmap.md` §3) named its proposed tasks N-01…N-62. P0b batch 4
created them on 2026-12-07; the text of the new tasks still cites each other by N-id, so this table resolves
them. N-62 already existed as TASK-143. N-63 is N-58's 2027 build axis, split out at the owner's P0b answers.

`backlog search "N-24"` also finds a task: each new task's description names its N-id on its *Source* line.

| N-id | Task | Milestone | Title |
|---|---|---|---|
| N-01 | TASK-156 | m-4 | Revit-free update plan shared by the startup notice and Update Modules; the throttle is stamped only after a successful check |
| N-02 | TASK-157 | m-4 | Off-thread, bounded source check with one warning per failing source |
| N-03 | TASK-158 | m-4 | Bug: off-UI-thread log and Output writes must not block on `Dispatcher.Invoke` |
| N-04 | TASK-159 | m-4 | Bug: Update all covers Error and Disabled modules, sequences updates that need the staged Core, and tracks a staged Core |
| N-05 | TASK-160 | m-4 | Updates window: update all or one, a Core row and a results summary |
| N-06 | TASK-161 | m-4 | Loader ribbon seam, so the module lifecycle runs headless |
| N-07 | TASK-162 | m-4 | Bug: restart-path module rollback, with one apply transaction and the backup kept until Active |
| N-08 | TASK-163 | m-4 | Bug: in-session update rolls back on an `OnRevitStartup` throw or a swap I/O failure, and reports honest outcomes |
| N-09 | TASK-164 | m-4 | Bug: Core self-update never downgrades, restores after a failed start, surfaces its outcomes and has a stated per-year stance |
| N-10 | TASK-165 | m-4 | Freeze the Bootstrap-to-Core contract |
| N-11 | TASK-166 | m-4 | Bug: module payload version cross-check |
| N-12 | TASK-167 | m-4 | Bug: harden the GitHub source (one request per check, cached fallback, paging, no false 304 claim) |
| N-13 | TASK-168 | m-4 | Module Management: ‘Install from file…’ with identity checks (first install) |
| N-14 | TASK-170 | m-4 | Release notes, versions and source on every row of the Updates window |
| N-15 | TASK-171 | m-4 | Remove a module, including one in Error or Disabled |
| N-16 | TASK-172 | m-4 | Cross-process lock for same-year instances (staging, reconcile, apply, shadow clean-up) |
| N-17 | TASK-173 | m-4 | Bug: no cross-source shadowing when two sources offer the same id |
| N-18 | TASK-174 | m-4 | List and install modules that configured sources offer but are not installed |
| N-19 | TASK-175 | m-4 | Machine-level config overlay and update policy |
| N-20 | TASK-176 | m-4 | The official release repository as the default Core source |
| N-21 | TASK-177 | m-4 | Harden `sources::`: fully qualified locations, per-instance routing, a current example |
| N-22 | TASK-178 | m-4 | Crash-on-load marker |
| N-23 | TASK-179 | m-4 | Detect duplicate module identity at scan |
| N-24 | TASK-145 | m-18 | Start-up fault isolation: one bad ribbon declaration or path never aborts later modules or Core steps |
| N-25 | TASK-181 | m-13 | Module load context: delegate `System.*` and `Microsoft.*` only when the Default ALC can serve them |
| N-26 | TASK-146 | m-18 | Release-candidate checklist template and RC record on 2025, 2026 and 2027 |
| N-27 | TASK-147 | m-18 | State and test the minimum point release per year; validate the RevitAPI reference of every shipped DLL |
| N-28 | TASK-148 | m-18 | Public release hosting: the repository is public, and the release, its assets and the package URLs resolve anonymously |
| N-29 | TASK-149 | m-18 | Bug bar: a saved query and a tier on every open bug |
| N-30 | TASK-194 | m-22 | Ship LICENSE and THIRD-PARTY-NOTICES in the bundle |
| N-31 | TASK-151 | m-18 | Reserve the `RadKit.*` NuGet ID prefix |
| N-32 | TASK-152 | m-18 | CI integrity guards |
| N-33 | TASK-153 | m-18 | Huml.Net: adopt the stable release before the freeze gate, or record a waiver |
| N-34 | TASK-150 | m-18 | Pre-freeze contract decisions: apply decision-015 and decision-016, and decide IRadKitCommandInitializer visibility |
| N-35 | TASK-185 | m-13 | SDK author ergonomics before the freeze |
| N-36 | TASK-186 | m-13 | SDK contract semantics before the freeze |
| N-37 | TASK-182 | m-13 | `RadKitPackModule`: one command produces per-year module zips |
| N-38 | TASK-169 | m-4 | Freeze and document asset naming; warn visibly on misnamed assets |
| N-39 | TASK-183 | m-13 | Module AGENTS.md shipped in the template, with a scripted command check |
| N-40 | TASK-184 | m-13 | An in-Revit test harness that module repositories can reuse |
| N-41 | TASK-187 | m-13 | Repository AGENTS.md, imported by CLAUDE.md |
| N-42 | TASK-188 | m-13 | RADKIT004: warn when `min-core-version` is below the referenced SDK major.minor |
| N-43 | TASK-189 | m-13 | Load-time soft-fail for a non-SemVer `version` |
| N-44 | TASK-201 | m-21 | IconHelper as a .NET tool |
| N-45 | TASK-190 | m-13 | Make the sample modules fit to teach |
| N-46 | TASK-191 | m-13 | Dev-loop seams and watcher fixes |
| N-47 | TASK-192 | m-13 | Correct ribbon hot reload: a panel-level diff and a materialised baseline |
| N-48 | TASK-195 | m-22 | User and admin documents for 1.0 |
| N-49 | TASK-196 | m-22 | CHANGELOG.md and SECURITY.md |
| N-50 | TASK-197 | m-22 | Docs and comments drift sweep |
| N-51 | TASK-198 | m-3 | Headless seams for logging and the Log pane |
| N-52 | TASK-200 | m-20 | UI robustness and contrast |
| N-53 | TASK-193 | m-13 | SelectFromList at scale |
| N-54 | TASK-199 | m-19 | Bug (if confirmed): pulldown face icons do not switch theme |
| N-55 | TASK-180 | m-4 | One `RadKitPaths` for every year-scoped path |
| N-56 | TASK-203 | m-5 | Unified settings dialog for `config.huml` |
| N-57 | TASK-204 | m-6 | Spike: opt-in signed-module verification |
| N-58 | TASK-154 | m-18 | Revit 2027 support in 1.0: isolation, the delegation check, the 2027 in-Revit tier and smokes |
| N-59 | TASK-202 | m-21 | Log privacy switch |
| N-60 | TASK-205 | m-6 | `type: url` source over a static HTTPS index |
| N-61 | TASK-206 | m-6 | Verify the staged Core's publisher; restrict Core bundles |
| N-62 | TASK-143 | m-18 | CI: secret and personal-data scan on every PR (betterleaks), plus a one-off history scan before going public |
| N-63 | TASK-155 | m-18 | Revit 2027 build axis: R27 configurations, CI and the bundle component |
