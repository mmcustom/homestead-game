# Free Shovel Digging and Trenches — Design

2026-12-27. Follows the terrain digging work (2026-12-24 spec, the sunken cellar, saw pit, tanning vat and well shaft, all on `GroundCuts`).
*(Mike)* marks Mike's decisions; everything else is Claude's proposal or call.

## Why

- The Shovel already digs Dirt from open ground, but the ground never changes. Mike wants the land itself to be shaped: holes, ponds, mounds
  *(Mike, approving Claude's plan)*.
- **Trenches are a real need, not decoration** *(Mike)*: they will carry the electric wire and the water and sewage pipes of systems that come
  later. So a trench has to be a definite, saved line at a real depth that the later utilities work can find, lay into and fill back over.
- Claude's reading: realism (you shape your own land) and making Dirt worth digging and hauling.

## Decisions

| Question | Decision |
|---|---|
| Dug ponds as real water (rain fills them, drink, fish, stock)? | **Not this round.** Landscape only now; a hole deep enough becomes a real pond in a later round *(Mike, approving Claude's plan)*. |
| How trenches are made | **Approach 2** *(Mike)*: free digging for holes, ponds and mounds, plus a separate **marked-out Trench job** dug as a crisp, narrow cut. |

## Approaches considered (trenches)

1. **Trenches are just free digging.** One system, but a trench comes out as a soft ditch about a metre wide (the ground's height points
   are 0.94 m apart), and the game cannot tell it is a trench, so later pipe-laying has nothing to follow.
2. **Free digging plus a marked-out Trench job (chosen).** Holes, ponds and mounds reshape the ground; a trench is staked out as a line and
   dug as a crisp narrow cut on the proven `GroundCuts` system, saved as a line the utilities can use.
3. **Free digging now, trenches with the utilities later.** Smaller round, but squeezes the trench design into an already large one and
   leaves the trench as an unknown the power and water rounds depend on.

## Goals

1. **Dig down anywhere open:** holding click with the Shovel on open ground lowers the ground there in small, soft steps and still gives
   Dirt and Stone as today. Holes, wide pits and ponds-to-be come from this.
2. **Build up with Dirt:** R with Dirt in the pack on open ground raises it; mounds and berms come from this.
3. **Trenches:** a Trench job laid out from the Build tab as a staked line with bends, dug with the Shovel into a crisp narrow trench at a
   chosen depth, its earth heaped along one side, and filled back in with R.
4. **Changed ground looks like dug earth** (the soil Mike approved today) and slowly grasses back over when left alone.
5. Everything survives save and load; old saves load with untouched ground.

## Non-goals (this round)

- Dug ground holding water (ponds that fill, drinking, fishing, stock watering) — the next round's job.
- Pipes, cables, wells or septic connected through trenches — the utilities rounds.
- A levelling or flattening tool, terraces, retaining walls.
- Tunnels, mines, ore.
- Digging under trees, buildings, water or existing sites; moving trees.
- Changes to the minimap's drawing of the ground.

## Anti-goals (it fails even if it works if…)

- The ground turns into stair-steps, spikes or vertical cliffs.
- Trees, stones, sticks, grass clumps, dropped items, animals or the player float in the air or sink under the ground after a change.
- A hole lets anyone fall through the world or out under the terrain.
- Digging hitches the frame rate, or saves balloon in size.
- Seasonal snow and leaf litter stop working on dug ground, or wipe the dug look away for good.
- A trench is just a soft ditch the game doesn't know about.

## Constraints found in the project

- The property terrain is **480 m across with 513 height points** a side: a point every **0.94 m**, height range 60 m
  (`PropertyTerrainBuilder`). Free digging works on those points, so its smallest feature is a soft dip or hump about a metre across.
- Play time works on a **copy** of the terrain data (`RuntimeTerrain.Data`); the TerrainData asset must never be changed. Height edits go on
  the copy.
- Seasonal snow and leaf litter are **extra terrain layers** painted over the base painting on that copy (`SeasonalGround`), repainted over
  several frames; creek banks add layers the same way (`CreekBanks`, `CreekBankRules.CanAddBankLayers`). The dug-soil look must be one more
  layer that seasonal painting leaves under its snow, within the terrain's layer limit.
- Animals walk on colliders directly (no navigation mesh), so they follow reshaped ground with no extra work.
- `GroundCuts` opens terrain holes for set shapes per structure kind (`GroundCutRules`: dug rectangles, ring strips, depth by dig progress)
  and rebuilds them from saved structures on load. Holes are whole terrain cells (0.94 m), so a narrow cut needs a dirt apron wide enough
  to cover the stair-stepped hole edge, as the saw pit's has.
- Plain-ground digging today: `AxeTool` with the Shovel, `DirtRules.IsOpenGround`, `DirtRules.GroundBlowsPerDirt` (4 blows a Dirt), about one
  Dirt in eight with a Stone.
- About 24 scripts read the ground with `Terrain.SampleHeight`; height edits are what it returns, so they follow free digging for free (unlike
  holes). Inside a trench cut, the dig-aware ground height from the cellar work applies.
- The world holds about 13,000 placed ground objects (sticks, branches, stones, tall grass, forest floor) as scene objects, each with a collider.

## The design

### 1. Digging down (free digging)

- **Where:** open ground as `DirtRules.IsOpenGround` judges it today, plus: not within **2 m of a tree** (trunk), not within the reach of a
  structure, site, pile, fence, bed or cart (existing spacing checks), not in or within 1 m of water (ponds, creek, banks), not inside or on the
  apron of a ground cut or trench. The prompt says why when it can't ("too close to the tree", "can't dig under the cabin").
- **Hold click** as today. Every **4 blows give 1 Dirt** (unchanged) and, with that Dirt, the ground under the aim point lowers by
  **0.1 m** at the nearest height point and **0.05 m** at its eight neighbours. About one Dirt in eight also gives a Stone (unchanged). Dirt
  goes to the pack, or on the ground beside you when the pack is full (unchanged).
- **Depth:** no point goes more than **2.0 m below its original height** (the TerrainData asset's height). At the limit the prompt says
  "as deep as you can dig here" and no Dirt is given.
- **Loose earth slumps:** after every change, no two neighbouring points may differ by more than **0.75 m** (about 39 degrees, loose
  earth's angle of repose at 0.94 m spacing). Points that would be left steeper are brought down too (digging) or up too (building); the change
  spreads outward until the slope rule holds, so a deep hole becomes a bowl, never a shaft.
- **Prompt and HUD:** "Digging" with the blow progress, as today; the 2 m limit and the "why not here" lines as above.

### 2. Building up (mounds)

- **R with Dirt in the pack, Shovel equipped**, aimed at open ground (same rules as digging): spends **1 Dirt** and raises the nearest point by
  **0.1 m** and its neighbours by **0.05 m**. Hold R to keep going at the Shovel's blow rate.
- **Height:** no point more than **2.0 m above its original height**; the same 0.75 m slope rule.
- R with the Shovel keeps its existing meanings where they apply (sites, raised beds, heaps); building up is only for open ground.
- A dug hole filled back up to within 0.05 m of the original height counts as **restored**: its saved change is dropped (see Saving).

### 3. How changed ground looks

- **Soil:** wherever the ground has been changed, the terrain is painted with a **dug-soil layer** (the forest soil Mike approved today,
  `T_ground_beech_forest_soil_01`, warmed the same way) at full weight, feathered over one painting texel (0.47 m) at the edge.
- **Grass clumps and forest-floor pieces** standing on a point that changes are removed (tall grass) or moved down or up with the ground
  (sticks, branches, stones, forest floor) so nothing floats or sinks; a removed tall grass clump counts as cut for `GrassManager` so it does
  not come back in a hole.
- **Dropped items and carcasses** on changed ground settle to the new height.
- **Grassing back:** ground left unchanged for **30 game days outside Winter** fades from soil back to the field's own painting over a further
  10 days. Its shape stays. Snow and leaf litter paint over dug soil as over any ground.

### 4. Trenches

**Laying out.** Build tab → **Trench** (free, like other sites). Choose its depth first:
- **Cable trench, 0.6 m deep** (buried electric cable),
- **Pipe trench, 1.0 m deep** (water and sewer, below Southwest Ohio's frost line of about 0.8 m).

Then click the **start**, each **bend**, and the **end** (or press E to finish at the last point; Esc or right click cancels). A trench is
**0.45 m wide**, up to **8 bends**, each leg at least **1 m** and the whole trench up to **80 m**. The ghost shows the staked line and its
dirt apron, green or red as other placements; legs may not cross other trenches, structures, water, trees (within 1 m of a trunk), ground
cuts, or ground steeper than 25 degrees. Placed, the line is staked out: a stake at every point and a string between.

**Digging.** Shovel, hold click on the staked line: digs the **1 m stretch nearest the aim point**. A cable stretch takes **6 blows**, a pipe
stretch **10** (iron Shovel faster, as for every Shovel job). Each finished stretch opens in the ground (a `GroundCuts` cut: hole cells under
the stretch, earth walls, floor, a dirt apron over the hole's edge) and its earth goes onto the trench's **spoil bank**, a low ridge of the
dug soil along the trench's left side: **3 Dirt** a cable metre, **5** a pipe metre, with about one in eight bringing a Stone. Stretches can be
dug in any order; the HUD shows "Digging trench – 12 of 30 m".

**The spoil bank** is the trench's own storage, like a Dirt Heap: E on it takes the Stone, then as much Dirt as fits in the pack; R puts Dirt
back onto it. Its ridge grows and shrinks with what it holds.

**Filling in.** Shovel, R on a dug stretch: fills it from the spoil bank (or from the pack when the bank is short), the same Dirt it took. A
filled stretch closes its hole and leaves a **low mounded ridge** (0.1 m) of soil over it that settles flat over 20 game days. A trench whose
every stretch is filled, or that was never dug, is gone once its ridges settle; the Hammer takes the stakes of an undug trench down at once.
Later (utilities rounds) a trench must have its cable or pipe laid before it may be filled, and the filled route is remembered.

**While open:** the trench is a ground cut with no guard rail. Its two ends are dug as short earth ramps (about 40 degrees, the end
stretch's floor sloping up to the ground), so the player walks in and out at either end; along its length the walls are too tall to step over
(a Step Ladder also works). Claude's call: a guard rail along up to 80 m of trench would be in the way more than it helps. Animals treat an open trench as blocked; the Hand Cart can't cross one. Dropped items in a
trench rest on its floor (dig-aware ground height).

### 5. Saving

- A new saved component, **Earthworks** (`ISaveable`, key `"earthworks"`):
  - **Height changes** as a sparse list of (height point index, change in metres) for every point whose height differs from the original,
    plus the game day each was last changed (for grassing back). A restored point is dropped from the list.
  - **Trenches:** id, depth kind (cable or pipe), points, which 1 m stretches are dug and which filled, the spoil bank's Dirt and Stone, the
    settling ridges' days. Reserved for later: what is laid in it.
- On load, Earthworks applies the height changes to the runtime copy before anything that reads the ground settles (dropped items, carcasses,
  structures' ground skirts), repaints the soil layer, and rebuilds the trench cuts through `GroundCuts`.
- An old save has no Earthworks data: the ground is as built.

## Left to the builder

- Where the code lives (a new `Earthworks` manager plus pure `EarthworksRules` and `TrenchRules` for the edit-mode tests, following the
  project's pattern) and how trench cuts plug into `GroundCuts` (a trench is not a structure kind; the cut set is per stretch, from the
  trench's saved line, not from `GroundCutRules`' fixed per-kind shapes).
- Applying height edits without a hitch: small `SetHeightsDelayLOD` regions per blow, the collider kept in step, a full LOD sync when the
  player stops digging; batched over frames on load.
- Making the dug-soil layer fit the terrain's layer limit alongside the creek-bank, snow and leaf layers, and keeping `SeasonalGround`'s
  repaint from erasing it.
- Matching placed ground objects to points: a spatial lookup built once.
- The trench's stake, string and spoil ridge art (primitives and the soil material first; Mike may model stakes later).
- Exact Know-how journal text and Trading Post entries (none needed: Dirt and Stone are already sold).

## Testing

- Edit-mode: dig and build steps (centre and neighbours, 4 blows a Dirt unchanged, the Stone share), the 2 m limits, the slope rule spreading
  outward, restored points dropped, the open-ground rules and their prompts; trench layout rules (legs, bends, length, crossings, slope),
  stretch Dirt and blows by depth, spoil bank E and R order, fill from bank then pack, ridge settling, removal; save round trip of both.
- Play checks for Mike: dig a hole and a pond-sized bowl; build a mound; walk, push the cart and let the goats roam over both; nothing floats;
  snow on dug ground; grass coming back; lay out a bent cable trench and a pipe trench, dig, step in and out, fill back in; save, quit, load.
