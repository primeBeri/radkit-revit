---
id: TASK-348
title: 'Documentation site on GitHub Pages: help and developer sections'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-15T12:06:58Z'
updated_date: '2026-12-16T01:24:17Z'
labels:
  - docs
  - must-v1
milestone: m-23
dependencies: []
priority: medium
type: docs
ordinal: 41500
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Owner decision (2026-12-15): v1 gets a GitHub Pages documentation site. The Core ribbon's Links menu points at it: RAD·kit Help Documentation (users and administrators) and RAD·kit Developer Documentation (module authors). The repository has no Pages site today. The documents already live in docs/ (installation, distribution, module authoring, the conventions) and carry the brand assets from PR #31.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A workflow publishes the site from master to GitHub Pages; a PR builds it without publishing and fails on a broken internal link
- [x] #2 The site has a Help section (installation, distribution, administration, troubleshooting) and a Developer section (module authoring and the conventions it links), each at a stable URL the ribbon can name
- [x] #3 It carries the RAD·kit lockup and favicon from docs/assets, in light and dark
- [x] #4 The repository's homepage field and README link the site
- [x] #5 Only documents meant for readers are published: not .claude/, backlog/, the audit or internal plans
<!-- AC:END -->

## Definition of Done
<!-- DOD:BEGIN -->
- [x] #1 Standard verification passes for every supported Revit year (AGENTS.md, Build & Test Commands); extra tiers run where the change needs them; manual Revit smoke steps listed for the user and in the next smoke window's checklist (decision-018)
- [x] #2 Documentation updated where relevant (docs/conventions, design spec, decision records)
- [x] #3 Self-reviewed: no regressions; load wall, ALC unloadability and SDK compatibility considered
- [x] #4 Learning capture: admission test applied (CLAUDE.md, Recording Learnings); deferred scope logged in a milestone
- [x] #5 Final summary written (PR-ready)
<!-- DOD:END -->

## Implementation Plan

<!-- SECTION:PLAN:BEGIN -->
# TASK-348: a documentation site on GitHub Pages (plan)

> **Execution:** this plan is implemented via `Radberi-PlanExecute`. It is self-approved under the owner's standing delegation.
> Worktree: `RadKit-s348`. Branch: `feat/task-348-docs-site`, from origin/master.

## Decisions (minor calls, recorded on the task)

- **Generator: Zensical, pinned and hash-locked.** It reads `mkdocs.yml`.
  - Material for MkDocs prints that it reaches end of life on 2027-05-05. Zensical is its maintained successor from the same team.
  - Zensical builds the same `mkdocs.yml`, so going back to Material is a one-line change in the workflow.
  - Trial build: the docs need no changes beyond the links below.
  - Zensical has no `hooks`, so links are fixed in the documents themselves (next point), not rewritten at build time.
- **Links that leave the published set become absolute GitHub URLs** (`https://github.com/primeBeri/radkit-revit/blob/master/…`).
  - These are `.claude/rules/*`, `src/**`, SECURITY.md, the decision record and the design spec.
  - Such a URL works on GitHub and on the site alike.
  - The strict build then fails on any relative link that breaks, which is AC#1.
- **Anchors follow GitHub's slugs.** Set `toc` slugify to `pymdownx.slugs.slugify` with `case: lower`. Checked in the trial: `#enterprise--all-user-deployment-guidance-only` resolves on both.
  - One heading has HTML-like code that the two generators slug differently. It is reworded: module-csproj.md's `What <RadKitModule>true</RadKitModule> gives you`. Its single link is updated.
- **Files stay where they are.** A `nav` puts them into the sections, with landing pages `help.md` and `developer.md`.
  - The stable URLs for TASK-349's Links menu are `https://primeberi.github.io/radkit-revit/help/` and `…/developer/`.
  - **Help:** installation, distribution, trust model, core config (administration), and Troubleshooting (installation.md's section, linked from the landing page).
  - **Developer:** module authoring, then every convention it links, including testing and integration testing, versioning and compatibility.
- **Published:** `index.md`, `help.md`, `developer.md`, installation, distribution, trust-model, `conventions/*`, and the four assets the site uses.
- **Excluded** via `exclude_docs`: audit, planning, superpowers, decisions, release, roadmap.md, the assets README and the social preview files.
  - `.claude/` and `backlog/` lie outside `docs_dir`, so they are never published.
- **Brand:**
  - Logo: the horizontal lockup, with the light ink version on a white header and the `-dark` version on the slate (#16191D) header. This is switched in a small stylesheet, since Material/Zensical takes one logo.
  - Favicon: `radkit-icon.svg`.
  - Palette: follows the system, with a toggle.
  - Link and accent colours: amber `#7A5800` in light and Signal Yellow `#FFC933` in dark, as the assets README rules.
- **The workflow `docs.yml`**, separate from ci.yml:
  - runs on `ubuntu-latest`, a hosted runner on this public repository;
  - runs on every PR and every push to master;
  - on PRs it builds with `--strict` and publishes nothing; on master it builds, uploads the Pages artefact and deploys;
  - every action is SHA-pinned with its tag in a comment, as ci.yml does;
  - `pip install --require-hashes -r tools/docs/requirements.txt`, the lock made by `uv pip compile --universal --generate-hashes`;
  - permissions: `contents: read`, plus `pages: write` and `id-token: write` on the deploy job only.
- **Repository settings.** Pages "Source: GitHub Actions" is enabled with `gh api` before the merge, so the first master deploy works. The homepage field is set after the site answers.
  - Both carry out the owner's decision of 2026-12-15 ("Build a Pages site for v1") on content that is already public.
  - Both are reversible in one call. Both are reported in the morning report.

## Tasks

**Task 1:** the site: config, landing pages, theme and links
**Complexity:** Standard
**Skills:** None
**Description:**
- **New files:**
  - `mkdocs.yml` (repo root): site_name RAD·kit, site_url, repo_url, edit_uri, nav, theme (logo, favicon, palette toggle), exclude_docs, `validation` (invalid_links and invalid_link_anchors on), `strict: true`, markdown_extensions (toc slugify, admonition, tables, attr_list, pymdownx.superfences).
  - `docs/index.md`: home; what RAD·kit is, then the two sections.
  - `docs/help.md` and `docs/developer.md`: section landing pages.
  - `docs/stylesheets/radkit.css`: the logo swap and brand colours.
  - `tools/docs/requirements.in` and `tools/docs/requirements.txt` (the hash lock).
  - `tools/docs/Build-Docs.ps1`: a local build or serve wrapper using a venv under `artifacts/docs-venv` (gitignored).
- **Edits:**
  - the outward links in command-authoring, core-config, testing and module-naming;
  - installation → SECURITY.md;
  - the module-csproj heading and its link.
- **Rules:** none of the path-scoped rules govern `docs/**`. `build.md` loads for `tools/*.ps1`.
**Acceptance Criteria:**
- `tools/docs/Build-Docs.ps1` builds strict with 0 warnings.
- `out/` has none of audit, planning, superpowers, decisions, release, roadmap or the assets README (AC#5, checked by script).
- `/help/` and `/developer/` exist; each landing page links every page of its section; Troubleshooting is reachable from Help.
- Lockup light and dark and the favicon are present; screenshots of both schemes are looked at (AC#3).
- Every edited link still resolves on GitHub: the absolute URLs return 200 (checked with `gh api` or curl HEAD on 3 of them).

**Task 2:** the workflow `.github/workflows/docs.yml`
**Complexity:** Standard
**Skills:** None
**Description:**
- Jobs `build` (PR and push) and `deploy` (push to master only; needs build; environment `github-pages`).
- SHA-pin the actions: checkout v7.0.1 (ci.yml's SHA), setup-python, configure-pages, upload-pages-artifact, deploy-pages. Resolve each tag to its commit with `gh api`.
- Concurrency group `pages`, with `cancel-in-progress: false` on deploy.
- Rules: `build.md` (`.github/**`).
**Acceptance Criteria:**
- The PR's `docs` build job is green.
- A deliberate broken link fails it: proven locally with the strict build, not pushed.
- The deploy job is skipped on the PR.

**Task 3:** README, CONTRIBUTING and the handover to TASK-349
**Complexity:** Trivial
**Skills:** None
**Description:**
- README: a "Documentation" link to the site near the top, and in the docs list.
- CONTRIBUTING: preview with `pwsh tools/docs/Build-Docs.ps1 -Serve`.
- TASK-349: append a note with the two URLs.
- AC#4's homepage field is set after the merge.

**Task 4:** Validation
- Local strict build and the exclusion script.
- No .NET change, so no test tiers: the standard verification on CI covers the rest (7 checks plus docs).
- Enable Pages before merging. After the merge:
  - the deploy run is green;
  - `/`, `/help/` and `/developer/` return 200;
  - set the homepage field.

**Task 5:** End-of-plan review: inline self-review (three Standard/Trivial implementation tasks) against `build.md`, and the workflow against least privilege.

**Task 6:** Learning capture (may be empty).
<!-- SECTION:PLAN:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Minor calls (owner's standing delegation):
- Generator: Zensical 0.1.6 reading mkdocs.yml, hash-locked (tools/docs/requirements.txt, uv pip compile --universal --generate-hashes). Material for MkDocs prints that it reaches end of life on 2027-05-05, and Zensical is its successor from the same team. The same mkdocs.yml builds with Material, so going back is a one-line workflow change.
- Zensical has no hooks, so links leaving the published set are absolute GitHub URLs in the documents: 14 links, to .claude/rules, src, SECURITY.md, a decision and the design spec. They work on GitHub and the site alike. Anchors use GitHub's slugs (toc slugify pymdownx.slugs, case lower). module-csproj's heading 'What <RadKitModule>true</RadKitModule> gives you' slugged differently on each, so it now reads 'What RadKitModule set to true gives you'; its one link was updated.
- Files stay where they are; mkdocs.yml's nav groups them. Help and Developer are section index pages (docs/help/index.md, docs/developer/index.md), at the stable URLs /help/ and /developer/ (noted on TASK-349). Help: installation, distribution, configuration (core-config), trust model, and Troubleshooting (installation's section, 'When something is not offered', 'Recover by reinstalling'). Developer: module authoring and every convention it links.
- Excluded: audit, decisions, planning, release, superpowers, roadmap.md, the assets README, the social preview and the byline lockups. .claude/ and backlog/ lie outside docs/.
- Brand: the horizontal lockup on Home (#only-light / #only-dark); the ink mark in the header, swapped for the dark mark in the slate scheme by a stylesheet background. Favicon radkit-icon.svg. Links amber #7A5800 in light (about 6:1 on white) and Signal Yellow in dark.
- docs.yml: a separate workflow on ubuntu-latest (hosted; the repository is public). The build job runs on every PR and push; the deploy job only on master, and only it holds pages: write and id-token: write. Actions are SHA-pinned.
- Repository settings, done 2026-12-16 under the owner's 2026-12-15 decision: Pages enabled with source GitHub Actions (the github-pages environment admits master only), and the homepage field set to https://primeberi.github.io/radkit-revit/. Both reversible in one call.

Verification:
- Strict local build: 0 issues.
- A deliberate broken page link and a broken anchor each failed the build (exit 1, '2 issues found'); both were reverted.
- The site output holds none of the excluded folders.
- Screenshots of Home, Help and Developer in both schemes, looked at. The first pass showed the dark mark invisible on the light header; fixed by the swap.
- Headless 2000/2000; no .NET change.
- Review: inline self-review against build.md and least privilege.
- Learning capture: nothing beyond CONTRIBUTING's 'Documentation site' paragraph. The strict build enforces the link rule on every PR.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
RAD·kit gets a documentation site on GitHub Pages: <https://primeberi.github.io/radkit-revit/>.

- **Help** (`/help/`): installation, distribution, configuration, the trust model, and troubleshooting. **Developer** (`/developer/`): module authoring and every convention it links. These are the stable URLs for the Core ribbon's Links menu (TASK-349).
- Built from `docs/` by `mkdocs.yml` with Zensical, the successor to Material for MkDocs, which reaches end of life in May 2027. The generator installs from a hash lock.
- Only reader documents are published. The audit, decisions, plans, the release checklist and the roadmap are excluded, and `.claude/` and `backlog/` lie outside `docs/`.
- **Every PR builds it strictly** (`.github/workflows/docs.yml`): a link to a missing page or anchor fails the check. A push to master deploys it. Links that leave the published pages are now absolute GitHub URLs, and anchors use GitHub's slugs, so every link works both on GitHub and on the site.
- The RAD·kit lockup on Home and the mark in the header follow light and dark; the favicon is the RAD·kit tile.
- The README and CONTRIBUTING link the site, and CONTRIBUTING says how to preview it (`pwsh tools/docs/Build-Docs.ps1 -Serve`).
- **Repository settings changed:** Pages is enabled with GitHub Actions as its source, and the homepage field points at the site.
<!-- SECTION:FINAL_SUMMARY:END -->
