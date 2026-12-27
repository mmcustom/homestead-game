# The Well's Shaft, Sunk into the Ground - Design

Date: 2026-12-26. Status: approved by Mike ("sounds right, proceed"). Builds on the ground-cut system (docs/superpowers/specs/2026-12-24-terrain-digging-design.md) and the sunken saw pit and vat (2026-12-26-sunken-saw-pit-and-vat-design.md).

## Intent

Every hand-dug well already has its own depth to water (Well Water Table: 1.5 m by the creek up to 9 m on high ground, tiers Shallow, Medium, Deep), but nothing shows it: the site is a flat dark disc that widens as it is dug and the finished well's water sits just under its stone ring. Mike wants the well dug like the cellar, saw pit and vat: a real shaft that goes down as you dig, to that well's own depth, so a hillside well is visibly a deep dig, and once built you look down a stone-lined shaft at water far below.

## Goals

- **Digging:** from the first Shovel blow the shaft opens in the terrain and goes down with the dig progress to the well's own depth (`depthToWater`, saved on the pile). Earth walls round it, a dirt rim over the terrain hole's edge, and the invisible guard rail of the pits (layer 2, 0.9 m) round the open hole from the first blow. The homesteader digs from the rim and cannot fall in.
- **Dirt:** the earth goes on a Dirt Heap beside the shaft (the pits' heap, tied by jobCount): Shallow 10 Dirt and 2 Stone, Medium 20 and 4, Deep 30 and 6 (an old well with no depth counts as Medium).
- **The lining Stone** still shows as a ring of stones at the rim as it is delivered.
- **The built well:** the shaft is lined with stone all the way down; the water disc sits at the well's real depth below the rim and rises and falls a little with how full the well is (and browns when contaminated, as now). E draws water as now. The windlass, posts, roof and the stone ring at the top are unchanged.
- **Old saves:** a well built before depth existed (depthToWater 0) opens at 4.5 m. No new save fields.

## Non-goals

- Climbing down into the shaft; a working windlass rope; water you can see seep in while digging.
- The Drilled Well (it stays a pipe and pump).
- Changing the well's tiers, blows, Stone, litres or recovery.

## Anti-goals

- A shaft you can fall down, or one that leaves the homesteader stuck in it.
- Sky, grass or a flat lid showing in the shaft from the rim.
- A save that loses a well's water or contents.

## Approach (only one sensible)

Reuse the sunken-pit path: a new ground-cut shape `well` (dug rect about 1.1 m square, the round lining set inside it), drawn by the same after-art helper that draws the pits (ring, walls, floor, guards), with the depth taken per pile (`depthToWater`, 4.5 m for 0) rather than per shape. The other options were a custom round hole mesh (the terrain's holes are square cells, so the rim would be the same) or showing only a fixed shallow shaft (loses the point Mike wants: the real depth).

## Parts decided

- Dug rect: about +-0.55 m square, so the built well's stone ring (radius about 0.62 m) covers its corners; the apron follows the pits' rule (dug + 0.7 m margin + 0.67 m cell reach), about 3.9 m square, sodded on the built well.
- Depth while digging: depth to water x dig progress; built: depth to water.
- Lining: an octagon of stone-faced slabs from the rim down to the water, inside the dug rect (drawn after the art, so it is the same with or without Mike's well model).
- Water disc: at minus depth to water, plus up to 0.3 m with the fill.
- Placement: the pits' rim spacing applies to the well too (wells and outhouses keep their existing setbacks).
- The well model (structure_well): trimmed in Blender like the saw pit if anything of it lies across the shaft's top.

## Left to the builder

The exact lining look (texture tiling), the interaction box (the pits' floor-to-just-under-the-rim box for the site; the built well's box unchanged), the heap spot, and how the depth is passed to the shared drawing and GroundCuts (per pile).