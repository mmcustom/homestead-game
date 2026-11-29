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

