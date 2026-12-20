# Hint visuals

The new hints use dark umber panels, parchment-colored text and antique-gold rims. A slightly rounded frame and a short shadow give the panel a visible edge on both the gold shop background and the painted map. The game font and its locale-specific substitutions carry over, with a one-pixel text outline inside the panel. The text and fill color pairs have a nominal contrast ratio of at least 8.8:1.

| Hint | Appearance |
| --- | --- |
| Priority | Gold type, warm brown fill and a brighter, thicker top edge. The existing two stars identify priority in monochrome. |
| In build | Parchment type, bronze rim and the existing single star. |
| Off build | Warm grey type and a subdued rim. The localized off-build wording identifies the tier. |
| Neutral | Parchment type and a quiet bronze rim for copies-only badges and archetype hints before a build emerges. |
| Map | A roomier parchment-on-umber panel with a gold rim. Route totals and room details have separate spacing when both are available. |

## Before and after

| Location | Before | After |
| --- | --- | --- |
| Card rewards | Outlined text floats under each card. The recommendation and deck count share one label and color. | A centered badge sits beneath the card. The deck count uses a smaller second row when a recommendation is present. The badge is at most 280 local pixels wide. Long recommendations drop from 22 to 20 local pixels before wrapping. |
| Shop cards | Outlined text sits under the price, with its horizontal offset calculated from local width in global coordinates. | The same badge follows the bottom center of the price in the item's local coordinates, so the gap and centering survive the hover scale. |
| Map | Several cream lines float above the point and can extend off the visible map. | A left-aligned panel wraps at 510 local pixels. It follows the point as the map scrolls, shifts inward at the viewport edges, and moves below the point when there is room there and the space above is too short. |

`UiStyle.AddBadge` builds the panel, its labels and their spacing. Both card surfaces use the same mapping from recommendation tier to panel style. Reward hints stay attached to their pooled holders and are removed when the holders return to the pool. Shop and map hints follow their respective hover or focus lifetimes. Every control in the hint ignores mouse input.

Godot draws the frames and shadows using `StyleBoxFlat`. The colors, margins and corner radii are defined in C#. The stars come from existing localization strings. The DLL contains the full visual change and works with the existing packed resources.

## Further work, ranked by value

1. **HP forecast and enemy damage.** Give lethal warnings a shape or icon and a compact backplate. Check overlaps with health bars, intents and multiplayer overlays before adding backgrounds to routine numbers.
2. **Draw pile.** Use the warmer border and type hierarchy in the existing panel. Check readability in a large deck where font size already shrinks to fit the available height.
3. **Relic hints and the upgrade screen.** Use a compact chip beside standalone relics and a framed strip for upgrade picks. Check native hover tips and controller prompts for space before reusing the style on event option titles.
4. **Play-count badges.** Try a tiny gold-backed multiplier and check the full fan of cards while raising a hovered card.

## In-game visual checks

Check the longest localized reward badges next to the reward buttons, shop hover and price changes in both rows, and map tooltips near the viewport edges while scrolling with mouse and controller. The game was kept closed during implementation.
