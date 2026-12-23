# Homestead
## Farming and Livestock (slices L1 to L4)

The Build tab's "Farming and Livestock" group gets its first entries here. This builds on Livestock_System.md (the September design draft).

# Mike's answers (2026-11-28)

## Scope and order
- **Animals:** chickens, goats and rabbits all come in this run.
- **Farming:** both feed crops for the animals and bigger fields of the existing crops for selling.
- **Slices, each working on its own:**
  - **L1:** chickens.
  - **L2:** goats.
  - **L3:** rabbits.
  - **L4:** fields (field plots for feed and cash crops).

## How the animals live
- **Arrival:** bought on the phone or at the Trading Post, and delivered to their built coop or pen.
- **Neglect:** production drops at once with no food or water. After a few days the animals sicken, and long neglect can kill them.
- **Breeding:** needs a male (rooster, buck or billy) and the season. Young arrive after a real gestation. You choose to keep, sell or butcher the extras.
- **Predators:** foxes and hawks at night. Birds left out at night, or an unfenced run, can lose one now and then. A closed coop and a good fence keep them safe.

## What they give
- Eggs, milk and rabbit fur.
- Meat, by butchering.
- Cheese from goat milk, made in the Kitchen.
- Manure (in the bedding) for the Compost Bin and the garden beds.

## Shelter screens
Every livestock shelter (the coop, the goat shed, the rabbit hutch) has its own screen. It shows the important details about the animals it shelters:
- each animal, its age, health and condition;
- feed, water and production;
- broody hens and young.

From that screen you pick a bird or animal: keep, sell or take it for processing.

## Chickens (L1)
- **Coop:**
  - Built from materials as a staged site finished with the Hammer, or bought as a kit.
  - Nest boxes, roosts and a fenced run attached. It holds about 12 birds.
- **Day to day:** they roam their run by day and roost in the coop at night. E on the coop door shuts it. Forgetting risks a fox.
- **Feed and water:**
  - A feeder and a waterer to fill.
  - Chicken Feed is bought by the bag (later from field corn and oats). Kitchen scraps and Rot can go in too.
  - The waterer is filled with the Bucket or from a pumped line.
- **Flock:**
  - The starter flock is 6 hens and 1 rooster; more can be bought.
  - In spring and summer a hen goes broody and hatches a clutch after 21 days.
  - Chicks grow to hens in about 5 months.
- **Eggs:**
  - Eaten cooked at a fire or stove, or sold at the Trading Post.
  - They spoil over time, more slowly in the Root Cellar.
  - Eggs left in the nest may be hatched by a broody hen.
- **Look:** a store asset (Mike to find). It should be a rigged hen, rooster and chick with walk, idle, peck and sit. Until then the birds are placeholders.

## Butchering: hands-on, and nothing wasted
Mike: "I want to be involved with the butchering process... I want to make sure nothing goes to waste of the animals to maximize the profitability, show respect for the animal giving its life to sustain mine."

1. **Choose the bird on the coop screen** (an old hen, or an extra rooster), and take it for processing.
2. **Dispatch** quickly and humanely at a killing cone (the Processing Station), with the Knife. One quiet line marks the moment, with no fanfare, e.g. "You thank the hen for her life." The Journal keeps a tally of birds raised and taken.
3. **Scald** in a pot of hot water on a fire.
4. **Pluck** at the defeathering station, by hand or with a bought drum plucker.
5. **Clean and dress** at a countertop or sink with the Knife.

Each step is held work with its own tool.

What one bird gives:
- a Whole Chicken;
- giblets (heart, liver and gizzard) to cook;
- feet and back for broth;
- Feathers, for pillows and quilts (warmer bedding), arrow fletching or the compost;
- bones, which simmer to broth in the pot and then grind to bone meal fertilizer;
- blood and offal, which go to the Compost Bin, richer than plant scraps.

## Asset to find (Mike)
- **Chickens (L1):** a rigged hen, rooster and chick.
  - Unity 6 HDRP, or URP/Built-in that converts.
  - Walk, idle, peck, sit/roost animations; flap would be a bonus.
  - Low to medium poly.
- **Goats (L2):** nanny, billy and kid.
  - Walk, idle, graze and lie-down animations.
- **Rabbits (L3):** a doe/buck and a kit.
  - Hop, idle, eat and sit animations.

# L1a as built (2026-11-29): the coop and the flock

## The Chicken Coop
- **Build tab, Farming and Livestock.** Two entries, both staged sites finished with the Hammer, both becoming the same Chicken Coop:
  - **Chicken Coop Site:** 10 Lumber, 4 Logs, 2 Wire Mesh and 1 Box of Nails, in any order (about 110 kg), then 36 Hammer blows.
  - **Chicken Coop (Kit) Site:** 2 Chicken Coop Kit boxes (18 kg each, $175 a box at the Trading Post), then only 12 blows.
- **The footprint:** a 1.8 m by 1.2 m henhouse on legs at the back, with nest boxes on one side, a pop door and a ramp, and a 2.4 m square wire run in front. Turn it with the wheel so the run faces where you like. It keeps the wide-shed spacing (the Workshop's).
- **It holds 12 birds,** a feeder of 45.4 kg (two bags) and a 19 L waterer.
- **Keys at the coop:**
  - **E** opens the coop screen.
  - **R** pours a carried bag of Chicken Feed into the feeder (when a whole bag fits), otherwise carried water into the waterer (worst water first).
  - **R with the Hammer** takes it down for half its materials, but only once the birds are gone.

## The birds
- **Ordering:** on the phone (Contractors, a new "Chickens" section) or from the coop screen.
  - A starter flock of 6 hens and a rooster is $200; a single hen is $30 and a rooster $20.
  - Paid at once and delivered to the coop at 8 a.m. the next morning, if the coop has room for them and the ones already on the way.
- **What a bird is:** a point-of-lay pullet, about 5 months old. Hens come in the pack's three looks (white, barred, red). The rooster is the red hen drawn a quarter larger until a rooster model comes.
- **In the run:** by day the birds wander the run, walking, standing and pecking (the Animal pack deluxe's idle, walk and eat). From 7:30 p.m. to 6:30 a.m. they are shut in the house and not drawn.
- **Selling:** a bird sells back from the coop screen for half its price ($15 a hen, $10 a rooster), recorded as Farm produce in the Ledger.

## Every hour (LivestockManager)
- **Eating and drinking:** each bird eats 0.12 kg of feed and drinks 0.25 L of water a day. A starter flock empties a bag in about 4 weeks and the waterer in about 11 days.
- **Laying:** a hen lays 0.8 eggs a day in spring, 0.75 in summer, 0.5 in fall and 0.25 in winter, into the nest (up to 36 eggs). Roosters don't lay.
- **Neglect,** counted from the hour the feeder or the waterer runs dry:
  - **After 24 hours:** no eggs.
  - **After 72 hours:** the birds sicken. A sick bird left unfed loses its health over about 4 days and dies.
  - **When a bird dies:** a banner and a Journal note say so.
  - **Fed and watered again:** the clock resets and the birds mend over about 2 days.
- **Catching up:** time away and sleep are caught up hour by hour.

## The coop screen
- **Layout:** its own window, with no text under 26 px.
  - **Top:** the feed, water and eggs in the nest, then the flock count, how many are on the way, and a red warning when the birds are hungry.
  - **Left:** a button for every bird in two columns of six, showing Hen or Rooster, age and condition (healthy, hungry, sick, very sick). Click one to choose it.
  - **Right:** Collect Eggs (into the pack), Fill the Feeder, Fill the Waterer, the three orders and Sell the chosen bird. Each is greyed out when it can't be done.

## Items and the market
- **Chicken Feed** (`chicken_feed`): a 22.7 kg bag, $20, stocked at the Trading Post.
- **Chicken Coop Kit** (`chicken_coop_kit`): one of the two boxes, 18 kg, $175, stocked at the Trading Post.
- **Cooked Eggs** (`cooked_eggs`): Chicken Eggs cooked at a fire (Cooking's recipe table). They fill more (hunger 9) and keep 3 days. There's no market row: sell the eggs raw (Farm produce, $1).
- **Ledger:** the feed and the birds go under "Bought: other goods", and the kit under "Bought: building materials". There's no separate livestock line yet, which would need a new Ledger category.

## Saving
- The birds and the orders on their way are saved in their own file, `livestock`.
- The coop's feed, water, eggs and neglect hours are saved on the coop's own pile, so they go with it.

## Know-how and tips
- **Know-how 43, "Keeping Chickens"** (Journal_KnowHow_Text.md, word for word). It unlocks when a coop site is marked out, the coop is opened, birds are ordered, or the feed, a kit box or eggs are first held.
- **Inventory tips** for the feed, the kit, the eggs and the cooked eggs.

## Art
- **structure_chickencoop:** Blender, 2,944 tris. Board walls, a shingle roof, frame posts, a galvanized wire run and a dirt run floor.
- **item_chicken_feed, item_chicken_coop_kit, item_cooked_eggs:** small Blender items.
- **Hens:** livestock_hen_0, _1 and _2, prefab copies of the Animal pack deluxe hens at 0.75 scale, in Resources/Art.
- **Icons:** rendered for the coop, the two sites and the three items.

## Not in L1a (next)
- **L1b:** broody hens, hatching and chicks (the Chick from Animal pack deluxe v2).
- **L1c:** the coop door shut at night, foxes and hawks.
- **L1d:** the processing chain and its by-products, with the Journal's tally of birds raised and taken (LivestockState already counts them).
- **Later:** feeding scraps and Rot, and filling the waterer from a pumped line.

# L1b as built (2026-11-29): broody hens and chicks

## Mike's answers
- **Going broody:** natural, and you can stop it.
- **Hatching:** takes 21 game days.
- **Growing up:** chicks grow fast, about 2 months to laying.
- **Room:** chicks count toward the 12, and a hen won't sit if the coop is full.

## Going broody
- **When:** at dawn (6 a.m.) each day of spring and summer.
- **Conditions:** the coop must have all of these:
  - a grown rooster;
  - no hen already sitting;
  - at least 6 eggs in the nest;
  - room for chicks (birds plus birds on the way under 12).
- **Chance:** each laying hen has a 1 in 12 chance to go broody.
- **The clutch:** she takes up to 10 eggs from the nest, but no more than the coop has room for.
- **While she sits:** she lays nothing, stays in the henhouse (not drawn in the run), and shows on the coop screen as "sitting on N eggs, day D of 21". The coop header says "A hen is sitting".
- **Room kept:** the coop keeps room for her chicks, so orders can't take it ("room kept for N chicks").
- **Breaking her:** choose her on the coop screen and the Sell button becomes "Take her N eggs back". The eggs go back to the nest and she stops sitting. Selling a sitting hen also returns her eggs.

## Hatching
- **When:** after 21 days.
- **How many:** about 85% of the clutch hatches (9 of 10, at least 1), and never more than the coop's room.
- **Hens or roosters:** each chick is 50/50 a pullet or a cockerel, in one of the three hen looks for later.
- **Notices:** a banner, and the Know-how entry.
- **The Journal's count:** `LivestockState.hatched` counts every chick hatched.

## Growing up
- **Speed:** a hatched bird ages 2.5 times as fast as a real one until it's grown (140 real-bird days), which is about 56 game days. Its age is shown in real-bird days.
- **Names on the coop screen:** Chick (under 6 weeks), then Pullet or Cockerel, then Hen or Rooster.
- **Eating:** chicks eat and drink nothing (the mother keeps them). Pullets and cockerels eat like grown birds.
- **Drawing:**
  - Chicks are drawn with the Animal pack deluxe v2 chick (`livestock_chick_0` and `_1`, 0.6 scale), growing to 1.5 times that size.
  - From 6 weeks they're drawn as a hen, growing from 0.6 to full size; a cockerel grows to the rooster's 1.25.

## Know-how
- **Entry 44, "Broody Hens and Chicks":** unlocks when a hen goes broody or chicks hatch.

## Assets
- **Imported:** only the chick files from Animal pack deluxe v2, into `Assets/ThirdParty/Animal pack deluxe v2/` (materials converted to HDRP).
- **New items:** none this slice; nothing new is sold.

# L1c as built (2026-11-29): the coop door, foxes and hawks

## Mike's answers
- **The door:** shut by hand, plus an Automatic Coop Door to buy.
- **Predators:** a fox at night and a hawk by day, and a grown rooster helps.
- **Seeing them:** the fox is sometimes seen and you can scare it off, and you can also hunt it.
- **How often:** now and then.

## The pop door
- **R at the coop:** fits a carried Automatic Coop Door or Run Netting first, then fills the feeder or waterer. With nothing to fit or pour, it shuts or opens the pop door.
- **The coop screen:** has its own Shut/Open the Door button. It now has eight action buttons, 64 px high.
- **Where it shows:**
  - The header and the coop screen say "Door open" or "Door shut", plus "(auto)" and "netted run".
  - A shut door is drawn over the pop door.
  - With the door shut, the birds stay in the house and aren't drawn, by day too.
- **Automatic Coop Door** (`coop_auto_door`, $90, 2.5 kg): fitted with R, it shuts the door at 8 p.m. and opens it at 6 a.m. It's drawn as a small motor box with a solar panel above the door.
- **Run Netting** (`run_netting`, $35, 3 kg): fitted with R, it roofs the run (drawn as a dark grid at the top of the run) and stops hawks.
- **Saved on the coop's pile:**
  - `cropFlags` bits: 1 door shut, 2 auto door, 4 netting.
  - `picksTaken`: tonight's fox hour plus 1.
  - `digProgress`: today's hawk hour.
  - All of these reset when the coop is built.

## Foxes
- **The nightly roll:** at 9 p.m. each coop has a 1 in 4 chance of a fox that night, coming at some hour from 10 p.m. to 4 a.m.
- **If the door is shut** when it comes, nothing happens.
- **If the door is open and you're within 90 m and awake** (the garden raiders' rule), a real fox is sent: `WildlifeManager.SendRaider("fox", coop)`.
  - It appears 35 to 60 m away, out of sight, and walks to the run. When it reaches it, a banner says "A fox is at the chicken coop!"
  - It stays 15 seconds, then takes a bird if the door is still open. It gives up if you've shut the door.
  - Come near and it hears you and runs.
  - Shot (Small game: any hit kills), it dresses to 1 Small Game Meat and 2 Small Furs.
- **Otherwise** it's worked out on the spot: it takes a bird, preferring one that isn't sitting on eggs.
- **Every loss:** a banner, a Journal note, and the `lost` count.
- **The fox itself:**
  - Its prefab is `Resources/Wildlife/Fox`, made from the Rabbit with species `fox`. `WildlifeManager` adds it at start-up, so no scene changed.
  - Its art is `Resources/Art/animal_fox`: the Animal pack's wolf at 0.6 scale, tinted orange, lying on its side for the dead pose.
  - `Animal` now plays an art's Animator states (walk, run, eat, idle) when the art has one.

## Hawks
- **The daily roll:** at 7 a.m., over an open, un-netted run, a 1 in 7 chance of a hawk that day, coming at some hour from 9 a.m. to 4 p.m. A grown rooster halves the chance.
- **At its hour:** if the door is still open and there's no netting, it takes a chick or young bird if there's one. Otherwise there's an even chance it takes a hen (or misses).

## Know-how and tips
- **Entry 45, "Guarding the Flock":** unlocks on fitting or first holding the door or netting, or on losing a bird to a fox or hawk.
- **Tips** for both new items.
- **Ledger:** both new items go under building materials.

## Art
- **item_coop_auto_door and item_run_netting:** small Blender items, with icons.
- **The fox:** a stand-in made from the wolf model. A real fox model is still needed.


# L1d as built (2026-11-29): processing a bird

## Mike's answers
- **Where:** at a Processing Station, then the kitchen.
- **How:** hold the right tool for each step.
- **By-products:** all four: the Whole Chicken and giblets; broth from the feet, back and bones; feathers; blood and offal to the compost.
- **Drum plucker:** yes, fitted to the station.

## The Processing Station
- **Build tab, Farming and Livestock:** 4 Lumber and a Box of Nails, built with the Hammer.
- **What it is:** a killing cone on a post, a scald pot on its own fire ring, and a plucking table.
- **R at the station:** fits a carried Drum Plucker first, then fills the scald pot (up to 20 L, from the water you carry) or lays Firewood (up to 6).
- **Saved on its pile:**
  - `jobItem`: the step (`proc_live`, `proc_dispatched`, `proc_scalded`, or empty).
  - `jobCount`: 1 for a rooster.
  - `jobHours`: strokes done on the current step.
  - `litres`: the pot's water.
  - `cropFlags` bit 1: the Drum Plucker.
  - Firewood in its contents.

## The steps
1. **Choose the bird:** the coop screen's new Process button sends the chosen bird to the nearest free station's cone. A sitting hen's eggs go back to the nest box first. With no station, or every station busy, it says so.
2. **Dispatch:** hold the Knife and click at the cone (2 strokes). One quiet line thanks the bird, the Journal's `taken` count goes up, and entry 46 unlocks.
3. **Scald:** hold E at the station. It takes 1 Firewood and 1 L of the pot's water, and the pot needs at least 8 L.
4. **Pluck:** bare hands, held click (12 strokes; 3 with the Drum Plucker). It gives 8 Feathers and a Plucked Chicken.
5. **Dress:** with a Plucked Chicken in the pack, hold the Knife and click at a Countertop or the Slop Sink (6 strokes). It gives a Whole Chicken, Giblets, Soup Bones and Blood and Offal. These strokes aren't saved: a reload starts that bird's dressing over.
- **The aim line** shows the step and a percentage while you work.

## Using all of it
- **Whole Chicken** (3 days) roasts at a fire to **Roast Chicken**. The Trading Post buys a Whole Chicken for $7 (Farm group).
- **Giblets** (2 days) cook to the existing **Cooked Chicken**.
- **Soup Bones** simmer in the Cooking Pot with 1 L of water to **Chicken Broth** (hunger and drink), leaving **Cooked Bones**.
- **3 Cooked Bones** grind to 1 Fertilizer (Crafting).
- **Blood and Offal** goes in the Compost Bin and counts as 3 Rot each.
- **20 Feathers and 1 Cordage** sew into a **Feather Pillow**: while you carry one, sleep heals a quarter faster.
- **Plucked Chicken** keeps 2 days.

## Items and the market
- **New items:** plucked_chicken, whole_chicken, roast_chicken, giblets, soup_bones, chicken_broth, cooked_bones, chicken_offal, feather_pillow, drum_plucker.
- **Drum Plucker** (`drum_plucker`, $150, Stocked), listed under other goods in the Ledger.
- **Whole Chicken** is a Bought row in the Farm group ($7).

## Know-how and tips
- **Entry 46, "Processing a Bird":** unlocks on placing a station or dispatching a bird.
- **Tips** for every new item, all 80 characters or fewer.

## Art
- **structure_processingstation:** Blender, 1,508 tris; wood, steel and stone materials. The water, the firewood, the plucker and the bird are still drawn as simple shapes on top.
- **Ten item models** (from 150 to 780 tris each) with icons, plus the Build icon.

## Not in L1d (next)
- **L2:** goats.

# Goats (L2): Mike's answers (2026-11-29)
- **Housing:** a Goat Shed, ringed with the fences already in the game. The goats roam and graze inside the ring.
- **Feeding:** they graze the grass in their pen from spring to fall. In winter, or when the pen is grazed bare, you fill a hay rack with bought Hay (later your own).
- **Milking:** held work at a Milk Stand: lead a doe to it and hold click with an empty Bucket or pail, once or twice a day per doe.
- **Milk cycle:** a doe gives milk only after she kids, for about 10 months, so a buck and the breeding season keep the milk going.
- **Kitchen:** goat cheese and goat butter (from a churn).
- **Butchering:** like a deer, at a hanging Gambrel on the Processing Station: the Knife's held work gives meat cuts, a hide for the Hide Frame, bones and offal.
- **Trouble:**
  - they escape a weak fence or a gap and eat garden crops until you bring them back;
  - coyotes come at night (a shut shed door or a tall fence keeps them safe);
  - hooves need trimming every few months, or the goat goes lame and gives less milk.
- **Starter herd:** 2 does and 1 buck, not in milk. You breed them and wait for kids before there's any milk.

## Slices
- **L2a:** the Goat Shed and the herd: buying, grazing in a fenced ring, hay and the hay rack, water, neglect, the shed screen.
- **L2b:** breeding and kids, the Milk Stand and milking.
- **L2c:** cheese and butter in the Kitchen.
- **L2d:** escapes, coyotes and hoof trimming.
- **L2e:** butchering at the Gambrel.
- **Art:** the Animal pack deluxe goat (rigged, with walk, idle, eat, run and die) for does and bucks, scaled down for kids.

# L2a as built (2026-11-29): the Goat Shed and the herd

## The Goat Shed
- **Build tab, Farming and Livestock:** a staged site. Deliver 12 Lumber, 6 Logs and a Box of Nails in any order, then finish it with the Hammer (40 blows). Turn it with the wheel so the open side faces where you like.
- **What it is:** a three-sided shed, 3 m wide and 2.4 m deep, with a hay rack on the back wall and a water trough at the front. It holds 8 goats.
- **R at the shed:** puts a carried bale of Hay in the rack (up to 4 bales, 80 kg), or carried water in the trough (up to 60 L). With the Hammer, R takes it down for half its materials, once it's empty of goats.
- **E:** opens the shed screen.
- **Saved on its pile:**
  - `soilMoisture`: Hay in the rack (kg).
  - `jobHours`: water in the trough (L).
  - `digProgress`: grass standing in the pen (kg).
  - `chillDays`: the pen's area (m²).
  - `cropDamage`: hours without food or water.

## The pen and grazing
- **The pen** is the closed ring of fence that the spot just in front of the shed's open side stands in. Any of the game's fences count, gates included.
- **How it's measured:** on a 1 m grid, filling out from that spot to at most 40 m. It's measured every 6 game hours and whenever the shed screen opens. A ring under 20 m², or one bigger than 40 m out, doesn't count as a pen.
- **Grass growth:** per square metre per day, 0.012 kg in spring, 0.009 in summer, 0.005 in fall and none in winter. It's capped at 0.4 kg a square metre.
- **Feeding:** each goat eats 2 kg a day, from the grass first and then from the rack's Hay. A wattle ring 6 sections a side (about 207 m²) keeps one goat in grass in spring.
- **Water:** each goat drinks 4 L a day from the trough.
- **No pen:** the goats stay in front of the shed and live on Hay.

## The herd
- **Ordering:** on the phone (Contractors, a new Goats section) or from the shed screen. They're delivered at 9 a.m. the next day.
  - Starter herd: 2 does and 1 buck for $700.
  - A doe on its own: $250.
  - A buck on its own: $300.
- **Selling:** back for half price, from the shed screen.
- **Bought goats** are yearlings. A goat counts as grown at 300 days and is drawn as a kid until 120 days. Kids under 60 days eat and drink nothing of their own; that's ready for L2b.
- **Neglect:** 24 hours without food or water and they're hungry. After 72 hours they sicken, and a sick goat dies in about 5 more days. Fed and watered again, they mend in about 2 days.
- **Saving:** goats are saved in the livestock file with the birds (`goats`, `goatOrders`, `goatsRaised`, `goatsLost`). An older save loads with no goats.

## The shed screen
- **Layout:** the hay, water and pen across the top; the herd and how many goats the pen grazes this season below that; the goats in two columns of four.
- **Buttons:** Fill the Hay Rack, Fill the Trough, the three orders, and Sell.
- **Text size:** nothing under 26.

## How the goats are drawn
- **Day:** they walk to random spots in the pen, then graze or stand. Without a pen they keep to the ground in front of the shed.
- **Night (7:30 p.m. to 6:30 a.m.):** they stand in the shed.
- **Look:** the Animal pack deluxe goat at 0.75 scale (`Resources/Art/livestock_goat`). Bucks are drawn 12% larger and kids half size.

## Items and the market
- **Hay Bale** (`hay_bale`, 20 kg, $9, Stocked). It's listed under other goods in the Ledger.

## Know-how and tips
- **Entry 47, "Keeping Goats":** unlocks on placing a shed or its site, opening the shed screen, ordering goats, or first holding Hay.
- **A tip for Hay.**

## Art
- **structure_goatshed:** Blender, 3,852 tris: plank walls, a corrugated roof and a straw floor. The hay rack, the trough and their contents are drawn by code on top.
- **item_hay_bale:** 972 tris, with an icon. The shed and its site have Build icons.

## Not in L2a (next)
- **L2b:** breeding, kids, the Milk Stand and milking.

# L2b as built (2026-11-29): breeding, kids and milk

## Mike's answers
- **Breeding:** in the fall, with a buck in the herd.
- **Kids:** 1 to 3, twins most often.
- **Milking:** twice a day, or she dries up.
- **Nursing:** the kids share her milk until they're weaned.

## Breeding and kidding
- **Who can be bred:** every morning at 6 a.m. from September to January, a grown, healthy, fed doe has a 1 in 30 chance to be bred, if a grown, healthy buck shares her shed. She can't be bred while carrying, or in her first 60 days in milk.
- **When she's bred:** a banner says so, and the shed screen shows the days until her kids are due.
- **Kidding:** 150 days later she kids. A quarter of the time she has 1, half the time twins, a quarter triplets, with half of them bucklings. Kids that don't fit in the shed's 8 places are sold to a neighbour at once for $75 each, recorded as farm sales.
- **Kids:** they're born with their mother's id. For their first 60 days they eat and drink nothing of their own, and drink her milk instead.

## Her milk
- **When:** kidding brings her into milk for 300 days.
- **How much:** 2 L a day at first, rising to 3 L at day 40, then falling to 1 L by the end.
- **Each hour:**
  - her milk goes into her udder, which holds 0.75 of a day's milk;
  - each nursing kid drinks 0.75 L a day of it, but never more than 80% of what she makes;
  - a hungry or sick doe makes no milk.
- **A full udder:** while it stays full she makes less, and the drop gets steeper the longer it stays full. Once she's milked, she slowly recovers.
  - Milked twice a day: she stays at full yield.
  - Milked once a day: she gives about three quarters as much.
  - Never milked: she dries off in about 5 days.
- **Drying off:** at the end of her 300 days, or when her yield falls below a quarter. A banner says so, and she has no more milk until she kids again.
- **Saved on each goat:** `motherId`, `pregnantDays`, `lactating`, `daysInMilk`, `udderL`, `milkFactor`, `fullHours`, `onStand`. The livestock state also counts `goatsBorn`.

## The Milk Stand
- **Building it:** Build tab, Farming and Livestock: 3 Lumber and a Box of Nails, built in one go with the Hammer. Turn it with the wheel.
- **What it is:** a raised platform with a ramp at the back, and a head stanchion and feed box at the front.
- **Sending a doe:** on the shed screen, choose a doe in milk and press **Take her to the Milk Stand**. She goes to the nearest free stand, where she's drawn eating at the feed box, and she's hidden from the herd.
- **Milking:** equip the Bucket and hold click on her. Each stroke, every 0.45 s, draws 0.1 L. Every whole litre goes into the pack as a Goat Milk, and the aim line shows what's left and what's in the pail.
- **When she's milked out** she goes back to the herd by herself, and half a litre or more left in the pail counts as one more Goat Milk. E at the stand sends her back sooner.
- **Saved on its pile:** `jobCount` is her id, and `jobHours` is the milk in the pail. With the Hammer, R takes the stand down once it's empty.

## The shed screen
- **The rows** show "in milk, 1.2 L to milk", "kids due in N days" or "on the Milk Stand" when they apply.
- **A seventh button:** Take her to the Milk Stand.

## Know-how and tips
- **Entry 48, "Breeding and Milking Goats":** unlocks on placing a Milk Stand, a doe being bred or kidding, a milking, or first holding Goat Milk.
- **A tip for Goat Milk.**

## Art
- **structure_milkstand:** Blender, 324 tris, one wood material, with a Build icon. The doe on the stand is the goat model.

## Not in L2b (next)
- **L2c:** cheese and butter.

# L2c as built (2026-11-29): cheese and butter

## Mike's answers
- **Cheese:** soft cheese only.
- **Butter:** the cream rises, then it's churned.
- **Where:** in the Kitchen.
- **Rennet:** bought, or later from a butchered kid (L2e).

## At a Countertop in the Covered Outdoor Kitchen
- **E starts a batch** from what you carry. One batch sits on a counter at a time, drawn as a crock on the counter.
  - **Soft Goat Cheese:** 4 Goat Milk, 1 Salt and 1 Rennet set for 12 hours, then E takes the Goat Cheese.
  - **Cream:** without Rennet, 4 Goat Milk settle for 24 hours, then E skims 1 Goat Cream and gives the 3 Goat Milk back.
- **While a batch is running,** E and the prompt show the hours left.
- **R fits a carried Butter Churn** on the counter, and it's drawn there.
- **Churning:** with the churn fitted and at least 2 Goat Cream in the pack, bare hands, held click on the counter churns. It takes 15 strokes, one every 0.4 s, and gives 1 Goat Butter and 1 Buttermilk. The strokes aren't saved.
- **With the Hammer,** R first takes the churn and the batch's milk back, and the next R dismantles the counter as before.
- **Saved on the Countertop's pile:**
  - `jobItem`: the batch (`dairy_cheese` or `dairy_cream`).
  - `digProgress`: the game hour it started.
  - `cropFlags` bit 1: the churn.

## Items and the market

| Item | Weight | Keeps | Market |
|---|---|---|---|
| Goat Cheese | 0.5 kg | 14 days | the Trading Post buys it for $8 (Farm) |
| Goat Butter | 0.25 kg | 30 days | the Trading Post buys it for $5 (Farm) |
| Goat Cream | 0.3 kg | 3 days | not sold |
| Buttermilk | 1 kg | 2 days | not sold; drink it for thirst |
| Rennet | 0.02 kg | keeps | Stocked at $2 |
| Butter Churn | 4 kg | keeps | Stocked at $45 |

- **Ledger:** Rennet and the Butter Churn are listed under other goods.

## Know-how and tips
- **Entry 49, "Cheese and Butter":** unlocks on starting a batch, fitting the churn, churning, or first holding any dairy item or the churn.
- **Tips** for all six items. The Goat Milk tip now points to the Countertop.

## Art
- **Six small Blender items** (12 to 680 tris), with icons: a cheese round, a butter pat on paper, a cream crock, a buttermilk jug, a rennet packet and a wooden dash churn.
- **On the counter,** the churn uses `item_butter_churn`; the batch is a simple crock shape.

## Not in L2c (next)
- **L2d:** escapes, coyotes and hoof trimming.

# L2d as built (2026-11-29): escapes, coyotes and hooves

## Mike's answers
- **Fences:** deer fence holds goats; wattle doesn't.
- **A loose goat:** walk up and press E to lead it home.
- **Coyotes:** a shed door you shut at night.
- **Hooves:** "I think we need to have a Vet on our phone that keeps details about the livestock and also handles emergencies and routine checkups, for a cost, but also be able to do everything ourself if we have the tools or equipment."
- **The Vet,** asked as follow-ups: its own slice after L2d (L2f), for all livestock. It handles all four:
  - records for every animal;
  - routine checkups (hooves, vaccinations, deworming);
  - emergencies;
  - health problems to prevent.
- **Vet visits:** routine visits are booked; emergencies get the vet out right away.

## Escapes
- **The pen check:** when the pen is measured, it also checks whether the shed's front stands in a ring of deer fence and gates alone. That's saved as `cropFlags` bit 2, and the shed screen says "deer fence" or "wattle: goats hop it".
- **Hopping out:** at 10 a.m. each goat in a pen that isn't goat-proof has a 1 in 15 chance to hop out. This only happens with the door open, the goat not on the Milk Stand, and not already loose.
  - It appears 2.5 to 5 m outside an edge of the pen, and a banner and the Know-how say so.
- **While it's loose:**
  - it wanders within 3 m of that spot;
  - every daylight hour it nibbles the nearest garden bed within 25 m that a deer could reach and would eat (half a deer's bite), with a banner every few hours;
  - it has a collider and a "Lead the goat home" E prompt (`LooseGoat`);
  - it comes home by itself at 7 p.m.
- **Saved on the goat:** `escaped`, `escX`, `escZ`.

## Coyotes and the shed door
- **The door:** R at the shed with nothing to pour shuts or opens it, and so does a new Door button on the shed screen. It's drawn as two plank leaves across the open side.
  - With the door shut, the goats stay in the shed, by day too.
  - It's saved as `cropFlags` bit 1, and the shed starts with it open.
- **The nightly roll:** at 9 p.m. a shed with goats has a 1 in 6 chance of a coyote, coming at some hour from 10 p.m. to 4 a.m. (saved in `picksTaken`).
- **A shut door or a goat-proof pen keeps it out.** Otherwise it takes a kid if there is one. If there isn't, 1 time in 3 it takes a young goat, or failing that a doe.
- **Every loss:** a banner, a Journal note, and the lost count.
- **No coyote is drawn yet.** Like the fox, it could later be the wolf model scaled and tinted.

## Hooves
- **Growth:** `hoofDays` counts up for every goat.
  - From 60 days, the shed screen says "hooves need trimming".
  - From 90 days the goat is lame: she gives two thirds of her milk and walks at half speed.
- **Trimming yourself:** buy Hoof Trimmers ($18, Trading Post). On the shed screen, choose any goat due a trim (30 days or more) and press "To the Milk Stand to trim". Then, with the trimmers in your pack, hold click on her with bare hands: 8 strokes, one every 0.5 s, resets her hooves.
  - A doe in milk stays on the stand to be milked; any other goat goes straight back.
- **The Vet** will also trim, in L2f.

## The shed screen
- **Status line:** shows the door and whether the pen holds goats.
- **Herd line:** counts loose goats.
- **Rows:** show "loose outside the pen!", "hooves need trimming" or "lame", in warning colour.
- **Buttons:** an eighth button, Shut/Open the Door. The Milk Stand button now also sends a goat to be trimmed.

## Know-how and tips
- **Entry 50, "Guarding the Herd":** unlocks on a goat getting loose, a coyote, using the door, a trim, or first holding Hoof Trimmers.
- **A tip for the trimmers.**

## Art
- **item_hoof_trimmers:** 60 tris, with an icon.

## Not in L2d (next)
- **L2e:** butchering a goat at a Gambrel on the Processing Station, like a deer. A butchered kid can give rennet.
- **L2f, the Vet:** a phone app with:
  - records for every animal;
  - booked routine visits (hooves, vaccinations, deworming), with a DIY kit for each;
  - emergency call-outs that come right away at a higher fee;
  - health problems that come on when checkups are skipped.

# L2e as built (2026-11-29): butchering a goat

## Mike's answers
- **Which goats:** any goat. A Butcher button on the shed screen sends the chosen goat to the station.
- **Yield:** like a deer, smaller. Meat, a hide, bones and offal, scaled to the goat; a kid gives less, plus rennet.
- **Goat hide:** its own item on the Hide Frame, tanning into Goat Leather, sold apart from deer.
- **Extra kids:** keep all kids. No more selling the ones with no room; the shed can be crowded past 8, and you sell or butcher to bring it down.

## The Gambrel
- A steel spreader bar on a tall post: Trading Post, $25, 3 kg. R fits it to a Processing Station (cropFlags bit 2; the Drum Plucker is bit 1).
- The station can hold a goat only with the Gambrel fitted, and only one job at a time (a bird or a goat).
- Taking the station down with the Hammer gives back the Gambrel and the Drum Plucker whole (the plucker was not given back before).

## The work
1. **Butcher (shed screen):** sends the chosen goat to the nearest free station with a Gambrel. She waits there, tied, still one of the herd (GoatState.atGambrel). She is hidden from the pen and can't escape or be taken by a coyote. **E at the station leads her back.** Selling her or her dying unties her.
2. **Dispatch:** the Knife, hold click (2 strokes). A quiet line thanks her, she leaves the herd (goatsButchered counts her), and she is hung on the gambrel.
3. **Skin and dress:** the Knife, hold click: 16 strokes for a grown or young goat, 8 for a kid. Everything goes into the pack; what doesn't fit waits on the station for E.

| Goat | Goat Meat | Goat Hide | Sinew | Soup Bones | Blood and Offal | Rennet |
|---|---|---|---|---|---|---|
| Grown buck | 6 | 1 | 1 | 2 | 2 | - |
| Grown doe | 5 | 1 | 1 | 2 | 2 | - |
| Young (4 to 10 months) | 3 | 1 | 1 | 2 | 2 | - |
| Kid (under 4 months) | 2 | 1 | - | 1 | 1 | 2 |

(A deer gives 8 venison.) The station's pile keeps the goat's id while she waits, then her kind (jobCount) and age (digProgress) while she hangs.

## The goods
- **Goat Meat** (2 kg, 3 days): cooks at a fire to **Cooked Goat** (5 days), and salts, dries and smokes like venison. The Trading Post pays $3 and $4 (one pool, Farm group).
- **Goat Hide** (2 kg, spoils in 6 days): salts with 1 Salt into a **Salted Goat Hide** (a year). Either laces into the Hide Frame and scrapes in 14 strokes (a deer's is 20), then dries 12 daylight hours into **Goat Rawhide**.
- **Goat Rawhide** goes in the Tanning Vat beside a deer's Rawhide, with the same 4 Tanbark and 20 L of water each, and comes out as **Goat Leather** in 7 days. It can't be brain-tanned on the frame.
- Prices: Goat Hide and Salted Goat Hide $5, Goat Rawhide $8, Goat Leather $20 (Leather is $30). All Hides group, each its own pool.

## Every kid kept
- Kids are no longer sold when the shed is full. The shed screen shows "crowded" in warning colour past 8, and the goat rows page with a "Show the next goats" button. Orders stay blocked while it is full. A crowded shed simply eats and drinks more.

## The shed screen
- A ninth button, **Butcher the doe / buck / kid...** (the action buttons are now 60 px tall with 8 px gaps).
- A goat at the gambrel shows "tied at the gambrel" and can't go to the Milk Stand.

## Know-how and tips
- **Entry 51, Butchering a Goat** (draft for Mike to change). It opens when a goat is dispatched or dressed, or a Gambrel, Goat Meat, Cooked Goat, Goat Hide, Salted Goat Hide, Goat Rawhide or Goat Leather is first held.
- Tips of 80 characters or fewer for all seven items.

## Art
- Seven items from goat_butcher_items.blend, with icons. The gambrel, the tied goat and the hanging carcass on the station are drawn by code.

## Not in L2e (next)
- **L2f, the Vet:** a phone app with:
  - records for every animal;
  - booked routine visits (hooves, vaccinations, deworming), with a DIY kit for each;
  - emergency call-outs that come right away at a higher fee;
  - health problems that come on when checkups are skipped.

# L2f as built (2026-11-29): the Vet and animal health

## Mike's answers
- **Animals:** goats and chickens.
- **Goats' routine care:** hoof trims, a yearly vaccination, deworming, and a yearly checkup.
- **Emergencies:** an injury, or a sick animal.
- **Fees:** a call-out fee plus a fee per animal.
- From before: records for every animal; routine visits and emergencies for a cost; everything can also be done yourself with the right supplies.

## Records and care (days since each was last done, kept on every goat and bird)

| Care | Every | Skipped |
|---|---|---|
| CDT vaccination (goats) | 365 days; a kid is born needing its first | sickness 4 times as likely |
| Deworming (goats) | 90 days | sickness twice as likely; a doe gives a fifth less milk |
| Hoof trim (goats, L2d) | 60 days | lame at 90: half speed, a third less milk |
| Checkup (goats) | 365 days, Vet only | sickness half as likely again |
| Flock checkup (chickens) | 365 days, Vet only | a bird twice as likely to sicken |

- Bought goats come with their records up to date. Old saves start everything as just done.
- **Sickness** is rolled at 7 a.m.: a goat 1 in 600 a day, a bird 1 in 900, times the factors above.
- **Injury:** a coyote, fox or hawk that gets in hurts an animal instead of taking it 1 time in 3. A loose goat comes home hurt 1 time in 8.
- **A sick or hurt animal** loses health every hour until treated. A sick goat lasts about 3 days, a hurt one 4; a bird about 2 and 2.5. It mends once treated. A banner and a Journal note say what happened, and a death says it was never treated.

## The Vet app (phone, needs service)
- **Emergencies:** "Call the Vet now", $120 plus $25 for each sick or hurt animal. The Vet comes within the hour and treats them all, goats and birds.
- **Each goat shed:** a record row for every goat (trouble first, then Vaccine, Worming, Hooves and Checkup, each "in N days" or "overdue"). "Book a visit" covers every goat with anything due within 30 days: $40 plus $10 a goat. The Vet comes the next morning at 9 a.m., does all of it, and treats anything wrong.
- **Each coop:** the flock's checkup and how many are ailing. "Book a flock checkup" is $40 plus $2 a bird, next morning at 9; it treats any sick or hurt bird.
- Paid when booked, on the Ledger's Contractors line.

## Doing it yourself
- Trading Post: **CDT Vaccine** $6, **Dewormer** $5, **Wound Kit** $8, **Livestock Medicine** $10 (one dose each).
- **Goats:** the shed screen's "To the Milk Stand for care" sends any goat needing something. Hold click on it with bare hands: an injury (Wound Kit, 8 strokes) or sickness (Medicine, 3) first, then the vaccine (3), dewormer (3), then a hoof trim (Hoof Trimmers, 8). Each dose is used up; the trimmers are kept. Keep holding for the next job; she goes back when there's nothing left she needs.
- **Chickens:** a new "Treat" button on the coop screen uses a Wound Kit or Medicine on the chosen bird.
- Only the Vet does a checkup.

## Screens
- Goat shed and coop rows show "sick!" or "injured!" in warning colour.
- The coop screen has ten buttons now (56 px tall, 6 px gaps).

## Know-how and tips
- **Entry 52, Animal Health and the Vet** (draft for Mike to change).
- Tips of 80 characters or fewer for the four supplies.

## Art
- The Vet app icon (a white cross and paw print on green). The four supplies are modelled in Blender, with icons. There's no Vet seen on the homestead yet; visits are banners.

## Not in L2f (next)
- A Vet's truck that drives up for visits.
- L3 rabbits and L4 fields, from the Farming and Livestock plan.
# Rabbits (L3): Mike's answers (2026-12-01)
- **Housing:** a Rabbitry: a small shed with a wall of wire cages.
- **Feed:** Hay, Rabbit Pellets (bought), garden greens, and grazing in a fenced run off the rabbitry.
- **Breeding:** all year round, slower in winter. The player chooses when to put a doe in with the buck. A 31-day gestation, 4 to 8 kits, weaned at 6 weeks, grown at about 5 months; fewer and smaller litters in deep winter. (This replaces Rabbits.md's game-fast 15-day numbers.)
- **Trouble:** night predators at an open door; summer heat; Vet care.
- **Butchering:** like the chicken, at the Processing Station with the Knife: a Whole Rabbit, the pelt, giblets, bones and offal.
- **Pelts:** Small Furs (the same as a trapped rabbit's), which go on to the Fur Hat and Fur Mittens.
- **Stock:** a trio of 2 does and a buck; live rabbits sold as breeding stock; the manure goes straight onto the garden.

# L3 as built (2026-12-01): rabbits
The numbers are Claude's first pass, for Mike to change. RabbitRules and RabbitButcherRules have every number and word.

## The Rabbitry
- **Build tab, Farming and Livestock:** a staged site. Deliver 8 Lumber, 2 Logs, 2 Wire Mesh and a Box of Nails in any order, then finish it with the Hammer (30 blows). Turn it with the wheel so the open front faces where you like.
- **What it is:** a 2.4 m by 1.6 m shed, open at the front, with 8 wire cages in two tiers along the back. A doe's kits share her cage until they are weaned.
- **Its stores:** a hay rack (one bale, 20 kg), a pellet feeder (one 25 kg bag), a greens box (10 kg) and water crocks (20 L).
- **R at the rabbitry,** in turn: a bale of Hay, a bag of Rabbit Pellets, greens (Tall Grass, Lettuce, Kale, Carrots, by their weight), or water; with nothing to put in, R shuts or opens the doors.
- **R with the Shovel** mucks out the droppings tray as Rabbit Manure.
- **R with the Hammer** takes it down for half its materials, once it is empty.
- **E** opens the rabbitry screen.
- **Saved on its pile:** soilMoisture Hay, leachHours Pellets, contaminatedHours greens, jobHours water, digProgress run grass, chillDays run area, cropDamage hours without food or water, cropFlags bit 1 the doors shut, picksTaken tonight's raider hour, soilSpent droppings, jobCount the day of the last heat warning.
- **Art:** drawn by code for now (plank walls, wire cages, the stores); `structure_rabbitry` is the swap point for a Blender model.

## Feeding and the run
- **A day:** a grown rabbit eats 0.2 kg and drinks 0.5 L; a young one 0.12 kg and 0.3 L; a doe nursing a litter 0.45 kg and 1 L. Kits take nothing of their own.
- **Order:** grass in the run when they are out, then greens, Pellets and Hay.
- **The run:** the closed ring of fence the spot just outside the front stands in (the goats' pen rules, from 4 m²). They are out from 7 a.m. to 7 p.m. with the doors open. The grass grows by the season, as in the goat pen.
- **Neglect:** a day without food or water and they're hungry; after 2 days they sicken (a sick rabbit lasts about 3 days); fed again, they mend.

## The rabbits
- **Ordering:** on the phone (Contractors, a Rabbits section) or from the screen, delivered at 9 a.m. the next day. A starter trio (2 does and a buck) is $90; a doe $35; a buck $30. Bought rabbits are 6 months old.
- **Ages:** a kit until 6 weeks (nursing in its mother's cage), young until 5 months, then grown.
- **Selling:** a weaned rabbit, from the screen, as breeding stock: grown, half what one costs; young, $10. Unweaned kits can't be sold, and nor can a doe with kits under 4 weeks old; selling a doe with older kits weans them.
- **Crowded:** past 8 weaned rabbits the screen warns in red and orders stop until some are sold or butchered.

## Breeding
- **Breed her** (screen): a grown, healthy doe, not carrying, whose youngest kits are at least 4 weeks old, with a grown, healthy buck in the rabbitry. Once a day.
- **She takes** 85% of the time; in December, January and February 50%.
- **She kindles** 31 days later: 4 to 8 kits, or 2 to 5 in deep winter. A banner and a Journal note.
- **If she dies,** kits under 3 weeks die with her; older ones are weaned early.

## The droppings
- Each weaned rabbit drops 0.15 kg a day into the tray (40 kg).
- The Shovel takes it out 5 kg at a time as **Rabbit Manure** (5 kg), which E spreads on a garden bed just like Fertilizer.
- A full tray makes sickness twice as likely.

## Troubles
- **Foxes and raccoons:** at 9 p.m., 1 night in 6, something comes between 10 p.m. and 4 a.m. Shut doors keep it out. Otherwise it takes a kit, else a young rabbit, else 1 time in 3 a grown one; a third of the time it only hurts one.
- **Heat:** from 30 °C, each hour, a rabbit out in the run or in a rabbitry with no water has a 1 in 30 chance of heatstroke (a sickness); shut in the shade with water, 1 in 400. A warning banner once a day.
- **Sickness:** rolled at 7 a.m., 1 in 700 a day; twice that with the checkup overdue, twice again with a full tray.

## The Vet
- A sick or hurt rabbit loses health as a bird does.
- **Treat** (screen): a Wound Kit or Livestock Medicine from the pack.
- **The Vet app:** each rabbitry has a checkup row ($40 and $2 a rabbit, next morning at 9; it treats any that are ailing). An emergency call-out treats the rabbits too.

## Butchering (L3c)
- **Butcher** (screen): a weaned rabbit (not a doe with kits under 4 weeks) goes to the nearest free Processing Station and leaves the rabbitry. No Gambrel needed.
- **At the station:** the Knife, hold click: dispatch (2 strokes, a quiet thank-you), then it is hung by a hind leg; skin and dress (8 strokes for a grown rabbit, 6 for a young one).
- **It gives:** a Whole Rabbit, Small Furs (the pelt), Soup Bones, Blood and Offal, and Giblets from a grown rabbit.
- **Whole Rabbit** (1.2 kg, 3 days) roasts at a fire into a **Roast Rabbit**; the Trading Post pays $6.
- **Small Furs** go the trapped rabbit's way: salt, the Hide Frame, softening, the Smokehouse, Tanned Furs, then a Fur Hat or Fur Mittens.

## Items and the market
- **Rabbit Pellets** (25 kg, $14, Stocked), **Rabbit Manure** (5 kg, not sold), **Whole Rabbit** ($6, bought), **Roast Rabbit** (40 hunger, 5 days).

## Know-how and tips
- **Entry 55, Keeping Rabbits** and **Entry 56, Butchering a Rabbit** (drafts for Mike to change).
- Tips of 80 characters or fewer for the four new items; the Wound Kit and Medicine tips now mention rabbits.

## Art
- **livestock_rabbit:** the Forest Animals Pack rabbit with HDRP materials (body, and the fur shell cut out by its alpha) and its own controller (idle, walk, run, eat, sit, lie, look). Built by Homestead > Art > Build Rabbit From Animals Pack (RabbitArtBuilder).
- **animal_rabbit** (the wild rabbit) is the same rabbit at 0.8 scale, with Pose_Alive, Pose_Dead (the end of its Death clip) and Vitals. The old Blender rabbit is kept as animal_rabbit_blender.
- **Editor tool:** PrefabPreview renders art to Temp/McpShots for checking.

## Not in L3 (next)
- Blender models for the Rabbitry and the four new items. For now RabbitryArtBuilder (Homestead > Art > Build Rabbitry And Rabbit Items) bakes the code-drawn shell into structure_rabbitry and makes simple block models for item_rabbit_pellets, item_rabbit_manure, item_whole_rabbit and item_roast_rabbit, so they have Build and Inventory icons.
- L4 fields.

# FR1 as built (2026-12-22): free-range chickens
Design: docs/superpowers/specs/2026-12-22-free-range-livestock-design.md. The numbers are Claude's first pass, for Mike to change; FreeRangeRules has every one.

## The switch
- **Coop screen:** a "Free range: On/Off" button. It stays as set until changed. The status line says "Free range" or "In the run". Saved as coop `cropFlags` bit 8.
- **Who goes out:** with the switch on and the door open, from 6:30 a.m. (the hourly tick lets them out at 7) until 7 p.m. The sick, the hurt and a hen sitting in the nest box stay home; chicks go where the hens go.
- **Coming home:** from 7 p.m. they head for the run's front and are in by 7:30; any not there by then are placed home. A door shut on birds that are out leaves them outside (saved as `BirdState.outside`) until it opens; at night they wait by the run.

## Out in the yard
- **Range:** about 30 m from the coop, on open ground: off water, 1.5 m clear of built things (5 m of cabins, the kitchen and pole barns), and on the coop's side of every closed fence ring (FreeRangeRoam).
- **Feed:** a bird out eats a third less from the feeder in spring, summer and fall, a tenth less in winter.
- **Hawks:** 1 day in 4 on a free-range day (a grown rooster halves it); Run Netting doesn't cover birds out. The banner says "from the yard".
- **Foxes:** at night only through an open door, or at birds left outside (worked out, no fox drawn then).
- **Garden:** each daylight hour with birds out, a 1 in 4 chance they scratch the nearest planted bed within 30 m that no closed fence ring keeps them out of: a quarter of a deer's bite, a banner at most every 3 hours.

## Hidden nests
- **Laying out:** at 8 a.m. each laying hen out in the yard has a 1 in 10 chance to start laying in a hidden nest (one per coop at a time, a spot in her range). She keeps laying there while she is out until it is found, spoils or is sat on. Up to 12 eggs; more are lost.
- **Finding it:** drawn as a little straw scrape with its eggs (swap point `Art/livestock_hidden_nest`). E picks the eggs up. 14 days after it was started it spoils and is gone.
- **Going broody outside:** at the broody hour in spring and summer, with a grown rooster, a nest of 6 or more eggs may get a sitting hen by the nest-box rules (capped by the coop's room). She sits there day and night, where the fox can find her; the chicks hatch into the coop after 21 days.
- **Saved:** `LivestockState.hiddenNests` (id, coop, x, z, eggs, first egg day, sitter) and `BirdState.nestId`. Older saves load with none. A nest whose coop is gone is removed.

## Know-how
- **Entry 57, Free-Ranging Your Animals** (Journal_KnowHow_Text.md, word for word): opens when the switch is first turned on.


# FR2 as built (2026-12-23): free-range goats
Design: as FR1. The numbers are Claude's first pass, for Mike to change; FreeRangeRules has every one.

## The switch
- **Shed screen:** a "Free range: On/Off" button. It stays as set until changed. The status line says "Free range" or "In the pen". Saved as shed `cropFlags` bit 4.
- **Getting out of the pen:** through a Gate in the pen (the gate with the pen on one side and the yard on the other), over a wattle pen (they hop it, as loose goats do), or straight out with no pen. A deer-fence pen with no gate keeps them in, and the button says to put a Gate in it.
- **Who goes out:** with the switch on and the door open, from 6:30 a.m. until 7 p.m. The sick, the hurt, a goat on the Milk Stand or at the Gambrel, and a loose one stay as they are; kids under 60 days go where their mother goes. Saved as `GoatState.outside`; older saves load with every goat in.
- **Coming home:** from 7 p.m. each walks back along its trail to the gate and in; any still out at 7:30 is placed home. A door shut on goats that are out leaves them outside, waiting by the gate.

## Out in the range
- **Range:** about 40 m from the pen's gate (or the shed door), on open ground (FreeRangeRoam). A goat only walks a leg whose straight line crosses no deer fence or gate, and goes home by the legs it came, so it never cuts through a fence.
- **Feed:** a goat out browses first (a day: spring 1.6 kg, summer 1.8, fall 1.2, winter 0.2, of its 2 kg), then eats Hay from the rack. The pen grass isn't eaten while they're out and keeps growing.
- **Garden:** each daylight hour each goat out nibbles the nearest unfenced crop within 40 m, half a deer's bite, as a loose goat does; deer fence keeps them off. One banner every 3 hours.
- **Young trees:** at noon each goat out has an even chance to browse a regrowing sapling within 40 m that is below half grown and not inside deer fence. One under 35 days old is eaten back to the ground (it sprouts again the next day); a bigger one loses 14 days of growth. One banner a day.
- **Escapes:** a goat out is already out: no fence-hop roll for it.
- **Coyotes:** a shut door or a goat-proof pen keeps them off the goats inside, but not off any left outside.

## Know-how
- **Entry 57, Free-Ranging Your Animals:** now covers goats too, and opens when either switch is first turned on.

# Feeding from the stores (2026-12-23, Mike)
- R at a Chicken Coop, Goat Shed or Rabbitry fills everything that has room at once (prompt "Feed and water"); the screens' buttons use the same supply.
- Feed, Hay and Rabbit Pellets: the pack first, then a Pole Barn within 50 m of the building (BarnRules.FeedRadius), nearest first. Greens: the pack only.
- Water: what is carried (worst first), then Water or Rain Barrels and wells within 50 m, nearest first; the barrel or well goes down by what was used.
- The message says what was filled and where from, e.g. "Filled the hay rack and the trough  (from the barn and the well)".
- Code: AnimalSupplyRules (words, reach), LivestockSupply (taking); tests FeedFromStoresTests.
