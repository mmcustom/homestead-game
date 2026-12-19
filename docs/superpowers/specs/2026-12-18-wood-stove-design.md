# Wood Stove for the modular Small Cabin: design

Date: 2026-12-18. Status: **approved by Mike 2026-12-18** ("sounds good, go ahead"); **built 2026-12-18** (EditMode tests pass; awaiting Mike's playtest). Changed while building: the fire already draws a fitted stove, so the stove's own art is only its stovepipe (aiming goes to the fire), and Mike's stove replaces the old placeholder stove art everywhere. The tip is shorter, to fit the 80-character limit. Decisions marked *(Mike)* are his; everything else is Claude's call, for Mike to correct.

## Why

The modular Small Cabin has no fire inside. The old cabin came with an open hearth. In the modular design, the cabin's fire was moved into a later "Fireplace & Chimney" piece, so today the new cabin is heated only by the propane or electric heater on its left wall. Mike's order for the cabin is *(Mike)*: **wood stove, then the stone fireplace, then shutters and flower boxes, then the porch.** This doc is the wood stove.

## What exists already

- **The Wood Stove item** (`cabin_stove`, `HearthRules`, slice H1): $780 at the Trading Post. Today it fits only the old cabin's open hearth (R with the stove in the pack). It burns half the wood for the same warmth, and a pot sits on its top with no tripod.
- **The fire system** (`FireManager`, `Campfire`): feeding, lighting, burn hours, warmth near it, cooking on top, the night burn and sleep all work for any fire. The old cabin's hearth is a furnished campfire (`FireManager.BuildFurnished`) with fitted hearth pieces saved as bits (`CampfireState.upgrades`).
- **House fittings** (`WoodManager.IsHouseFitting`, `SpotGroup`): the cabin's heaters go in a fixed spot from the Build tab (`CabinHeat.ModularSpotLocal`, left wall).
- **Mike's stove model:** the cast-iron box stove with a pipe in `mod_interior_furniture1` (the same model the Rough Log Bed came from).

## Goals

- A finished modular cabin can have a **wood-burning fire inside**: the Wood Stove, in a **fixed spot on the back wall** *(Mike approved)*, with its stovepipe going up through the back roof slope.
- It is a **normal fire with the stove fitted**:
  - R feeds Firewood, E lights it.
  - It warms you near it and burns half the wood, so a full load lasts the night.
  - A pot or kettle sits on top.
- **Art:** Mike's stove from `mod_interior_furniture1`, cleaned up the way the bed was, plus a stovepipe and roof collar Claude models.

## Non-goals

- The stone fireplace and chimney (next, its own design).
- Free placement anywhere in the cabin.
- A stove in the old cabin: it keeps its open hearth, which the stove item still fits.
- A stove in other buildings: greenhouses have their own stove (slice G4).
- Making the stove at a bench: it stays a store item.

## Anti-goals

- The stove never blocks the furniture rules: its spot is against the wall, away from the door, and it keeps the room's clear path.
- Nothing is lost: taking the stove out returns it whole, with the unburnt Firewood and any vessel on it.
- No second, separate fire system: it is the existing fire with the existing Stove piece.

## Approaches considered

- **A. A fixed stove spot, as a house fitting (chosen).** The stove is installed from the Build tab into the cabin's stove spot, like the heaters. Installing it creates a furnished fire at the spot with the Stove piece already fitted. The pipe goes up through the back roof slope above it. It always looks right and reuses the fire system whole.
- B. Free placement, like the furniture. More freedom, but the pipe must pierce the roof wherever the stove lands, which looks wrong near the ridge or the eaves, and the stove crowds the bed.
- C. A blueprint piece on the cabin site, hammered in like the walls. That suits the stone fireplace (built of stone, on site), not a bought cast-iron stove.

## The design

- **Where:** inside a finished modular cabin, against the back wall (the cabin's +Z), right of centre, facing into the room. The heater stays on the left wall and the stone fireplace will take the right gable end later. One stove per cabin.
- **Installing:**
  - On the Build tab (Home and Shelter), "Wood Stove" shows "Set Up" when you carry a Wood Stove. No Hammer is needed.
  - Its ghost snaps to the stove spot of the cabin you are in or aiming at; anywhere else it is red, with the reason.
  - Setting it up takes the stove from your pack.
  - It is a new placed kind (`PileKind.CabinWoodStove`, appended) whose view draws the stove art and the stovepipe up through the roof.
  - Installing creates a furnished fire at the firebox with the Stove piece fitted (`HearthRules.Piece.Stove`): unlit and unfuelled.
- **Using it:** everything a fire does today. R adds Firewood, E lights it (Flint and Steel, Bow Drill or matches), F and G as at a campfire, a pot or kettle on top. It burns half the wood (`HearthRules.BurnFactor`), and the cabin's warmth comes through the existing warmth-near-a-fire and sleep rules.
- **Taking it out:** with the Hammer, fire out: E (or R, as for the hearth pieces) takes the stove out whole. The fire goes with it, and its unburnt Firewood, Ash and any vessel come back as `FireManager`'s refund already does. A lit stove can't be taken out ("Let the fire burn out first").
- **Dismantling the cabin** takes the stove out first, the same way.
- **Old cabin:** unchanged. The Wood Stove item still fits its open hearth with R.
- **Store, items, recipes:** no change. The KnowHow tip becomes "Set it up in a modular cabin's stove spot from Build, or fit it to an old cabin's hearth with R. Half the wood; a pot sits on top." (It also fixes today's typo, "out hearth".)
- **Art:**
  - Mike's stove is extracted from `mod_interior_furniture1`, stood level, scaled to a real small box stove (about 0.55 m wide, 0.75 m deep, 0.75 m tall to the top plate) and slimmed.
  - Claude models a black stovepipe from the stove's collar to the roof, with a roof collar, a section above the roof and a cap.
  - Prefab `Resources/Art/structure_cabinwoodstove`, with its item icon and Build icon. Art_Checklist updated.

## Left to the builder

- The exact stove spot and the pipe's height, read from the modular cabin's roof (`ROOF_Z0`, `ROOF_PITCH` in the Blender roof script and the cabin layout).
- Whether the furnished fire is found again by its spot (as the old hearth is) or by the fitting's id.
- The ghost's snapping rules (the heater fittings' rules, applied to the stove's own spot group).

## Open for Mike

- The spot (back wall, right of centre) is Claude's pick. The fireplace later takes the right gable end.
