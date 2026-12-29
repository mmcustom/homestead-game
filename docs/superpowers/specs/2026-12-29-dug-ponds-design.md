# Dug Ponds, and a Bass Hole That Rises and Falls - Design

Date: 2026-12-29. Status: design, waiting for Mike's approval of this document. Branch: dug-ponds.
Follows free digging and trenches (2026-12-27), which put "a hole deep enough becomes a real pond" in a later round.

## 1. Why

- A hole dug with the Shovel should become a real pond: it holds water, rises with rain, drops in dry weather, and gives water the homesteader can use *(Mike, 2026-12-27: "dug ponds becoming real water sources later")*.
- The point (Claude's reading, not corrected by Mike): another water source besides the well and the spring, where it is needed: near the garden or the barns now, later for livestock and a fish pond.
- Pond levels already exist (PondManager: rain raises them, seasonal evaporation lowers them, Heat Waves double it, low water is worse water), but no water surface in the game moves. A dug pond needs one, and once that exists the Bass Hole can use it too, so pond drying and overflow are finally visible *(Mike: "ok, sounds good" to adding the Bass Hole this round)*.

## 2. Decisions (Mike's)

| Question | Decision |
|---|---|
| Any hole holds water, or a pond laid out from Build first? | **Any hole that holds water** (Claude's pick, approved). |
| The design as proposed (sizes, filling, quality, fill-in, not-this-round list) | **Approved** ("ok, sounds good"). |
| Bass Hole visuals | **This round**: its surface rises and falls with its level. |
| Creek visuals (rising in high water and floods) | **Next round**, on the same moving-water work. |

## 3. Goals, non-goals, anti-goals

**Goals**
- A Shovel-dug hole that can hold water fills with rain and runoff, shown as a real water surface at its level.
- Usable water: drink, fill the Bucket and Canteen, with quality and sickness risk like the game's other still water.
- The pond's level lives in PondManager like the Bass Hole's: evaporation by season, Heat Waves, rain, the Low and Very Low states.
- The Bass Hole's surface moves with its level (and its overflow).
- Saved and loaded.

**Non-goals (this round)**
- Fish in a dug pond, stocking, fishing in it (a dug pond answers "no fish here" or simply gets no bites, see 6.6).
- Livestock or wildlife drinking from a dug pond.
- Liners (clay or bought), leaks, soil type.
- Freezing, ice, winter chores.
- Feeding a pond from the creek, the spring, a ditch or a pipe.
- The creek rising and falling (next round).
- Ponds overflowing onto the land.

**Anti-goals (fails even if it "works")**
- Water floating above the ground, showing through the terrain, or leaving a dry gap at the pond's edge.
- A hole on a slope filling as if it had four walls (water must stop at the lowest point of the rim).
- A noticeable stall each Shovel blow, or a frame-rate drop near ponds.
- The Bass Hole's existing behaviour (drying, overflow, fishing, traps, quality) changing in any way except that you can now see its level.
- A visible step or gap where the Bass Hole meets the creek, at any level.
- On-screen text smaller or more crowded (Mike has trouble reading small text).

## 4. Approaches

1. **Any hole holds water (chosen).** The pond is worked out from the dug ground: the low ground inside the dug area up to the lowest point of its rim. Most natural, matches what Mike asked for when free digging was approved. Hardest part: finding the basin and its spill height reliably and cheaply.
2. **Pond laid out from Build, then dug** (like a trench): fixed size and shape, predictable, simpler. Rejected: less freeform, and Mike's words were "a hole deep enough becomes a real pond".
3. **A pond prefab placed on the ground** (a site like the cellar). Rejected: not digging at all.

## 5. How it plays

- Dig a hole with the Shovel anywhere free digging is allowed. Once it is at least **3 m across and 0.5 m deep below its rim's lowest point**, it is a pond. It starts **empty**.
- Rain fills it, and the ground round it drains into it, so a pond fills faster than rain alone. Dry spells drain it by evaporation on the same seasonal numbers as the Bass Hole; it has no spring feed, so it **can dry up**.
- The water surface sits at the pond's level and rises and falls as it fills and empties. A full pond's water reaches the lowest point of its rim and stops there (more rain is lost over the rim, nothing floods).
- With the Bucket or Canteen in hand, aim at the water: "Fill Bucket (Questionable water, 10 L)". Otherwise "Drink (Questionable water, risk of sickness)". The pond's Low / Very Low note shows as it does at the Bass Hole.
- The player wades in, as in the creek. Items can't be dropped in it (the existing "Can't leave that in the water.").
- Digging it deeper or wider makes it hold more; heaping Dirt into it (R with Dirt) makes it hold less, and filling it to the rim makes it stop being a pond.
- It shows on the map and minimap as water. The first time a dug pond holds water, a Water Sources journal entry "Dug pond" is written, and Know-how gets a "Digging a pond" entry.
- The Bass Hole: when it is Low you can see the water down from its banks; at Very Low further; in a flood's overflow it stands a little above its normal line.

## 6. Rules

### 6.1 Finding a pond (the basin)
- Only dug ground counts: points the Earthworks height list has lowered. Untouched terrain hollows don't become ponds this round (they would fill the whole map's dips; Claude's call).
- A pond is a connected patch of the height grid (513 points over 480 m, about 0.94 m apart) that sits below its **spill height**: the lowest point on the patch's rim, where water would run out. Found the usual way (fill from the lowest dug point, raise the level until it would escape across the rim).
- Size test: at least **3 m across** (about 8 grid points inside the spill line) and at least **0.5 m deep** from spill height to the lowest point. Smaller holes stay plain holes.
- Two holes that join become one pond. One hole split by a heap becomes two.
- Worked out again only when the dug ground changes near a pond (Earthworks' GroundChanged), only around the change, never every frame.
- A pond never forms where the dug patch touches existing water (the creek, the spring, the Bass Hole) or a building's footprint: free digging already keeps clear of those.

### 6.2 Its level
- Each pond is a PondManager pond: level 0 (empty) to 1 (full to spill height), its own name ("Dug pond 1", "Dug pond 2", ... in the order dug), floor 0, the same evaporation table, Heat Wave doubling and Low / Very Low thresholds as today.
- Rain: PondManager's per-hour rain gains are fractions of a pond's depth. For a dug pond, rain is taken as water volume: the rain falling on the pond's surface **plus its catchment**, the ground draining into it, taken as **twice the pond's surface area** (a first pass, a public number). The level is that volume over the pond's volume at full. (Claude's call: a wide shallow pond and a deep narrow one then fill in a believable order.)
- Level is a share of the pond's capacity. When digging changes a pond, its **water volume is kept** and the level is worked out again for the new shape (capped at full; extra is lost). A pond filled in to nothing loses its water.
- Winter: evaporation 0 as today; no freezing this round.

### 6.3 Quality
- A dug pond is **Questionable** (still water), shifted worse by Low and Very Low exactly as the Bass Hole is. Boiling works as for any carried water.

### 6.4 The water surface
- Each dug pond gets its own water object: a mesh covering the grid cells under its water line, flat at the water height, cut to the shoreline where the terrain rises above it (so no water shows over dry ground and no gap shows at the edge), with the game's water material, a MeshCollider on the Water layer (look at to drink, wade through) and a WaterSource with one zone named for the pond.
- Rebuilt when its level moves by a visible step (about 2 cm) or the ground changes, not every hour.
- The minimap's water layer includes dug ponds (it draws from WaterSource meshes).

### 6.5 The Bass Hole
- The Bass Hole's part of the one water surface is split into its own object at load (or by the property builder), so it can move without moving the creek and spring.
- Its height follows its PondManager level: **full (1.0) = today's height**; each step down lowers it against a **nominal usable depth of 1.5 m** (so its floor, 0.35, sits about 1 m below today's line). During an overflow it stands **0.25 m above** today's line. First-pass public numbers.
- Where it joins the creek, the join is hidden at every level (the creek's surface stays fixed this round): e.g. the pond's mesh tapers under the creek's mouth, or the creek's end follows the pond. Left to the builder, but the anti-goal stands.
- Everything else about the Bass Hole (zone, quality, fishing, traps, drying, overflow) is unchanged.

### 6.6 Things that look for "pond" by name
- FishingManager and traps treat any zone whose name contains "pond" as the Bass Hole's kind of water. Dug ponds must not count as fish water this round (no fish live in them): the builder keeps them out of FishWater.Pond (a separate test or a name that doesn't match), and fishing there gives nothing. A Fish Trap can't be set in a dug pond ("No fish live in a dug pond yet."; Claude's call).
- Wildlife that drinks or swims looks for the property's WaterSource: it keeps using the Bass Hole and creek only.

### 6.7 Saves
- A pond's water is saved as its name, its lowest dug point and its water volume (or level). On load the ponds are found again from the saved heights, then matched to their saved water by the lowest point (nearest if the shape changed). A save without dug ponds loads as today; old saves need not be kept working (Mike, 2026-12-28) but should not break.

## 7. Art
- No new models: the water material is the existing one. One swap point is not needed for generated water meshes (no prefab), noted against the standing rule.
- Muddy shoreline look (bare soil round a pond) comes from free digging's existing bare-soil painting.

## 8. Teaching
- Know-how: "Digging a pond" (how deep, rain and runoff fill it, it dries in summer, the water is still water: boil it). Water Sources journal entry "Dug pond". Per the standing rule.

## 9. Testing
- Edit-mode (pure rules, no scene): basin finding on small hand-made height grids (a bowl, a hole on a slope that holds only its low side, a hole open on one side that holds nothing, two holes joining, one split by a heap); the 3 m / 0.5 m test; volume and level from rain with catchment; volume kept when the shape changes; level to surface height for the Bass Hole (full, floor, overflow); dug ponds not counting as fish water; save and load matching.
- In play (Claude, then Mike): dig a pond near the cabin; skip rain hours and watch it fill to the rim and stop; skip a hot summer and watch it drop; drink and fill a Bucket; heap Dirt in; dig a hole on a slope; look at the Bass Hole at Low, Very Low and in a flood, and at its creek mouth; check the frame rate digging beside a pond; save and load.

## 10. Left to the builder
- How the basin is found and cached (within 6.1's rules and the no-stall anti-goal).
- How the shoreline is cut in the mesh.
- How the Bass Hole is split from the shared surface and how its creek join is hidden.
- Exact rebuild step and the matching rule for saved ponds.
- Where the code lives (expected: rules in a pure class such as `PondRules`, a `DugPonds` manager beside Earthworks, PondManager extended for per-pond capacity).
