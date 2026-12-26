# Unreleased

Work since 1.2.3, kept here as it lands; at the bump this file is renamed to its version, and
this line goes.

[All versions](README.md)

## What changed

### Focus

- **The focus ring stops at a scroll viewer's edge.** The ring sits outside its control, so the
  adorner layer drew it unclipped, and no scroll viewer round the control clipped it either: a
  field scrolled half under a dialog's title still drew its whole ring, over the title. The ring
  is now clipped to the viewports of the scroll viewers round its control, again on every scroll
  and layout pass, and is still drawn in full outside the control itself
  (`FocusRingClipPixelTests`).

## Upgrading from 1.2.3

Nothing to do: no markup changes and no new keys. An app that clipped or hid the ring itself
under a scrolling region's edge can drop that.
