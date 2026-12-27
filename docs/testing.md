# Testing

What the tests check, how CI runs them, and why each one exists. The short version: **almost
every way a theme breaks is silent.** A misspelt resource key resolves to nothing, a token the
high-contrast variant forgets falls back to dark without a word, a style that loses a priority
contest just does not apply. Nothing throws and the app still starts. The tests are there to turn
those silent failures into red builds, because looking at the app cannot be relied on to find them.

## Three test projects, and a benchmark

| Project | What it does | Speed |
|---|---|---|
| `tst/Fili.Theme.MudAvalonia.UnitTests` | 1707 tests on a headless Avalonia session. They resolve resources, template controls, move a real pointer over them, and read back the values the theme applied. Nothing is rendered. | seconds |
| `tst/Fili.Theme.MudAvalonia.NoDataGridTests` | 4 tests. The theme in an app that does not reference `Avalonia.Controls.DataGrid`: the assembly is really absent, `FiliTheme.axaml` loads and themes a button, no DataGrid rule was loaded, and every glyph on `published-keys.md`'s Glyphs list is a geometry in all three variants (`EveryPublishedGlyphResolves`: a glyph declared only with the grid's theme was a blank icon in such an app). | seconds |
| `tst/Fili.Theme.MudAvalonia.PixelTests` | 817 tests. Nine render one gallery frame each with Skia and compare it pixel by pixel with a PNG committed in `Baselines/`; off Windows they skip, saying why, and the rest run. Five hundred and sixty-seven, in `GalleryAuditTests`, run three of the unit suite's checks over every docs page in every variant, sixty-three pages, instead of a list of bare controls - no binding error, every control one Tab stop at most, no presented text showing an access key's underscore - so every class, state and variant an example shows is covered; a time picker presenter, the picker's dialog shown inline, is a stop per column and button, and a code block's underscores are text. Two, in `GalleryPageTests`, check the app bar: it shows the theme's version, and its performance toggle, off until pressed, turns on Avalonia's FPS, layout and render graphs and a reading of the page's visual count and build time that follows the page shown. Two hundred, in `DocsSiteTests`, check the docs site the gallery is: its version label says "+ unreleased" while `docs/versions/unreleased.md` has work in it, every page in the catalogue opens, one opened for the first time shows a loader over the page area until it is built and drawn, and a page left stays in the window, hidden, to show again at once, every example card shows its own file's XAML as its code, and its own C# file's text where it names one, no sentence has a stray space from the line break between two Runs, every component links to a page that exists and each component page to Avalonia's page for its controls, no two pages share a slug, the compiled XAML every example loads by its path is kept through the browser build's trimming, and the page on show follows the browser's address and is written into it. Seven, in `CustomComponentsTests`, click through the examples built with C# of their own with the headless mouse, and measure the Avatar page's groups beside them: each alert shows its severity's icon, an avatar group shows its first Max avatars over one another and counts the rest as "+n", down to the "+n" alone at Max 0, the Avatar page's groups overlap 12px with 44px and 60px ringed avatars and the first on top, and keep a joining avatar's size and shape, a chip's close button removes that chip alone, a tab's close button closes it and the add button adds one, the select column's boxes are the grid's selection, the header's indeterminate for some, selecting all, then none, and the text field's validation example shows its binding's error and clears it. Eleven, in `PrimaryColourTests`, check the app bar's primary colour picker: its darken and lighten give the shades the theme ships for every palette colour in light and dark, a swatch repaints the primary and the light app bar while high contrast keeps its own, the theme's swatch puts the shipped primary back, and every swatch carries its text at AA. Three, in `AlertGroundPixelTests`, render every text and outlined alert on the page and on a surface in each variant, hold the pixel painted inside each to the unit suite's composited ground within one level, and its alert text to 4.5:1 against that pixel. Three, in `MenuTogglePixelTests`, render checkable menu rows in each variant against their baselines. Three, in `FocusRingClipPixelTests`, check the focus ring stops at a scroll viewer's edge. | ~2½ minutes |
| `tst/Fili.Theme.MudAvalonia.Benchmarks` | Not a test: BenchmarkDotNet timings of building the 1,600-control `BenchmarkScreen` and switching the variant under it, with the whole theme and with the forked base alone (below). | ~5 minutes |

The no-DataGrid project is its own assembly because what it tests is an absence: the main suite
references the package to test the grid, so it can never see a theme that only loads WITH it. A
DataGrid selector left in `FiliTheme.axaml` passes every other test and fails here with the
missing assembly's name.

The unit and pixel suites are separate on purpose. The pixel suite needs Skia with headless drawing turned **off** -
Avalonia's default headless renderer draws nothing at all, and a pixel suite built on it would
compare two blank images and pass forever. Turning real drawing on also changes how text is
measured, and the unit suite should not start measuring differently because the pixel suite
needed a different platform.

## The unit tests

1707 tests in 112 classes, grouped here by the failure each one exists to catch.

### Tokens: does every value exist, in every variant?

| Class | Tests | What it checks | Why it matters |
|---|---|---|---|
| `ResourceResolutionTests` | 6 | Every colour, brush and elevation token resolves in light and dark, every brush really is an `IBrush`, primary differs between the variants, the dark surface sits above the dark background, and the spacing scale is MudBlazor's 0 to 20 steps of 4px as a number and as a `Thickness`. | A missing or misspelt key is silent in Avalonia: the control keeps whatever it had and the colour quietly never changes. A `*Color` bound where a `*Brush` belonged compiles and paints nothing. |
| `ElevationOverlayTests` | 20 | `material-elevation-overlay`: each overlay level is its shadow plus, in Dark only, Material's white at 4.5 ln(level + 1) + 2 percent; papers, cards, panels and grids take their level's, and every popup sheet - a select's, an autocomplete's, a submenu, a context menu, a flyout and a menu flyout - takes level 8, or the level of a popover's elevation class, and none when `flat` or `no-paper`; nothing changes without the class, in Light or in high contrast; and an outlined paper, card or grid, a coloured box, an app bar and a filled button are left alone. | An overlay on a coloured surface would wash out the colour, and one that missed a popup would leave the most raised sheet on the page the darkest. |
| `VariantScopeTests` | 16 | A window or `ThemeVariantScope` with its own variant - Dark or high contrast in a Light app, Light in a Dark or high contrast one - paints its palette and bridge brushes, and the brushes the forked TabbedPage and NavigationPage declare themselves, in that variant, and repaints when the scope's variant changes; one whose own variant equals the application's keeps it when the application switches; a switch recolours the brushes a control has rather than handing it new ones; a colour an app sets per variant in its application's resources reaches the brushes inside and outside a scope, and a change at run time follows; `FindResource(key)`, naming no variant, still finds every brush, in the application's variant; a `*Color` key in a control's `Resources` changes nothing while its `*Brush` key recolours that control; and a context menu, a flyout and a tooltip opened from a control in a Dark or high-contrast scope in a Light app paint in the scope's variant. | What the compatibility page promises about where an app sets a variant and overrides a colour. A brush declared once, outside the variant dictionaries, is the application's variant's in every window: half a Dark window in a Light app stayed light. A lookup naming no variant never searches a variant dictionary, and the fallback that answers it shadowed every per-variant brush when it sat in the same merged set. Handing every control new brushes on a switch made it up to three times as slow. |
| `HighContrastLegibilityTests` | 4 | In high contrast, computed from the tokens: every colour reads at 4.5:1 on the page and on a surface and its contrast text on it; each alert's text reads at 4.5:1 on its tint over either ground; a hovered default chip's text at 4.5:1; and every slider rail is a 3:1 line against either ground and against its own track. | The variant meant to be read by anyone had the `dark` class black on black, alert text at 3.4:1, white on a hovered chip at 1.5:1 and a rail at 1.9:1, each with every other test passing. Light and dark are held to AA by their own classes (`AlertTextContrastTests`, `TextContrastTests`, `FillContrastTests`, `NonTextContrastTests`, `InputLineContrastTests`). |
| `AlertTextContrastTests` | 4 | In light, dark and high contrast, every text and outlined alert of every colour, and the normal one, read from a real alert on the page and on a surface: its text, composited over the alert's own ground (its tint over the page or surface, or the bare ground when outlined), reads at 4.5:1 by WCAG's relative-luminance formula, which is checked against its end points. | MudBlazor's darken shade, the alert text until 1.0.1, fell short of 4.5:1 for 13 of 16 colours in light and dark - 1.41:1 at worst - with every other test passing (found by an adopting app). |
| `TextContrastTests` | 15 | In light, dark and high contrast: every colour's text token reads at 4.5:1 on the page, on a surface, and over either on the colour's hover tint, on the colour at 12% (a hovered text chip) and on the hover tint deepened by a nav link's 6.4%; text-primary and text-secondary on the page and a surface, and the drawer's text on the drawer; a real link, error label, and text button, outlined button and MudText of every colour, each read from its own Foreground, on the page and on a surface; a real text chip and selected outlined chip of every colour under a real pointer, its text on its own ground and state layer; and a real selected list row of every colour and a selected select option under a real pointer, its tint deepened by the colour at 6.4%. | MudBlazor's colours as text fell as low as 1.17:1 (dark `dark`), dark primary links were 2.67:1, light success text 2.13:1 and dark text-secondary 4.26:1, with every other test passing (found by an adopting app); text chosen on the resting tint fell to 4.2:1 under the pointer; and a selected row under the pointer swapped its tint for the pressed overlay, its text at 2.9:1 in dark. The controls are read so a style that paints the colour as text again fails too. |
| `FillContrastTests` | 9 | In light, dark and high contrast: every colour's contrast text reads at 4.5:1 on the colour and on its darken shade; a real filled button, filled and static chip, FAB, filled alert, avatar, badge, coloured tab bar (its selected and other tab) and coloured app bar of every colour, its text on its own ground; and a real filled button and a coloured tab bar's selected tab under a real pointer. | MudBlazor's white text fell to 1.93:1 on dark warning, 2.13:1 on tertiary and 4.17:1 on dark primary, and a coloured tab bar's hover lighten left white on primary at 4.17:1. The controls are read so a style that paints another ground or text under a fill fails too. |
| `InputLineContrastTests` | 6 | In light, dark and high contrast: lines-inputs reaches 3:1 (WCAG 1.4.11) on the page, a surface and a filled field's fill over either; and a real standard, filled and outlined text field's resting edge does, on the page and on a surface. | MudBlazor's lines-inputs was 1.88:1 in light and 2.50:1 in dark, so a field at rest had no edge a low-vision user could find. |
| `NonTextContrastTests` | 9 | In light, dark and high contrast: every colour's non-text token reaches 3:1 (WCAG 1.4.11) on the page, a surface, a filled field's fill and the colour's hover tint over either, and is the colour or its hue moved away from the ground; and a real checked checkbox and radio, on switch thumb, slider thumb and filled track, progress bar, circular progress, coloured icon, tab indicator and alert icon of every colour, and a standard and filled field's focused and invalid underline, on the page and on a surface. | MudBlazor paints a line or glyph in the colour itself: a light tertiary checkbox was 1.74:1 and dark primary 2.14:1 on a filled field, so a checked box or a focused field did not show its state. The controls are read so a style that paints the colour itself again fails too. |
| `HighContrastTests` | 19 | Every token resolves in high contrast **and differs from dark**, and the variant's own rules (hard rings for elevation, the drawer edge in place of the drawer's shadow) apply only there. Every ring is the line colour, and an app's own high-contrast line colour reaches them, changed at run time too. Kept rings follow a variant switched away and back with the line colour changed in between. | High contrast inherits from Dark, so a forgotten token comes back with the dark value - usually a translucent line over black, which is to say no line. Only "differs from dark" proves the key was written. |
| `PaletteDerivationTests` | 23 | Every `*DarkenColor` and `*LightenColor` equals MudBlazor's own derivation (`MudColorPort`, HSL lightness ∓ 0.075 with .NET rounding), and the port matches the 14 values mudblazor.com publishes. | Hover and filled-button shades are derived, not chosen. Changing a colour without its shades, or rounding the port differently, shows up here rather than as a slightly wrong hover. |
| `SimpleBridgeTests` | 23 | The 63 keys the forked Avalonia Simple templates paint from still resolve in light, dark and high contrast, and each of the sixteen raw `*Color` literals equals the token its brush twin is bound to, in every variant. | The first standalone render had switches with no switch: eighteen `*Color` keys were missing while their brushes were mapped. A new Avalonia version that adds a key fails here instead of on screen. |

### Coverage: is every control themed?

| Class | Tests | What it checks | Why it matters |
|---|---|---|---|
| `OptionalBoundaryTests` | 9 | The packages the theme builds against but does not depend on: only a package's own folder under `Themes/Optional/` names its types (a scan of every `.axaml` and `.cs`, reporting file and line), each `OptionalStyleInclude`'s `MinimumVersion` is the version `Directory.Packages.props` builds against and its `BelowVersion` the next major one, an absent package loads nothing, an older one and one of a newer major version load nothing and log why, the one here is loaded, and the include keeps its compiled XAML through trimming. | A DataGrid selector anywhere else passes every other test - this suite has the package - and takes the whole theme down at startup in every app that does not. |
| `StandaloneReadinessTests` | 3 | The exact set of hand-written control themes (69 of the 95 templated types, the DataGrid package's included) and that every one resolves; every other type is classified with the reason it stays on its forked template. | Avalonia has no implicit default theme. A control with no theme does not look wrong - it renders **nothing**. An Avalonia upgrade that adds a control type fails here asking to be classified. |
| `StyleCostTests` | 9 | The benchmark screen's 1,600 controls hold fewer style instances than a ceiling, and not 3% fewer, which would mean the ceiling should come down to keep the saving; every Border in a hand-written template is a `PartBorder` and the forked templates gain no plain Border beyond Simple's 108, each token is loaded once, by the base include, no top-level selector looks for a plain Border inside one, no selector ends in `:is(Control)`, `:is(Panel)` or their kin, and no top-level style names the control theme it switches to with a `StaticResource`, which builds it at load. | A style is matched against every control of the type its selector ends in, template parts included: template Borders paying for every Border class style made a screen of ordinary controls six times slower to build than the base. The instance count is deterministic, so CI gates on it; time is only measured, by the benchmark. |
| `ChildAlignmentTests` | 5 | An avatar centres its content both ways, a toolbar its row and the row's items, a card-actions row its items as they come and go; an app's own alignment wins and a host that loses its class lets go; a card part takes the controls the docs name and no other. | Ten selectors ending in `:is(Control)` - the card parts, the avatar's, the toolbar's and card-actions' children, the elevation overlay - were 40% of every style instance on a screen. |
| `PublishedInterfaceTests` | 5 | Every `Fili*` key the theme declares, in any file, is either in `docs/published-keys.md` or implementation - a keyed control theme, a data template, a converter, or one of the few values the test names, each of which exists and is not published - and every listed key is declared; each resolves in light, dark and high contrast, and the public C# API is `FiliThemeVariants` alone. | Renaming a key breaks every app that names it, silently - a missing key resolves to nothing - while every test here passes, because the theme's own references move with it. See [Compatibility](compatibility.md). |
| `PublishedBaselineTests` | 4 | Every key and class in `published-baseline.txt` still resolves in every variant with the type it was frozen at, and is still listed and in the vocabulary; every published key and class is in the file. `FILI_REGENERATE=1` appends, never removes. | `PublishedInterfaceTests` and `ClassVocabularyTests` hold the source to its own documentation, so a key or class deleted from both passed them: the promise that a break fails the build held only for half a mistake. |
| `BindingErrorTests` | 31 | Thirty-one controls and variants as an app first shows them - empty, unset - log no binding error. | Avalonia logs a failed binding and carries on, so nothing else here fails; an app that fails its own tests on a binding error inherits every one the theme makes, on every page. An adopting app found the first: the counter's `Text.Length` on every TextBox whose `Text` was null. |
| `TabStopTests` | 59 | The same thirty-one controls are one Tab stop at most: the control, or the one part that stands for it; and each of the twenty-eight a user operates is reached by Tab from the control before it and left by Tab for the one after. | A focusable part adds a stop nobody sees until they use the keyboard. An adopting app found one: a slider's two 2px rail halves, three stops per slider. |
| `FieldNameTests` | 18 | A text field's, autocomplete's, number field's, select's and date picker's label is its automation name, and the inner text box's that takes focus; an app's own name wins on both, and so does a control it names the field with through `LabeledBy`; the name follows the label; a time picker's inner box reads its label, and the label an app names it with through `LabeledBy`. | Every field was announced as an unnamed edit box, and nothing on screen shows what a screen reader reads. |
| `FieldErrorAutomationTests` | 10 | While a text field, a select, a date, time, number or autocomplete field shows a validation error, the error is its automation `ItemStatus`, every message joined, the helper text left as the help text; it goes with the error, an app's own `ItemStatus` wins, and a TextBox in an app's own theme is left alone. | The error replaced the helper text on screen only: a screen reader heard the helper text beside a field it could not see was failing. |
| `TemplateButtonNameTests` | 22 | Every icon-only button the theme's templates draw - the time picker's OK and Cancel, a number field's spinners, a calendar's and a carousel's arrows, a snackbar's close, a text field's clear - reads its `FiliString*` name, and an app's value for the key replaces it; the time picker's icon button is hidden from automation; a button's and a tab's upper-case label reads as written. | With no name, a peer falls back to the content's type, and a screen reader announced "Avalonia.Controls.PathIcon"; an upper-case label was read as drawn, "SAVE". Nothing on screen shows either. |
| `IconButtonPopupTests` | 19 | A menu or context menu opened from an icon button or FAB of any size gives its rows' icons the size it gives them from a plain button, while the button's own icon keeps its 20/24/32/36px, and so do two glyphs in a Panel in an icon button or icon toggle, while a glyph in a panel of a flyout the button opens keeps a plain glyph's size; a DataGrid cell's checkbox, directly or in the cell's panel, is the dense one and a checkbox in a flyout opened from a cell is not. | A selector walks the logical tree, and a popup's items are logical descendants of the control that opened it: `Button.icon.small PathIcon` drew a kebab menu's icons at 20px. The child selectors that fixed it missed a glyph one Panel down, the toggled-icon idiom, which fell back to 24px on a small or large button. |
| `AccessKeyTests` | 14 | "_Save" is Save with an access key on every control the base recognises one on - buttons, toggles, checkboxes, radios, switches, split and drop-down buttons, links, tabs, expanders - and on a menu bar's items and rows. | The hand-written templates had dropped what the forked base does, so the underscore showed and Alt did nothing. It renders fine either way to anyone who never types an underscore. |
| `TextTransformTests` | 36 | A button's string label is uppercase - text, outlined and filled buttons, an extended FAB, a toggle item, split and drop-down buttons, a tab and a tab strip's item - while a chip, a link, a checkbox, a radio, a switch and a panel header keep their case; a label beside a `start-icon` is uppercase with its `Text` untouched, stays so when its text changes and follows the switch, while a chip's keeps its case and a `TextBlock` with runs of its own is left as written; `TextBlock.button` is uppercase; `_Save` keeps its access key as `_SAVE`; and `FiliButtonTextTransform` turns it off in a region, live, and takes CSS's other values, while a tab stays uppercase whatever it says. | MudBlazor's buttons are uppercase by its typography, and a label in the wrong case is the first thing a MudBlazor user notices. The switch is what an app that wants sentence case has, as MudBlazor's has `TextTransform`. |
| `PackageReadmeTests` | 1 | Every relative link in the README names a file that exists. | The README is the package's page on nuget.org too. The pack rewrites its links to the commit and fails on a broken one; this catches a renamed doc on every build rather than at release. |
| `PackageContentTests` | 5 | Packing the theme as built for the run, without building it again, puts `THIRD-PARTY-NOTICES.md`, `OFL.txt`, the README and the icon at the package's root, under the licence expression `MIT AND Apache-2.0 AND MS-PL AND OFL-1.1`; the assembly's XML documentation is packed beside it; its one dependency is `Avalonia`, the range in `Directory.Packages.props`; the notices name every forked template that carries an Ms-PL header; the release notes on nuget.org are the version's page, its summary and a link, or for a build between releases a link to `unreleased.md`. | The package carries Avalonia's templates, Material Icons' glyphs, MudBlazor's values and Roboto, whose licences require their notices to travel with it. A published version can never be replaced, so a notice dropped from the pack has to fail before the tag. |
| `MarkdownLinkTests` | 5 | Every link in the repository's Markdown to a heading, on its own page or another, names a heading that page has, by GitHub's anchor for it (fenced code skipped); and the anchors follow GitHub's slugs. | GitHub lands a link to a missing heading at the top of the page without a word, so a renamed heading breaks every link to it silently: the compatibility page, which is the 1.0 promise, pointed at two README sections a rewrite had renamed. |
| `ClassVocabularyTests` | 3 | The classes the theme's selectors use are exactly the test's list, in both directions, and that list is exactly the 184 the README's class table publishes, its count included; and no class is one fixed value on its own control, which the property would say. | Class names are MudBlazor's ordinary words (`small`, `error`, `vertical`) and they collide with an app's own. An undeclared class is a collision nobody signed off on; a declared one nothing uses is a lie to adopters. |
| `LeakTests` | 1 | A page of controls the theme's helpers attach to - a filled button pressed, so its ripple is mid-fade, a field focused by Tab with the ring on, a select opened and closed, an overlay, a tooltip shown - is collected once it is taken out of the window. | A helper that keeps a control - a table, a static, an event, a pending timer - keeps its whole page, and nothing on screen shows it. A ripple's fade timer held its button for a second after the page went. |
| `GeneratedThemeTests` | 1 | `Button.axaml`, `FallbackBrushes.axaml` and the marked regions in other files are exactly what `ThemeColourGenerator` writes from the one list of eight colours, and the Dark and high contrast brushes of `Palette.axaml` and `Accents.axaml` are Light's, copied. | Hundreds of colour styles are generated so that no colour can differ from the others. Editing one block by hand fails the build. `FILI_REGENERATE=1` rewrites the files. |

### Controls: does each one look and behave as MudBlazor's does?

These template real controls, hover them with a real headless pointer move, focus them, select
them, and assert the brushes, sizes and visibility the theme produced - each value transcribed
from MudBlazor's SCSS or the component's parameter defaults.

| Class | Tests | What it covers |
|---|---|---|
| `ThemeCompositionTests` | 62 | The cross-cutting rules: Roboto loads with a face per weight, an app's own font reaches popups, button content keeps its contrast colour, the filled field keeps its top-only corners, the select floats its label only with a selection, validation shows the message rather than the exception type, keyboard focus lights the state layer and pointer focus does not and draws no focus rectangle, tree indent, drawer metrics, a dense numeric field's 20px spin column, also when turned dense once shown, the scroll bar as MudThemeProvider's 8px rail, and an indeterminate bar's moving length kept out of its rail's layout. |
| `ButtonMatrixTests` | 45 | `Button`: three variants × eight colours × three sizes, at rest and under a real pointer hover, plus contrast ratios. |
| `ButtonHeightTests` | 25 | MudButton's height, the label on a 1.75 line: 36.5 / 30.75 / 42.25px in every variant and beside an icon, the label centred on a start or end icon on a button, a chip and an extended FAB, split and drop-down buttons the same, and icon buttons, chips and FABs keeping their own, a small icon button 26px, 30 outlined or filled. |
| `ComponentClassTests` | 50 | Icon buttons, chips, alerts (MudAlert's 50px and 38 dense, its 24px icon), skeletons, the light divider, a divider with content (a line either side, or above and below) and `flat`, and that no raised control clips the shadow its template draws past its edge. |
| `BadgeTests` | 34 | `badge`: the pill, every `Origin` and `overlap` to the pixel, a wide badge centring on narrow content, the colours on the badge alone, `99+`, a null `Header`, `dot`, `bordered`, `icon`, elevation, and that only the pill takes the pointer. |
| `FabTests` | 31 | `fab`: 56px grey at elevation 6, lifting to 8 and 12 under a real pointer, sizes, colours, `outlined` and `text`, `extended`, the 24px icon and its gap, `flat` and disabled. |
| `AvatarTests` | 22 | `avatar`: sizes, the three variants and every colour, `rounded` and `square`, an elevation that is not clipped, and an `Image` covering the shape and clipped to it. |
| `ExpansionPanelTests` | 12 | MudExpansionPanels' options on an `Expander` - elevation 1 by default, the content growing open over .3s `ease-in-out` and not on load, revealed part way from either end and hidden once closed, `elevation0` keeping the surface, `CornerRadius` reaching the root, `dense`, `no-gutters`, each ExpandDirection keeping its own sides, and `flat` gone - plus every elevation level 0 to 25 as a class on a `Border`, an `Expander` and a `TabControl`, MudBlazor's soft level 25, and the `button` type class. |
| `ExpansionPanelsTests` | 21 | `expansion-panels` as MudExpansionPanels: closed panels as one shape ruled between, the shape and its shadow on each panel's root and the rule over it, so a middle panel keeps its shadow; an expanded panel 16px from its neighbours and rounded, with the panel before it unruled and both neighbours rounded on the facing side; no margin at the group's edges; closing, adding and removing panels; `square`; `no-outline`, written and generated; and an `Expander` outside a group unchanged. MultiExpansion: opening a panel closes the others, of panels written open the first stays, a binding on `IsExpanded` survives, `multi-expansion` opts out, and a panel outside the group is left open. An `ItemsControl`'s generated panels, and Expanders as its items, join as written ones do; in a virtualising panel the group's ends are its items' ends, and its panels follow their recycled containers. |
| `DataGridTests` | 30 | `DataGrid`: elevation 1, the 59px subtitle2 header row and 53px body2 rows, a checkbox in a cell at the table's compact size in each of the three sizes, and in a header and in its colour in every row of a checkbox column, no rule under the last row, `dense` and its 16px on the right of the last visible column as columns move and hide, tracked only in a dense grid, `striped`, `hover` replacing the stripe, the selection tint, `bordered` without header rules, `outlined`, `square`, the sort arrow, group rows, their glyph and a nested group's 48px-per-level indent with the rows left alone, and the edit box - which must still be based on the standard field, the one static link out of `Themes/Optional/DataGrid`; and `loading`, an indeterminate 4px bar in its own row under the header, info or the grid's colour class. |
| `OverlayTests` | 9 | `overlay` transparent and taking the pointer, `dark-background` and `light-background` in the palette's overlay colours, the content centred, the container's corners past a Panel and an app's own winning, a plain Border untouched, MudBlazor's .15s fade each time it shows, and the content's own alignment back when the class goes, with nothing left behind however often it toggles. |
| `PaperTests` | 4 | `paper` at MudPaper's default elevation 1 in text-primary, an elevation class replacing it, and `outlined` a line with no shadow. |
| `CardTests` | 8 | `card` at elevation 1, `outlined` and `square`, and the header, media, content and actions laid out to MudCard's metrics. |
| `GreyGroundTextTests` | 3 | The text on a default avatar and badge is text-primary in light and dark, and black in high contrast; `FiliAvatarBareTextColor`, the white 9.11's `text` avatar took, still resolves. |
| `TabsAndAppBarTests` | 37 | MudTabs' defaults, colours, `border` / `outlined` / `rounded` / `centered` / `hide-indicator`, that a bar's colour never reaches a nested `TabControl`, and the sliding indicator - starting at the old tab, on either axis, from wherever an interrupted slide had got to, resting at its own with MudBlazor's timing, not on first show, and not at all with `no-animation`; the app bar's gutters, `dense` and colours. |
| `ButtonGroupTests` | 10 | `button-group` across and down: the radius on the outer corners, the 1px overlap, a text button's line in its colour and a filled one's in lighten or divider with no resting shadow, a hidden or removed button leaving the group, and a plain StackPanel untouched. |
| `FlyoutPaddingTests` | 1 | A flyout leaves the padding to its content, as MudPopover does. |
| `SplitButtonMatrixTests` | 29 | `SplitButton` as MudButtonGroup, including the separator rule and the hit-testing of each half. |
| `FieldDetailTests` | 61 | Helper text, the error in its place, the counter, the line built only on a field or select with one of them and coming and going with them, `helper-on-focus`, `dense`, select variants, that filled and outlined fields pad their content, a start adornment floating the label, a multi-line field's label as far above its first line as a single-line field's is above its text, grown or sized by the app, and a single-line field's height left alone, a disabled field and select in text-disabled with a dotted line, the 300px drop-downs, the tooltip's weight, the template a select's closed box draws its selection with, nothing clipping an outlined label inside a control that wraps a field, such a control taking the outlined and filled variants, and every such control a text field's height in each variant. |
| `AutocompleteArrowTests` | 12 | MudAutocomplete's default end adornment: every `AutoCompleteBox` builds its own `icon` button in its field, 48px, its right edge 12px past the field's, action-default, not a Tab stop and raw to automation; no 8px before an autocomplete's end adornment in any variant, where a text field keeps it; a pointer click on an empty field opens the whole list and shows `FiliArrowDropUpGeometry`, and a second closes it; at an app's `MinimumPrefixLength` of 1 the arrow never says open over a closed list; text-disabled on a disabled field; `FiliArrowDropDownGeometry` in the field's resources changes the glyph and keeps the click; an app's own content or null replaces it, and clearing the value brings it back; the clear button 3px under the arrow's left edge; and the date picker's button raw to automation too. |
| `ClearableTests` | 10 | MudInput's `Clearable` as `clearable`: no button built without the class, nor on a disabled or read-only field until it is enabled; with it, a button only over text that is not blank, never on a disabled or read-only field; a click empties the field and hides it; a small icon button, 26px, that is not a Tab stop; 8px from the edge, or -3px before an end adornment, left of it; and an `AutoCompleteBox` and a `NumericUpDown` cleared by the button in their field. |
| `SliderMatrixTests` | 13 | `Slider` sizes and colours, the 30% rail, and the rings on hover and focus. |
| `RemainingOptionsTests` | 54 | Tab position, elevation and slider colour, striped progress, the progress text whole and centred over a thin bar, and start and end icon spacing on every host: buttons, split and drop-down buttons through the plain buttons in their templates, toggle items, chips, FABs, links, tabs and a text field's adornments, which keep 8px from the text and none when absent, a text one on the text line in every variant; a chip's avatar at each size; a bare icon at MudIcon's medium 24px; and an icon or avatar outside a host keeping its own size; and `check-mark`, a selected chip's check at the start icon's size in each size, in the start icon's place, and a selected toggle item's before its content at `.mud-toggle-item-check-icon`'s size and gaps, in the item's text colour. |
| `UncheckedColourTests` | 11 | `unchecked-{colour}` on a checkbox and a radio: the glyph and halo while not checked, the colour class once checked. |
| `InheritColourTests` | 13 | A type class with no colour of its own, a link's caption in the link's colour, `inherit` on a `TextBlock` over a colour class and following its surroundings; on a checkbox and a radio, the glyph in the surrounding colour with the grey action-default halo, `unchecked-inherit` only while unchecked, and disabled still grey; `adornment-{colour}` and `adornment-inherit` on a select's arrow, text-disabled when disabled. |
| `IconViewBoxTests` | 3 | A `PathIcon` draws its glyph in MudIcon's 24px viewBox, scaled with a size class and in an icon button, rather than stretching the glyph's bounds. |
| `NoLabelFieldTests` | 9 | A field with no `PlaceholderText` has no label's room: standard 32 / 29 dense, filled and outlined their own heights, a filled field's text 9px higher, and the room back once a label is set. |
| `PlaceholderFieldTests` | 7 | `placeholder`: the hint shows while empty and the label never, at .42; no label's room in every variant; the hint where the text goes, after a start adornment; and without the class `PlaceholderText` is still the label. |
| `EditableComboBoxTests` | 6 | `IsEditable`: typing reaches the select's `Text` in every variant, through a bare `PART_EditableTextBox` in the selected item's place with no label or rule of its own; typed text floats the label and focus on the input is the select's; the input is the one Tab stop, and a plain select keeps its content and its stop. | Avalonia looks the part up without complaint, so a template without it took focus and ignored every key, passing every look test. |
| `ScrollBarBehaviourTests` | 5 | A real click on the trough pages; `IsDeferredScrollingEnabled` holds the content during a real drag and applies it on release, and without it the content follows; the page buttons are transparent and not focusable; both orientations have the context menu. | Each was lost silently when the template dropped the part behind it. |
| `CalendarKeyboardTests` | 7 | The calendar takes focus and its days do not; real arrow keys put the focus ring on the day, month or year they reach, in the month, year and decade views, and in the date picker's popover; a popover opened without the keyboard draws no ring until a key is pressed, and one opened from the keyboard draws it at once. | Avalonia's calendar is not focusable and leaned on focusable days; these are not, so the keyboard never reached it, and the hand-written days dropped the base's marker of where it was. |
| `RestingLabelTests` | 8 | An empty standard text field's and select's label rests on the text line, dense too; filled and outlined ones rest centred in their box. | Centred in the field it hung 7px above the line its value is typed on, MudBlazor's being on it. |
| `ToggleSwitchDragTests` | 14 | The thumb rests flush with each end of the track in every size, its halo and ripple centred on it; a real drag moves it under the pointer and a full one turns the switch on, a short one leaves it off and back at the start, and a click still toggles; the focus target is the switch's pill, track and thumb, in every size. | A thumb slid by a transform kept the click and lost the drag: it stood still under the pointer, with nothing to say so. |
| `LongLabelTests` | 8 | A label longer than its field ends in an ellipsis inside the text column, resting or floated, standard, filled and outlined, with an end adornment; a select's, resting or above a selection, stops before its arrow; a short label is whole. | An untrimmed label ran past the field and under the clear button, an adornment or the arrow. |
| `DataGridHeaderFitTests` | 6 | A sortable column keeps its sort button; one that cannot sort, or a grid that cannot, has none, and the title takes the column less its padding; a narrow title ends in an ellipsis before the button; the scroll bars are their 8px rail wide. | A header kept 30px for a button that could never show, and the scroll bars a 12px column for an 8px rail. |
| `SliderHitAreaTests` | 6 | A real click 15px off the rail moves the thumb there, in every size and on a vertical slider; the band that takes it draws nothing, and the rail keeps its thickness. | At 2px, a click had to land on the line itself. |
| `ReducedMotionTests` | 13 | `FiliReducedMotion` on a window: its popup at full opacity from the first frame, no ripple on a press, an expansion panel open at once, a tab's indicator under the new tab at once, an overlay at full opacity, a striped bar's bands, a skeleton and a snackbar still while an indeterminate bar moves; no transition the theme declares running on one of every transitioned control, shown calm or calmed later, each back when motion returns, an app's own left alone, and every template transition marked `Motion.Reducible`; and motion on by default. |
| `FocusRingTests` | 21 | `FiliFocusRing`: in light, dark and high contrast a 2px text-primary stroke 2px outside the control the keyboard focuses, with a 2px white stroke filling the gap inside it; at least one has 3:1 contrast with page, surface and app-bar grounds; none after a click, in any variant; `False` turns it off in every variant; the token declared, and on, in every variant; the ring's corners each the control's own plus 4px, a square's 4, and the white stroke's 2px tighter; an app's brushes and a 3px thickness in a window's resources, the ring 5px out and its corners following, and a thickness changed while a control has focus moving its ring at once; a switch's ring a pill round the switch, its template's focus target, not its label; and a `FocusAdorner` set to null, by a style or on the control, leaving that control without the ring while one left unset takes it; a control the app templates itself, with a ControlTheme of its own, taking the ring; and the ring's brushes looked up from the control it frames, so a ring in a Dark scope in a Light app is Dark's and a brush in a container's resources colours the rings inside it. |
| `FlushFocusRingTests` | 11 | The first of a nav tree's rows, a plain tree's, a list's, a tab strip's and a bare scroller's buttons, focused by the keyboard flush with their viewport, keep the whole ring, as no edge they touch has anything scrolled past it; the three rows, and a `list-item` button away from every edge, take the ring inside their edge; a text box and a button tabbed to from below the viewport are brought into view ring and all. | A nav menu's first link drew only its bottom stroke, and a first tab or a button against a scroller's side lost a side too. |
| `ColouredHostTests` | 4 | A user control in a filled button, an app bar and a filled alert takes the host's text colour and size, as a plain TextBlock beside it does; a window still sets the body font, size and text-primary. |
| `BaselineTypographyTests` | 7 | `FiliFontSize` set in the application's resources sizes a window's text and a popup's, overlay or not; its default and the line and tracking keys equal body2's; `FiliLineHeight` and `FiliLetterSpacing` stay off unclassed text and reach an app's own style that reads them. |
| `LinkUnderlineTests` | 5 | MudLink's Underline on a string and on the app's own TextBlock alike: `underline` always, the default only under the pointer, `no-underline` never. |
| `ListItemButtonTests` | 9 | `list-item` on a Button: 48 / 36px rows, full width, the label in its own case, the 16px gutter and `no-gutters`, the row's hover tint. |
| `SnackbarOrderTests` | 5 | The newest snackbar at the bottom of the stack, anchored top or bottom, and at the top with `newest-on-top`. |
| `StaticChipTests` | 13 | `chip` on a `ContentControl`: the default chip at rest, nothing under the pointer (no focus, no hand, the same fill), every variant in every colour, the small and large sizes, and a `Button.chip` still clickable. |
| `SliderOptionsTests` | 8 | `filled`, tick dots - their count, size, colour and where the first and last sit - `value-label`, and a disabled slider's rail and thumb at .38 in their colour with a white ring, at each size. |
| `DropDownButtonMatrixTests` | 12 | `DropDownButton` as MudMenu's button activator. |
| `SelectionGlyphMatrixTests` | 13 | Checkbox and radio glyph colours and sizes, and the 48px halo round the glyph (44 small, 60 large). |
| `SwitchMatrixTests` | 15 | Toggle switch thumb and track colours and sizes, the thumb at elevation 1 in each size, and a switch stretched to its row centring its label with a checkbox's beside it. |
| `TextColourTests` | 9 | `TextBlock` colours, MudText's `Color`. |
| `ControlSizingTests` | 8 | The minimum sizes a control needs to exist when nothing stretches it - a number MudBlazor never has to give, because CSS sizes by container. |
| `ProgressColourTests` | 8 | `ProgressBar` colours. |
| `ProgressCircularTests` | 20 | `circular`: sizes, stroke, colours, the sweep, `rounded`, the indeterminate key frames and the centred value, which fits inside the ring in every size, shrunk only in the small one. |
| `SkeletonWaveTests` | 6 | `wave`: its timing, its two gradients, the band colour in every variant, and that it does not also pulse. |
| `RightToLeftTests` | 2 | Avalonia mirrors a subtree with one transform, so layout flips on its own; a checkmark must opt out and does. |
| `AppBarTests` | 3 | The app bar's text colour is inherited, so a select on the bar keeps text-primary in its popup instead of white on white; elevation 4 by default, and any elevation class beats it. |
| `ToggleItemTests` | 22 | `ToggleButton` as MudBlazor 9.11's MudToggleItem: the colour as text and filled once checked, in every colour and under a real pointer, `outlined`'s line in the colour, the sizes and their outlined padding, `default` as MudButton's grey, and disabled in either state. |
| `WrappedFieldTests` | 15 | The text field's classes, helper text and validation error reach the `TextBox` inside an `AutoCompleteBox` and a `NumericUpDown`, including a class set after the control is shown; and a `NumericUpDown`'s spin column sits inside the input box in each variant, on either side, the text 24px clear of it, 20px when dense, drawing MudNumericField's chevrons rather than the select's triangles. |
| `MenuTests` | 12 | A menu row is MudMenuItem's 48px body1, in a `MenuFlyout` and a nested submenu too; the icon column opens on every row of a list with an icon, on none of a list without, and follows an icon set later; and a long menu scrolls in its sheet; a checkable row (`ToggleType` CheckBox or Radio) shows a box or circle at its end, filled when checked, beside its icon, action-disabled when disabled. |
| `MenuHighlightTests` | 4 | A menu flyout opened by a click or from code, and a context menu opened by a right click, highlight no row, though Avalonia focuses and selects the first; one opened from the keyboard tints its focused row, and in either an arrow key moves the tint with the focus. A pointer-opened language menu had lit its first language beside the ticked one (found by an adopting app). |
| `PopoverOptionsTests` | 9 | MudPopover's options on a flyout, a menu flyout and a context menu: paper at elevation 8 with the default radius when no class is set; `elevation0` to `elevation25`; `square` with no radius; `flat` with no shadow at any level; `no-paper` with no surface, radius or shadow. |
| `NavMenuTests` | 24 | `nav` on a `TreeView` as MudNavMenu: the link's padding and text, the active link in primary or a colour, the 12% under the pointer, the indent by depth, group titles, a group opening on a click without becoming active, its arrow and `hide-icon`, `dense` / `rounded` / `bordered`, the link icon, a disabled link, and a long label wrapping rather than the menu scrolling sideways, in a string header or a panel one, a link in the drawer's text colour, every row the same height whatever its header holds, and a type class keeping its own line. |
| `ParityOptionsTests` | 62 | The options added for 1.0: body1 list and select rows, `subheader` and its `inset` and `no-gutters`, `dense` and `no-gutters` on a list or a row, a list's and a tree's selection colour, a list's following its class as it changes, a dense tree, every link colour, an alert's radius, `hide-icon`, a switch's unchecked colour, dense checkboxes and radios at every size, disabled ones in text-disabled, a dense menu, `no-underline`, `required` and `shrink-label` on a field and a select and passed through a wrapped field, a label over text in text-primary, the select's arrow turning up, `toolbar`, an icon's size and colour classes, a drawer's colour and its elevation on each side, and `drawer-header`. |
| `ToggleIconButtonTests` | 11 | `icon` on a `ToggleButton` as MudToggleIconButton: the round icon button, the colour class while checked and `unchecked-*` while not, filled and outlined, the second icon as ToggledIcon, small as 3px round a 20px icon, a plain `ToggleButton` still a toggle item, and no label line box in the toggle icon themes, class or not. |
| `SnackbarTests` | 11 | The notification card as MudSnackbarElement: each severity's icon, `normal`, the close button closing the card in the card's colour, `hide-icon` and `hide-close`, and the text and outlined variants. |
| `TooltipTests` | 27 | A `ToolTip` has no width of its own, and one built as the `Tip` keeps its classes: the default chip, every colour with its contrast text, and `arrow` docked on the side facing the target for each of the four placements and absent for `Pointer`. A tooltip on a side sits centred 10px off it, with or without the arrow; `Pointer` keeps Avalonia's 20px offset, an app's own offset wins, and a target moved back to `Pointer` gets it back. The text is centred on a 1.4em line. |
| `PopupFadeTests` | 5 | Every popup fades in, as MudPopover does: a select's list on its first and second open, a submenu, a flyout and a tooltip are part way in just after opening; and the fade is 0 to 1 over 251ms at CSS's `ease`, read from the style because the headless clock stalls an animation followed frame by frame. |
| `RippleTests` | 49 | MudBlazor's ripple: a press centres a circle twice the control's longer side on the pointer, in the text colour, rising to 0.1 - 0.2 on filled buttons, filled chips and coloured FABs, a selected chip as its swapped variant - with mudRipple.js's .5s growth, .1s rise and .4s fade, caught part way and read from its transitions; clipped to the control's size; gone once released, the clip with it, and no canvas in the layer before the first press; left button only; only the innermost control; a checkbox in its halo and not its label. Every MudBlazor ripple host has one - buttons by variant, split and drop-down buttons, list, select, menu, tree and nav rows, tabs and toggles, checkboxes, radios and switches in the glyph's colour - and a link, a panel header and a repeat button have none. Zero opacity in a region turns it off there; the opacities are the palette's in every variant. | A ripple is the first thing a MudBlazor user sees missing, and the one most easily drawn wrong: too strong, the wrong colour, spilling past a rounded corner, or rippling a list row under a button pressed inside it. |
| `MultiSelectionTests` | 18 | `multi-selection` on a list and a tree: the checkbox on each row, and none built in a plain list's or after the class goes, the two row templates alike but for it, checked with the selection, 8px into the gutter in a 48px row, no row marked selected, grey or the list's colour on both glyphs and the halo, disabled in text-disabled, the tree's 32 / 24px box. And Avalonia pinning `SelectionMode` locally once a selection model exists, the reason the class cannot set it. |
| `CustomisationTests` | 28 | Glyph keys set on one control replace its glyph and no other's (a checkbox, a select's arrow, the tab scroll chevrons drawn at their own size, a snackbar's icons set on its manager), the submenu arrow and `hide-icon`, 48 / 36px list and select rows, `dense-items`, `label-start` / `-top` / `-bottom` on all three toggles, the switch's thumb icon, drawn in its thumb less 2px a side at every size, and `thumb-*`, a disabled switch, a closed mini drawer's nav, and one button's hover and ripple turned off by keys in its own `Resources`. |
| `DatePickerTests` | 23 | A `CalendarDatePicker` is MudDatePicker: the standard field with the picker's classes and the `Event` icon button at its end, as tall as a text field of each variant with the icon on the text line; the popover's elevation 8, 100px primary toolbar and 310px calendar, the year and date fitting the toolbar, centred, on their own line heights; the year and the date in the case written, a long date shrunk to the 310px toolbar, each button changing the view; a 36px day, the selected one filled primary, today ringed in primary and the other months' days hidden; caption day names; the arrows' glyphs and metrics, transparent at rest and tinted under the pointer; subtitle months with the selected one h5 in primary; `clearable`'s button clearing the date at once; and a plain text field left as it was. | The pickers wore the forked Simple templates, which inside this theme's text field drew a label across the border and the calendar button outside the box. |
| `DrawerPageTests` | 10 | A closed compact `DrawerPage` is a mini drawer - text hidden, no indent, a 56px rail that does not scroll sideways - and a `CompactDrawerLength` the app sets wins. Its three pane toggles are MudIconButtons, open or closed: the icon toggle's theme, action-default, round, no fill under its template's `Background="Transparent"`, and the round hover tint. And the fix stays there: a plain checked toggle is still filled, and a `Background` an app sets beats the checked fill. |
| `TimePickerTests` | 26 | A `TimePicker` is MudTimePicker: the standard field with the picker's classes, `AutomationProperties.Name` as its label and the time as `HH:mm` or `hh:mm` with the period, "AM" and "PM" where the culture has none; the `AccessTime` icon button with MudIconButton's hover; a click or Enter on the read-only field opening it, and Alt+Down or F4 on either, an editable one committing its text first while plain Down opens nothing; `editable` taking a typed time, reverting text that is not one and clearing on empty; a text field's height in each variant, its icon centred on the box of a filled or outlined one; the 100px primary toolbar's 60px hour and minute following the columns before the time is accepted, the period not chosen at .54 and none on a 24-hour clock; the chosen row on a primary band; Close and Check icon buttons; the field stretching as the date picker's does, the popover hanging from the field's bottom-left, its paper flush with the field and 310px wide as the date picker's is, accepting committing the time and closing it. | The picker wore the forked Simple template: a button of grey blocks, nothing like the fields beside it. Then the popover opened far from the field: Avalonia's code moves its own popup to centre the chosen row, by an offset that came out infinite. The paper's elevation 8 shadow is not clipped by the presenter round it; and the empty popup Avalonia moves keeps a finite offset under the popover's 398px limit. |
| `CommandBarTests` | 8 | A `CommandBar` is MudToolBar: 64px with 24px gutters and no ground, 48 dense; each command a 48px MudIconButton with its label as the tooltip, or with `Right` a text button with a 20px icon and the label uppercase; `MoreVert` for the overflow, a MudMenu of 48px body1 rows as written, a row with no icon having no icon column; on an app bar the commands and the overflow button in its text colour; a checked toggle primary; the overflow scrolls up and down, as a menu does. | The bar wore the forked template: 68px tiles with 11px labels, and a menu with no surface of its own. |
| `TableViewTests` | 7 | A `TableView` is MudTable: surface at elevation 1, `outlined` a border and no shadow; subtitle2 headers over a table-lines rule; 16px cells with a rule under every row but the last; `dense` cells; `bordered` ruling between a row's cells and not the header; stripes on odd rows and a primary-hover selection. | Avalonia's newer table wore the forked template, unlike the data grid beside it. |
| `PageTests` | 15 | A `ContentPage` on the background; a `NavigationPage`'s bar as MudAppBar - the appbar colours, 24px gutters, 64px, elevation 4 or 0 with `HasShadow`, an h6 header, an edge-start `ArrowBack` icon button in the bar's colour, the page's commands and overflow button in that colour too; a `TabbedPage` as MudTabs, its selected tab in an app's own primary; a `Carousel` and a `CarouselPage` with MudCarousel's arrows and bullets, the arrows and bullets moving it, `arrows-top`, `arrows-bottom`, `bullets-top` and `bullets-center` placing them, the pips on the arrows' line whenever both share an edge, and `no-arrows` and `no-bullets`. | The page types and the carousel wore the forked templates; a navigation bar's overflow button stayed grey on the primary bar because a selector with no class loses to the icon button's own. |
| `TabScrollTests` | 23 | The tab bar's scroll buttons: none when the tabs fit, a bar's length per click and disabled at each end, the selected tab scrolled into view, a side bar scrolling down, a `TabStrip` too, and `centered` inside the scroller - a row that fits in the middle, one that overflows starting at the bar's start and reaching both ends. And `material-fixed-tabs`: fifteen tabs sharing a 600px bar in equal parts under the 160px minimum, with nothing to scroll; two filling it, `centered` or not; a side bar sharing its height; a `TabStrip` too. Selecting a tab scrolls only the bar, never the page round it; a disabled scroll button's arrow is action-disabled and an enabled one the bar's text, contrast text on every coloured bar; `always-show-scroll-buttons` keeps both buttons, disabled, while the tabs fit; and neither tab control clips its bar's shadow. |
| `PickerItemTests` | 2 | The date and time pickers' spinning items fit their 40px slots: their forked theme is based on Simple's list item, not the 48px themed one. |
| `TreeViewTests` | 3 | `hover` is opt-in, tints only the row under the pointer and not its branch, and leaves a selected row's tint alone. |
| `LinkInheritTests` | 1 | `HyperlinkButton.inherit` really takes the surrounding text colour. |

Several of these exist because the bug they pin actually shipped once: tabs and selects reached
by a descendant selector, a select with no error host, filled fields with no side padding because
a style lost a priority contest to a value written in the template. The test names say what was
wrong, so a failure reads as the sentence that broke.

## The pixel tests

Nine frames: the gallery's **sample screen**, **palette** and **custom styles** views, each in
**light**, **dark** and **high contrast**. Each is rendered by `GalleryFrames.Render`, the same
routine the gallery's `--capture` mode uses, and compared with `tst/.../Baselines/{view}-{variant}.png`.

Beside them, `MenuTogglePixelTests` renders checkable menu rows in each variant against
`menu-toggle-{variant}.png`: CheckBox and Radio, checked and unchecked, in a list with icons and one
without, and a disabled checked row. The rows are laid out in the window rather than in an open
menu, whose rows live in a popup a window capture does not draw. A checked row looking exactly
like an unchecked one was a defect no frame showed, since no gallery view has a checkable row.

`FocusRingClipPixelTests` scrolls a keyboard-focused button half under a title above its
`ScrollViewer`, in each variant, and reads the frame rather than a baseline: not one pixel over the
title may be anything but its flat ground, and the ring's outer stroke must still be where the
button's edge puts it inside the viewport. The ring sits outside its control, so the adorner layer
draws it unclipped, and a ring round a field scrolled under a dialog's title drew over the title.

`ListRowFocusRingPixelTests` opens a select, moves focus onto its first option as the arrow keys
or a gamepad do, and reads the frame, where the headless platform draws the popup in the window's
overlay layer: across each of the row's four edges the ring's outer stroke must show. The row is
flush with its list's viewport, and an outset ring clipped to it kept only its bottom stroke.

`FlushFocusRingTests` focuses, from the keyboard, the first of a nav tree's rows, a plain tree's,
a list's, a tab strip's and a column of buttons in a bare scroller, each flush with its viewport,
and checks that the ring's clip leaves the whole ring, and that the three rows take it inside. A
viewport edge nothing is scrolled past cut the ring all the same, and a nav menu's first link kept
only its bottom stroke. It also tabs to a text box and to a button below the viewport and checks
that the ring is brought into view whole: brought in only to its bounds, a field sat flush with
the lower edge and lost its ring's bottom stroke.

`FullWidthRowFocusRingPixelTests` focuses, from the keyboard, a list row, a `list-item` button
and a plain button, each as wide as its window, in each variant, and reads the frame: at the row's
middle its outer pixel on each side must be the ring's outer stroke. A ring outside a control
that spans the window ran off both its sides, and a full-width row showed only its top and bottom
strokes.

**Why they matter:** the unit tests check values, and values can all be right while the picture
is wrong - a part laid out on top of another, a mask on the wrong ground, a glyph clipped by
its container. The frames are also the review: a theme change arrives with the PNGs it changed,
so the diff in a pull request is a picture rather than a description.

Four things keep a frame reproducible, and each was learned from a failure:

- **Animations that never end are masked.** An indeterminate `ProgressBar` and a pulsing skeleton
  follow a wall-clock animation, so two runs of the same build differ there. Their rectangles
  are found from the live tree and left out of the comparison; everything else stays strict. A
  `no-animation` skeleton holds still and is compared like everything else.
- **One-shot animations are waited out.** The capture waits until the longest animation that
  starts on load (the snackbar's 0.45s enter) has finished, then measures the page again, since a
  transition that moves layout (an expanded panel's margin) changes its height.
- **The culture is pinned.** The palette view formats contrast ratios with the current culture,
  so baselines recorded on a pt-PT machine (`6,00:1`) failed on an en-US runner (`6.00:1`).
  Frames render under the invariant culture.
- **The frame is drawn in one pass.** The capture used to read the window's own rendered frame,
  which is the sum of every partial redraw since it opened - and how many there were depends on
  timing. On a loaded machine, and on CI's slower runners, the antialiased ends of a large slider's
  rail and knob and a large switch's track came out up to 36 levels off on about one run in three,
  failing a build and then a release. Drawing the whole tree with `RenderTargetBitmap` has no
  history: fifteen runs out of fifteen were identical under full load. To check a fix like this,
  run the pixel suite while every core is busy; an idle machine hides it.

Each channel of each pixel may differ by 1/255, as headroom for a Skia release rounding an edge
differently. That is the only slack, and it should stay that small: a pixel that keeps failing by
a few levels means a capture that is not deterministic, which is how this one was found.

What is deliberately **not** done: there is no budget of differing pixels. A budget wide enough
to absorb an animation is wide enough to hide a redrawn glyph anywhere in the frame. And the
baselines are Windows/Skia only - text rasterises differently on Linux, so off Windows the nine
frames skip, saying why, while the rest of the project runs; a second committed set per platform
is the answer if that is ever needed.

When a frame fails, the test prints how many pixels differ, by how much, and where, and writes
the rendered frame and a diff image (the baseline in grey, changed pixels in red, masked regions
in orange) to `FILI_PIXEL_DIFF_DIR`, or the system temp directory by default. A frame whose
*size* changed fails on that alone, before any pixel is compared: it writes the rendered frame
and no diff, deleting any diff an earlier run left there, so nothing in the folder can be
mistaken for this run's.

## In CI

Two workflows, in `.github/workflows/`.

### `build.yml` - every push and pull request to `master`

| Runner | Builds | Runs |
|---|---|---|
| `ubuntu-latest` | every project but the browser gallery, the benchmarks included, then publishes that | the unit, no-DataGrid and pixel tests, the frames skipping, the release notes check and the check of the published gallery |
| `windows-latest` | the three test projects, which reference every other project | the unit, no-DataGrid and pixel tests, the frames compared |

- **Linux** is there to catch a Windows-only assumption in a library other people will build on
  whatever they have, and to publish the browser gallery, which needs the `wasm-tools` workload.
  The publish is the gallery's only build, so Skia and HarfBuzz are linked into `dotnet.wasm`
  once a run. It runs the pixel project with its nine frames skipped, for the rasterisation
  reason above, so the gallery and docs audits run on both systems.
- **The published gallery is checked** by `tools/check-gallery-publish.cs`: the browser build is
  trimmed, and XAML loaded by its path is found by reflection, so trimming can strip it while
  every test, run untrimmed, passes. The script fails the run unless the gallery's compiled XAML
  loader and every docs example's path, and the theme's DataGrid styles, survive. Run it locally
  after `dotnet publish src/Fili.Theme.MudAvalonia.Gallery.Browser --configuration Release
  --output publish` with `dotnet run tools/check-gallery-publish.cs -- publish`.
- **The release notes are checked**: `tools/release-notes.cs` writes the notes the tag would get
  from `docs/versions/<Version>.md`, and fails if the page is missing, does not open with its
  version, has no `## What changed` list, or links to a file that does not exist. Run it locally with
  `dotnet run tools/release-notes.cs -- 0.26.0 v0.26.0 release-notes.md`.
- **The test counts are checked**: `tools/test-counts.cs --check` lists the tests as built and
  fails when a total or a class's count on this page is stale, or a class has no row. Locally,
  `dotnet run tools/test-counts.cs` rewrites the numbers that moved; a new class's row is written
  by hand.
- **The tools are C# file-based apps**, run by `dotnet run` with no project file, so the build
  needs nothing but the .NET SDK. The first run compiles in a few seconds and later runs reuse it.
  `tools/bump.cs`, `tools/bench.cs` and `tools/upstream.cs` are the maintainer's, run by hand
  ([Releasing](releasing.md)).
- **Every action is pinned to a commit**, its release in a comment, in both workflows: a tag can
  be moved to other code, a commit cannot ([Releasing](releasing.md) says how to raise one).
- **Windows** compares the pixel frames because the baselines were rendered there.
- Every run uploads the test results (`.trx`) as `test-results-{os}`. A failing pixel run also
  uploads **`pixel-diffs`**, the rendered frames and diff images, kept for 14 days - so a change
  can be judged from the run page instead of reproduced locally first.
- `fail-fast` is off, so one runner failing does not cancel the other's answer.
- **On a push to `master`**, the Linux leg uploads the published gallery and the `deploy` job
  puts it on GitHub Pages - only once both legs have passed, so a master that fails its tests
  keeps the site it had. Deploys run one at a time and are never cancelled halfway.
- Nothing in it packs. The token is read-only, save the deploy job's Pages permissions.

### `release.yml` - a `v*` tag

Before anything is published, it **reruns both suites on Windows**. A tag on a commit that does
not pass does not reach nuget.org - and a nuget.org version can never be replaced, only unlisted,
so this is the last check that matters. It then refuses a tag that differs from `<Version>`,
writes the release notes from the version's page (and stops if it has none), packs, with package
validation, pushes through trusted publishing and creates the GitHub release with those notes.

## Running them

```bash
dotnet test tst/Fili.Theme.MudAvalonia.UnitTests                     # everything, seconds
dotnet test tst/Fili.Theme.MudAvalonia.UnitTests --filter-class "*FieldDetailTests"
dotnet test tst/Fili.Theme.MudAvalonia.PixelTests                    # the nine frames, the audits
dotnet test tst/Fili.Theme.MudAvalonia.NoDataGridTests               # the theme without a DataGrid
```

```bash
# After changing ThemeColourGenerator: rewrite the generated files.
FILI_REGENERATE=1 dotnet test tst/Fili.Theme.MudAvalonia.UnitTests --filter-class "*GeneratedThemeTests"

# After an intended visual change: look at the diff first, then accept the new frames.
FILI_PIXEL_BASELINES=accept dotnet test tst/Fili.Theme.MudAvalonia.PixelTests
git restore $(git status --porcelain | grep png | grep -v "<the frames you meant to change>" | cut -c4-)
```

```bash
# Before and after a change to what a style costs, on the same machine, idle: HEAD from a clean
# export against the working tree, alternated, as the table below takes it.
dotnet run tools/bench.cs                               # --filter "*BuildScreen*", --against <ref>, --rounds <n>
# The benchmark alone:
dotnet run -c Release --project tst/Fili.Theme.MudAvalonia.Benchmarks -- --filter "*"
```

The benchmark runs in process, on its own headless session, and writes its tables to
`BenchmarkDotNet.Artifacts/`. A style-cost change keeps only what its timings show - fewer style
instances has built slower before - and puts both tables in the change; one that moves the
instance count moves `StyleCostTests.StyleInstanceCeiling` with it. Measured on 2026-11-04, 0.33.0
and the change after it (`ApplicationVariantBrushes`) one after the other, read as the ratio
rather than the times: the switch on a busy machine, the build on an idle one, as the mean of two
alternated runs each:

| Method | Theme | 0.33.0 | After | Allocated, 0.33.0 | Allocated, after |
|---|---|---:|---:|---:|---:|
| BuildScreen | Base | 418 ms | 419 ms | 123 MB | 123 MB |
| BuildScreen | Fili | 1,289 ms | 1,312 ms | 247 MB | 247 MB |
| SwitchVariant | Base | 77 ms | 30 ms | 9.3 MB | 1.3 MB |
| SwitchVariant | Fili | 135 ms | 80 ms | 9.9 MB | 0.7 MB |

Since 0.32.0 every variant has brushes of its own, and a switch handed every control new ones;
with the application's variant answered by brushes that follow it, a switch recolours them again,
and allocates what 0.31.0 did. Building costs what it did: the theme's 23 ms is less than one
run's error, about 25 ms.

The text avatar's nine colour styles (MudBlazor 9.12, `Border.avatar.text.*`), timed the same way,
two alternated runs against 1.0.0-rc.2's first commit: the theme's build 1,365 ms before and
1,394 ms after, within one run's error of about 27 ms, and 247.1 MB allocated before, 247.5 after.

Accepting rewrites every frame, so restore the ones the change should not have touched, then run
the suite twice more: a frame that differs between two runs of the same build is an animation
that needs masking, not a baseline to accept. PowerShell sets the variables with
`$env:FILI_REGENERATE = "1"` and `$env:FILI_PIXEL_BASELINES = "accept"`.

## When you change the theme

| Change | Test that must change with it |
|---|---|
| a new token | an entry in `ResourceResolutionTests` and in `HighContrastTests`, with a high-contrast value that differs from dark; its line in `published-keys.md`, and `published-baseline.txt` with `FILI_REGENERATE=1` |
| a transition in a template or a style | `theme:Motion.Reducible="True"` on the element that holds it (`ReducedMotionTests`), and the control in `EveryTransitionedControl` if it is a new one |
| a new colour shade | `PaletteDerivationTests` checks it against `MudColorPort` |
| a new class | `ClassVocabularyTests`, the README's class table, and `published-baseline.txt` with `FILI_REGENERATE=1` |
| a colour rule on a control | the generator, never a hand edit; then `FILI_REGENERATE=1` |
| a new control theme | its key and target type in `StandaloneReadinessTests` |
| a new top-level style, or a selector change | `StyleCostTests.StyleInstanceCeiling` if the benchmark screen's count moves, with the benchmark's tables before and after |
| anything visible | the pixel baselines, reviewed and accepted in the same commit |

Every test body runs inside `UiThread.RunAsync`. Constructing almost any Avalonia object from the
test thread throws, and doing it once poisons the shared headless session, so every later test
in the run fails too - a missing wrapper fails the suite, not just its own test.
