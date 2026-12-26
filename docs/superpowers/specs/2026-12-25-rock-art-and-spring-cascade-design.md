# Real rock art, the South Ridge rock face, and a Spring Hollow cascade — Design

Date: 2026-12-25. Status: **approved by Mike 2026-12-25** ("run with it"). Decisions marked *(Mike)* are his; everything else is Claude's call, open to correction. Short design (small change).

## Why

- The ground rocks look rough next to the realistic art style: three near-identical, smooth, pale rocks with fake-looking seam lines, and the Rock Storage ring is egg-shaped pebbles *(Mike: "that rock ring looks very generic")*.
- Mike already owns better rocks: Unity's Terrain Demo Scene (HDRP) rocks and NatureManufacture's Forest Environment beech forest stones. He wants **a mix** of them *(Mike)*.
- Some rocks should make **a small waterfall / water feature** and fit the **mining** work, with the big ledge used on a hillside **wherever it looks most realistic** *(Mike)*.

## What exists today

- `StonePlacer` (Homestead > Place Stone) lays out ~480 hand-pickup loose stones (25–42 cm, ids kept stable for saves) plus the **Rock Outcrop** on South Ridge's steepest south face: 8 boulders (1.5–3.2 m) with `RockDeposit`, mined with the Stone Pick Axe, and 10 loose stones at its foot.
- All of them share one material (`Assets/Art/Rocks/Stone.mat`) and three meshes (`Rock A/B/C.asset`, ~1 across, flat bottom near -0.17, top near 0.5). Homestead > Art > Apply Rock Art swaps art in place without moving anything.
- Water: the spring in Spring Hollow (north, low) is the creek's head; the creek runs gently south and west to Bass Hole. No natural drop exists.

## Approaches

- **A (chosen): swap art in place, then dress two spots.** Keep every stone's position, id and collider; give rocks per-rock pack meshes and materials; add the ledge to the existing outcrop and build a small dressed cascade in Spring Hollow. No save changes, nothing re-placed.
- B: re-run Place Stone with new shapes. Simpler code, but the random layout would shift and save ids could hide the wrong stones. Ruled out.
- C: hand-place everything in the editor. Most control, but not repeatable and loses the placer's rules. Ruled out.

## The design

**Loose stones (all ~480).** NatureManufacture beech forest stones in three shapes (Claude's pick: #5, #14 and #1, normalised to the placer's ~1-across size), sharing the pack's one material. Stones within a few metres of water use the pack's mossy/leaf-blend version of the material where it reads well. Same positions, ids, sizes, colliders and pickup behaviour.

**South Ridge rock face (the hillside, the mining tie-in).** The Terrain Demo **Rock D ledge** (about 11 m long, ~2.5 m tall above ground after sinking) is set into the outcrop's slope as an exposed rock face, its long side across the slope facing downhill, sunk so it reads as bedrock coming out of the ridge. The 8 boulders become a mix of Terrain Demo **Rock B, Rock C** and NatureManufacture **#1, #6**, each with its own material, at their current positions and sizes. `RockDeposit` stays on the outcrop: mining Stone with the Stone Pick Axe works exactly as today. (Later, ore deposits can come from rock faces like this one, in regions where that is realistic.)

**Spring Hollow cascade (looks and sound).** Where the spring emerges at the creek's head: a short low rock face of mossy stones (NatureManufacture #10, #2 and a Terrain Demo Rock C), a thin trickle falling about 1 m into a small rock-lined pool, and a looping running-water sound that fades with distance. A few mossy stones line the first stretch of the creek. Decorative only this round: no new gameplay, no water wheel *(the "what's it for" question was left open; Mike approved the decorative version)*.

**Rock Storage ring and the carried Stone.** The ring's stones and the Stone item's model use the small NatureManufacture stones (#14 and #11) with the pack material, so piles and the ring look like real fieldstone.

**Kept:** Mike's Blender rocks (world_rock_a/b/c) stay in the project as the fallback art.

## Goals, non-goals, anti-goals

- Goals: every rock on the property looks realistic and varied; the ridge face reads as natural bedrock; the hollow has moving water you can hear.
- Non-goals: a water wheel or water power; drinking from the cascade; new mining mechanics or ores; terrain reshaping beyond tiny local tweaks around the cascade.
- Anti-goals (fails even if it works): any loose stone moves, disappears or changes id in an existing save; the outcrop stops being mineable; rocks float or show their undersides on slopes; frame rate drops (hundreds of stones must stay instanced and use LODs); the Overgrown Terrain Demo rocks (custom shader, ~10 m tall) are used.

## Constraints

- Unity 6 HDRP; both packs are already in the project and HDRP-ready; RockFREE (built-in pipeline) is not used.
- Standing rules: one swap point per new visual; credit both packs in the credits; keep Art_Checklist.md updated.

## Left to the builder

- Exact normalising (pivot, scale, sink depth) of each pack mesh so it matches the placer's expectations and RockArtTests (updated as needed).
- Exact spot and turn of the ledge within the outcrop, and of the cascade within Spring Hollow, judged by screenshots.
- How the trickle is drawn (a simple animated water strip or particles) and which sound clip; the LOD choice per rock.
