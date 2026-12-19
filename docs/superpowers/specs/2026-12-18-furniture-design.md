# Furniture: design

Date: 2026-12-18. Status: **approved by Mike 2026-12-18** ("it all sounds good, go ahead"); **built 2026-12-18** (EditMode tests pass; awaiting Mike's playtest). Changed while building: the beds are doubles, 1.4 m wide, because the Rough Log Bed is Mike's own log bed from mod_interior_furniture1 at its own proportions; beds and seats share one view (FurnitureView) and a table is drawn by the stores' WoodPile. Decisions marked *(Mike)* are his; everything else is Claude's call, for Mike to correct.

## Why

The modular Small Cabin is finished and playtested, and Mike wanted it big enough for a bed and furnishings once built. Today the Workshop already makes a Rough Stool, Chair, Table and End Table, but they are only items: nothing can be set down. There is no bed; sleeping in the cabin works by aiming at the cabin.

## Goals

- **Free placement** of furniture *(Mike)*: set a piece down where you aim, turn it with the mouse wheel, on the ground or any built floor, inside or out, in this cabin and any future building.
- **Three bed tiers now** *(Mike)*: Rough Log Bed, Mattress Bed, Store-bought Bed.
- A bed *(Mike, all three)*: gives **better rest**, you **sleep by aiming at the bed**, and it **sets where you wake** after a collapse.
- **Chairs and stools seat you** *(Mike)*.
- **Tables and end tables hold items** *(Mike)*.
- Art: **some of Mike's, some Claude's** *(Mike)*: Claude models the beds in Blender; placed stools, chairs and tables reuse their existing item art; Mike's `mod_interior_furniture1` model is looked at and used where it fits.

## Non-goals

- Pillows and blankets as separate looks, rocking chairs, sofas, dressers, wardrobes.
- Moving a piece without picking it up first.
- Sitting at a table to eat or craft.

## Anti-goals

- Furniture never blocks the cabin's work: it can't stand on a see-through ghost piece, and it can't be set where it would trap the player.
- **Never stuck**: sitting down and getting up always work, as climbing a ladder does.
- A bed never makes sleeping worse than the cabin alone: bed rest adds to the shelter's own.

## Approaches considered

- **A. One shared "set-up item" system (chosen).** The step ladders already are "an item you carry, set up from the Build tab, picked back up whole with the Hammer". Generalise that into a small table of set-up kinds (item id, art, footprint, what E does), move the ladders onto it, and add the furniture. One set of placement and pick-up rules for every piece.
- B. Separate code per piece, copying the ladder pattern five more times. Quicker for the first piece, five copies of the same rules to keep in step.
- C. Fixed slots in the cabin, like the Kitchen add-ons. Simple, but not the free placement Mike chose.

## The design

### Placing and picking up (all set-up kinds)

- In the Build tab (Home and Shelter), each piece you carry shows **Set Up**; a green/red ghost of it follows your aim; the mouse wheel turns it; left click sets it down, taking the item from your pack.
- Where it can stand: the ladder rules, shared. An upward surface, the ground or any built floor; never a ghost piece; all feet within 0.3 m of level; the space it stands in clear; it stands at its highest foot, whatever was aimed at. Exempt from the spacing rules that keep buildings apart.
- **With the Hammer, E picks it up whole** (into the pack, or onto the ground beside it if the pack is full). A table gives back what it holds the same way. A bed or chair someone is using can't be picked up.
- Each piece is its own placed kind (new `PileKind` values appended); position and facing saved like every other placed thing.

### Beds (Claude's numbers)

| Bed | Made | Store | Weight | Rest |
|---|---|---|---|---|
| Rough Log Bed | Workshop bench: 4 Logs, 6 Branches, 2 Cordage | $90 | 25 kg | +0.25 health recovery, keeps off a quarter of the cold |
| Mattress Bed | Craft tab: 1 Rough Log Bed + 1 Straw Mattress | $150 | 30 kg | +0.5 recovery, keeps off a third of the cold |
| Store-bought Bed | Trading Post only | $450 | 40 kg | +0.75 recovery, keeps off nearly half the cold |

- **Straw Mattress**: Craft tab, 10 Tall Grass + 2 Cordage, also sold ($30, 5 kg).
- **Sleeping in a bed**: aim at it, **[Hold E] Sleep in the bed**. The shelter the bed stands in (the cabin) still counts; the bed's rest adds on top, in place of the Sleeping Bag's (a bag in the pack adds nothing more in a bed). A bed outdoors works, with no shelter.
- **Waking after a collapse**: in your nearest bed if you own one, otherwise the nearest shelter as today.
- Sold back at two-fifths of the store price, like the ladders.

### Seats

- Rough Stool, Chair: aim, **[Hold E] Sit down**. You sit at the seat's height, facing its front; no walking; looking around is free; **stamina comes back twice as fast**. Space, or E with nothing in sight, stands you up where you sat down from (or in front of the seat if that spot is now blocked). Saving while seated saves you standing.

### Tables

- Table: 4 slots. End Table: 2 slots. Aim, **[Hold E] Open the table**: a small storage like the Shelving. Each slot's item shows on the table top as its item art, small.
- Picking up a table with things on it gives them back with it.

### Art

- Beds: Claude models all three in Blender, dark, rough wood to match the cabin (the rough bed with a pole frame and rope-strung base; the mattress bed the same frame with a striped straw tick; the store bed a turned-wood frame with a spring mattress and quilt). Prefabs `Resources/Art/structure_bed_rough / _mattress / _store`, icons, Art_Checklist.
- Stool, Chair, Table, End Table: their existing item art, at full size, as the placed piece.
- Mike's `mod_interior_furniture1`: Claude looks at it first and uses what fits (or lists it on the Art_Checklist for later).

## Where it touches the game

- `WoodManager`: a shared set-up kind table (ladders move onto it), placement, pick-up.
- New views: `BedView`, `SeatView`, `TableView` (with `LadderView`, sharing a base).
- `PlayerController`: sitting (like climbing).
- `SleepManager`: sleep in a bed, bed rest, wake in a bed.
- Items, Workshop bench recipe, Craft tab recipes, `MarketCatalog` and the MarketData asset, `Ledger`, KnowHow tips.

## Left to the builder

- Exact sit heights and stand-up spots per model.
- How table items are laid out on the top.
- Whether the shared set-up system is a table of rows or small classes.

## Open for Mike

- The recipes, prices, weights and rest numbers above are Claude's guesses.
