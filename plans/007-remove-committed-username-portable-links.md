# Plan 007: Remove the committed developer username and make file resource-links portable

> **Executor instructions**: Follow this plan step by step. Run every
> verification command and confirm the expected result before moving to the
> next step. If anything in the "STOP conditions" section occurs, stop and
> report — do not improvise. When done, update the status row for this plan
> in `plans/README.md`.
>
> **Drift check (run first)**: `git diff --stat 1fac21d..HEAD -- src/modules/AlphaModule/module.huml src/RadKit.Revit.Core/Commands/ResourceLinkCommand.cs`
> If either changed since this plan was written, compare the "Current state"
> excerpts against the live code before proceeding; on a mismatch, treat it as a
> STOP condition.

## Status

- **Priority**: P3
- **Effort**: S
- **Risk**: LOW
- **Depends on**: plans/001 (green test gate)
- **Category**: security (info disclosure) / dx
- **Planned at**: commit `1fac21d`, 2026-06-19

## Why this matters

The Alpha sample module's committed manifest hard-codes an absolute path containing
the developer's Windows username:

- `src/modules/AlphaModule/module.huml:47` — `url: "file:C:\\Users\\<user>\\AppData\\Roaming\\RadKit\\Revit\\Logs\\"`
- `src/modules/AlphaModule/module.huml:54` — `url: "file:C:\\Users\\<user>\\AppData\\Roaming\\RadKit\\Revit\\2026\\Modules\\"`

For a framework whose modules are intended to be shared/open-source, committing a
real user home path is a small information-disclosure leak (it identifies the
author and exposes their directory layout) and makes the sample non-portable: the
"Logs" and "Modules" resource-link buttons open a path that exists only on the
original author's machine.

The clean fix is to make file resource-links honour environment variables and
switch the sample to `%APPDATA%`. `ResourceLinkCommand` currently passes the URL
straight to `Process.Start` with no expansion, so a `%APPDATA%`-style URL would not
resolve today — this plan adds a one-line expansion (before the existing scheme
allowlist check) and then makes the manifest portable. The expansion is a genuine
small feature: any module author can now write portable `file:` links.

## Current state

- `src/RadKit.Revit.Core/Commands/ResourceLinkCommand.cs:58-98` — `Execute`:
  ```csharp
  var key = this.GetType().FullName!;
  if (!CommandRegistry.TryGetUrl(key, out var url)) { /* fail */ }

  // Security: validate URI scheme against allowlist.
  if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) { /* fail: invalid URI */ }
  if (!_allowedSchemes.Contains(uri.Scheme)) { /* fail: disallowed scheme */ }

  try
  {
      Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
      return Result.Succeeded;
  }
  catch (Exception ex) { /* fail */ }
  ```
  The scheme allowlist (`_allowedSchemes`, `:34-55`) includes `file`, `http`,
  `https`, `mailto`, etc. `ms-appinstaller` is intentionally excluded.
- `src/modules/AlphaModule/module.huml:42-55` — the two `resource-link` buttons
  with the absolute `C:\Users\<user>\...` `file:` URLs. The other links in Alpha
  (`https://github.com/primeBeri/radkit-revit`) and **all** of BetaModule's links
  are already portable — only these two lines contain the username.
- The username does **not** appear in any other committed source file. (It appears
  in `.archive/**` planning docs, but `.archive/` is git-ignored — see
  `.gitignore` — so those are not committed and are out of scope.)
- HUML authoring rules: `.claude/rules/huml.md` — 2-space indent, double-quoted
  strings only, kebab-case keys, `\\` for backslashes in double-quoted strings.

**Conventions to match:**
- `ConfigLoader` already uses `Environment.ExpandEnvironmentVariables` for config
  path fields (`ConfigLoader.cs:38-42`) — reuse the same BCL call in
  `ResourceLinkCommand`, so env-var handling is consistent across the codebase.
- Keep `ResourceLinkCommand`'s security ordering intact: expand first, then
  validate scheme, then launch. Expansion must not bypass the allowlist.

## Commands you will need

| Purpose    | Command                                                                 | Expected               |
|------------|-------------------------------------------------------------------------|------------------------|
| Build Core | `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj`           | 0 warnings             |
| Tests      | `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj`  | `Passed! - Failed: 0`  |

## Scope

**In scope** (the only files you should modify):
- `src/RadKit.Revit.Core/Commands/ResourceLinkCommand.cs` (add env-var expansion)
- `src/modules/AlphaModule/module.huml` (replace the two username URLs)
- `plans/README.md` (status row)

**Out of scope** (do NOT touch):
- The scheme allowlist contents (`_allowedSchemes`) — do not add/remove schemes.
- The `.archive/` directory — git-ignored, not committed; leave it.
- BetaModule's manifest — already portable.
- Broader URL hardening (embedded-credential / homograph checks) — a separate,
  low-priority consideration; not in this plan.
- `git` history rewriting to purge the username from past commits — out of scope
  (the value is a local username, not a credential; a forward fix is sufficient).

## Steps

### Step 1: Expand environment variables before validating the resource-link URL

In `ResourceLinkCommand.Execute`, immediately after the URL is retrieved from the
registry and before `Uri.TryCreate`, expand environment variables:

```csharp
if (!CommandRegistry.TryGetUrl(key, out var url))
{
    message = $"[RadKit] No URL registered for resource-link key '{key}'.";
    Log.Error("ResourceLink dispatch failed — no registry entry for key {ProxyKey}", key);
    return Result.Failed;
}

// Expand %ENV% placeholders so manifests can use portable paths (e.g. %APPDATA%).
// Done BEFORE scheme validation so the allowlist still gates the final URL.
url = Environment.ExpandEnvironmentVariables(url);

// Security: validate URI scheme against allowlist. (unchanged below)
if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) { ... }
```

`ExpandEnvironmentVariables` leaves non-`%…%` URLs (http/https/mailto) untouched, so
existing links are unaffected.

**Verify**: `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj` → 0 warnings.

### Step 2: Make the Alpha manifest links portable

In `src/modules/AlphaModule/module.huml`, replace the two username paths with
`%APPDATA%` (which expands to `C:\Users\<user>\AppData\Roaming`). Line 47:

```huml
            url: "file:%APPDATA%\\RadKit\\Revit\\Logs\\"
```

Line 54:

```huml
            url: "file:%APPDATA%\\RadKit\\Revit\\2026\\Modules\\"
```

Keep the surrounding HUML structure, indentation (2 spaces), and the `\\` escaping
exactly as the rest of the file. (If plan 006 has already centralised the Revit
year you may leave `2026` literal here — this is sample module content, not a build
path; do not introduce build properties into a HUML file.)

**Verify**:
- `grep -rn "Users" src/modules/AlphaModule/module.huml` → no matches.
- `grep -rn "<user>" src/modules/` → no matches.

### Step 3: Build and confirm nothing else references the username

**Verify**:
- `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj` → 0 warnings.
- `dotnet test src/RadKit.Revit.SDK.Tests/RadKit.Revit.SDK.Tests.csproj` → green.
- `git grep -n "Users\\\\<user>"` (tracked files only) → no matches outside
  `.archive/` (which is git-ignored and should not appear in `git grep`).

## Test plan

- No automated test covers `ResourceLinkCommand` (it calls `Process.Start`; not
  unit-testable without a process-launch seam, which is out of scope to add).
- **Manual smoke test in Revit 2026** (note result in the PR):
  1. Build & deploy; ensure the AlphaModule deploys (its build copies `module.huml`).
  2. In Revit, open the Alpha panel and click the "Logs" and "Modules"
     resource-link buttons.
  3. Confirm each opens the corresponding folder under the current user's
     `%APPDATA%\RadKit\Revit\...` (i.e. the `%APPDATA%` expansion worked and the
     `file:` scheme still passed the allowlist).
- Regression: `dotnet test …` green (confirms Core still builds/loads).

## Done criteria

- [ ] `ResourceLinkCommand.Execute` calls `Environment.ExpandEnvironmentVariables`
      before `Uri.TryCreate` (and after retrieving the URL)
- [ ] `git grep -n "Users\\<user>"` returns nothing in tracked, non-ignored files
- [ ] `grep -rn "<user>" src/modules/` returns nothing
- [ ] The two Alpha links use `%APPDATA%`
- [ ] `dotnet build src/RadKit.Revit.Core/RadKit.Revit.Core.csproj` → 0 warnings
- [ ] `dotnet test …` exits 0
- [ ] Manual smoke test confirms both links open the right folder (noted in PR)
- [ ] No files outside the in-scope list modified (`git status`)
- [ ] `plans/README.md` status row updated

## STOP conditions

Stop and report if:

- `ResourceLinkCommand.Execute` no longer matches the "Current state" excerpt
  (drift — e.g. expansion was already added, or the allowlist ordering changed).
- After Step 1, expansion appears to let a `%…%` value smuggle a disallowed scheme
  past the allowlist (it should not — the check runs on the expanded URL). If you
  cannot confirm the allowlist still gates the final URL, stop and report.
- The username turns out to appear in additional committed files beyond the two
  manifest lines — report the full list before editing more than the in-scope file.

## Maintenance notes

- Env-var expansion in resource-links is now a documented capability — when a
  module-authoring guide is written (a separate docs task), mention that `file:`
  links may use `%APPDATA%`/`%USERPROFILE%` for portability.
- The username remains in past git history; this plan only stops new leakage. If
  the maintainer considers the historical value sensitive (it is a local Windows
  username, generally low-risk), a history rewrite is a separate decision.
- A reviewer should confirm expansion happens **before** the scheme allowlist so
  the security gate still applies to the final, expanded URL.
</content>
