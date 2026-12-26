# Digging into the terrain (first: a sunken Root Cellar) — Design

Date: 2026-12-24. Status: **approved by Mike 2026-12-24** ("i like your suggestion"; the Dirt and Stone part: "i think you got it, do both"). Decisions marked *(Mike)* are his; everything else is Claude's call, open to correction.

## 1. Why

- The Root Cellar art is an eyesore *(Mike)*. His reference picture (a timber-fronted earth mound with a door at ground level and steps going down) is the look he wants *(Mike)*.
- It must be **recessed into the ground** *(Mike)*: real steps down to a room below the grass, not a room on top of it. He knows it is a bigger job and has put it off for that reason; "now is later" *(Mike)*.
- Digging into the terrain was put on hold during the ores and mining work ("Real terrain digging is a separate, later feature", Mining_Metalworking_System.md). This is that feature's first piece.
- Claude's reading: dug-in buildings that sit on top of the grass break the homestead feel, and Mike would rather build the ground system once, properly, so the well, saw pit, vat and later a mine use it too.

## 2. Decisions

| Decision | Choice |
|---|---|
| Free digging anywhere, or buildings that sink into the ground? | **Buildings that sink into the ground first**, in a set shape, when their site is dug *(Mike, taking Claude's suggestion)*. Free Shovel digging is its own later step. |
| First building | **Root Cellar**, end to end *(Mike)*. |
| Then | Saw pit and tanning vat, then the well's shaft, on the same system *(Mike, taking Claude's suggestion)*. A mine entrance later. |
| Look | Mike's reference picture *(Mike)*: earth mound, timber door frame at ground level, log retaining walls either side, a vent pipe. Stakes on top removed; the door is the game's swinging door. |
| The dug earth | **Piles up beside the hole and is a resource** *(Mike)*: Dirt, for building mounds and topping up garden beds. Digging **also turns up Stone** *(Mike)*. |
| Where Dirt comes from | **Both** *(Mike)*: a lot at once from digging out a building, and a little at a time from digging plain ground with the Shovel. |
| Mounds anywhere | Raising the ground where you like belongs with the later free-digging step *(Mike, agreeing)*. |

## 3. Goals, non-goals, anti-goals

**Goals**
- Digging a Root Cellar Site visibly opens the ground: the first Shovel blow opens a pit, and every blow makes it deeper, with the dug earth heaping up beside it.
- The finished cellar has a door at ground level, **steps down inside a covered passage**, and a log-lined room whose floor is **1.8 m below the grass**, under the earth mound.
- One reusable ground-cut system: a dug kind declares its cut shape and depth; the system opens the ground, hides what grows there, keeps animals out, and fills the ground back in when the building is taken down.
- Nothing new in the save file: the ground is rebuilt on load from the structures already saved (kind, position, turn, dig progress).

**Non-goals (this round)**
- Free digging with the Shovel anywhere (ponds, trenches, levelling). Mines, tunnels, ore.
- Saw pit, tanning vat, well: next rounds, same system.
- Raising or lowering the terrain's heights.

**Anti-goals — it fails even if it "works" if:**
- You can see through the ground, see the sky through a gap, or fall out of the world at a cut's edge.
- A save loses a cellar, its food, or a half-dug site's progress.
- Taking a cellar down leaves a permanent hole or scar.
- Frame rate drops near a cellar.
- Any of the other ~40 sites changes how it behaves.
- On-screen text gets smaller or more crowded.

## 4. Approaches

- **A (chosen): cut holes in the terrain and fill them with made-to-measure dug-out models.** Unity terrain can have holes (the ground and its collider both open). Each dug kind has an authored dug-out: earth walls, floor, steps. A rim (the cellar's dirt apron, a pit's spoil edge) covers the hole's jagged edge. Crisp walls and steps of any size; restores perfectly; works for a mine entrance later.
- **B: lower the terrain's heights.** Natural slopes and the most "dug" look, but the property's ground has a height point only every 0.94 m, so it cannot make a 1.3 m stair passage, a vertical wall or a room under a mound. The right tool for later free digging and ponds, not for this.
- **C: replace the terrain with a fully diggable (voxel) ground.** Dig anything anywhere, but it means rewriting trees, grass, seasonal ground, painting, the minimap and the ~24 scripts that read the ground height. Months of work and risk.
- **D: keep building on top of the grass and fake it.** Ruled out *(Mike)*.

## 5. How it plays

**Placing.** As today: mark out a Root Cellar Site (free). The ghost shows the whole mound's footprint, now about 4.5 m wide and 6.5 m long (the passage adds length). Placement rules as today (not too close to trees, water or other buildings, ground not too steep), with the new reach. On a slope, the floor is 1.8 m below the ground at the doorway.

**Digging.** Shovel, hold click, as today, but **60 blows** instead of 30 (Claude's call: twice the earth now that it goes down; tune in play). The first blow opens the pit outline in the ground; each tenth of the digging sinks the pit floor by a tenth of 1.8 m, so you watch it go down. Ladders aren't needed: the pit has a sloped earth ramp at its front end until the steps are built.

**The dirt heap** *(Mike: the dirt piles up next to the hole)*. The first blow starts a **Dirt Heap** beside the site (on its right side as you face the doorway, on clear ground; Claude's call). Every blow adds **1 Dirt** to it, and every sixth blow also turns up **1 Stone** onto it, so a full dig leaves about 60 Dirt and 10 Stone (Claude's numbers; 10 Stone is the cellar's Stone cost). The heap's size follows what is on it. At the heap, E takes the Stone first, then as much Dirt as fits in your pack; R puts Dirt you carry back on it. A heap left empty disappears.

**Building.** Deliver 10 Stone, 8 Logs, 4 Lumber **and 30 Dirt** with R in any order, then 40 Hammer blows. The Dirt is the earth heaped back over the roof (Claude's call: half of what the dig gives, so the other half is yours to use). The finished cellar appears; whatever is left on the heap stays until you take it.

**Using.** Walk in through the door, down nine steps (0.2 m each) along the passage, into the room. Shelves on the back wall; E from inside opens storage: food only, 300 kg, the Cellar clock (a third as fast, never freezes). All unchanged.

**Taking it down.** Hammer, as today (half the materials back). The ground fills back in: no hole, no scar. A dug but unbuilt site taken down also fills in.

## 5a. Dirt and Stone from digging

**The Dirt item** (Claude's numbers): "Dirt", a Material, **10 kg** a load (four at a time in a 45 kg pack). The Hand Cart carries it like Stone and Clay. Bought at the Trading Post, as every material is (standing rule), cheaply (about $1), and not bought back.

**Digging plain ground** *(Mike: "do both")*. With the Shovel, hold click on open ground (not a site, a bed, a clay patch, a creek bank or water, and not under a building): every **4 blows give 1 Dirt** into your pack (on the ground beside you if the pack is full), and about **one Dirt in eight comes with a Stone**. No hole shows for now; a visible scrape comes with the later free-digging step. The HUD shows "Digging up Dirt" and the blows' progress, as other Shovel jobs do.

**What Dirt is for (this round)**
- **The Root Cellar's mound:** 30 Dirt, delivered like its other materials (§5).
- **Filling a raised bed** *(Mike: topsoil for garden beds)*: the fill now **uses 4 Dirt** from your pack as you fill it (one per quarter of the fill), instead of being free. Without Dirt the prompt says so ("needs Dirt: dig some up with the Shovel"). Beds already filled in a save stay filled; a half-filled one uses Dirt only for what is left.
- **Topping up a worn garden bed:** E at a bed with **2 Dirt** in your pack brings its soil back by one crop's worth (Claude's call). Fertilizer stays the better fix (all the way back).
- Later rounds: the saw pit, tanning vat and well digs make heaps too; building mounds anywhere comes with free digging.

**Teaching.** A Know-how entry "Dirt and Topsoil" (unlocks on first holding Dirt or starting a heap), item help for Dirt, and the Raised Bed's and Root Cellar's Build-tab help updated.

## 6. The cellar's shape (local space, +Z the front)

- Doorway at ground level in a timber front: 1.1 m × 2.05 m as today, SwingDoor in code (re-skinned with the model's weathered planks).
- Passage: 1.3 m wide, about 2.6 m long, nine 0.2 m steps from the doorway down to the room floor. Log-lined walls, plank roof.
- Room: 2 m × 2.6 m as today, floor at −1.8 m, ceiling 2.3 m above its floor, log walls and roof, two shelves on the back wall where the food shows.
- Mound over passage and room, about 1.5 m above the grass at its crown, with the vent pipe. Dirt apron about 0.8 m wide all round, covering the hole's edge.
- The hole cut in the terrain: the passage and room plus a margin, snapped to the terrain's 0.94 m grid, always inside the apron.
- All numbers live in RootCellarRules so they can be tuned.

## 7. How it's built (for the builder)

### The ground-cut system
- A pure rules class (e.g. `GroundCutRules`) says, per dug kind: the cut outline in local space, its depth, and how deep it is at a given dig progress.
- A runtime component (e.g. `GroundCuts`) owns the holes on the play-time terrain copy (`RuntimeTerrain`, so the TerrainData asset is never changed). It opens a kind's cut when its site gets its first dig blow, and closes it when the structure is removed. On load, it rebuilds every cut from the saved structures, which already hold kind, position, turn and `digProgress`. **No new save fields.**
- Closing a cut re-opens nothing else: the hole map is recomputed for the affected cells from every cut still standing.
- The HDRP setting **Terrain Holes** (`supportTerrainHole`, off today in all three quality assets) is switched on.

### What lives on the ground
- Tall Grass clumps, forest-floor props, forage patches and stones whose spot falls inside a cut are hidden while it is open (shown again when it closes). Trees can't be inside: placement already keeps them away.
- Wildlife, free-range birds, goats and rabbits treat an open cut as blocked: they turn away at its edge.
- About 24 scripts read the ground height with `Terrain.SampleHeight`, which knows nothing of holes. Only what can actually end up in the pit changes: **dropped items and carcasses** use a dig-aware ground height (the dug-out floor or steps inside a cut). The Hand Cart can't be pulled into a cut (blocked like the animals). The rest stay as they are.

### The models
- **Exterior** (mound, timber front, door frame, retaining logs, vent pipe, apron): Mike's ComfyUI model from his reference picture, fitted like the tanning vat: decimated, scaled so the doorway is 1.1 m, the baked-in door and the stakes cut off.
- **Interior** (passage, steps, log room, shelves) and the **dig stages** (the earth pit at depth, its front ramp, the spoil heap): made in Blender to the numbers above, textured to match.
- Colliders stay in code (walls, roof, a smooth ramp collider under the visible steps so walking down is smooth), as the cellar's are today.

### Dirt and the heap
- `dirt` is a new Material item (Resources/Items/Materials), with a market row (Trading Post) and a Ledger category, like Clay and Sand.
- The Dirt Heap is a new PileKind, appended at the end of the enum (saves keep their numbers). It is a storage pile like the Rock Pile: it holds Dirt and Stone, takes Dirt with R, gives Stone then Dirt with E, and is drawn as an earth mound that grows with its load (primitive first, a Blender model after). Its size and the heap's spot are the cellar site's to choose; a later dig kind reuses it.
- The site's Shovel step adds to its heap per blow (the heap found by the site's id; made if missing). Stone every sixth blow comes from a pure rule (blow number), so it is the same on every dig and testable.
- Plain-ground digging is a new Shovel target "open ground", answered after every existing Shovel target (sites, beds, clay, banks), so nothing that digs today changes. Its blows-per-Dirt and Stone chance are pure rules.
- Raised bed filling and the worn-bed top-up live in GardenRules beside the Fertilizer rules.

### Old saves
- A finished cellar in an old save becomes the sunken one (Claude's call: one kind of cellar, and the old art is being replaced anyway). Its food stays. A homesteader saved inside one is placed just outside its door on load.
- A half-dug Root Cellar Site keeps its progress: the pit opens to that depth on load. It gets a heap for the blows still to come only (no back-pay for blows made before the update). Its Dirt cost applies to what it still has to be delivered; a site already fully stocked under the old cost is not asked for Dirt.

## 8. Testing
- Edit-mode: the cut rules (outline, depth per progress, grid snapping, the hole always inside the apron), restore on removal, rebuilding from saved states, dig-aware ground height, the 60 blows; the heap (Dirt per blow, Stone every sixth, E order, R takes Dirt only, empty heap removed); plain-ground digging (4 blows a Dirt, the Stone chance, what counts as open ground, the existing Shovel targets unchanged); the cellar's 30 Dirt; raised-bed fill using 4 Dirt (and old filled beds untouched); the 2-Dirt top-up.
- In play (Claude, then Mike): dig a site and watch it deepen; build it; walk down and in; store food; save and load (finished, half dug); take it down and see the ground close; look for gaps and edges from outside, from the steps, at night and in rain; check the frame rate near it.

## 9. Left to the builder
- Exact cut outlines and the apron's width, within §6.
- How the pit's earth and the spoil heap look at each stage.
- Where in the code the animal "blocked" check goes, following each animal's existing obstacle rules.

## As built (2026-12-24, before Mike's play test)

Where the build differs from the numbers above, found in the play check:
- **The apron is bigger:** 4.8 m wide, from 2.8 m in front of the door face to 5.2 m behind it (about 6.6 m back from the door). Opening only the cells whose centre was near the dug-out left grass over the first steps, so every cell that reaches over the dug-out is now opened (a 0.7 m margin), and the dirt ring must cover them all.
- **The ring and the mound follow the ground:** they are meshes at the terrain's own height (GroundSkirt), not flat slabs, because the property slopes about 0.1 m a metre where the cellar was tried.
- **Cell art:** Mike's Root Cellar_00003 has a door about a tenth of its mound's width; at a 1.1 m door the mound would be about 9 m across. The primitives stand in; the November art is backed up and out of the game.
- **Ledger:** every ruling is in .superpowers/sdd/2026-12-24-terrain-digging/progress.md.
