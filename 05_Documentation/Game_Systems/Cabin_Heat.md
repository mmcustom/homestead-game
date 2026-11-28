# Homestead
## Cabin Heat (slice H1)

Heat upgrades for the Small Cabin's hearth and the outdoor campfire, after the power slices (Mike, 2026-11-28: "the wood stove and other heat sources should be other upgrades for the campfire and hearth in the smaller cabin also, but still needs fed with wood and lit if it goes out").

# Mike's answers (2026-11-28)

1. **Wood Stove:** it replaces the open hearth, installed in the hearth spot. It burns about half the wood for the same warmth and holds a fire through the night. You still feed it and relight it if it goes out, and you cook on its top.
2. **Propane and Electric Heaters in the cabin:** they hold a set warmth. Switched on, they keep the cabin warm by themselves, so you get warm sleeps with no fire to tend. The propane heater burns tanks; the electric one needs the cabin wired.
3. **Hearth and campfire pieces:** all four.
   - Fire back: an iron plate behind the hearth fire, for more warmth from the same wood.
   - Cooking crane: hangs the pot over the hearth or campfire, so you can cook without a tripod.
   - Damper / fire screen: slows the burn overnight so the fire lasts till morning.
   - Stone fire ring and grate: for the outdoor campfire. It burns a little longer and gives a grill grate to cook on.
4. **Where they come from:** stoves and heaters are bought at the Trading Post. The iron pieces (fire back, crane, grate) can be bought or made at the Smithy.

# As built (2026-11-28)

## Hearth pieces
Fitted to a fire and saved as bits on the fire itself (`CampfireState.upgrades`; `HearthRules.Piece`). Put the fire out, carry the piece and press **R** at the fire. **R with the Hammer** (fire out) takes the last one out again, whole. A plain Campfire gives its pieces back when it is dismantled; a cabin's hearth gives them back when the cabin is.

| Piece | Goes on | What it does |
|---|---|---|
| Wood Stove (`cabin_stove`, $780) | the Small Cabin's hearth only, with no open-hearth pieces or tripod | Burns the fuel at half speed for the same warmth (12 h of wood lasts 24 h). The ring, logs and flames are hidden inside it. A Pot or Kettle sits on its top (no tripod; E on the cooktop). |
| Fire Back (`fire_back`, $120, or forged: 3 Bars, 2 Charcoal, 4 h) | the cabin's open hearth | 1.3 times the warmth (`SurvivalManager.FireHeat`). |
| Cooking Crane (`cooking_crane`, $85, or forged: 2 Bars, 1 Charcoal, 3 h) | the cabin's open hearth, a Kitchen's hearth or a Campfire (not the Grill) | Hangs a pot or kettle with no tripod. A tripod can't go on a fire with a crane, and the crane can't go under a tripod. |
| Damper & Fire Screen (`fire_screen`, $70) | the cabin's open hearth | Burns at 0.6 speed from 8 pm to 6 am. |
| Stone Fire Ring & Grate (`fire_grate`, $45, or forged: 1 Bar, 1 Charcoal, 2 h; plus 6 Stone) | a plain Campfire | Burns at 0.8 speed; a grate over the front half. |

The burn factors multiply. While you sleep, the hour you lie down decides whether the night rate applies.

## Cabin heaters
`PileKind.CabinPropaneHeater` and `CabinElectricHeater` (105 and 106) are house fittings. They are built with the Hammer in the cabin's heater spot on the left wall (`CabinHeat.SpotLocal`), one per cabin. The cabin can't be dismantled while a heater stands in it.
- **E** switches the heater on and off.
- **R** loads a Propane Tank (up to 2), or otherwise steps the setting: 16, 19 or 22 C (19 to start).
- Running inside the cabin, awake or asleep, the air you breathe is the setting, or as near to it as the heater can lift above the weather:
  - propane lifts up to 30 C;
  - electric lifts up to 18 C.
- **Propane:** one 20 lb tank lasts 24 h flat out, longer when it has less to do.
- **Electric:** needs the cabin wired and powered, and draws up to 1,500 W.
- **R with the Hammer** takes the heater out whole, with its tanks.

## Where things come from
- All seven are sold at the Trading Post: 7 new market rows, Stocked group, all bought back.
- The Smithy forges the Fire Back, Cooking Crane and Fire Grate.
- The Smithy screen now lists its 10 goods in two columns of five.

## Know-how 42: "Keeping the Cabin Warm"
Unlocks when you:
- fit any piece;
- build a heater or switch one on;
- or carry any of the seven items.

## Code
- **New:**
  - Economy/HearthRules.cs
  - World/CabinHeat.cs
  - Tests/EditMode/CabinHeatH1Tests.cs (7 tests)
- **Changed:**
  - FireManager: the burn factor, the pieces, refunds, and the tripod and crane/stove rules.
  - Campfire: the pieces drawn, the stove hiding the open fire, and R to fit or take out.
  - Tripod: the crane frame and the stove's cooktop.
  - SurvivalManager: the cabin's held air and the fire back's warmth.
  - WoodManager: the heater kinds, the fitting slot, the cabin dismantle check and CabinOfHearth.
  - PlacedStructure.
  - CraftingScreen.
  - KnowHowRules.
  - Ledger.
  - MarketCatalog and MarketData.asset.
  - SmithyRules and SmithyScreen.
- **Items:** Resources/Items/Materials, 7 assets.

## Art
- Made by Art/Blender_Work/hearth.py.
- Structure models:
  - structure_cabin_stove
  - structure_fire_back
  - structure_fire_screen
  - structure_fire_grate
  - structure_cooking_crane
  - structure_cabinpropaneheater
  - structure_cabinelectricheater
- Item models: item_* for the seven, with their icons.
- Build icons for both heaters.

## For Mike to check
- **The stove sits on the hearth slab.** The stovepipe rises straight up beside the chimney rather than into it.
- **The fire back and screen** are placed by the fire's own facing (the back toward the cabin's back wall).
- **The grill grate is for show.** Cooking works at any lit fire as before; the grate adds the longer burn.
- **The know-how text is my draft,** for you to change.
