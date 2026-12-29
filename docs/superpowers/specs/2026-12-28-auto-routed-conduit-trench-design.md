# Auto-Routed Conduit Trenches (panel A to panel B) - Short Design

Date: 2026-12-28. Status: approved by Mike ("yes, run with it"). Amends 2026-12-27-buried-utilities-design.md, step 2 of "Laying a run".
Decisions marked *(Mike)* are his; the rest are Claude's calls, open to correction.

## Intent

Laying out a conduit trench point by point doesn't work in play: Mike couldn't get a green line at all (screenshots 2026-12-28: "aim at the ground"
while aiming at grass, and "it would cross another trench" beside the barn). Mike's ask: once the panels are mounted, the trench gets laid out
automatically from panel "A" to panel "B" *(Mike)*. Trenches stay real work: the game only stakes the line; digging, conduit, wire, filling and the
breakers are unchanged.

Why the manual layout fails today (findings): `TrenchLayout.Aim` accepts only a `TerrainCollider`, so dug ground, ground cuts and anything else with a
collider read as "not ground", and those are exactly the spots beside buildings. The 1.6 m keep-apart (`TrenchRules.LineClear`) leaves little room near
walls that already have runs or digging. `TrenchRules.MaxLength` is 80 m while the utilities design says 150 m.

## Approaches

- **A (chosen): stake from the panel.** E on a fitted building panel (B) offers "Stake trench from..." the Power Shed or any powered building's panel (A);
  the game routes and previews it; a click stakes it. Picked because both ends are known exactly (no wrong-ends guessing at conduit time) and it uses
  the panels Mike already has to fit first.
- B: auto-stake the moment panel B is fitted, always from the Power Shed. Fewer steps, but can't choose a cabin panel as the source (2.0 of the
  utilities design) and surprises the player with a trench they didn't ask for.
- C: keep manual layout, just fix the aim check. Least work, but Mike asked for automatic, and clearance near walls stays fiddly.

## Design

1. Fit panels as now (PanelFitting, unchanged).
2. **E on a fitted panel without a run** opens a short list: "Stake trench from: Power Shed main panel / <each building with power>". Panels already
   fed, the well's disconnect (feeds nothing) and unpowered buildings aren't sources. If no source exists, it says so.
3. **Preview:** a line on the ground from just outside the wall below A's stub-up to just outside the wall below B's (the existing ramped trench ends
   sit there; the strut and sweep connect up the wall as now). Green when it may be staked, with length and bends; red with the reason
   (no way around something, too long, too steep, too many bends).
4. **Router (Claude's call):** a grid search (0.5 m cells) over the ground between the two ends, avoiding buildings, trees (1 m), water, other trenches
   (1.6 m, waived within 3 m of a shared shed/building wall, as the utilities design already allows side by side), and slopes over 25 degrees;
   prefers straight legs, then simplifies the path to at most 8 bends with legs of at least 1 m. Every result is re-checked with the existing
   `Earthworks.TrenchLayoutProblem`, so the router can't stake something the rules forbid.
5. **Accept/redo, no editing** (Claude's call; Mike didn't ask for editing): left click stakes it, Esc / right click cancels. If the route is red,
   the player can fix the obstacle or use the manual layout.
6. The staked trench **records its two panels** (source and target). Laying the conduit (E on a stake) uses those, not a guess from the trench ends.
7. **Length limit:** cable trench limit raised from 80 m to 150 m to match the utilities design (Claude's call, from Mike's approved 150 m).
8. **Manual layout stays** in the Build tab as a fallback, with its aim fixed: any hit whose point is on or within 0.2 m of the terrain surface counts
   as ground (so dug ground, cuts and grass detail work), ignoring the player and held tool.
9. **The electrician crew** uses the same router for its trenches.
10. Old saves: trenches without recorded panels keep working by their ends, as today.

## Goals, non-goals, anti-goals

- Goals: a green, stakeable conduit trench from panel to panel with one key press and one click, for every wireable building in normal layouts.
- Non-goals: dragging or editing an auto route; pipe-trench auto routing (water round comes next and can reuse the router); branching runs.
- Anti-goals: a staked route that the trench rules would reject; a route through a building, tree or water; any existing trench or run breaking.

## Left to the builder

Grid cell size and the route-cost weights, how far out from the wall the trench end sits, the list's look (reuse the existing E-menu style),
prompt wording, and the Know-how text.
