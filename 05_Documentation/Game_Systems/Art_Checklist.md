# Homestead: Art Checklist

Refreshed 2026-12-05 (afternoon). This replaces Art_Needed_List.md as the to-do list (that file stays as the history and the technical notes).

How this is kept: Claude checks the game itself and your ComfyUI models folder (`MM Custom Wiring\Development\ComfyUI\Assets`), not the old list. Every item (260), every finished building and every tool has art in the game.

How to use it: section 1 is waiting on you or on a decision. Section 2 is images for you to make. Section 3 is for planned features. Save new models in your ComfyUI Assets folder as before.

Add this to the end of every prompt, unless the item says otherwise:
`single object, centered, whole object in frame, three-quarter view from slightly above, plain white background, soft even studio lighting, no cast shadows, no text, no logos, photorealistic, sharp detail`

## 1. Your models waiting on something

- [ ] **Sugar maple log, firewood and stump** (and the other species as you make them): Claude brings them in once your wood and tree set is finished, together with the trees below.
- [ ] **Maple, Oak, Birch, Sycamore and Walnut trees**: with the wood set. Each needs leaves that change with the seasons.
- [ ] **Violets.glb**, **Wheat Grass.glb**: ground cover, with the trees.
- [ ] **Apple tree.glb**, **Blackberry bush.glb**, **Raspberry bush.glb**: these have fruit on them, so they become the in-season look. Waiting for the bare versions (section 2).
- [ ] **Chicken Coop.glb** (new, 11:34): Claude to compare with the coop in the game.
- [ ] **prop_seedling_tray.glb**: the seedlings in the game's tray grow from bare soil to ready. Yours can be the ready tray; the growing stages need a tray of soil (section 2).
- [ ] **item_firewood.glb**, **prop_log_stack.glb**: where they go is decided when your wood set is finished.
- [ ] **tool_syringe.glb**: vet care is done bare-handed today; showing a syringe in hand needs a small hands change. Later.

No place in the game yet (keep for later)
- **Vets Truck.glb**, **ComfyUI_00041.glb** (coyote): vet visits and coyotes happen off screen today.
- **Opposum.glb**: there are no opossums in the game yet.
- **split rail fence.glb**, **split rail gate 1.glb**: the game has wattle and deer fence only. A split rail fence type could be added.
- **Drill rig.glb**: could show while a drilled well is being drilled.
- **Processing Station.glb**: a dressing table with a sink; could be a kitchen piece later.
- **Hide frame with a goat hide.glb**: replaced by the hide set in section 2.
- **sugar maple wood.glb**: log, splits and a round fused into one piece, so it can't be split up. Could stand as a decorative cut-wood pile.
- **Golden Po Monkey.glb**: not a Homestead animal; ignore unless you have a plan for it.

## 2. Images for you to make

Fruit trees and berry bushes, bare (the game shows these out of season and your fruited ones in season)
- [ ] **Apple tree, no fruit**: *old gnarled apple tree in summer, full green leaves, no fruit, no blossoms*
- [ ] **Blackberry bush, no fruit**: *wild blackberry bramble patch, arching thorny canes, green leaves, no berries, no flowers*
- [ ] **Raspberry bush, no fruit**: *wild raspberry canes, upright clump, green leaves, no berries, no flowers*

The hide frame and the hides (the game puts the hide in the frame and draws the lacing; use this ending instead of the usual one: `single object, laid flat, seen straight on from the front, plain white background, soft even lighting, no cast shadows, no text, photorealistic`)
- [ ] **hide_frame_empty**: *empty rustic hide stretching frame made of four peeled poles lashed at the corners with rawhide cord, standing upright, nothing in it* (use the usual ending for this one)
- [ ] **hide_deer_fresh**: *a whole fresh white-tailed deer hide, hair side up, brown and tan hair, roughly rectangular with leg flaps*
- [ ] **hide_deer_rawhide**: *a whole scraped deer rawhide, hair removed, stiff translucent pale amber, roughly rectangular with leg flaps*
- [ ] **hide_deer_buckskin**: *a whole soft brain-tanned buckskin, pale cream-tan suede, slightly wrinkled, roughly rectangular with leg flaps*
- [ ] **hide_goat_fresh**: *a whole fresh goat hide, hair side up, brown and white patched hair, roughly rectangular with leg flaps*
- [ ] **hide_goat_rawhide**: *a whole scraped goat rawhide, hair removed, stiff translucent pale amber*
- [ ] **hide_goat_buckskin**: *a whole soft tanned goatskin, pale cream suede, slightly wrinkled*
- [ ] **furs_fresh**: *three small fresh animal pelts side by side, a rabbit, a grey squirrel and a red fox, fur side up*
- [ ] **furs_soft**: *three small soft tanned fur pelts side by side, rabbit, grey squirrel and red fox, fur side up, supple and clean*

The processing station, more realistic (three pieces, Claude sets them where they stand now)
- [ ] **killing_cone_post**: *galvanized metal poultry killing cone mounted on a weathered wooden post, about 1.2 m tall*
- [ ] **scald_pot_fire_ring**: *large dented enamel or steel stock pot of water sitting on an iron grate over a small ring of fieldstones with a few burning sticks*
- [ ] **plucking_table**: *rough outdoor wooden work table made of planks on four legs, about 1 m long, a few feathers on it*

Other
- [ ] **seedling_tray_soil**: *rectangular black plastic seedling tray filled with dark potting soil, no plants*
- [ ] **turkey_hen**: the hen turkey is still the old model (your tom replaced the male). *adult wild turkey hen, brown and bronze barred feathers, small bare blue-grey head, standing, side view*
- [ ] **Wood for each tree species**: one log, one firewood split and one stump each (you're on these). Same bark wording for all three pieces of a species, one object per image, "single" at the start.
- [ ] **wood_poplar_log**, **wood_poplar_firewood**, **wood_poplar_stump**: the world already has tulip poplars. *grey bark with tight interlacing diamond-shaped furrows, yellowish-green heartwood with a pale ring*

## 3. For features we have planned (not in the game yet)

Make these when we start the feature, so the art matches what gets built.

- [ ] **structure_power_workbench**: Garage workbench for power tools, with battery charging and storage (about 2 m wide).
  Prompt: *heavy wooden garage workbench with a pegboard back wall, cordless power tools hanging on hooks, a shelf with battery chargers and glowing green charge lights, drawers underneath, extension cord power strip*
- [ ] **structure_rootcellar_hillside**: Root cellar dug into a hillside (front wall about 3 m wide).
  Prompt: *old farm root cellar built into a grassy hillside, fieldstone front wall, heavy wooden plank door with iron strap hinges, small vent pipe sticking up out of the grass on top*

## 4. Optional touch-ups (no image needed; Claude can do these)

- [ ] Grey coat for the squirrel (recolour of the Furry Squirrel pack's texture).
- [ ] Fox tail colour (it renders a little dark; texture fix).
- [ ] In-hand look for the Tent, Sleeping Bag, Leather Pack and Weather Station (they show a plain placeholder shape when held; their dropped models exist).

## Done today (2026-12-05), from your models

- Chicken coop: feeder and waterer in the run; the auto door (with its own sliding door) on the coop.
- Rooster on the hens' skeleton (walks, pecks, stands); your chick in place of the cartoon pack chick.
- Horned buck on the goat's skeleton (walks, grazes, stands).
- Wild turkey tom, standing and fallen (the hen turkey is still the old one).
- Cheese crock on the kitchen counter during a batch; milk pail beside the milk stand during milking.
- Beech log and firewood in the wood set; beech stump on every other felled tree.

## Already done before today (don't redo)

- Items: all 260 have a model and an icon.
- Buildings: every finished building. Construction sites stay as stakes and materials on purpose.
- Tools: all, in hand and dropped.
- Crops, forage shapes, grass, rocks, sticks; the beech, maple, poplar and viburnum trees.
- Animals: deer, fox, rabbit, squirrel, ducks; hens, goats, goat kid, rabbits; songbirds and crows.
- From your ComfyUI folder: goat kid, hanging goat carcass, plucked chicken, drum plucker, gambrel post, rabbitry, rabbit items, goat shed door, shed door, both hay racks, rabbit feeder, greens crate, water crock, stock trough, barrel, campfire, feather pillow, shovel, butter churn, chainsaw, circular saw, impact driver, work light, beech mushroom, cooked mushrooms, beechnut husk.
- From the Asset Store packs: hens and goat (Animal pack deluxe), farm rabbit (Forest Animals Pack), squirrel (Furry Squirrel), songbirds and crows (Living Birds), cable reel (Industry Props), parts crates (Wood Box pack), log and firewood scans (Awesome Free Scans), beech bark (NatureManufacture).
