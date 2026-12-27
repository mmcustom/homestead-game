using System.Collections.Generic;
using UnityEngine;

// Structures Slice 1, phase A (Structures_Slice1_Dry_And_Clean.md): the Well and the Outhouse. This component holds every tunable
// (first-pass numbers, Claude, not yet confirmed) and the rules that are not about drawing or interacting (PlacedStructure does
// those): where each may stand (the pure Setbacks class plus the scene's water, creek and ground), the Well's hourly supply and
// flood contamination, the Outhouse's pit and the "sanitary homestead" effect on illness and sleep. Piles and their saved fields
// live in WoodManager (WoodPileState.litres, contaminatedHours, digProgress, builtDay); nothing here is saved itself.
// Creates itself at startup.
public class WellsAndOuthouses : MonoBehaviour
{
    public static WellsAndOuthouses Instance { get; private set; }

    [Header("Setbacks (metres; Ohio's distances turned into game metres)")]
    [Tooltip("A pit privy this far from the creek, a pond or the spring (measured to the water's edge).")]
    public float setbackPrivyFromWaterMetres = 30f;
    public float setbackPrivyFromWellMetres = 30f;
    public float setbackPrivyFromBuildingMetres = 7.5f;
    public float setbackWellFromBuildingMetres = 3f;
    [Tooltip("Used once animal pens exist; nothing places one yet.")]
    public float setbackWellFromPenMetres = 15f;
    [Tooltip("A well must stand higher than any outhouse within this distance, and an outhouse lower than any well.")]
    public float setbackUpgradientRangeMetres = 60f;
    [Tooltip("Ground lower than the average of a ring around it by this much is a hollow: no well there.")]
    public float setbackHollowDepthMetres = 0.5f;
    public float setbackHollowRingMetres = 6f;
    [Tooltip("Ground this close to the creek channel's edge (metres) ...")]
    public float floodplainBandMetres = 25f;
    [Tooltip("... and no higher than the creek's surface plus this (metres) is floodplain: no well or outhouse.")]
    public float floodplainRiseMetres = 1.5f;

    [Header("Well: building (a staged site)")]
    [Tooltip("Medium-depth wells and wells from before depth existed: shovel blows to dig the shaft (one about every 0.9 s, real time only; the clock is not advanced). Shallow and Deep wells take their own (WellWaterRules.Defaults).")]
    public int wellDigBlows = 40;
    [Tooltip("Medium-depth and old wells: Stone for the lining, delivered over trips (5 Stone is 25 kg).")]
    public int wellLiningStone = 10;
    [Tooltip("Cap and windlass.")]
    public int wellCapLogs = 2;
    public int wellCapBranches = 4;

    [Header("Well: supply and water (Medium-depth and old wells; Shallow and Deep take WellWaterRules.Defaults)")]
    public int wellBufferLitres = 150;
    public float wellRecoveryLitresPerHour = 6f;
    [Tooltip("Recovery during a drought (the weather's own drought flag).")]
    public float wellDroughtRecoveryLitresPerHour = 3f;
    [Tooltip("Quality when clear of every setback, and when a privy or pen is too close or uphill.")]
    public WaterQuality wellCleanQuality = WaterQuality.Good;
    public WaterQuality wellFouledQuality = WaterQuality.Questionable;
    [Tooltip("After a flash flood reaches the well its water is Unsafe for this many game hours.")]
    public float wellContaminatedHours = 48f;
    [Tooltip("A flash flood reaches a well within this distance (metres) of the creek channel's edge.")]
    public float wellFloodReachMetres = 40f;
    [Tooltip("Drinking from the well on the spot: litres taken and Hydration given.")]
    public int wellLitresPerDrink = 1;
    public float wellHydrationPerDrink = 20f;

    [Header("Outhouse")]
    public int outhouseLogs = 2;
    public int outhouseBranches = 6;
    public int outhouseTallGrass = 3;
    [Tooltip("In-game days until the pit is full.")]
    public int outhousePitFillDays = 28;
    [Tooltip("Digging a new pit moves the shack this far to the side (metres).")]
    public float outhouseMoveMetres = 2f;
    [Tooltip("Shovel blows (one about every 0.9 s, real time only, each costing the usual swing stamina) to dig a new pit once it is full.")]
    public int outhousePitDigBlows = 10;

    [Header("Wood Shed and wet or dry wood (phase B; first-pass tuning, not confirmed)")]
    [Tooltip("Cost of a Wood Shed (2 Logs + 8 Branches is 24 kg, so it is a staged site). It holds as much as a Wood Pile, which has no limit.")]
    public int woodShedLogs = 2;
    public int woodShedBranches = 8;
    [Tooltip("The shed stands at least this far (metres) from a Small Cabin.")]
    public float setbackShedFromBuildingMetres = 3f;
    [Tooltip("In-game days a wet batch of wood takes to dry (28: about 14 real hours; it is plain days, not a calendar season, which is now about three times as long). Wood in an open Wood Pile is re-wetted by every hour of rain or snow.")]
    [Min(1)] public int seasoningDays = 28;
    [Tooltip("Wet wood burns this fraction of its normal time (about 30 percent of the heat goes into driving off the water).")]
    [Range(0.1f, 1f)] public float wetBurnFraction = 0.7f;

    [Header("Covered Outdoor Kitchen (phase C; first-pass tuning, not confirmed)")]
    [Tooltip("Stage 1, the hearth (4 Stone + 2 Clay is 27 kg, so a staged site): Stone first, then Clay.")]
    public int kitchenStone = 4;
    public int kitchenClay = 2;
    [Tooltip("Stage 2, the roof (2 Logs + 6 Branches + 4 Tall Grass is about 22 kg): delivered once the hearth is built.")]
    public int kitchenLogs = 2;
    public int kitchenBranches = 6;
    public int kitchenTallGrass = 4;
    [Tooltip("The roof's edge keeps this far (metres) clear of any other structure, and of any tree trunk (fire safety).")]
    public float setbackKitchenFromStructureMetres = 3f;
    public float setbackKitchenFromTreeMetres = 3f;
    [Tooltip("The roof's reach from its centre (its corner), so those gaps are measured from its edge.")]
    public float kitchenRoofRadiusMetres = 2.3f;
    [Tooltip("A sheltered meal (eaten under the kitchen roof): Health recovers this much faster (0.25 is 25 percent) for this many game hours. There is no Morale stat yet.")]
    public float shelteredMealRecoveryBonus = 0.25f;
    public float shelteredMealHours = 4f;

    [Header("Sanitary homestead")]
    [Tooltip("A working (not full) outhouse within this distance (metres) of where the player sleeps makes the homestead sanitary.")]
    public float sanitaryRadiusMetres = 60f;
    [Tooltip("Multiplies the chance of falling ill from water and food: sanitary, and not.")]
    public float sanitaryIllnessMultiplier = 0.85f;
    public float unsanitaryIllnessMultiplier = 1f;
    [Tooltip("Added to the Health recovery multiplier while sleeping in a sanitary homestead.")]
    public float sanitarySleepRecoveryBonus = 0.15f;

    readonly Dictionary<int, float> recoveryCarry = new Dictionary<int, float>();
    bool linked;
    TimeManager linkedTime;
    WaterSource water;
    float nextWaterSearch;
    bool hasSleepPlace;
    Vector3 lastSleepPlace;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (Instance != null)
            return;
        var go = new GameObject("Wells And Outhouses");
        go.hideFlags = HideFlags.DontSave;
        DontDestroyOnLoad(go);
        go.AddComponent<WellsAndOuthouses>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        if (!linked && Instance == this && TimeManager.Instance != null)
        {
            linkedTime = TimeManager.Instance;
            linkedTime.HourChanged += OnHour;
            linked = true;
        }
    }

    void OnDestroy()
    {
        if (Instance != this)
            return;
        if (linked && linkedTime != null)
            linkedTime.HourChanged -= OnHour;
        Instance = null;
    }

    // --- The Hammer (Mike's rule: the Build screen is permanent and the Hammer does the construction; the Craft tab never needs it) ---
    // Free without the Hammer: the ghost, placing a staged site, delivering materials, taking materials back. The Hammer: the click
    // that builds a single-step structure (WoodManager.NeedsHammerToBuild), finishing a staged site (pounding it with the Hammer at the site,
    // like the Small Cabin), taking an empty site down, and Dismantle. The Shovel does the digging (the shaft, a new pit).

    public const string EquipHammerToBuild = "Equip the Hammer to build.";

    // --- Staged sites: one mechanism for every build too heavy to carry in a single trip ---
    // Mike (2026-10-19): a build whose materials weigh more than about 15 kg is a staged site, like the Small Cabin: placed free,
    // stocked over any number of trips (R; E takes it back), finished by pounding with the Hammer at the site. The
    // Well Site and the Outhouse Site use this; the Wood Shed and the Kitchen (phases B and C) are meant to join by adding a row to
    // the four data methods below (FinishedKind, FinishedCost, DeliveryOrder, RequiresDig) and a PileKind.

    [Header("Staged sites")]
    [Tooltip("A build whose materials weigh more than this (kg) is a staged site rather than one trip (first-pass tuning, not confirmed).")]
    public float stagedSiteWeightKg = 15f;

    // Mike (2026-10-19, later): the Water Barrel (24 kg), Rain Barrel (26 kg) and Food Cache (20 kg) are staged too. Their finished
    // forms are WoodPiles (storage); a completed site is respawned as one (WoodManager.Respawn) at the same place and facing.
    public static bool IsStagedSite(PileKind kind)
    {
        switch (kind)
        {
            case PileKind.WellSite:
            case PileKind.OuthouseSite:
            case PileKind.WaterBarrelSite:
            case PileKind.RainBarrelSite:
            case PileKind.FoodCacheSite:
            case PileKind.WoodShedSite:
            case PileKind.LeachHopperSite:
            case PileKind.HandCartSite:
            case PileKind.WorkshopSite:
            case PileKind.PotterSite:
            case PileKind.KilnSite:
            case PileKind.CharcoalPitSite:
            case PileKind.BloomerySite:
            case PileKind.SmithySite:
            case PileKind.SmokehouseSite:
            case PileKind.RootCellarSite:
            case PileKind.SawPitSite:
            case PileKind.SawmillSite:
            case PileKind.TanningVatSite:
            case PileKind.RaisedBedSite:
            case PileKind.HoopHouseSiteSmall:
            case PileKind.HoopHouseSiteMedium:
            case PileKind.HoopHouseSiteLarge:
            case PileKind.GlassHouseSiteSmall:
            case PileKind.GlassHouseSiteMedium:
            case PileKind.GlassHouseSiteLarge:
            case PileKind.KitchenSite:
            case PileKind.KitchenRoofSite:
            case PileKind.PoleBarnSiteSmall:
            case PileKind.PoleBarnSiteMedium:
            case PileKind.PoleBarnSiteLarge:
            case PileKind.ChickenCoopSite:      // the Chicken Coop (L1a), from materials or from the kit
            case PileKind.ChickenCoopKitSite:
            case PileKind.GoatShedSite:         // the Goat Shed (L2a)
            case PileKind.RabbitrySite:         // the Rabbitry (L3)
                return true;
            default:
                return false;
        }
    }

    // The structure a site turns into.
    public static PileKind FinishedKind(PileKind site)
    {
        switch (site)
        {
            case PileKind.OuthouseSite: return PileKind.Outhouse;
            case PileKind.WaterBarrelSite: return PileKind.WaterBarrel;
            case PileKind.RainBarrelSite: return PileKind.RainBarrel;
            case PileKind.FoodCacheSite: return PileKind.FoodCache;
            case PileKind.WoodShedSite: return PileKind.WoodShed;
            case PileKind.LeachHopperSite: return PileKind.LeachHopper;
            case PileKind.HandCartSite: return PileKind.HandCart;
            case PileKind.WorkshopSite: return PileKind.Workshop;
            case PileKind.PotterSite: return PileKind.PotterShed;
            case PileKind.KilnSite: return PileKind.Kiln;
            case PileKind.CharcoalPitSite: return PileKind.CharcoalPit;
            case PileKind.BloomerySite: return PileKind.Bloomery;
            case PileKind.SmithySite: return PileKind.Smithy;
            case PileKind.SmokehouseSite: return PileKind.Smokehouse;
            case PileKind.RootCellarSite: return PileKind.RootCellar;
            case PileKind.SawPitSite: return PileKind.SawPit;
            case PileKind.SawmillSite: return PileKind.Sawmill;
            case PileKind.TanningVatSite: return PileKind.TanningVat;
            case PileKind.RaisedBedSite: return PileKind.GardenBed; // a Garden Bed with the Raised flag, its frame still to fill (FinishSite)
            case PileKind.HoopHouseSiteSmall: return PileKind.HoopHouseSmall;   // Hoop Houses (Greenhouses G2)
            case PileKind.HoopHouseSiteMedium: return PileKind.HoopHouseMedium;
            case PileKind.HoopHouseSiteLarge: return PileKind.HoopHouseLarge;
            case PileKind.GlassHouseSiteSmall: return PileKind.GlassHouseSmall;   // Glass Greenhouses (Greenhouses G3)
            case PileKind.GlassHouseSiteMedium: return PileKind.GlassHouseMedium;
            case PileKind.GlassHouseSiteLarge: return PileKind.GlassHouseLarge;
            case PileKind.KitchenSite: return PileKind.KitchenRoofSite;
            case PileKind.KitchenRoofSite: return PileKind.Kitchen;
            case PileKind.PoleBarnSiteSmall: return PileKind.PoleBarnSmall;   // the Pole Barn (B1a)
            case PileKind.PoleBarnSiteMedium: return PileKind.PoleBarnMedium;
            case PileKind.PoleBarnSiteLarge: return PileKind.PoleBarnLarge;
            case PileKind.ChickenCoopSite:
            case PileKind.ChickenCoopKitSite: return PileKind.ChickenCoop;   // L1a
            case PileKind.GoatShedSite: return PileKind.GoatShed;            // L2a
            case PileKind.RabbitrySite: return PileKind.Rabbitry;            // L3
            default: return PileKind.Well;
        }
    }

    // The structure a site finally becomes, through every stage (the Covered Kitchen's hearth site passes through a roof site first).
    public static PileKind FinalKind(PileKind site)
    {
        PileKind kind = site;
        for (int guard = 0; guard < 4 && IsStagedSite(kind); guard++)
            kind = FinishedKind(kind);
        return kind;
    }

    // What the finished structure takes in total, delivered to the site over trips. The storage kinds read WoodManager's own costs
    // (the same ones Dismantle halves), falling back to the defaults when it isn't running (Edit Mode tests).
    public static WoodStack[] FinishedCost(PileKind site)
    {
        switch (site)
        {
            case PileKind.OuthouseSite: return OuthouseCost();
            case PileKind.WaterBarrelSite: return Stored(PileKind.WaterBarrel, (WoodManager.LogsId, 3));
            case PileKind.RainBarrelSite: return Stored(PileKind.RainBarrel, (WoodManager.LogsId, 3), (WoodManager.BranchesId, 2));
            case PileKind.FoodCacheSite: return Stored(PileKind.FoodCache, (WoodManager.LogsId, 2), (WoodManager.BranchesId, 4));
            case PileKind.WoodShedSite: return WoodShedCost();
            case PileKind.LeachHopperSite: return LeachHopperCost();
            case PileKind.HandCartSite: return HandCartCost();
            case PileKind.WorkshopSite: return WorkshopCost();
            case PileKind.PotterSite: return PotterCost();
            case PileKind.KilnSite: return KilnCost();
            case PileKind.CharcoalPitSite: return CharcoalPitCost();
            case PileKind.BloomerySite: return BloomeryCost();
            case PileKind.SmithySite: return SmithyCost();
            case PileKind.SmokehouseSite: return SmokehouseCost();
            case PileKind.RootCellarSite: return RootCellarCost();
            case PileKind.SawPitSite: return SawPitCost();
            case PileKind.SawmillSite: return SawmillCost();
            case PileKind.TanningVatSite: return TanningVatCost();
            case PileKind.RaisedBedSite: return new[] { new WoodStack { itemId = SawPitRules.LumberId, count = GardenRules.RaisedBedLumber } };
            case PileKind.HoopHouseSiteSmall:
            case PileKind.HoopHouseSiteMedium:
            case PileKind.HoopHouseSiteLarge: return WoodManager.HoopHouseCost(WoodManager.HoopSizeOf(site));
            case PileKind.GlassHouseSiteSmall:
            case PileKind.GlassHouseSiteMedium:
            case PileKind.GlassHouseSiteLarge: return WoodManager.GlassHouseCost(WoodManager.GlassSizeOf(site));
            case PileKind.KitchenSite: return KitchenHearthCost();
            case PileKind.KitchenRoofSite: return KitchenRoofCost();
            case PileKind.PoleBarnSiteSmall:
            case PileKind.PoleBarnSiteMedium:
            case PileKind.PoleBarnSiteLarge: return WoodManager.BarnKit(WoodManager.BarnSizeOf(site));
            case PileKind.ChickenCoopSite: return ChickenCoopCost();
            case PileKind.ChickenCoopKitSite: return ChickenCoopKitCost();
            case PileKind.GoatShedSite: return GoatShedCost();
            case PileKind.RabbitrySite: return RabbitryCost();
            default: return WellCost();
        }
    }

    // What this one site takes in total: its kind's cost, except a Well's Stone lining, which is its own depth's (WellNumbers).
    // A Root Cellar Site already being hammered (stocked under the cost before the Dirt, terrain digging 2026-12-24) is not asked for Dirt.
    public static WoodStack[] FinishedCostFor(WoodPileState site) =>
        site.kind == PileKind.WellSite || site.kind == PileKind.Well ? WellCostFor(site)
        : site.kind == PileKind.RootCellarSite && !RootCellarRules.DirtRequired(site.buildProgress) ? System.Array.FindAll(RootCellarCost(), c => c.itemId != RootCellarRules.DirtId)
        : FinishedCost(site.kind);

    static WoodStack[] Stored(PileKind finished, params (string id, int count)[] fallback)
    {
        if (WoodManager.Instance != null)
            return WoodManager.Instance.CostOf(finished);
        var cost = new WoodStack[fallback.Length];
        for (int i = 0; i < fallback.Length; i++)
            cost[i] = new WoodStack { itemId = fallback[i].id, count = fallback[i].count };
        return cost;
    }

    // A stage that must be done before anything is delivered (the Well's shaft, dug with the Shovel; the Outhouse has none).
    public static bool RequiresDig(PileKind site) => site == PileKind.WellSite || site == PileKind.RootCellarSite || site == PileKind.SawPitSite || site == PileKind.TanningVatSite;

    // The order materials are taken in: a group opens once every earlier group is full. The Well lines the shaft with Stone before
    // the cap timber is taken; the Outhouse's materials go in any order.
    public static string[][] DeliveryOrder(PileKind site)
    {
        if (site == PileKind.OuthouseSite)
            return new[] { new[] { WoodManager.LogsId, WoodManager.BranchesId, WoodManager.TallGrassId } };
        if (site == PileKind.WaterBarrelSite)
            return new[] { new[] { WoodManager.LogsId } };
        if (site == PileKind.KitchenSite)
            return new[] { new[] { WoodManager.StoneId }, new[] { WoodManager.ClayId } }; // the Stone first, then the Clay
        if (site == PileKind.KilnSite)
            return new[] { new[] { WoodManager.StoneId }, new[] { WoodManager.ClayId } }; // the Stone first, then the Clay, as for the Kitchen's hearth
        if (site == PileKind.KitchenRoofSite)
            return new[] { new[] { WoodManager.LogsId, WoodManager.BranchesId, WoodManager.TallGrassId } };
        if (site == PileKind.CharcoalPitSite)
            return new[] { new[] { CharcoalRules.ClayId, CharcoalRules.TallGrassId } }; // the Clay and the Tall Grass in any order
        if (site == PileKind.BloomerySite)
            return new[] { new[] { BloomeryRules.StoneId, BloomeryRules.ClayId } }; // the Stone and the Clay in any order
        if (site == PileKind.SmokehouseSite)
            return new[] { new[] { SmokeRules.StoneId, SmokeRules.ClayId, SmokeRules.LogsId, SmokeRules.LumberId } }; // all four, in any order (Mike, 2026-11-23: the Lumber was refused before the Stone and Clay)
        if (site == PileKind.SawPitSite)
            return new[] { new[] { SawPitRules.LogsId, SawPitRules.BranchesId } }; // both, in any order, once the trench is dug
        if (site == PileKind.SawmillSite)
            return new[] { new[] { SawmillRules.LogsId, SawmillRules.LumberId, SawmillRules.IronBarId, SawmillRules.CordageId, SawmillRules.StoneId } }; // all five, in any order
        if (site == PileKind.TanningVatSite)
            return new[] { new[] { TanningVatRules.LogsId, TanningVatRules.ClayId } }; // both, in any order, once the pit is dug
        if (site == PileKind.RaisedBedSite)
            return new[] { new[] { SawPitRules.LumberId } };
        if (site == PileKind.ChickenCoopSite)
            return new[] { new[] { ChickenRules.LumberId, ChickenRules.LogsId, ChickenRules.MeshId, ChickenRules.NailsId } }; // all four, in any order (L1a)
        if (site == PileKind.ChickenCoopKitSite)
            return new[] { new[] { ChickenRules.KitId } };
        if (site == PileKind.GoatShedSite)
            return new[] { new[] { GoatRules.LumberId, GoatRules.LogsId, GoatRules.NailsId } }; // all three, in any order (L2a)
        if (site == PileKind.RabbitrySite)
            return new[] { new[] { RabbitRules.LumberId, RabbitRules.LogsId, RabbitRules.MeshId, RabbitRules.NailsId } }; // all four, in any order (L3)
        if (WoodManager.IsBarnSite(site))
            return new[] { new[] { BarnRules.PostId }, new[] { BarnRules.TrussId }, new[] { BarnRules.SheetId } }; // the posts, then the trusses, then the sheets
        if (WoodManager.IsHoopSite(site))
            return new[] { new[] { HoopHouseRules.LumberId, HoopHouseRules.HoopId, HoopHouseRules.PlasticId, HoopHouseRules.CordageId } }; // all four, in any order
        if (WoodManager.IsGlassSite(site))
            return new[] { new[] { GlassHouseRules.LumberId, GlassHouseRules.StoneId, GlassHouseRules.PaneId, GlassHouseRules.NailsId } }; // all four, in any order
        if (site == PileKind.RootCellarSite)
            return new[] { new[] { RootCellarRules.StoneId, RootCellarRules.LogsId, RootCellarRules.LumberId, RootCellarRules.DirtId } }; // all four, in any order, once it is dug
        if (site == PileKind.SmithySite)
            return new[] { new[] { SmithyRules.StoneId, SmithyRules.ClayId, SmithyRules.LogsId, SmithyRules.BranchesId, SmithyRules.TallGrassId } }; // all five, in any order
        if (site == PileKind.LeachHopperSite)
            return new[] { new[] { WoodManager.LogsId, WoodManager.TallGrassId } };
        if (site == PileKind.HandCartSite)
            return new[] { new[] { CartRules.WheelId, WoodManager.LogsId, WoodManager.BranchesId, "cordage" } };
        if (site == PileKind.PotterSite)
            return new[] { new[] { WoodManager.LogsId, WoodManager.BranchesId, WoodManager.TallGrassId, PotteryRules.CordageId } };
        if (site == PileKind.WorkshopSite)
            return new[] { new[] { WoodManager.LogsId, WoodManager.BranchesId, WoodManager.TallGrassId, WorkshopRules.CordageId } };
        if (site == PileKind.RainBarrelSite || site == PileKind.FoodCacheSite || site == PileKind.WoodShedSite)
            return new[] { new[] { WoodManager.LogsId, WoodManager.BranchesId } };
        return new[] { new[] { WoodManager.StoneId }, new[] { WoodManager.LogsId, WoodManager.BranchesId } };
    }

    // Every material a site takes, in delivery order.
    public static List<string> DeliveryIds(PileKind site)
    {
        var ids = new List<string>();
        foreach (string[] group in DeliveryOrder(site))
            ids.AddRange(group);
        return ids;
    }

    public static int NeedOf(PileKind site, string itemId)
    {
        foreach (WoodStack c in FinishedCost(site))
            if (c.itemId == itemId)
                return c.count;
        return 0;
    }

    // The same for one site, so a Well asks for the Stone its own depth needs.
    public static int NeedOf(WoodPileState site, string itemId)
    {
        foreach (WoodStack c in FinishedCostFor(site))
            if (c.itemId == itemId)
                return c.count;
        return 0;
    }

    // Total weight of a list of materials (kg), from the item assets.
    public static float WeightKg(IEnumerable<WoodStack> cost)
    {
        float total = 0f;
        foreach (WoodStack c in cost)
        {
            ItemDefinition item = ItemDatabase.Get(c.itemId);
            if (item != null)
                total += item.WeightKg * c.count;
        }
        return total;
    }

    // Whether a build of this cost is too heavy to carry in one go and so is a staged site (strictly more than the cutoff).
    public static bool NeedsStaging(IEnumerable<WoodStack> cost)
    {
        float cutoff = Instance != null ? Instance.stagedSiteWeightKg : 15f;
        return WeightKg(cost) > cutoff;
    }


    // What a site still lacks: "the shaft dug (Shovel)", then "5 Stone", then "2 Logs, 4 Branches". Null when it is fully stocked.
    public static string SiteNeeds(WoodPileState site)
    {
        // A Pole Barn's site (B1a) needs only the parts of the stages done and the one in hand.
        if (WoodManager.IsBarnSite(site.kind))
        {
            BarnRules.Size size = WoodManager.BarnSizeOf(site.kind);
            var missing = new List<string>();
            for (int stage = 0; stage <= Mathf.Clamp(site.jobCount, 0, BarnRules.Stages - 1); stage++)
            {
                string part = BarnRules.StageParts[stage];
                int short_ = BarnRules.StageCount(size, stage) - site.Count(part);
                if (short_ > 0)
                    missing.Add($"{short_} {ItemDatabase.Get(part)?.DisplayName ?? part}");
            }
            return missing.Count == 0 ? null : string.Join(", ", missing) + " (order the kit at the Trading Post)";
        }
        if (RequiresDig(site.kind) && site.digProgress < 1f)
            return "the shaft dug (Shovel)";
        var parts = new List<string>();
        foreach (WoodStack c in FinishedCostFor(site))
        {
            int missing = c.count - site.Count(c.itemId);
            if (missing > 0)
                parts.Add($"{missing} {ItemDatabase.Get(c.itemId)?.DisplayName ?? c.itemId}");
        }
        return parts.Count == 0 ? null : string.Join(", ", parts);
    }

    // What a site takes now: nothing until a required dig is done, then each material up to what the structure needs, group by group
    // (partial deliveries are fine, over-delivery is refused).
    public static bool SiteAccepts(WoodPileState site, string itemId)
    {
        if (site.jobItem == BarnRules.CrewMarker)
            return false; // the crew has it (B1a)
        if (RequiresDig(site.kind) && site.digProgress < 1f)
            return false;
        bool earlierFull = true;
        foreach (string[] group in DeliveryOrder(site.kind))
        {
            if (System.Array.IndexOf(group, itemId) >= 0)
                return earlierFull && site.Count(itemId) < NeedOf(site, itemId);
            foreach (string id in group)
                if (site.Count(id) < NeedOf(site, id))
                    earlierFull = false;
        }
        return false;
    }

    // Dug (if it needs digging) and stocked.
    public static bool SiteComplete(WoodPileState site) => SiteNeeds(site) == null;

    // --- Pounding with the Hammer (Mike, 2026-10-19: no "Complete" button; equip the Hammer at a fully stocked site and hold click) ---
    // Each blow advances the site's buildProgress (saved on the site), the way the Shovel's blows advance the Well shaft (DigBlow);
    // blows take real time only (no clock jump); at 1 the site becomes the finished structure in place. Once it has begun the delivered materials are locked in.

    [Header("Pounding with the Hammer (first-pass tuning, not confirmed)")]
    [Tooltip("Hammer blows (one about every 0.9 s) to finish each stocked site; heavier structures take more.")]
    public int wellBuildBlows = 30;
    public int outhouseBuildBlows = 20;
    public int waterBarrelBuildBlows = 15;
    public int rainBarrelBuildBlows = 16;
    public int foodCacheBuildBlows = 12;
    public int woodShedBuildBlows = 25;
    [Tooltip("Covered Outdoor Kitchen: the hearth stage and the roof stage are each pounded in turn.")]
    public int kitchenHearthBuildBlows = 15;
    public int kitchenRoofBuildBlows = 30;

    [Header("Kitchen add-ons, batch 1 (first-pass costs, Claude's, not confirmed; each is a single-step build under the staged line)")]
    [Tooltip("Kitchen-Countertop: 1 Log + 4 Branches (12 kg).")]
    public int countertopLogs = 1;
    public int countertopBranches = 4;
    [Tooltip("Kitchen-Shelves: 10 Branches + 6 Sticks (10.6 kg).")]
    public int shelvingBranches = 10;
    public int shelvingSticks = 6;
    [Tooltip("Kitchen-Grill: 2 Stone + 1 Clay (13.5 kg).")]
    public int grillStone = 2;
    public int grillClay = 1;
    [Tooltip("Kitchen-Sink: 1 Log + 1 Clay + 2 Branches (13.5 kg).")]
    public int slopSinkLogs = 1;
    public int slopSinkClay = 1;
    public int slopSinkBranches = 2;
    [Tooltip("Litres the Kitchen-Sink holds, of any quality (WoodManager.CapacityOf).")]
    [Min(1)] public int slopSinkLitres = 20;
    public int cabinBuildBlows = 60;

    public int BuildBlows(PileKind site)
    {
        switch (site)
        {
            case PileKind.OuthouseSite: return outhouseBuildBlows;
            case PileKind.WaterBarrelSite: return waterBarrelBuildBlows;
            case PileKind.RainBarrelSite: return rainBarrelBuildBlows;
            case PileKind.FoodCacheSite: return foodCacheBuildBlows;
            case PileKind.WoodShedSite: return woodShedBuildBlows;
            case PileKind.LeachHopperSite: return PotashRules.HopperBuildBlows;
            case PileKind.HandCartSite: return CartRules.BuildBlows;
            case PileKind.WorkshopSite: return WorkshopRules.BuildBlows;
            case PileKind.PotterSite: return PotteryRules.BuildBlows;
            case PileKind.KilnSite: return PotteryRules.KilnBuildBlows;
            case PileKind.CharcoalPitSite: return CharcoalRules.BuildBlows;
            case PileKind.BloomerySite: return BloomeryRules.BuildBlows;
            case PileKind.SmithySite: return SmithyRules.BuildBlows;
            case PileKind.SmokehouseSite: return SmokeRules.BuildBlows;
            case PileKind.RootCellarSite: return RootCellarRules.BuildBlows;
            case PileKind.SawPitSite: return SawPitRules.BuildBlows;
            case PileKind.SawmillSite: return SawmillRules.BuildBlows;
            case PileKind.TanningVatSite: return TanningVatRules.BuildBlows;
            case PileKind.RaisedBedSite: return GardenRules.RaisedBedBuildBlows;
            case PileKind.HoopHouseSiteSmall:
            case PileKind.HoopHouseSiteMedium:
            case PileKind.HoopHouseSiteLarge: return HoopHouseRules.BuildBlows(WoodManager.HoopSizeOf(site));
            case PileKind.GlassHouseSiteSmall:
            case PileKind.GlassHouseSiteMedium:
            case PileKind.GlassHouseSiteLarge: return GlassHouseRules.BuildBlows(WoodManager.GlassSizeOf(site));
            case PileKind.KitchenSite: return kitchenHearthBuildBlows;
            case PileKind.KitchenRoofSite: return kitchenRoofBuildBlows;
            case PileKind.CabinSite: return cabinBuildBlows;
            case PileKind.ChickenCoopSite: return ChickenRules.BuildBlows;
            case PileKind.ChickenCoopKitSite: return ChickenRules.KitBlows;   // the kit's panels screw together
            case PileKind.GoatShedSite: return GoatRules.BuildBlows;          // L2a
            case PileKind.RabbitrySite: return RabbitRules.BuildBlows;        // L3
            default: return wellBuildBlows;
        }
    }

    // The progress after one blow (pure): efficiency / blows of the whole, capped at 1.
    public static float AdvanceBuild(float progress, float efficiency, int blows) =>
        Mathf.Min(1f, progress + efficiency / Mathf.Max(1, blows));

    // True once the Hammer has begun on the site: its materials are built in and E no longer takes them back.
    public static bool MaterialsLocked(WoodPileState site) =>
        site.buildProgress > 0f || (WoodManager.IsBarnSite(site.kind) && (site.jobCount > 0 || site.jobItem == BarnRules.CrewMarker));

    // The message for the blow that finishes a stage or the whole site: a Pole Barn's first two stages say what comes next (B1a).
    public static string FinishedMessageFor(WoodPileState site) =>
        WoodManager.IsBarnSite(site.kind) && site.jobCount < BarnRules.Stages - 1 ? BarnRules.StageDone(site.jobCount) : FinishedMessage(site.kind);

    // One Hammer blow on a fully stocked site. Returns true on the blow that finishes it (the caller then completes it).
    public bool BuildBlow(WoodPileState site, float efficiency)
    {
        site.buildProgress = AdvanceBuild(site.buildProgress, efficiency,
            WoodManager.IsBarnSite(site.kind) ? BarnRules.StageBlows(WoodManager.BarnSizeOf(site.kind), Mathf.Clamp(site.jobCount, 0, BarnRules.Stages - 1)) : BuildBlows(site.kind));
        return site.buildProgress >= 1f;
    }

    // What the player is told when a site is finished.
    public static string FinishedMessage(PileKind site)
    {
        if (site == PileKind.KitchenSite)
            return "Hearth built - now deliver the roof: " + KitchenRoofText() + ".";
        string name = WoodManager.PileName(FinishedKind(site));
        if (site == PileKind.LeachHopperSite)
            return KnowHowRules.HopperBuilt;
        if (site == PileKind.HandCartSite)
            return "Hand Cart built. Load it with R or E - it holds up to 100 kg of Logs, Branches, Firewood, Stone, Clay and Tall Grass.";
        if (site == PileKind.WorkshopSite)
            return WorkshopRules.BuiltMessage;
        if (site == PileKind.PotterSite)
            return PotteryRules.BuiltMessage;
        if (site == PileKind.KilnSite)
            return PotteryRules.KilnBuiltMessage;
        if (site == PileKind.CharcoalPitSite)
            return CharcoalRules.BuiltMessage;
        if (site == PileKind.BloomerySite)
            return BloomeryRules.BuiltMessage;
        if (site == PileKind.SmithySite)
            return SmithyRules.BuiltMessage;
        if (site == PileKind.SmokehouseSite)
            return SmokeRules.BuiltMessage;
        if (site == PileKind.RootCellarSite)
            return RootCellarRules.BuiltMessage;
        if (site == PileKind.SawPitSite)
            return SawPitRules.BuiltMessage;
        if (site == PileKind.SawmillSite)
            return SawmillRules.BuiltMessage;
        if (site == PileKind.TanningVatSite)
            return TanningVatRules.BuiltMessage;
        if (site == PileKind.ChickenCoopSite || site == PileKind.ChickenCoopKitSite)
            return ChickenRules.BuiltMessage;
        if (site == PileKind.GoatShedSite)
            return GoatRules.BuiltMessage;
        if (site == PileKind.RabbitrySite)
            return RabbitRules.BuiltMessage;
        if (WoodManager.IsGlassSite(site))
            return $"{name} built - its {GlassHouseRules.Squares(WoodManager.GlassSizeOf(site))} beds are dug and ready, and its seedling benches take a tray of seed (E). E at the door opens the vents on sunny days.";
        if (WoodManager.IsHoopSite(site))
            return $"{name} built - its {HoopHouseRules.Squares(WoodManager.HoopSizeOf(site))} beds inside are dug and ready to plant. E at the door rolls the sides up on sunny days.";
        if (site == PileKind.RaisedBedSite)
            return "Raised bed frame built - fill it with soil: equip the Shovel and hold click on it.";
        if (WoodManager.IsBarnSite(site))
            return BarnRules.Built(WoodManager.BarnSizeOf(site));
        return site == PileKind.WellSite ? "Well built - water fills it from below." : $"{name} built.";
    }

    // Turns a fully stocked site into the finished structure in place (the Hammer has pounded it to 1): the materials are used up.
    // A Well starts with a full buffer, an Outhouse with an empty pit dug today.
    public bool FinishSite(WoodPileState site)
    {
        if (site == null || !IsStagedSite(site.kind) || SiteNeeds(site) != null)
            return false;
        // A Pole Barn's first two stages (B1a): the next stage, the parts stay on the site (locked in).
        if (WoodManager.IsBarnSite(site.kind) && site.jobCount < BarnRules.Stages - 1)
        {
            site.jobCount++;
            site.buildProgress = 0f;
            WoodManager.Instance.NotifyChanged(site);
            return true;
        }
        if (WoodManager.IsBarnSite(site.kind))
        {
            site.jobCount = 0;
            site.jobItem = null;
        }
        PileKind was = site.kind;
        site.contents.Clear();
        site.kind = FinishedKind(site.kind);
        site.buildProgress = 0f;
        if (site.kind == PileKind.Well)
        {
            site.litres = NumbersOf(site).bufferLitres;
            site.contaminatedHours = 0f;
        }
        site.builtDay = Today;
        // A Chicken Coop (L1a) starts with an empty feeder, waterer and nest (ChickenCoop keeps them on these fields).
        if (site.kind == PileKind.ChickenCoop)
        {
            site.soilMoisture = 0f;
            site.jobHours = 0f;
            site.jobCount = 0;
            site.chillDays = 0f;
            site.cropDamage = 0f;
            site.cropFlags = 0;     // the door open, no fittings (L1c)
            site.picksTaken = 0;    // no fox tonight
            site.digProgress = 0f;  // no hawk today
        }
        // A Goat Shed (L2a) starts with an empty rack and trough, no grass counted yet, and its pen measured (GoatShed keeps them on these fields).
        if (site.kind == PileKind.GoatShed)
        {
            site.soilMoisture = 0f;
            site.jobHours = 0f;
            site.digProgress = 0f;
            site.chillDays = 0f;
            site.cropDamage = 0f;
            site.cropFlags = 0;     // the door open (L2d)
            site.picksTaken = 0;    // no coyote tonight
            GoatShed.RefreshPen(site);
        }
        // A Rabbitry (L3) starts empty, its door open and its run measured (Rabbitry keeps its numbers on these fields).
        if (site.kind == PileKind.Rabbitry)
            Rabbitry.Reset(site);
        // A Raised Bed's frame becomes a Garden Bed with the Raised flag, empty until the Shovel fills it (its dig) (GB2).
        if (was == PileKind.RaisedBedSite)
        {
            site.cropFlags = GardenRules.FlagRaised;
            site.digProgress = 0f;
            site.soilMoisture = GardenRules.StartMoisture;
            site.soilSpent = 0f;
        }
        // A Hoop House (G2): new plastic today (builtDay above), sides down, no snow; its beds are laid out once it stands (below).
        if (WoodManager.IsWalkIn(site.kind))
        {
            site.cropFlags = 0;
            site.soilMoisture = 0f;
            site.jobHours = 0f;
        }
        // The hearth stage's last blow puts the hearth on its slab: an ordinary Campfire, unlit and out of fuel until it is tended.
        if (was == PileKind.KitchenSite && FireManager.Instance != null && FireManager.Instance.FireNear(WoodManager.KitchenHearthSpot(site), 0.75f) == null)
            FireManager.Instance.BuildFurnished(WoodManager.KitchenHearthSpot(site), site.yaw);
        // A barrel or cache is a WoodPile, not a PlacedStructure: swap the view, keeping the site's position and facing (a Rain
        // Barrel stays where the site was snapped to the eave).
        if (!site.IsPlacedStructure)
            WoodManager.Instance.Respawn(site);
        else
            WoodManager.Instance.NotifyChanged(site);
        if (WoodManager.IsWalkIn(site.kind))
            WoodManager.Instance.BuildHouseBeds(site);
        return true;
    }

    // --- Wood Shed facing (the open front is the shed's local +Z) ---

    static readonly string[] Compass = { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };

    public static string CompassWord(float bearing) => Compass[Mathf.RoundToInt(Mathf.Repeat(bearing, 360f) / 45f) % 8];

    // The yaw that turns the open front away from the wind: toward the bearing the wind blows to. (WindDirection is the bearing it blows FROM; 0 is north, +Z.)
    public static float DownwindFor(float windFromBearing) => Mathf.Repeat(windFromBearing + 180f, 360f);

    public static float DownwindYaw() => WeatherManager.Instance != null ? DownwindFor(WeatherManager.Instance.WindDirection) : 0f;

    // Whether a front facing yaw is within a quarter turn of straight downwind (so the wind does not blow in).
    public static bool OpensAwayFromWind(float yaw, float windFromBearing) =>
        Mathf.Abs(Mathf.DeltaAngle(yaw, DownwindFor(windFromBearing))) <= 90f;

    // What Placement Mode says beside "Place Wood Shed Site here": which way it opens, and how that sits with the wind.
    public static string ShedOpeningNote(float yaw)
    {
        string opens = "opens toward the " + CompassWord(yaw);
        WeatherManager weather = WeatherManager.Instance;
        if (weather == null)
            return opens;
        return OpensAwayFromWind(yaw, weather.WindDirection)
            ? opens + ", away from the " + weather.WindFromWords + " wind"
            : opens + ", into the " + weather.WindFromWords + " wind (turn it with the wheel)";
    }

    // --- Costs (used by WoodManager) ---

    public static WoodStack[] WoodShedCost()
    {
        WellsAndOuthouses w = Instance;
        return new[]
        {
            new WoodStack { itemId = WoodManager.LogsId, count = w != null ? w.woodShedLogs : 2 },
            new WoodStack { itemId = WoodManager.BranchesId, count = w != null ? w.woodShedBranches : 8 },
        };
    }

    // A Leach Hopper (Potash B): 3 Logs and 4 Tall Grass, 24.4 kg, so a staged site. The numbers are PotashRules's.
    public static WoodStack[] LeachHopperCost() => new[]
    {
        new WoodStack { itemId = WoodManager.LogsId, count = PotashRules.HopperLogs },
        new WoodStack { itemId = WoodManager.TallGrassId, count = PotashRules.HopperTallGrass },
    };

    // A Hand Cart (Vehicles_and_Hauling.md, Step 1): 2 Wooden Wheels, 3 Logs, 6 Branches and 3 Cordage (about 37 kg), so a staged site. CartRules has the numbers.
    public static WoodStack[] HandCartCost() => new[]
    {
        new WoodStack { itemId = CartRules.WheelId, count = CartRules.CartWheels },
        new WoodStack { itemId = WoodManager.LogsId, count = CartRules.CartLogs },
        new WoodStack { itemId = WoodManager.BranchesId, count = CartRules.CartBranches },
        new WoodStack { itemId = CartRules.CordageId, count = CartRules.CartCordage },
    };

    // A Workshop (Workshop W1(a1)): 5 Logs, 10 Branches, 10 Tall Grass (the thatch roof) and 3 Cordage, about 52 kg, so a staged site. WorkshopRules has the numbers.
    public static WoodStack[] WorkshopCost() => new[]
    {
        new WoodStack { itemId = WoodManager.LogsId, count = WorkshopRules.SiteLogs },
        new WoodStack { itemId = WoodManager.BranchesId, count = WorkshopRules.SiteBranches },
        new WoodStack { itemId = WoodManager.TallGrassId, count = WorkshopRules.SiteTallGrass },
        new WoodStack { itemId = WorkshopRules.CordageId, count = WorkshopRules.SiteCordage },
    };

    // A Potter's Shed (Pottery P1): 3 Logs, 8 Branches, 8 Tall Grass (the thatch roof) and 2 Cordage, about 35 kg, so a staged site. PotteryRules has the numbers.
    public static WoodStack[] PotterCost() => new[]
    {
        new WoodStack { itemId = WoodManager.LogsId, count = PotteryRules.SiteLogs },
        new WoodStack { itemId = WoodManager.BranchesId, count = PotteryRules.SiteBranches },
        new WoodStack { itemId = WoodManager.TallGrassId, count = PotteryRules.SiteTallGrass },
        new WoodStack { itemId = PotteryRules.CordageId, count = PotteryRules.SiteCordage },
    };

    // A Kiln (Pottery P2): 6 Stone and 6 Clay, about 51 kg, so a staged site the Hand Cart carries. PotteryRules has the numbers.
    public static WoodStack[] KilnCost() => new[]
    {
        new WoodStack { itemId = WoodManager.StoneId, count = PotteryRules.KilnStone },
        new WoodStack { itemId = WoodManager.ClayId, count = PotteryRules.KilnClay },
    };

    // A Charcoal Pit (Metalworking M1): 4 Clay and 6 Tall Grass, a staged site. CharcoalRules has the numbers.
    public static WoodStack[] CharcoalPitCost() => new[]
    {
        new WoodStack { itemId = CharcoalRules.ClayId, count = CharcoalRules.SiteClay },
        new WoodStack { itemId = CharcoalRules.TallGrassId, count = CharcoalRules.SiteTallGrass },
    };

    // A Bloomery (Metalworking M2): 8 Stone and 6 Clay, about 61 kg, a staged site the Hand Cart carries. BloomeryRules has the numbers.
    public static WoodStack[] BloomeryCost() => new[]
    {
        new WoodStack { itemId = BloomeryRules.StoneId, count = BloomeryRules.SiteStone },
        new WoodStack { itemId = BloomeryRules.ClayId, count = BloomeryRules.SiteClay },
    };

    // A Smokehouse (Food_Spoilage_and_Preservation.md 5): 10 Stone, 4 Clay, 12 Logs and 6 Lumber, about 190 kg, a staged site. SmokeRules has the numbers.
    // A Chicken Coop (L1a): 10 Lumber, 4 Logs, 2 Wire Mesh and a Box of Nails, about 110 kg; or the kit, 2 boxes. ChickenRules has the numbers.
    public static WoodStack[] ChickenCoopCost() => new[]
    {
        new WoodStack { itemId = ChickenRules.LumberId, count = ChickenRules.SiteLumber },
        new WoodStack { itemId = ChickenRules.LogsId, count = ChickenRules.SiteLogs },
        new WoodStack { itemId = ChickenRules.MeshId, count = ChickenRules.SiteMesh },
        new WoodStack { itemId = ChickenRules.NailsId, count = ChickenRules.SiteNails },
    };

    // A Goat Shed (L2a): 12 Lumber, 6 Logs and a Box of Nails, about 170 kg. GoatRules has the numbers.
    public static WoodStack[] GoatShedCost() => new[]
    {
        new WoodStack { itemId = GoatRules.LumberId, count = GoatRules.SiteLumber },
        new WoodStack { itemId = GoatRules.LogsId, count = GoatRules.SiteLogs },
        new WoodStack { itemId = GoatRules.NailsId, count = GoatRules.SiteNails },
    };

    // A Rabbitry (L3): 8 Lumber, 2 Logs, 2 Wire Mesh and a Box of Nails. RabbitRules has the numbers.
    public static WoodStack[] RabbitryCost() => new[]
    {
        new WoodStack { itemId = RabbitRules.LumberId, count = RabbitRules.SiteLumber },
        new WoodStack { itemId = RabbitRules.LogsId, count = RabbitRules.SiteLogs },
        new WoodStack { itemId = RabbitRules.MeshId, count = RabbitRules.SiteMesh },
        new WoodStack { itemId = RabbitRules.NailsId, count = RabbitRules.SiteNails },
    };

    public static WoodStack[] ChickenCoopKitCost() => new[] { new WoodStack { itemId = ChickenRules.KitId, count = ChickenRules.KitBoxes } };

    public static WoodStack[] SmokehouseCost() => new[]
    {
        new WoodStack { itemId = SmokeRules.StoneId, count = SmokeRules.SiteStone },
        new WoodStack { itemId = SmokeRules.ClayId, count = SmokeRules.SiteClay },
        new WoodStack { itemId = SmokeRules.LogsId, count = SmokeRules.SiteLogs },
        new WoodStack { itemId = SmokeRules.LumberId, count = SmokeRules.SiteLumber },
    };

    // A Root Cellar (Food_Spoilage_and_Preservation.md 6): 10 Stone, 8 Logs and 4 Lumber, about 159 kg, after the digging, and since terrain digging
    // (2026-12-24) 30 Dirt, the earth heaped back over its roof. RootCellarRules has the numbers.
    public static WoodStack[] RootCellarCost() => new[]
    {
        new WoodStack { itemId = RootCellarRules.StoneId, count = RootCellarRules.SiteStone },
        new WoodStack { itemId = RootCellarRules.LogsId, count = RootCellarRules.SiteLogs },
        new WoodStack { itemId = RootCellarRules.LumberId, count = RootCellarRules.SiteLumber },
        new WoodStack { itemId = RootCellarRules.DirtId, count = RootCellarRules.SiteDirt },
    };

    // A Saw Pit (Saw_Pit_Sawmill_and_Salt_Barrel.md 1): 6 Logs and 4 Branches after the trench. SawPitRules has the numbers.
    public static WoodStack[] TanningVatCost() => new[]
    {
        new WoodStack { itemId = TanningVatRules.LogsId, count = TanningVatRules.Logs },
        new WoodStack { itemId = TanningVatRules.ClayId, count = TanningVatRules.Clay },
    };

    public static WoodStack[] SawPitCost() => new[]
    {
        new WoodStack { itemId = SawPitRules.LogsId, count = SawPitRules.SiteLogs },
        new WoodStack { itemId = SawPitRules.BranchesId, count = SawPitRules.SiteBranches },
    };

    // A Sawmill (Saw_Pit_Sawmill_and_Salt_Barrel.md 2, Mike 2026-11-24): 12 Logs, 10 Lumber, 2 Iron Bars, 4 Cordage and 6 Stone, about 254 kg, a staged site on the
    // creek bank. SawmillRules has the numbers.
    public static WoodStack[] SawmillCost() => new[]
    {
        new WoodStack { itemId = SawmillRules.LogsId, count = SawmillRules.SiteLogs },
        new WoodStack { itemId = SawmillRules.LumberId, count = SawmillRules.SiteLumber },
        new WoodStack { itemId = SawmillRules.IronBarId, count = SawmillRules.SiteIronBars },
        new WoodStack { itemId = SawmillRules.CordageId, count = SawmillRules.SiteCordage },
        new WoodStack { itemId = SawmillRules.StoneId, count = SawmillRules.SiteStone },
    };

    // A Smithy (Metalworking M3): 6 Stone, 3 Clay, 2 Logs, 4 Branches and 6 Tall Grass (the thatch roof), about 61 kg, a staged site. SmithyRules has the numbers.
    public static WoodStack[] SmithyCost() => new[]
    {
        new WoodStack { itemId = SmithyRules.StoneId, count = SmithyRules.SiteStone },
        new WoodStack { itemId = SmithyRules.ClayId, count = SmithyRules.SiteClay },
        new WoodStack { itemId = SmithyRules.LogsId, count = SmithyRules.SiteLogs },
        new WoodStack { itemId = SmithyRules.BranchesId, count = SmithyRules.SiteBranches },
        new WoodStack { itemId = SmithyRules.TallGrassId, count = SmithyRules.SiteTallGrass },
    };

    public static WoodStack[] CountertopCost()
    {
        WellsAndOuthouses w = Instance;
        return new[]
        {
            new WoodStack { itemId = WoodManager.LogsId, count = w != null ? w.countertopLogs : 1 },
            new WoodStack { itemId = WoodManager.BranchesId, count = w != null ? w.countertopBranches : 4 },
        };
    }

    public static WoodStack[] ShelvingCost()
    {
        WellsAndOuthouses w = Instance;
        return new[]
        {
            new WoodStack { itemId = WoodManager.BranchesId, count = w != null ? w.shelvingBranches : 10 },
            new WoodStack { itemId = WoodManager.SticksId, count = w != null ? w.shelvingSticks : 6 },
        };
    }

    public static WoodStack[] GrillCost()
    {
        WellsAndOuthouses w = Instance;
        return new[]
        {
            new WoodStack { itemId = WoodManager.StoneId, count = w != null ? w.grillStone : 2 },
            new WoodStack { itemId = WoodManager.ClayId, count = w != null ? w.grillClay : 1 },
        };
    }

    public static WoodStack[] SlopSinkCost()
    {
        WellsAndOuthouses w = Instance;
        return new[]
        {
            new WoodStack { itemId = WoodManager.LogsId, count = w != null ? w.slopSinkLogs : 1 },
            new WoodStack { itemId = WoodManager.ClayId, count = w != null ? w.slopSinkClay : 1 },
            new WoodStack { itemId = WoodManager.BranchesId, count = w != null ? w.slopSinkBranches : 2 },
        };
    }

    public static WoodStack[] KitchenHearthCost()
    {
        WellsAndOuthouses w = Instance;
        return new[]
        {
            new WoodStack { itemId = WoodManager.StoneId, count = w != null ? w.kitchenStone : 4 },
            new WoodStack { itemId = WoodManager.ClayId, count = w != null ? w.kitchenClay : 2 },
        };
    }

    public static WoodStack[] KitchenRoofCost()
    {
        WellsAndOuthouses w = Instance;
        return new[]
        {
            new WoodStack { itemId = WoodManager.LogsId, count = w != null ? w.kitchenLogs : 2 },
            new WoodStack { itemId = WoodManager.BranchesId, count = w != null ? w.kitchenBranches : 6 },
            new WoodStack { itemId = WoodManager.TallGrassId, count = w != null ? w.kitchenTallGrass : 4 },
        };
    }

    // Both stages together: what the finished kitchen is worth, and so what Dismantle halves line by line.
    public static WoodStack[] KitchenCost()
    {
        var all = new List<WoodStack>(KitchenHearthCost());
        all.AddRange(KitchenRoofCost());
        return all.ToArray();
    }

    // e.g. "2 Logs, 6 Branches, 4 Tall Grass".
    public static string KitchenRoofText()
    {
        var parts = new List<string>();
        foreach (WoodStack c in KitchenRoofCost())
            parts.Add($"{c.count} {ItemDatabase.Get(c.itemId)?.DisplayName ?? c.itemId}");
        return string.Join(", ", parts);
    }

    public static WoodStack[] WellCost()
    {
        WellsAndOuthouses w = Instance;
        return new[]
        {
            new WoodStack { itemId = WoodManager.StoneId, count = w != null ? w.wellLiningStone : 10 },
            new WoodStack { itemId = WoodManager.LogsId, count = w != null ? w.wellCapLogs : 2 },
            new WoodStack { itemId = WoodManager.BranchesId, count = w != null ? w.wellCapBranches : 4 },
        };
    }

    // The finished Well's total for this one well: the lining Stone its depth needs, and the cap.
    public static WoodStack[] WellCostFor(WoodPileState well)
    {
        WoodStack[] cost = WellCost();
        for (int i = 0; i < cost.Length; i++)
            if (cost[i].itemId == WoodManager.StoneId)
                cost[i] = new WoodStack { itemId = WoodManager.StoneId, count = WellNumbers(well).liningStone };
        return cost;
    }

    public static WoodStack[] OuthouseCost()
    {
        WellsAndOuthouses w = Instance;
        return new[]
        {
            new WoodStack { itemId = WoodManager.LogsId, count = w != null ? w.outhouseLogs : 2 },
            new WoodStack { itemId = WoodManager.BranchesId, count = w != null ? w.outhouseBranches : 6 },
            new WoodStack { itemId = WoodManager.TallGrassId, count = w != null ? w.outhouseTallGrass : 3 },
        };
    }

    // --- Where they may stand ---

    SetbackRules Rules => new SetbackRules
    {
        privyFromWater = setbackPrivyFromWaterMetres,
        privyFromWell = setbackPrivyFromWellMetres,
        privyFromBuilding = setbackPrivyFromBuildingMetres,
        wellFromBuilding = setbackWellFromBuildingMetres,
        wellFromPen = setbackWellFromPenMetres,
        shedFromBuilding = setbackShedFromBuildingMetres,
        kitchenFromStructure = setbackKitchenFromStructureMetres,
        kitchenFromTree = setbackKitchenFromTreeMetres,
        kitchenRadius = kitchenRoofRadiusMetres,
        kilnRadius = PotteryRules.KilnRadiusMetres,
        kilnFromStructure = PotteryRules.KilnClearanceMetres,
        kilnFromTree = PotteryRules.KilnClearanceMetres,
        upgradientRange = setbackUpgradientRangeMetres,
        hollowDepth = setbackHollowDepthMetres,
        floodBand = floodplainBandMetres,
        floodRise = floodplainRiseMetres,
    };

    WaterSource Source()
    {
        if (water == null && Time.unscaledTime >= nextWaterSearch)
        {
            nextWaterSearch = Time.unscaledTime + 1f;
            water = FindAnyObjectByType<WaterSource>();
        }
        return water;
    }

    static float GroundAt(float x, float z, float fallback)
    {
        Terrain terrain = Terrain.activeTerrain;
        return terrain != null ? terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y : fallback;
    }

    // includeSites: an Outhouse Site counts when placing something (a planned outhouse keeps its distances) but does not foul a well
    // until it is built.
    List<SiteInfo> Sites(WoodPileState ignore, bool includeSites = true)
    {
        var sites = new List<SiteInfo>();
        WoodManager wood = WoodManager.Instance;
        if (wood == null)
            return sites;
        foreach (WoodPileState pile in wood.Piles)
        {
            if (pile == ignore)
                continue;
            switch (pile.kind)
            {
                case PileKind.Cabin:
                case PileKind.ModularCabin: sites.Add(new SiteInfo { kind = SiteKind.Building, position = pile.position, name = "Small Cabin" }); break;
                case PileKind.CabinSite: sites.Add(new SiteInfo { kind = SiteKind.Building, position = pile.position, name = "Small Cabin site" }); break;
                case PileKind.Well:
                case PileKind.DrilledWell:
                case PileKind.DrilledWellSite:
                case PileKind.WellSite: sites.Add(new SiteInfo { kind = SiteKind.Well, position = pile.position, name = "well" }); break;
                case PileKind.OuthouseSite:
                    if (includeSites)
                        sites.Add(new SiteInfo { kind = SiteKind.Outhouse, position = pile.position, name = "outhouse" });
                    break;
                case PileKind.Outhouse: sites.Add(new SiteInfo { kind = SiteKind.Outhouse, position = pile.position, name = "outhouse" }); break;
            }
        }
        return sites;
    }

    // Every built structure but the one being placed, with how far each reaches from its position (the kitchen's gap is clear air).
    List<SiteInfo> KitchenNeighbours(WoodPileState ignore, bool skipCarts = false)
    {
        var found = new List<SiteInfo>();
        WoodManager wood = WoodManager.Instance;
        if (wood == null)
            return found;
        foreach (WoodPileState pile in wood.Piles)
        {
            if (pile == ignore || pile.kind == PileKind.Felled || pile.IsKitchenAddon || (skipCarts && WoodManager.IsHandCart(pile.kind)))
                continue; // a kitchen's own countertop, shelving, grill or sink is part of it, not a neighbour
            float radius = ReachOf(pile.kind);
            found.Add(new SiteInfo { kind = SiteKind.Building, position = pile.position, name = WoodManager.PileName(pile.kind), radius = radius });
        }
        return found;
    }

    // How far a structure of this kind reaches from its position, in metres (the Kitchen's and the Kiln's gaps are measured from its edge).
    float ReachOf(PileKind kind)
    {
        switch (kind)
        {
            case PileKind.Cabin:
            case PileKind.CabinSite: return 2.5f;      // half the cabin's depth
            case PileKind.ModularCabin:
            case PileKind.CabinBlueprintSite: return 3.0f;  // the modular cabin: about half its depth under the roof (CabinLayout.Modular)
            case PileKind.PoleBarnSiteSmall:
            case PileKind.PoleBarnSiteMedium:
            case PileKind.PoleBarnSiteLarge:
            case PileKind.PoleBarnSmall:
            case PileKind.PoleBarnMedium:
            case PileKind.PoleBarnLarge: return BarnRules.Width(WoodManager.BarnSizeOf(kind)) / 2f; // its footprint is checked whole (WoodManager)
            case PileKind.Kitchen:
            case PileKind.KitchenSite:
            case PileKind.KitchenRoofSite: return kitchenRoofRadiusMetres;
            case PileKind.Workshop:
            case PileKind.WorkshopSite: return 1.9f;   // the shed's half-diagonal (3 m by 2.4 m)
            case PileKind.PotterShed:
            case PileKind.PotterSite: return PotteryRules.KitchenRadiusMetres;   // the shed's half-diagonal (2.4 m by 2.0 m)
            case PileKind.Kiln:
            case PileKind.KilnSite: return PotteryRules.KilnRadiusMetres;
            case PileKind.CharcoalPit:
            case PileKind.CharcoalPitSite: return CharcoalRules.PitRadiusMetres;
            case PileKind.Bloomery:
            case PileKind.BloomerySite: return BloomeryRules.RadiusMetres;
            case PileKind.Smithy:
            case PileKind.SmithySite: return SmithyRules.ReachMetres;   // the shed's half-diagonal (3 m by 2.4 m), as the Workshop's
            case PileKind.Smokehouse:
            case PileKind.SmokehouseSite: return SmokeRules.RadiusMetres;
            case PileKind.ChickenCoop:
            case PileKind.ChickenCoopSite:
            case PileKind.ChickenCoopKitSite: return 1.9f;   // the house and run's half-diagonal (2.4 m by 3.6 m)
            case PileKind.GoatShed:
            case PileKind.GoatShedSite: return GoatRules.ReachMetres;   // the shed's half-diagonal (3 m by 2.4 m), L2a
            case PileKind.Rabbitry:
            case PileKind.RabbitrySite: return RabbitRules.ReachMetres; // L3
            case PileKind.RootCellar:
            case PileKind.RootCellarSite: return RootCellarRules.ReachMetres;
            case PileKind.SawPit:
            case PileKind.SawPitSite: return SawPitRules.ReachMetres;
            case PileKind.TanningVat:
            case PileKind.TanningVatSite: return TanningVatRules.ReachMetres;
            case PileKind.Sawmill:
            case PileKind.SawmillSite: return SawmillRules.ReachMetres;
            case PileKind.WoodShed:
            case PileKind.WoodShedSite:
            case PileKind.Tent:
            case PileKind.LeanTo:
            case PileKind.TarpShelter: return 1.2f;
            default: return 0.7f;
        }
    }

    // What a Kiln keeps clear of: the same list as the Kitchen's, except a parked Hand Cart, which may stand beside the site it feeds (the generic pile spacing covers it).
    List<SiteInfo> KilnNeighbours(WoodPileState ignore) => KitchenNeighbours(ignore, true);

    // The Kiln's clearance the other way (Pottery P2): whether something of this kind may go up here, given the Kilns and Kiln Sites that already stand (empty, loaded, firing or not).
    public bool CanPlaceBesideKiln(PileKind kind, Vector3 point, out string reason)
    {
        var kilns = new List<SiteInfo>();
        WoodManager wood = WoodManager.Instance;
        if (wood != null)
            foreach (WoodPileState pile in wood.Piles)
                if (WoodManager.IsKiln(pile.kind))
                    kilns.Add(new SiteInfo { kind = SiteKind.Building, position = pile.position, name = WoodManager.PileName(pile.kind), radius = PotteryRules.KilnRadiusMetres });
                else if (WoodManager.IsCharcoalPit(pile.kind)) // a Charcoal Pit keeps later buildings the same 3 m clear, from its own smaller edge
                    kilns.Add(new SiteInfo { kind = SiteKind.Building, position = pile.position, name = WoodManager.PileName(pile.kind), radius = CharcoalRules.PitRadiusMetres });
                else if (WoodManager.IsBloomery(pile.kind)) // a Bloomery keeps later buildings the same 3 m clear, from its own edge
                    kilns.Add(new SiteInfo { kind = SiteKind.Building, position = pile.position, name = WoodManager.PileName(pile.kind), radius = BloomeryRules.RadiusMetres });
                else if (WoodManager.IsSmokehouse(pile.kind)) // a Smokehouse keeps later buildings the same 3 m clear, from its own edge
                    kilns.Add(new SiteInfo { kind = SiteKind.Building, position = pile.position, name = WoodManager.PileName(pile.kind), radius = SmokeRules.RadiusMetres });
        return Setbacks.CanPlaceBesideKiln(point, ReachOf(kind), kilns, Rules, out reason);
    }

    // Metres from the point to the creek channel's edge (negative inside the channel).
    public float CreekEdgeDistance(Vector3 point)
    {
        int segment = CreekFlow.NearestSegment(new Vector2(point.x, point.z), out float distance);
        return distance - CreekFlow.HalfWidthOfSegment(segment);
    }

    List<WaterEdge> WaterEdges(Vector3 point)
    {
        var edges = new List<WaterEdge> { new WaterEdge { name = "the creek", distanceMetres = CreekEdgeDistance(point) } };
        WaterSource source = Source();
        if (source != null)
        {
            foreach (WaterSource.QualityZone zone in source.Zones)
            {
                float d = Vector2.Distance(new Vector2(point.x, point.z), new Vector2(zone.center.x, zone.center.z)) - zone.radius;
                edges.Add(new WaterEdge { name = zone.name, distanceMetres = d });
            }
        }
        return edges;
    }

    // Ground the creek would reach: near the channel and no higher than its surface (plus a rise). The surface is read off the
    // Water layer at the channel's centre nearest the point; if that can't be found the ground there stands in for it.
    // Whether a spot is in the flood band (the test a Well, an Outhouse, a Hopper and a Hand Cart Site are refused by). The Hand Cart's pusher
    // uses it to warn once as the cart goes in (CartHandler); nothing is done to the cart.
    public bool InFloodBand(Vector3 point) => Floods(point);

    // How far a point is from the nearest edge of the creek's water, in metres (negative inside the channel).
    public static float CreekEdgeMetres(Vector3 point)
    {
        int segment = CreekFlow.NearestSegment(new Vector2(point.x, point.z), out float distance);
        return distance - CreekFlow.HalfWidthOfSegment(segment);
    }

    // The direction from a point to the nearest point of the creek (flat, world space), for the Sawmill's wheel.
    public static Vector3 TowardCreek(Vector3 point)
    {
        int segment = CreekFlow.NearestSegment(new Vector2(point.x, point.z), out _);
        Vector2 a = CreekFlow.PathPoint(segment), b = CreekFlow.PathPoint(segment + 1);
        Vector2 p = new Vector2(point.x, point.z), ab = b - a;
        float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
        Vector2 d = a + ab * t - p;
        return d.sqrMagnitude > 1e-6f ? new Vector3(d.x, 0f, d.y).normalized : Vector3.forward;
    }

    bool Floods(Vector3 point)
    {
        int segment = CreekFlow.NearestSegment(new Vector2(point.x, point.z), out float distance);
        float edge = distance - CreekFlow.HalfWidthOfSegment(segment);
        if (edge > floodplainBandMetres)
            return false;
        Vector2 centre = CreekFlow.PathPoint(segment);
        float surface = Animal.IsOverWater(new Vector3(centre.x, point.y, centre.y), out float found) ? found : GroundAt(centre.x, centre.y, point.y);
        return Setbacks.Floods(point.y, surface, edge, Rules);
    }

    bool InHollow(Vector3 point)
    {
        var ring = new List<float>();
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * Mathf.PI * 2f;
            ring.Add(GroundAt(point.x + Mathf.Cos(a) * setbackHollowRingMetres, point.z + Mathf.Sin(a) * setbackHollowRingMetres, point.y));
        }
        return Setbacks.InHollow(point.y, ring, setbackHollowDepthMetres);
    }

    // The one place a Well Site or an Outhouse is allowed or refused (WoodManager.CanBuildPileAt asks it, so the ghost and the real
    // build never differ). ignore is the structure itself when an Outhouse checks a new pit spot.
    public bool CanPlace(PileKind kind, Vector3 point, WoodPileState ignore, out string reason)
    {
        bool well = kind == PileKind.WellSite || kind == PileKind.Well || kind == PileKind.DrilledWellSite || kind == PileKind.DrilledWell; // a drilled well keeps the same distances (slice P2), with no depth limit
        SetbackRules rules = Rules;

        if (well)
        {
            WaterSource source = Source();
            string zone = source != null ? source.ZoneAt(point) : null;
            if (zone != null)
            {
                reason = $"Not inside {zone}: a well can't stand in the water's own zone.";
                return false;
            }
        }
        // The Sawmill (Saw_Pit_Sawmill_and_Salt_Barrel.md 2, Mike 2026-11-24) stands on the creek bank, so the floodplain test does not apply to it: its middle must be within
        // SawmillRules.CreekReachMetres of the creek's water and at least MinBankMetres out of it, its footprint clear of trees, and it keeps a shed's spacing from the cabin.
        if (kind == PileKind.SawmillSite || kind == PileKind.Sawmill)
        {
            float edge = CreekEdgeMetres(point);
            SawmillRules.CreekFit fit = SawmillRules.FitToCreek(edge);
            if (fit != SawmillRules.CreekFit.Ok)
            {
                reason = SawmillRules.CreekReason(fit, edge);
                return false;
            }
            if (WoodManager.Instance != null && WoodManager.Instance.FindTree(point, SawmillRules.ReachMetres) >= 0)
            {
                reason = "Clear the trees off the sawmill site first.";
                return false;
            }
            return Setbacks.CanPlaceShed(point, Sites(ignore), rules, out reason);
        }

        if (Floods(point))
        {
            reason = "This ground floods.";
            return false;
        }
        if (well && InHollow(point))
        {
            reason = "In a hollow: rain would run into the well.";
            return false;
        }

        // A Leach Hopper stands on any dry ground (the floodplain test above is its only rule).
        // A Hand Cart stands on any dry ground too, the same single rule.
        if (kind == PileKind.LeachHopperSite || kind == PileKind.LeachHopper || kind == PileKind.HandCartSite || kind == PileKind.HandCart)
        {
            reason = "";
            return true;
        }

        // A Root Cellar (Food_Spoilage_and_Preservation.md 6) is dug in: not in a hollow (rain would run in and flood it), no tree on its mound, and spaced from other
        // buildings like a wide shed.
        if (kind == PileKind.RootCellarSite || kind == PileKind.RootCellar || kind == PileKind.SawPitSite || kind == PileKind.SawPit)
        {
            bool pit = kind == PileKind.SawPitSite || kind == PileKind.SawPit;
            if (InHollow(point))
            {
                reason = pit ? "In a hollow: rain would run in and flood the saw pit." : "In a hollow: rain would run in and flood the cellar.";
                return false;
            }
            if (WoodManager.Instance != null && WoodManager.Instance.FindTree(point, pit ? SawPitRules.ReachMetres : RootCellarRules.ReachMetres) >= 0)
            {
                reason = pit ? "Clear the trees off the saw pit site first." : "Clear the trees off the cellar site first.";
                return false;
            }
            return Setbacks.CanPlaceShed(point, Sites(ignore), rules, out reason);
        }

        // A Smithy is a wide roofed shed like the Workshop (dry ground clear of the cabin; WoodManager adds the wide-shed spacing and the 2 m trunk-free footprint), and the forge fire
        // also wants clear air: no tree within SmithyRules.FireClearanceMetres (3 m) of the shed's edge, that is within SmithyRules.TreeReachMetres (4.9 m) of its centre.
        if (kind == PileKind.SmithySite || kind == PileKind.Smithy)
        {
            if (!Setbacks.CanPlaceShed(point, Sites(ignore), rules, out reason))
                return false;
            if (WoodManager.Instance != null && WoodManager.Instance.FindTree(point, SmithyRules.TreeReachMetres) >= 0)
            {
                reason = "Too close to a tree: 3 m needed for the forge fire.";
                return false;
            }
            reason = "";
            return true;
        }

        // A Wood Shed only needs dry ground clear of the cabin (the floodplain test above is its other rule); the Workshop is a roofed shed too.
        if (kind == PileKind.WoodShedSite || kind == PileKind.WoodShed || kind == PileKind.WorkshopSite || kind == PileKind.Workshop || kind == PileKind.PotterSite || kind == PileKind.PotterShed)
            return Setbacks.CanPlaceShed(point, Sites(ignore), rules, out reason);

        // A Kiln is open air: dry ground (the floodplain test above), not under a roof, its dome's edge 3 m clear of every other structure and every tree.
        if (kind == PileKind.KilnSite || kind == PileKind.Kiln)
        {
            if (OverheadCover.Roofed(point))
            {
                reason = "A kiln needs open sky: not under a roof.";
                return false;
            }
            bool treeNear = WoodManager.Instance != null && WoodManager.Instance.FindTree(point, PotteryRules.KilnTreeReachMetres) >= 0;
            return Setbacks.CanPlaceKiln(point, KilnNeighbours(ignore), treeNear, rules, out reason);
        }

        // A Charcoal Pit is open air too (Metalworking M1): dry ground, not under a roof, its mound's edge 3 m clear of every other structure and every tree (the Kiln's rule, the pit's own radius).
        if (kind == PileKind.CharcoalPitSite || kind == PileKind.CharcoalPit)
        {
            if (OverheadCover.Roofed(point))
            {
                reason = "A charcoal pit needs open sky: not under a roof.";
                return false;
            }
            bool treeNearPit = WoodManager.Instance != null && WoodManager.Instance.FindTree(point, CharcoalRules.TreeReachMetres) >= 0;
            SetbackRules pitRules = rules;
            pitRules.kilnRadius = CharcoalRules.PitRadiusMetres;
            pitRules.kilnFromStructure = CharcoalRules.ClearanceMetres;
            pitRules.kilnFromTree = CharcoalRules.ClearanceMetres;
            return Setbacks.CanPlaceKiln(point, KilnNeighbours(ignore), treeNearPit, pitRules, out reason);
        }

        // A Bloomery is open air too (Metalworking M2): dry ground, not under a roof, its stack's edge 3 m clear of every other structure and every tree (the Kiln's rule, the bloomery's own radius).
        if (kind == PileKind.BloomerySite || kind == PileKind.Bloomery)
        {
            if (OverheadCover.Roofed(point))
            {
                reason = "A bloomery needs open sky: not under a roof.";
                return false;
            }
            bool treeNearBloomery = WoodManager.Instance != null && WoodManager.Instance.FindTree(point, BloomeryRules.TreeReachMetres) >= 0;
            SetbackRules bloomeryRules = rules;
            bloomeryRules.kilnRadius = BloomeryRules.RadiusMetres;
            bloomeryRules.kilnFromStructure = BloomeryRules.ClearanceMetres;
            bloomeryRules.kilnFromTree = BloomeryRules.ClearanceMetres;
            return Setbacks.CanPlaceKiln(point, KilnNeighbours(ignore), treeNearBloomery, bloomeryRules, out reason);
        }

        // A Smokehouse is a fire under its own small roof (Food_Spoilage_and_Preservation.md 5): dry ground, not under another roof, its walls 3 m clear of every other
        // structure and every tree (the Kiln's rule, the smokehouse's own reach).
        if (kind == PileKind.SmokehouseSite || kind == PileKind.Smokehouse)
        {
            if (OverheadCover.Roofed(point))
            {
                reason = "A smokehouse needs open sky above it: not under a roof.";
                return false;
            }
            bool treeNearSmokehouse = WoodManager.Instance != null && WoodManager.Instance.FindTree(point, SmokeRules.TreeReachMetres) >= 0;
            SetbackRules smokeRules = rules;
            smokeRules.kilnRadius = SmokeRules.RadiusMetres;
            smokeRules.kilnFromStructure = SmokeRules.ClearanceMetres;
            smokeRules.kilnFromTree = SmokeRules.ClearanceMetres;
            return Setbacks.CanPlaceKiln(point, KilnNeighbours(ignore), treeNearSmokehouse, smokeRules, out reason);
        }

        // A Covered Kitchen keeps its roof edge clear of every other structure and every tree (a fire under a roof).
        if (kind == PileKind.KitchenSite || kind == PileKind.KitchenRoofSite || kind == PileKind.Kitchen)
        {
            bool treeNear = WoodManager.Instance != null && WoodManager.Instance.FindTree(point, kitchenRoofRadiusMetres + setbackKitchenFromTreeMetres) >= 0;
            return Setbacks.CanPlaceKitchen(point, KitchenNeighbours(ignore), treeNear, rules, out reason);
        }

        List<SiteInfo> sites = Sites(ignore);
        if (!well)
            return Setbacks.CanPlaceOuthouse(point, sites, WaterEdges(point), rules, out reason);
        if (!Setbacks.CanPlaceWell(point, sites, rules, out reason))
            return false;

        // Water too deep to hand-dig (Well Water Table: past 9 m, a drilled well needs a rig). Skipped when no permanent water can be found.
        if (kind == PileKind.WellSite && WellWaterAt(point, out WellWaterResult water) && !water.Diggable)
        {
            reason = WellPreview.TooDeepMessage;
            return false;
        }
        return true;
    }

    // --- Well Water Table B2: what the Well Site ghost shows ---

    // The surface of the nearest permanent water (the creek's channel, a pond, the Spring Hollow) and its edge distance in metres. The
    // surface is the Water layer's own height at the channel centre or the zone centre (the same read Floods uses); where that finds no
    // water the ground there stands in. The creek is walked segment by segment (about 325 one-metre segments), which costs microseconds, so
    // nothing is cached: the answer follows a moving pond level too.
    public bool NearestWater(Vector3 point, out float surface, out string name, out float edgeMetres)
    {
        int segment = CreekFlow.NearestSegment(new Vector2(point.x, point.z), out float distance);
        edgeMetres = distance - CreekFlow.HalfWidthOfSegment(segment);
        Vector2 centre = CreekFlow.PathPoint(segment);
        surface = SurfaceAt(centre.x, centre.y, point.y);
        name = "the creek";

        WaterSource source = Source();
        if (source != null)
        {
            foreach (WaterSource.QualityZone zone in source.Zones)
            {
                float d = Vector2.Distance(new Vector2(point.x, point.z), new Vector2(zone.center.x, zone.center.z)) - zone.radius;
                if (d < edgeMetres)
                {
                    edgeMetres = d;
                    surface = SurfaceAt(zone.center.x, zone.center.z, point.y);
                    name = zone.name;
                }
            }
        }
        return true;
    }

    static float SurfaceAt(float x, float z, float referenceY) =>
        Animal.IsOverWater(new Vector3(x, referenceY, z), out float found) ? found : GroundAt(x, z, referenceY);

    // Depth to water under a spot (WellWater, from the ground height there and the nearest permanent water surface).
    public bool WellWaterAt(Vector3 point, out WellWaterResult result)
    {
        result = default;
        if (!NearestWater(point, out float surface, out _, out _))
            return false;
        result = WellWater.Compute(point.y, surface, WellRules());
        return true;
    }

    // What the ghost says at a spot: legal and reason are what CanPlace already answered for it (so the rules are asked once). Read-only.
    public WellPreviewResult PreviewWell(Vector3 point, bool legal, string reason)
    {
        WellWaterResult? water = WellWaterAt(point, out WellWaterResult found) ? found : (WellWaterResult?)null;

        var hazards = new List<PreviewHazard>();
        foreach (SiteInfo site in Sites(null))
        {
            if (site.kind == SiteKind.Outhouse || site.kind == SiteKind.AnimalPen)
                hazards.Add(new PreviewHazard { name = site.kind == SiteKind.Outhouse ? "outhouse" : "animal pen", metres = Setbacks.Flat(point, site.position) });
        }
        foreach (WaterEdge edge in WaterEdges(point))
            hazards.Add(new PreviewHazard { name = edge.name, metres = edge.distanceMetres });

        return WellPreview.Build(legal ? null : reason, water, CreekEdgeDistance(point), wellFloodReachMetres, hazards);
    }

    // --- The Covered Outdoor Kitchen's sheltered meal ---

    // A meal eaten standing under a finished kitchen's roof (Food.Consume asks after each one): Health recovers faster for a few game
    // hours (there is no Morale stat in the game yet; SurvivalManager.NoteShelteredMeal). Returns the words to add to the eating message, or null.
    public static string ShelteredMeal(ItemDefinition item)
    {
        WellsAndOuthouses w = Instance;
        PlayerController player = w != null ? FindAnyObjectByType<PlayerController>() : null;
        if (player == null || item == null || item.IsDrink || item.HungerRestored <= 0f || WoodManager.Instance == null || SurvivalManager.Instance == null)
            return null;
        if (WoodManager.Instance.KitchenRoofAt(player.transform.position) == null)
            return null;
        SurvivalManager.Instance.NoteShelteredMeal(w.shelteredMealHours, w.shelteredMealRecoveryBonus);
        return "a sheltered meal";
    }

    // --- The Well's water ---

    // Unsafe while flood water is in it; the fouled quality when a privy or pen is too close or uphill (or it was built before
    // that was a rule); otherwise clean. note says why when it is not clean.
    public WaterQuality WellQuality(WoodPileState well, out string note)
    {
        note = "";
        if (well.kind == PileKind.DrilledWell)
            return WaterQuality.Excellent; // cased and deep (slice P2): flood water and a privy can't reach it
        if (well.contaminatedHours > 0f)
        {
            note = "flood water got in";
            return WaterQuality.Unsafe;
        }
        if (Setbacks.Fouls(well.position, Sites(well, false), Rules, out string why))
        {
            note = why;
            return wellFouledQuality;
        }
        return wellCleanQuality;
    }

    // --- Well Water Table B3: each well has its own numbers, from the depth to water saved where its site was placed ---

    // The tier table with this component's tunables as the Medium and Legacy rows (today's numbers, tuned here); Shallow and Deep come
    // from WellWaterRules.Defaults.
    public WellWaterRules WellRules()
    {
        WellWaterRules rules = WellWaterRules.Defaults;
        var medium = new WellTierNumbers
        {
            digBlows = wellDigBlows, liningStone = wellLiningStone, bufferLitres = wellBufferLitres,
            recoveryLitresPerHour = wellRecoveryLitresPerHour, droughtRecoveryLitresPerHour = wellDroughtRecoveryLitresPerHour,
        };
        rules.medium = medium;
        rules.legacy = medium;
        return rules;
    }

    // This well's tier numbers. A depth of 0 is an old well (Legacy: today's). A depth that cannot be dug (never saved, since placement
    // refuses it) falls back to Legacy too, so nothing ever divides by zero.
    public WellWaterResult NumbersOf(WoodPileState well)
    {
        if (well.kind == PileKind.DrilledWell)
            return DrilledNumbers(well.depthToWater);
        WellWaterResult result = WellWater.ForDepth(well.depthToWater, WellRules());
        return result.Diggable ? result : WellWater.ForDepth(0f, WellRules());
    }

    // A Drilled Well (slice P2): a big supply that refills fast, drought or not.
    public static WellWaterResult DrilledNumbers(float depth) => new WellWaterResult(depth, WellTier.Deep, new WellTierNumbers
    {
        bufferLitres = DrillRules.BufferLitres, recoveryLitresPerHour = DrillRules.RecoveryLitresPerHour, droughtRecoveryLitresPerHour = DrillRules.RecoveryLitresPerHour,
    });

    // The same when the component is not there (Edit Mode tests): the defaults.
    public static WellWaterResult WellNumbers(WoodPileState well) =>
        Instance != null ? Instance.NumbersOf(well) : WellWater.ForDepth(well.depthToWater);

    public int DigBlowsOf(WoodPileState well) => well.kind == PileKind.RootCellarSite ? RootCellarRules.DigBlows : well.kind == PileKind.SawPitSite ? SawPitRules.DigBlows : well.kind == PileKind.TanningVatSite ? TanningVatRules.DigBlows : well.kind == PileKind.GardenBed ? GardenRules.DigBlows : Mathf.Max(1, NumbersOf(well).digBlows);

    public float RecoveryPerHour(WoodPileState well)
    {
        WellWaterResult numbers = NumbersOf(well);
        WeatherManager weather = WeatherManager.Instance;
        return weather != null && weather.IsDrought ? numbers.droughtRecoveryLitresPerHour : numbers.recoveryLitresPerHour;
    }

    // The batch has leached: its Ash is Lye now (one for one). The Ash beyond the running batch is stock for the next one and stays. A save from before hopperBatch existed has 0 there,
    // and the whole Ash count is the batch, as it always was.
    public static void TurnAshIntoLye(WoodPileState hopper)
    {
        int ash = PotashRules.RunningBatch(hopper.Count(AshRules.ItemId), hopper.hopperBatch);
        hopper.hopperBatch = 0;
        if (ash <= 0)
            return;
        hopper.Take(AshRules.ItemId, ash);
        hopper.Add(PotashRules.LyeId, ash);
    }

    // A bench's job has run its hours: the piece is in the bench, waiting to be collected, and the bench is free for the next once it is taken.
    public static void FinishJob(WoodPileState bench)
    {
        if (bench == null || string.IsNullOrEmpty(bench.jobItem))
            return;
        if (WorkshopRules.IsProduct(bench.jobItem))
            bench.Add(bench.jobItem, WorkshopRules.MakesOf(bench.jobItem)); // the Rawhide Lashing makes 4 (T5b); a piece this build does not know is dropped rather than left in the bench where nothing could collect it
        bench.jobItem = "";
        bench.jobHours = 0f;
    }

    // --- The Potter's Shed (Pottery P1) ---

    // The game hour now, on the same scale as the shelf's stamps (PotteryRules.AbsoluteHour).
    public static int PotteryNow() =>
        PotteryRules.AbsoluteHour(Today, TimeManager.Instance != null ? TimeManager.Instance.Hour : 0);

    // The shed's shelf as plain entries: every stack of a dry-piece id, its day being the hour it is dry.
    public static List<PotteryRules.ShelfEntry> ShelfOf(WoodPileState shed)
    {
        var shelf = new List<PotteryRules.ShelfEntry>();
        foreach (WoodStack stack in shed.contents)
            if (stack.count > 0 && PotteryRules.IsPiece(stack.itemId))
                shelf.Add(new PotteryRules.ShelfEntry { itemId = stack.itemId, count = stack.count, ready = stack.day });
        return shelf;
    }

    // A shaping job has run its hours: all its pieces go on the shelf together, each dry at nowHour + 24 x dryDays. A piece this build does not know is dropped rather than
    // left where nothing could collect it.
    public static void FinishPotteryJob(WoodPileState shed, int nowHour)
    {
        if (shed == null || string.IsNullOrEmpty(shed.jobItem))
            return;
        if (PotteryRules.TryFind(shed.jobItem, out PotteryRules.Recipe recipe))
            shed.Add(shed.jobItem, PotteryRules.SavedCount(shed.jobCount), PotteryRules.ReadyStamp(nowHour, recipe.dryDays));
        shed.jobItem = "";
        shed.jobHours = 0f;
        shed.jobCount = 0;
    }

    // Testing only (TimeDebugControls, Ctrl+semicolon): every shaping job is done now and every wet piece is dry now. Returns how many sheds changed.
    public int DebugFinishPottery()
    {
        WoodManager wood = WoodManager.Instance;
        int done = 0;
        if (wood == null)
            return 0;
        int now = PotteryNow();
        foreach (WoodPileState shed in wood.Piles)
        {
            if (shed.kind != PileKind.PotterShed)
                continue;
            bool changed = !string.IsNullOrEmpty(shed.jobItem);
            FinishPotteryJob(shed, now);
            foreach (WoodStack stack in shed.contents)
            {
                if (PotteryRules.IsPiece(stack.itemId) && stack.day > now)
                {
                    stack.day = now;
                    changed = true;
                }
            }
            MergeShelf(shed);
            if (changed)
            {
                wood.NotifyChanged(shed);
                done++;
            }
        }
        return done;
    }

    // --- The Kiln (Pottery P2) ---

    // A firing has run its hours: every loaded dry stack becomes its fired stack (the same count) and the Ash is added. A loaded piece this build does not know stays as it is.
    public static void FinishFiring(WoodPileState kiln)
    {
        if (kiln == null || string.IsNullOrEmpty(kiln.jobItem))
            return;
        var fired = new List<WoodStack>();
        for (int i = kiln.contents.Count - 1; i >= 0; i--)
        {
            string firedId = PotteryRules.FiredIdOf(kiln.contents[i].itemId);
            if (firedId.Length == 0)
                continue;
            fired.Add(new WoodStack { itemId = firedId, count = kiln.contents[i].count, day = 0 });
            kiln.contents.RemoveAt(i);
        }
        foreach (WoodStack stack in fired)
            kiln.Add(stack.itemId, stack.count, 0);
        kiln.Add(PotteryRules.AshId, PotteryRules.KilnAsh, 0);
        kiln.jobItem = "";
        kiln.jobHours = 0f;
        kiln.jobCount = 0;
    }

    // The loaded dry pieces as plain entries (the shelf-space maths in PotteryRules reads them), and the fired pieces waiting.
    public static List<PotteryRules.ShelfEntry> KilnLoadOf(WoodPileState kiln)
    {
        var load = new List<PotteryRules.ShelfEntry>();
        foreach (WoodStack stack in kiln.contents)
            if (stack.count > 0 && PotteryRules.IsPiece(stack.itemId))
                load.Add(new PotteryRules.ShelfEntry { itemId = stack.itemId, count = stack.count, ready = 0 });
        return load;
    }

    public static int KilnPiecesIn(WoodPileState kiln)
    {
        int n = 0;
        foreach (WoodStack stack in kiln.contents)
            if (PotteryRules.IsPiece(stack.itemId))
                n += stack.count;
        return n;
    }

    public static PotteryRules.KilnPhase KilnPhaseOf(WoodPileState kiln) =>
        PotteryRules.PhaseOf(kiln.KilnFiring, kiln.KilnWaiting, KilnPiecesIn(kiln), kiln.Count(PotteryRules.FirewoodId));

    // Testing only (TimeDebugControls, Ctrl+semicolon): every firing is done now. Returns how many kilns changed.
    public int DebugFinishKilns()
    {
        WoodManager wood = WoodManager.Instance;
        int done = 0;
        if (wood == null)
            return 0;
        foreach (WoodPileState kiln in wood.Piles)
        {
            if (kiln.kind != PileKind.Kiln || !kiln.KilnFiring)
                continue;
            FinishFiring(kiln);
            wood.NotifyChanged(kiln);
            done++;
        }
        return done;
    }

    // --- The Charcoal Pit (Metalworking M1) ---

    // A burn has run its hours: the Charcoal it was lit to make is in the pit, waiting to be collected. The Logs were used up when it was lit.
    public static void FinishBurn(WoodPileState pit)
    {
        if (pit == null || !pit.PitBurning)
            return;
        pit.Add(CharcoalRules.CharcoalId, Mathf.Max(0, pit.jobCount), 0);
        pit.jobItem = "";
        pit.jobHours = 0f;
        pit.jobCount = 0;
    }

    public static CharcoalRules.Phase PitPhaseOf(WoodPileState pit) =>
        CharcoalRules.PhaseOf(pit.PitBurning, pit.PitCharcoal, pit.PitLogs);

    // Testing only (TimeDebugControls, Ctrl+comma): every burn is done now. Returns how many pits changed.
    public int DebugFinishBurns()
    {
        WoodManager wood = WoodManager.Instance;
        int done = 0;
        if (wood == null)
            return 0;
        foreach (WoodPileState pit in wood.Piles)
        {
            if (pit.kind != PileKind.CharcoalPit || !pit.PitBurning)
                continue;
            FinishBurn(pit);
            wood.NotifyChanged(pit);
            done++;
        }
        return done;
    }

    // --- The Smithy (Metalworking M3) ---

    // A job has run its hours: the good is in the forge, waiting to be collected, and the forge is free for the next once it is taken.
    public static void FinishForgeJob(WoodPileState forge)
    {
        if (forge == null || string.IsNullOrEmpty(forge.jobItem))
            return;
        if (SmithyRules.IsProduct(forge.jobItem))
            forge.Add(forge.jobItem, 1, 0); // a good this build does not know is dropped rather than left in the forge where nothing could collect it
        forge.jobItem = "";
        forge.jobHours = 0f;
    }

    // Testing only (TimeDebugControls, Ctrl+minus): every running Smithy job is done now. Returns how many Smithies finished a good.
    public int DebugFinishForges()
    {
        WoodManager wood = WoodManager.Instance;
        int done = 0;
        if (wood == null)
            return 0;
        foreach (WoodPileState forge in wood.Piles)
        {
            if (forge.kind != PileKind.Smithy || string.IsNullOrEmpty(forge.jobItem))
                continue;
            FinishForgeJob(forge);
            wood.NotifyChanged(forge);
            done++;
        }
        return done;
    }

    // --- The Bloomery (Metalworking M2) ---

    // A smelt has run its hours: the Iron Bars it was started to make are in the furnace, waiting to be collected. The Ore and Charcoal it used were taken out when it started.
    public static void FinishSmelt(WoodPileState furnace)
    {
        if (furnace == null || !furnace.SmeltRunning)
            return;
        furnace.Add(BloomeryRules.BarId, Mathf.Max(0, furnace.jobCount), 0);
        furnace.jobItem = "";
        furnace.jobHours = 0f;
        furnace.jobCount = 0;
    }

    public static BloomeryRules.Phase BloomeryPhaseOf(WoodPileState furnace) =>
        BloomeryRules.PhaseOf(furnace.SmeltRunning, furnace.BloomeryBars, furnace.BloomeryOre, furnace.BloomeryCharcoal);

    // --- The Smokehouse (Food_Spoilage_and_Preservation.md 5); SpoilageManager runs its fire each hour ---

    public static SmokeRules.Phase SmokePhaseOf(WoodPileState house) =>
        SmokeRules.PhaseOf(house.SmokeRunning, house.jobCount, house.SmokeRaw, house.SmokeFirewood, house.SmokedMeat + house.SmokedFish + house.SmokedHides);

    // Testing only (TimeDebugControls, Ctrl+period): every smelt is done now. Returns how many bloomeries changed.
    public int DebugFinishSmelts()
    {
        WoodManager wood = WoodManager.Instance;
        int done = 0;
        if (wood == null)
            return 0;
        foreach (WoodPileState furnace in wood.Piles)
        {
            if (furnace.kind != PileKind.Bloomery || !furnace.SmeltRunning)
                continue;
            FinishSmelt(furnace);
            wood.NotifyChanged(furnace);
            done++;
        }
        return done;
    }

    // Stacks of one piece with the same ready hour become one.
    static void MergeShelf(WoodPileState shed)
    {
        for (int i = shed.contents.Count - 1; i > 0; i--)
        {
            for (int j = 0; j < i; j++)
            {
                if (shed.contents[j].itemId == shed.contents[i].itemId && shed.contents[j].day == shed.contents[i].day)
                {
                    shed.contents[j].count += shed.contents[i].count;
                    shed.contents.RemoveAt(i);
                    break;
                }
            }
        }
    }

    // Testing only (TimeDebugControls, Ctrl+backslash): every running job is done now. Returns how many benches finished a piece.
    public int DebugFinishJobs()
    {
        WoodManager wood = WoodManager.Instance;
        int done = 0;
        if (wood == null)
            return 0;
        foreach (WoodPileState bench in wood.Piles)
        {
            if (bench.kind != PileKind.Workshop || string.IsNullOrEmpty(bench.jobItem))
                continue;
            FinishJob(bench);
            wood.NotifyChanged(bench);
            done++;
        }
        return done;
    }

    // Testing only (TimeDebugControls): every running batch is done now. Returns how many hoppers finished.
    public int DebugFinishLeaches()
    {
        WoodManager wood = WoodManager.Instance;
        int done = 0;
        if (wood == null)
            return 0;
        foreach (WoodPileState hopper in wood.Piles)
        {
            if (hopper.kind != PileKind.LeachHopper || hopper.leachHours <= 0f)
                continue;
            hopper.leachHours = 0f;
            TurnAshIntoLye(hopper);
            wood.NotifyChanged(hopper);
            done++;
        }
        return done;
    }

    // One game hour (sleep and day skips cross hours one at a time): wells refill, flood water clears, and a flash flood fouls any
    // well within reach of the channel.
    void OnHour(int hour)
    {
        WoodManager wood = WoodManager.Instance;
        if (wood == null)
            return;

        // A Leach Hopper's batch drips through one game hour at a time, so sleep and day skips (which cross every hour) finish it too.
        foreach (WoodPileState hopper in wood.Piles)
        {
            if (hopper.kind != PileKind.LeachHopper || hopper.leachHours <= 0f)
                continue;
            float before = hopper.leachHours;
            hopper.leachHours = PotashRules.LeachAfterHour(before);
            if (PotashRules.FinishedThisHour(before, hopper.leachHours))
                TurnAshIntoLye(hopper);
            wood.NotifyChanged(hopper);
        }

        // A Workshop bench's job runs one game hour at a time too (Workshop W1(a1)), so the player being away, sleeping or skipping days all count.
        foreach (WoodPileState bench in wood.Piles)
        {
            if (bench.kind != PileKind.Workshop || string.IsNullOrEmpty(bench.jobItem))
                continue;
            bench.jobHours = WorkshopRules.AfterHour(bench.jobHours);
            if (WorkshopRules.IsDone(bench.jobHours))
                FinishJob(bench);
            wood.NotifyChanged(bench);
        }

        // The Sawmill (Saw_Pit_Sawmill_and_Salt_Barrel.md 2) saws 2 Logs into 3 Lumber each game hour while it holds them, unless the creek is in flash flood; sleep and
        // day skips cross every hour, so being away counts. When it runs out of Logs it says so once.
        bool millFlood = StreamManager.State == StreamState.FlashFlood;
        foreach (WoodPileState mill in wood.Piles)
        {
            if (mill.kind != PileKind.Sawmill)
                continue;
            SawmillRules.AfterHour(mill.Count(SawmillRules.LogsId), millFlood, out int used, out int made);
            if (used <= 0)
                continue;
            mill.Take(SawmillRules.LogsId, used);
            mill.Add(SawmillRules.LumberId, made);
            wood.NotifyChanged(mill);
            if (mill.Count(SawmillRules.LogsId) < SawmillRules.LogsPerHour)
                ToolStatus.Banner(SawmillRules.LoadDone(mill.Count(SawmillRules.LumberId)), 6f);
        }

        // A Potter's Shed's shaping job runs one game hour at a time too, so being away, sleeping or skipping days all count; the finished pieces are stamped with the hour
        // they are dry (the shelf needs no hourly tick of its own).
        foreach (WoodPileState shed in wood.Piles)
        {
            if (shed.kind != PileKind.PotterShed || string.IsNullOrEmpty(shed.jobItem))
                continue;
            shed.jobHours = PotteryRules.AfterHour(shed.jobHours);
            if (PotteryRules.IsDone(shed.jobHours))
                FinishPotteryJob(shed, PotteryRules.AbsoluteHour(Today, hour));
            wood.NotifyChanged(shed);
        }

        // A Charcoal Pit's burn runs one game hour at a time too (Metalworking M1): sleeping, skipping days and being away all count; at the end the Charcoal is in.
        foreach (WoodPileState pit in wood.Piles)
        {
            if (pit.kind != PileKind.CharcoalPit || !pit.PitBurning)
                continue;
            pit.jobHours = CharcoalRules.AfterHour(pit.jobHours);
            if (CharcoalRules.IsDone(pit.jobHours))
                FinishBurn(pit);
            wood.NotifyChanged(pit);
        }

        // A Smithy's job runs one game hour at a time too (Metalworking M3, as the Workshop's), so the player being away, sleeping or skipping days all count.
        foreach (WoodPileState forge in wood.Piles)
        {
            if (forge.kind != PileKind.Smithy || string.IsNullOrEmpty(forge.jobItem))
                continue;
            forge.jobHours = SmithyRules.AfterHour(forge.jobHours);
            if (SmithyRules.IsDone(forge.jobHours))
                FinishForgeJob(forge);
            wood.NotifyChanged(forge);
        }

        // A Bloomery's smelt runs one game hour at a time too (Metalworking M2): sleeping, skipping days and being away all count; at the end the Iron Bars are in.
        foreach (WoodPileState furnace in wood.Piles)
        {
            if (furnace.kind != PileKind.Bloomery || !furnace.SmeltRunning)
                continue;
            furnace.jobHours = BloomeryRules.AfterHour(furnace.jobHours);
            if (BloomeryRules.IsDone(furnace.jobHours))
                FinishSmelt(furnace);
            wood.NotifyChanged(furnace);
        }

        // A Kiln's firing runs one game hour at a time too (sleeping, skipping days and being away all count); at the end the pieces are fired and the Ash is in.
        foreach (WoodPileState kiln in wood.Piles)
        {
            if (kiln.kind != PileKind.Kiln || !kiln.KilnFiring)
                continue;
            kiln.jobHours = PotteryRules.AfterHour(kiln.jobHours);
            if (PotteryRules.IsDone(kiln.jobHours))
                FinishFiring(kiln);
            wood.NotifyChanged(kiln);
        }

        bool flood = StreamManager.State == StreamState.FlashFlood;
        foreach (WoodPileState pile in wood.Piles)
        {
            if (pile.kind != PileKind.Well && pile.kind != PileKind.DrilledWell)
                continue;
            float rate = RecoveryPerHour(pile);
            int buffer = NumbersOf(pile).bufferLitres;

            bool changed = false;
            if (pile.contaminatedHours > 0f)
            {
                pile.contaminatedHours = Mathf.Max(0f, pile.contaminatedHours - 1f);
                changed = true;
            }
            if (flood && pile.kind == PileKind.Well && CreekEdgeDistance(pile.position) <= wellFloodReachMetres)
            {
                pile.contaminatedHours = wellContaminatedHours;
                changed = true;
            }

            if (pile.litres < buffer)
            {
                recoveryCarry.TryGetValue(pile.id, out float carry);
                carry += rate;
                int whole = Mathf.FloorToInt(carry);
                recoveryCarry[pile.id] = carry - whole;
                if (whole > 0)
                {
                    pile.litres = Mathf.Min(buffer, pile.litres + whole);
                    changed = true;
                }
            }
            if (changed)
                wood.NotifyChanged(pile);
        }
    }

    // --- Digging ---


    // One Shovel blow on a Well Site's shaft, scaled by the player's work efficiency. Returns true on the blow that finishes it.
    public bool DigBlow(WoodPileState site, float efficiency)
    {
        if (site.digProgress >= 1f)
            return false;
        float step = efficiency / DigBlowsOf(site);
        site.digProgress = Mathf.Min(1f, site.digProgress + step);
        return site.digProgress >= 1f;
    }

    // --- Terrain digging (2026-12-24): the dug earth heaps up beside the hole ---

    // A whole dig's Dirt and Stone for a site being dug (sunken pits, 2026-12-26): the cellar's 60 and 10, the Saw Pit's trench 20 and 3, the Tanning
    // Vat's pit 10 and 2. Nothing else heaps.
    public static (int dirt, int stone) DigYieldOf(PileKind site) =>
        site == PileKind.RootCellarSite ? (CellarDigDirt, CellarDigStone)
        : site == PileKind.SawPitSite ? (SawPitDigDirt, SawPitDigStone)
        : site == PileKind.TanningVatSite ? (VatDigDirt, VatDigStone)
        : (0, 0);
    public const int SawPitDigDirt = 20, SawPitDigStone = 3, VatDigDirt = 10, VatDigStone = 2;

    // A site's whole dig for that pile (the well's shaft, 2026-12-26): a Well Site's by how deep it is - Shallow 10 Dirt and 2 Stone, Deep 30 and 6,
    // Medium and an old well 20 and 4; any other site as DigYieldOf(kind).
    public static (int dirt, int stone) DigYieldOf(WoodPileState site)
    {
        if (site == null)
            return (0, 0);
        if (site.kind != PileKind.WellSite)
            return DigYieldOf(site.kind);
        WellTier tier = WellNumbers(site).tier;
        return tier == WellTier.Shallow ? (WellShallowDigDirt, WellShallowDigStone) : tier == WellTier.Deep ? (WellDeepDigDirt, WellDeepDigStone) : (WellDigDirt, WellDigStone);
    }
    public const int WellShallowDigDirt = 10, WellShallowDigStone = 2, WellDigDirt = 20, WellDigStone = 4, WellDeepDigDirt = 30, WellDeepDigStone = 6;

    public const int CellarDigDirt = 60, CellarDigStone = 10; // a whole Root Cellar dig: half the Dirt goes back over its roof (RootCellarRules.SiteDirt)

    // Heaps what a blow dug out of a Root Cellar Site (from its dig progress before the blow to after it) on the site's Dirt Heap, made beside the hole
    // on the first blow. The yield follows the progress, not the blows, so an iron Shovel or a save half way through gives the same in the end.
    // The heap is the site's through its jobCount (no new saved field); taken away and emptied, a new one starts on the next blow.
    public void AddDigYield(WoodPileState site, float before, float after)
    {
        (int full, int fullStone) = DigYieldOf(site);
        if (full <= 0 && fullStone <= 0)
            return;
        WoodManager wood = WoodManager.Instance;
        if (wood == null)
            return;
        (int dirt, int stone) = DirtRules.YieldBetween(before, after, full, fullStone);
        if (dirt <= 0 && stone <= 0)
            return;
        WoodPileState heap = null;
        foreach (WoodPileState p in wood.Piles)
            if (p.kind == PileKind.DirtHeap && p.jobCount == site.id)
            {
                heap = p;
                break;
            }
        if (heap == null)
        {
            Vector3 spot = HeapSpot(site.position, site.yaw, GroundCuts.ShapeOf(site.kind), p => CanPlace(PileKind.DirtHeap, p, site, out _) && (GroundCuts.Instance == null || !GroundCuts.Instance.IsInsideCut(p)));
            heap = wood.PlaceByCrew(PileKind.DirtHeap, spot, site.yaw);
            heap.jobCount = site.id;
        }
        if (dirt > 0)
            heap.Add(DirtRules.DirtId, dirt);
        if (stone > 0)
            heap.Add(WoodManager.StoneId, stone);
        wood.NotifyChanged(heap);
    }

    // Where a Root Cellar Site's Dirt Heap goes: on your right as you face the doorway, past the cellar's apron; if that is not clear, on the left;
    // then behind it; and if nowhere is clear, on the right anyway.
    public static Vector3 HeapSpot(Vector3 origin, float yawDeg, System.Func<Vector3, bool> clear) => HeapSpot(origin, yawDeg, GroundCutRules.RootCellarShape, clear);

    // A sunken pit's (2026-12-26): beside its long side, past its dirt rim, on one end, then the other; then behind it.
    public static Vector3 HeapSpot(Vector3 origin, float yawDeg, string shape, System.Func<Vector3, bool> clear)
    {
        const float Gap = 1.6f; // half a full heap, and a little
        CutRect apron = GroundCutRules.ApronRect(shape);
        var spots = shape == GroundCutRules.SawPitShape || shape == GroundCutRules.TanningVatShape || shape == GroundCutRules.WellShape
            ? new[]
            {
                new Vector2(apron.maxX + Gap, 0f),
                new Vector2(apron.minX - Gap, 0f),
                new Vector2(0f, apron.minZ - Gap),
            }
            : new[]
            {
                new Vector2(-(RootCellarRules.ApronHalfWidth + Gap), -1.2f),
                new Vector2(RootCellarRules.ApronHalfWidth + Gap, -1.2f),
                new Vector2(0f, RootCellarRules.ApronBackZ - Gap),
            };
        Vector3 first = Vector3.zero;
        for (int i = 0; i < spots.Length; i++)
        {
            GroundCutRules.ToWorld(spots[i].x, spots[i].y, origin.x, origin.z, yawDeg, out float x, out float z);
            var at = new Vector3(x, origin.y, z);
            if (i == 0)
                first = at;
            if (clear == null || clear(at))
                return at;
        }
        return first;
    }

    // One Shovel blow on a full Outhouse pit's replacement, scaled by work efficiency; progress is kept on the Outhouse (digProgress,
    // saved). Returns true on the blow that finishes it (the caller then moves the shack: PlacedStructure.MoveToNewPit).
    public bool PitDigBlow(WoodPileState outhouse, float efficiency)
    {
        outhouse.digProgress = AdvanceBuild(outhouse.digProgress, efficiency, outhousePitDigBlows);
        return outhouse.digProgress >= 1f;
    }

    // --- The Outhouse's pit and the sanitary homestead ---

    public static int Today => TimeManager.Instance != null ? TimeManager.Instance.TotalDays : 0;

    // 0 (fresh) to 1 (full): days since the pit was dug over the days it lasts.
    public float PitFill(WoodPileState outhouse) =>
        Mathf.Clamp01((Today - outhouse.builtDay) / (float)Mathf.Max(1, outhousePitFillDays));

    public bool PitFull(WoodPileState outhouse) => PitFill(outhouse) >= 1f;

    // The player slept here: the homestead's heart for the sanitary test. Not saved; after a load the nearest finished shelter stands in.
    public static void NoteSleepPlace(Vector3 position)
    {
        if (Instance == null)
            return;
        Instance.hasSleepPlace = true;
        Instance.lastSleepPlace = position;
    }

    bool HomeAnchor(out Vector3 anchor)
    {
        anchor = Vector3.zero;
        if (hasSleepPlace)
        {
            anchor = lastSleepPlace;
            return true;
        }
        PlayerController player = FindAnyObjectByType<PlayerController>();
        WoodManager wood = WoodManager.Instance;
        if (player == null || wood == null)
            return false;
        float best = float.MaxValue;
        bool found = false;
        foreach (WoodPileState pile in wood.Piles)
        {
            if (!WoodManager.IsFinishedCabin(pile.kind) && pile.kind != PileKind.Tent && pile.kind != PileKind.LeanTo && pile.kind != PileKind.TarpShelter)
                continue;
            float d = Setbacks.Flat(pile.position, player.transform.position);
            if (d < best)
            {
                best = d;
                anchor = pile.position;
                found = true;
            }
        }
        return found;
    }

    // A working outhouse (pit not full) within sanitaryRadiusMetres of where the player sleeps.
    public bool IsSanitary()
    {
        WoodManager wood = WoodManager.Instance;
        if (wood == null || !HomeAnchor(out Vector3 anchor))
            return false;
        foreach (WoodPileState pile in wood.Piles)
        {
            if (pile.kind == PileKind.Outhouse && !PitFull(pile) && Setbacks.Flat(anchor, pile.position) <= sanitaryRadiusMetres)
                return true;
        }
        return false;
    }

    // SurvivalManager.RollIllness multiplies its chance by this; SleepManager adds the bonus to the sleep recovery multiplier.
    public static float IllnessMultiplier =>
        Instance == null ? 1f : Instance.IsSanitary() ? Instance.sanitaryIllnessMultiplier : Instance.unsanitaryIllnessMultiplier;

    public static float SleepRecoveryBonus => Instance != null && Instance.IsSanitary() ? Instance.sanitarySleepRecoveryBonus : 0f;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // Testing only (RainDebugControls): the nearest Well or Outhouse within reach of a point, or null.
    public WoodPileState DebugNearest(PileKind kind, Vector3 from, float reach)
    {
        WoodPileState best = null;
        float bestDistance = reach;
        if (WoodManager.Instance == null)
            return null;
        foreach (WoodPileState pile in WoodManager.Instance.Piles)
        {
            float d = Vector3.Distance(pile.position, from);
            if (pile.kind == kind && d <= bestDistance)
            {
                best = pile;
                bestDistance = d;
            }
        }
        return best;
    }

    // Numpad /: for the nearest finished Covered Kitchen within reach of a point, what stands in each of its four slots, the grill's fire, the
    // sink's litres, how much is on the shelving, and the 0.75 m check that the hearth lookup cannot pick a grill's fire.
    public string DebugKitchenAddonsReport(Vector3 from, float reach)
    {
        WoodManager wood = WoodManager.Instance;
        WoodPileState kitchen = null;
        float bestDistance = reach;
        if (wood != null)
        {
            foreach (WoodPileState pile in wood.Piles)
            {
                float d = Vector3.Distance(pile.position, from);
                if (pile.kind == PileKind.Kitchen && d <= bestDistance)
                {
                    kitchen = pile;
                    bestDistance = d;
                }
            }
        }
        if (kitchen == null)
            return $"no finished Covered Outdoor Kitchen within {reach:0} m";

        var lines = new List<string>();
        for (int i = 0; i < Setbacks.KitchenLayout.SlotCount; i++)
        {
            WoodPileState addon = wood.AddonInSlot(kitchen, i);
            string detail = "empty";
            if (addon != null)
            {
                detail = WoodManager.PileName(addon.kind);
                switch (addon.kind)
                {
                    case PileKind.Grill:
                        CampfireState fire = wood.GrillFireOf(addon);
                        detail += fire == null ? " (no fire)" : fire.lit ? $" (lit, {fire.fuelHours:0.#} h fuel)" : $" (out, {fire.fuelHours:0.#} h fuel)";
                        break;
                    case PileKind.SlopSink: detail += $" ({addon.Total}/{wood.CapacityOf(PileKind.SlopSink)} L)"; break;
                    case PileKind.Shelving: detail += $" ({addon.contents.Count} stacks, {addon.Total} items)"; break;
                }
            }
            lines.Add($"slot {i + 1} {Setbacks.KitchenLayout.SlotLabel(i)}: {detail}");
        }

        CampfireState hearth = wood.KitchenHearthOf(kitchen);
        string hearthCheck = hearth == null ? "hearth: NONE found"
            : wood.IsGrillFire(hearth) ? "hearth lookup picked a Kitchen-Grill fire (BAD)"
            : "hearth lookup ok";
        float closest = float.MaxValue;
        foreach (WoodPileState addon in wood.AddonsOf(kitchen))
        {
            if (addon.kind != PileKind.Grill)
                continue;
            CampfireState gf = wood.GrillFireOf(addon);
            CampfireState real = wood.KitchenHearthOf(kitchen);
            if (gf != null && real != null)
                closest = Mathf.Min(closest, Vector3.Distance(gf.position, real.position));
        }
        string gap = closest == float.MaxValue ? $"no {WoodManager.PileName(PileKind.Grill)}" : $"{WoodManager.PileName(PileKind.Grill)} fire {closest:0.00} m from the hearth fire ({(closest > Setbacks.KitchenLayout.SlotMinHearthGap ? "ok" : "TOO CLOSE")})";
        return $"Kitchen {kitchen.id}: " + string.Join("; ", lines) + $" | {hearthCheck}; {gap}";
    }

    // Numpad *: for the nearest Covered Kitchen (any stage) within reach of a point, what the roof does there: is the roof in place, does it
    // shade a high sun, does it keep rain off the head, and is the hearth lit. Probes the kitchen's own centre, so it reads the same wherever you stand.
    public string DebugKitchenReport(Vector3 from, float reach)
    {
        WoodManager wood = WoodManager.Instance;
        WoodPileState best = null;
        float bestDistance = reach;
        if (wood != null)
        {
            foreach (WoodPileState pile in wood.Piles)
            {
                float d = Vector3.Distance(pile.position, from);
                if (pile.IsKitchen && d <= bestDistance)
                {
                    best = pile;
                    bestDistance = d;
                }
            }
        }
        if (best == null)
            return $"Kitchen: none within {reach:0} m";

        Vector3 centre = best.position + Vector3.up * 0.1f;
        bool roof = Physics.Raycast(centre, Vector3.up, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore) && !(hit.collider is TerrainCollider);
        float shaded = OverheadCover.SunBlocked(best.position + Vector3.up * 1.1f, 70f, 180f, 0f, 0f, 0f, out bool sunRoofed);
        bool shade = sunRoofed || shaded >= 0.99f;
        bool rain = OverheadCover.At(best.position + Vector3.up, 0.8f) >= 0.99f;
        CampfireState hearth = wood.KitchenHearthOf(best);
        string hearthText = hearth == null ? "none" : hearth.lit ? $"lit ({hearth.fuelHours:0.#} h of fuel)" : $"out ({hearth.fuelHours:0.#} h of fuel)";
        string covered = hearth == null ? "" : $", Bow Drill covered {(OverheadCover.Roofed(hearth.position + Vector3.up * 0.3f) ? "yes" : "no")}";
        string where = Setbacks.KitchenLayout.UnderRoof(best.position, best.yaw, from) ? ", you are under the roof" : "";
        return $"Kitchen ({WoodManager.PileName(best.kind)}): roof {(roof ? $"present ({hit.distance + 0.1f:0.0} m up)" : "absent")}, shade {(shade ? "yes" : "no")} (high sun), rain-sheltered {(rain ? "yes" : "no")}, hearth {hearthText}{covered}{where}";
    }

    // mode: 0 empty it, 1 fill it, 2 flood-contaminate it.
    public void DebugSetWell(WoodPileState well, int mode)
    {
        if (mode == 2)
            well.contaminatedHours = wellContaminatedHours;
        else
            well.litres = mode == 1 ? NumbersOf(well).bufferLitres : 0;
        recoveryCarry.Remove(well.id);
        WoodManager.Instance.NotifyChanged(well);
    }

    public void DebugSetPit(WoodPileState outhouse, bool full)
    {
        outhouse.builtDay = full ? Today - outhousePitFillDays : Today;
        WoodManager.Instance.NotifyChanged(outhouse);
    }
#endif
}
