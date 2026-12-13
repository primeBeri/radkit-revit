---
id: doc-008
title: RC record
type: other
created_date: '2026-12-09T02:39:51Z'
updated_date: '2026-12-10T14:23:41Z'
---
# RC record

Results of [`docs/release/rc-checklist.md`](../../../docs/release/rc-checklist.md) (TASK-146, decision-018, decision-020).
One section per smoke window and one per release candidate; a row per step or leg, a column per year. Cells:
`PASS`, `FAIL` or `not run (reason)`, then who ran it and the date. A failing leg becomes a draft ("Found while:
smoke window N" or "rc.N"). The detail behind each cell is on the named task.

## Smoke window 1 (P1)

Builds: Revit 2025.5 (25.5.10.17), 2026.5 (26.5.0.55), 2027.3 (27.3.0.28).

| Step | Leg | 2025 | 2026 | 2027 |
|---|---|---|---|---|
| RC-02 | In-Revit tier (TASK-154 AC#3, TASK-155, TASK-165) | PASS 18/18, Claude 2026-12-08 | PASS 18/18, Claude 2026-12-08 | PASS 18/18, Claude 2026-12-08 |
| RC-02 | In-Revit tier, TASK-110 AC#7 (`run-integration-tests.ps1 -Configuration "Debug R2x"`, TRX in `artifacts\integration`) | PASS 23 passed, 0 failed, 0 not executed; Claude 2026-12-09 | PASS 23 / 0 / 0; Claude 2026-12-09 | PASS 23 / 0 / 0; Claude 2026-12-09 |
| RC-03 | TASK-162 legs 1-6, start-up rollback | PASS owner 2026-12-08; PASS scripted, Claude 2026-12-09 | PASS owner 2026-12-08; PASS scripted, Claude 2026-12-09 | PASS Claude 2026-12-08; PASS scripted, Claude 2026-12-09 |
| RC-10 | Bundle install loads Bootstrap and Core from `Contents\{year}` (TASK-155), on the dev machine | PASS Claude 2026-12-08 | PASS Claude 2026-12-08 | PASS Claude 2026-12-08 |
| RC-10 | TASK-110 AC#2/3: the Release R25 bundle on 2025.5 (dev machine, dev add-in moved aside): Core from `Contents\2025`, 19 steps, the ribbon, About dispatches; Modules, ShadowCopy (under Revit's per-session TEMP, TASK-233) and the disabled list are all 2025-scoped | PASS Claude 2026-12-09 | n/a | n/a |
| RC-13 | TASK-110 AC#4: 2025.5 and 2026.5 side by side from a freshly written default config; each scans its own `{year}\Modules`; Beta disabled in 2025 stays Active in 2026 | PASS Claude 2026-12-09 | PASS Claude 2026-12-09 | n/a |
| RC-21 | TASK-145 AC#5: 21st tab and blank panel | PASS owner 2026-12-08 | PASS Claude 2026-12-07 | PASS Claude 2026-12-08 |
| RC-21 | TASK-145 optional: unreachable `modules-directory` | PASS owner 2026-12-08 (16-step build: 4 skipped) | not run (optional) | not run (optional) |
| RC-21 | TASK-150: deferred `RevitHost.WhenReady`; a second claim on a panel skipped with one Warning | PASS Claude 2026-12-09 | PASS Claude 2026-12-09 | PASS Claude 2026-12-09 |
| RC-22 | TASK-181/126: private dependency Active from the shadow copy | PASS Claude 2026-12-08 | PASS Claude 2026-12-08 | PASS (in-Revit tier) Claude 2026-12-08 |
| RC-22 | TASK-220: newer platform copy loads privately, one Warning, reload collects | PASS Claude 2026-12-08 | PASS Claude 2026-12-08 | PASS (in-Revit tier) Claude 2026-12-08 |
| RC-30 | TASK-156 AC#5: start-up notice and throttle | PASS Claude 2026-12-08 | PASS Claude 2026-12-08 | PASS Claude 2026-12-08 |
| RC-35 | TASK-165: Bootstrap hand-off from Addins, from the bundle, applying a staged Core | PASS Claude 2026-12-08 | PASS Claude 2026-12-08 | PASS Claude 2026-12-08 |
| RC-42 | TASK-158 AC#5: GitHub 304, no hang (developer mode) | PASS owner 2026-12-08 | PASS owner 2026-12-08 | PASS Claude 2026-12-08 (the visual Output/Log tab-switch part not run) |
| RC-50, RC-13 | TASK-161: reload diff, disable and enable, developer-mode reload, in-session Update Modules | PASS owner 2026-12-07 | PASS owner 2026-12-07 | PASS Claude 2026-12-08 |
| RC-50 | TASK-110 AC#8: two developer-mode rebuild-and-reload rounds, no "did not unload within timeout" (fresh session, no rvt-mcp script) | PASS Claude 2026-12-09 | n/a | n/a |

Window 1 is complete. A clean-machine bundle install (RC-10 on the owner's VM snapshot) is an RC step, not a window-1 leg.
Found in window 1: TASK-233 (shadow copies never cleaned, because Revit gives each session its own TEMP).

## Smoke window 2a (P2)

Builds: Revit 2025.5 (25.5.10.17), 2026.5 (26.5.0.55), 2027.3 (27.3.0.28).

| Step | Leg | 2025 | 2026 | 2027 |
|---|---|---|---|---|
| RC-42.1 | TASK-123 AC#1/2: public test repository `primeBeri/radkit-update-test`, release `test-1` (alpha-module 1.0.1 per year, `RADkit.bundle-1.0.0-test.1.zip`), uploaded with `gh`, not the template's `release.yml` (TASK-261 AC#4 waits for the SDK on NuGet). Start-up check lists both rows in Output; Update Modules updates alpha-module in session and stages the Core; the next start's Bootstrap installs Core 1.0.0-test.1 and the check says up to date | PASS Claude 2026-12-10 | PASS Claude 2026-12-10 | PASS Claude 2026-12-10 |
| RC-42.2 | TASK-123 AC#3: one releases request per check (`X-RateLimit-Remaining` from `/rate_limit` before and after: 50→49, 49→48, 48→47 on 2025); the repeat within the hour is a 304 (the cache file is not rewritten), and an unauthenticated 304 still costs one | PASS Claude 2026-12-10 | PASS Claude 2026-12-10 | PASS Claude 2026-12-10 |
| RC-42.3 | TASK-123 AC#4: limit used up (remaining 0): the check lists both updates from the cache, one `[WRN]` naming the source, the 403 and the reset time; never "up to date" | not run (one year is enough: Revit-free path) | PASS Claude 2026-12-10 | not run (as 2025) |
| RC-42.4 | TASK-123 AC#5: alpha-module 1.0.2 and the Core bundle on page 2, behind 100 newer releases (102 in all): both offered, in two requests | not run (as RC-42.3) | PASS Claude 2026-12-10 | not run (as RC-42.3) |
| RC-42.5 | TASK-123 AC#6: `HTTPS_PROXY` at a local logging CONNECT proxy: the releases request tunnels through it and the check succeeds. The Windows system-proxy leg is the owner's (MANUAL-CHECKS) | not run (as RC-42.3) | PASS (environment proxy) Claude 2026-12-10 | not run (as RC-42.3) |
| RC-42.6 | TASK-123 AC#7: downloads through `browser_download_url` (302 to `release-assets.githubusercontent.com`) succeed for the module zip and the Core bundle | PASS Claude 2026-12-10 | PASS Claude 2026-12-10 | PASS Claude 2026-12-10 |
| RC-82.8 | TASK-274 AC#4: 30 writes outside a command from two channels in turn after a command; Output→Log→Output twice; another command, another outside write. Model: the command kept, 5 outside blocks, `LastCommandBlock` the command; pane (UIA): Last command shows the command and no outside line; the later command shown after the tab switches | PASS Claude 2026-12-10 | PASS Claude 2026-12-10 | PASS Claude 2026-12-10 |
| RC-82.9 | TASK-117 AC#1-2: the branch's Core built as 1.0.0-test.2 staged over the dev deploy, with a listed `RadKit.Obsolete117.dll` and an unlisted `Unlisted117.dll`: `bootstrap.log` names the removal, the listed file gone and off the list, the unlisted one kept, the new Core started and confirmed; the dev deploy rebuilt afterwards took the bundle's list back (15 names, no unexpected removal). Run on the final Bootstrap (b2956fb) after Pass 1's fixes | PASS Claude 2026-12-10 | PASS Claude 2026-12-10 | PASS Claude 2026-12-10 |
| RC-82.5a | TASK-175 AC#2-3: a machine `config.huml` written unelevated (owned by the user) with `updates: "allow"` and a planted path source: the log warns it `belongs to {user}, so it is not used and updates are off` (rerun on the final ea137d8, which also checks who may write it); no `Update check` line. 2026 in process: policy Off, only the user's source; Update Modules (UIA) says `Updates are turned off on this computer…`; with the policy set to Notify in memory it lists alpha-module 1.0.0 → 1.2.0 from the user's source in a dialog with no install, and nothing is staged. Part (b), a deployed admin-owned file, is the owner's (elevation) | PASS Claude 2026-12-10 | PASS Claude 2026-12-10 | PASS Claude 2026-12-10 |

Found in window 2a: DRAFT-002 (packed module zips and the Core bundle embed the build machine's absolute paths).

## Smoke window 2b (P2: template and author onramp)

(not run)

## Smoke window 2c (P3)

(not run)

## Release candidates

Copy this block for each `1.0.0-rc.N`, with every step of the checklist as a row.

```
### 1.0.0-rc.N (commit …, date …)
Builds: 2025 …, 2026 …, 2027 …; floor run this candidate: … (decision-020 rotation)
Bundle SHA-256: …

| Step | 2025 | 2026 | 2027 | Notes |
|---|---|---|---|---|
| RC-01 | | | | |
| … | | | | |

Verdict: pass only when every step passes on every year, or a downgrade is recorded in docs/decisions/.
```
