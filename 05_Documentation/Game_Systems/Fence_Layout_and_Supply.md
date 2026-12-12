# Fence Layout and Supply (design, 2026-12-07)

Status: approved by Mike 2026-12-07; built 2026-12-07 (plan docs/superpowers/plans/2026-12-07-fence-layout-and-supply.md), awaiting Mike's playtest. Replaces the panel-by-panel fence placement of slice GB4a (Gardening_Basics.md section 6, FenceRules.cs).
Adds the Split Rail Fence (Art_Checklist.md: "Looks and boundary", Mike 2026-12-07).

## Why

Mike (2026-12-07): building a fence one section per trip to the Build screen is tedious. He wants to lay a whole fence out at once as a site,
then build it section by section, carrying the materials out to it. He picked supply option C: one materials pile serves the whole line, the
same idea as the Pole Barn feeding anything built within 50 m (BarnRules.FeedRadius).

## Goals

- Lay out a whole fence line in one go: sections chain end to end as you go.
- The last section stretches or shrinks to close onto the start or another fence end; or you click to stop and leave the line open.
- Gates go in two ways, both supported (Mike): a key during layout makes the next section a gate, and afterwards any planned (unbuilt) section can be
  swapped for a gate and back.
- The plan stands as a site in the world. Each section and gate is then built on its own with the Hammer.
- Materials come from a Fence Supply pile (or a Pole Barn, or your pack) within 50 m of the section, so you carry the materials to the line once and
  build along it.
- Works for every fence type: Wattle, Deer, Split Rail, and Gates in any of them.

## Non-goals and anti-goals

- No auto-building: the player still hammers every section.
- An unbuilt site keeps nothing out and never counts toward a closed ring (raids, gate heights and protection see built sections only).
- No refund puzzle: nothing is spent until a section is built, so cancelling or clearing planned sections costs nothing.
- Must not break fences already standing in saves: they stay as built sections, and new layouts snap to their free ends as today.

## How it plays

### Laying out (Placement Mode, fence layout)
1. Build screen, pick a fence type (Wattle, Deer, Split Rail). The ghost appears as today: on its own centred on the aim and turned by the mouse wheel,
   or snapped to a free end within 1.6 m (built or planned).
2. Left click sets the first section. The next ghost section starts at its far end and runs toward the aim; each click adds one more. Sections run at
   full length.
3. When the next section's far end comes within CloseMetres (0.8 m) of the line's own start or another free end, it snaps there and stretches or
   shrinks to fit (from MinLength 0.3 m up to the full length plus CloseMetres). If the gap is longer than that, it adds full sections first so only
   the last one is fitted. A click then closes the ring and ends layout.
4. G toggles the section under the ghost between section and gate (gate keeps its own 2.4 m length; the fitted last section can be a gate only if
   the gap fits a gate within the same stretch range).
5. Right click removes the last planned section (undo). Enter, or a left click on the line's own last end, ends the line open. Esc ends layout,
   keeping what was laid (it costs nothing). Reach still limits each click to 6 m from the player, so long lines are laid while walking.
6. Each section's rules are the same checks as today (CanBuildFenceAt: ground, water, slope, trees, beds, other structures, fire) and turn the
   ghost red with the same reasons. A red section can't be added.

### The site
- Each planned section or gate is a Fence Site: a faint ghost of the finished panel on the ground (stakes and string look, shared material),
  with its type and length.
- Aim at a site: "Wattle Fence site (2.4 m) - hold click with the Hammer to build. Needs 4 Sticks, 6 Branches (have: pack 2, supply 20)".
- E on a planned section or gate: swap section <-> gate. Hold F (or the existing dismantle prompt) on a site: clear it (free).

### The supply
- Fence Supply pile: a new free storage marker (Build tab, Fences), holding any fence material (Sticks, Branches, Logs, Lumber, Cordage, Wire Mesh).
  Opened with E like a Storage Bin's transfer screen. Its own small model (a few stacked rails and stakes); placeholder until art exists.
- A section draws, in order: your pack, then Fence Supply piles within 50 m, then Pole Barns within 50 m (nearest first; BarnRules.Allocate does the
  split).
- Materials are taken on the first Hammer blow (then locked in, like a staged site's buildProgress), so walking away mid-build loses nothing.

### Building
- Hold click with the Hammer at a site: a few blows (6 for a section, 8 for a gate) and the site turns into the finished panel, exactly the panel
  today's build makes (same kinds, same saves), so rings, raids, gate heights and swinging gates work unchanged.
- Not enough materials: "Need 2 more Logs - bring them to the Fence Supply or your pack".

## Split Rail Fence
- New type: a zigzag-free straight split rail (Mike's split rail fence.glb and split rail gate 1.glb), about 1.2 m tall, 2 Logs per section (Logs
  split into rails; Mike may change the cost).
- Keeps nothing out: it marks a boundary only. A ring with any split rail in it protects against neither rabbits nor deer.
- Its gate matches it: the Split Rail Gate (2 Logs, 1 Cordage), split rail height; a gate beside split rail is split rail height (GateHeight gains the case).

## Approaches considered
- A. Each section a small staged site with materials delivered to it. Most carrying, closest to the well and shed.
- B. Plan marks only, built straight from the pack. Simplest; heavy sections need one full load each.
- C. One supply pile feeds the line within 50 m, like the Pole Barn. **Chosen by Mike**: matches the barn rule and keeps the carrying to one place.

## Calls made by Claude (check these)
- Supply radius 50 m, the same as the barn; Pole Barns feed fence sites too; the pack is used first.
- A new Fence Supply pile rather than reusing the Wood Pile, because the Wood Pile seasons wood and does not hold Wire Mesh, Lumber or Cordage.
- Blows: 6 per section, 8 per gate. Split rail 2 Logs per section, gate 2 Logs + 1 Cordage.
- Layout keys: left click add, right click undo last, G gate, Enter or click the last end to stop, Esc leave layout.
- The fitted last section ranges 0.3 m to 3.2 m (full plus 0.8 m); longer gaps get extra full sections.
- Planned sites never protect anything or set gate heights until built.

## Left to the builder
- Saved as WoodPileState with a new PileKind FenceSite (appended to the enum); its type in an appended field and its length in jobHours as panels do.
- The finished panel replaces the site in place (same position, yaw, length).
- Placement Mode gains a layout state; FenceRules gains the chained-placement maths (pure, edit-mode tested) and the split rail type.
- Fence Supply transfer screen reuses the Storage Bin's.
- Tests: chaining, closing stretch and shrink, extra sections for long gaps, gate toggle, unbuilt sites ignored by Rings/ProtectionAt, supply
  allocation order, split rail protects nothing.
