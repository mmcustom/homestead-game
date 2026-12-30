# Creek Rising - Playtest Checklist

PASSED 2026-12-29 (Mike: "everything looks good"). Found in the playtest and fixed: the minimap vanished on loading a save with dug ponds; electrical panels hung off the walls.

Spec: docs/superpowers/specs/2026-12-29-creek-rising-design.md. Branch: creek-rising.

The debug rain keys (RainDebugControls) push the creek up; skipping hours or sleeping lets it drain.

1. [x] Calm day: the creek looks just as before (same width, same height, no water on the banks).
2. [x] Force heavy rain until the creek is at High water: the water climbs the channel, up to about 0.3 m.
3. [x] Keep it raining into a flash flood: the water tops the low banks and spreads over low ground beside the creek, up to about 6 m out where the ground is low enough. It never hangs in the air over higher ground.
4. [x] Look at the top of the creek by the spring pool and at its mouth into the Bass Hole: no step or gap in the water at any level.
5. [x] Wade onto a flooded bank, ankle deep: in a flash flood you are pushed downstream and can be knocked down, as in the channel; at high water you are slowed.
6. [x] Try to build or place something on flooded ground: refused. Drop an item there: refused ("in the water"). Drink and fill from the floodwater.
7. [x] Sleep through a flood: the wake-up line says how high the creek got ("... It rose about 0.8 m.").
8. [x] Let it drain: the water goes back down into the channel over the next hours.
9. [x] Frame rate steady walking along the creek in a flood.

Report anything odd with a screenshot.
