# Modular Buildings — Design

Date: 2026-12-11. Status: **built, awaiting Mike's playtest** (approved by Mike 2026-12-11; built the same day from the plan in `docs/superpowers/plans/2026-12-11-modular-small-cabin.md`). Art for every required Small Cabin piece is done (`Art/Blender_Work/mod_log_wall/`).

## 1. Why

Building today is one job: place a Site, stock it with every material, then hold click with the Hammer while one bar goes 0→100%, and the finished building pops in. Mike's reasons for changing it (his words, condensed):

- **It feels flat.** One long hammer hold is the whole experience.
- **You can't see progress.** The building doesn't go up in front of you.

The fix: a building is a **set plan made of pieces**. Each piece needs its own materials and is hammered into place on its own, so the building rises piece by piece. When every required piece is built, the structure is complete.

## 2. Decisions (Mike's)

| Decision | Choice |
|---|---|
| Plan or player design? | **Set plan.** The building always comes out the same. Player design is not in scope. |
| Optional add-ons | **Later** — porch, shutters, flowerboxes and the like, as optional pieces. |
| Materials | **Each piece needs its own materials.** Haul for the next piece, hammer it, repeat. A half-built building waits. |
| Interior | The cabin must be **large enough for a bed and other furnishings** once complete. |
| Fireplace | **Not required** to finish the cabin. It helps in winter / cold. |
| How it's built | **Approach B — reusable blueprint system** (see §4). |
| Art | Mike makes the piece models himself (Blender / ComfyUI) between sessions. A first Modular Cabin set already exists in `Art/Modular Cabin/`. |

## 3. Goals, non-goals, anti-goals

**Goals**
- Small Cabin built piece by piece from a blueprint, every unbuilt piece shown as a see-through ghost in its final spot.
- Visible, satisfying progress: each piece is its own short hammer job with its own % bar.
- One system that any other building can use later by adding art + a blueprint, with no new code per building.
- Blueprint values (pieces, order, materials, hammer time) editable by Mike in the Unity Inspector.

**Non-goals (this round)**
- Converting any building other than the Small Cabin.
- Player-designed layouts, free placement of walls, snapping arbitrary pieces.
- Building the optional add-ons (porch, shutters, flowerboxes, interior wall, ladder, stairs). The system must *support* optional pieces; the content comes later.
- Placing furniture inside the cabin (the room just has to be big enough for it).

**Anti-goals — it fails even if it "works" if:**
- A half-built cabin gives shelter, rain catchment or sleep benefits it shouldn't.
- Existing saves lose a finished Small Cabin or the materials stocked in an unfinished Cabin Site.
- Frame rate drops noticeably near the cabin (see §7, model weight).
- On-screen text gets smaller or more crowded (Mike has trouble reading small text) — the per-piece info must stay at least as readable as today's site prompt.
- The other ~40 sites change behaviour.

## 4. Approaches considered

- **A. Stretch the current Site system** — add a "next piece" counter to Cabin Site, like the Kitchen's hearth → roof stages. Smallest change, but piece lists and costs live in code inside already very large files (`WoodManager.cs` ~220 KB, `PlacedStructure.cs` ~275 KB), and each later building adds more special cases. Rejected.
- **B. Reusable blueprint system — chosen.** Data describes the pieces; one generic modular-site component runs any blueprint. More upfront work, but every later building is art + data.
- **C. Each piece its own snapped object** — the free-form route. Overkill for a set plan and effectively the "player design" option Mike set aside. Rejected.

## 5. How it plays

1. **Place.** From the Build tab, the player places a **Small Cabin** blueprint site (free, no tool, same as placing a Cabin Site today). The whole cabin appears as a faint see-through ghost; the foundation ghost is highlighted as "next".
2. **Look at a piece.** Aiming at any ghost piece shows its name, its step, and what it needs, e.g.
   `Log Wall (Step 3 of 7: Walls)`
   `Logs 2 / 4 (6 in pack)`
   Pieces from a later step show `Build the Floor first`.
3. **Stock it.** R stores carried materials into the piece being looked at (only what it still needs). E takes them back until the Hammer has started on it — same rules as sites today.
4. **Hammer it.** When a piece is fully stocked, hold click with the Hammer. That piece's own % bar fills; when done, the ghost becomes the real model. Stopping partway keeps the progress.
5. **Steps.** Pieces are grouped into steps. Every required piece in a step must be built before the next step's pieces can be stocked. Within a step, any order.
6. **Complete.** When every **required** piece is built, the structure becomes the finished Small Cabin: shelter, sleep, rain catchment, eave snapping, the swinging door — everything a finished cabin does today.
7. **Optional pieces** (when they exist) can be stocked and built once their own step is reached, before or after completion, and never block completion.

### Small Cabin blueprint (first draft)

Size **6 m × 4.5 m inside (about 20 × 15 ft)**, up from today's 4 × 5 m. Walls are built from **1.5 m sections** (4 per long wall, 3 per short wall) plus 4 corner pieces — room for a bed, a table with two chairs and an end table, plus a fireplace, with a clear path from the door. **Door on a long side** (following Mike's art), so the roof slopes face front and back.

| Step | Pieces (required) | Art in hand |
|---|---|---|
| 1 Foundation | Stone footing: 4 front/back sections, 6 side sections, 4 corner blocks | `mod_footing`, `mod_footing_side`, `mod_footing_corner` (built) |
| 2 Floor | 12 plank floor tiles (1.5 m x 1.5 m) | `mod_floor` (built) |
| 3 Walls | 4 corners, 8 front/back sections (one is the door wall, windows where wanted), 6 side sections, window sashes | `mod_log_wall`, `mod_log_wall_side`, `mod_log_wall_corner`, `mod_log_wall_corner_mirror`, `mod_door_wall`, `mod_window_wall`, `mod_window_wall_side`, `mod_window_sash` (built) |
| 4 Gables | 2 log gables (one may have the small window) | `mod_gable_wall`, `mod_gable_window_wall` (built) |
| 5 Roof | Roof frame (ridge pole + purlins), 8 shake panels (4 per slope), 2 gable trims | `mod_roof_frame`, `mod_roof`, `mod_gable_trim` (built) |
| 6 Front steps | Log-crib steps up to the door (log crib, 4 risers, landing level with the floor) | `mod_front_steps` (built) |
| 7 Door | Door (hung last; uses the existing swinging door behaviour) | `mod_cabin_door` (built from Mike's model) |

**Steps and the porch (Mike):** if the porch add-on is built, the front steps move to the front of the porch. The porch deck is at the cabin floor's height, so the same steps piece fits there unchanged; nothing is rebuilt or lost.

Optional (later): Fireplace & Chimney (`mod_fireplace`, `mod_roof_chimney` — with it, the roof's chimney piece replaces a plain roof piece), Porch + Porch Roof + Stairs + Handrails + Posts, Shutters, Flowerboxes, Interior Wall / Doorway, Ladder.

**Fireplace (optional):** without it the finished cabin is sheltered but cold in winter until a fireplace, stove or the existing Cabin Propane / Electric Heater is added. Built, it gives the cabin hearth fire that the cabin gets today. *(My call: today's built-in hearth and slab move into the Fireplace piece; a cabin without one has no fire inside.)*

**Materials (my call — starting values, tune in the Inspector).** Today the whole cabin costs 20 Logs, 10 Branches, 15 Tall Grass, 12 Stone, 6 Clay. The bigger cabin costs somewhat more in total, spread across pieces, e.g.: footing — Stone + Clay; floor — Logs; each wall — Logs (+ Clay for chinking); each gable — Logs + Branches; roof — Logs + Branches (shakes are split from logs) + Tall Grass if we keep a thatch underlayer; door — Logs. Exact numbers set during building against playtest; everything stays buyable at the Trading Post per the standing rule.

**Hammer time (my call):** each piece is a short hold, roughly scaled to its material count, so the total time to build the cabin is about today's or a little more — the goal is more steps, not more grind.

## 6. How it's built (for the builder)

### Data: the blueprint
A `BuildingBlueprint` ScriptableObject per modular building:
- display name, footprint size, the PileKind it completes into (e.g. `Cabin`).
- ordered list of **steps** (name).
- list of **pieces**: id, display name, step index, required/optional, local position + rotation + scale, art prefab (swap point), ghost/primitive fallback size, material cost (item id + count list), hammer time, and optional "replaces piece id" (for the chimney roof swapping a plain roof piece).

### Runtime: the modular site
- New PileKind for the blueprint site (e.g. `CabinBlueprintSite`), placed through the existing Placement Mode / ghost.
- Saved state (on `WoodPileState` or a small companion record): per piece — built flag, stocked materials, hammer progress. Must round-trip through the existing save system.
- One generic component draws each piece as **built model** or **ghost**, gives each piece its own collider/interaction target so aiming picks the piece, and handles R / E / hold-click Hammer per piece by reusing the existing site rules (`Accepts` caps, `MaterialsLocked`, `AxeTool.UpdateHammering`, `MaterialCheckRules.SiteProgress` text).
- On completion, convert to the finished building through the same path a finished site uses today (`WellsAndOuthouses.FinishSite` / `CompleteCabin`), so shelter, sleep, rain catchment, eave snapping, door, heaters and dismantle all keep working.
- **Dismantle:** a finished modular cabin dismantles as today (Hammer, half materials back). A partly built site: the Hammer takes it down, returning everything stocked-but-unhammered in full and half of every built piece (my call, matches today's refund rule).

### Cabin size knock-ons
`Shelter.cs` hard-codes the footprint (`CabinWidth = 4`, `CabinDepth = 5`), wall/ridge heights, door on the +Z short wall, and roof maths that `RainCatchment` and the eave snap use. These must read from the blueprint (or new constants) for the 6 m × 4.5 m (inside) long-side-door layout. Existing finished cabins in old saves keep their old size and look (my call: a cabin flag or version on the save tells the two apart), so nothing in an existing homestead moves.

### Saves
- Finished Small Cabin in an old save: stays finished, old layout.
- Unfinished **Cabin Site** in an old save: stays the old kind and finishes the old way (my call — simplest, no lost materials). New placements use the blueprint.

### Art pipeline
- The `Art/Modular Cabin` pieces are image-to-3D output: each is **~700,000 triangles**, normalised to about 1 unit, and not made to a shared grid. A cabin of ~20 such pieces would be ~14 million triangles. Before use each piece needs: decimating to a game budget (my call: ~5–20k triangles per wall-sized piece, with normal maps baked from the high-poly), scaling to real metres, and pivots/edges trimmed so neighbours meet. This is Blender work and is the main risk to the schedule.
- **Wall module: 1.5 m wide × 2.7 m tall × 0.3 m thick** (9 log courses of 0.3 m; side walls half a log higher, with staggered corners; doorway 1 m × 2 m clear above a 0.3 m floor), plus a corner piece with overhanging log ends. Origin bottom centre, outside facing Blender -Y. Logs are exact at both section ends and the texture repeats every 0.75 m, so sections meet with no visible seam.
- **Structural pieces are modelled to size in Blender** (floor, walls, door/window walls, gables, roof, footing); image-to-3D was tried on the log wall and produced a multi-sided box with interior junk, unusable as a tiling piece. **Stand-alone pieces** (door, shutters, flowerboxes, fireplace, chimney, porch posts/rails) can still come from ComfyUI after decimation and scaling.
- First piece done for review: `mod_log_wall` (3,572 triangles) and `mod_log_wall_corner` (6,856), with log, end-grain and chinking textures in HDRP basecolor/normal/mask form.
- Until a piece's real model exists, its primitive fallback shape stands in (the standing "one swap point per visual" rule), so the system can be built and played before all art is cleaned up.
- Credits/licensing: these are Mike's own models — nothing to add.
- **Art checklist:** each modular piece (cleanup of existing ones, and missing ones such as the stone footing) is tracked in `05_Documentation/Game_Systems/Art_Checklist.md`. Mike's local AI assistant reads that file directly, so its layout must not change: sections start with `## ` headings; items are `- [ ]` (needed) or `- [x]` (done); the "Refreshed YYYY-MM-DD" line stays near the top (and is updated on each edit); finished work goes under headings that start with "Done". New modular items are added in that same style (e.g. a `## Modular Cabin pieces` section).

### Journal / know-how
Per the standing rule, the in-game journal's cabin entry and tips are updated to describe building piece by piece.

## 7. Risks

- **Model weight and fit** (above) — the biggest one.
- **Readability:** one prompt per piece must stay large and short.
- **Old saves:** two cabin layouts in the code until old saves age out.

## 8. Left to the builder
- Exact class/file names and where the per-piece save data lives.
- Exact material numbers and hammer times (starting values, tuned in playtest).
- Wall module width and piece count per side, once the first walls are cleaned up.
- Whether the footing is one piece or one per side.
- How the "next step" ghost is highlighted (tint/outline), within the readability anti-goal.
