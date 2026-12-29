using System;
using System.Collections.Generic;

// Money_System.md Phase B: the ledger and the seasonal account statement, pure and engine-free so edit-mode tests cover it. All money is
// long cents (Money); nothing here uses float or double. The ledger keeps TOTALS, not clicks: one amount per category per season. It is a
// cash-basis record: money is written when cash actually moves (a sale, a purchase, a loan payment), not when a debt is assessed; the
// statement's memo line "Owed at end" shows what was still owed. LedgerManager writes to it and closes seasons; the screen reads it.

// What money was for. Ids are saved, so they are APPEND-ONLY: never reorder or reuse one.
public enum LedgerCategory
{
    // Income: Trading Post sales, one per market group (the MarketGroup order), then goods the store sold stock back for.
    SalesWoodStone = 0,
    SalesFish = 1,
    SalesGameMeat = 2,
    SalesHides = 3,
    SalesForage = 4,
    SalesCrafted = 5,
    SalesFarm = 6,
    SalesStockedBack = 7,

    // Expenses: the land loan.
    LoanInterest = 8,
    LoanPrincipal = 9,
    LoanExtra = 10,
    LoanFees = 11,
    DownPayment = 12,

    // Expenses: Trading Post purchases by kind of goods.
    BuyTools = 13,
    BuyHuntingFishing = 14,
    BuyShelterBedding = 15,
    BuyCookingWaterFire = 16,
    BuyBuildingMaterials = 17,
    BuyOtherGoods = 18,

    // Expenses: Trading Post delivery fees (slice D1, 2026-11-27).
    DeliveryFees = 19,

    // Expenses: contractors hired (the Pole Barn's crew, slice B1a, 2026-11-27; later the well driller and the rest).
    Contractors = 20,

    // Expenses: monthly bills (the phone plan, slice P1, 2026-11-27; later internet and utilities).
    Bills = 21,
}

public static class LedgerCategories
{
    public const int Count = 22;
    public const int LastIncomeId = 7;

    public static bool IsIncome(LedgerCategory category) => (int)category <= LastIncomeId;

    public static string Name(LedgerCategory category)
    {
        switch (category)
        {
            case LedgerCategory.SalesWoodStone: return "Firewood, logs and stone";
            case LedgerCategory.SalesFish: return "Fish";
            case LedgerCategory.SalesGameMeat: return "Game meat";
            case LedgerCategory.SalesHides: return "Hides and furs";
            case LedgerCategory.SalesForage: return "Forage";
            case LedgerCategory.SalesCrafted: return "Crafted goods";
            case LedgerCategory.SalesFarm: return "Farm produce";
            case LedgerCategory.SalesStockedBack: return "Stocked goods sold back";
            case LedgerCategory.LoanInterest: return "Land payment: interest";
            case LedgerCategory.LoanPrincipal: return "Land payment: principal";
            case LedgerCategory.LoanExtra: return "Extra payment to principal";
            case LedgerCategory.LoanFees: return "Late fees";
            case LedgerCategory.DownPayment: return "Down payment";
            case LedgerCategory.BuyTools: return "Bought: tools";
            case LedgerCategory.BuyHuntingFishing: return "Bought: hunting and fishing";
            case LedgerCategory.BuyShelterBedding: return "Bought: shelter and bedding";
            case LedgerCategory.BuyCookingWaterFire: return "Bought: cooking, water, fire";
            case LedgerCategory.BuyBuildingMaterials: return "Bought: building materials";
            case LedgerCategory.DeliveryFees: return "Delivery fees";
            case LedgerCategory.Contractors: return "Contractors";
            case LedgerCategory.Bills: return "Bills";
            default: return "Bought: other goods";
        }
    }

    // The income category for a sale of an item of this market group.
    public static LedgerCategory ForSale(MarketGroup group)
    {
        switch (group)
        {
            case MarketGroup.WoodStone: return LedgerCategory.SalesWoodStone;
            case MarketGroup.Fish: return LedgerCategory.SalesFish;
            case MarketGroup.GameMeat: return LedgerCategory.SalesGameMeat;
            case MarketGroup.Hides: return LedgerCategory.SalesHides;
            case MarketGroup.Forage: return LedgerCategory.SalesForage;
            case MarketGroup.Crafted: return LedgerCategory.SalesCrafted;
            case MarketGroup.Farm: return LedgerCategory.SalesFarm;
            case MarketGroup.Ash: return LedgerCategory.SalesWoodStone; // a by-product of burnt wood; the item CSV tells it apart
            case MarketGroup.Maple: return LedgerCategory.SalesFarm;    // Syrup counts as farm produce
            case MarketGroup.Potash: return LedgerCategory.SalesWoodStone; // Lye and Potash come from burnt wood; the item CSV tells them apart
            case MarketGroup.Produce: return LedgerCategory.SalesFarm;     // garden produce (GB1) is farm income; the item CSV tells it apart
            default: return LedgerCategory.SalesStockedBack;
        }
    }

    static readonly Dictionary<string, LedgerCategory> Purchases = new Dictionary<string, LedgerCategory>
    {
        { "axe", LedgerCategory.BuyTools }, { "hammer", LedgerCategory.BuyTools }, { "knife", LedgerCategory.BuyTools }, { AxeRules.SawId, LedgerCategory.BuyTools },
        { ToolRules.StoneShovelId, LedgerCategory.BuyTools }, { ToolRules.StonePickAxeId, LedgerCategory.BuyTools }, { ToolRules.PrimitiveAxeId, LedgerCategory.BuyTools },
        { ToolRules.IronShovelId, LedgerCategory.BuyTools }, { ToolRules.IronPickAxeId, LedgerCategory.BuyTools }, { TanningVatRules.BarkSpudId, LedgerCategory.BuyTools },
        { MapleRules.SapBucketId, LedgerCategory.BuyTools }, { MapleRules.SpileId, LedgerCategory.BuyTools }, { "pouch", LedgerCategory.BuyOtherGoods },
        { "cane_pole", LedgerCategory.BuyHuntingFishing }, { "primitive_bow", LedgerCategory.BuyHuntingFishing }, { "box_trap", LedgerCategory.BuyHuntingFishing },
        { "fish_trap", LedgerCategory.BuyHuntingFishing }, { "rabbit_snare", LedgerCategory.BuyHuntingFishing },
        { "lantern", LedgerCategory.BuyCookingWaterFire }, { "torch", LedgerCategory.BuyCookingWaterFire }, { "bow_drill", LedgerCategory.BuyCookingWaterFire },
        { PotteryRules.FiredPotId, LedgerCategory.BuyCookingWaterFire }, { PotteryRules.FiredCrockId, LedgerCategory.BuyCookingWaterFire },
        { "fishing_rod", LedgerCategory.BuyHuntingFishing }, { "recurve_bow", LedgerCategory.BuyHuntingFishing },
        { "bolt_action_rifle", LedgerCategory.BuyHuntingFishing }, { "arrows", LedgerCategory.BuyHuntingFishing },
        { "rifle_rounds", LedgerCategory.BuyHuntingFishing },
        { "tent", LedgerCategory.BuyShelterBedding }, { "tarp", LedgerCategory.BuyShelterBedding },
        { "sleeping_bag", LedgerCategory.BuyShelterBedding },
        { "cooking_pot", LedgerCategory.BuyCookingWaterFire }, { "canteen", LedgerCategory.BuyCookingWaterFire },
        { "bucket", LedgerCategory.BuyCookingWaterFire }, { "flint_and_steel", LedgerCategory.BuyCookingWaterFire },
        { "lamp_oil", LedgerCategory.BuyCookingWaterFire }, { TripodRules.KettleId, LedgerCategory.BuyCookingWaterFire },
        { SaltRules.SaltId, LedgerCategory.BuyCookingWaterFire }, // salt curing (slice 4): a kitchen supply
        { "lumber", LedgerCategory.BuyBuildingMaterials }, { "cordage", LedgerCategory.BuyBuildingMaterials },
        { "weather_station", LedgerCategory.BuyOtherGoods },
        { MetalRules.IronOreId, LedgerCategory.BuyOtherGoods }, // Metalworking M1: listed on purpose (the default category), as every stocked item must be
        // Gardening GB1: the garden tools, seed, plants and potatoes.
        { GardenRules.HoeId, LedgerCategory.BuyTools }, { GardenRules.WateringCanId, LedgerCategory.BuyTools },
        { "seed_field_corn", LedgerCategory.BuyOtherGoods }, { "seed_sweet_corn", LedgerCategory.BuyOtherGoods }, { "seed_beans", LedgerCategory.BuyOtherGoods },
        { "tomato_plant", LedgerCategory.BuyOtherGoods }, { "seed_lettuce", LedgerCategory.BuyOtherGoods }, { "seed_carrots", LedgerCategory.BuyOtherGoods },
        { "seed_squash", LedgerCategory.BuyOtherGoods }, { GardenRules.RowCoverId, LedgerCategory.BuyOtherGoods }, { "seed_kale", LedgerCategory.BuyOtherGoods }, { GardenRules.PotatoesId, LedgerCategory.BuyOtherGoods },
        // Gardening GB4a: Wire Mesh for the deer fence.
        { FenceRules.WireMeshId, LedgerCategory.BuyOtherGoods },
        // Greenhouses G1: Window Sashes for the Cold Frames.
        { ColdFrameRules.SashId, LedgerCategory.BuyOtherGoods },
        { HoopHouseRules.HoopId, LedgerCategory.BuyOtherGoods },
        { HoopHouseRules.PlasticId, LedgerCategory.BuyOtherGoods },
        { GlassHouseRules.PaneId, LedgerCategory.BuyOtherGoods },
        { GreenhouseHeatRules.StoveItemId, LedgerCategory.BuyOtherGoods },
        { GreenhouseHeatRules.HeaterItemId, LedgerCategory.BuyOtherGoods },
        { GreenhouseHeatRules.TankId, LedgerCategory.BuyOtherGoods },
        { WateringRules.HoseId, LedgerCategory.BuyOtherGoods },
        { WateringRules.DripKitId, LedgerCategory.BuyOtherGoods },
        { WateringRules.HandPumpId, LedgerCategory.BuyOtherGoods },
        { WateringRules.FuelPumpId, LedgerCategory.BuyOtherGoods },
        { WateringRules.GasolineId, LedgerCategory.BuyOtherGoods },
        { VentRules.ItemId, LedgerCategory.BuyOtherGoods },
        // Power E1 (2026-11-28): the solar, battery and generator parts and the cable are what the system is built from.
        { PowerRules.PanelId, LedgerCategory.BuyBuildingMaterials }, { PowerRules.BatteryId, LedgerCategory.BuyBuildingMaterials },
        { PowerRules.InverterId, LedgerCategory.BuyBuildingMaterials }, { PowerRules.GeneratorId, LedgerCategory.BuyBuildingMaterials },
        { PowerRules.CableId, LedgerCategory.BuyBuildingMaterials },
        // Buried utilities (2026-12-27) and light fixtures (2026-12-28): what a building's wiring is built from.
        { UtilityRules.ConduitId, LedgerCategory.BuyBuildingMaterials }, { UtilityRules.SweepId, LedgerCategory.BuyBuildingMaterials },
        { UtilityRules.PanelId, LedgerCategory.BuyBuildingMaterials }, { UtilityRules.OutdoorPanelId, LedgerCategory.BuyBuildingMaterials },
        { UtilityRules.DisconnectId, LedgerCategory.BuyBuildingMaterials },
        { LightRules.CeilingId, LedgerCategory.BuyBuildingMaterials }, { LightRules.ShopId, LedgerCategory.BuyBuildingMaterials },
        { LightRules.OutdoorId, LedgerCategory.BuyBuildingMaterials }, { LightRules.SwitchId, LedgerCategory.BuyBuildingMaterials },
        { LightRules.ThreeWayId, LedgerCategory.BuyBuildingMaterials }, { LightWiring.Cable2Id, LedgerCategory.BuyBuildingMaterials }, { LightWiring.Cable3Id, LedgerCategory.BuyBuildingMaterials },
        { WaterRules.FittingsKitId, LedgerCategory.BuyBuildingMaterials },
        // Powered upgrades E2 (2026-11-28): the greenhouse gear as other goods (like the stove and heater), the plumbing as building materials.
        { PoweredRules.ControllerId, LedgerCategory.BuyOtherGoods }, { PoweredRules.HeaterId, LedgerCategory.BuyOtherGoods }, { PoweredRules.FanId, LedgerCategory.BuyOtherGoods },
        // Cordless tools E3 (2026-11-28): the tools, their packs and the charger.
        { CordlessRules.ChainsawId, LedgerCategory.BuyTools }, { CordlessRules.DriverId, LedgerCategory.BuyTools }, { CordlessRules.CircularSawId, LedgerCategory.BuyTools },
        { CordlessRules.WorkLightId, LedgerCategory.BuyTools }, { CordlessRules.PackId, LedgerCategory.BuyTools }, { CordlessRules.ChargerId, LedgerCategory.BuyTools }, { WallRackRules.ItemId, LedgerCategory.BuyTools },
        // Cabin heat H1 (2026-11-28): the stove, heaters and hearth pieces as other goods (like the greenhouse stove and heater).
        { HearthRules.StoveId, LedgerCategory.BuyOtherGoods }, { HearthRules.FireBackId, LedgerCategory.BuyOtherGoods }, { HearthRules.CraneId, LedgerCategory.BuyOtherGoods },
        { HearthRules.ScreenId, LedgerCategory.BuyOtherGoods }, { HearthRules.GrateId, LedgerCategory.BuyOtherGoods },
        { HearthRules.PropaneHeaterId, LedgerCategory.BuyOtherGoods }, { HearthRules.ElectricHeaterId, LedgerCategory.BuyOtherGoods },
        // Chickens L1a (2026-11-29): the feed as other goods, the coop kit as building materials (the birds themselves are other goods too, LivestockManager).
        { ChickenRules.FeedId, LedgerCategory.BuyOtherGoods }, { ChickenRules.KitId, LedgerCategory.BuyBuildingMaterials },
        { ChickenRules.AutoDoorId, LedgerCategory.BuyBuildingMaterials }, { ChickenRules.NettingId, LedgerCategory.BuyBuildingMaterials }, // L1c
        { ProcessingRules.PluckerId, LedgerCategory.BuyOtherGoods }, // L1d
        { GoatRules.HayId, LedgerCategory.BuyOtherGoods }, // L2a
        { RabbitRules.PelletsId, LedgerCategory.BuyOtherGoods }, // L3
        { DairyRules.RennetId, LedgerCategory.BuyOtherGoods }, { DairyRules.ChurnId, LedgerCategory.BuyOtherGoods }, // L2c
        { GoatRules.TrimmersId, LedgerCategory.BuyOtherGoods }, // L2d
        { GoatButcherRules.GambrelId, LedgerCategory.BuyOtherGoods }, // L2e
        { VetRules.VaccineId, LedgerCategory.BuyOtherGoods }, { VetRules.DewormerId, LedgerCategory.BuyOtherGoods }, // L2f
        { VetRules.WoundKitId, LedgerCategory.BuyOtherGoods }, { VetRules.MedicineId, LedgerCategory.BuyOtherGoods },
        { PoweredRules.PumpId, LedgerCategory.BuyBuildingMaterials }, { PoweredRules.PipeId, LedgerCategory.BuyBuildingMaterials }, { PoweredRules.SinkId, LedgerCategory.BuyBuildingMaterials },
        // Everything you need or can build (2026-11-27): building materials, and the rest as other goods.
        { "firewood", LedgerCategory.BuyCookingWaterFire }, { "logs", LedgerCategory.BuyBuildingMaterials }, { "stone", LedgerCategory.BuyBuildingMaterials },
        { SupplyRules.SticksId, LedgerCategory.BuyBuildingMaterials }, { SupplyRules.BranchesId, LedgerCategory.BuyBuildingMaterials },
        { SupplyRules.TallGrassId, LedgerCategory.BuyBuildingMaterials }, { SupplyRules.ClayId, LedgerCategory.BuyBuildingMaterials },
        { SupplyRules.SandId, LedgerCategory.BuyBuildingMaterials }, { DirtRules.DirtId, LedgerCategory.BuyBuildingMaterials }, { SupplyRules.WheelId, LedgerCategory.BuyBuildingMaterials },
        { SupplyRules.IronBarId, LedgerCategory.BuyBuildingMaterials }, { MetalRules.CharcoalId, LedgerCategory.BuyOtherGoods },
        { SupplyRules.TripodId, LedgerCategory.BuyCookingWaterFire }, { CompostRules.FertilizerId, LedgerCategory.BuyOtherGoods },
        { SupplyRules.TanbarkId, LedgerCategory.BuyOtherGoods }, { HideFrameRules.RawhideId, LedgerCategory.BuyOtherGoods }, { "sinew", LedgerCategory.BuyOtherGoods },
        { TanningVatRules.LeatherId, LedgerCategory.BuyOtherGoods }, { SmokeRules.BuckskinId, LedgerCategory.BuyOtherGoods }, { SmokeRules.TannedFursId, LedgerCategory.BuyOtherGoods },
        { ClothingRules.PackId, LedgerCategory.BuyOtherGoods },
        { ClothingRules.Pieces[0].itemId, LedgerCategory.BuyShelterBedding }, { ClothingRules.Pieces[1].itemId, LedgerCategory.BuyShelterBedding },
        { ClothingRules.Pieces[2].itemId, LedgerCategory.BuyShelterBedding }, { ClothingRules.Pieces[3].itemId, LedgerCategory.BuyShelterBedding },
        { ClothingRules.Pieces[4].itemId, LedgerCategory.BuyShelterBedding },
        { SmithyRules.NailsId, LedgerCategory.BuyOtherGoods }, // on the shelf since G3
        // Step ladders (2026-12-12): building gear.
        { LadderRules.Ladder6Id, LedgerCategory.BuyBuildingMaterials }, { LadderRules.Ladder8Id, LedgerCategory.BuyBuildingMaterials }, { LadderRules.Ladder10Id, LedgerCategory.BuyBuildingMaterials },
        // Furniture (2026-12-18): beds and their mattress are bedding.
        { FurnitureRules.BedRoughId, LedgerCategory.BuyShelterBedding }, { FurnitureRules.BedMattressId, LedgerCategory.BuyShelterBedding },
        { FurnitureRules.BedStoreId, LedgerCategory.BuyShelterBedding }, { FurnitureRules.StrawMattressId, LedgerCategory.BuyShelterBedding },
    };

    // The expense category for buying a stocked item; anything unlisted (a future stock item) is "other goods".
    public static LedgerCategory ForPurchase(string itemId) =>
        itemId != null && Purchases.TryGetValue(itemId, out LedgerCategory category) ? category : LedgerCategory.BuyOtherGoods;

    public static bool PurchaseIsListed(string itemId) => itemId != null && Purchases.ContainsKey(itemId);
}

// What one item sold for in one season (Trading Post sales only, stocked sell-backs included): units and cents, per item id. Saved with
// the season; the measuring export (LedgerCsv.BuildItems) reads it. The category totals above stay the statement's figures.
[Serializable]
public struct LedgerItemSale
{
    public string itemId;
    public int units;
    public long cents;
}

// One season of the ledger: the totals per category (always positive amounts; the category says whether it is income or an expense), the
// cash and loan at the start and end, and how long the ledger covers (a game started at 6:00 covers 27.75 days of its first season).
[Serializable]
public class LedgerSeason
{
    public int index;            // 0 is the first season of the game: Spring, Year 1
    public long startMinute;     // game minutes (TotalHours x 60) when the ledger began covering this season
    public long endMinute;       // game minutes it was closed at (not used while open)
    public long cashStart;
    public long cashEnd;         // closed seasons only
    public long loanEnd;         // loan balance when closed
    public long owedEnd;         // late fees and open payments still owed when closed
    public long realMillis;      // real (unscaled) milliseconds played in this season: OPTIONAL, 0 in a save from before it was recorded
    public long[] cents = new long[LedgerCategories.Count];
    public List<LedgerItemSale> items = new List<LedgerItemSale>(); // APPENDED: absent in a save from before it was recorded

    public void Normalize()
    {
        if (items == null)
            items = new List<LedgerItemSale>();
        if (cents != null && cents.Length == LedgerCategories.Count)
            return;
        var fixedUp = new long[LedgerCategories.Count];
        if (cents != null)
            Array.Copy(cents, fixedUp, Math.Min(cents.Length, fixedUp.Length));
        cents = fixedUp;
    }

    // Adds a sale to the item's row for this season (one row per item id).
    public void AddItem(string itemId, int units, long saleCents)
    {
        if (items == null)
            items = new List<LedgerItemSale>();
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].itemId != itemId)
                continue;
            LedgerItemSale row = items[i];
            row.units = (int)Math.Min(int.MaxValue, (long)row.units + units);
            row.cents = Money.Add(row.cents, saleCents);
            items[i] = row;
            return;
        }
        items.Add(new LedgerItemSale { itemId = itemId, units = units, cents = saleCents });
    }

    public long Income
    {
        get
        {
            long total = 0;
            for (int i = 0; i <= LedgerCategories.LastIncomeId; i++)
                total = Money.Add(total, cents[i]);
            return total;
        }
    }

    public long Expenses
    {
        get
        {
            long total = 0;
            for (int i = LedgerCategories.LastIncomeId + 1; i < LedgerCategories.Count; i++)
                total = Money.Add(total, cents[i]);
            return total;
        }
    }
}

// What a statement row (or a totals row) says, worked out from the ledger. Newest first in StatementRows.
public struct StatementRow
{
    public int index;            // the season, or -1 for a totals row
    public bool inProgress;      // the season is still open: its figures are so far
    public long minutes;         // how long the row covers
    public long realMillis;      // real milliseconds played in it (0: not recorded)
    public long cashStart, income, expenses, cashEnd, loanEnd, owedEnd;
    public long[] cents;         // by category
    public List<LedgerItemSale> items; // sales per item (the season's own list; null in a totals row)

    public long Net => Money.Sub(income, expenses);

    // The difference between what the ledger explains and the real cash: zero in a normal game. Debug money (F12) lands here.
    public long Other => Money.Sub(cashEnd, Money.Add(cashStart, Money.Sub(income, expenses)));
}

// How much a figure moved from the season before.
public struct LedgerChange
{
    public long cents;
    public bool hasPercent;      // false when the season before was zero
    public int basisPoints;      // 10000 = 100%
}

// The ledger in a save (player file, key "ledger"). Version 0 (no section) means no ledger: it starts at the first ProcessNow.
[Serializable]
public struct LedgerSaveData
{
    public const int CurrentVersion = 1;

    public int version;
    public int daysPerSeason;
    public bool started;
    public bool unread;
    public LedgerSeason open;
    public LedgerSeason[] closed;
}

public sealed class LedgerState
{
    readonly List<LedgerSeason> closed = new List<LedgerSeason>();

    // The calendar this ledger counts its periods with: the game's for a new ledger; a ledger made with a season length (the tests, and a save that recorded one) is uniform. The real
    // calendar's seasons are different lengths, so a period's end comes from the calendar, never from a season length times its index.
    GameCalendar calendar = CalendarRules.Current;

    // A typical season length of that calendar: exact for a uniform one, the average for the real one. Display and tests only.
    public int DaysPerSeason => calendar.DaysPerSeason;

    public GameCalendar Calendar => calendar;
    public bool Started { get; private set; }

    // A season has closed that the player has not looked at yet (the "statement ready" flag).
    public bool Unread { get; set; }

    public LedgerSeason Open { get; private set; }
    public int OpenIndex => Open != null ? Open.index : -1;
    public IReadOnlyList<LedgerSeason> Closed => closed;

    public const int MinutesPerDay = GameCalendar.MinutesPerDay;

    // --- Time ---

    // The ledger counts its time in PERIODS, a calendar function (GameCalendar.PeriodIndexOf and the rest): today a period is a season, and the statement does not care how long one is.
    // The functions without a season length use the game's calendar (CalendarRules.Current). The ones that take a length are the original form, kept: a ledger loaded from a save
    // counts with the length it was saved with, and the tests pin it.

    // The period (today, the season) a game day is in, counting from 0 (Spring, Year 1). Days before 0 count as the first one.
    public static int PeriodOf(int day) => CalendarRules.Current.PeriodIndexOf(day);

    // The season a game day is in, counting from 0 (Spring, Year 1). Days before 0 count as the first season.
    public static int SeasonOf(int day, int daysPerSeason) => GameCalendar.Of(daysPerSeason).PeriodIndexOf(day);

    public static long SeasonStartMinute(int index, int daysPerSeason) => GameCalendar.Of(daysPerSeason).PeriodStartMinute(index);

    public static long SeasonEndMinute(int index, int daysPerSeason) => GameCalendar.Of(daysPerSeason).PeriodEndMinute(index);

    public static int YearOf(int index) => CalendarRules.Current.YearOfPeriod(index);

    public static string SeasonLabel(int index) => CalendarRules.Current.PeriodLabel(index);

    // --- Starting, recording, closing ---

    public void Clear()
    {
        closed.Clear();
        Open = null;
        Started = false;
        Unread = false;
    }

    // Starts the ledger: cash at the start is openingCash (a new game's full savings, or an old save's cash when it loads), and the
    // open season is the one nowMinute is in, covered from nowMinute on.
    public void Begin(long openingCashCents, int seasonIndex, long nowMinute)
    {
        Clear();
        calendar = CalendarRules.Current;
        Started = true;
        Open = new LedgerSeason { index = Math.Max(0, seasonIndex), startMinute = nowMinute, cashStart = openingCashCents };
    }

    // The same with uniform seasons of this many days (the original form, kept for the tests and for a ledger loaded with a recorded season length).
    public void Begin(long openingCashCents, int seasonIndex, long nowMinute, int daysPerSeason)
    {
        Clear();
        calendar = GameCalendar.Of(daysPerSeason);
        Started = true;
        Open = new LedgerSeason { index = Math.Max(0, seasonIndex), startMinute = nowMinute, cashStart = openingCashCents };
    }

    // Real time played: adds milliseconds to the open season. Ignores anything not positive, or if the ledger hasn't started.
    public void AddRealMillis(long millis)
    {
        if (!Started || millis <= 0)
            return;
        Open.realMillis = Money.Add(Open.realMillis, millis);
    }

    // Adds money that moved to the open season. Ignores anything that isn't positive, or if the ledger hasn't started.
    public void Record(LedgerCategory category, long cents)
    {
        if (!Started || cents <= 0)
            return;
        int id = (int)category;
        if (id < 0 || id >= LedgerCategories.Count)
            return;
        Open.cents[id] = Money.Add(Open.cents[id], cents);
    }

    // A Trading Post sale: the category total, and the same cents and the units on the item's row, so the two always agree. The item row
    // is skipped (the category is still written) for a missing item id or no units.
    public void RecordSale(LedgerCategory category, string itemId, int units, long cents)
    {
        if (!Started || cents <= 0)
            return;
        int id = (int)category;
        if (id < 0 || id >= LedgerCategories.Count)
            return;
        Record(category, cents);
        if (!string.IsNullOrEmpty(itemId) && units > 0)
            Open.AddItem(itemId, units, cents);
    }

    // Closes every season before todaySeasonIndex, with the cash, loan balance and amount owed as they are now (a skip over several
    // seasons gives every one the same figures: nothing could change in between). Returns how many it closed.
    public int CloseThrough(int todaySeasonIndex, long cashNow, long loanBalanceNow, long owedNow)
    {
        if (!Started)
            return 0;
        int count = 0;
        while (Open.index < todaySeasonIndex)
        {
            LedgerSeason season = Open;
            season.endMinute = calendar.PeriodEndMinute(season.index);
            season.cashEnd = cashNow;
            season.loanEnd = loanBalanceNow;
            season.owedEnd = owedNow;
            closed.Add(season);
            Open = new LedgerSeason { index = season.index + 1, startMinute = season.endMinute, cashStart = cashNow };
            count++;
        }

        if (count > 0)
            Unread = true;
        return count;
    }

    // --- The statement ---

    static StatementRow RowOf(LedgerSeason season, bool inProgress, long minutes, long cashEnd, long loanEnd, long owedEnd) => new StatementRow
    {
        index = season.index,
        inProgress = inProgress,
        minutes = Math.Max(0, minutes),
        realMillis = Math.Max(0, season.realMillis),
        cashStart = season.cashStart,
        income = season.Income,
        expenses = season.Expenses,
        cashEnd = cashEnd,
        loanEnd = loanEnd,
        owedEnd = owedEnd,
        cents = season.cents,
        items = season.items,
    };

    // Every season since the start, newest first. The open season comes first, marked in progress, with the cash, loan balance and
    // amount owed now as its end figures.
    public List<StatementRow> Rows(long cashNow, long loanNow, long owedNow, long nowMinute)
    {
        var rows = new List<StatementRow>();
        if (!Started)
            return rows;
        rows.Add(RowOf(Open, true, nowMinute - Open.startMinute, cashNow, loanNow, owedNow));
        for (int i = closed.Count - 1; i >= 0; i--)
        {
            LedgerSeason s = closed[i];
            rows.Add(RowOf(s, false, s.endMinute - s.startMinute, s.cashEnd, s.loanEnd, s.owedEnd));
        }
        return rows;
    }

    // One totals row over the rows that match. Cash at the start is the oldest matching season's, and the end figures are the newest's.
    public static StatementRow Total(IList<StatementRow> newestFirst, Func<StatementRow, bool> include)
    {
        var total = new StatementRow { index = -1, cents = new long[LedgerCategories.Count] };
        bool any = false;
        for (int i = 0; i < newestFirst.Count; i++)
        {
            StatementRow row = newestFirst[i];
            if (!include(row))
                continue;
            if (!any)
            {
                total.cashEnd = row.cashEnd;
                total.loanEnd = row.loanEnd;
                total.owedEnd = row.owedEnd;
                total.inProgress = row.inProgress;
                any = true;
            }
            total.cashStart = row.cashStart; // ends as the oldest match's
            total.minutes += row.minutes;
            total.realMillis = Money.Add(total.realMillis, row.realMillis);
            total.income = Money.Add(total.income, row.income);
            total.expenses = Money.Add(total.expenses, row.expenses);
            for (int c = 0; c < LedgerCategories.Count && row.cents != null; c++)
                total.cents[c] = Money.Add(total.cents[c], row.cents[c]);
        }
        return total;
    }

    public static StatementRow ThisYear(IList<StatementRow> newestFirst, int yearOfNow) =>
        Total(newestFirst, r => YearOf(r.index) == yearOfNow);

    public static StatementRow SinceStart(IList<StatementRow> newestFirst) => Total(newestFirst, r => true);

    // Money per game day: cents over the minutes covered, in cents, half up (half away from zero for a loss). 0 when nothing is covered.
    public static long PerGameDay(long cents, long minutes)
    {
        if (minutes <= 0)
            return 0;
        long scaled = Money.Mul(Math.Abs(cents), MinutesPerDay);
        long perDay = Money.Add(scaled, minutes / 2) / minutes;
        return cents < 0 ? Money.Negate(perDay) : perDay;
    }

    // Money per real hour played: cents over the real milliseconds, in cents, half up (half away from zero for a loss). 0 when nothing is
    // recorded (use HasRealTime to tell that from a season that earned nothing).
    public static long PerRealHour(long cents, long realMillis)
    {
        if (realMillis <= 0)
            return 0;
        long scaled = Money.Mul(Math.Abs(cents), 3600000L);
        long perHour = Money.Add(scaled, realMillis / 2) / realMillis;
        return cents < 0 ? Money.Negate(perHour) : perHour;
    }

    public static bool HasRealTime(long realMillis) => realMillis > 0;

    // "42.5": real milliseconds as minutes, one decimal, half up. "-" when none was recorded.
    public static string RealMinutesText(long realMillis)
    {
        if (!HasRealTime(realMillis))
            return "-";
        long tenths = Money.Add(realMillis, 3000) / 6000;
        return $"{tenths / 10}.{tenths % 10}";
    }

    // "27.75 days": minutes as game days, two decimals.
    public static string DaysText(long minutes)
    {
        minutes = Math.Max(0, minutes);
        return $"{minutes / MinutesPerDay}.{minutes % MinutesPerDay * 100 / MinutesPerDay:00} days";
    }

    // How a figure moved from the season before: the change in cents and, when the season before was not zero, in basis points.
    public static LedgerChange ChangeFrom(long now, long before)
    {
        long delta = Money.Sub(now, before);
        var change = new LedgerChange { cents = delta };
        if (before == 0)
            return change;
        long scaled = Money.Mul(Math.Abs(delta), 10000);
        long bp = Money.Add(scaled, Math.Abs(before) / 2) / Math.Abs(before);
        change.hasPercent = true;
        change.basisPoints = (int)Math.Min(int.MaxValue, delta < 0 ? -bp : bp);
        return change;
    }

    // The statement shows a figure in red when it is below zero (an expense is shown as a negative, so it is red); zero is black.
    public static bool IsRed(long signedCents) => signedCents < 0;

    // --- Saving ---

    public LedgerSaveData Capture() => new LedgerSaveData
    {
        version = LedgerSaveData.CurrentVersion,
        daysPerSeason = calendar.HasRealMonths ? 0 : calendar.DaysPerSeason, // 0: the game's real calendar (a ledger from the old calendar saved 28)
        started = Started,
        unread = Unread,
        open = Started ? Open : null,
        closed = closed.ToArray(),
    };

    // Loads a save. A save with no ledger (version 0), or one that never started, leaves a blank ledger that starts at the next
    // ProcessNow. Amount arrays are brought to the current number of categories (a later build may add some).
    public void Restore(LedgerSaveData data)
    {
        Clear();
        if (data.version < LedgerSaveData.CurrentVersion || !data.started || data.open == null)
            return;

        calendar = data.daysPerSeason > 0 ? GameCalendar.Of(data.daysPerSeason) : CalendarRules.Current;
        Open = data.open;
        Open.Normalize();
        if (data.closed != null)
        {
            foreach (LedgerSeason season in data.closed)
            {
                if (season == null)
                    continue;
                season.Normalize();
                closed.Add(season);
            }
        }

        Started = true;
        Unread = data.unread;
    }
}
