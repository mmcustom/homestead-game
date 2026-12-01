# Forest Environment (NatureManufacture pack)

Using NatureManufacture's **Forest Environment Dynamic Nature** and **Winter Background Mountains** packs (imported 2026-11-29). Mike, 2026-11-29: use the pack for all four of dressing the woods, beech trees, new mushrooms to forage, and mountains on the horizon, one at a time.

**The packs live only on Mike's PC.** `Assets/NatureManufacture Assets` is in `.gitignore`. On another machine, re-import both packs from the Asset Store, then the HD RP 17.3 support pack inside Forest Environment's "HD and URP Support Packs" folder. Without them, the game still runs: the forest floor is simply bare.

## Setup

- The pack's four diffusion profiles (NM Foliage, NM Foliage Trees, Skin Foliage, Water Forest) are in the project's HDRP Global Settings diffusion profile list.

# F1 as built (2026-11-29): dressing the woods

## Ground cover
- The pack's four terrain ferns (the full mix since 2026-11-30, below), grown by `ForestFloor` on the property's terrain when the world loads. It paints them onto RuntimeTerrain's copy, so `PropertyTerrainData.asset` in Git never changes.
- **Where:** by how wooded a spot is (trees within 8 m; 7 or more is full forest), in patches. Never on a path or yard (the dirt and gravel painting), in water, or on slopes over 36 degrees.
- **Detail grid:** 384 cells over the 480 m property (1.25 m cells), drawn to 80 m. Up to 3 ferns a cell.
- The terrain's detail mode is set to **instance count** on the runtime copy. Its default, coverage mode, read our counts as near-zero coverage, so nothing showed at first.
- **Seasons:** full in summer, dying back through late fall, about a third in winter, back over spring; buried by snow.
- **Anything built:** ferns are cleared under every structure and site (plus 0.6 m), and redone when buildings change or a save loads.
- **Ferns only, at first:** the pack's grasses, ivy, lily of the valley and leafy plants rendered magenta where lit from behind. Solved 2026-11-30 (see the ground-cover mix below).

## Clutter
- Placed once in the World scene under **Forest Floor** by **Homestead > Dress the Woods** (`ForestFloorPlacer`, fixed seed, rerunnable):

| Kind | Count | Spacing |
|---|---|---|
| Logs and branches (plain, leafy, mossy) | 140 | 5 m |
| Stumps | 45 | 12 m |
| Old roots | 30 | 15 m |
| Fallen boughs (bare) | 25 | 20 m |
| Rocks (plain and leaf-covered) | 60 | 10 m |
| Pebbles | 100 | 3 m |
| Leaf, moss and twig patches | 180 | 4 m |
| Black cherry bushes (woods' edge only) | 18 | 9 m |

- Each piece starts beside a tree. It's skipped if it's in the open, on a path, in or near water, on a slope over 26 degrees, within 1.6 m of a tree, or within 2.5 m of anything the player uses (deadfall, forage, stones, sites).
- Pieces smaller than 1.2 m (or under 0.3 m tall) have their colliders removed, so there's nothing to trip on.
- Clutter under a building placed later is hidden.
- Presentation only: nothing here changes gameplay.

# F2 decisions (Mike, 2026-11-30): beech trees

- **Where:** mixed through the woods. About 1 in 5 of the Hardwoods that aren't tappable maples become beech, picked from each tree's place in the terrain's list (like the maples), so saves and tapped maples are unaffected.
- **Felling:** plain logs, branches and sticks, the same as the Hardwood.
- **Seasons:** like real beech. Copper-gold in fall. Young beech keep pale tan dead leaves through the winter (marcescence).
- **Beechnuts:** forage on the ground under beech in fall. Eaten raw (a little hunger), roasted at the campfire, or sold.
- **Art:** the pack's beech meshes and textures, on the game's own tree materials and shaders (to avoid the magenta problem above).

# F2 as built (2026-11-30): beech trees

## Which trees
- `BeechRules.IsBeech(index, prototype, heightScale)`: a Hardwood (prototype 0) that isn't a Maple at full size, picked by its own hash of its place in the terrain's tree list, 1 in 5. On the property: 754 beech of 4,213 Hardwoods (8,852 trees), 194 of them young.
- **Young beech:** standing below height scale 0.95, including a felled beech growing back.
- Underneath, a beech is a Hardwood. WoodManager keeps prototype 0 for felling (same blows, Logs, Branches and Sticks), regrowth, stumps and the rest. Only the drawing changes: `RebuildTrees` draws it with prototype 3 (beech) or 4 (young beech), and a falling beech is a beech. Looking at one says **Beech** or **Young Beech**.
- Nothing is saved; old saves get beech unchanged.

## Art
- **Mature:** the pack's `beech_tree_04`, at 0.6 scale (12 m, 25,236 tris at LOD0).
- **Young:** `beech_tree_01`, at 0.75 scale (7.4 m).
- Reworked in Blender (`Art/Blender_Work/world_tree_beech`, text block `beech_build`) into the tree art's four slots: bark, leaves, crown snow (copies of the upward leaf cards, 3 cm up) and branch snow (upward bark faces above 1.5 m, on a random foliage-mask texel). Each leaf card's drop value is in UV1.x.
- **Prefabs:** `Resources/Art/world_tree_beech` and `world_tree_beech_young`, built by **Homestead > Art > Build Beech Trees** (PropertyTerrainBuilder.BuildBeechTrees).
  - The game's own wind shader, not the pack's.
  - Bark: the pack's trunk_04 maps (mature) and bark_02 maps (young).
  - Leaves: `world_tree_beech_leaves_basecolor.png`, a pale copy of the pack's leaf atlas so the season tint shows true, with the pack's leaf normal map.
  - Trunk colliders: 0.3 m and 0.12 m.
- `BeechPrototypes.Add` puts the two prefabs on the runtime terrain copy as prototypes 3 and 4. The terrain asset is untouched, and the prefabs are in Resources/Art (in Git), but their meshes and textures come from the pack, which isn't; without the pack, beech are simply drawn as Hardwoods.
- **Seasons:**
  - Spring: fresh bright green.
  - Fall: copper-gold, with a bronze share.
  - Young beech: `SeasonalFoliage.winterKeep` 0.7 keeps 70% of the leaves through Winter, pale tan (`winterColor`), shedding as the new leaves come in early Spring.

## Beechnuts
- **Beech Mast patches:** three of them (`forage_beechnuts`, `_2`, `_3`), each 1.8 m from a full-grown beech, placed by ForagePlacer (`ForageLook.GroundNuts`: a drift of copper leaves with nuts and husks, no plant of its own). The other 21 patches didn't move.
- Fall, 4 a patch, every year.
- The Nuts pool base went from 3 to 4, so 8 of the 9 nut patches bear in Fall.
- **Beechnuts:** 0.4 kg, keeps 60 days, 8 hunger.
- **Roasted Beechnuts:** cook at a fire; 0.35 kg, keeps 30 days, 16 hunger.
- **Trading Post:** buys Beechnuts at $1 and Roasted at $1.50 (Forage, same pool).
- Know-how 53, "Beech Trees and Beechnuts", opens on first holding either.
- Item art: `Art/Blender_Work/beech_items` (piles of three-sided nuts, 512 maps), icons rendered.

# F3 decisions (Mike, 2026-11-30): new mushrooms

- **Which:** all four from the pack. Honey Mushroom (Armillaria), Beech Mushroom, Russula and Milk Cap (Lactarius).
- **Risk:** eaten raw, a chance of falling sick; cooked is safe. The Know-how entry warns.
- **Where:** both mapped forage patches (like the existing mushrooms) and single mushrooms scattered through the woods that can be picked anywhere and aren't on the map.
- **Existing mushrooms:** Morel, Oyster and Dryad's Saddle keep their own looks.

# F3 as built (2026-11-30): more wild mushrooms

## The mushrooms (MushroomRules)

| Item | Wild season | Patches | Raw illness | Sells |
|---|---|---|---|---|
| Honey Mushrooms | Fall | 2 "Honey Mushroom Stump" (Fall, 3, back in 4 days) | 25% | $1 |
| Beech Mushrooms | Fall and early Winter | 2 "Beech Mushroom Log" (Fall, 3, back in 5 days) | 25% | $2 |
| Russula | Summer and early Fall | 2 "Russula Ground" (Summer, 2, back in 3 days) | 25% | $1 |
| Milk Cap | late Summer and Fall | 2 "Milk Cap Ground" (Summer, 2, back in 3 days) | 35% | $1 |

- **Raw:** 3 to 4 hunger, keeps 3 to 5 days, and the Inventory tags it "raw".
- **Cooked:** any of the four cooks at a fire into **Cooked Mushrooms** (10 hunger, safe, keeps 3 days, sells for $2). All four also dry on the rack into Dried Mushrooms.
- **Know-how 54, "More Wild Mushrooms":** opens on first holding any of the five.
- The Mushrooms pool base went from 3 to 4: all mushroom patches bear in Spring and Fall, and 2 of the 4 in Summer.

## Patches
- ForagePlacer, `ForageLook.PackMushroom`, using the pack's models:
  - Honey: clumps around a mossy stump.
  - Beech: shelves on a fallen log.
  - Russula and Milk Cap: caps on the woods floor.
- The 24 patches from before didn't move.

## Scattered wild finds
- **Homestead > Place Wild Mushrooms** (WildMushroomPlacer, fixed seed, rerunnable) puts 126 under "Wild Mushrooms" in World:
  - 30 Honey, beside the Dress-the-Woods stumps and old roots;
  - 24 Beech, at the foot of full-grown beech;
  - 36 Russula and 36 Milk Cap, on the woods floor.
- At least 6 m apart, clear of paths, water, steep ground and anything the player uses.
- Not on the map. E picks one: the clumping Honey and Beech give 2, the others 1.
- **WildMushroomManager** (self-installing, saved as "wildmushrooms" in the world save):
  - shows a find only in its season;
  - hides a picked one for 6 days;
  - clears for a new game.
- Item art: prefabs in Resources/Art from the pack's models; Cooked Mushrooms on a browned copy of the pack's material. Icons rendered.

# F4 decisions (Mike, 2026-11-30): mountains on the horizon

- **Where:** one range, to the north, so the land feels like a valley under the mountains.
- **Look:** distant and hazy, about 2 km off, rising above the tree line.
- **Snow:** follows the seasons. Snowy peaks all year, snow down the slopes in winter, grey-green rock in summer.
- **Foothills:** low wooded hills right outside the property, so the land doesn't just end.

# F4 as built (2026-11-30): the horizon

- **Homestead > Build the Horizon** (HorizonBuilder, fixed seed, rerunnable) puts a **Horizon** object in the World scene.

## Foothills
- A generated ground mesh from the property's edge out to 1.8 km:
  - near ring: 8 m grid to 560 m;
  - far ring: 40 m grid to 1.8 km;
  - 46,632 tris in all, no shadows, no colliders (the player can't leave the property).
- It meets the terrain's own edge height at the edge, blends out to rolling hills over about 380 m, and rises toward the north into the range.
- It's covered in a generated forest-canopy texture (pale crowns and dark gaps, repeating every 48 m). The mesh, texture and material are in `Assets/Art/Horizon` and are in Git, so the foothills work on any machine.
- **HorizonSeasons** tints them through the year:
  - fresh green in Spring, deep green in Summer;
  - rust and gold over the first part of Fall, grey-brown and bare by late Fall and Winter;
  - paler toward snowy woods with snow on the ground (HorizonRules.FoothillTint).

## The range
- Seven of the Winter Background Mountains pack's mountains, 2 to 3.3 km north, spread 5 km wide.
  - Widened 1.5x and stretched 2.4x tall (about 235 to 600 m), turned at random.
  - No shadows.
  - The pack is on Mike's PC only, so elsewhere only the foothills show.
- **Snow looks:** HorizonBuilder makes two more looks of each mountain's texture in Resources/Art (`horizon_mountain_<n>_mid.png` and `_peaks.png`).
  - The snow is taken off below a snow line: 45% of the mountain's height for mid, 72% for peaks.
  - The line is worked out from the mountain's own mesh, since the pack maps the texture straight down onto it.
  - Below the line, snow becomes rock, greening lower down, keeping the texture's shading.
- **HorizonSeasons** picks the look (HorizonRules.SnowLook):
  - full snow in Winter or with snow on the ground;
  - mid in early Spring and late Fall;
  - peaks only otherwise.
- It also opens the main camera's view to 4.5 km so the range is drawn.

## Not in F4 (next)
- Haze is from the existing sky and fog; the mountains read fairly crisp. Tune the fog if they should fade more.
- The grasses and flowers: done, see the ground-cover mix below.

# The ground-cover mix (2026-11-30)

## The magenta leaves, solved
- Cause: HDRP draws a material's leaf transmission magenta when its diffusion profile isn't in the active profile list. The active list is the **Diffusion Profile List override in `Assets/Settings/HDRPDefaultResources/DefaultSettingsVolumeProfile.asset`**, which overrides the Global Settings list.
- Both lists now hold 12 profiles: Skin, Foliage; the NatureManufacture four (Skin_Foliage, NM Foliage Trees, NM Foliage, Water_Forest); and the HDRP terrain sample's six (Dead_Grass, Details, Foliage 1, Grass, Leaves, Red_Bush_A).
- HDRP allows 15 profiles in total. New packs with foliage need their profiles added there too.

## What grows where
- **Under the trees:** ferns (up to 3 a cell), ivy and leafy plants in patches, lily of the valley in small patches.
- **The woods' edge and clearings** (1 to 6 trees within 8 m): grass in clumps (up to 3 a cell), heather patches (1 to 2).
- 25 detail layers: NM ferns 4, grasses 6, ivy 3, lily of the valley 3, plants 3; the terrain sample's Heather_A/B and GrassDry_A to D.
- The terrain sample lives in `Assets/TerrainDemoScene_HDRP` (gitignored, like the NM pack). Without it, there's no heather or dry grass; the rest still grows.

## Dry grass in fall
- `ForestFloorRules.GrassIsDry`: from a third of the way into Fall, and all Winter. Green again in Spring.
- `ForestFloor.SetGrassDry` moves the grass cells' plants to the dry-grass layers (and back), so cells cleared under buildings stay clear.
- The usual season thinning and snow still apply on top.

## Tests
- `ForestFloorF1Tests.TheMixHasHeatherPatchesAndGrassThatDriesInFall` (with the F1 tests, 4 pass).
