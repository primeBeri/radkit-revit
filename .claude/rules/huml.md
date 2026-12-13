---
paths:
  - "**/*.huml"
---

# HUML v0.2.0 — authoring `.huml` files

C# side (POCOs, converters, failure modes): `.claude/rules/huml-schema.md`. Library usage:
the `huml-dotnet` skill. Background: `.claude/history/rules/huml.md`.

## Syntax

- UTF-8, LF, first line `%HUML v0.2.0`. Indent **2 spaces only**; a tab is a parse error. No
  trailing whitespace.
- Strings are `"double-quoted"` only; `'single'` is not a string. Put Unicode in literally (`\u`/`\x`
  escapes are forbidden). Escapes: `\b \f \n \r \t \v \\ \"`.
- Multi-line string: `key: """`, content indented +2, closing `"""` at key level.
- Integers allow `+`/`-`, `0x`/`0o`/`0b`, `_` separators; floats allow `1e10`, `nan`, `inf`, `-inf`.
  Literals `true`/`false`/`null`.
- Unquoted keys match `[a-zA-Z][a-zA-Z0-9_-]*`; quote anything else. Duplicate dict keys are forbidden.
- **No space before `:` or `::`, exactly one after.** `key: value` is a scalar; `key:: a, b` or `key::`
  + newline is a vector (list/dict). Inline vectors hold scalars only. Empty: `key:: []` / `key:: {}`.
- List item that is a dict: `- ::` then the dict's keys indented +2 under it.
- Comments: `# ` (hash + one space) on their own line; **no inline comments after a value.**

```huml
ribbon::
  - ::
    tab: "RAD·kit Architecture"
    panels::
      - ::
        name: "Room Tools"
        order: 20
```

## Pitfall checklist (before committing any `.huml` edit)

1. Tabs, single quotes, or a space before `:`/`::` — parse error.
2. **Keys are kebab-case** (`entry-type`, `min-core-version`): a camelCase key silently does not map.
3. **Quote the GUID** — `guid: 1111…` fails; `guid: "1111…"`. Never change a module's `guid`.

## `module.huml` authoring

Schema = `src/RadKit.Revit.SDK/ModuleManifest.cs` + `src/RadKit.Revit.SDK/Config/*.cs`; each
property's doc comment states its failure mode. Naming: `docs/conventions/module-naming.md`.

- **`id` must be a plain name** (`"{author}.{family}.{submodule}"` / `"{author}.{module}"`) — no path
  separators, `..` or rooted paths; it names the shadow-copy directory, so `Validate()` hard-fails it.
- `assembly` matches the root namespace (`Acme.Modules.RoomSync.dll`); `entry-type` is the
  fully-qualified entry class.
- **Version gates are enforced at load** (module `Error` naming both sides): `min-core-version`
  (unsatisfied *or malformed* → `Error`), `min-revit-version` / `max-revit-version` (year ints).
  Omit a gate rather than writing a placeholder.
- `status`, `log-level` and `highlight` are advisory: a bad value warns and falls back
  (`development` / inherit-global / `none`). `highlight` values are `none`/`new`/`updated` —
  `"update-available"` is the old name and now just warns.
- **A misspelt `type:` on a button/item (e.g. `"pushh"`) fails the whole module** — it is the
  structural discriminator, so there is no safe default.

### Ribbon

- Button `type`: `push` | `pulldown` | `split-button` | `stack` | `resource-link` | `separator` |
  `slideout`. `text: "My\nButton"` breaks the button face.
- **Every `name:` must be unique within a panel, fatally** — top-level buttons, `stacked` children,
  their `items` and dropdown `items` share one keyspace keyed `(module, panel-name, name)`, and the
  tab is NOT in the key, so same-named panels on different tabs share it too. Markers and blank names
  are exempt. Why: duplicates cross-wire two buttons onto one proxy slot.
- `stack` takes **exactly 2 or 3** `stacked` children (full buttons); otherwise it is skipped with a
  warning. `split-button`/`pulldown` need ≥1 `items` (`ValidateRibbon` warns; nothing is skipped); the split face
  follows the last-clicked item.
- `slideout` is a marker: everything **after** it goes behind the panel's expand arrow. At most one
  per panel.
- `order:` is an int (lower = further left, ties alphabetical); a non-numeric value fails the module.
- `availability` defaults to `document-open` — **set `always` for document-free tools and URL links**,
  or they grey out on the start page. Others: `active-view`, `selection`, `no-document`. Unknown →
  warning + `document-open`.
- `help-url` must be absolute `http`/`https` (`file:` is rejected, unlike `resource-link`'s `url`);
  invalid → ignored with a warning.
- Per-button/per-item `highlight` overrides the module default; omit it to inherit. A
  `pulldown`/`split-button` face cannot be overridden, only its `items`. **A misspelt per-button
  `highlight` acts as an explicit `"none"`** (suppresses the badge) rather than inheriting.

### Hot-reload limits (tell the user to restart Revit)

Genuinely new buttons added in-session append at the panel end — **which is the slideout if the
panel declares one**; declared position applies after restart. Restart-only: new children inside an
existing `stack` (Revit's ribbon registry is append-only), dropdown reordering, removed dropdown
separators, and slideout membership changes. Detail: `.claude/rules/ribbon.md`.

## `config.huml` and update sidecars

- `sources::` entries are flat records discriminated by `type:` (`github-repo` / `path`); an invalid
  entry is skipped with a warning — `config.huml` never hard-fails. `store-url` was removed before 1.0 (TASK-117);
  an old file carrying it loads, the key skipped. Schema: `docs/conventions/core-config.md`.
- A file-server update sidecar `{asset-basename}.huml` uses the `module.huml` field types plus
  `release-notes`. It is optional; a broken one only downgrades the entry to asset-name-derived
  metadata and never hides the update.
