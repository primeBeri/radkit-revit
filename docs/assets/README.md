# RAD·kit identity assets

The RAD·kit logos, outlined so they need no fonts. The mark is a hub (the Core) with three blades (modules), each
ending in a pad where a module plugs in. These files brand RAD·kit itself: this repository, its docs and its
releases. Modules are free to look however their authors like; nothing here is required of a module.

| File | Use |
|---|---|
| `radkit-lockup-horizontal.svg`, `-dark.svg` | The README header and the docs site. Light: ink `#16191D` with an amber `#7A5800` interpunct. Dark: ink `#ECEEF1` with a yellow interpunct. Both transparent. |
| `radkit-lockup-byline.svg`, `-dark.svg` | RAD·kit over BY RAD·BERI: the About dialogue, release notes, anything that leaves GitHub. |
| `radkit-icon.svg` | The Signal Yellow `#F9A800` tile with the ink mark: avatars, favicons at 32px and up. Works on any background. |
| `radkit-icon-16.svg` | The tile with the heavy cut, for favicons under 24px. |
| `radkit-mark.svg` | Ink `#16191D` lines with yellow pads, for light backgrounds. For single-colour print, fill the pads with the line colour. |
| `radkit-mark-dark.svg` | Ink `#ECEEF1` lines with yellow pads, for dark backgrounds. |
| `radkit-mark-16.svg`, `-16-dark.svg` | The heavy cut of the mark, for 16–24px. |
| `radkit-social-preview.png` | The repository's social preview (Settings › General › Social preview), 1280 × 640. `radkit-social-preview.svg` is its master. |

Rules:

- Write the name **RAD·kit** with the interpunct (U+00B7); never uppercase it. Code identifiers stay `RadKit`.
- Signal Yellow is RAL 1003, `#F9A800`. It is a fill or an accent: put ink on it, and on a light background use it only
  for the mark's pads, never for text or lines (1.7:1 on Revit's light grey). On dark backgrounds it reaches 5:1 or more.
- Leave the hub's diameter clear around the tile or mark. Don't recolour, stretch or rotate it.
- Ribbon icons in Revit are not logos: they stay monochrome Material Symbols from `tools/RadKit.Revit.IconHelper`,
  and the Core's WPF theme stays Revit-neutral. There are two exceptions, both drawn at a Material glyph's size (20 of
  24 units):
  - **The fallback icon** (TASK-345), shown by a button with no icon or a missing icon file. It is the mark:
    `radkit-mark` in the light theme, `radkit-mark-dark` in the dark, and the `-16` cuts at 16 px.
  - **Core's About button** (TASK-349). It is the Signal Yellow tile, `radkit-icon` (with the `-16` cut at 16 px), in
    both themes.

  After changing a mark or the tile, regenerate Core's copies with
  `dotnet run --project tools/RadKit.Revit.IconHelper -- mark`. A test fails until you do.
