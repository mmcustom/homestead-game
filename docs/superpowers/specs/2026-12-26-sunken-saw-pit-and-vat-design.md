# Sunken Saw Pit and Tanning Vat - Design

Date: 2026-12-26. Status: **approved by Mike 2026-12-26** ("yes, run with it"). Decisions marked *(Mike)* are his; the rest are Claude's calls, open to correction.
Builds on `docs/superpowers/specs/2026-12-24-terrain-digging-design.md` (the ground-cut system and the Dirt Heap).

## 1. Why

- The Saw Pit and the Tanning Vat are dug-in buildings that stand on top of the grass. Both already have a Shovel step (20 and 10 blows) that changes nothing you can see.
- They are the next pieces on the ground-cut system *(Mike, 2026-12-24 order: cellar, then saw pit and vat, then the well's shaft)*.
- Claude's reading: same reason as the cellar - dug-in buildings that sit on the grass break the homestead feel.

## 2. Decisions

| Decision | Choice |
|---|---|
| Can you climb down into the saw pit? | **No: guarded** *(Mike, taking Claude's pick)*. The frame and a low bank or rail keep you out; the pit is seen, not entered. Sawing stays from beside it. |
| Saw pit depth | About **1.8 m**, the trench 3 m by 1.5 m under the frame (SawPitRules' footprint). |
| Vat | The trough sits **down in its pit**, rim just above the grass, about **0.8 m** deep, with a small dirt apron round it. |
| Dug earth | **A Dirt Heap beside each**, as the cellar's: 1 Dirt per blow, a Stone every sixth blow (saw pit about 20 Dirt and 3 Stone, vat about 10 Dirt and 1-2 Stone). |
| Watching it dig | The first blow opens the hole, each blow deepens it (as the cellar). |
| Taking down | The ground fills back in, built or half dug. |
| Old saves | Built pits and vats become the sunken kind, contents kept; half-dug sites open to their depth. **No new save fields.** |
| Animals, Hand Cart | Steer round the holes (the cut "blocks", as the cellar's). |

## 3. Goals, non-goals, anti-goals

**Goals:** the saw pit is a real trench under its frame; the vat is a trough sunk into the ground; both open and deepen as they are dug; dirt and a little stone come out.

**Non-goals:** walking into the saw pit or a bottom sawyer; any change to sawing, stripping bark or tanning; the well's shaft (next round); free digging.

**Anti-goals (fails even if it works):** you can fall into the saw pit or get stuck; you can see through the ground or a sky gap at a hole's edge; a save loses a pit, a vat or their contents; taking one down leaves a scar; the vat's water or the pit's logs float above or sink below where they should; frame rate drops; any other site behaves differently.

## 4. Approaches

- **A (chosen): the cellar's way** - a hole cut in the terrain for each, filled with a made-to-measure dug-out (earth walls and floor), its jagged edge under a rim (the pit's banks, the vat's apron). Reuses GroundCuts and the Dirt Heap as they are.
- B: lower the terrain's heights - too coarse (0.94 m grid) for a 1.5 m trench or a 0.9 m trough.
- C: models with painted "holes" on top of the grass - no real depth from close up; ruled out with the cellar (Mike's "recess into the ground").

## 5. How it plays

- **Saw Pit Site:** mark out as today. The first Shovel blow opens a shallow trench and starts a Dirt Heap beside it; each blow takes it deeper, to 1.8 m at 20 blows. Stock 6 Logs and 4 Branches, hammer it up as today. The finished pit: the log frame (sills and cross pieces) spanning the open trench, the log on top, the earth banks along both sides and a rail or log at each end, so you cannot step in. Sawing unchanged.
- **Tanning Vat Site:** the same, 10 blows to about 0.8 m. Built, the trough stands down in the pit, its rim a hand's width above the grass, a dirt apron round it; the bark water and lid as today.
- **Heaps:** E takes Stone then Dirt, R puts Dirt back, empty heaps vanish - exactly the cellar's heap.

## 6. Left to the builder

- Exact cut outlines (within the footprints above), bank and apron sizes, the dug-out models (Blender, textured like the cellar's pit), and where the heap stands (clear ground beside, as the cellar's).
- Whether the existing art needs refitting so its feet sit on the trench edges and the trough's base on the pit floor (expected: the vat's model moves down; the saw pit's earth bank becomes the hole's rim).
- Colliders: the guard (banks, end rails) must stop the player at the edge; the cut must block animals and the cart.

## 7. Testing

- Edit-mode: the two new cut shapes (outline, depth per progress, holes inside the rim), DugKinds include the four kinds, the heap's Dirt and Stone per blow for both, old built and half-dug states rebuild their cuts, the vat's contents and the pit's logs unchanged.
- In play (Claude, then Mike): dig each and watch it deepen; build; try to walk in (blocked); saw and tan as before; take down (ground closes); save and load half dug and built; look at the edges from close, at night and in rain.
