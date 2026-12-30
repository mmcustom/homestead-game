using System;
using System.Collections.Generic;

// Journal "Know-how" (Journal_KnowHow_Text.md, decided by Mike 2026-10-27): short step-by-step entries that unlock the first time the player
// holds the key item or first builds the structure, so a player who finds Ash, a Kettle or a hopper site is told how the chain works. Pure and
// engine-free so edit-mode tests cover it. The text below is Mike's, word for word; JournalManager keeps only the ids that have unlocked.
//
// Also the short hints the Inventory rows, prompts and flashes show (the next step in the chain), kept here so their lengths are tested.
public static class KnowHowRules
{
    // The entry ids (what a save keeps).
    public const string Ash = "ash";
    public const string Kindling = "kindling";
    public const string Tripod = "tripod";
    public const string Tapping = "tapping";
    public const string Syrup = "syrup";
    public const string Hopper = "hopper";
    public const string Potash = "potash";
    public const string Charcoal = "charcoal";
    public const string IronOre = "ironore";
    public const string Smelting = "smelting";
    public const string Smithy = "smithy";
    public const string Melee = "melee"; // Hands M0e-3: fists and the Knife. Only the id is saved, in the journal's existing know-how list (no new save field).
    public const string Spoilage = "spoilage"; // Food_Spoilage_and_Preservation.md: Claude's draft text, for Mike to change as he likes
    public const string Drying = "drying";     // Food_Spoilage_and_Preservation.md 3: Claude's draft text, for Mike to change as he likes
    public const string Salting = "salting";   // Food_Spoilage_and_Preservation.md 4: Claude's draft text, for Mike to change as he likes
    public const string Smoking = "smoking";
    public const string Cellar = "cellar";
    public const string Hides = "hides";
    public const string Garden = "garden";    // Gardening_Basics.md (slice GB1): Claude's draft text, for Mike to change as he likes
    public const string Sawmill = "sawmill";  // Saw_Pit_Sawmill_and_Salt_Barrel.md 2: Claude's draft text, for Mike to change as he likes
    public const string BarkTanning = "bark_tanning"; // Tanning_Hides_and_Furs.md 8 (slice T4): Claude's draft text, for Mike to change as he likes
    public const string BrainTanning = "brain_tanning"; // Tanning_Hides_and_Furs.md 8 (slice T3): Claude's draft text, for Mike to change as he likes
    public const string HideFrame = "hide_frame"; // Tanning_Hides_and_Furs.md 8 (slice T2): Claude's draft text, for Mike to change as he likes     // Tanning_Hides_and_Furs.md 8 (slice T1): Claude's draft text, for Mike to change as he likes
    public const string Sawing = "sawing";     // Saw_Pit_Sawmill_and_Salt_Barrel.md 1: Claude's draft text, for Mike to change as he likes     // Food_Spoilage_and_Preservation.md 6: Claude's draft text, for Mike to change as he likes   // Food_Spoilage_and_Preservation.md 5: Claude's draft text, for Mike to change as he likes

    // Gardening GB2 to GB4 and Greenhouses G1 to G6 (2026-11-27): Claude's draft text, for Mike to change as he likes
    public const string BetterBeds = "better_beds";
    public const string SeedSaving = "seed_saving";
    public const string Fences = "fences";
    public const string ColdFrames = "cold_frames";
    public const string HoopHouses = "hoop_houses";
    public const string GlassHouses = "glass_houses";
    public const string GreenhouseHeat = "greenhouse_heat";
    public const string Watering = "watering";
    public const string Venting = "venting";
    public const string Power = "power"; // slice E1 (2026-11-28): Claude's draft text, for Mike to change as he likes
    public const string Electrician = "electrician"; // slice E4 (2026-11-28): Claude's draft text, for Mike to change as he likes
    public const string Cordless = "cordless_tools"; // slice E3 (2026-11-28): Claude's draft text, for Mike to change as he likes
    public const string Powered = "powered_upgrades"; // slice E2 (2026-11-28): Claude's draft text, for Mike to change as he likes
    public const string Hearth = "cabin_heat"; // slice H1 (2026-11-28): Claude's draft text, for Mike to change as he likes
    public const string Chickens = "keeping_chickens";
    public const string Chicks = "broody_hens";
    public const string Predators = "guarding_flock";
    public const string Mushrooms = "wild_mushrooms"; // Forest F3 (2026-11-30): Claude's draft text, for Mike to change as he likes
    public const string Beech = "beech_trees"; // Forest F2 (2026-11-30): Claude's draft text, for Mike to change as he likes
    public const string Rabbits = "keeping_rabbits"; // slice L3 (2026-12-01): Claude's draft text, for Mike to change as he likes
    public const string RabbitButcher = "butchering_rabbit"; // slice L3c (2026-12-01): Claude's draft text, for Mike to change as he likes
    public const string FreeRange = "free_ranging"; // free range FR1 (2026-12-22): Claude's draft text, for Mike to change as he likes
    public const string DugPond = "dug_pond"; // dug ponds (2026-12-29): Claude's draft text, for Mike to change as he likes
    public const string DirtTopsoil = "dirt_topsoil"; // terrain digging (2026-12-24): Claude's draft text, for Mike to change as he likes
    public const string VetCare = "animal_health"; // slice L2f (2026-11-29): Claude's draft text, for Mike to change as he likes
    public const string Butchering = "butchering_goat"; // slice L2e (2026-11-29): Claude's draft text, for Mike to change as he likes
    public const string Herd = "guarding_herd"; // slice L2d (2026-11-29): Claude's draft text, for Mike to change as he likes
    public const string Dairy = "cheese_butter"; // slice L2c (2026-11-29): Claude's draft text, for Mike to change as he likes
    public const string Milking = "milking_goats"; // slice L2b (2026-11-29): Claude's draft text, for Mike to change as he likes
    public const string Goats = "keeping_goats"; // slice L2a (2026-11-29): Claude's draft text, for Mike to change as he likes
    public const string Processing = "processing_bird"; // slice L1d (2026-11-29): Claude's draft text, for Mike to change as he likes // slice L1c (2026-11-29): Claude's draft text, for Mike to change as he likes // slice L1b (2026-11-29): Claude's draft text, for Mike to change as he likes // slice L1a (2026-11-29): Claude's draft text, for Mike to change as he likes
    public const string DrilledWell = "drilled_well"; // slice P2 (2026-11-27): Claude's draft text, for Mike to change as he likes
    public const string Phone = "phone"; // slice P1 (2026-11-27): Claude's draft text, for Mike to change as he likes
    public const string Barn = "pole_barn"; // slice B1a (2026-11-27): Claude's draft text, for Mike to change as he likes
    public const string Deliveries = "deliveries"; // slice D1 (2026-11-27): Claude's draft text, for Mike to change as he likes

    public readonly struct Entry
    {
        public readonly string id, title, body;

        public Entry(string id, string title, string body)
        {
            this.id = id;
            this.title = title;
            this.body = body;
        }
    }

    // In Mike's order. Titles and bodies are the text file's.
    public static readonly Entry[] Entries =
    {
        new Entry(Ash, "Ash: Collect and Sell", "Burning wood in a campfire or hearth leaves Ash behind. At the fire, press G to collect it (this works whether the fire is lit or out). Firewood leaves 1 Ash for every 3 burned, and Sticks, Branches and Logs leave some too.\n\nAsh sells at the Trading Post for about $2 each, and the price drops a little with every one you sell, then recovers over the next days. You can also leach Ash into Lye, which is worth much more as Potash (see \"From Ash to Potash\")."),
        new Entry(Kindling, "Kindling Bundles", "Felling trees leaves you plenty of Sticks. In the Craft tab, 10 Sticks make 1 Kindling Bundle, which sells for about $1. Use the amount control to craft several at once.\n\nSticks also burn and leave a little Ash (1 Ash for every 12 Sticks)."),
        new Entry(Tripod, "The Tripod and Boiling Water", "Boiling needs the Cooking Pot hung on a tripod over a lit fire. Carrying the Pot is not enough.\n\n1. Craft a Tripod (Craft tab, Fire and Light: 3 Branches and 1 Cordage).\n2. Open Build, then Other, and click Set Up. Aim at a campfire or hearth within 3 m and click when the ghost is green. The Grill cannot take a tripod.\n3. Aim at the tripod and press E to hang the Cooking Pot from your pack.\n4. Stand within 3 m of the lit fire, open Inventory (I) and press Boil on the water.\n\nOne vessel hangs at a time, and pressing E swaps or takes it down. To dismantle the tripod, put the fire out, equip the Hammer and press R; the Tripod and the Pot come back to you."),
        new Entry(Tapping, "Tapping Maples", "Maples run sap only in Winter and Spring, on days that thaw after a freezing night.\n\n1. Craft a Spile (3 Sticks) and a Sap Bucket (1 Log, 3 Branches and 1 Cordage) for each tap.\n2. Equip the Spile. While you hold it, a green droplet floats over each Maple within 80 m that you can tap.\n3. Walk up and click the Maple. One tap per tree, up to 12.\n\nYour taps show a pail marker, visible from far away and on the minimap: grey while filling, amber when 4 L or more is ready, brown-red when the sap has soured. Press E at a tap to collect, and R to take the tap down. Sap sours after 48 hours in the bucket, so check your taps about once a day."),
        new Entry(Syrup, "Sap to Syrup", "10 L of sap boils down to 1 Maple Syrup in about 12 seconds. You need the Cooking Pot hung on a tripod over a lit fire, and you must stand within 3 m of it. Open Inventory (I), find the Maple Sap row and press Boil. It uses no extra Firewood.\n\nCarried sap does not spoil. Syrup sells for about $10 at the Trading Post, and you can eat it too."),
        new Entry(Hopper, "Using the Leach Hopper", "A Leach Hopper turns Ash into Lye. Build it from the Build tab: place the site, deliver 3 Logs and 4 Tall Grass by hand with R (the site holds them between trips), then equip the Hammer and hold click for about 20 blows.\n\nTo use it, put the Hammer away. Press R at the hopper to store the Ash and water you carry; you can load Ash alone or water alone, and top up either one later. It holds 12 Ash (with any Lye waiting) and 12 L of water, and the poorest water goes in first. Press E to start a batch: it turns as much Ash as there is water into Lye, 1 Ash and 1 L per Lye, and anything left over waits for the next batch. A batch leaches for 24 game hours, and sleeping counts. Ash and water you add while a batch runs wait for the next one. E collects the Lye when it is ready. With the Hammer equipped, R dismantles the hopper instead and gives back half the materials, with any Ash or Lye inside (the stored water is lost)."),
        new Entry(Potash, "From Ash to Potash", "Potash sells for far more than the Ash it comes from: about $5 of Potash per Ash, against $2 for the raw Ash. The chain has three steps.\n\n1. Leach. Build a Leach Hopper (see \"Using the Leach Hopper\"), load Ash and water, and wait 24 game hours.\n2. Collect. Press E at the hopper to take the Lye. Lye also sells by itself for about $3, but it is worth more as Potash.\n3. Boil. Buy a Potash Kettle at the Trading Post ($25). Set up a tripod over a lit fire and press E at it to hang the Kettle. Open Inventory (I) and press Boil on the Lye row: 3 Lye and 2 Firewood make 1 Potash in 18 seconds. The Firewood is used up and leaves no Ash.\n\nSell the Potash at the Trading Post (about $16 each)."),
        new Entry(Charcoal, "Charcoal: Burning Logs Slowly", "Charcoal is Logs burned slowly under earth. It burns far hotter than Firewood and is the fuel iron smelting needs in a Bloomery (see \"Smelting Iron in the Bloomery\"). You make it in a Charcoal Pit.\n\n1. Open Build, then Other, and place a Charcoal Pit Site on open dry ground, 3 m clear of other buildings and trees, and not under a roof.\n2. Deliver 4 Clay and 6 Tall Grass with R over as many trips as you like. Then equip the Hammer and hold click on the site to build the pit.\n3. Put the Hammer away. Press R at the pit to load the Logs you carry (up to 6 in all; a Log weighs 8 kg, so a full pit may take two loads).\n4. Press E to light it once it holds 3 Logs. It burns for 24 game hours, even while you sleep or are away, and the Logs are used up. 3 or 4 Logs make 2 Charcoal, 5 make 3 and 6 make 4.\n5. Press E again to collect the Charcoal.\n\nCharcoal sells at the Trading Post for about $1. With the Hammer equipped, R takes the pit down, but not while it burns; you get back half the Clay and Tall Grass and all the Logs and Charcoal inside."),
        new Entry(IronOre, "Iron Ore at the Trading Post", "There is no iron to dig on your land yet, so iron ore is bought. The Trading Post sells Iron Ore for $4 each (3 kg). It buys it back for only $1, so buy only what you will use.\n\nSmelting iron needs Charcoal as well (see \"Charcoal: Burning Logs Slowly\") and a furnace, the Bloomery (see \"Smelting Iron in the Bloomery\")."),
        new Entry(Smelting, "Smelting Iron in the Bloomery", "Iron ore is smelted in a Bloomery, a small furnace of Stone and Clay that burns Charcoal.\n\n1. Buy Iron Ore at the Trading Post and make Charcoal in a Charcoal Pit (see those two entries).\n2. Open Build, then Other, and place a Bloomery Site on open dry ground, 3 m clear of other buildings and trees, and not under a roof.\n3. Deliver 8 Stone and 6 Clay with R over as many trips as you like (about 61 kg in all, so a Hand Cart helps). Then equip the Hammer and hold click on the site to build the bloomery.\n4. Put the Hammer away. Press R at the bloomery to load the Ore and Charcoal you carry, up to 4 of each. You can load one without the other and top up either later.\n5. Press E to start a smelt once it holds 2 Ore and 2 Charcoal. Each 2 Ore and 2 Charcoal make 1 Iron Bar, up to 2 Bars at a time, and the smelt takes 10 game hours, even while you sleep or are away. Ore and Charcoal you add while it smelts wait for the next smelt.\n6. Press E again to collect the Iron Bars.\n\nNobody buys Iron Bars; forge them into iron goods at a Smithy (see \"The Smithy: Forging Iron Goods\"). With the Hammer equipped, R takes the bloomery down, but not while it smelts; you get back half the Stone and Clay and all the Ore, Charcoal and Bars inside."),
        new Entry(Smithy, "The Smithy: Forging Iron Goods", "A Smithy turns Iron Bars and Charcoal into iron goods that sell at the Trading Post, and into an iron Shovel and Pick Axe for your own use. Its forge and anvil stand under a roof.\n\n1. Make Iron Bars first (see \"Smelting Iron in the Bloomery\").\n2. Open Build, then Other, and place a Smithy Site on dry ground, 3 m clear of other buildings and, for the forge fire, 3 m clear of trees. Turn it with the mouse wheel so the open front faces where you want to work.\n3. Deliver 6 Stone, 3 Clay, 2 Logs, 4 Branches and 6 Tall Grass with R over as many trips as you like (about 61 kg in all, so a Hand Cart helps). Then equip the Hammer and hold click on the site to build it.\n4. Put the Hammer away. Press R at the Smithy to store the Iron Bars, Charcoal, Sticks and Cordage you carry (it holds 8 Iron Bars, 8 Charcoal, 6 Sticks and 4 Cordage).\n5. Press E to open the Smithy screen and choose what to forge. Door Hinges take 3 game hours; a Hook Set and a Box of Nails take 2. Each uses 1 Iron Bar and 1 Charcoal. An Iron Shovel (2 Iron Bars, 2 Charcoal, 3 Sticks and 1 Cordage) and an Iron Pick Axe (2 Iron Bars, 2 Charcoal, 2 Sticks and 1 Cordage) take 3 game hours each. A job runs even while you sleep or are away.\n6. Press E at the Smithy to collect the finished item. One job runs at a time, and the next cannot start until the item is collected.\n\nDoor Hinges sell for about $26, a Hook Set for about $18 and a Box of Nails for about $16, and each price drops a little with every one you sell, then recovers over the next days. The Trading Post also stocks the iron Shovel ($12) and Pick Axe ($15). They work like the stone ones but need a quarter fewer blows for everything: a Stone from the outcrop, a stump, Clay and Sand, a Well shaft and a new Outhouse pit. The stone tools stay as they are. With the Hammer equipped, R takes the Smithy down, but not while something is being forged; you get back half the materials and all the Bars, Charcoal, Sticks, Cordage and finished items inside."),
        new Entry(Melee, "Fighting with your hands and a Knife", "Click with empty hands to punch. Fists only stun and startle: a small animal (a Rabbit, Squirrel, Turkey or Duck) stops for about a second and then bolts, a Deer just bolts, and nothing is ever hurt.\n\nEquip a Knife and click to slash, then click again to stab. The clicks alternate on their own, and the first click after a short pause is always a slash. Both reach about 1.5 m. A Knife kills small game (a Rabbit, Squirrel, Turkey or Duck) in one solid hit and leaves a Carcass to field dress, but a Deer is only startled, never hurt.\n\nA punch costs 2 Stamina and a slash or stab 3. Every blow makes noise: animals within 8 m of a punch and 6 m of a Knife blow bolt, so you will rarely catch one that has already noticed you. A blow cannot reach through a wall. A trapped animal cannot be struck; take it out of the trap with a Knife in your pack (it does not have to be equipped)."),
        new Entry(Spoilage, "Food Spoils: Rot and Compost", "Fresh food does not keep. The Inventory and every storage screen show how long each food has left: green while fresh, amber once it is past half its life, red when it is about to spoil. Heat spoils food faster, cold slows it, and freezing weather nearly stops it. A Food Cache keeps food a little longer than your pack.\n\nEating food that is amber or red can make you sick, and the closer it is to spoiling, the more likely.\n\nFood that spoils turns into Rot. Build a Compost Bin (Build tab: 6 Sticks and 2 Cordage, with the Hammer), then press R at it to put in Rot and Tall Grass. Every 4 Rot and 2 Tall Grass become 1 Fertilizer in about 7 days, slower in the cold and not at all while frozen. Press E to take the Fertilizer out. The Trading Post buys it until you have crops to use it on."),
        new Entry(Drying, "Drying Food on a Rack", "A Drying Rack turns fresh food into dried food that is light to carry and keeps for months. Build it from the Build tab: 4 Sticks, 2 Branches and 2 Cordage, with the Hammer.\n\nPress R at the rack to hang Blackberries, Raspberries, Wild Apples, Pawpaws, mushrooms, raw meat or raw fish, up to 12 pieces at a time. They dry only in daylight while it is not raining or snowing: fruit and mushrooms need about 2 days, meat and fish about 3. Food on the rack still ages while it dries, but at half the usual rate.\n\nFruit and mushrooms dry one for one. Meat and fish are cut into strips: the more a piece is worth cooked, the more strips, from 4 for a Small Game Meat or a Bluegill to 8 for a Venison. Dried Meat and Dried Fish are safe to eat without cooking. Press E to take the dried food off; the Trading Post pays more for it than for fresh or cooked food."),
        new Entry(Salting, "Salting Meat and Fish", "Salt keeps raw meat and fish for half a year. Buy Salt at the Trading Post ($2 a bag) and carry a Crock Pot (shaped at the Potter's Shed and fired in the Kiln).\n\nAway from a fire, open Inventory (I): raw meat and fish rows show a Salt button. Each piece takes 1 Salt for every 2 kg it weighs (a Venison takes 2) and is cut into Salt Meat or Salt Fish straight away, one for every dollar it is worth cooked: 4 from a Venison, 2 from a Bluegill. The crock is not used up.\n\nSalt Meat and Salt Fish keep for 180 days and are eaten as they are, no cooking needed. The Trading Post pays more for them than for the same meat fresh or cooked, even after the Salt."),
        new Entry(Smoking, "Smoking Meat and Fish", "A Smokehouse turns raw meat and fish into Smoked Meat and Smoked Fish, the best-paying food the Trading Post buys. Build it from the Build tab: mark out the site, deliver 10 Stone and 4 Clay for the fire pit, then 12 Logs and 6 Lumber, and finish it with the Hammer.\n\nPut the Hammer away and press R at the smokehouse to load raw meat and fish (up to 20 pieces) and Firewood (up to 12), then press E to light the fire. A load smokes for a day and burns 6 Firewood. While the fire burns, the meat does not age. If the Firewood runs out, the smoking stops and the meat starts to age again until you load more Firewood.\n\nEach piece gives one Smoked Meat or Smoked Fish for every dollar it is worth cooked: 4 from a Venison, 2 from a Bluegill. Smoked food keeps for 180 days and is eaten as it is. Press E to collect it; the Trading Post pays $3 a piece, more than for salted, dried or cooked meat."),
        new Entry(Cellar, "The Root Cellar", "A Root Cellar is an earth-covered room for keeping food. Food on its shelves ages a third as fast as outdoors, in every season, and it never freezes: raw meat keeps about 10 days, apples about 6 weeks, and smoked, dried and salted food far longer.\n\nBuild it from the Build tab. Mark out the site and dig it out with the Shovel: it goes down into the ground, and the earth piles up beside it as Dirt, with some Stone. Then deliver 10 Stone, 8 Logs, 4 Lumber and 30 Dirt in any order and finish it with the Hammer. Pick dry ground out of hollows, or rain will run in.\n\nGo in through the door and down the steps, and press E at the shelves at the back to store or take food. The shelves hold up to 300 kg of food."),
        new Entry(Sawing, "Sawing Lumber in a Saw Pit", "A Saw Pit turns Logs into Lumber, so you need not buy it at the Trading Post. Build it from the Build tab: mark out the site, dig the trench with the Shovel, then deliver 6 Logs and 4 Branches in any order and finish it with the Hammer.\n\nPut the Hammer away and press R at the pit to lay Logs across it (up to 6). Then equip the Wood Saw and hold click on the log. Every 2 Logs take 20 strokes and make 3 Lumber, stacked beside the pit. Press E to take the Lumber."),
        new Entry(Hides, "Hides Spoil: Salt or Tan Them", "A fresh Deer Hide or Small Furs will not keep. A Deer Hide spoils in about a week and Small Furs in about five days, faster in summer heat and slower in the cold, and then they turn to Rot. The Inventory shows how long each has left, as it does for food.\n\nTo keep a hide, salt it. Buy Salt at the Trading Post ($2 a bag), then open Inventory (I): a raw hide row shows a Salt button. A Deer Hide takes 2 Salt and Small Furs take 1. A salted hide keeps for about a year and sells for the same as a fresh one."),
        new Entry(HideFrame, "The Hide Frame: Scraping and Rawhide", "A Hide Frame is a square pole frame for working hides, built in one go with the Hammer: 4 Sticks, 2 Branches and 2 Cordage. Find it under Other in the build list.\n\nLace a hide into it with R: a Deer Hide, or up to 4 Small Furs, raw or salted. Then equip the Knife and hold click on the hide to scrape it clean: 20 strokes for a Deer Hide, 8 for furs. Scraping takes off the flesh and fat, and the hair from a Deer Hide; furs keep their hair.\n\nThe scraped hide then dries on the frame in daylight while it is not raining, about 12 hours. A dried Deer Hide is Rawhide, stiff and lasting, which the Trading Post buys for $12. Dried Furs fetch $4 each. Press E to take them off the frame."),
        new Entry(BrainTanning, "Brain Tanning: Buckskin and Furs", "Brain tanning makes a hide soft and lasting. Lace Rawhide or Dried Furs into the Hide Frame with R. With a Crock Pot and 1 litre of water in your pack (a Canteen or Bucket), equip the Knife and hold click on the hide to work the brain-and-water mix into it: 30 strokes for a hide, 10 for furs. Each animal's brains are enough for its own hide.\n\nThe worked hide is a Soft Hide or Soft Furs, white and floppy. Take it off with E and smoke it in the Smokehouse with the meat (R loads it). A Soft Hide takes the room of 2 pieces of meat and Soft Furs 1, and it smokes for the same day on the same Firewood.\n\nIt comes out as Buckskin, golden brown and soft, or Tanned Furs. The Trading Post buys Buckskin for $24 and Tanned Furs for $6 each."),
        new Entry(BarkTanning, "Bark Tanning: Leather", "Bark tanning makes Leather, the strongest hide of all, but it takes a week. You need Rawhide from the Hide Frame, Tanbark and water.\n\nTo get Tanbark you need a Bark Spud, a short iron blade for peeling bark: forge one at the Smithy (1 Iron Bar, 1 Charcoal and a Stick) or buy one at the Trading Post. With it in your pack, the Inventory's Logs row has a Strip button (unless an axe is in your hand). Each Log gives 2 Tanbark and becomes a Peeled Log, which still works anywhere a Log does.\n\nBuild a Tanning Vat (3 Logs and 2 Clay, one click with the Hammer, under Other). Load it with R: Rawhide, up to 4, with 4 Tanbark and 20 litres of water for each hide. Press E to start the soak. After 7 days the hides are Leather, which the Trading Post buys for $30 each. E takes it out."),
        new Entry(Sawmill, "The Sawmill", "A Sawmill saws Logs into Lumber on its own, with a water wheel turned by the creek. It is the next step after the Saw Pit: you need Lumber from the pit to build it.\n\nBuild it from the Build tab, under Other. Mark the site out on the creek bank, within 4 m of the water but out of the creek itself; the wheel goes on the creek side. Deliver 12 Logs, 10 Lumber, 2 Iron Bars, 4 Cordage and 6 Stone with R, in any order, then hammer it up.\n\nLoad Logs with R, up to 20. Every hour the wheel saws 2 Logs into 3 Lumber, even while you are away or asleep, and E takes the Lumber. It stops during a flash flood and starts again by itself when the creek goes down."),
        new Entry(Garden, "The Kitchen Garden", "A kitchen garden feeds you and earns money. Mark out a Garden Bed from the Build tab, under Other: each bed is a 4 by 4 ft square, and beds can stand side by side. Dig each one with the Shovel (hold click).\n\nBuy seed at the Trading Post: seed packets, tomato plants, and potatoes for planting. With the Hoe in hand, aim at a dug bed and press E to plant; R picks which seed. Crops grow day by day with the warmth: lettuce in about 50 days, tomatoes 75, potatoes 100. Tender crops (corn, beans, tomatoes, squash) die in any frost, so plant them after the last spring frost, around the middle of May; lettuce, carrots, potatoes and kale can go in from April.\n\nRain waters the beds. In a dry spell, fill a Watering Can or Bucket and press E on a bed to water it. When a crop is ready, E harvests it; tomatoes, beans and kale keep giving pickings for weeks. A Shovel's R fills an empty bed back in."),
        new Entry(BetterBeds, "Better Beds: Soil, Raised Beds and Frost", "Every crop taken to its end wears a bed's soil. A rich bed grows about 3 crops before it is spent, and a spent bed gives three quarters of a full harvest; beans put a little back. The bed's prompt shows its soil: rich, good, worn or spent. When there is nothing else to do at a bed, E spreads one Fertilizer, and 4 bring a spent bed back to rich. Make Fertilizer in a Compost Bin, or buy it at the Trading Post ($1.25).\n\nA Raised Bed is warmer and drains. Place a Raised Bed Site from the Build tab (under Other), deliver 2 Lumber with R, hammer the frame up, then fill it with the Shovel. Or hold the Hammer at a dug bed and press R with 2 Lumber in your pack. Its crops are about a week ahead in spring, and heavy rain never waterlogs it.\n\nA Row Cover ($6 at the Trading Post) keeps 3 C of frost off a crop. R lays it over a bed and R takes it off; it is used again and again. Above 27 C, a crop under it grows a little slower.\n\nAt 6 pm, if tonight's low could hurt a crop, a message says how many beds are at risk, and whether a Row Cover will be enough."),
        new Entry(SeedSaving, "Saving Your Own Seed", "Seed you save costs nothing. With the Hoe in hand, press R on a growing square before its first pick to mark it saved for seed (R again unmarks it). A saved square is never picked: it stays in the ground until the seed is ripe, then E collects seed for 4 squares, with some food for most crops.\n\nBeans, tomatoes, lettuce, both corns and squash ripen their seed the same summer. Corn needs at least 2 saved squares of the same corn standing together, or it sets no good seed. Potatoes are their own seed: keep some from the harvest. Carrots and kale need a winter in the ground first: after about 6 weeks of cold they grow again, and the seed is ripe the next summer. E with 4 Tall Grass mulches a saved carrot or kale square against hard frost.\n\nSaved Tomato Seed sown straight into a bed starts about a month behind a bought Tomato Plant, unless you start it on a seedling bench in a Glass Greenhouse. Seed keeps 2 to 4 years; old seed comes up poorly, and the Inventory shows its age once it is a year old."),
        new Entry(Fences, "Fences and Garden Raiders", "At dawn and dusk, rabbits and deer come to nibble open garden beds, and over a season a bed can lose about a quarter of its crop. If you are nearby you will see the animal walk in and eat: come close or shoot near it and it bolts, and the crop is spared.\n\nA closed ring of fence keeps them out. Build fences from the Build tab, under Other, with the Hammer:\n- Wattle Fence: 4 Sticks and 6 Branches a section, 1 m high. It keeps rabbits out; deer jump it.\n- Deer Fence: 1 Log and 1 Wire Mesh ($15 at the Trading Post) a section, 7 ft high. It keeps deer and rabbits out.\n- Gate: 2 Lumber and 1 Cordage. It swings open as you walk into it and shuts behind you.\n\nA new section snaps to the end of the fence near where you aim, and one that would close a gap is cut to fit. Only a closed ring protects, and a planted bed says whether it is fenced, and against what. R with the Hammer takes a section down."),
        new Entry(ColdFrames, "Cold Frames", "A Cold Frame is a low box with a glass lid that keeps a few garden squares warm. Build one from the Build tab (under Other) with the Hammer: 2 Window Sashes ($8 each at the Trading Post) and 2 Lumber for each square, in Small (1 square), Medium (2) or Large (3). Its beds come with it, already dug.\n\nShut, the lid keeps the inside about 5 C warmer at night, and the sun can heat it far more by day. Propped open, it stays close to the outside air. E on the front board props the lid or shuts it, and the frame shows the inside temperature. Shut it on frosty nights and open it on sunny days, or tender greens cook. A Vent Opener does this for you (see \"Vent Openers\").\n\nLettuce, kale, carrots and beans fit under the lid. No rain gets in with the lid shut, so water the beds; deer and rabbits cannot reach them. For extra warmth, E with 2 Fertilizer digs a hotbed into a frame's bed: it warms the soil about 8 C for 4 weeks. R with the Hammer takes the frame down once its beds are empty."),
        new Entry(HoopHouses, "Hoop Houses", "A Hoop House is a walk-in tunnel of plastic over steel hoops, with its beds inside. Place a Hoop House Site from the Build tab (under Other) on dry, fairly level ground, then deliver Lumber, Greenhouse Hoops, Greenhouse Plastic and Cordage with R. A Small house (8 squares) takes 8 Lumber, 6 Hoops, 1 Plastic and 2 Cordage; the Medium (16 squares) and Large (36) take more. Hoops are $12 at the Trading Post or forged at a Smithy (1 Iron Bar and 1 Charcoal), and Plastic is $20 a sheet. Then hold click with the Hammer.\n\nWith the sides down the house keeps about 5 C of warmth at night and gains a lot in the sun; E at the door rolls the sides up on warm days. No rain falls inside, so water the beds.\n\nSnow piles on the plastic while it snows. With 2 cm or more on it, E at the door sweeps it off, an hour's work. If it reaches 30 cm the plastic tears, and plastic wears out after 4 years anyway. A torn house gives no cover until E fits new sheets from your pack."),
        new Entry(GlassHouses, "Glass Greenhouses and Seedling Benches", "A Glass Greenhouse is the warmest cover, and the glass lasts for good. Place a Glass Greenhouse Site from the Build tab (under Other), deliver Lumber, Stone, Glass Panes ($3 each at the Trading Post) and Boxes of Nails with R, then hold click with the Hammer. A Small one (4 squares and 1 bench) takes 16 Lumber, 10 Stone, 24 Panes and 1 Box of Nails; the Medium (9 squares) and Large (30) take more. No Iron Bars are needed.\n\nWith the vents shut it keeps about 7 C of warmth at night and heats up fast in the sun; E at the door opens or shuts the vents. No rain falls inside, so water the beds.\n\nThe seedling benches along the back start transplants. With seed in your pack, E sows a tray (R picks which seed). When it is ready, E takes up the transplants: 1 Tomato Seed gives 12 Tomato Plants in 30 days, and 1 Lettuce, Kale or Squash Seed gives 3 Starts. Plant them with the Hoe like seed; they start well grown, and wilt if left unplanted for a week."),
        new Entry(GreenhouseHeat, "Heating a Greenhouse", "Each greenhouse has a heater spot and a barrel spot inside, and the build ghost snaps to them. Build these with the Hammer from the Build tab:\n- Wood Stove: 1 Greenhouse Stove ($40 at the Trading Post) and 2 Stone. R loads Firewood (up to 8) and E lights it. It burns one Firewood an hour, only while the house would be below 8 C.\n- Propane Heater: 1 Propane Heater ($35). R loads Propane Tanks ($12, up to 2) and E turns it on. It keeps the house at 5 C or above and uses propane only for the warmth it adds.\n- Water Barrels: 4 Logs. They soak up the sun by day and give the warmth back at night, with no fuel.\n\nA banner says when a stove or heater runs out. The Small Hoop House has no room for a heater, and the Small Glass Greenhouse none for barrels. R with the Hammer takes them out, with any fuel inside, and a greenhouse with heat in it cannot be taken down until they are out."),
        new Entry(Watering, "Watering Without the Can", "Fittings water many beds at once. Each draws from the nearest Water Barrel, Rain Barrel or pump within 15 m that has water. Build them with the Hammer:\n- Hose Bib: 1 Garden Hose ($8 at the Trading Post). It is fitted inside a greenhouse beside the door and waters that greenhouse's beds.\n- Hose Reel: 1 Garden Hose and 1 Lumber, outdoors. It waters the open garden beds within 12 m.\n- Hand Pump: 1 Hand Pump ($30) and 2 Lumber, within 5 m of the creek or a pond, or beside a Well. E pumps 20 L into its 200 L tank.\n- Fuel Pump: 1 Fuel Pump ($90) and 2 Lumber, beside the creek or a pond. R loads Gasoline ($3 a can, up to 4); each can pumps about 400 L.\n\nE at a bib or reel soaks all its beds at once. With a Drip Kit ($15) in your pack, E fits it, and from then on it waters by itself every morning at 6. When it can't, a banner that morning and the fitting's prompt say why."),
        new Entry(Venting, "Vent Openers", "A Vent Opener ($35 at the Trading Post) opens and shuts a cover for you, with no power. Its wax swells as it warms and pushes the lid, the sides or the vents open. Build it with the Hammer on the inside of a Cold Frame's back wall, or inside a Hoop House or Glass Greenhouse beside the door; the build ghost snaps to the spot.\n\nEvery hour it opens the cover when the inside would reach 24 C (75 F) shut, and shuts it when it would stay at 18 C (64 F) or below. In between it leaves it as it is. You can still open or shut the cover by hand with E, but the opener has its say again the next hour.\n\nE at the opener says what it is doing. R with the Hammer takes it off, and a frame or greenhouse with one fitted cannot be taken down until it is off."),
        new Entry(Deliveries, "Deliveries from the Trading Post", "The Trading Post sells only what you can carry, unless it delivers. Build a Delivery Pad first: it is free, from the Build tab (under Other), and you can have one at a time.\n\nAt the Trading Post (T), press the button at the top of the store's list to switch from Carry to Deliver. Each store row then adds to the order instead of your pack, with no weight limit. The order on the right shows the goods, the delivery fee and the weight. Place Order pays for it all at once: $50 a delivery, or free when the goods come to $1,000 or more.\n\nThe order arrives on the pad at 8 a.m.: the next day for up to 500 kg, in 2 days for up to 2,000 kg, and in 3 days for more. A banner says when it is there. Take what you want with E; the pad keeps the rest, and R puts things back. Take the pad up with the Hammer once it is empty, and build it again wherever you want deliveries."),
        new Entry(Barn, "The Pole Barn", "A Pole Barn is a big post-frame building for storing everything the homestead needs. It comes in three sizes: Small (24 x 32 ft, holds 5,000 kg), Medium (30 x 40 ft, 10,000 kg) and Large (40 x 60 ft, 20,000 kg). Mark out a Pole Barn Site from the Build tab (under Other); it is free and needs fairly flat, open ground.\n\nThen, at the Trading Post (T), switch to Deliver and order the kit ($7,500, $12,000 or $22,000) and it is delivered onto the site: posts, trusses and steel sheets. Build it yourself in three stages with the Hammer: set the posts, raise the trusses, then put on the roof and walls. Or hire the crew by phone (P, Contractors; $13,000, $20,000 or $36,000): half is paid now and half when they finish. They start 3 days later and take about a week.\n\nWalk in through the big door and press E at the shelves along the back to store things or take them. It holds anything but water.\n\nAnything you build or craft within 50 m of a barn can use what is on its shelves: the Build and Craft tabs count it, and R at a building site loads what you carry, then the rest from the barn. Trading Post deliveries go into the barn nearest the Delivery Pad when it has room, so you can order without a pad; what does not fit goes on the pad."),
        new Entry(Phone, "Your Phone", "Everyone starts with a smartphone. Press P to raise it in your hands; P or Esc puts it away. While it is up you stand still and the mouse is free, so click the apps.\n\nWith no service it still shows the time and the date. Open Bills & Plan to start the plan: unlimited talk, text and data for $25 a month, paid when you start it and then on the 15th of every month. If a bill comes when you are short of cash, the service is suspended until you pay it from Bills & Plan; nothing else is lost. You can cancel at any time and the service runs to the next bill day.\n\nWith service: Weather shows the conditions now and tonight's low, Market shows what the Trading Post pays and charges today, and Contractors hires crews, such as the Pole Barn crew. The phone bill shows in the Ledger as Bills."),
        new Entry(DrilledWell, "The Drilled Well", "A drilled well goes down to the deep water a shovel can't reach. Mark out a Drilled Well Site from the Build tab (under Other); it is free, and it keeps a well's distances from the outhouse and the water, but it has no depth limit.\n\nThen hire the driller by phone (P, Contractors). The quote is by the depth where you staked it: about $3,800 on low ground near water up to about $8,500 on high ground. Half is paid when you book; the rig comes 3 days later and drills for 2, and the rest is paid when it is done.\n\nThe finished well has a cast-iron hand pump: press E to fill your Bucket or Canteen, or to drink. Its water is excellent and safe, and flood water and the outhouse can't foul it. It holds up to 1,000 L and refills about 40 L an hour, even in a drought, so only heavy use runs it low. A garden Hand Pump beside it can draw from it too."),
        new Entry(Power, "Power: Solar, Batteries and the Generator", "Power comes in pieces you buy at the Trading Post and add up. Build a Power Shed (Build tab, Other; 12 Lumber and an Inverter, with the Hammer) and press R there to install Battery Modules (5.12 kWh each: 51.2 V, 100 Ah, up to 8). Build Solar Panel Racks on open ground (6 Lumber each) and press R to mount Solar Panels (400 W each, four to a rack). Trees within about 12 m shade a rack and cut what it makes.\n\nEvery hour the panels make power by the sun's height and the sky: most at midday in summer, little on a grey winter day, nothing at night. The batteries store it, and they are never run below 10%. A Generator (set it down from the Build tab) runs on Gasoline: load cans with R. It starts by itself when the batteries fall below 20% and stops at 80%, burning about half a gallon an hour.\n\nTo wire a building, fit its electrical panel, then press E on the panel: a trench is staked to it from the Power Shed or from a building that already has power (Q picks another source). Dig it, lay the conduit, pull the wire, fill it in and turn on both breakers. Power alone doesn't light a building: mount Ceiling Lights or LED Shop Lights inside, an Outdoor Light on an outside wall and a switch by the door (Build tab, Power, with the Hammer). Then wire them (Build tab, Power: Wire lights and switches): click a light, then its switch, and the switch, then the building's panel. The 14/2 Cable lays itself up to the ceiling, across and down. For a light you can switch from two doors, mount a 3-Way Switch at each and wire the two together with 14/3 Cable. E on a switch turns its lights on and off; an outdoor light also needs the dark. Each light draws power only while it is lit.\n\nThe Inverter is a hybrid inverter/charger, like the real all-in-one units: its built-in charge controller takes up to 8,000 W from the panels, it turns the 51.2 V battery bank into 120/240 V split phase (6,000 W at 94%, and it draws about 50 W just being on), and it charges the batteries from the Generator. Each buried run is 6 AWG copper on a 60 A breaker; a long run under a heavy load loses voltage, and over 3% the panel says so. Each switch wired to a panel is a 15 A lighting circuit: keep it over 1,800 W and its breaker trips, and E on that building's panel resets it. E at the Power Shed (or the Power app on your phone) shows the charge, the bank's volts and amps, what the sun is making, the inverter, what is being used, each feeder's amps and voltage drop and the generator's fuel."),
        new Entry(Powered, "Powered Upgrades: Thermostat, Heater and Running Water", "Powered upgrades are the first things to run on your power. Each comes from the Trading Post and goes in with the Hammer.\n\nA Thermostat Controller goes on the back wall inside a greenhouse. Wire that greenhouse from the Power Shed and it runs the house for you: it opens the vents (or a Hoop House's sides) when it gets warm and shuts them as it cools, and every stove or heater in the house holds its heat setting. Press E at it to set the heat-below and vent-above temperatures, or to switch it off. R with a Circulation Fan fits a fan that runs when it is hot and cools a little more. An Electric Heater goes in the heater spot: no fuel, 1,500 W while it heats.\n\nA Well Pump turns a Drilled Well into running water. Press R at the well to fit it, then wire the well from the Power Shed. Then press R at the well: a pipe trench is staked to the nearest Hose Bib, Hose Reel, Outdoor Sink or Kitchen Slop Sink that has no water yet (Q picks another). It is 1.0 m deep, below the frost line. Dig it, press E on a stake to lay the PEX Pipe (sold by the foot) and a PEX Fittings Kit, and fill it in: the water runs. R at an Outdoor Sink with water runs a line on from it to another fitting. They then draw from the well with no pumping, and the pump uses about 1,000 W while the water runs. An Outdoor Sink (from a Sink & Faucet) stands on open ground; E at it, or at a plumbed Slop Sink, fills your Bucket or Canteen with excellent water.\n\nWhen the power is out, the gear is yours again: the pitcher pump on the well still works by hand, and the vents and heaters go back to how you set them."),
        new Entry(Cordless, "Cordless Tools and Battery Packs", "Cordless tools are faster versions of the hand tools, all on one 18 V Battery Pack: any pack fits any tool. Each tool and the packs are sold separately at the Trading Post.\n\nThe Chainsaw fells a tree in about a quarter of the Axe's blows and bucks a wood pile in half. The Impact Driver builds anything the Hammer builds, in half the blows. The Circular Saw, held on a wood pile with two Logs in it, cuts them into three Lumber in six cuts (the Saw Pit takes twenty strokes). The Work Light is a bright light with no fuel: click to switch it on. A cordless tool takes half the effort of swinging a hand tool.\n\nA Battery Pack holds 90 Wh: about twenty Chainsaw blows, ninety with the Impact Driver, thirty Circular Saw cuts or six hours of light. When it runs flat it comes back to your pack empty, and the next charged pack you carry goes in by itself. Build a Battery Charger (Build tab, Other) beside a Cabin, Workshop, barn or another building you can wire. Press R to put empty packs on it. With that building wired to the Power Shed it charges one an hour, and E takes the charged ones.\n\nA Battery Charger can also be fitted to a Wall Tool Rack (R): it charges the packs on the rack the same way."),
        new Entry(Electrician, "Hiring an Electrician", "An electrician will put the whole power system in for you. First mark a Power Shed Site (Build tab, Other; free) where the shed should stand, with about 12 m clear in front of it for the panel racks. Then open the Contractors app on your phone (P).\n\nA Small system is 4 panels and 2 batteries; a Medium one 8 panels, 4 batteries and a generator; a Large one 12 panels, 8 batteries and a generator. Each comes with the inverter and every part, at Trading Post prices plus the labour. Or, for labour only, leave the power parts you have bought at the site (press R there; an Inverter at least) and the crew installs those for a smaller fee.\n\nHalf is paid when you book. The crew comes three days later and works for two. When it is done, the balance is taken with the Buried Cable for the runs, by the foot, and every building that can be wired within 150 m of the shed is wired. Only one Power Shed works at a time, so the electrician will not book a site once a shed stands."),
        new Entry(Hearth, "Keeping the Cabin Warm", "The Small Cabin's hearth can be upgraded, and so can a Campfire. Each piece comes from the Trading Post, and the iron ones (the Fire Back, Cooking Crane and Fire Grate) can also be forged at a Smithy. Put the fire out, carry the piece and press R at the fire to fit it. R with the Hammer takes the last one out again, whole.\n\nA Wood Stove replaces the cabin's open hearth. It burns half the wood for the same warmth, so a full load lasts the night, and a Pot or Kettle sits on its top with no tripod. You still feed it and light it. On the open hearth, a Fire Back throws more warmth into the room, a Damper & Fire Screen slows the burn at night so the fire lasts till morning, and a Cooking Crane hangs a pot over the fire. The crane fits a Campfire too, and a Campfire also takes the Stone Fire Ring & Grate (the grate and 6 Stone), which burns a little longer.\n\nFor warmth with no fire to tend, build a Cabin Propane Heater or a Cabin Electric Heater in the cabin's heater spot on the left wall. E switches it on and R sets the warmth (16, 19 or 22 C). It holds the cabin there, awake or asleep, as far as it can lift it above the weather. The propane one burns 20 lb tanks (R loads them); the electric one needs the cabin wired to the Power Shed.\n\nThe Small Cabin you build piece by piece (footing, floor, walls, gables, roof, front steps and door, each brought its own materials with R and hammered in) has no hearth of its own. A cabin heater in its spot on the left wall is what warms it.\n\nOnce a modular cabin is finished, the Build tab also offers add-ons for it: a stone Fireplace & Chimney, Shutters for the windows, Flower Boxes under them and a covered Porch along the front. Each is laid out on the cabin and built like its pieces. Close every pair of shutters (E) on a cold night and the cabin keeps a little more warmth. A flower box blooms in spring and summer, fades in the fall and is bare soil in winter. The porch keeps the rain off, takes furniture, and its steps take over from the front steps. With the Hammer, E on an add-on, twice, takes it down and gives back half of what it took."),
        new Entry(Chickens, "Keeping Chickens", "Chickens live in a Chicken Coop: a henhouse with nest boxes and roosts, and a fenced run in front. Build it from the Build tab (Farming and Livestock), from materials (10 Lumber, 4 Logs, 2 Wire Mesh and a Box of Nails) or from 2 Chicken Coop Kit boxes bought at the Trading Post, which go up much faster. It holds 12 birds.\n\nOrder birds on the phone (Contractors) or from the coop screen (E at the coop): a starter flock of 6 hens and a rooster for $200, or a hen or rooster on its own. They are delivered to the coop the next morning. By day they wander the run; at night they roost inside.\n\nEvery bird eats and drinks every hour, even while you are away or asleep. Press R at the coop to fill the feeder and waterer: the Chicken Feed (Trading Post) comes from your pack or a Pole Barn within 50 m, and the water from what you carry or a Water Barrel or well within 50 m. A bag lasts a starter flock about four weeks; the waterer about ten days.\n\nHens lay most in spring and summer and least in winter. Collect the eggs from the coop screen, then cook them at a fire or sell them. With no feed or water the hens stop laying within a day; after three days they sicken, and a sick bird left unfed will die. Fed again, they mend. Sell a bird you no longer want from the coop screen."),
        new Entry(Chicks, "Broody Hens and Chicks", "In spring and summer a hen may go broody: she gathers up to 10 eggs from the nest and sits on them, laying nothing herself. It only happens with a grown rooster in the coop, at least 6 eggs left in the nest, room in the coop for chicks, and no other hen already sitting. A sitting hen stays in the henhouse; the coop screen shows how many days she has sat.\n\nAfter 21 days most of her eggs hatch, about half pullets and half cockerels. Chicks count toward the coop's 12 birds, so a full coop has no broody hens, and the coop keeps room for the chicks to come. If you'd rather have the eggs, choose her on the coop screen and take her eggs back; that breaks her and the eggs go to the nest.\n\nChicks need no feed of their own for their first six weeks: their mother keeps them. They grow fast: in about two months they are laying pullets and grown cockerels. Collect eggs often if you don't want chicks, and keep a rooster if you do."),
        new Entry(Predators, "Guarding the Flock", "Foxes hunt at night. With the coop's pop door left open, a fox will now and then get in and take a bird. Shut the door at dusk: press R at the coop with nothing to pour, or use the door button on the coop screen, and open it again in the morning so the birds can get out to the run. An Automatic Coop Door from the Trading Post, fitted with R, shuts at 8 p.m. and opens at 6 a.m. for you.\n\nIf you are near the coop and awake when a fox comes, you may see it slink up to the run. Walk toward it and it runs off; shoot it and it dresses to a little meat and two Small Furs. If you miss it, a banner and a Journal note tell you what was lost.\n\nHawks hunt by day and take chicks and young birds from an open run, and sometimes a hen. A grown rooster calls the alarm and halves the danger. Run Netting from the Trading Post, fitted with R, roofs the run and keeps hawks out for good."),
        new Entry(Processing, "Processing a Bird", "When the time comes to take a bird for the table, do it with care and use all of it. Build a Processing Station (Build tab, Farming and Livestock): a killing cone, a scald pot over its own small fire, and a plucking table. Fill the pot with at least 8 L of water and lay Firewood under it (R).\n\nChoose the bird on the coop screen and press Process: it goes to the cone. Equip the Knife and hold click to dispatch it quickly. Press E to scald it in the hot water, then pluck it with bare hands (hold click). A Drum Plucker from the Trading Post, fitted with R, makes plucking quick.\n\nCarry the Plucked Chicken to a Countertop or the Slop Sink and dress it with the Knife (hold click). You get a Whole Chicken to roast or sell, Giblets to cook, Soup Bones, and Blood and Offal.\n\nNothing is wasted. Simmer Soup Bones with water in the Cooking Pot for Chicken Broth; grind three of the Cooked Bones left over into Fertilizer. Blood and Offal go in the Compost Bin, where each counts as three Rot. Sew twenty Feathers into a Feather Pillow for more restful sleep, or keep them for fletching."),
        new Entry(Goats, "Keeping Goats", "Goats live in a Goat Shed: a three-sided shed with a hay rack and a water trough. Build it from the Build tab (Farming and Livestock): mark out the site, deliver 12 Lumber, 6 Logs and a Box of Nails, and finish it with the Hammer. It holds 8 goats.\n\nGive them a pen: build a closed ring of fence around the shed (any fence, with a gate to get in). The shed screen shows the pen's size and the grass in it. From spring to fall the grass grows and the goats graze it; a pen of about 200 square metres, a wattle ring six sections a side, keeps one goat in grass. In winter no grass grows, and a small pen is soon grazed bare.\n\nThen they eat Hay. Buy bales at the Trading Post and press R at the shed to fill the rack (it holds four). Each goat eats about 2 kg a day and drinks about 4 L; the same R fills the trough. The Hay can come from your pack or a Pole Barn within 50 m, and the water from what you carry or a Water Barrel or well within 50 m. With no pen at all they stay by the shed and live on Hay.\n\nOrder goats on the phone (Contractors) or from the shed screen (E): a starter herd of two does and a buck for $700, or a doe or buck on its own. They arrive the next morning. Like the chickens, goats left without food or water go hungry, then sicken after three days, and a sick goat left unfed dies. Sell one you no longer want from the shed screen."),
        new Entry(Milking, "Breeding and Milking Goats", "Goats breed in the fall. From September to January, a grown doe that shares her shed with a grown buck comes into season, and most are bred within a few weeks. The shed screen shows when her kids are due: about five months later, in the spring. She has one to three, twins most often. Kids count toward the shed's 8 goats; any with no room are sold to a neighbour.\n\nKidding brings her into milk for about ten months: about 2 L a day at first, 3 L at her peak, then less as the months go by. Her kids drink part of it for their first two months, until they are weaned. A hungry or sick doe makes no milk.\n\nBuild a Milk Stand (Build tab, Farming and Livestock: 3 Lumber and a Box of Nails, with the Hammer). On the shed screen, choose a doe in milk and press Take her to the Milk Stand. Equip the Bucket and hold click on her to milk: every litre is a Goat Milk in your pack. She goes back to the herd when she is milked out, or press E at the stand.\n\nMilk her morning and evening. Her udder holds about three quarters of a day's milk, so milked only once a day she gives about three quarters as much. Left unmilked for about five days, she dries off until she kids again. Goat Milk keeps two days: drink it, sell it, or keep it for the cheese and butter to come."),
        new Entry(Dairy, "Cheese and Butter", "Goat Milk becomes cheese and butter at a Countertop in the Covered Outdoor Kitchen, and both keep far longer than the milk and sell for more.\n\nSoft goat cheese: carry 4 Goat Milk, 1 Salt and 1 Rennet (Trading Post) and press E at a Countertop. The milk is warmed, salted and set with the rennet, and in 12 hours E takes a soft Goat Cheese off the counter. It keeps two weeks, longer in the Root Cellar, and the Trading Post pays about $8 for it.\n\nCream and butter: carry 4 Goat Milk without Rennet and press E. The milk settles for a day while the cream rises; then E skims 1 Goat Cream and gives the 3 Goat Milk back. Fit a Butter Churn (Trading Post) to the counter with R. With 2 Goat Cream in your pack, hold click on the counter with bare hands to churn: you get 1 Goat Butter and 1 Buttermilk to drink. Butter keeps a month.\n\nOne batch sits on a counter at a time. With the Hammer, R first takes the churn and any batch back, then takes the counter down."),
        new Entry(Herd, "Guarding the Herd", "Goats are climbers and jumpers. A pen of wattle won't hold them: now and then a goat hops out in the morning and wanders off to eat whatever it finds, garden crops first. A pen of deer fence and gates keeps them in. The shed screen says which you have.\n\nA loose goat stays near where it got out. Walk up to it and press E to lead it home; if you don't, it comes home on its own at dusk, after a day in your garden.\n\nCoyotes hunt at night and go for kids first. Shut the shed door at dusk (R at the shed with nothing to pour, or the door button on the shed screen) and open it in the morning so the goats can graze. A deer-fence pen keeps coyotes out too.\n\nGoats' hooves keep growing and need trimming about every two months. The shed screen says when they're due; left three months, the goat goes lame, hobbles and gives a third less milk. Buy Hoof Trimmers at the Trading Post, send the goat to the Milk Stand from the shed screen, and hold click on her with bare hands to trim. The Vet will also do it, once the Vet is on your phone."),
        new Entry(Butchering, "Butchering a Goat", "A goat for the table is taken the way a deer is, but at home, with care, and nothing wasted. Buy a Gambrel at the Trading Post and fit it to your Processing Station with R: a tall post with a steel spreader bar to hang her from.\n\nOn the shed screen, choose the goat and press Butcher. She is led to the station and tied there. If you change your mind, press E at the station and she goes back to the herd.\n\nWith the Knife in hand, hold click on her to dispatch her quickly. She is hung on the gambrel. Keep holding click to skin and dress her. A grown goat gives 5 or 6 Goat Meat, a young goat 3 and a kid 2. Every goat gives a Goat Hide, Soup Bones, and Blood and Offal for the compost, and a grown or young goat gives Sinew too. A kid's stomach gives 2 Rennet for cheese.\n\nGoat Meat cooks at a fire, and salts, dries and smokes like venison. A Goat Hide spoils in about 6 days: salt it (1 Salt), or lace it into the Hide Frame and scrape it. It dries into Goat Rawhide, and the Tanning Vat tans that into Goat Leather with the same bark and water as a deer's.\n\nEvery kid born now stays with the herd, even past the shed's 8. A crowded shed eats more hay. Sell or butcher goats to bring the herd down."),
        new Entry(VetCare, "Animal Health and the Vet", "Open the Vet app on your phone to see every goat's and bird's health, and when each one's care is next due.\n\nGoats need a CDT vaccination once a year (a kid needs its first), deworming every 3 months and their hooves trimmed every 2 months, and the Vet gives them a yearly checkup. Skip it and a goat is far likelier to fall sick, and a wormy doe gives less milk. Chickens need a flock checkup once a year.\n\nA sick or hurt animal gets weaker every hour until it is treated, and dies in a few days if it isn't. A coyote, fox or hawk sometimes hurts an animal instead of taking it, and a loose goat can come home hurt.\n\nThe Vet: book a routine visit for a goat shed (tomorrow at 9 a.m., $40 and $10 a goat) and it does everything due within the month; a flock checkup is $40 and $2 a bird. When an animal is sick or hurt, Call the Vet: it comes within the hour and treats every one, $120 and $25 each.\n\nOr do it yourself. The Trading Post sells Wound Kits, Livestock Medicine, CDT Vaccine and Dewormer. Send the goat to the Milk Stand from the shed screen and hold click on her with bare hands: an injury or sickness is treated first, then whatever is due. Treat a sick or hurt bird from the coop screen. Only the Vet does a checkup."),
        new Entry(Beech, "Beech Trees and Beechnuts", "Beech grow all through the woods. You can tell them by their smooth, pale grey bark, which no other tree here has. Fell one with the Axe like any hardwood: it gives the same Logs, Branches and Sticks.\n\nBeech leaves turn copper and gold in the Fall. The young ones keep their dead leaves, pale tan and rustling, all Winter, and drop them only as the new leaves come out in Spring.\n\nIn the Fall, look under the big beech for Beech Mast: small three-sided nuts and their spiny husks on the ground. Eat a few raw, roast them at a fire to make them more filling, or sell them at the Trading Post. A picked patch bears again next Fall."),
        new Entry(Mushrooms, "More Wild Mushrooms", "Four more mushrooms grow in these woods. Honey Mushrooms come up in clumps around old stumps and roots in the Fall. Beech Mushrooms grow in clusters on beech logs and trunks, from Fall into early Winter. Russulas, with their brittle red or yellow caps, stand on the woods floor through Summer and early Fall, and the pale Milk Caps from late Summer through the Fall.\n\nYou'll find patches of them, which go on your map, and single ones scattered through the woods that you just come across. Press E to pick them.\n\nNone of these is safe raw: eat one uncooked and you may fall sick. Cook them at a fire and they become Cooked Mushrooms, safe and more filling, or dry them on the Drying Rack. The Trading Post buys them, raw or cooked."),
        new Entry(Rabbits, "Keeping Rabbits", "Rabbits live in a Rabbitry: a small shed with a wall of eight wire cages, a hay rack, a pellet feeder, a box for greens and water crocks. Build it from the Build tab (Farming and Livestock): mark out the site, deliver 8 Lumber, 2 Logs, 2 Wire Mesh and a Box of Nails, and finish it with the Hammer. Order a starter trio (2 does and a buck, $90) on your phone or from the rabbitry screen (E); they come the next morning.\n\nPress R at the rabbitry to fill everything at once: Hay and Rabbit Pellets (Trading Post) from your pack or a Pole Barn within 50 m, greens (Tall Grass, Lettuce, Kale or Carrots) from your pack, and water from what you carry or a Water Barrel or well within 50 m. Fence a ring at its door for a run: by day, with the door open, the rabbits go out and graze it. A rabbit eats little, but a rabbitry full of them adds up, and hungry or thirsty rabbits soon sicken.\n\nRabbits breed whenever you choose. On the rabbitry screen choose a grown doe and press Breed her: she is put in with the buck, and most of the time she takes (only half the time in deep winter). A month later she kindles 4 to 8 kits (fewer in winter), which nurse in her cage for 6 weeks and are grown at 5 months. Sell the extras as breeding stock, or butcher them.\n\nShut the door at dusk (R): foxes and raccoons come at night. In hot weather, rabbits out in the run or without water can suffer heatstroke, so keep them shut in the shade with water on hot afternoons. The droppings gather under the cages: equip the Shovel and press R to muck them out as Rabbit Manure, which goes straight onto a garden bed like Fertilizer. A full tray makes them sicken. Treat a sick or hurt rabbit from its screen with a Wound Kit or Livestock Medicine, or call the Vet."),
        new Entry(RabbitButcher, "Butchering a Rabbit", "Choose a weaned rabbit on the rabbitry screen and press Butcher: it goes to your Processing Station. Equip the Knife and hold click on it to dispatch it, quickly and with thanks. It is hung by a hind leg; keep holding click to skin and dress it.\n\nOne rabbit gives a Whole Rabbit, its pelt as Small Furs, Soup Bones, and Blood and Offal, and a grown one Giblets too. Roast the Whole Rabbit at a fire, or sell it. Simmer the bones for broth and put the offal in the Compost Bin.\n\nThe pelt is Small Furs, like a trapped rabbit's: salt it to keep it, then scrape and dry it on the Hide Frame, soften and smoke it into Tanned Furs, and sew those into a Fur Hat or Fur Mittens. A doe nursing young kits can't be taken until they are 4 weeks old."),
        new Entry(FreeRange, "Free-Ranging Your Animals", "Free range lets your chickens out of their run to roam the yard by day. Turn it on or off on the coop screen (E): it stays as you set it, so some days they roam and some days they stay in. They go out when the door opens in the morning, wander about 30 m from the coop, and head home on their own at 7 p.m.\n\nOut in the yard they find bugs and greens, so they eat about a third less feed from spring to fall, and a little less in winter. The cost is trouble: hawks come oftener and Run Netting can't cover them, hens scratch up any garden bed without a fence around it, and now and then a hen lays in a hidden nest instead of the nest box. Look for it in the grass and press E to pick up the eggs before they spoil, in about two weeks. In spring and summer a hen may go broody on a hidden nest and sit out at night.\n\nGoats can free-range too: turn it on at the goat shed. They leave through a Gate in their pen (or hop a wattle pen), browse about 40 m from the shed, and walk home at 7 p.m. From spring to fall browsing feeds them most of the day, so they eat far less Hay. The cost: they nibble garden beds without deer fence and browse young trees, setting them back. A deer-fence pen needs a Gate for them to get out.\n\nDon't shut the door on animals that are still out: they wait outside it, and a fox or coyote can find them in the dark. Open the door and they go in."),
        new Entry(DirtTopsoil, "Dirt and Topsoil", "Digging out a Root Cellar heaps its earth beside the hole as a Dirt Heap, with the stones the Shovel turns up. Press E at the heap to take them: the Stone first, then as much Dirt as you can carry (10 kg a load). R puts Dirt back on a heap, and a Hand Cart carries it.\n\nYou can dig Dirt anywhere, too: with the Shovel, hold click on open ground. Every few blows give a load of Dirt, and now and then a stone, and the ground goes down where you dig, up to 2 m. R with Dirt in your pack heaps it back on and raises the ground, up to 2 m above where it was. Not right by a tree, the water or anything built. Bare dug earth grasses back over about a month outside Winter.\n\nTrenches carry buried cable and water and sewer pipe. In the Build tab, choose Trench (cable, 0.6 m) under Power or Trench (pipe, 1.0 m) under Water and Sanitation: click the start, each bend (up to 8) and the end, up to 150 m, and press E. Stakes and a string mark the line. With the Shovel, hold click on the line to dig it a metre at a time; its earth goes onto a spoil bank beside it (3 loads a metre for cable, 5 for pipe), and E there takes Dirt and Stone as at any heap. Its ends slope, so you can walk in and out. R with the Shovel on a dug metre fills it back in, from the spoil bank first and then your pack; it leaves a low ridge that settles in about 20 days, and then the trench is gone. The Hammer takes up a trench not yet dug.\n\nDirt fills a Raised Bed (4 loads), tops up a worn garden bed (E with 2 loads gives back one crop's worth; Fertilizer does more), and is heaped back over a Root Cellar's roof (30 loads). The Trading Post sells it for about a dollar a load but buys none back."),
        new Entry(DugPond, "Digging a Pond", "Any hole you dig can become a pond. With the Shovel, dig a hole at least 3 m across and half a metre deeper than the lowest point of its rim. Rain fills it, and the ground round it drains in, so it fills faster than the rain alone; a hole on a slope holds water only up to its low side. Dig it deeper or wider and it holds more; heap Dirt in and it holds less.\n\nA dug pond has no spring to feed it: in a hot, dry summer it drops and can dry right up. Its water is still water, Questionable at best and worse when it is low: boil it before you drink it. Aim at it with the Bucket or Canteen to fill them. No fish live in a dug pond yet."),
    };

    public static bool TryGet(string id, out Entry entry)
    {
        foreach (Entry e in Entries)
        {
            if (e.id == id)
            {
                entry = e;
                return true;
            }
        }
        entry = default;
        return false;
    }

    // --- Triggers ---

    // Things that happen in the world, besides an item entering the pack.
    public enum Happening { PotHung, HopperSitePlaced, PitSitePlaced, BloomerySitePlaced, SmithySitePlaced, Punched, SmokehouseSitePlaced, RootCellarSitePlaced, SawPitSitePlaced, HideFramePlaced, TanningVatPlaced, SawmillSitePlaced, GardenBedPlaced, RaisedBedPlaced, FencePlaced, ColdFramePlaced, HoopSitePlaced, GlassSitePlaced, HeatPlaced, WateringPlaced, VentOpenerPlaced, DeliveryPadPlaced, BarnPlaced, DrilledWellPlaced, PowerShedPlaced, PoweredPlaced, CordlessPlaced, ElectricianHired, HearthUpgraded, ChickensKept, ChicksHatched, FlockGuarded, BirdProcessed, GoatsKept, GoatsMilked, DairyMade, GoatsGuarded, GoatButchered, AnimalAiling, RabbitsKept, RabbitsBred, RabbitButchered, FreeRanged, PondFilled }

    // Entries a first-held item unlocks (none for most items). Ash opens both "Ash" and "From Ash to Potash".
    public static string[] ForItem(string itemId)
    {
        switch (itemId)
        {
            case AshRules.ItemId: return new[] { Ash, Potash };
            case DirtRules.DirtId: return new[] { DirtTopsoil };
            case AshRules.KindlingItemId: return new[] { Kindling };
            case TripodRules.TripodId: return new[] { Tripod };
            case PhoneRules.PhoneId: return new[] { Phone };
            case MapleRules.SpileId:
            case MapleRules.SapBucketId: return new[] { Tapping };
            case MapleRules.SapId: return new[] { Syrup };
            case PotashRules.LyeId:
            case TripodRules.KettleId: return new[] { Potash };
            case MetalRules.CharcoalId: return new[] { Charcoal };
            case MetalRules.IronOreId: return new[] { IronOre };
            case MetalRules.IronBarId: return new[] { Smelting, Smithy };
            case KnifeRules.ToolId: return new[] { Melee };
            case SpoilageRules.RotId: return new[] { Spoilage };
            case DryingRules.DriedBerriesId:
            case DryingRules.DriedApplesId:
            case DryingRules.DriedMushroomsId:
            case DryingRules.DriedMeatId:
            case DryingRules.DriedFishId: return new[] { Drying };
            case SaltRules.SaltId:
            case SaltRules.SaltMeatId:
            case SaltRules.SaltFishId: return new[] { Salting };
            case SmokeRules.SmokedMeatId:
            case SmokeRules.SmokedFishId: return new[] { Smoking };
            case HideRules.DeerHideId:
            case HideRules.SmallFursId:
            case HideRules.SaltedDeerHideId:
            case HideRules.SaltedFursId: return new[] { Hides };
            case HideFrameRules.RawhideId:
            case HideFrameRules.DriedFursId: return new[] { HideFrame };
            case SmokeRules.SoftHideId:
            case SmokeRules.SoftFursId:
            case SmokeRules.BuckskinId:
            case SmokeRules.TannedFursId: return new[] { BrainTanning };
            case TanningVatRules.TanbarkId:
            case TanningVatRules.LeatherId: return new[] { BarkTanning };
            case GardenRules.HoeId: return new[] { Garden };
            // Gardening GB2 to GB4 and Greenhouses G1 to G6 (2026-11-27).
            case "row_cover":
            case CompostRules.FertilizerId: return new[] { BetterBeds };
            case GardenRules.TomatoSeedId: return new[] { SeedSaving };
            case "wire_mesh": return new[] { Fences };
            case ColdFrameRules.SashId: return new[] { ColdFrames };
            case HoopHouseRules.HoopId:
            case HoopHouseRules.PlasticId: return new[] { HoopHouses };
            case GlassHouseRules.PaneId:
            case "starts_lettuce":
            case "starts_kale":
            case "starts_squash": return new[] { GlassHouses };
            case GreenhouseHeatRules.StoveItemId:
            case GreenhouseHeatRules.HeaterItemId:
            case GreenhouseHeatRules.TankId: return new[] { GreenhouseHeat };
            case WateringRules.HoseId:
            case WateringRules.DripKitId:
            case WateringRules.HandPumpId:
            case WateringRules.FuelPumpId:
            case WateringRules.GasolineId: return new[] { Watering };
            case VentRules.ItemId: return new[] { Venting };
            case HearthRules.StoveId:
            case HearthRules.FireBackId:
            case HearthRules.CraneId:
            case HearthRules.ScreenId:
            case HearthRules.GrateId:
            case HearthRules.PropaneHeaterId:
            case HearthRules.ElectricHeaterId: return new[] { Hearth }; // slice H1
            case ChickenRules.FeedId:
            case ChickenRules.KitId:
            case ChickenRules.EggsId: return new[] { Chickens }; // slice L1a
            case ChickenRules.AutoDoorId:
            case ChickenRules.NettingId: return new[] { Predators }; // slice L1c
            case ProcessingRules.PluckedId:
            case ProcessingRules.WholeId:
            case ProcessingRules.GibletsId:
            case ProcessingRules.SoupBonesId:
            case ProcessingRules.CookedBonesId:
            case ProcessingRules.OffalId:
            case ProcessingRules.PluckerId: return new[] { Processing }; // slice L1d
            case GoatRules.HayId: return new[] { Goats }; // slice L2a
            case GoatRules.MilkId: return new[] { Milking }; // slice L2b
            case DairyRules.RennetId:
            case DairyRules.CheeseId:
            case DairyRules.CreamId:
            case DairyRules.ButterId:
            case DairyRules.ChurnId: return new[] { Dairy }; // slice L2c
            case GoatRules.TrimmersId: return new[] { Herd }; // slice L2d
            case GoatButcherRules.GambrelId:
            case GoatButcherRules.MeatId:
            case GoatButcherRules.CookedId:
            case HideRules.GoatHideId:
            case HideRules.SaltedGoatHideId:
            case HideFrameRules.GoatRawhideId:
            case TanningVatRules.GoatLeatherId: return new[] { Butchering }; // slice L2e
            case VetRules.VaccineId:
            case VetRules.DewormerId:
            case VetRules.WoundKitId:
            case VetRules.MedicineId: return new[] { VetCare }; // slice L2f
            case RabbitRules.PelletsId:
            case RabbitRules.ManureId: return new[] { Rabbits }; // slice L3
            case RabbitButcherRules.WholeId:
            case RabbitButcherRules.RoastId: return new[] { RabbitButcher }; // slice L3c
            case BeechRules.NutsId:
            case BeechRules.RoastedId: return new[] { Beech }; // Forest F2
            case MushroomRules.HoneyId:
            case MushroomRules.BeechId:
            case MushroomRules.RussulaId:
            case MushroomRules.MilkCapId:
            case MushroomRules.CookedId: return new[] { Mushrooms }; // Forest F3
            default:
                // The first crop harvested (anything the garden grows, but not the bought seed potatoes) opens seed saving.
                if (itemId != GardenRules.PotatoesId && Array.IndexOf(GardenRules.ProduceIds, itemId) >= 0)
                    return new[] { SeedSaving };
                return Array.Empty<string>();
        }
    }

    public static string[] ForHappening(Happening what)
    {
        switch (what)
        {
            case Happening.PotHung: return new[] { Tripod };
            case Happening.HopperSitePlaced: return new[] { Hopper, Potash };
            case Happening.PitSitePlaced: return new[] { Charcoal };
            case Happening.BloomerySitePlaced: return new[] { Smelting };
            case Happening.SmithySitePlaced: return new[] { Smithy };
            case Happening.Punched: return new[] { Melee };
            case Happening.SmokehouseSitePlaced: return new[] { Smoking };
            case Happening.RootCellarSitePlaced: return new[] { Cellar };
            case Happening.SawPitSitePlaced: return new[] { Sawing };
            case Happening.HideFramePlaced: return new[] { HideFrame };
            case Happening.TanningVatPlaced: return new[] { BarkTanning };
            case Happening.SawmillSitePlaced: return new[] { Sawmill };
            case Happening.GardenBedPlaced: return new[] { Garden };
            case Happening.RaisedBedPlaced: return new[] { BetterBeds };
            case Happening.FencePlaced: return new[] { Fences };
            case Happening.ColdFramePlaced: return new[] { ColdFrames };
            case Happening.HoopSitePlaced: return new[] { HoopHouses };
            case Happening.GlassSitePlaced: return new[] { GlassHouses };
            case Happening.HeatPlaced: return new[] { GreenhouseHeat };
            case Happening.WateringPlaced: return new[] { Watering };
            case Happening.VentOpenerPlaced: return new[] { Venting };
            case Happening.DeliveryPadPlaced: return new[] { Deliveries };
            case Happening.BarnPlaced: return new[] { Barn };
            case Happening.DrilledWellPlaced: return new[] { DrilledWell };
            case Happening.PowerShedPlaced: return new[] { Power };
            case Happening.PoweredPlaced: return new[] { Powered };
            case Happening.CordlessPlaced: return new[] { Cordless };
            case Happening.ElectricianHired: return new[] { Electrician };
            case Happening.HearthUpgraded: return new[] { Hearth };
            case Happening.ChickensKept: return new[] { Chickens };
            case Happening.ChicksHatched: return new[] { Chicks };
            case Happening.FlockGuarded: return new[] { Predators };
            case Happening.BirdProcessed: return new[] { Processing };
            case Happening.GoatsKept: return new[] { Goats }; // slice L2a
            case Happening.GoatsMilked: return new[] { Milking }; // slice L2b
            case Happening.DairyMade: return new[] { Dairy }; // slice L2c
            case Happening.GoatsGuarded: return new[] { Herd }; // slice L2d
            case Happening.GoatButchered: return new[] { Butchering }; // slice L2e
            case Happening.AnimalAiling: return new[] { VetCare }; // slice L2f
            case Happening.RabbitsKept:
            case Happening.RabbitsBred: return new[] { Rabbits }; // slice L3
            case Happening.RabbitButchered: return new[] { RabbitButcher }; // slice L3c
            case Happening.FreeRanged: return new[] { FreeRange }; // free range FR1
            case Happening.PondFilled: return new[] { DugPond }; // dug ponds (2026-12-29)
            default: return Array.Empty<string>();
        }
    }

    // The ids in triggered that are real entries and not unlocked yet, each once, in the order given.
    public static List<string> NewUnlocks(IEnumerable<string> unlocked, IEnumerable<string> triggered)
    {
        var have = new HashSet<string>(unlocked ?? Array.Empty<string>());
        var fresh = new List<string>();
        if (triggered == null)
            return fresh;
        foreach (string id in triggered)
        {
            if (id != null && TryGet(id, out _) && have.Add(id))
                fresh.Add(id);
        }
        return fresh;
    }

    // Every item that can open an entry, in the order the pack is scanned.
    static readonly string[] TriggerItems =
    {
        AshRules.ItemId, AshRules.KindlingItemId, TripodRules.TripodId, MapleRules.SpileId, MapleRules.SapBucketId,
        MapleRules.SapId, PotashRules.LyeId, TripodRules.KettleId, MetalRules.CharcoalId, MetalRules.IronOreId, MetalRules.IronBarId, KnifeRules.ToolId, SpoilageRules.RotId,
        DryingRules.DriedBerriesId, DryingRules.DriedApplesId, DryingRules.DriedMushroomsId, DryingRules.DriedMeatId, DryingRules.DriedFishId,
        SaltRules.SaltId, SaltRules.SaltMeatId, SaltRules.SaltFishId,
        SmokeRules.SmokedMeatId, SmokeRules.SmokedFishId,
        HideRules.DeerHideId, HideRules.SmallFursId, HideRules.SaltedDeerHideId, HideRules.SaltedFursId,
        HideFrameRules.RawhideId, HideFrameRules.DriedFursId,
        SmokeRules.SoftHideId, SmokeRules.SoftFursId, SmokeRules.BuckskinId, SmokeRules.TannedFursId,
        TanningVatRules.TanbarkId, TanningVatRules.LeatherId,
        "row_cover", CompostRules.FertilizerId, GardenRules.TomatoSeedId, "wire_mesh", ColdFrameRules.SashId, HoopHouseRules.HoopId, HoopHouseRules.PlasticId,
        GlassHouseRules.PaneId, "starts_lettuce", "starts_kale", "starts_squash", GreenhouseHeatRules.StoveItemId, GreenhouseHeatRules.HeaterItemId, GreenhouseHeatRules.TankId,
        WateringRules.HoseId, WateringRules.DripKitId, WateringRules.HandPumpId, WateringRules.FuelPumpId, WateringRules.GasolineId, VentRules.ItemId,
        "field_corn", "sweet_corn", GardenRules.GreenBeansId, GardenRules.DryBeansId, "tomato", "lettuce", "carrot", "squash", "kale",
    };

    // The entries a loaded game has already earned: what the pack holds, and what it has built (a hopper site, a tripod, a tap). An old save
    // from before Know-how existed gets its help this way.
    public static List<string> Backfill(Func<string, bool> holds, bool hopperPlaced, bool tripodStands, bool tapsOut, bool pitPlaced = false, bool bloomeryPlaced = false, bool smithyPlaced = false,
                                        IEnumerable<Happening> built = null)
    {
        var triggered = new List<string>();
        foreach (string itemId in TriggerItems)
        {
            if (holds != null && holds(itemId))
                triggered.AddRange(ForItem(itemId));
        }
        if (hopperPlaced)
            triggered.AddRange(ForHappening(Happening.HopperSitePlaced));
        if (tripodStands)
            triggered.AddRange(ForHappening(Happening.PotHung));
        if (tapsOut)
            triggered.Add(Tapping);
        if (pitPlaced)
            triggered.AddRange(ForHappening(Happening.PitSitePlaced));
        if (bloomeryPlaced)
            triggered.AddRange(ForHappening(Happening.BloomerySitePlaced));
        if (smithyPlaced)
            triggered.AddRange(ForHappening(Happening.SmithySitePlaced));
        // Anything else standing in the world that opens an entry (the garden and greenhouse builds, 2026-11-27).
        if (built != null)
            foreach (Happening h in built)
                triggered.AddRange(ForHappening(h));
        return NewUnlocks(null, triggered);
    }

    // --- The words ---

    // The flash when entries unlock: one by name, several as a count.
    public static string UnlockedMessage(IList<string> ids)
    {
        if (ids == null || ids.Count == 0)
            return "";
        if (ids.Count == 1 && TryGet(ids[0], out Entry only))
            return $"Journal: new know-how, {only.title}";
        return $"Journal: {ids.Count} know-how entries added";
    }

    // The flash for entries a loaded or new game already earned: one by name (a new Settler's Tripod), several as a count.
    public static string BackfillFlash(IList<string> ids) =>
        ids != null && ids.Count == 1 ? UnlockedMessage(ids) : BackfilledMessage(ids != null ? ids.Count : 0);

    public static string BackfilledMessage(int count) =>
        count == 1 ? "Journal: 1 know-how entry added" : $"Journal: {count} know-how entries added";

    // Row tips in the Inventory, for items that lead somewhere. Empty for any other item.
    public static string ItemTip(string itemId)
    {
        switch (itemId)
        {
            case AshRules.ItemId: return "Sell it, or leach it with water in a Leach Hopper to make Lye.";
            case PotashRules.LyeId: return "Boil 3 Lye + 2 Firewood into Potash in the Kettle at a fire.";
            case PotashRules.PotashId: return "Sells for far more than the Ash it came from.";
            case TripodRules.KettleId: return "Hang it on a tripod at a lit fire (press E), then Boil Lye (I).";
            case TripodRules.PotId: return "Hang it on a tripod at a fire (press E) to boil water or sap.";
            case TripodRules.ClayPotId: return "Hang it on a tripod at a fire (press E) to boil water or sap, like the iron Cooking Pot.";
            case TripodRules.TripodId: return "Set it up on a fire from Build, then hang a Pot or Kettle (press E).";
            case LadderRules.Ladder6Id:
            case LadderRules.Ladder8Id:
            case LadderRules.Ladder10Id: return "A wooden step ladder. Set it up from Build, then E to climb it; Space climbs down. With the Hammer, E picks it up.";
            case FurnitureRules.BedRoughId:
            case FurnitureRules.BedMattressId:
            case FurnitureRules.BedStoreId: return "A bed. Set it up from Build, then E to Sleep in it: better rest than the ground, and you wake beside it. With the Hammer, E picks it up.";
            case FurnitureRules.StrawMattressId: return "A straw tick. Craft it with a Rough Log Bed into a Mattress Bed.";
            case WallRackRules.ItemId: return "Set it up from Build against a wall; R hangs tools, packs and a charger.";
            case WorkshopRules.StoolId:
            case WorkshopRules.ChairId: return "Set it up from Build, then E to sit and get your breath back twice as fast; Space stands up. With the Hammer, E picks it up.";
            case WorkshopRules.TableId:
            case WorkshopRules.EndTableId: return "Set it up from Build; it holds a few things on top (E). With the Hammer, E picks it up with what it holds.";
            case MapleRules.SpileId: return "Equip it and click a Sugar Maple to tap it; needs a Sap Bucket.";
            case MapleRules.SapBucketId: return "Hangs under a Spile. Press E at the tap to collect sap; boil it in the Pot.";
            case MapleRules.SapId: return "10 L boils to 1 Syrup in the Pot on a tripod at a fire.";
            case AshRules.KindlingItemId: return "Sell it at the Trading Post.";
            case MetalRules.IronOreId: return "Smelt it with Charcoal in a Bloomery. Sells back for $1.";
            case MetalRules.IronBarId: return "Smelted in a Bloomery or bought ($20). Forge it at a Smithy; not bought back.";
            case SmithyRules.HingesId: return "Forged at a Smithy. Sells at the Trading Post for about $26.";
            case SmithyRules.HooksId: return "Forged at a Smithy. Sells at the Trading Post for about $18.";
            case SmithyRules.NailsId: return "Forged at a Smithy. Sells at the Trading Post for about $16.";
            case ToolRules.IronShovelId: return "Made at a Smithy or bought at the Trading Post; digs in a quarter fewer blows.";
            case ToolRules.IronPickAxeId: return "Made at a Smithy or bought at the Trading Post; mines in a quarter fewer blows.";
            case MetalRules.CharcoalId: return "Made from Logs in a Charcoal Pit. Sells for $1; iron smelting burns it.";
            // The Pole Barn kit parts (2026-11-27).
            case BarnRules.PostId: return "Part of a Pole Barn kit. Load it on the barn site, then Hammer.";
            case BarnRules.TrussId: return "Part of a Pole Barn kit. Goes up after the posts; Hammer at the site.";
            case BarnRules.SheetId: return "Part of a Pole Barn kit. Clads the roof and walls last.";
            case PhoneRules.PhoneId: return "Press P to use it. Start a $25/month plan in Bills & Plan.";
            // The power system (slice E1).
            case PowerRules.PanelId: return "400 W. Mount it on a Solar Panel Rack with R; four to a rack.";
            case PowerRules.BatteryId: return "5 kWh. Install it in the Power Shed with R; up to eight.";
            case PowerRules.InverterId: return "6 kW hybrid inverter/charger, 120/240 V, built-in charge controller.";
            case PowerRules.GeneratorId: return "Set it down from the Build tab; load Gasoline with R. Starts itself.";
            case PowerRules.CableId: return "1 ft each. Pulled through conduit from the Power Shed to a panel.";
            case UtilityRules.ConduitId: return "A 10 ft stick. Laid in a dug trench from the Power Shed to a panel.";
            case UtilityRules.SweepId: return "A long 90. A run takes two: up out of the trench at each end.";
            case LightRules.CeilingId: return "An LED ceiling light, 15 W. Mount it from Build (Power) inside a building.";
            case LightRules.ShopId: return "A 4 ft LED shop light, 40 W, for barns and work rooms. Mount it from Build (Power).";
            case LightRules.OutdoorId: return "A wall light that comes on at dusk by itself, 15 W. Mount it on an outside wall.";
            case LightRules.SwitchId: return "A single pole switch: turns the lights wired to it on and off. Wire it to its lights and to the panel.";
            case LightRules.ThreeWayId: return "Mount one at each door and wire the two together with 14/3: either one turns the lights on and off.";
            case LightWiring.Cable2Id: return "Cable for a light to its switch and a switch to the panel, by the foot.";
            case LightWiring.Cable3Id: return "Cable between two 3-way switches, by the foot.";
            case WaterRules.FittingsKitId: return "Brass PEX fittings and a shut-off valve: one for each water run.";
            case UtilityRules.PanelId: return "A building's panel, on an inside wall. Fit it from Build (Power).";
            case UtilityRules.OutdoorPanelId: return "A weatherproof panel for an outside wall. Fit it from Build (Power).";
            case UtilityRules.DisconnectId: return "For the Drilled Well's pump, on a post. Fit it from Build (Power).";
            // Powered upgrades (slice E2).
            case PoweredRules.ControllerId: return "Back wall of a greenhouse. Wired, it works the vents and heat. E sets it.";
            case PoweredRules.HeaterId: return "1,500 W for a greenhouse's heater spot. Needs the house wired.";
            case PoweredRules.FanId: return "R at a Thermostat Controller fits it. Runs when hot, cools a little.";
            case PoweredRules.PumpId: return "R at a Drilled Well fits it. Wire the well, then lay pipe from it.";
            case PoweredRules.PipeId: return "1 ft each. R at a pumped well, then E on a bib, reel or sink.";
            // Cordless tools (slice E3).
            case CordlessRules.ChainsawId: return "Fells in a quarter of the Axe's blows. Runs on a Battery Pack.";
            case CordlessRules.DriverId: return "Builds like the Hammer, in half the blows. Runs on a Battery Pack.";
            case CordlessRules.CircularSawId: return "At a wood pile: 2 Logs into 3 Lumber in 6 cuts. Battery Pack.";
            case CordlessRules.WorkLightId: return "A bright light with no fuel: click to switch on. Battery Pack.";
            case CordlessRules.PackId: return "90 Wh. Fits every cordless tool; the next one goes in by itself.";
            case CordlessRules.EmptyPackId: return "Flat. R at a Battery Charger beside a wired building recharges it.";
            case CordlessRules.ChargerId: return "Build beside a wireable building. Charges one pack an hour.";
            // Cabin heat (slice H1).
            case HearthRules.StoveId: return "Set up in a modular cabin from Build, or fit an old hearth (R). Half the wood.";
            case HearthRules.FireBackId: return "R at a cabin's open hearth, fire out, fits it. More warmth, same wood.";
            case HearthRules.CraneId: return "R at a hearth or Campfire, fire out, fits it. Hangs a pot, no tripod.";
            case HearthRules.ScreenId: return "R at a cabin's open hearth fits it. The fire burns slower at night.";
            case HearthRules.GrateId: return "With 6 Stone, R at a Campfire fits a ring and grate. Burns longer.";
            case HearthRules.PropaneHeaterId: return "Build in a Small Cabin's heater spot. Holds a set warmth on propane.";
            case HearthRules.ElectricHeaterId: return "Build in a Small Cabin's heater spot. Wire the cabin; holds a warmth.";
            // Chickens (L1a).
            case ChickenRules.FeedId: return "R at a Chicken Coop fills the feeder, even from a barn within 50 m.";
            case ChickenRules.KitId: return "Two boxes build a Chicken Coop (Kit) Site, fast with the Hammer.";
            case ChickenRules.EggsId: return "Cook at a fire, or sell. Keeps about 3 weeks, longer in a cellar.";
            case ChickenRules.CookedEggsId: return "Eat them soon: cooked eggs keep about 3 days.";
            case ChickenRules.AutoDoorId: return "Fit it at a Chicken Coop with R: shuts at dusk, opens at dawn.";
            case ChickenRules.NettingId: return "Fit it over a Chicken Coop's run with R: keeps hawks out.";
            // Processing (L1d).
            case ProcessingRules.PluckedId: return "Dress it with the Knife at a Countertop or the Slop Sink. Spoils fast.";
            case ProcessingRules.WholeId: return "Roast it at a fire, or sell it at the Trading Post. Keeps 3 days.";
            case ProcessingRules.RoastId: return "A hearty meal. Eat it within a few days.";
            case ProcessingRules.GibletsId: return "Heart, liver and gizzard: cook them at a fire.";
            case ProcessingRules.SoupBonesId: return "Simmer with 1 L of water in the Cooking Pot for Chicken Broth.";
            case ProcessingRules.BrothId: return "Warm, filling and good for thirst.";
            case ProcessingRules.CookedBonesId: return "Grind 3 into Fertilizer (Craft tab).";
            case ProcessingRules.OffalId: return "Put it in the Compost Bin: it counts as 3 Rot.";
            case ProcessingRules.PillowId: return "Carry it for more restful sleep: health mends faster.";
            case ProcessingRules.PluckerId: return "Fit it at a Processing Station with R: plucking is quick.";
            // Goats (L2a).
            case GoatRules.HayId: return "R at a Goat Shed fills the rack, even from a barn. A day for 10 goats.";
            case GoatRules.MilkId: return "Drink it, sell it, or make cheese and butter at a Countertop.";
            // Cheese and butter (L2c).
            case DairyRules.RennetId: return "With 4 Goat Milk and 1 Salt, E at a Countertop sets a soft cheese.";
            case DairyRules.CheeseId: return "Eat it or sell it. Keeps two weeks, longer in the Root Cellar.";
            case DairyRules.CreamId: return "Churn 2 into butter at a Countertop with a Butter Churn. Keeps 3 days.";
            case DairyRules.ButterId: return "Rich and filling. Keeps a month; sells at the Trading Post.";
            case DairyRules.ButtermilkId: return "Drink it: good for thirst and a little filling.";
            case DairyRules.ChurnId: return "Fit it on a Countertop with R, then churn Goat Cream (bare hands).";
            case GoatRules.TrimmersId: return "Carry them: hold click on a goat on the Milk Stand to trim its hooves.";
            // Butchering a goat (L2e).
            case GoatButcherRules.GambrelId: return "Fit it at a Processing Station with R to hang and dress a goat.";
            case GoatButcherRules.MeatId: return "Cook it at a fire, or salt, dry or smoke it. Spoils fast.";
            case GoatButcherRules.CookedId: return "A hearty meal. Eat it within a few days.";
            case HideRules.GoatHideId: return "Spoils in about 6 days. Salt it, or scrape it on the Hide Frame.";
            case HideRules.SaltedGoatHideId: return "Keeps about a year. Scrape it on the Hide Frame when you're ready.";
            case HideFrameRules.GoatRawhideId: return "Tan it in the Tanning Vat with Tanbark and water: Goat Leather.";
            case TanningVatRules.GoatLeatherId: return "Soft, strong leather. Sells at the Trading Post.";
            // Animal health (L2f).
            case VetRules.VaccineId: return "One yearly CDT shot: hold click on a goat on the Milk Stand.";
            case VetRules.DewormerId: return "Deworms one goat for 3 months: hold click on her on the Milk Stand.";
            case VetRules.WoundKitId: return "Treats a hurt goat on the Milk Stand, or a bird or rabbit from its screen.";
            case VetRules.MedicineId: return "Treats a sick goat on the Milk Stand, or a bird or rabbit from its screen.";
            // Rabbits (L3).
            case RabbitRules.PelletsId: return "R at a Rabbitry fills the feeder, even from a barn. Feeds 8 rabbits two weeks.";
            case RabbitRules.ManureId: return "Cold manure: E at a garden bed spreads it like Fertilizer.";
            case RabbitButcherRules.WholeId: return "Roast it at a fire, or sell it at the Trading Post. Keeps 3 days.";
            case RabbitButcherRules.RoastId: return "A hearty meal. Eat it within a few days.";
            // Beech (Forest F2).
            case BeechRules.NutsId: return "Eat a few raw, roast them at a fire, or sell them at the Trading Post.";
            case BeechRules.RoastedId: return "Toasty and filling. A good snack to carry.";
            // More wild mushrooms (Forest F3).
            case MushroomRules.HoneyId:
            case MushroomRules.BeechId:
            case MushroomRules.RussulaId:
            case MushroomRules.MilkCapId: return "Risky raw. Cook it at a fire or dry it on the rack. Spoils fast.";
            case MushroomRules.CookedId: return "Safe and tasty. Eat them within a few days.";
            case PoweredRules.SinkId: return "Builds an Outdoor Sink on open ground. Pipe it from a pumped well.";
            // The garden and the greenhouses (2026-11-27).
            case GardenRules.HoeId: return "E plants a dug bed (R picks the seed); R saves a growing square for seed.";
            case GardenRules.WateringCanId: return "Fill it at water, then press E at a garden bed to water it.";
            case "seed_field_corn":
            case "seed_sweet_corn":
            case "seed_beans":
            case "seed_lettuce":
            case "seed_carrots":
            case "seed_squash":
            case "seed_kale": return "Plant it with the Hoe at a dug bed (E). Seed keeps 2 to 4 years.";
            case GardenRules.TomatoSeedId: return "Saved seed. Sow it with the Hoe, or on a greenhouse's seedling bench.";
            case "tomato_plant":
            case "starts_lettuce":
            case "starts_kale":
            case "starts_squash": return "Plant it with the Hoe (E) within a week, or it wilts. It starts well grown.";
            case GardenRules.PotatoesId: return "Plant them with the Hoe at a dug bed. Keep some from the harvest as seed.";
            case "row_cover": return "R lays it over a garden bed against 3 C of frost; R takes it off again.";
            case "wire_mesh": return "A roll and a Log make a Deer Fence section (Build tab, Other).";
            case CompostRules.FertilizerId: return "E at a garden bed rebuilds worn soil; 2 dig a hotbed in a Cold Frame.";
            case DirtRules.DirtId: return "Fills a Raised Bed (4) or tops up a worn bed (2, E). R heaps it on a Dirt Heap.";
            case ColdFrameRules.SashId: return "2 Sashes and 2 Lumber make each square of a Cold Frame (Build tab).";
            case HoopHouseRules.HoopId: return "Deliver to a Hoop House Site (Build tab). Also forged at a Smithy.";
            case HoopHouseRules.PlasticId: return "Deliver to a Hoop House Site, or E at a torn hoop house to refit it.";
            case GlassHouseRules.PaneId: return "For a Glass Greenhouse Site (Build tab), with Lumber, Stone and Nails.";
            case GreenhouseHeatRules.StoveItemId: return "Build it with 2 Stone in a greenhouse's heater spot; it burns Firewood.";
            case GreenhouseHeatRules.HeaterItemId: return "Build it in a greenhouse's heater spot; R loads Propane Tanks.";
            case GreenhouseHeatRules.TankId: return "R loads it into a Propane Heater in a greenhouse.";
            case WateringRules.HoseId: return "Makes a Hose Bib in a greenhouse or a Hose Reel outdoors (Build tab).";
            case WateringRules.DripKitId: return "E at a Hose Bib or Reel fits it: it waters the beds at 6 every morning.";
            case WateringRules.HandPumpId: return "Build it by the creek, a pond or a Well; E pumps water for the hoses.";
            case WateringRules.FuelPumpId: return "Build it by the creek or a pond; R loads Gasoline and it feeds the hoses.";
            case WateringRules.GasolineId: return "R loads it into a Fuel Pump; one can pumps about 400 L.";
            case VentRules.ItemId: return "Fit it to a Cold Frame or greenhouse; it opens and shuts the cover itself.";
            default: return "";
        }
    }

    // The Ash flash. The first time, it says where Ash goes next.
    public static string AshCollected(int taken, int ready, bool first)
    {
        string note = taken < ready ? $"Collected {taken} Ash — no room for the other {ready - taken}" : $"Collected {taken} Ash";
        return first ? note + ". Sell it, or leach it into Lye in a Leach Hopper (Build)." : note;
    }

    // What follows "Hung the ... on the tripod." for each vessel.
    public static string AfterHang(string vesselId)
    {
        switch (vesselId)
        {
            case TripodRules.PotId:
            case TripodRules.ClayPotId: return " Open Inventory (I) to Boil water or sap.";
            case TripodRules.KettleId: return " Open Inventory (I) to Boil Lye.";
            default: return "";
        }
    }

    public const string HopperBuilt = "Leach Hopper built. Put the Hammer away, press R to load Ash and water, then E to start leaching.";
    public const string LyeTaken = "Boil 3 Lye + 2 Firewood into Potash in a Potash Kettle at a fire.";
    public const string SiteBuildInfo = "Leaches Ash into Lye for Potash. Free to place, no Hammer; deliver the materials at the site (R).";

    // The hopper's lines when it is empty. The Hammer in hand makes R dismantle, so the player is told to put it away.
    public static string HopperEmptyPrompt(string name, bool hammerEquipped) =>
        hammerEquipped ? $"{name}  (empty). Put the Hammer away to load Ash and water"
                       : $"{name}  (empty)";

    public static string HopperLoadHelp() => "Load Ash and water  (you're not carrying any)";

    // The Tap's prompt, with what the sap is for while the pack holds too little for a Syrup.
    public static string TapBoilHint(int sapCarriedLitres) =>
        sapCarriedLitres < MapleRules.SapPerSyrup ? "  ·  10 L boils to 1 Syrup" : "";
}
