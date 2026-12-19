# Stone Fireplace & Chimney for the modular Small Cabin: design

Date: 2026-12-19. Status: **approved by Mike 2026-12-19** ("yes, go with A"); **built 2026-12-19** (EditMode tests pass; awaiting Mike's playtest). Decisions marked *(Mike)* are his; everything else is Claude's call, for Mike to correct.

**Changed while building:**
- With the Hammer, R on the fireplace's fire takes out its fitted pieces first (as at the old hearth), then takes the fireplace down.
- Mike's model was a corner fireplace, with its opening wrapping onto one side. Its solid half is mirrored, so the opening is centred and both sides are solid.
- The fire burns in the stone firebox, 0.4 m outside the wall's inside face, seen through the wall's opening.
- The Build tab's ghost is the two fireplace pieces themselves.

## Why

The modular Small Cabin was designed (2026-12-11) with an optional "Fireplace & Chimney" add-on that was never built. Mike's order for the cabin is *(Mike)*: wood stove (built 2026-12-18), **then the stone fireplace**, then shutters and flower boxes, then the porch. His concept picture (`mod_cabin_full.jpg`) shows a stone chimney standing outside the right gable end.

## What exists already

- **Mike's models:** `mod_fireplace` (a stone fireplace with its stack and a chimney cap) and `mod_roof_chimney` (a roof panel with a chimney opening; not used by this design).
- **Blueprints** (`BuildingBlueprint`, `BlueprintRules`, `SmallCabinBlueprint`): every piece has its own materials and Hammer blows. Pieces can be marked `optional`; today an optional piece never shows until it is built, so nothing can start one. The blueprint is read from `Resources/Blueprints/SmallCabin.asset` when it exists (it does).
- **Fires:** `FireManager.BuildFurnished` makes a fire with no stone ring. The open-hearth pieces (Fire Back, Cooking Crane, Damper & Fire Screen) fit the old cabin's hearth (`HearthRules.Host.Hearth`).
- **The cabin's right wall** is three 1.5 m sections: log, **window**, log. Its gable has no window.

## Goals

- **Outside, like the concept picture** *(Mike, option A)*: a stone fireplace and chimney against the outside of the right gable end, centred on the right wall. The middle (window) section of that wall becomes a log section with the fireplace opening, so the fire is seen and used from inside.
- **Built, not bought** *(Mike)*: started from the Build tab on a finished modular cabin, then stocked and hammered like the cabin's walls, in two pieces:
  - **Hearth & Firebox**: about 8 Stone and 3 Clay *(Mike, "about")*.
  - **Chimney**: about 8 Stone and 2 Clay *(Mike, "about")*. It opens once the Hearth & Firebox is built.
- **An open-hearth fire** *(Mike)*: R adds Firewood, E lights it, it warms you near it and keeps you warm asleep. The Fire Back, Cooking Crane and Damper & Fire Screen fit it.
- **With the stove** *(Mike)*: a cabin can have both the Wood Stove and the fireplace.
- **Taking it down** *(Mike)*: with the Hammer and the fire out, it comes down and gives back most of its stone. Dismantling the cabin takes it down first.

## Non-goals

- A fireplace inside the cabin, or the chimney through the roof (option B; `mod_roof_chimney` stays unused).
- Fireplaces for other buildings, or a second fireplace on one cabin.
- Fitting the Wood Stove into the fireplace (the cabin has its own stove spot).
- Changing the cabin's walls while it is going up: the swap happens only when the fireplace is built.

## Anti-goals

- Nothing is lost: what was stocked comes back whole, the fire's pieces and any pot come back whole, and unburnt Firewood and Ash come back as for the stove.
- No second fire system: it is the existing fire, furnished.
- A cabin saved before this change loads and works unchanged, and can then have a fireplace added.

## Approaches considered

- **A. Outside, against the right gable end (chosen by Mike).** No floor space taken in a 6 x 4.5 m room that already holds a bed, a table and the stove. It matches the concept picture. It costs the right wall's window, and needs a new wall section with the opening.
- B. Inside against the right wall, chimney through the roof with `mod_roof_chimney`. Simpler art, keeps the window, takes about 1.2 x 0.9 m of the room.
- (How to build it) A new kind of placed building next to the cabin, or the stove's "house fitting" pattern. Rejected: the fireplace is built from stone on site, piece by piece, which is what the blueprint already does. The design makes the blueprint's optional pieces work instead.

## The design

- **Add-on pieces in the cabin's blueprint.** Two optional pieces, both belonging to the add-on "fireplace", in order:
  - `fireplace_hearth` "Hearth & Firebox": 8 Stone, 3 Clay, three times a wall's Hammer blows. Its art is the fireplace log wall section (with the opening) plus the stone firebox mass outside it. Once built, it **replaces** `wall_right_1` (the window section), which is then not drawn.
  - `fireplace_chimney` "Chimney": 8 Stone, 2 Clay, three times a wall's blows. The stone stack from the firebox's shoulders up past the gable, topped by Mike's chimney cap.
  - Both blueprint sources get them: `SmallCabinBlueprint.Default()` and the saved asset (pieces appended; Mike's tuned values elsewhere in the asset stay).
- **Starting it (Build tab, Home and Shelter: "Fireplace & Chimney", "Lay Out").** It snaps to the outside of the right gable end of the finished modular cabin you are in or aiming at. No materials and no Hammer to lay it out. It is refused with a reason if the cabin isn't finished, already has the fireplace laid out or built, or something stands where the chimney goes. Laying it out shows the two pieces as ghosts on the cabin; from then on they work like the cabin's pieces did while it went up (R stores what you carry, E takes it back until the Hammer starts, the Hammer builds a stocked piece).
- **Cancelling.** With the Hammer, E on an add-on ghost with nothing to take back offers (press again to confirm) to cancel the fireplace: what is stocked comes back whole, and half of a built Hearth & Firebox's materials (the blueprint's rule). The window wall comes back.
- **When the Chimney is built** the fireplace is done: a furnished fire appears in the firebox, just behind the inside face of the right wall, facing into the room. "Fireplace built - feed it with R and light it with E."
- **The fire** is a new kind of host, `HearthRules.Host.Fireplace`: the Fire Back, Cooking Crane and Damper & Fire Screen fit it; the Wood Stove and the Stone Fire Ring don't. Warmth and the warm night come from the existing fire rules. Smoke rises from the chimney top while it is lit.
- **Taking it down.** With the Hammer, R on the fireplace's fire: "Take down the fireplace (put the fire out first)" while lit, otherwise "Take down the fireplace (gives back half its stone)". It returns the fire's pieces, any pot, unburnt Firewood and Ash (as the stove does), plus half the Stone and Clay of both pieces, and the window wall comes back.
- **Dismantling the cabin** takes the fireplace down first, the same way, and refuses while it is lit: "Can't dismantle the Small Cabin - let the fireplace burn out first."
- **Art:** Mike's `mod_fireplace`, cleaned up and slimmed, split at the shoulders into the firebox mass and the stack. The stack is lengthened so its top stands about 0.6 m above the ridge (the real rule: 2 ft above anything within 10 ft). The wall section is the side log wall with an opening about 0.9 m wide and 0.75 m tall at floor level. Prefabs `Resources/Art/Modular/mod_fireplace_hearth` and `mod_fireplace_chimney`, and a Build icon. Art_Checklist updated.

## Left to the builder

- The exact firebox depth, the fire's spot and the opening's size, read from the modular cabin's wall and floor heights.
- Where the add-on's "laid out" mark is saved (a list on the cabin's saved state), and that a save without it reads as "none".
- How the Build tab's ghost snaps (the house fittings' spot rules, with the fireplace's own spot group).
- The exact smoke placement.

## Open for Mike

- The costs (8+3, 8+2) and the blows (three times a wall's) are starting values he can tune in the blueprint asset.
