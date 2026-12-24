# Wall Tool Rack: design

Date: 2026-12-23. Status: **approved by Mike 2026-12-23** ("sounds good, proceed"). Decisions marked *(Mike)* are his; everything else is
Claude's call, for Mike to correct.

## Why

Mike has a wall tool storage model (`ComfyUI/Assets/Props/Wall Tool Rack_00002.fbx`, from his reference pictures of a slotted-upright
garage wall with shelves, hooks, holster slots and a charger shelf) that he wants in the barn. The game already has a **Tool Rack**: a
branch-and-stick frame that holds Tools only, drawn with a bare peg per kind of tool. This is a second, better rack.

## Goals

- **A second, better rack; keep both** *(Mike)*: the branch Tool Rack stays as the early one.
- **Its own tool storage** *(Mike)*: R hangs what you carry, E opens a screen to take things off.
- **Build it and place it** *(Mike)*: set it against any wall, like the furniture, in the barn, the cabin or anywhere.
- **The cordless tools and the charger too** *(Mike)*: it holds the cordless tools and Battery Packs, and a Battery Charger can be fitted to it.
- The tools show on it, each in its own spot, as the tool's own model.

## Non-goals

- True wall-hanging placement (nothing in the game hangs on a wall yet). The rack's uprights reach the floor; it stands like a bookshelf.
- Changing the branch Tool Rack.
- Weapons on the rack, a lock, or tools wearing out.

## Anti-goals

- Nothing is lost: picking it up gives back everything on it and the charger.
- The stand-alone Battery Charger keeps working exactly as now.
- No frame hitch: the hung tools are built when the rack's contents change, not every frame.

## Approaches considered

- **A. A set-up piece that is also a store (chosen).** The furniture's Table is already both: set up from the Build tab, picked up whole
  with the Hammer, and a small store drawn with what it holds. The rack is one more such piece, a new placed kind, with its own drawing.
- B. A placed structure (like the branch Tool Rack and the Battery Charger, built with the Hammer from a site). It can't be picked up and
  moved whole, which "build it and place it like furniture" wants.
- C. Make the charger stay a separate object you stand on the rack's shelf. Two things to aim at, and the packs it charges wouldn't be the
  rack's own (Claude's pick: A with the charger fitted into the rack; Mike agreed).

## The design

### Getting one (Claude's calls)

- **Craft tab**: 6 Lumber, 2 Iron Bars, 1 Box of Nails. (The Workshop bench was first proposed, but it only takes Logs, Branches and
  Cordage; the Craft tab already makes the Mattress Bed from other items.)
- **Trading Post**: $180, stocked; sold back at two-fifths, like the beds.
- Weight 30 kg (lumber and iron); in the pack it is the item `wall_tool_rack`.

### Setting it up

- Build tab, Home and Shelter: "Wall Tool Rack", **Set Up**, the furniture's ghost and rules: footprint 2.4 m x 0.35 m, 1.9 m tall, on a
  level floor, the mouse wheel turns it.
- **Against a wall**: if a solid surface stands behind it within 0.3 m (straight back from its back edge), it slides back flat against it.
- With the Hammer, E picks it up whole, with everything on it and a fitted charger (into the pack, or beside it when the pack is full).

### Using it

- **Holds**: every Tool (the cordless tools are Tools), Battery Packs (charged and empty), and the Battery Charger (fitted, see below).
  Up to **20** items in all.
- **R** with something it holds in the pack: hangs the tools (the one in hand stays in hand), then puts the packs on. **E** opens the
  stores' transfer screen (the same one the Table uses).
- Prompt: "[Press E] Wall Tool Rack (12/20)", and R's line names what it does.

### What shows on it

- **Spots** (on the model, Claude places them): about 8 hooks for hand tools (top rails), 4 long-tool hooks on the right (shovel, rake,
  hoe, and the like), 4 holster slots for the cordless tools, and the bottom shelf for packs and the charger.
- Each **kind** of item shows once, in the first free spot that suits it (long tools to the long hooks, cordless to the holsters, packs and
  the charger to the shelf, the rest to the hooks; when its own kind of spot is full, any free hook). Extra copies are stored, not shown.
- Each shows as its own model: `tool_<id>` (hanging by its grip, working end down) or `item_<id>` (packs, the charger). An item with no art
  shows nothing; it is still stored.

### The charger *(Mike: include it)*

- R while carrying a Battery Charger fits it on the rack's shelf (a flag on the rack, the charger item kept as its contents so it comes back).
- A rack with a charger charges **one empty Battery Pack an hour** on it, when a powered, wired building is within 6 m (the stand-alone
  charger's rule and wording: `CordlessRules`, `CordlessTools.Hour`). Up to the charger's 4 bays' worth at a time.
- With the Hammer, R takes the charger back off.

### Art

- Mike's model, cleaned and cut from 700k to about 25k triangles in Blender, sized to about 2.4 m wide and 1.9 m tall, its back on the
  wall line, textures baked to the house HDRP set. `Resources/Art/structure_wall_tool_rack` and an icon. Art credit: Mike's own.

## Saving

- A new placed kind appended to `PileKind`; contents as any store. The charger flag on `cropFlags`. Old saves load unchanged.

## Left to the builder

- The exact spot positions on the model, and how each tool is turned to hang (by its grip, working end down; long tools upright).
- Prompt wording within the 3-line, size-26 rule.

## Know-how

- A Journal tip for the new item, and a line in the cordless tools entry that a charger can be fitted to a Wall Tool Rack (the know-how
  text file and `KnowHowRules` word for word).
