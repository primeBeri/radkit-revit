# Module manifest: every `module.huml` field

`module.huml` is the manifest RAD·kit reads to load a module and build its ribbon (TASK-085). This page lists every
field, its type, default and what happens when it is wrong. HUML syntax: `.claude/rules/huml.md`. Version and
compatibility rules: [versioning.md](versioning.md), [compatibility.md](compatibility.md). The `module.huml` of the
`dotnet new` template is the starting point for a real module.

`ModuleManifestReferenceTests` fails when a field, button type, highlight value or availability value is missing
from this page.

## Example

```huml
%HUML v0.2.0
guid: "0f7e2b8c-3d4a-4c1e-9b6f-5a2d8e7c1b40"
id: "acme.roomsync"
name: "Room Sync"
description: "Keeps room data in step with the model."
version: "0.1.0"
author: "Acme"
status: "beta"
min-core-version: "0.9.0"
min-revit-version: 2025
assembly: "Acme.Modules.RoomSync.dll"
entry-type: "Acme.Modules.RoomSync.RoomSyncModule"

ribbon::
  - ::
    tab: "Acme"
    panels::
      - ::
        name: "Rooms"
        order: 10
        buttons::
          - ::
            type: "push"
            name: "Sync"
            text: "Sync\nRooms"
            command: "Acme.Modules.RoomSync.Commands.SyncCommand"
            icon: "star"
            availability: "document-open"
          - ::
            type: "resource-link"
            name: "Docs"
            text: "Docs"
            url: "https://example.com/roomsync"
            availability: "always"
```

## How failures behave

| Behaviour | Meaning |
|---|---|
| hard-fail | The module does not load and lands in Error, with a message naming the field. |
| soft-fail | A warning in the log; the module loads with the fallback named in the table. |
| soft-fail-the-element | A warning; that button or item is skipped (or loses the one feature) and the rest of the module loads. |
| n/a | The value cannot be wrong in a way RAD·kit checks. |

A value of the wrong native type (text where a number is expected) is a hard-fail of the whole module.

## Top-level fields

| Key | Type | Default | Required | Failure behaviour |
|---|---|---|---|---|
| `guid` | GUID string | none | yes | hard-fail: missing, empty or malformed. The module's identity across versions: never change it. |
| `id` | string | `""` | yes | hard-fail: blank, or not usable as a Windows folder name (path separators, `..`, `< > : " \| ? *`, control characters, reserved device names such as `CON`, a trailing dot or space), or starting with `.radkit-`. |
| `name` | string | `""` | no | n/a. Display name. |
| `description` | string | `""` | no | n/a. |
| `version` | string | `""` | no | soft-fail: a value that is not a semantic version loads with a warning, and update checks skip the module. |
| `status` | `development`, `beta`, `production` | `development` | no | soft-fail: an unknown value warns and becomes `development`. |
| `author` | string | `""` | no | n/a. |
| `discipline` | string | none | no | n/a. Store filtering tag. |
| `min-core-version` | semantic version string | `""` (no gate) | no | hard-fail: Core older than the value, or a malformed value. See the gates below. |
| `min-revit-version` | integer year | `0` (no lower bound) | no | hard-fail: the running Revit year is older. |
| `max-revit-version` | integer year | none (this year and newer) | no | hard-fail: the running Revit year is newer. |
| `assembly` | string | `""` | yes | hard-fail: blank, or not a bare file name (any path separator). |
| `entry-type` | string | `""` | yes | hard-fail: blank. Fully qualified name of the `IRadKitModule` class. |
| `log-level` | `verbose`, `debug`, `information`, `warning`, `error`, `fatal` | none (global level) | no | soft-fail: an unknown value warns and becomes absent. |
| `highlight` | `none`, `new`, `updated` | `none` | no | soft-fail: an unknown value warns and becomes `none`. Badge on every ribbon button of the module (top-level, stacked and dropdown items) that sets no `highlight` of its own; a `pulldown` or `split-button` face always shows this one. `update-available` was the old name of `updated`; it now only warns. |
| `output` | `toast`, `window` | none (Core's default, `toast`) | no | soft-fail: an unknown value warns and becomes absent. How a command's output is shown when it succeeds: `toast` shows a small notice on Revit's frame naming the command and its first line, which opens the Output window at that output when clicked; `window` opens the Output window as the command writes. Inherited by every command button and dropdown item that sets no `output` of its own, and used for the module's writes outside a command. A command that throws, or ends `Failed` having written output, opens the window whatever is set, and the user's `always-open-output` in `config.huml` opens it for every command. |
| `ribbon` | list of tabs | empty | no | hard-fail when the list or an entry is `null`. Otherwise see below. |

## `ribbon:` tab

| Key | Type | Default | Required | Failure behaviour |
|---|---|---|---|---|
| `tab` | string | `""` | yes | hard-fail when blank (Revit cannot create a tab with no name). Modules that name the same tab share it. |
| `panels` | list of panels | empty | no | hard-fail when `null`. |

## Panel

| Key | Type | Default | Required | Failure behaviour |
|---|---|---|---|---|
| `name` | string | `""` | yes | hard-fail when blank. A panel belongs to one module: if another module already owns that name in the tab, this one is skipped with a warning naming both. |
| `order` | integer | `0` | no | hard-fail when not an integer. Lower is further left; ties go alphabetically by name. |
| `buttons` | list of buttons | empty | no | hard-fail when `null`. |

## Button

`type` decides which other keys apply. Spellings: `push`, `pulldown`, `split-button`, `stack`, `resource-link`,
`separator`, `slideout`. Anything else is a hard-fail of the module (there is no safe default), and an omitted `type`
is read as `push`.

| Key | Type | Default | Applies to | Failure behaviour |
|---|---|---|---|---|
| `type` | button type | `push` | all | hard-fail: unknown value. |
| `name` | string | `""` | all but `separator`, `slideout` | hard-fail: a name used twice in one panel, counting top-level buttons, `stacked` children and dropdown `items` together (panels of the same name on different tabs share the set). Blank names are exempt. |
| `text` | string | none | all | n/a. `\n` breaks the face text. |
| `command` | string | none | `push` | soft-fail-the-element: missing on a `push`. Fully qualified command class. |
| `url` | string | none | `resource-link` | soft-fail-the-element: missing on a `resource-link`. |
| `tooltip` | string | none | all | n/a. |
| `tooltip-long` | string | none | all | n/a. Expanded tooltip. |
| `icon` | string | none | all | n/a. File in the module's `icons/` folder. With no `icon`, or a missing file, the button shows the RAD·kit mark in the current theme; a missing file, or one that is not a PNG, also logs a warning naming it. |
| `help-url` | string | none | all | soft-fail-the-element: not an absolute `http` or `https` URL warns and the help link is dropped. |
| `availability` | preset | `document-open` | `push`, `resource-link`, in every position | soft-fail: an unknown value warns and becomes `document-open`. Values below. |
| `highlight` | `none`, `new`, `updated` | none (inherit the module's) | `push`, `resource-link` | soft-fail: an unknown value warns and acts as `none`, so it hides the badge rather than inheriting. |
| `output` | `toast`, `window` | none (inherit the module's) | `push`, top-level or stacked | soft-fail: an unknown value warns and acts as unset, so the button inherits. Set `window` on a command whose output the user needs to read or act on (a report, element links). |
| `items` | list of dropdown items | empty | `pulldown`, `split-button` | a warning for a `pulldown` or `split-button` with no items, top-level or stacked. Hard-fail when `null`. |
| `stacked` | list of buttons | empty | `stack` | soft-fail-the-element: a `stack` without 2 or 3 children. Hard-fail when `null`. |

`slideout` is a marker: every button after it goes behind the panel's expand arrow. Only one per panel; a second
warns. `separator` and `slideout` ignore every other key. A top-level `separator` draws a line between the buttons
either side of it (Revit draws none before a panel's first button); inside a pulldown's `items` it draws a line in the
menu. One added while Revit runs is drawn at the end of the panel; one removed stays until Revit restarts.

### Availability

`availability:` decides when a command or link is enabled. It applies to every command and resource-link leaf: top-level
buttons, `stacked` children and dropdown (`pulldown` and `split-button`) items alike (TASK-097). The values:

| Value | Enabled when |
|---|---|
| `always` | always, including on the start page. Set it on document-free tools and URL links. |
| `document-open` | a document is open (the default). |
| `active-view` | the active document has an active graphical view. |
| `selection` | one or more elements are selected. |
| `no-document` | no document is open. |

## Dropdown item (`items:`)

An item in a `pulldown` or `split-button`. `type` takes `push`, `resource-link` or `separator`.

| Key | Type | Default | Failure behaviour |
|---|---|---|---|
| `type` | button type | `push` | hard-fail: unknown value. |
| `name` | string | `""` | hard-fail: duplicate within the panel (shared keyspace with buttons). |
| `text`, `tooltip`, `icon` | string | none | n/a. |
| `command` | string | none | soft-fail-the-element: missing on a `push` item. |
| `url` | string | none | soft-fail-the-element: missing on a `resource-link` item. |
| `help-url` | string | none | soft-fail-the-element: as for buttons. |
| `availability` | preset | `document-open` | soft-fail: as for buttons. |
| `highlight` | `none`, `new`, `updated` | none (inherit) | soft-fail: as for buttons. A dropdown's own face cannot be overridden, only its items. |
| `output` | `toast`, `window` | none (inherit the module's, not the dropdown's) | soft-fail: as for buttons. |

## Compatibility gates

Core checks these at load, before anything is copied or loaded. Each failure is an Error with an
`Incompatible module:` message naming both sides. Full rules: [versioning.md](versioning.md).

| Gate | Source | Fails when |
|---|---|---|
| `min-revit-version` | manifest | the running Revit year is lower |
| `max-revit-version` | manifest | the running Revit year is higher |
| `min-core-version` | manifest | the installed Core is older, or the value is not `major[.minor[.patch]][-prerelease]` |
| RevitAPI major | the module DLL's references | its `RevitAPI` major is not the running year minus 2000. A DLL with no `RevitAPI` reference passes. |
| SDK reference | the module DLL's references | it references a newer `RadKit.Revit.SDK` than Core loaded. An equal or older one, an older major included, passes ([compatibility.md](compatibility.md)). |

The last two read the DLL's metadata, so they catch a build copied into the wrong year's folder even when the manifest
allows both years. They also run before an update is staged or applied.

## What fails how: summary

- **Module does not load:** `guid`, `id`, `assembly`, `entry-type`; a blank `tab` or panel `name`; a duplicate button
  name in a panel; a bad `type`, `order` or native type; a `null` list; any compatibility gate.
- **Module loads, a warning:** `version`, `status`, `log-level`, `highlight` and `output` typos; an unknown `availability`.
- **One button or item is skipped, a warning:** a missing `command` or `url`; a `stack` with fewer than 2 or more than 3
  children (the whole stack). A bad `help-url` only drops the help link.
- **A warning only:** a `pulldown` or `split-button` with no items, and a second `slideout` marker.
