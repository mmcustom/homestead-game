# Step Ladders: design

Date: 2026-12-12. Status: **approved by Mike 2026-12-12; built 2026-12-12, awaiting Mike's playtest**; plan in `docs/superpowers/plans/2026-12-12-step-ladders.md`. Decisions marked *(Mike)* are his; everything else is Claude's call, for Mike to correct.

## Why

While playtesting the modular Small Cabin (2026-12-12), Mike could not reach the gables, roof and trim. The player reaches 2.5 m from eyes 1.65 m above the feet, about 3.5–4 m above the cabin floor, but the high pieces go up to 4.8 m. Mike wants real step ladders, so getting up high feels like homestead work rather than a reach cheat, and works for any tall building later (the barn, bigger cabins).

## Goals

- Wooden step ladders in three sizes: **6, 8 and 10 ft** *(Mike)*.
- **Crafted, and also sold** at the Trading Post *(Mike)*.
- The player **sets a ladder up, climbs it, and works from the top**, reaching everything a little higher: stocking and hammering cabin pieces, and anything else aimed at *(Mike chose "set up and climb", A)*.
- **Climbing is a "step on"**: E puts the player on the standing step in one move; walking is locked up there, looking and tools are free *(Mike chose A)*.

## Non-goals

- **Fiberglass ladders** *(Mike: hold off for now)*. When they come they are look-only: same sizes and rules, more expensive, store only *(Mike)*.
- Climbing rung by rung, leaning extension ladders, the cabin's interior loft ladder (mod_ladder, a separate later add-on).
- A Journal know-how entry (the item's help line says how to use it).

## Anti-goals

- **A ladder never punishes the player**: no falling, no injury, no wobble (the game is a homestead tycoon, not a survival game).
- **Never stuck**: getting on and off always works, on any ground, inside or outside a building.
- **A ladder never blocks the work it is for**: it stands right against walls and inside the cabin, and while you are on it your aim passes through the ladder itself to what is behind it.

## Approaches considered (for climbing)

- **A. Step on (chosen by Mike).** E moves the player onto the ladder's standing step; walking locked, looking and tools free; Space or E gets down beside it. Reliable on any ground and quick to build; no rung-by-rung climbing.
- B. Walk up real treads with the movement keys. More physical, but the first-person controller is not made for steep, narrow treads: getting stuck, sliding off, stepping off the top.
- C. Reach only: no climbing, standing near a ladder extends reach. Cheapest, but not what Mike wants.

## The design

### Items (Claude's numbers)
| Item | Weight | Craft (Craft tab) | Trading Post |
|---|---|---|---|
| Step Ladder (6 ft) | 6 kg | 3 Lumber + 1 Box of Nails | $70 (buys back at $28) |
| Step Ladder (8 ft) | 8 kg | 4 Lumber + 1 Box of Nails | $80 (buys back at $32) |
| Step Ladder (10 ft) | 11 kg | 5 Lumber + 2 Boxes of Nails | $130 (buys back at $52) |

Store prices sit a little above the materials (Lumber $8, a Box of Nails $40; as built, the 6 ft and 10 ft were raised from $60 and $110, which were under the cost of their materials), and the store buys a ladder back at two-fifths of its price. Made at the Craft tab, not the Workshop bench: the bench only takes logs, branches and cordage, and the Craft tab already draws Lumber and Nails from the pack or a Pole Barn, as the Tripod does. Light enough to carry, no delivery needed.

### Setting up
- In the Build tab (Home and Shelter, as built), a ladder you carry shows **Set Up**; a green/red placement ghost of the ladder follows your aim; the mouse wheel turns it; left click stands it there, taking it from your pack.
- Each size is its own placed kind (new `PileKind` values appended at the end of the enum; position and facing are saved like every other placed thing; no new saved fields).
- **Where it can stand:** any fairly flat, upward-facing surface: the ground, the cabin floor or footing, a porch later. Its own footprint (about 0.7 × 0.9 m) must be clear and its feet no more than about 0.3 m apart in height; it stands at its highest foot, whatever was aimed at (found in Play Mode: aimed at a footing beam, a ladder would otherwise have floated on it). It is **exempt from the spacing rules** that keep piles and buildings apart, so it can stand right against a wall or inside the cabin. It cannot stand on a see-through ghost piece of a building site (only on what is built, or on the ground).

### Climbing
- Aiming at a standing ladder: **[E] Climb the ladder**.
- E places the player on the **standing step**: about **1.2 m** up on the 6 ft, **1.8 m** on the 8 ft, **2.4 m** on the 10 ft (about 2 ft below the top, the highest step you may stand on), facing the ladder (toward its rear legs: set it up with its back to a wall to face the wall).
- Up there: no walking, sprinting, crouching or jumping; mouse look and everything in your hands work as normal, with the usual 2.5 m reach measured from your raised eyes. Aiming ignores the ladder you are on.
- **Getting down:** Space (jump), or E with nothing in sight (the aim looks past your own ladder, so "E on the ladder" became E on nothing), puts you back on the ground at the spot you climbed from (or beside the ladder if that spot is now blocked). Stepping on shows the message **On the ladder. Space climbs down.**
- Sleeping, waiting, loading, or the ladder being taken away puts you down first.
- **Saving while up a ladder** saves you standing beside it (no new saved fields).

### Taking it down
- With the Hammer in hand, aiming at a ladder nobody is on: **[E] Pick up the ladder**. It comes back whole, into your pack (or on the ground beside it if the pack is full).

### Art
- A wooden A-frame step ladder modelled in Blender for each height (two rails, flat treads, rear brace legs, a top cap and spreader bars), weathered like the cabin's wood, under `Art/Blender_Work/step_ladder/`, as prefabs `Resources/Art/structure_step_ladder_6ft / _8ft / _10ft` and item icons (as built: the cabin floor's sawn-plank wood, steel spreaders). Art_Checklist updated as we go.

## Where it touches the game
- Items and prices: the item data, `MarketCatalog`, `Ledger` (building materials), and the Craft tab recipes (`Crafting.cs`).
- Placing: `PlacementMode` / `PlacementGhost` (the Tripod's "Set Up" pattern), `WoodManager` (new kinds, the placement rules and the spacing exemption, Hammer pick-up).
- Climbing: `PlayerController` (an on-ladder state: position, locked movement, raised eyes, get off), the interaction prompt, and the aim raycast ignoring the ladder you are on.
- Sleep, wait and save: get off the ladder first.

## Left to the builder
- The exact standing heights per model, once the treads are modelled.
- ~~How long each ladder takes to make at the bench~~ (made at the Craft tab instead, like the Tripod).
- How the "get down" spot is checked for room (a capsule check is enough).

## Open for Mike
- The prices and recipes in the table are Claude's guesses.
