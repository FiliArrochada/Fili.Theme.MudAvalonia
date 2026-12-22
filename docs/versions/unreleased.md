# Unreleased

Work since 1.2.2, kept here as it lands; at the bump this file is renamed to its version, and
this line goes.

[All versions](README.md)

## What changed

### Icons

- **Every glyph is there without the DataGrid.** `FiliArrowUpwardGeometry`, the grid's sort
  arrow, was declared with the grid's theme, which loads only in an app that has
  `Avalonia.Controls.DataGrid`. An app without it that drew the arrow itself, as a "move up"
  button, got a blank icon. It now sits with the other glyphs, and a test checks every published
  glyph resolves in an app without the grid (`NoDataGridTests`).

## Upgrading

Nothing to do: no markup changes and no new keys. An app without the DataGrid that worked around
the blank arrow by declaring `FiliArrowUpwardGeometry` in its own resources can drop that.
