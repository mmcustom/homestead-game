# Homestead: Art Checklist

Refreshed 2026-12-26. This replaces Art_Needed_List.md as the to-do list (that file stays as the history and the technical notes).

How this is kept: Claude checks the game itself and your ComfyUI models folder (`MM Custom Wiring\Development\ComfyUI\Assets`), not the old list. Every item (260), every finished building and every tool already has art in the game, so everything below is an upgrade or something new.

How to use it: **section 1 is what you can make now**, in order of how much it adds. Section 2 is sounds. Section 3 is for features not built yet (wait for those). Section 4 is Claude's side, no work for you. Save new models in your ComfyUI Assets folder as before; Claude brings them in next session.

Add this to the end of every image prompt, unless the item says otherwise:
`single object, centered, whole object in frame, three-quarter view from slightly above, plain white background, soft even studio lighting, no cast shadows, no text, no logos, photorealistic, sharp detail`

## 1. Images for you to make now

### A. Fruit trees and berry bushes without fruit (3)
The game shows these out of season and your fruited ones (Apple tree.glb, Blackberry bush.glb, Raspberry bush.glb, already in your folder) in season. Both are needed before either goes in.
- [x] **apple_tree_bare**: received (apple_tree_bare.glb).
- [x] **Berry bushes** (Mike, 2026-12-07): one bush serves both raspberries and blackberries (separate images didn't come out well). Raspberry_bush_bare.glb is the bare look; the fruited look is Raspberry bush.glb or Blackberry bush.glb. No separate bare blackberry needed.
- In the game (2026-12-23): forage_appletree_bare / _fruit on the Old Apple Tree (5 m tall), forage_berrybush_bare with forage_raspberry_fruit or forage_blackberry_fruit on the berry patches (1.4 m). The bare model shows while there is nothing to pick, the fruited one while there is (ForageArtRules). About 63,000 triangles a tree and 42,000 a bush (the leaves fall apart cut lower). The Pawpaw Grove keeps its stand-in tree. Awaiting Mike's in-game check.

### B. The hide frame and the hides (9)
The game puts the hide in the frame and draws the lacing, so each hide is its own flat image. Use this ending instead of the usual one for the eight hides: `single object, laid flat, seen straight on from the front, plain white background, soft even lighting, no cast shadows, no text, photorealistic`
Hides only need the image (PNG or JPG); no 3D model needed.
- [x] **hide_frame_empty**: received (hide_frame_empty.glb).
- [x] **hide_deer_fresh**, **hide_deer_rawhide**: received (models; Claude uses their straight-on look).
- [x] **hide_deer_buckskin**: received (jpg).
- [x] **hide_goat_fresh**, **hide_goat_rawhide**, **hide_goat_buckskin**: received (jpg; names sorted out 2026-12-07).
- [x] **furs_fresh**, **furs_soft**: received (jpg).
- In the game (2026-12-23): the A-frame is structure_hideframe (the old frame kept as structure_hideframe_previous); each hide is cut out as Resources/Art/hide_<animal>_<stage>, laid on the frame's leaning face: fresh while scraped, rawhide while drying and softening, buckskin once soft. The three small furs are cut apart as furs_fresh_1..3 and furs_soft_1..3, hung side by side in turn. Awaiting Mike's in-game check.

### C. The processing station, more realistic (3)
Claude sets them where the station's pieces stand now.
- [x] **Processing station.glb** (Animals folder, 2026-12-07): the cone on its post, the pot on the grate over the fire ring, and the plucking table, in one model. Claude splits it into its three pieces when bringing it in (the post looks to lean back a little; straightened then).
- In the game (2026-12-23): structure_processingstation is now Mike's model, stood upright (the whole model leaned 23 degrees) and split into Station_Cone, Station_Pot and Station_Table, each scaled to its job: the cone 1 m up on a 1.4 m post, the pot's rim at 0.62 m on a fire ring about 1 m across, the long table (1.7 m) with its top at 0.875 m, turned to run front to back. The old station is kept as structure_processingstation_previous. The water, the birds on the table and the drum plucker's spot moved to match. Awaiting Mike's in-game check.

### D. Seedling tray (1)
Your prop_seedling_tray.glb becomes the ready tray; the growing stages need the tray with soil only.
- [x] **seedling_tray_soil**: received (seedling_tray_soil.glb, in Vegitation).
- In the game (2026-12-23): prop_seedling_tray_soil and prop_seedling_tray_ready, levelled and squared, 0.36 m across; a sown greenhouse bench holds three in a row, soil while the seedlings come on (the shoots still drawn growing in them, brown if they die), the ready tray once they are ready to take up. Awaiting Mike's in-game check.

### E. Free-range chickens: the hidden nest (1, added 2026-12-22)
Hens on free range sometimes lay in a hidden nest out in the yard. The game draws the eggs on top, so the model is the empty nest only. The straw-coloured disc stands in only if the model is missing.
- [x] **livestock_hidden_nest**: `a small hollow scraped in long grass and dry leaves at the edge of a woodland, lined with a little straw, empty, about 30 cm across, seen from slightly above, plain white background, soft even lighting, no cast shadows, no text, photorealistic`
- In the game (2026-12-23): received as Chicken nest 1_00001.fbx (in Animals\Chickens, made from the loose straw nest picture). Levelled, 30 x 24 cm and 16 cm tall, cut to 25k triangles (fewer shredded the straw), see-through straw ends. Each nest is turned a different way; the eggs sit in the bowl (one in the middle, six round it, the rest on top, up to 12). Awaiting Mike's in-game check.

### G. Goats from an Asset Store pack (planned, added 2026-12-23)
Playtest 2026-12-23: the buck (image-to-3D on the doe's skeleton) looks rough. Mike plans to buy Red Deer's **Goat Family** ($50; doe, horned buck and kid; 10-14k tris with LODs; 4 colours; in-place idle, walk, eat, run, death clips, plus drink, lie and sleep), batched with any other store buys. Checked against the game: it covers our goat states. Claude's part once imported: an animator controller with our state names, HDRP/Lit materials (alpha-clipped fur), scale to the current goats, renders for Mike before swapping all three in, and a line in Asset_Credits.md.

### F. Saw pit and tanning vat, a better look (2, added 2026-12-23)
Both done: your models are in the game and you approved them 2026-12-24 (see Done 2026-12-26). Nothing to make.

### H. Trench stake (1, added 2026-12-27)
A laid-out trench is marked by a stake at its start, each bend and its end, with a string between them. Until a model is in, each stake is a plain brown post. Swap point `Resources/Art/trench_stake` (stands on the ground, about 60 cm tall; the game draws the string).
- [ ] **trench_stake**: `a single rough wooden surveyor's stake, about 60 cm tall, square split timber with a sharpened point driven into the ground, a few turns of pale string tied near the top, plain white background, soft even lighting, no cast shadows, no text, photorealistic`

## 1b. Modular Small Cabin pieces (started 2026-12-11)

The Small Cabin is being rebuilt piece by piece (see the modular buildings design). Cabin size 6 m x 4.5 m inside; walls are 1.5 m sections, 2.7 m tall (9 logs). Your ComfyUI image-to-3D wall came out as a multi-sided box, so **the structural pieces below are Claude's**, modelled to exact size in Blender (files in `Art\Blender_Work\<piece>\`). The stand-alone pieces are yours from `Art\Modular Cabin\`; Claude only cuts them down and scales them.

Structural pieces (Claude builds, nothing for you to make):
- [x] **mod_log_wall**: front/back wall section, side wall section (half a log higher, with sill log), corner and mirrored corner; staggered corners, darker weathered logs, 9 logs (2.7 m).
- [x] **mod_door_wall**: wall section with a 1 m x 2 m doorway between hewn timbers and a threshold board (door hung separately).
- [x] **mod_window_wall**: front/back wall section with a framed window opening, plus **mod_window_sash** (six-pane sash with glass, swappable).
- [x] **mod_window_wall_side**: side wall section with a framed window opening (uses the same sash, set half a log higher).
- [x] **mod_footing**: fieldstone footing: front/back section, side section (lower, under the sill log) and corner block; sections join with no seam.
- [x] **mod_floor**: 1.5 m x 1.5 m tile of hewn planks on joists (12 tiles fill the cabin), boards run on across tiles.
- [x] **mod_gable_wall**, **mod_gable_window_wall**, **mod_gable_trim**: log gables on the side walls, logs cut to the roof slope (one with a small window), and barge boards along the roof edge.
- [x] **mod_roof**, **mod_roof_frame**: 1.8 m panels of split wood shakes on a plank deck (4 per slope, joining with no seam, ridge cap included), and the ridge pole and purlins. Pitch about 39 degrees, 0.5 m eave overhang.
- [x] **mod_front_steps**: log-crib front steps up to the door, 4 risers of about 19 cm with split-plank treads and a landing at the door; 1.3 m wide.
- [x] **mod_roof_chimney_panel**: not needed. You chose the chimney outside the right gable end (2026-12-19), so no roof panel has a chimney opening.

Your stand-alone pieces (already made; Claude cuts them down and scales them when their step comes):
- [x] **Modular Cabin wooden door.glb**: the cabin door (required piece). Done as **mod_cabin_door**: straightened, cut to 9,000 triangles, sized 1.0 m x 1.94 m to the doorway, weathered darker to match the logs, hinges on its left edge.
- [x] **mod_window_shutters**, **mod_window_flowerbox**: done as the Shutters and Flower Boxes add-ons, see Done 2026-12-26.
- [x] **mod_fireplace**: done as the stone Fireplace & Chimney, see Done 2026-12-19. **mod_roof_chimney** isn't used (it was for a chimney through the roof).
- [x] **mod_porch**, **Modular Porch Roof.glb**, **mod_stairs**, **mod_wooden_handrail**, **mod_wooden_post**: done as the Porch add-on, see Done 2026-12-26. **mod_porch_full** and **mod_stair_handrail** weren't needed.
- [ ] **mod_interior_wall**, **mod_interior_doorway**, **mod_ladder**: later add-ons.
- [ ] **mod_interior_furniture1**, the rest of it: its **log side table** is not used yet (the bed and the stove are, see Done 2026-12-18). It could replace the End Table's art.

## 2. Sounds to find

Look for free sounds with a clear licence, CC0 best (freesound.org lets you filter by licence). Keep the licence page or note the author and link for each one, so they can go in Asset_Credits.md. Short clips (1 to 4 seconds), several of each if you can, so they don't repeat. WAV or OGG.
- [x] **Hen clucks**: felix.blume's chicken recording (CC0). In the game: a clucking loop near the coop while the birds are out. Still nice: a single "bawk" after laying.
- [x] **Rooster crow**: from PianoFarm's duet (CC BY 4.0, credited). In the game: crows at dawn and now and then by day.
- [x] **Chick peeps**: received ("Fowl - Chicken; Baby Chick, Peep" by TheKingOfGeeks360, CC0).
- [x] **Turkey calls**: from the same duet. In the game: wild turkeys call now and then by day. A tom's proper gobble would still be a nice extra.
- [x] **Goat bleats**: received (842964__papimre__goat-bleating.wav, CC0 per Mike).
- [x] **Electric drill**: received ("Electric Drill" by innov8_Music, CC0).
- [x] **Circular saw, close up**: received ("Circular Saw" by derjuli, freesound.org/s/448133, CC0: 18 s of cutting a piece of wood; in Hand Tools). tferrino's city recording isn't needed; keep it out of any asset pack you sell (the author asks that the raw files not be passed on).
- [x] **Hen's egg song after laying**: received ("Chicken Cackling" by Jofae, freesound.org/s/353252, CC0, 7.3 s; in Chickens). The author asks that his sounds be used only in clean, appropriate projects.
- [x] **Tom's gobble**: received ("Fowl - Turkey; Two Turkeys, Tom Gobble and Hen Cluck" by TheKingOfGeeks360, freesound.org/s/844562, CC0, 4 s; in Turkey). Rabbit thumps: none found; Claude can make one if wanted.
- In the game (2026-12-23), all CC0 and in Asset_Credits.md: chick_peep_1 to 4 (the chicks peep by day), hen_egg_song_1 (a hen sings as an egg is laid, not over a load or time skip), turkey_call_8 and 9 (the gobble and a hen's yelps joined the wild turkeys' calls), goat_bleat_1 to 10 (goats bleat now and then by day from the pen, a kid higher), tool_impact_driver and tool_circular_saw (each blow plays a burst instead of the axe's chop). Awaiting Mike's in-game listen.

## 3. For features not built yet (wait until we start them)

Make these when we start the feature, so the art matches what gets built.
- [ ] **Modular Pole Barn floor** (when the barn goes modular): give it a real floor, a packed gravel or dirt slab with a matte (not shiny) surface. Today's barn art has none, so you stand on the terrain grass, and under the roof it shines grey where it reflects the sky.
- [ ] **structure_power_workbench**: Garage workbench for power tools, with battery charging and storage (about 2 m wide).
  Prompt: *heavy wooden garage workbench with a pegboard back wall, cordless power tools hanging on hooks, a shelf with battery chargers and glowing green charge lights, drawers underneath, extension cord power strip*

Already in your folder, waiting for their feature (nothing to make):
- **Peafowl** (peacock1, peacock2, peahen, peachick): for peafowl as livestock later.
- **Vets Truck.glb**, **ComfyUI_00041.glb** (coyote): vet visits and coyotes happen off screen today.
- **Opposum.glb**: no opossums in the game yet.
- **Drill rig.glb**: could show while a drilled well is being drilled.
- **tool_syringe.glb**: vet care is bare-handed today; a syringe in hand needs a small hands change.
- **Processing Station.glb**: a dressing table with a sink; could be a kitchen piece later.
- **sugar maple wood.glb**: log, splits and round fused into one; could stand as a decorative cut-wood pile.
- Not used: Hide frame with a goat hide.glb (replaced by the hide set), Golden Po Monkey.glb.

## 4. Claude's side (no work for you)

- [ ] **Violets.glb**, **Wheat Grass.glb**: place as ground cover in the woods and fields.
- [ ] **Chicken Coop.glb**: compare with the coop in the game.
- [ ] **item_firewood.glb**, **prop_log_stack.glb**: your wood set is done, so decide where these go (the split firewood item and the stacked woodpile).
- [ ] Walnut tree: clean up a few stray leaf bits at its edges.
- [ ] Sycamores: gather them near the creek and pond, if you want that.
- [ ] Grey coat for the squirrel; fox tail a little lighter.
- [ ] In-hand look for the Tent, Sleeping Bag, Leather Pack and Weather Station (a plain placeholder shape when held).

## Done 2026-12-26

The cabin add-ons, from your models (branch cabin-addons):
- [x] **Shutters** (mod_window_shutters): a pair at each of the five windows, weathered darker to match the logs. E opens and closes them; with every pair shut the cabin holds a little more warmth on a cold night. The side windows' pairs are the same model lifted half a log.
- [x] **Flower Boxes** (mod_window_flowerbox): under each window, with violets from your Violets model made into cut-out cards (the full mesh broke apart when cut down). Flowers in spring and summer, faded in the fall, bare soil in winter.
- [x] **Porch**: three deck sections, four log posts, a roof in three sections that laps onto the cabin roof just above the eave (the eave is too low to tuck under), railings and steps at the door that take over from the front steps. Each model was straightened (they came out of ComfyUI tilted), cut down to a game budget and weathered toward the logs. The deck's little rail and the roof's own posts were cut off; the steps are the top half of your stairs with the handrail mirrored to both sides.

The sunken saw pit and tanning vat (branch sunken-pits):
- [x] **structure_sawpit**, refit: the flat patch of pit and sawdust under the frame, and the strip of earth bank over the trench, were cut out of your model, so the frame now stands over a real 1.8 m trench. Nothing else changed.
- [x] **structure_tanningvat**: no change to the model; the whole vat is let down 0.27 m so its rim is a hand above the grass.

Caught up from earlier work that was still listed as needed.
- [x] **structure_sawpit**, **structure_tanningvat** (and the leach barrel): your ComfyUI models, in the game and approved by you 2026-12-24. The saw pit has one low earth bank round its frame; the vat's bark water rises with the litres in it.
- [x] **structure_rootcellar_hillside**: done another way. The Root Cellar is now sunk 1.8 m into the ground with steps down (terrain digging, 2026-12-24), under your earth-mound model with the timber front. The old mound art is backed up in `Art/AI_Models/_backups/structure_rootcellar_nov_handbuilt/`.
- [x] **Spring Hollow cascade fix**: the Terrain Demo rock in the cascade had no collider, so you could walk through it. It is solid now.

## Done 2026-12-25

Rocks and stone, from packs already in the project (Homestead > Art > Build Rock Art and Apply Rock Art, Homestead > Place Spring Cascade). Your Blender rocks (`Art\Blender_Work\world_rocks`) stay as the fallback.
- [x] **Loose stones** (all 490): NatureManufacture beech forest stones 5, 14 and 1, laid flat, same spots and ids; the 138 by the creek and pond use the pack's leaf-covered material.
- [x] **South Ridge outcrop boulders**: a mix of Terrain Demo Rock B and C and beech forest stones 1 and 6, same spots and sizes, still mined with the Stone Pick Axe.
- [x] **South Ridge rock face**: the Terrain Demo Rock D ledge (11 m long, about 2 m showing) set into the slope behind the boulders.
- [x] **Spring Hollow cascade**: a face of mossy rocks on the spring's upstream side, a trickle into the pool (play mode), running-water sound, and mossy stones along the first stretch of the creek.
- [x] **Rock Storage and Dirt Heap stones**: the small forest stones instead of grey spheres (swap points `Resources/Art/stone_pile_a`, `_b`).
- [x] **Carried Stone** (`item_stone`): beech forest stone 14 at the old size.

## Done 2026-12-22
- [x] Marketing refresh: new logo (Badge 2.0, motto Build · Grow · Raise · Prosper), app icon and .ico, in 07_Marketing/2026-12_Refresh/Logos
- [x] Marketing refresh: all Steam capsules, hero, library logo, page background and icons, in 07_Marketing/2026-12_Refresh/Steam
- [x] Marketing refresh: 9 new screenshots (cabin build, interior, fireplace, garden and greenhouse, goats, chickens, smokehouse, seasons)
- [x] Marketing refresh: 39 s teaser trailer and new store text and press kit
- [x] **prop_coop_run_gate** (Claude, Blender): the chicken run's front gate, 0.6 m, timber frame, brace and mesh; and a matching opening with two gate posts cut in structure_chickencoop (script Art/Blender_Work/coop_run_gate.py)

## Done 2026-12-19

- [x] **Fireplace & Chimney** (`Art\Blender_Work\fireplace\`): your stone fireplace from **mod_fireplace**. It was a corner fireplace (its opening wrapped onto one side), so its solid half is mirrored to centre the opening and close the side. It is scaled to 2.1 m wide and 1 m deep, with a 0.6 x 0.7 m opening at floor level, and split into two pieces: the **Hearth & Firebox** (the right wall's middle section rebuilt with the fireplace opening, the firebox outside it and a stone footing under it) and the **Chimney** (the stack, made taller by repeating its middle, so its top stands 0.6 m above the ridge, with your cap on top). Your textures, at 2k. Prefabs `Resources/Art/Modular/mod_fireplace_hearth` and `mod_fireplace_chimney`, and its Build icon.

## Done 2026-12-18

- [x] **Wood Stove** (`Art\Blender_Work\cabin_stove\`): your cast-iron stove from **mod_interior_furniture1**, taken out of that model, stood level and scaled to a real small box stove (0.55 m wide, top plate at 0.72 m), with your texture. It replaces my old placeholder stove, so a stove fitted to the old cabin's hearth gets it too. In the modular cabin it stands on the back wall with a black stovepipe I modelled, up through the roof with a collar and a cap. Prefabs `Resources/Art/structure_cabin_stove` (the stove) and `structure_cabinwoodstove` (its pipe), and its Build icon.
- [x] **Beds** (`Art\Blender_Work\furniture_beds\`): the **Rough Log Bed** is your log bed from **mod_interior_furniture1**, taken out of that model, stood level, scaled to 2.1 m long (a double, 1.38 m wide, 1.07 m headboard) and slimmed to about 9,400 faces, with your texture. The **Mattress Bed** is the same frame with a striped straw tick, and the **Store-bought Bed** is Claude's: a dark turned-wood frame, spring mattress, patchwork quilt and pillow. The loose **Straw Mattress** has its own art too. Prefabs `Resources/Art/structure_bed_rough/_mattress/_store` and `item_straw_mattress`, and their item icons. If you'd like to make any of them yourself later, keep them within 1.4 m wide and 2.15 m long, foot of the bed at the front.

## Done 2026-12-12

- [x] **Cabin logs fixed** (Claude): every log was built inside-out, so the inside walls looked like shelves. The fix was in `Art\Blender_Work\mod_log_wall\build_log_wall.py`, and the log walls, corners, gable walls, roof frame and front steps were all rebuilt. If you model your own log pieces, check that the face normals point outward.
- [x] **Step ladders** (6 ft, 8 ft, 10 ft; Claude-built in `Art\Blender_Work\step_ladder\`): wooden A-frame step ladders made from the cabin floor's sawn-plank wood, with steel spreaders. Prefabs `Resources/Art/structure_step_ladder_6ft/8ft/10ft` and their item icons. If you'd like nicer ones later, make them the same heights (1.83 m, 2.44 m, 3.05 m), treads facing the front, under 0.7 m wide and 0.9 m deep.

## Done 2026-12-11

- Modular Small Cabin in the game: all 18 pieces are Unity prefabs (`Resources/Art/Modular/`), and the Build screen's Small Cabin is now laid out as 63 see-through pieces you stock and hammer in one by one. Awaiting your playtest.
- Modular log walls (Claude-built, in `Art\Blender_Work\mod_log_wall\`): 1.5 m front/back and side sections, both corners, the door wall, the front and side window walls and the window sash, plus the stone footing and plank floor (`mod_footing_floor.blend`) and the gables, roof frame, shake roof and gable trim (`mod_roof.blend`) and the front steps (`mod_front_steps.blend`), plus your door fitted (`mod_cabin_door.blend`): the whole cabin shell; walls 2.7 m tall, about 7,000 to 15,000 triangles each, textures in basecolor/normal/mask. Not in the game yet; they go in with the modular building system.

## Done 2026-12-07

- Split rail fence and gate (your split rail fence.glb and split rail gate 1.glb): in the game as the new Split Rail Fence, for looks and boundaries; it keeps nothing out. Straightened, sized to 8 ft sections, and the gate's swinging leaf is the game's own.
- Fences are laid out a whole line at a time now and built section by section from a Fence Supply (Fence_Layout_and_Supply.md). The Fence Supply is a placeholder: two split rail sections stacked flat. A model of a stack of rails, posts and a wire roll would be welcome.
- Deer: no more falling over and sliding while down (its animations had been stepping on their own); stands, walks, runs and grazes as the game says.
- Wild turkeys walk, run and peck now: your tom and hen are on the hen's skeleton. Shot, they drop as your still models.
- Chickens and chicks: no more keeling over or running in place; they wander the run, stand and peck the ground over and over.

## Done 2026-12-06, from your models

- Wood set: maple, oak, birch, sycamore, walnut and tulip poplar logs and firewood all join the shared wood set (piles mix species).
- Stumps for all seven species. A felled tree leaves its own species' stump.
- Hen turkey, standing and fallen.
- Your Maple, Oak, Birch, Sycamore and Walnut trees in the forest, with season colours and falling leaves. On the map: 289 sugar maples, 1,143 oaks, 668 walnuts, 486 sycamores, 333 birches, alongside 754 beech, 2,991 tulip poplars and 648 plain hardwoods.

## Done 2026-12-05, from your models

- Chicken coop: feeder and waterer in the run; the auto door on the coop.
- Rooster on the hens' skeleton; your chick in place of the cartoon pack chick.
- Horned buck on the goat's skeleton.
- Wild turkey tom, standing and fallen.
- Cheese crock on the kitchen counter during a batch; milk pail beside the milk stand during milking.
- Beech log, firewood and stump.

## Already done before (don't redo)

- Items: all 260 have a model and an icon.
- Buildings: every finished building. Construction sites stay as stakes and materials on purpose (except the Small Cabin, which is moving to modular pieces, section 1b).
- Tools: all, in hand and dropped.
- Crops, forage shapes, grass, rocks, sticks; the beech, maple, poplar and viburnum trees.
- Animals: deer, fox, rabbit, squirrel, ducks; hens, goats, goat kid, rabbits; songbirds and crows.
- From your ComfyUI folder: goat kid, hanging goat carcass, plucked chicken, drum plucker, gambrel post, rabbitry, rabbit items, goat shed door, shed door, both hay racks, rabbit feeder, greens crate, water crock, stock trough, barrel, campfire, feather pillow, shovel, butter churn, chainsaw, circular saw, impact driver, work light, beech mushroom, cooked mushrooms, beechnut husk.
- From the Asset Store packs: hens and goat (Animal pack deluxe), farm rabbit (Forest Animals Pack), squirrel (Furry Squirrel), songbirds and crows (Living Birds), cable reel (Industry Props), parts crates (Wood Box pack), log and firewood scans (Awesome Free Scans), beech bark (NatureManufacture).
