using System;
using System.Collections.Generic;

// Trading_Post_Market.md's item catalog and group table as pure data (the engine-free Homestead.Economy assembly, so edit-mode tests can
// check it). The MarketData asset (Resources/Market) is seeded from MarketCatalog.Rows and Groups and is what the game reads; this is the
// default set and the fallback if the asset is missing.

// What an item is grouped as for selling pressure and the seasonal price curve.
// Ash, Maple and Potash were appended after Stocked: the ids are saved in MarketData, so never reorder them.
public enum MarketGroup { WoodStone, Fish, GameMeat, Hides, Forage, Crafted, Farm, Stocked, Ash, Maple, Potash, Produce }

// Stocked: the store sells it (and buys it back at the sell-back share). Bought: the store only buys it from the player.
public enum MarketKind { Stocked, Bought }

public enum MarketTrend { Flat, Up, Down }

// One item. Pool: items that share a pool share one multiplier (cooked meat and fish share their raw item's pool; everything else is
// its own pool). baseCents is today's price: the buy price of a stocked item, the sell price of a bought one. seasonalBuy: the buy
// price drifts with the season (survival gear).
[Serializable]
public struct MarketRow
{
    public string itemId;
    public MarketGroup group;
    public string pool;
    public long baseCents;
    public MarketKind kind;
    public bool seasonalBuy;
    // A stocked item the player can also make (Mike, 2026-11-14): what the store pays for one, so selling a homemade one pays what it always did.
    // 0: the usual sell-back share of the buy price. Appended last, so older MarketData assets read it as 0.
    public long sellCents;
}

// A group's selling rules. All in basis points, 10000 = 1.0: the drop per unit sold, the floor, and the level the price recovers toward
// in each season (Spring, Summer, Fall, Winter).
[Serializable]
public struct MarketGroupRule
{
    public MarketGroup group;
    public int dropBp;
    public int floorBp;
    public int spring, summer, fall, winter;

    public int TargetFor(int season)
    {
        switch (season)
        {
            case 0: return spring;
            case 1: return summer;
            case 2: return fall;
            default: return winter;
        }
    }

    public bool SeasonalChange => spring != summer || summer != fall || fall != winter;
}

// What selling a stack did. Also the hook the Phase B ledger records each sale from.
public struct SaleResult
{
    public int count;
    public long totalCents;
    public long firstUnitCents, lastUnitCents;
    public int newMultiplierBp;
}

public static class MarketCatalog
{
    static MarketRow Row(string id, MarketGroup group, long cents, MarketKind kind, string pool = null, bool seasonalBuy = false, long sellCents = 0) =>
        new MarketRow { itemId = id, group = group, pool = pool ?? id, baseCents = cents, kind = kind, seasonalBuy = seasonalBuy, sellCents = sellCents };

    // A hand tool the player can also make, now on the shelf (Mike, 2026-11-14): sold at ToolRules.StoreCents of what the store pays, and still bought back at that price.
    static MarketRow Homemade(string id, MarketGroup group, long sellCents) => Row(id, group, ToolRules.StoreCents(sellCents), MarketKind.Stocked, sellCents: sellCents);

    // An item that would skip a whole production chain (Mike, 2026-11-27): on the shelf, but at SupplyRules.ChainStoreCents so making it pays; bought back as before.
    static MarketRow Chain(string id, MarketGroup group, long sellCents) => Row(id, group, SupplyRules.ChainStoreCents(sellCents), MarketKind.Stocked, sellCents: sellCents);

    static MarketGroupRule Rule(MarketGroup group, int dropBp, int floorBp, int spring, int summer, int fall, int winter) =>
        new MarketGroupRule { group = group, dropBp = dropBp, floorBp = floorBp, spring = spring, summer = summer, fall = fall, winter = winter };

    // Generated from the baseline TradingPost.cs (b03ebc3) Stock and Buys tables, in that order: the 19 stocked items, then the 52 the
    // store only buys. Prices in cents.
    public static readonly MarketRow[] Rows =
    {
        Row("flint_and_steel", MarketGroup.Stocked, 800, MarketKind.Stocked),
        Row("knife", MarketGroup.Stocked, 400, MarketKind.Stocked),
        Row("canteen", MarketGroup.Stocked, 500, MarketKind.Stocked),
        Row("bucket", MarketGroup.Stocked, 600, MarketKind.Stocked),
        Row("cooking_pot", MarketGroup.Stocked, 1200, MarketKind.Stocked),
        Row("tarp", MarketGroup.Stocked, 800, MarketKind.Stocked, seasonalBuy: true),
        Row("sleeping_bag", MarketGroup.Stocked, 1500, MarketKind.Stocked, seasonalBuy: true),
        Row("tent", MarketGroup.Stocked, 2500, MarketKind.Stocked, seasonalBuy: true),
        Row("axe", MarketGroup.Stocked, 2000, MarketKind.Stocked),
        Row("hammer", MarketGroup.Stocked, 1000, MarketKind.Stocked),
        // Every basic hand tool is stocked (Mike, 2026-11-14): the stone Shovel, Stone Pick Axe and Primitive Axe (still craftable; they used to be
        // bought-only Crafted rows at $4) and the iron Shovel and Pick Axe (still made at the Smithy). ToolRules has the prices.
        Row(ToolRules.StoneShovelId, MarketGroup.Stocked, ToolRules.StoneShovelStoreCents, MarketKind.Stocked, sellCents: ToolRules.StoneToolSellCents),
        Row(ToolRules.StonePickAxeId, MarketGroup.Stocked, ToolRules.StonePickAxeStoreCents, MarketKind.Stocked, sellCents: ToolRules.StoneToolSellCents),
        Row(ToolRules.PrimitiveAxeId, MarketGroup.Stocked, ToolRules.PrimitiveAxeStoreCents, MarketKind.Stocked, sellCents: ToolRules.StoneToolSellCents),
        Row(ToolRules.IronShovelId, MarketGroup.Stocked, ToolRules.IronShovelStoreCents, MarketKind.Stocked),
        Row(ToolRules.IronPickAxeId, MarketGroup.Stocked, ToolRules.IronPickAxeStoreCents, MarketKind.Stocked),
        Row(TanningVatRules.BarkSpudId, MarketGroup.Stocked, TanningVatRules.BarkSpudStoreCents, MarketKind.Stocked), // tanning slice T4
        // The maple gear, which had no row at all (Mike, 2026-11-14): now on the shelf, selling back at the usual share. The rest of the hand tools
        // (Lantern, Torch, Cane Pole, Primitive Bow, Bow Drill, the traps and snare, the Pouch and the Clay Cooking Pot) stay Crafted rows further
        // down but became Stocked at ToolRules.StoreCents of their sell price, so selling a homemade one pays exactly what it did.
        Row(MapleRules.SapBucketId, MarketGroup.Stocked, ToolRules.SapBucketStoreCents, MarketKind.Stocked),
        Row(MapleRules.SpileId, MarketGroup.Stocked, ToolRules.SpileStoreCents, MarketKind.Stocked),
        Row("fishing_rod", MarketGroup.Stocked, 1200, MarketKind.Stocked),
        Row("recurve_bow", MarketGroup.Stocked, 3000, MarketKind.Stocked),
        Row("arrows", MarketGroup.Stocked, 100, MarketKind.Stocked),
        Row("bolt_action_rifle", MarketGroup.Stocked, 6000, MarketKind.Stocked),
        Row("rifle_rounds", MarketGroup.Stocked, 100, MarketKind.Stocked),
        Row("cordage", MarketGroup.Stocked, 200, MarketKind.Stocked),
        Row("lamp_oil", MarketGroup.Stocked, 300, MarketKind.Stocked, seasonalBuy: true),
        Row("lumber", MarketGroup.Stocked, 800, MarketKind.Stocked),
        Row("weather_station", MarketGroup.Stocked, 2500, MarketKind.Stocked),
        // Early_Income_Design.md section 1: the Potash Kettle, a second vessel for the tripod (TripodRules); sells back at the usual share.
        Row(TripodRules.KettleId, MarketGroup.Stocked, PotashRules.KettleBaseCents, MarketKind.Stocked),
        // Wood Saw (Mike, 2026-10-31): a bought time-saver, 1.5x the Axe; AxeRules has the felling numbers.
        Row(AxeRules.SawId, MarketGroup.Stocked, AxeRules.SawBaseCents, MarketKind.Stocked),
        // Metalworking M1: Iron Ore, bought at the Trading Post ($4, a stocked item so it goes back for $1; MetalRules has the numbers). No limit per visit.
        Row(MetalRules.IronOreId, MarketGroup.Stocked, MetalRules.IronOreBaseCents, MarketKind.Stocked),
        Row("deer_hide", MarketGroup.Hides, 800, MarketKind.Bought),
        Row("deer_antlers", MarketGroup.Hides, 600, MarketKind.Bought),
        Row("small_furs", MarketGroup.Hides, 300, MarketKind.Bought),
        Row("feathers", MarketGroup.Hides, 100, MarketKind.Bought),
        Homemade("sinew", MarketGroup.Hides, 100), // on the shelf since 2026-11-27
        Row("venison", MarketGroup.GameMeat, 300, MarketKind.Bought),
        Row("turkey_meat", MarketGroup.GameMeat, 200, MarketKind.Bought),
        Row("waterfowl_meat", MarketGroup.GameMeat, 200, MarketKind.Bought),
        Row("small_game_meat", MarketGroup.GameMeat, 100, MarketKind.Bought),
        Row("chicken_meat", MarketGroup.Farm, 100, MarketKind.Bought),
        Row("cooked_venison", MarketGroup.GameMeat, 400, MarketKind.Bought, pool: "venison"),
        Row("cooked_turkey", MarketGroup.GameMeat, 300, MarketKind.Bought, pool: "turkey_meat"),
        Row("cooked_waterfowl", MarketGroup.GameMeat, 300, MarketKind.Bought, pool: "waterfowl_meat"),
        Row("cooked_small_game", MarketGroup.GameMeat, 200, MarketKind.Bought, pool: "small_game_meat"),
        Row("cooked_chicken", MarketGroup.Farm, 200, MarketKind.Bought, pool: "chicken_meat"),
        Row("bluegill", MarketGroup.Fish, 100, MarketKind.Bought),
        Row("crappie", MarketGroup.Fish, 100, MarketKind.Bought),
        Row("bass", MarketGroup.Fish, 200, MarketKind.Bought),
        Row("catfish", MarketGroup.Fish, 200, MarketKind.Bought),
        Row("cooked_bluegill", MarketGroup.Fish, 200, MarketKind.Bought, pool: "bluegill"),
        Row("cooked_crappie", MarketGroup.Fish, 200, MarketKind.Bought, pool: "crappie"),
        Row("cooked_bass", MarketGroup.Fish, 300, MarketKind.Bought, pool: "bass"),
        Row("cooked_catfish", MarketGroup.Fish, 300, MarketKind.Bought, pool: "catfish"),
        Row("blackberries", MarketGroup.Forage, 100, MarketKind.Bought),
        Row("raspberries", MarketGroup.Forage, 100, MarketKind.Bought),
        Row("wild_apples", MarketGroup.Forage, 100, MarketKind.Bought),
        Row("pawpaw", MarketGroup.Forage, 100, MarketKind.Bought),
        Row("chestnuts", MarketGroup.Forage, 100, MarketKind.Bought),
        Row("hickory_nuts", MarketGroup.Forage, 100, MarketKind.Bought),
        Row("walnuts", MarketGroup.Forage, 100, MarketKind.Bought),
        Row("morel", MarketGroup.Forage, 300, MarketKind.Bought),
        Row("oyster_mushroom", MarketGroup.Forage, 100, MarketKind.Bought),
        Row("dryads_saddle", MarketGroup.Forage, 100, MarketKind.Bought),
        Row("wild_onion", MarketGroup.Forage, 100, MarketKind.Bought),
        Row("cattail", MarketGroup.Forage, 100, MarketKind.Bought),
        Row(BeechRules.NutsId, MarketGroup.Forage, BeechRules.NutsCents, MarketKind.Bought), // Forest F2
        Row(BeechRules.RoastedId, MarketGroup.Forage, BeechRules.RoastedCents, MarketKind.Bought, pool: BeechRules.NutsId),
        Row(MushroomRules.HoneyId, MarketGroup.Forage, MushroomRules.HoneyCents, MarketKind.Bought), // Forest F3
        Row(MushroomRules.BeechId, MarketGroup.Forage, MushroomRules.BeechCents, MarketKind.Bought),
        Row(MushroomRules.RussulaId, MarketGroup.Forage, MushroomRules.RussulaCents, MarketKind.Bought),
        Row(MushroomRules.MilkCapId, MarketGroup.Forage, MushroomRules.MilkCapCents, MarketKind.Bought),
        Row(MushroomRules.CookedId, MarketGroup.Forage, MushroomRules.CookedCents, MarketKind.Bought),
        Row("chicken_eggs", MarketGroup.Farm, 100, MarketKind.Bought),
        Row(ProcessingRules.WholeId, MarketGroup.Farm, ProcessingRules.WholeChickenCents, MarketKind.Bought), // slice L1d: a dressed bird
        Row("goat_milk", MarketGroup.Farm, 100, MarketKind.Bought),
        Row(DairyRules.CheeseId, MarketGroup.Farm, DairyRules.CheeseCents, MarketKind.Bought), // slice L2c
        Row(DairyRules.ButterId, MarketGroup.Farm, DairyRules.ButterCents, MarketKind.Bought),
        Row(GoatButcherRules.MeatId, MarketGroup.Farm, GoatButcherRules.MeatCents, MarketKind.Bought), // slice L2e
        Row(RabbitButcherRules.WholeId, MarketGroup.Farm, RabbitButcherRules.WholeCents, MarketKind.Bought), // slice L3c: a dressed rabbit
        Row(GoatButcherRules.CookedId, MarketGroup.Farm, GoatButcherRules.CookedCents, MarketKind.Bought, pool: GoatButcherRules.MeatId),
        Homemade("firewood", MarketGroup.WoodStone, 100), // these three on the shelf since 2026-11-27
        Homemade("logs", MarketGroup.WoodStone, 300),
        Homemade("stone", MarketGroup.WoodStone, 100),
        // Metalworking M1: Charcoal from the Charcoal Pit sells for $1 in the wood-and-stone group (the store never sells it, so there is no buy loop).
        Chain(MetalRules.CharcoalId, MarketGroup.WoodStone, MetalRules.CharcoalBaseCents), // on the shelf since 2026-11-27, at the chain price
        Homemade("rabbit_snare", MarketGroup.Crafted, 100),
        Homemade("box_trap", MarketGroup.Crafted, 200),
        Homemade("fish_trap", MarketGroup.Crafted, 300),
        Homemade("cane_pole", MarketGroup.Crafted, 200),
        Homemade("pouch", MarketGroup.Crafted, 300),
        Homemade("torch", MarketGroup.Crafted, 100),
        Homemade("bow_drill", MarketGroup.Crafted, 100),
        Homemade("lantern", MarketGroup.Crafted, 400),
        Homemade("primitive_bow", MarketGroup.Crafted, 200),
        // Early_Income_Design.md: raw Ash from burnt fuel (its own group), and 10 Sticks crafted into a cheap Kindling Bundle.
        Row(AshRules.ItemId, MarketGroup.Ash, AshRules.BaseCents, MarketKind.Bought),
        Row(AshRules.KindlingItemId, MarketGroup.Crafted, AshRules.KindlingBaseCents, MarketKind.Bought),
        // Early_Income_Design.md section 3: Maple Syrup, boiled from sap (MapleRules). Sap itself is not bought.
        Row(MapleRules.SyrupId, MarketGroup.Maple, MapleRules.SyrupBaseCents, MarketKind.Bought),
        // Early_Income_Design.md section 1: Lye leached from Ash and Potash boiled from Lye (PotashRules), one group, each its own pool.
        Row(PotashRules.LyeId, MarketGroup.Potash, PotashRules.LyeBaseCents, MarketKind.Bought),
        Row(PotashRules.PotashId, MarketGroup.Potash, PotashRules.PotashBaseCents, MarketKind.Bought),
        // Workshop W1(a1) and a2-1: the Rough Stool, End Table, Chair and Table made at the Workshop's bench, in the Crafted group (10% off per unit, floor 0.1; WorkshopRules has the prices).
        Row(WorkshopRules.StoolId, MarketGroup.Crafted, WorkshopRules.Recipes[0].baseCents, MarketKind.Bought),
        Row(WorkshopRules.EndTableId, MarketGroup.Crafted, WorkshopRules.Recipes[1].baseCents, MarketKind.Bought),
        Row(WorkshopRules.ChairId, MarketGroup.Crafted, WorkshopRules.Recipes[2].baseCents, MarketKind.Bought),
        Row(WorkshopRules.TableId, MarketGroup.Crafted, WorkshopRules.Recipes[3].baseCents, MarketKind.Bought),
        // Tanning slice T5a: the five pieces of clothing from the Workshop's Leatherwork, in the Crafted group (ClothingRules has the prices).
        Homemade(ClothingRules.Pieces[0].itemId, MarketGroup.Crafted, ClothingRules.Pieces[0].baseCents),
        Homemade(ClothingRules.Pieces[1].itemId, MarketGroup.Crafted, ClothingRules.Pieces[1].baseCents),
        Homemade(ClothingRules.Pieces[2].itemId, MarketGroup.Crafted, ClothingRules.Pieces[2].baseCents),
        Homemade(ClothingRules.Pieces[3].itemId, MarketGroup.Crafted, ClothingRules.Pieces[3].baseCents),
        Homemade(ClothingRules.Pieces[4].itemId, MarketGroup.Crafted, ClothingRules.Pieces[4].baseCents),
        // T5b: the Leather Pack (the Rawhide Lashing is not sold).
        Homemade(ClothingRules.PackId, MarketGroup.Crafted, ClothingRules.Pieces[6].baseCents), // the clothing and the pack on the shelf since 2026-11-27
        // Pottery P2: the five fired pieces from the Kiln, in the Crafted group (10% off per unit, floor 0.1); the dry pieces and Sand have no row, so they do not sell. PotteryRules has the prices.
        Row(PotteryRules.FiredCupId, MarketGroup.Crafted, PotteryRules.Recipes[0].firedCents, MarketKind.Bought),
        Row(PotteryRules.FiredBowlId, MarketGroup.Crafted, PotteryRules.Recipes[1].firedCents, MarketKind.Bought),
        Homemade(PotteryRules.FiredPotId, MarketGroup.Crafted, PotteryRules.Recipes[2].firedCents),
        Homemade(PotteryRules.FiredCrockId, MarketGroup.Crafted, PotteryRules.Recipes[3].firedCents), // on the shelf at $30 (Mike, 2026-11-25), still bought back at $12
        Row(PotteryRules.FiredBrickId, MarketGroup.Crafted, PotteryRules.Recipes[4].firedCents, MarketKind.Bought),
        // Metalworking M3: the three iron goods made at the Smithy, in the Crafted group (10% off per unit, floor 0.1; SmithyRules has the prices). Never in the store; the Iron Bar has no row.
        Row(SmithyRules.Recipes[0].itemId, MarketGroup.Crafted, SmithyRules.Recipes[0].baseCents, MarketKind.Bought),
        Row(SmithyRules.Recipes[1].itemId, MarketGroup.Crafted, SmithyRules.Recipes[1].baseCents, MarketKind.Bought),
        // The Box of Nails is on the shelf too since the Glass Greenhouse needs it (G3, Mike 2026-11-26: buildable without a Bloomery), at the homemade tools' 2.5x,
        // and still bought back at its forged price.
        Homemade(SmithyRules.Recipes[2].itemId, MarketGroup.Crafted, SmithyRules.Recipes[2].baseCents),
        // Food_Spoilage_and_Preservation.md 2: Fertilizer from the Compost Bin, bought until farming gives it a use on the homestead. Appended last, as the asset row was.
        Homemade(CompostRules.FertilizerId, MarketGroup.Farm, CompostRules.FertilizerBaseCents), // on the shelf since 2026-11-27
        // Food_Spoilage_and_Preservation.md 3: dried food from the Drying Rack, each its own pool, in the group of what it was dried from (DryingRules has the prices).
        Row(DryingRules.DriedBerriesId, MarketGroup.Forage, DryingRules.DriedBerriesCents, MarketKind.Bought),
        Row(DryingRules.DriedApplesId, MarketGroup.Forage, DryingRules.DriedApplesCents, MarketKind.Bought),
        Row(DryingRules.DriedMushroomsId, MarketGroup.Forage, DryingRules.DriedMushroomsCents, MarketKind.Bought),
        Row(DryingRules.DriedMeatId, MarketGroup.GameMeat, DryingRules.DriedMeatCents, MarketKind.Bought),
        Row(DryingRules.DriedFishId, MarketGroup.Fish, DryingRules.DriedFishCents, MarketKind.Bought),
        // Food_Spoilage_and_Preservation.md 4: Salt sold in 1 kg bags, and the Salt Meat and Salt Fish it makes, bought (SaltRules has the prices).
        Row(SaltRules.SaltId, MarketGroup.Stocked, SaltRules.SaltCents, MarketKind.Stocked),
        Row(SaltRules.SaltMeatId, MarketGroup.GameMeat, SaltRules.SaltMeatCents, MarketKind.Bought),
        Row(SaltRules.SaltFishId, MarketGroup.Fish, SaltRules.SaltFishCents, MarketKind.Bought),
        // Food_Spoilage_and_Preservation.md 5: Smoked Meat and Smoked Fish from the Smokehouse, bought (SmokeRules has the prices).
        Row(SmokeRules.SmokedMeatId, MarketGroup.GameMeat, SmokeRules.SmokedMeatCents, MarketKind.Bought),
        Row(SmokeRules.SmokedFishId, MarketGroup.Fish, SmokeRules.SmokedFishCents, MarketKind.Bought),
        // Tanning_Hides_and_Furs.md 2 (slice T1): salted hides, bought for what the raw ones fetch, each its own pool (HideRules has the prices).
        Row(HideRules.SaltedDeerHideId, MarketGroup.Hides, HideRules.SaltedDeerHideCents, MarketKind.Bought),
        Row(HideRules.SaltedFursId, MarketGroup.Hides, HideRules.SaltedFursCents, MarketKind.Bought),
        // Tanning_Hides_and_Furs.md 3 (slice T2): what the Hide Frame makes, each its own pool (HideFrameRules has the prices).
        Homemade(HideFrameRules.RawhideId, MarketGroup.Hides, HideFrameRules.RawhideCents), // on the shelf since 2026-11-27
        Row(HideFrameRules.DriedFursId, MarketGroup.Hides, HideFrameRules.DriedFursCents, MarketKind.Bought),
        // Tanning_Hides_and_Furs.md 4 (slice T3): brain-tanned goods from the Smokehouse (SmokeRules has the prices). The soft hides between are not bought.
        Chain(SmokeRules.BuckskinId, MarketGroup.Hides, SmokeRules.BuckskinCents), // on the shelf since 2026-11-27, at the chain price
        Chain(SmokeRules.TannedFursId, MarketGroup.Hides, SmokeRules.TannedFursCents),
        // Tanning_Hides_and_Furs.md 5 (slice T4): Leather from the Tanning Vat (TanningVatRules has the price). Tanbark is not bought.
        Chain(TanningVatRules.LeatherId, MarketGroup.Hides, TanningVatRules.LeatherCents), // on the shelf since 2026-11-27, at the chain price
        // Slice L2e: a goat's hide, raw or salted, its Goat Rawhide from the Hide Frame and its Goat Leather from the Tanning Vat, each its own pool.
        Row(HideRules.GoatHideId, MarketGroup.Hides, HideRules.GoatHideCents, MarketKind.Bought),
        Row(HideRules.SaltedGoatHideId, MarketGroup.Hides, HideRules.GoatHideCents, MarketKind.Bought),
        Row(HideFrameRules.GoatRawhideId, MarketGroup.Hides, HideFrameRules.GoatRawhideCents, MarketKind.Bought),
        Row(TanningVatRules.GoatLeatherId, MarketGroup.Hides, TanningVatRules.GoatLeatherCents, MarketKind.Bought),
        // Gardening_Basics.md (slice GB1): the Hoe and Watering Can, seed packets, tomato plants and potatoes on the shelf (potatoes also bought back at GardenRules' price),
        // and the garden's produce in its own Produce group, which pays most in winter and least in the summer glut (GardenRules has the prices).
        Row(GardenRules.HoeId, MarketGroup.Stocked, GardenRules.HoeStoreCents, MarketKind.Stocked),
        Row(GardenRules.WateringCanId, MarketGroup.Stocked, GardenRules.WateringCanStoreCents, MarketKind.Stocked),
        Row("seed_field_corn", MarketGroup.Stocked, GardenRules.SeedCents, MarketKind.Stocked),
        Row("seed_sweet_corn", MarketGroup.Stocked, GardenRules.SeedCents, MarketKind.Stocked),
        Row("seed_beans", MarketGroup.Stocked, GardenRules.SeedCents, MarketKind.Stocked),
        Row("tomato_plant", MarketGroup.Stocked, GardenRules.TomatoPlantCents, MarketKind.Stocked),
        Row("seed_lettuce", MarketGroup.Stocked, GardenRules.SeedCents, MarketKind.Stocked),
        Row("seed_carrots", MarketGroup.Stocked, GardenRules.SeedCents, MarketKind.Stocked),
        Row("seed_squash", MarketGroup.Stocked, GardenRules.SeedCents, MarketKind.Stocked),
        Row("seed_kale", MarketGroup.Stocked, GardenRules.SeedCents, MarketKind.Stocked),
        Row(GardenRules.PotatoesId, MarketGroup.Produce, GardenRules.PotatoStoreCents, MarketKind.Stocked, sellCents: GardenRules.Crops[0].produceCents),
        Row("field_corn", MarketGroup.Produce, GardenRules.Crops[1].produceCents, MarketKind.Bought),
        Row("sweet_corn", MarketGroup.Produce, GardenRules.Crops[2].produceCents, MarketKind.Bought),
        Row(GardenRules.GreenBeansId, MarketGroup.Produce, GardenRules.Crops[3].produceCents, MarketKind.Bought),
        Row(GardenRules.DryBeansId, MarketGroup.Produce, GardenRules.DryBeanCents, MarketKind.Bought),
        Row("tomato", MarketGroup.Produce, GardenRules.Crops[4].produceCents, MarketKind.Bought),
        Row("lettuce", MarketGroup.Produce, GardenRules.Crops[5].produceCents, MarketKind.Bought),
        Row("carrot", MarketGroup.Produce, GardenRules.Crops[6].produceCents, MarketKind.Bought),
        Row("squash", MarketGroup.Produce, GardenRules.Crops[7].produceCents, MarketKind.Bought),
        Row("kale", MarketGroup.Produce, GardenRules.Crops[8].produceCents, MarketKind.Bought),
        // Gardening GB2 (2026-11-25): the Row Cover on the shelf (GardenRules has the price).
        Row(GardenRules.RowCoverId, MarketGroup.Stocked, GardenRules.RowCoverStoreCents, MarketKind.Stocked),
        // Gardening GB4a (2026-11-25): Wire Mesh for the deer fence, one roll a panel (FenceRules has the price).
        Row(FenceRules.WireMeshId, MarketGroup.Stocked, FenceRules.WireMeshStoreCents, MarketKind.Stocked),
        // Greenhouses G1 (2026-11-26): old Window Sashes for the Cold Frames (ColdFrameRules has the price).
        Row(ColdFrameRules.SashId, MarketGroup.Stocked, ColdFrameRules.SashStoreCents, MarketKind.Stocked),
        // Greenhouses G2 (2026-11-26): the Hoop House's steel hoops and plastic sheets (HoopHouseRules has the prices).
        Row(HoopHouseRules.HoopId, MarketGroup.Stocked, HoopHouseRules.HoopStoreCents, MarketKind.Stocked),
        Row(HoopHouseRules.PlasticId, MarketGroup.Stocked, HoopHouseRules.PlasticStoreCents, MarketKind.Stocked),
        // Greenhouses G3 (2026-11-26): the Glass Greenhouse's panes (GlassHouseRules has the price).
        Row(GlassHouseRules.PaneId, MarketGroup.Stocked, GlassHouseRules.PaneStoreCents, MarketKind.Stocked),
        // Greenhouses G4 (2026-11-26): the greenhouse stove, the propane heater and its tanks (GreenhouseHeatRules has the prices).
        Row(GreenhouseHeatRules.StoveItemId, MarketGroup.Stocked, GreenhouseHeatRules.StoveStoreCents, MarketKind.Stocked),
        Row(GreenhouseHeatRules.HeaterItemId, MarketGroup.Stocked, GreenhouseHeatRules.HeaterStoreCents, MarketKind.Stocked),
        Row(GreenhouseHeatRules.TankId, MarketGroup.Stocked, GreenhouseHeatRules.TankStoreCents, MarketKind.Stocked),
        // Greenhouses G5 (2026-11-27): the Garden Hose, the Drip Kit, the two pumps and Gasoline (WateringRules has the prices).
        Row(WateringRules.HoseId, MarketGroup.Stocked, WateringRules.HoseStoreCents, MarketKind.Stocked),
        Row(WateringRules.DripKitId, MarketGroup.Stocked, WateringRules.DripKitStoreCents, MarketKind.Stocked),
        Row(WateringRules.HandPumpId, MarketGroup.Stocked, WateringRules.HandPumpStoreCents, MarketKind.Stocked),
        Row(WateringRules.FuelPumpId, MarketGroup.Stocked, WateringRules.FuelPumpStoreCents, MarketKind.Stocked),
        Row(WateringRules.GasolineId, MarketGroup.Stocked, WateringRules.GasolineStoreCents, MarketKind.Stocked),
        // Greenhouses G6 (2026-11-27): the wax Vent Opener (VentRules has the price).
        Row(VentRules.ItemId, MarketGroup.Stocked, VentRules.StoreCents, MarketKind.Stocked),
        // The power system E1 (2026-11-28): the pieces at real 2026 prices (PowerRules has them).
        Row(PowerRules.PanelId, MarketGroup.Stocked, PowerRules.PanelCents, MarketKind.Stocked),
        Row(PowerRules.BatteryId, MarketGroup.Stocked, PowerRules.BatteryCents, MarketKind.Stocked),
        Row(PowerRules.InverterId, MarketGroup.Stocked, PowerRules.InverterCents, MarketKind.Stocked),
        Row(PowerRules.GeneratorId, MarketGroup.Stocked, PowerRules.GeneratorCents, MarketKind.Stocked),
        Row(PowerRules.CableId, MarketGroup.Stocked, PowerRules.CableCentsPerFoot, MarketKind.Stocked),
        // Buried utilities part 1 (2026-12-27): conduit, sweeps, the two load centers and the well pump's disconnect (UtilityRules has the prices).
        Row(UtilityRules.ConduitId, MarketGroup.Stocked, UtilityRules.ConduitCents, MarketKind.Stocked),
        Row(UtilityRules.SweepId, MarketGroup.Stocked, UtilityRules.SweepCents, MarketKind.Stocked),
        Row(UtilityRules.PanelId, MarketGroup.Stocked, UtilityRules.PanelCents, MarketKind.Stocked),
        Row(UtilityRules.OutdoorPanelId, MarketGroup.Stocked, UtilityRules.OutdoorPanelCents, MarketKind.Stocked),
        Row(UtilityRules.DisconnectId, MarketGroup.Stocked, UtilityRules.DisconnectCents, MarketKind.Stocked),
        // Light fixtures (2026-12-28): a powered building is dark until these are mounted (LightRules has the prices).
        Row(LightRules.CeilingId, MarketGroup.Stocked, LightRules.CeilingCents, MarketKind.Stocked),
        Row(LightRules.ShopId, MarketGroup.Stocked, LightRules.ShopCents, MarketKind.Stocked),
        Row(LightRules.OutdoorId, MarketGroup.Stocked, LightRules.OutdoorCents, MarketKind.Stocked),
        Row(LightRules.SwitchId, MarketGroup.Stocked, LightRules.SwitchCents, MarketKind.Stocked),
            // Light switch wiring (2026-12-28): the 3-Way Switch and the cable from lights to switches to the panel, by the foot.
            Row(LightRules.ThreeWayId, MarketGroup.Stocked, LightRules.ThreeWayCents, MarketKind.Stocked),
            Row(LightWiring.Cable2Id, MarketGroup.Stocked, LightWiring.Cable2CentsPerFoot, MarketKind.Stocked),
            Row(LightWiring.Cable3Id, MarketGroup.Stocked, LightWiring.Cable3CentsPerFoot, MarketKind.Stocked),
            // Water pipe in trenches (2026-12-29): one kit of PEX fittings and a shut-off valve for each water run.
            Row(WaterRules.FittingsKitId, MarketGroup.Stocked, WaterRules.FittingsKitCents, MarketKind.Stocked),
        // Powered upgrades E2 (2026-11-28).
        Row(PoweredRules.ControllerId, MarketGroup.Stocked, PoweredRules.ControllerCents, MarketKind.Stocked),
        Row(PoweredRules.HeaterId, MarketGroup.Stocked, PoweredRules.HeaterCents, MarketKind.Stocked),
        Row(PoweredRules.FanId, MarketGroup.Stocked, PoweredRules.FanCents, MarketKind.Stocked),
        Row(PoweredRules.PumpId, MarketGroup.Stocked, PoweredRules.PumpCents, MarketKind.Stocked),
        Row(PoweredRules.PipeId, MarketGroup.Stocked, PoweredRules.PipeCentsPerFoot, MarketKind.Stocked),
        Row(PoweredRules.SinkId, MarketGroup.Stocked, PoweredRules.SinkCents, MarketKind.Stocked),
        // Cordless tools E3 (2026-11-28); an empty pack is not bought back.
        Row(CordlessRules.ChainsawId, MarketGroup.Stocked, CordlessRules.ChainsawCents, MarketKind.Stocked),
        Row(CordlessRules.DriverId, MarketGroup.Stocked, CordlessRules.DriverCents, MarketKind.Stocked),
        Row(CordlessRules.CircularSawId, MarketGroup.Stocked, CordlessRules.CircularSawCents, MarketKind.Stocked),
        Row(CordlessRules.WorkLightId, MarketGroup.Stocked, CordlessRules.WorkLightCents, MarketKind.Stocked),
        Row(CordlessRules.PackId, MarketGroup.Stocked, CordlessRules.PackCents, MarketKind.Stocked),
        Row(CordlessRules.ChargerId, MarketGroup.Stocked, CordlessRules.ChargerCents, MarketKind.Stocked),
        // Cabin heat H1 (2026-11-28); the iron pieces are forged at a Smithy too.
        Row(HearthRules.StoveId, MarketGroup.Stocked, HearthRules.StoveCents, MarketKind.Stocked),
        Row(HearthRules.FireBackId, MarketGroup.Stocked, HearthRules.FireBackCents, MarketKind.Stocked),
        Row(HearthRules.CraneId, MarketGroup.Stocked, HearthRules.CraneCents, MarketKind.Stocked),
        Row(HearthRules.ScreenId, MarketGroup.Stocked, HearthRules.ScreenCents, MarketKind.Stocked),
        Row(HearthRules.GrateId, MarketGroup.Stocked, HearthRules.GrateCents, MarketKind.Stocked),
        Row(HearthRules.PropaneHeaterId, MarketGroup.Stocked, HearthRules.PropaneHeaterCents, MarketKind.Stocked),
        Row(HearthRules.ElectricHeaterId, MarketGroup.Stocked, HearthRules.ElectricHeaterCents, MarketKind.Stocked),
        // Chickens L1a (2026-11-29): the feed and the coop kit.
        Row(ChickenRules.FeedId, MarketGroup.Stocked, ChickenRules.FeedCents, MarketKind.Stocked),
        Row(ChickenRules.KitId, MarketGroup.Stocked, ChickenRules.KitBoxCents, MarketKind.Stocked),
        // L1c (2026-11-29): the coop's fittings.
        Row(ChickenRules.AutoDoorId, MarketGroup.Stocked, ChickenRules.AutoDoorCents, MarketKind.Stocked),
        Row(ChickenRules.NettingId, MarketGroup.Stocked, ChickenRules.NettingCents, MarketKind.Stocked),
        // L1d (2026-11-29): the Drum Plucker.
        Row(ProcessingRules.PluckerId, MarketGroup.Stocked, ProcessingRules.PluckerCents, MarketKind.Stocked),
        Row(GoatRules.HayId, MarketGroup.Stocked, GoatRules.HayCents, MarketKind.Stocked),   // L2a
        Row(DairyRules.RennetId, MarketGroup.Stocked, DairyRules.RennetCents, MarketKind.Stocked),   // L2c
        Row(DairyRules.ChurnId, MarketGroup.Stocked, DairyRules.ChurnCents, MarketKind.Stocked),
        Row(GoatRules.TrimmersId, MarketGroup.Stocked, GoatRules.TrimmersCents, MarketKind.Stocked),   // L2d
        Row(GoatButcherRules.GambrelId, MarketGroup.Stocked, GoatButcherRules.GambrelCents, MarketKind.Stocked),   // L2e
        Row(VetRules.VaccineId, MarketGroup.Stocked, VetRules.VaccineCents, MarketKind.Stocked),   // L2f: the do-it-yourself animal health supplies
        Row(VetRules.DewormerId, MarketGroup.Stocked, VetRules.DewormerCents, MarketKind.Stocked),
        Row(VetRules.WoundKitId, MarketGroup.Stocked, VetRules.WoundKitCents, MarketKind.Stocked),
        Row(VetRules.MedicineId, MarketGroup.Stocked, VetRules.MedicineCents, MarketKind.Stocked),
        Row(RabbitRules.PelletsId, MarketGroup.Stocked, RabbitRules.PelletsCents, MarketKind.Stocked),   // L3
        // Everything you need or can build (Mike, 2026-11-27; SupplyRules): the materials the store did not deal in, now bought and sold, and Iron Bars sold only.
        Homemade(SupplyRules.SticksId, MarketGroup.WoodStone, SupplyRules.SticksCents),
        Homemade(SupplyRules.BranchesId, MarketGroup.WoodStone, SupplyRules.BranchesCents),
        Homemade(SupplyRules.TallGrassId, MarketGroup.WoodStone, SupplyRules.TallGrassCents),
        Homemade(SupplyRules.ClayId, MarketGroup.WoodStone, SupplyRules.ClayCents),
        Homemade(SupplyRules.SandId, MarketGroup.WoodStone, SupplyRules.SandCents),
        Homemade(SupplyRules.TanbarkId, MarketGroup.Hides, SupplyRules.TanbarkCents),
        Homemade(SupplyRules.WheelId, MarketGroup.Crafted, SupplyRules.WheelCents),
        Homemade(SupplyRules.TripodId, MarketGroup.Crafted, SupplyRules.TripodCents),
        // Step ladders (2026-12-12): wooden, stocked a little above their materials and bought back at 40% (LadderRules).
        Row(LadderRules.Ladder6Id, MarketGroup.Stocked, LadderRules.StoreCents(6), MarketKind.Stocked, sellCents: LadderRules.SellCents(6)),
        Row(LadderRules.Ladder8Id, MarketGroup.Stocked, LadderRules.StoreCents(8), MarketKind.Stocked, sellCents: LadderRules.SellCents(8)),
        Row(LadderRules.Ladder10Id, MarketGroup.Stocked, LadderRules.StoreCents(10), MarketKind.Stocked, sellCents: LadderRules.SellCents(10)),
        // Furniture (2026-12-18): the beds and the straw mattress, stocked and bought back at two-fifths (FurnitureRules).
        Row(FurnitureRules.BedRoughId, MarketGroup.Stocked, FurnitureRules.StoreCents(FurnitureRules.BedRoughId), MarketKind.Stocked, sellCents: FurnitureRules.SellCents(FurnitureRules.BedRoughId)),
        Row(FurnitureRules.BedMattressId, MarketGroup.Stocked, FurnitureRules.StoreCents(FurnitureRules.BedMattressId), MarketKind.Stocked, sellCents: FurnitureRules.SellCents(FurnitureRules.BedMattressId)),
        Row(FurnitureRules.BedStoreId, MarketGroup.Stocked, FurnitureRules.StoreCents(FurnitureRules.BedStoreId), MarketKind.Stocked, sellCents: FurnitureRules.SellCents(FurnitureRules.BedStoreId)),
        Row(FurnitureRules.StrawMattressId, MarketGroup.Stocked, FurnitureRules.StoreCents(FurnitureRules.StrawMattressId), MarketKind.Stocked, sellCents: FurnitureRules.SellCents(FurnitureRules.StrawMattressId)),
        Row(SupplyRules.IronBarId, MarketGroup.Stocked, SupplyRules.IronBarStoreCents, MarketKind.Stocked, sellCents: SupplyRules.NotBoughtBack),
        // The Wall Tool Rack (2026-12-23): stocked, bought back at two-fifths like the furniture (WallRackRules).
        Row(WallRackRules.ItemId, MarketGroup.Stocked, WallRackRules.StoreCents, MarketKind.Stocked, sellCents: WallRackRules.SellCents),
        // Dirt (terrain digging, 2026-12-24): about a dollar a load, for anyone without a shovel handy; the store buys none back (DirtRules).
        Row(DirtRules.DirtId, MarketGroup.Stocked, DirtRules.DirtCents, MarketKind.Stocked, sellCents: SupplyRules.NotBoughtBack),
    };

    public static readonly MarketGroupRule[] Groups =
    {
        Rule(MarketGroup.WoodStone, 400, 2500, 10000, 8000, 10000, 15000),
        Rule(MarketGroup.Fish, 500, 2500, 10000, 9000, 10000, 10000),
        Rule(MarketGroup.GameMeat, 500, 2500, 10000, 10000, 10000, 13000),
        Rule(MarketGroup.Hides, 500, 2500, 10000, 10000, 10000, 13000),
        Rule(MarketGroup.Forage, 600, 2500, 8500, 8500, 8500, 8500),
        Rule(MarketGroup.Crafted, 1000, 1000, 10000, 10000, 10000, 10000),
        Rule(MarketGroup.Farm, 500, 2500, 10000, 10000, 10000, 10000),
        Rule(MarketGroup.Stocked, 800, 2500, 10000, 10000, 10000, 10000),
        Rule(MarketGroup.Ash, AshRules.DropBp, AshRules.FloorBp, 10000, 10000, 10000, 10000),
        Rule(MarketGroup.Maple, MapleRules.DropBp, MapleRules.FloorBp, 10000, 10000, 10000, 10000),
        Rule(MarketGroup.Potash, PotashRules.DropBp, PotashRules.FloorBp, 10000, 10000, 10000, 10000),
        // Gardening GB1: fresh produce pays least in the summer glut and most in winter (Greenhouses.md's payoff).
        Rule(MarketGroup.Produce, GardenRules.ProduceDropBp, GardenRules.ProduceFloorBp, 11000, 8000, 9000, 15000),
    };

    static MarketTable table;

    // The default set as a table (sell-back 40%).
    public static MarketTable Table => table ?? (table = new MarketTable(Rows, Groups));
}

// The rows and group rules indexed for lookup. Built once from the MarketData asset (or the defaults).
public sealed class MarketTable
{
    readonly Dictionary<string, MarketRow> rows = new Dictionary<string, MarketRow>();
    readonly Dictionary<MarketGroup, MarketGroupRule> groups = new Dictionary<MarketGroup, MarketGroupRule>();
    readonly Dictionary<string, MarketGroup> poolGroup = new Dictionary<string, MarketGroup>();
    readonly List<string> pools = new List<string>();
    readonly List<MarketRow> stock = new List<MarketRow>();
    readonly List<MarketRow> allRows = new List<MarketRow>();

    public int SellBackPercent { get; }

    // Anything wrong with the data (a duplicate item, a missing group, a pool spanning two groups). Empty for good data.
    public List<string> Problems { get; } = new List<string>();

    public IReadOnlyList<MarketRow> Rows => allRows;
    public IReadOnlyList<MarketRow> Stock => stock;
    public IReadOnlyList<string> Pools => pools;
    public IEnumerable<MarketGroupRule> Groups => groups.Values;

    public MarketTable(IEnumerable<MarketRow> rowData, IEnumerable<MarketGroupRule> groupData, int sellBackPercent = 40)
    {
        SellBackPercent = sellBackPercent;
        foreach (MarketGroupRule rule in groupData)
        {
            if (groups.ContainsKey(rule.group))
                Problems.Add("duplicate group " + rule.group);
            else
                groups[rule.group] = rule;
        }

        foreach (MarketRow source in rowData)
        {
            MarketRow row = source;
            if (string.IsNullOrEmpty(row.itemId))
            {
                Problems.Add("a row has no item id");
                continue;
            }

            if (string.IsNullOrEmpty(row.pool))
                row.pool = row.itemId;
            if (rows.ContainsKey(row.itemId))
            {
                Problems.Add("duplicate item " + row.itemId);
                continue;
            }

            if (!groups.ContainsKey(row.group))
                Problems.Add(row.itemId + " is in the missing group " + row.group);
            if (row.baseCents <= 0)
                Problems.Add(row.itemId + " has no base price");

            rows[row.itemId] = row;
            allRows.Add(row);
            if (row.kind == MarketKind.Stocked)
                stock.Add(row);

            if (SellBaseCents(row.itemId) <= 0)
                continue; // never bought from the player (arrows, rifle rounds, cordage): no sell row, so no pool

            if (poolGroup.TryGetValue(row.pool, out MarketGroup existing))
            {
                if (existing != row.group)
                    Problems.Add("pool " + row.pool + " spans " + existing + " and " + row.group);
            }
            else
            {
                poolGroup[row.pool] = row.group;
                pools.Add(row.pool);
            }
        }
    }

    public bool TryGetRow(string itemId, out MarketRow row) => rows.TryGetValue(itemId ?? "", out row);

    // What the store charges for a stocked item before the season, in cents (0: not stocked).
    public long BuyBaseCents(string itemId) =>
        TryGetRow(itemId, out MarketRow row) && row.kind == MarketKind.Stocked ? row.baseCents : 0;

    // The price one unit sells for at multiplier 1.0, in cents (0: the store doesn't buy it). A stocked item goes back at the sell-back
    // share of its BASE buy price (Money.SellBackCents), unless it is a homemade item with its own sellCents; anything else has its own base price.
    public long SellBaseCents(string itemId)
    {
        if (!TryGetRow(itemId, out MarketRow row))
            return 0;
        if (row.kind != MarketKind.Stocked)
            return row.baseCents;
        if (row.sellCents < 0)
            return 0; // sold but never bought back (SupplyRules.NotBoughtBack: Iron Bars)
        return row.sellCents > 0 ? row.sellCents : Money.SellBackCents(row.baseCents, SellBackPercent);
    }

    public string PoolOf(string itemId) => TryGetRow(itemId, out MarketRow row) ? row.pool : null;

    public bool HasPool(string pool) => pool != null && poolGroup.ContainsKey(pool);

    public bool TryGetRule(MarketGroup group, out MarketGroupRule rule) => groups.TryGetValue(group, out rule);

    static MarketGroupRule Neutral => new MarketGroupRule
    {
        floorBp = MarketRules.One, spring = MarketRules.One, summer = MarketRules.One, fall = MarketRules.One, winter = MarketRules.One,
    };

    // The rule that governs an item's selling (a neutral rule if the data is broken, so nothing crashes).
    public MarketGroupRule RuleOf(string itemId) =>
        TryGetRow(itemId, out MarketRow row) && groups.TryGetValue(row.group, out MarketGroupRule rule) ? rule : Neutral;

    public MarketGroupRule RuleOfPool(string pool) =>
        pool != null && poolGroup.TryGetValue(pool, out MarketGroup group) && groups.TryGetValue(group, out MarketGroupRule rule) ? rule : Neutral;
}
