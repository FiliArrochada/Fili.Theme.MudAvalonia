# Unreleased

Work since 1.2.1, kept here as it lands; at the bump this file is renamed to its version, and
this line goes.

[All versions](README.md)

## What changed

### Menus

- **A checkable menu row shows whether it is checked.** A `MenuItem` with `ToggleType` CheckBox
  or Radio drew no mark, so a checked row looked exactly like an unchecked one, and a radio menu
  never showed which item was chosen. The row now ends in its state, as Material's checkable menu
  items do: a box for CheckBox and a circle for Radio, empty when unchecked and filled when
  checked, 24px in action-default, action-disabled when the row is. The icon keeps its column, so
  a radio list with icons shows its choice too. The Menu page has a Checkable items example
  (`MenuTests`, `MenuTogglePixelTests`).

## Upgrading from 1.2.1

Nothing to do: no markup changes and no new keys. A row with `ToggleType` set now shows its mark
at its end; an app that drew its own check on such a row, after the header or through a
`MenuItem:checked` style, removes it, or the row shows two.
