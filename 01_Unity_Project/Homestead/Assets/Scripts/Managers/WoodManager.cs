using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class WoodStack
{
    public string itemId;
    public int count;
    // The in-game day a batch was acquired (perishables: so the Spoilage System can still age it) or, for wood, last made wet
    // (WoodMoisture); kept while it is stored. 0 is "no stamp": food from before this existed, wood that is dry.
    public int day;
    // The Drying Rack (appended, so older saves load 0): dry daylight hours this fresh batch has had on the rack (DryingRules).
    public float dried;
}

[Serializable]
public class FelledTree
{
    public int index;         // the tree's place in the terrain's original tree list
    public bool stump;        // hardwoods leave a stump; a cut shrub leaves nothing
    // Tree Regrowth (appended, so older saves load 0): the in-game day it was felled plus one. 0 is "not stamped yet": a save from before regrowth, whose
    // spots take the first day they are seen (RegrowRules.StampFor). The entry is dropped once the tree has grown back (a year later).
    public int fellStamp;
}

// Felled: what a felled tree left, gone once emptied. The rest are player-built storage that stay put, empty or not:
// Wood_Gathering_System.md's Wood Pile and Rock Pile, and Primitive_Storage_System.md's Water Barrel, Food Cache,
// Storage Bin and Tool Rack. Tent, LeanTo and Cabin aren't storage but shelters to sleep in (Building_Housing_System.md's
// Sleep System and Small Cabin), placed and saved the same way. CabinSite is a Wood-Pile-style accumulator — deposited
// into over multiple trips, then converted in place into a real Cabin once fully stocked (WoodManager.CompleteCabin).
// TarpShelter is a pitched Tarp (Mike, 2026-10-09): a shelter like the Tent, but the cheapest tier.
// RainBarrel is a Water Barrel stood at a Small Cabin's long-wall eave that fills itself from that roof slope in rain
// (Water_System.md's Rainwater Collection; WoodManager.CollectRain).
// WellSite, Well and Outhouse are Structures Slice 1 (WellsAndOuthouses, PlacedStructure): a WellSite is a staged build (dig, line,
// cap) that turns into a Well in place, like CabinSite into Cabin; an OuthouseSite is a staged site too (materials over trips, no dig)
// that turns into an Outhouse, a shack with a pit that fills. Any build over ~15 kg of materials is staged (WellsAndOuthouses.IsStagedSite):
// that now includes the WaterBarrelSite, RainBarrelSite and FoodCacheSite, which turn into the (unchanged) WaterBarrel, RainBarrel and FoodCache.
// Phase B adds the Wood Shed: a WoodShedSite (staged, 24 kg) that turns into a WoodShed, a roofed rack drawn and used like a Wood Pile
// (WoodPile, the transfer screen) whose wood is never rained on and so seasons from wet to dry (WoodMoisture).
// Phase C adds the Covered Outdoor Kitchen: a staged site in two stages (KitchenSite: the hearth, Stone and Clay; then KitchenRoofSite: the roof,
// Logs, Branches and Tall Grass) that turns into a Kitchen, a roof on posts over a stone hearth that is an ordinary Campfire (CampfireState).
// Kitchen add-ons, batch 1: Countertop, Shelving, Grill (a Wood-Fired Grill: a second furnished fire) and SlopSink stand in the four fixed slots of a finished Kitchen
// (Setbacks.KitchenLayout; WoodManager.AddonSlots). Single-step builds with the Hammer; the slot is just their position, so there is no parent link saved.
// (Saved as numbers, so new kinds go on the end.)
public enum PileKind { Felled, WoodStorage, RockStorage, WaterBarrel, FoodCache, StorageBin, Tent, LeanTo, Cabin, CabinSite, ToolRack, TarpShelter, RainBarrel, WellSite, Well, Outhouse, OuthouseSite, WaterBarrelSite, RainBarrelSite, FoodCacheSite, WoodShedSite, WoodShed, KitchenSite, KitchenRoofSite, Kitchen, Countertop, Shelving, Grill, SlopSink, LeachHopperSite, LeachHopper, HandCartSite, HandCart, WorkshopSite, Workshop, PotterSite, PotterShed, KilnSite, Kiln, CharcoalPitSite, CharcoalPit, BloomerySite, Bloomery, SmithySite, Smithy, CompostBin, DryingRack, SmokehouseSite, Smokehouse, RootCellarSite, RootCellar, SawPitSite, SawPit, SaltBarrel, HideFrame, TanningVat, SawmillSite, Sawmill, GardenBed, TanningVatSite, RaisedBedSite, WattleFence, DeerFence, FenceGate, ColdFrameSmall, ColdFrameMedium, ColdFrameLarge, HoopHouseSiteSmall, HoopHouseSiteMedium, HoopHouseSiteLarge, HoopHouseSmall, HoopHouseMedium, HoopHouseLarge, GlassHouseSiteSmall, GlassHouseSiteMedium, GlassHouseSiteLarge, GlassHouseSmall, GlassHouseMedium, GlassHouseLarge, SeedlingBench, GreenhouseStove, PropaneHeater, WaterBarrels, HoseBib, HoseReel, HandPump, FuelPump, VentOpener, DeliveryPad, PoleBarnSiteSmall, PoleBarnSiteMedium, PoleBarnSiteLarge, PoleBarnSmall, PoleBarnMedium, PoleBarnLarge, DrilledWellSite, DrilledWell, PowerShed, SolarRack, Generator, ThermostatController, ElectricHeater, SinkFaucet, BatteryCharger, PowerShedSite, CabinPropaneHeater, CabinElectricHeater, ChickenCoopSite, ChickenCoopKitSite, ChickenCoop, ProcessingStation, GoatShedSite, GoatShed, MilkStand, RabbitrySite, Rabbitry, SplitRailFence, FenceSite, FenceSupply, CabinBlueprintSite, ModularCabin, StepLadder6, StepLadder8, StepLadder10, RoughStool, Chair, Table, EndTable, BedRough, BedMattress, BedStore, CabinWoodStove, CabinFireplace, WallToolRack, DirtHeap,
    CabinShutters, CabinFlowerBoxes, CabinPorch,   // the cabin add-ons (2026-12-26): laid out on the modular cabin, no pile of their own
    TrenchSpoil }   // a trench's spoil bank (2026-12-27): its earth and the Stone dug with it, drawn along the trench (Earthworks)

[Serializable]
public class WoodPileState
{
    public int id;
    public PileKind kind;
    public Vector3 position;
    public float yaw;
    public List<WoodStack> contents = new List<WoodStack>();
    // Structures Slice 1 (appended, so older saves load these as 0): a Well's litres in its buffer and the hours its water stays
    // Unsafe after a flood; a Well site's dig progress (0-1); the in-game day an Outhouse's pit was dug.
    public int litres;
    public float contaminatedHours;
    public float digProgress;
    public int builtDay;
    // A staged site pounded with the Hammer (0-1; WellsAndOuthouses.BuildBlow). Above 0 its delivered materials are locked in. Appended, so older saves load 0.
    public float buildProgress;
    // Well Water Table B3 (appended, so older saves load 0): metres to the water where a Well Site was placed (WellWater). It sets the well's dig,
    // Stone, buffer and recovery for good. 0 is a well from before depth existed: it keeps today's numbers (WellWater's Legacy result).
    public float depthToWater;
    // Potash B (appended, so older saves load 0): a Leach Hopper's game hours still to leach (PotashRules.LeachGameHours when a batch is loaded, 0 when none
    // is running). The Ash waiting and the Lye ready are in contents.
    public float leachHours;
    // Leach Hopper stocking (appended, so older saves load 0): the litres of water stored in the hopper, waiting for a batch to start (PotashRules.HopperWaterCapacity), and the Lye the
    // running batch will make (the Ash beyond it is stock for the next batch). A batch running with hopperBatch 0 is from before the field: the whole Ash count is the batch.
    public int hopperWater;
    public int hopperBatch;
    // Workshop W1(a1) (appended, so older saves load these empty): the piece the Workshop's bench is making (an item id, empty when idle) and the game hours still to go
    // (WorkshopRules). The stock and any finished piece are in contents.
    public string jobItem;
    public float jobHours;
    // Pottery P1 (appended, so older saves load 0): how many pieces the Potter's Shed is shaping in its one job (0 or missing means 1; PotteryRules.SavedCount). The job's item is jobItem.
    public int jobCount;
    // Gardening GB1 (appended, so older saves load 0): a Garden Bed's soil moisture (0 dry to 1 soaked), the damage its crop has taken (0 to 1), its flags (GardenRules.FlagDead,
    // FlagDryBeans) and the picks taken from it. The crop growing is jobItem and its growing days jobHours; whether it is dug is digProgress (GardenRules).
    public float soilMoisture;
    public float cropDamage;
    public int cropFlags;
    public int picksTaken;
    public float soilSpent;   // Gardening GB2: how worn a Garden Bed's soil is, 0 rich (a bed from before GB2) to 1 spent (GardenRules)
    public float chillDays;   // Gardening GB3b: the cold days a carrot or kale square saved for seed has had over winter (GardenRules.ChillDaysNeeded)
    // Fence Layout (Fence_Layout_and_Supply.md, appended so older saves load 0): a Fence Site's FenceRules.Type once built, and the type of the line it was laid in
    // (a Gate in a split rail line is made of Logs). Its length is in jobHours, as a panel's is.
    public int fenceSiteType;
    public int fenceLineType;
    // A modular building site's pieces: built or not, Hammer progress, what is stocked in each (docs/superpowers/specs/2026-12-11-modular-buildings-design.md).
    // Empty for every other pile, and for piles saved before modular buildings.
    public List<BlueprintPieceState> blueprintPieces = new List<BlueprintPieceState>();
    // The add-ons laid out on a finished modular building ("fireplace", docs/superpowers/specs/2026-12-19-stone-fireplace-design.md). Null in a
    // save from before add-ons: read as none (WoodManager.HasAddOn).
    public List<string> addOns;

    public int Count(string itemId)
    {
        int total = 0;
        foreach (WoodStack stack in contents)
            if (stack.itemId == itemId)
                total += stack.count;
        return total;
    }

    // The Kiln (Pottery P2): the shelf-space units of dry pieces loaded, and whether it can be loaded (not firing, no fired piece waiting).
    public int KilnSpaceUsed()
    {
        int used = 0;
        foreach (WoodStack stack in contents)
            if (PotteryRules.TryFind(stack.itemId, out PotteryRules.Recipe recipe))
                used += recipe.space * stack.count;
        return used;
    }

    public bool KilnFiring => !string.IsNullOrEmpty(jobItem);

    // Fired pieces and Ash waiting to be collected.
    public int KilnWaiting
    {
        get
        {
            int n = 0;
            foreach (WoodStack stack in contents)
                if (PotteryRules.IsFired(stack.itemId) || stack.itemId == PotteryRules.AshId)
                    n += stack.count;
            return n;
        }
    }

    public bool KilnOpen => !KilnFiring && KilnWaiting <= 0;

    // The Charcoal Pit (Metalworking M1): burning is jobItem (CharcoalRules.BurnMarker); the Logs loaded and the Charcoal waiting are stacks in contents.
    public bool PitBurning => jobItem == CharcoalRules.BurnMarker;
    public int PitLogs => Count(CharcoalRules.LogsId);
    public int PitCharcoal => Count(CharcoalRules.CharcoalId);
    public bool PitOpen => !PitBurning && PitCharcoal <= 0;

    // The Bloomery (Metalworking M2): a smelt is jobItem (BloomeryRules.SmeltMarker) with jobCount Bars and jobHours left; the Ore and Charcoal in contents are STOCK for the next smelt
    // (a smelt takes what it uses out when it starts), and the Iron Bars in contents are waiting to be collected.
    public bool SmeltRunning => jobItem == BloomeryRules.SmeltMarker;
    public int BloomeryOre => Count(BloomeryRules.OreId);
    public int BloomeryCharcoal => Count(BloomeryRules.CharcoalId);
    public int BloomeryBars => Count(BloomeryRules.BarId);

    // The Smokehouse (Food_Spoilage_and_Preservation.md 5, slice 5): a load is jobItem (SmokeRules.SmokeMarker) with jobHours of smoke left and jobCount hours left in the
    // Firewood burning; the raw meat and fish, the Firewood and the smoked food waiting are stacks in contents (the food keeps its freshness stamps).
    public bool SmokeRunning => jobItem == SmokeRules.SmokeMarker;
    public int SmokeFirewood => Count(SmokeRules.FirewoodId);
    public int SmokedMeat => Count(SmokeRules.SmokedMeatId);
    public int SmokedFish => Count(SmokeRules.SmokedFishId);
    public int SmokedHides => Count(SmokeRules.BuckskinId) + Count(SmokeRules.TannedFursId);
    // The room the load takes, in pieces of meat (a Soft Hide takes 2: SmokeRules.RoomOf).
    public int SmokeRaw
    {
        get
        {
            int n = 0;
            foreach (WoodStack stack in contents)
                if (SmokeRules.Smokes(stack.itemId))
                    n += stack.count * SmokeRules.RoomOf(stack.itemId);
            return n;
        }
    }

    // The Smithy (Metalworking M3): like the Workshop's bench, a running job is jobItem (the good's item id) with jobHours left; the Iron Bars and Charcoal in contents are the forge's
    // stock (a job takes its Bar and Charcoal out when it starts) and a finished good waits in contents until it is taken.
    public int SmithyBars => Count(SmithyRules.BarId);
    public int SmithyCharcoal => Count(SmithyRules.CharcoalId);

    public int Total
    {
        get
        {
            int total = 0;
            foreach (WoodStack stack in contents)
                total += stack.count;
            return total;
        }
    }

    // Adds to the batch from the same day (perishables and wood stay apart by day; everything else is day 0).
    public void Add(string itemId, int count, int day = 0)
    {
        if (count <= 0)
            return;
        foreach (WoodStack stack in contents)
        {
            // On a Drying Rack, a batch already drying keeps its own progress: fresh food hung later starts a batch of its own.
            if (stack.itemId == itemId && stack.day == day && (kind != PileKind.DryingRack || stack.dried <= 0f))
            {
                stack.count += count;
                return;
            }
        }
        contents.Add(new WoodStack { itemId = itemId, count = count, day = day });
    }

    public void Remove(string itemId, int count) => Take(itemId, count);

    // Merges batches of one item that share a stamp (after SpoilageManager re-stamps food from an older save).
    public void MergeSameDay()
    {
        for (int i = contents.Count - 1; i > 0; i--)
            for (int j = 0; j < i; j++)
                if (contents[j].itemId == contents[i].itemId && contents[j].day == contents[i].day)
                {
                    contents[j].count += contents[i].count;
                    contents.RemoveAt(i);
                    break;
                }
    }

    // Takes up to count, oldest batches first, and returns what was taken as (day, count) batches.
    public List<WoodStack> Take(string itemId, int count)
    {
        var taken = new List<WoodStack>();
        while (count > 0)
        {
            int index = -1;
            for (int i = 0; i < contents.Count; i++)
                if (contents[i].itemId == itemId && (index < 0 || contents[i].day < contents[index].day))
                    index = i;
            if (index < 0)
                break;
            WoodStack stack = contents[index];
            int n = Mathf.Min(count, stack.count);
            stack.count -= n;
            count -= n;
            taken.Add(new WoodStack { itemId = itemId, count = n, day = stack.day });
            if (stack.count <= 0)
                contents.RemoveAt(index);
        }
        return taken;
    }

    // Re-stamps every wood batch to a day (rain wets it: today; marked dry: 0), merging the batches of one item that now share a day.
    // Returns whether any batch changed.
    public bool RestampWood(int day)
    {
        bool changed = false;
        foreach (WoodStack stack in contents)
        {
            if (WoodManager.IsWood(stack.itemId) && stack.day != day)
            {
                stack.day = day;
                changed = true;
            }
        }
        if (changed)
            MergeBatches();
        return changed;
    }

    // Seasons the wood a number of days further along (WoodMoisture.Aged): the debug "advance seasoning" and nothing else.
    public void AgeWood(int days)
    {
        foreach (WoodStack stack in contents)
            if (WoodManager.IsWood(stack.itemId))
                stack.day = WoodMoisture.Aged(stack.day, days);
        MergeBatches();
    }

    void MergeBatches()
    {
        for (int i = contents.Count - 1; i > 0; i--)
        {
            for (int j = 0; j < i; j++)
            {
                if (contents[j].itemId == contents[i].itemId && contents[j].day == contents[i].day)
                {
                    contents[j].count += contents[i].count;
                    contents.RemoveAt(i);
                    break;
                }
            }
        }
    }

    // How many of an item stored here are wet and how many dry, on a given day.
    public void CountMoisture(string itemId, int today, int seasoningDays, out int wet, out int dry)
    {
        wet = dry = 0;
        foreach (WoodStack stack in contents)
        {
            if (stack.itemId != itemId)
                continue;
            if (WoodMoisture.IsDry(stack.day, today, seasoningDays))
                dry += stack.count;
            else
                wet += stack.count;
        }
    }

    public bool IsEmpty => contents.Count == 0;
    public bool IsRock => kind == PileKind.RockStorage;
    public bool IsShelter => kind == PileKind.Tent || kind == PileKind.LeanTo || kind == PileKind.Cabin || kind == PileKind.TarpShelter || kind == PileKind.ModularCabin;
    public bool IsWoodPile => kind == PileKind.Felled || kind == PileKind.WoodStorage;
    // A pile of wood with no roof, which rain wets (WoodManager.RainOnOpenPiles); the Wood Shed keeps its wood dry.
    public bool IsOpenWoodPile => IsWoodPile;
    public bool IsWoodShed => kind == PileKind.WoodShed;
    // Drawn and handled by PlacedStructure, not WoodPile or Shelter.
    public bool IsPlacedStructure => kind == PileKind.WellSite || kind == PileKind.Well || kind == PileKind.DrilledWellSite || kind == PileKind.DrilledWell || PowerStructures.IsPowerKind(kind) || PoweredUpgrades.IsKind(kind) || kind == PileKind.BatteryCharger || kind == PileKind.PowerShedSite || CabinHeat.IsKind(kind) || kind == PileKind.Outhouse || kind == PileKind.Kitchen || kind == PileKind.Countertop || kind == PileKind.Grill || kind == PileKind.SlopSink || kind == PileKind.LeachHopper || kind == PileKind.Workshop || kind == PileKind.PotterShed || kind == PileKind.Kiln || kind == PileKind.CharcoalPit || kind == PileKind.Bloomery || kind == PileKind.Smithy || kind == PileKind.Smokehouse || kind == PileKind.SawPit || kind == PileKind.HideFrame || kind == PileKind.TanningVat || kind == PileKind.Sawmill || kind == PileKind.GardenBed || WoodManager.IsFenceLike(kind) || WoodManager.IsColdFrame(kind) || WoodManager.IsWalkIn(kind) || kind == PileKind.SeedlingBench || WoodManager.IsHeatKind(kind) || WateringFittings.IsWaterKind(kind) || kind == PileKind.VentOpener || WellsAndOuthouses.IsStagedSite(kind) || kind == PileKind.ChickenCoop || kind == PileKind.ProcessingStation || kind == PileKind.GoatShed || kind == PileKind.MilkStand || kind == PileKind.Rabbitry;
    public bool IsKitchen => kind == PileKind.KitchenSite || kind == PileKind.KitchenRoofSite || kind == PileKind.Kitchen;
    // A Countertop, Shelving, Grill or Slop Sink: stands in one of a finished Kitchen's four fixed slots (Setbacks.KitchenLayout).
    public bool IsKitchenAddon => WoodManager.IsKitchenAddon(kind);
    public bool IsSlopSink => kind == PileKind.SlopSink;
    public bool IsBuilt => kind != PileKind.Felled;
    // Both barrels hold water by the litre under one shared cap (WoodManager.CapacityOf).
    public bool IsWaterBarrel => kind == PileKind.WaterBarrel || kind == PileKind.RainBarrel;

    // What this pile will take in: each kind of storage takes only its own category (Primitive_Storage_System.md).
    // A CabinSite only takes what Small Cabin still needs — once a material reaches its required amount, it stops
    // accepting more of that one (same idea as the Water Barrel's litre cap, just tracked per material instead of
    // one shared total).
    public bool Accepts(string itemId)
    {
        switch (kind)
        {
            case PileKind.RockStorage: return itemId == WoodManager.StoneId;
            case PileKind.DirtHeap: // terrain digging: R heaps Dirt back on; its Stone only ever comes off
            case PileKind.TrenchSpoil: return itemId == DirtRules.DirtId; // a trench's spoil bank (2026-12-27) the same
            case PileKind.WaterBarrel:
            case PileKind.RainBarrel: return WoodManager.IsWater(itemId);
            case PileKind.FoodCache: return WoodManager.IsStorableFood(itemId);
            case PileKind.StorageBin: return WoodManager.IsDryGoods(itemId);
            // The Fence Supply (Fence_Layout_and_Supply.md) holds what fences are made of; fence sites within 50 m build from it.
            case PileKind.FenceSupply: return System.Array.IndexOf(FenceRules.SupplyItems, itemId) >= 0;
            case PileKind.SaltBarrel: return WoodManager.IsDryGoods(itemId); // Salt and the same dry goods, up to SaltBarrelRules.CapacityKg (WoodPile.RoomFor)
            case PileKind.CompostBin: return CompostRules.Accepts(itemId); // Rot and Tall Grass (Food_Spoilage_and_Preservation.md 2)
            case PileKind.DryingRack: return DryingRules.Accepts(itemId);  // fresh fruit, mushrooms, meat and fish, and dried food (section 3)
            case PileKind.Shelving: return WoodManager.IsDryGoods(itemId) || WoodManager.IsStorableFood(itemId);
            case PileKind.ToolRack: return WoodManager.IsTool(itemId);
            case PileKind.WallToolRack: return WallRackRules.Holds(itemId, WoodManager.IsTool(itemId));   // tools, Battery Packs and a Battery Charger (2026-12-23)
            case PileKind.DeliveryPad: return !WoodManager.IsWater(itemId); // Trading Post deliveries, and anything put back (slice D1)
            // A set-up Table or End Table (2026-12-18): a few of anything on top, up to FurnitureRules.TableSlots (WoodPile.RoomFor).
            case PileKind.Table:
            case PileKind.EndTable: return !WoodManager.IsWater(itemId);
            case PileKind.DrilledWellSite:
            case PileKind.DrilledWell: return false; // the driller brings everything (slice P2)
            case PileKind.PowerShed:
            case PileKind.SolarRack:
            case PileKind.Generator: return false; // R puts batteries, panels or Gasoline in (PowerStructures), not the store screen (slice E1)
            case PileKind.ThermostatController:
            case PileKind.ElectricHeater:
            case PileKind.SinkFaucet: return false; // nothing is stored in them (slice E2)
            case PileKind.BatteryCharger: return false; // R puts empty packs on it (CordlessTools, slice E3)
            case PileKind.PowerShedSite: return false; // R leaves power parts for the electrician (ElectricianSite, slice E4)
            case PileKind.CabinPropaneHeater:
            case PileKind.CabinElectricHeater: return false; // R loads its tanks or sets it (CabinHeat, slice H1)
            case PileKind.CabinSite:
                return WoodManager.Instance != null && Array.IndexOf(WoodManager.CabinMaterialIds, itemId) >= 0 &&
                       Count(itemId) < WoodManager.Instance.CabinRequired(itemId);
            case PileKind.WellSite:
            case PileKind.OuthouseSite:
            case PileKind.WaterBarrelSite:
            case PileKind.RainBarrelSite:
            case PileKind.FoodCacheSite:
            case PileKind.KitchenSite:
            case PileKind.KitchenRoofSite:
            case PileKind.LeachHopperSite:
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
            case PileKind.PoleBarnSiteSmall:
            case PileKind.PoleBarnSiteMedium:
            case PileKind.PoleBarnSiteLarge:
            case PileKind.ChickenCoopSite:
            case PileKind.ChickenCoopKitSite:
            case PileKind.GoatShedSite:
            case PileKind.RabbitrySite:
            case PileKind.WoodShedSite: return WellsAndOuthouses.SiteAccepts(this, itemId);
            // The Chicken Coop (L1a): R fills its feeder and waterer (ChickenCoop); nothing is stored in it.
            case PileKind.ChickenCoop: return false;
            // The Processing Station (L1d): R loads Firewood and water itself (ProcessingStation).
            case PileKind.ProcessingStation: return false;
            // The Goat Shed (L2a): R fills its hay rack and trough itself (GoatShed).
            case PileKind.GoatShed: return false;
            // The Milk Stand (L2b): nothing is stored in it.
            case PileKind.MilkStand: return false;
            // The Rabbitry (L3): R fills its rack, feeder, greens box and crocks itself (Rabbitry).
            case PileKind.Rabbitry: return false;
            // A Pole Barn (B1a) stores anything but water, up to BarnRules.CapacityKg by weight (WoodPile.RoomFor).
            case PileKind.PoleBarnSmall:
            case PileKind.PoleBarnMedium:
            case PileKind.PoleBarnLarge: return !WoodManager.IsWater(itemId);
            // The Workshop's bench takes Logs, Branches and Cordage up to WorkshopRules' caps (its finished piece is not something to put back).
            case PileKind.Workshop: return WorkshopRules.Accepts(itemId, Count(itemId));
            // The Potter's Shed takes Clay and Sand up to PotteryRules' caps (its shelf is not something to put back).
            case PileKind.PotterShed: return PotteryRules.Accepts(itemId, Count(itemId));
            // The Kiln takes dry pieces up to its space and Firewood up to the fixed 10, but not while it is firing or fired pieces are waiting (PotteryRules.KilnAccepts).
            case PileKind.Kiln: return KilnOpen && PotteryRules.KilnAccepts(itemId, KilnSpaceUsed(), Count(PotteryRules.FirewoodId));
            // The Charcoal Pit takes Logs up to CharcoalRules.LogsCap, but not while it burns or Charcoal waits (its Charcoal is not something to put back).
            case PileKind.CharcoalPit: return PitOpen && itemId == CharcoalRules.LogsId && PitLogs < CharcoalRules.LogsCap;
            // The Bloomery takes Ore and Charcoal separately and at any time, each up to its cap of 4, even while it smelts (the Iron Bars it makes are not something to put back).
            case PileKind.Bloomery:
                return (itemId == BloomeryRules.OreId && BloomeryOre < BloomeryRules.OreCap) || (itemId == BloomeryRules.CharcoalId && BloomeryCharcoal < BloomeryRules.CharcoalCap);
            // The Smithy's forge takes Iron Bars and Charcoal up to SmithyRules' caps (its finished goods are not something to put back).
            case PileKind.Smithy: return SmithyRules.Accepts(itemId, Count(itemId));
            // The Smokehouse takes raw meat and fish between loads (up to 20 pieces) and Firewood at any time (up to 12); its smoked food is not something to put back.
            case PileKind.Smokehouse: return SmokeRules.Accepts(itemId, SmokeRaw, SmokeFirewood, SmokeRunning);
            // The Root Cellar (Food_Spoilage_and_Preservation.md 6) holds food only, like the Food Cache; its 300 kg is WoodPile's (by weight).
            case PileKind.RootCellar: return WoodManager.IsStorableFood(itemId);
            // The Saw Pit takes Logs to saw (up to 6); its Lumber is not something to put back.
            case PileKind.SawPit: return SawPitRules.Accepts(itemId, Count(SawPitRules.LogsId) + Count(SawPitRules.PeeledLogId));
            // The Sawmill (Saw_Pit_Sawmill_and_Salt_Barrel.md 2) takes Logs to saw (up to 20); its Lumber is not something to put back.
            case PileKind.Sawmill: return SawmillRules.Accepts(itemId, Count(SawmillRules.LogsId));
            // A Garden Bed (Gardening_Basics.md) is planted with the Hoe and harvested with E; nothing is stored in it.
            case PileKind.GardenBed: return false;
            // Garden fences (GB4a) hold nothing.
            case PileKind.WattleFence:
            case PileKind.DeerFence:
            case PileKind.FenceGate:
            case PileKind.SplitRailFence:
            case PileKind.FenceSite: return false;
            // Cold Frames (Greenhouses G1): their soil is their own Garden Beds; the frame holds nothing.
            case PileKind.ColdFrameSmall:
            case PileKind.ColdFrameMedium:
            case PileKind.ColdFrameLarge: return false;
            // Hoop Houses (G2): likewise, their beds are their own Garden Beds.
            case PileKind.HoopHouseSmall:
            case PileKind.HoopHouseMedium:
            case PileKind.HoopHouseLarge: return false;
            // Glass Greenhouses (G3) and their seedling benches: the beds are Garden Beds and a bench's tray is sown with E.
            case PileKind.GlassHouseSmall:
            case PileKind.GlassHouseMedium:
            case PileKind.GlassHouseLarge:
            case PileKind.SeedlingBench: return false;
            // Greenhouse heat (G4): R loads the stove and heater through their own code (GreenhouseHeat), not the store's deposit.
            case PileKind.GreenhouseStove:
            case PileKind.PropaneHeater:
            case PileKind.WaterBarrels: return false;
            // The watering fittings and pumps (G5): their water and fuel go in through their own code (WateringFittings).
            case PileKind.HoseBib:
            case PileKind.HoseReel:
            case PileKind.HandPump:
            case PileKind.FuelPump:
            case PileKind.VentOpener: return false;
            // The Hand Cart (Vehicles_and_Hauling.md, Phase 1): bulk building goods only, and held to CartRules.CapacityKg by weight in WoodPile
            // (this answers "is it the kind of thing the cart takes"; whether it still fits is the weight check).
            case PileKind.HandCart: return CartRules.Carries(itemId);
            case PileKind.HandCartSite: return WellsAndOuthouses.SiteAccepts(this, itemId);
            case PileKind.Countertop:
            case PileKind.Grill:
            case PileKind.SlopSink:
            case PileKind.LeachHopper:
            case PileKind.Kitchen:
            case PileKind.Well:
            case PileKind.Outhouse:
            case PileKind.Tent:
            case PileKind.LeanTo:
            case PileKind.TarpShelter:
            case PileKind.Cabin:
            case PileKind.ModularCabin:
            case PileKind.CabinBlueprintSite: return false;
            default: return WoodManager.IsWood(itemId);
        }
    }
}

[Serializable]
public struct WoodSaveData
{
    public List<FelledTree> felled;
    public List<WoodPileState> piles;
    public int nextPileId;
    public float snowLoadHours;
    public float stormAfterglow;
}

// Wood_Gathering_System.md (2026-09-26): trees felled with the Axe, and the wood they leave. The World's trees are
// terrain trees, so felling one takes it out of RuntimeTerrain's play-time copy of the terrain data — the terrain asset
// itself is never touched — and remembers it by its place in the original tree list, so it stays down across saves.
// Hardwoods leave a stump (a small object in the World); every felled tree leaves a wood pile at its base holding its
// Logs, Branches and Sticks, which the player carries off as they can (Logs are heavy) and can split into Firewood
// right there. Piles last until emptied.
//
// Primitive Storage (2026-09-26): the player can also build storage just in front of them from the Inventory and
// store things in it (R) and take them back (E) — the same pile as a felled tree's, made deliberate:
//   Wood Pile — 4 Sticks for a ground frame; wood.        Rock Pile — free; Stone.
//   Water Barrel — 3 Logs; up to 40 L of water, poured in from the Bucket and drawn off into it.
//   Food Cache — 2 Logs, 4 Branches; food, keeping each batch's age.   Storage Bin — 6 Branches, 6 Sticks; the rest.
    //   Tool Rack — 4 Branches, 4 Sticks; any Tool.
// Only the barrel has a limit; they're the stopgap until Building's storage buildings exist. No spoilage bonus.
//
// Shelters (Sleep System, 2026-09-26) are placed the same way: a Tent, from the one the player carries (not craftable —
// a starting-kit item), or a Lean-To from 8 Branches, 4 Sticks and 1 Cordage. Sleeping in one is Shelter's job; a Tent
// packs back up, a Lean-To comes down for some of its Branches. A Tarp Shelter pitches the Tarp the player carries
// (with 2 Sticks and 1 Cordage) and takes down for the Tarp and half the Sticks.
//
// Small Cabin (Building_Housing_System.md's first permanent residence, 2026-09-26): a two-phase build, not a one-trip
// BuildPile like everything above — Mike's call, so a first permanent residence costs real time and multiple trips
// rather than fitting in a single carry. Phase one places an empty CabinSite (free, no Hammer needed, but the same
// bigger clear site as the finished building — cabinFootprint, checked against both other piles and standing trees or
// un-dug stumps, the "automatic check the spot's clear" half of Site Preparation — and a bigger build distance so its
// footprint doesn't land on the player). Phase two is ordinary Wood-Pile storing (WoodPile/R and E), capped per
// material at what Small Cabin still needs (WoodPileState.Accepts, CabinRequired) — visibly growing as it fills, and
// freely takeable back out, nothing locked in early. Once every material's at its required amount, CompleteCabin (only
// with the Hammer equipped — the tool finally gates something, same "equip the tool for the job" pattern as the
// Axe/Pick Axe/Shovel) swaps the site in place for the real thing: permanent, no take-down unlike Tent/Lean-To, and
// furnished with a hearth — FireManager.BuildFurnished drops an unlit, unfuelled campfire inside it, on a stone slab, so
// Warmth-by-proximity and Cooking work exactly as they do at any other campfire, no new mechanic needed. Sleeping in
// it (Shelter) is the best tier yet, above the Tent.
//
// Stumps come out with the Primitive Shovel (AxeTool), leaving a Firewood's worth of root wood.
//
// Windthrow (Natural Tree Fall, 2026-09-26): standing hardwoods also come down on their own, anywhere on the property,
// exactly as if felled — pile, stump and crash — falling with the wind. The chance is rolled each in-game hour: rare
// on an ordinary day (about one a month), much likelier in a Thunderstorm (about one every eight storm hours) and for
// half a day after, and in late Winter and early Spring in proportion to how much snow fell that Winter.
//
// Yields scale with the tree's size and are Claude Code's first proposal, pending Mike's playtest:
//   broad hardwood (6.5 m) — about 2 Logs, 4 Branches, 5 Sticks; tall hardwood (9.5 m) — about 3 Logs, 3 Branches,
//   4 Sticks; understory shrub — 1 Branch, about 3 Sticks.
//
// Tree Regrowth (Mike, 2026-10-31; RegrowRules, Tree_Regrowth.md): a felled spot grows a tree back in one game year. It sprouts at day 14 and grows in 7-day
// steps, as a scaled copy of its original instance (originalTrees is never changed), so a half-grown tree takes half the blows and gives half the Logs.
// A stump left standing regrows; one dug out with the Shovel clears the spot for good. Everything is worked out from each spot's saved stamp and today's
// date (a daily tick that sets a flag, then one rebuild in the next Update), so skipping days or sleeping lands every spot where it belongs.
public class WoodManager : MonoBehaviour, ISaveable
{
    public const string LogsId = "logs";
    public const string BranchesId = "branches";
    public const string SticksId = "sticks";
    public const string StoneId = "stone";
    public const string TallGrassId = "tall_grass";
    public const string ClayId = "clay";
    public const string HammerId = "hammer";

    public static readonly string[] CabinMaterialIds = { LogsId, BranchesId, TallGrassId, StoneId, ClayId };

    public static readonly string[] WoodIds = { LogsId, BranchesId, SticksId, FireManager.FirewoodId, TanningVatRules.PeeledLogId };
    public static bool IsWood(string itemId) => Array.IndexOf(WoodIds, itemId) >= 0;

    // The four Kitchen add-ons: they stand in a finished Kitchen's fixed slots and nowhere else.
    public static bool IsKitchenAddon(PileKind kind) =>
        kind == PileKind.Countertop || kind == PileKind.Shelving || kind == PileKind.Grill || kind == PileKind.SlopSink;

    public static bool IsWater(string itemId) => WaterQualities.IsRawWater(itemId) || itemId == Cooking.PurifiedWaterId;

    // Food for the Food Cache: anything with a food value that isn't water.
    public static bool IsStorableFood(string itemId)
    {
        ItemDefinition item = ItemDatabase.Get(itemId);
        return item != null && item.IsFood && !IsWater(itemId);
    }

    // Everything else that isn't a tool: Cordage, hides, furs, feathers, arrows, rounds...
    public static bool IsDryGoods(string itemId)
    {
        ItemDefinition item = ItemDatabase.Get(itemId);
        return item != null && item.Category != ItemCategory.Tool && !IsWood(itemId) && itemId != StoneId &&
               !IsWater(itemId) && !IsStorableFood(itemId);
    }

    // Tools for the Tool Rack: Axe, Rifle, Bow, Fishing Rod, Bucket, Fish Trap, Pouch, and so on.
    public static bool IsTool(string itemId) => ItemDatabase.Get(itemId)?.Category == ItemCategory.Tool;

    // Terrain tree prototypes (PropertyTerrainBuilder): 0 broad hardwood, 1 tall hardwood, 2 understory shrub.
    public const int BroadHardwood = 0, TallHardwood = 1, Shrub = 2;

    public static WoodManager Instance { get; private set; }

    [Tooltip("Trunk radius of each prototype at scale 1 (matches the prefabs' capsule colliders).")]
    [SerializeField] float[] trunkRadius = { 0.3f, 0.27f, 0.5f };
    [Tooltip("How long the felled tree takes to fall, then lies before sinking away (seconds).")]
    [SerializeField, Min(0.1f)] float fallSeconds = 1.8f;
    [SerializeField, Min(0f)] float lieSeconds = 3f;

    [Header("Building storage piles")]
    [Tooltip("Sticks it takes to lay out a Wood Pile's frame. A Rock Pile is free.")]
    [SerializeField, Min(0)] int woodPileSticks = 4;
    [SerializeField, Min(1)] int barrelLitres = 40;
    [SerializeField, Min(0.5f)] float buildDistance = 1.8f;

    [Header("Rain Barrel (Water_System.md's Rainwater Collection)")]
    [Tooltip("Litres a Rain Barrel holds, twice the hand-filled Water Barrel.")]
    [SerializeField, Min(1)] int rainBarrelLitres = 80;
    [Tooltip("Logs to build one (8 kg each). No Cordage.")]
    [SerializeField, Min(1)] int rainBarrelLogCount = 3;
    [Tooltip("Branches to build one, so the load stays under the Encumbered limit.")]
    [SerializeField, Min(0)] int rainBarrelBranches = 2;
    [Tooltip("Share of the rain that falls on a roof slope that reaches the barrel (splash and evaporation take the rest). A placeholder, not a sourced figure.")]
    [SerializeField, Range(0f, 1f)] float rainEfficiency = 0.8f;
    [Tooltip("A Rain Barrel's centre must stand this far to this far (metres) outside the roof's edge, along the cabin's long walls. The minimum keeps it clear of the wall.")]
    [SerializeField, Min(0f)] float eaveMinOutside = 0.45f;
    [SerializeField, Min(0f)] float eaveMaxOutside = 1.2f;
    [Tooltip("Rain Barrels can stand this close to each other (metres), so three fit along one slope.")]
    [SerializeField, Min(0.5f)] float rainBarrelSpacing = 1.2f;
    [Tooltip("Piles and campfires can't be built closer together than this (metres).")]
    [SerializeField, Min(0f)] float minSpacing = 2f;
    [SerializeField, Range(0f, 60f)] float maxSlope = 30f;

    // Quantities went back to the original, more substantial first pass once building moved to a staged CabinSite
    // (Mike's call, 2026-09-27): a single-trip 35 kg recipe made a first permanent residence cost less than a Lean-To.
    // Nothing here needs to fit in one carry any more, so it's sized for what a real log cabin's worth of materials
    // should feel like, not what 45 kg allows.
    [Header("Small Cabin")]
    [SerializeField, Min(1)] int cabinLogs = 20;
    [SerializeField, Min(1)] int cabinBranches = 10;
    [SerializeField, Min(1)] int cabinTallGrass = 15;
    [Tooltip("Stone for the whole cabin — its own foundation plus the stove's extra hearth stone.")]
    [SerializeField, Min(1)] int cabinStone = 12;
    [Tooltip("Clay for the stove's hearth, mortaring the stone under the indoor fire.")]
    [SerializeField, Min(1)] int cabinClay = 6;
    [Tooltip("How far in front of the player a Small Cabin site goes — further than other piles so its footprint clears them.")]
    [SerializeField, Min(1f)] float cabinBuildDistance = 3.5f;
    [Tooltip("A Small Cabin's clearance: kept clear of other piles and standing trees, checked automatically as its Site Preparation.")]
    [SerializeField, Min(1f)] float cabinFootprint = 3.2f;
    [Tooltip("How close the player needs to be to a CabinSite to complete it from the Inventory screen (metres).")]
    [SerializeField, Min(1f)] float cabinCompleteReach = 6f;

    readonly List<FelledTree> felled = new List<FelledTree>();
    // Spots with no tree standing: cut ones waiting to sprout, and dug-out ones (cleared). A sprouting tree is NOT in here: it stands, scaled by `growth`.
    readonly HashSet<int> felledSet = new HashSet<int>();
    // Tree index -> growth (0.08 to 0.934) of each regrowing tree. Not saved: worked out again from the stamps (RegrowTick).
    readonly Dictionary<int, float> growth = new Dictionary<int, float>();
    // Ground kept clear of regrowth (cleared fields, later farming): id -> (centre, radius). Not saved; whoever registers a zone owns it and registers it again.
    readonly Dictionary<int, (Vector3 centre, float radius)> clearedGround = new Dictionary<int, (Vector3 centre, float radius)>();
    int nextClearedGroundId = 1;
    bool regrowDirty;
    bool timeSubscribed;
    readonly List<WoodPileState> piles = new List<WoodPileState>();
    readonly Dictionary<int, GameObject> pileViews = new Dictionary<int, GameObject>();
    readonly List<GameObject> stumps = new List<GameObject>();
    int nextPileId = 1;

    // The World's terrain while it's loaded.
    Terrain terrain;
    TerrainData data;
    TreeInstance[] originalTrees;
    readonly Dictionary<Vector2Int, List<int>> grid = new Dictionary<Vector2Int, List<int>>();
    const float CellSize = 4f;

    public event Action<WoodPileState> PileChanged;
    // Raised when a save has been loaded into the piles (terrain digging: GroundCuts opens the saved cuts again).
    public event Action Restored;

    public IReadOnlyList<WoodPileState> Piles => piles;

    // The view built for a pile (its WoodPile or PlacedStructure), or null (slice F1: the forest floor is cleared under it).
    public GameObject ViewOf(int id) => pileViews.TryGetValue(id, out GameObject view) ? view : null;
    public int WoodPileSticks => woodPileSticks;
    public int BarrelLitres => barrelLitres;

    // Litres a water barrel of this kind holds (0 for anything that isn't one).
    public int CapacityOf(PileKind kind) =>
        kind == PileKind.RainBarrel ? rainBarrelLitres : kind == PileKind.WaterBarrel ? barrelLitres
        : kind == PileKind.SlopSink && WellsAndOuthouses.Instance != null ? WellsAndOuthouses.Instance.slopSinkLitres : 0;

    // Rain that fell on a roof slope but fits no barrel's whole litre yet, per barrel (not saved: under a litre is lost on load).
    readonly Dictionary<int, float> rainCarry = new Dictionary<int, float>();
    bool rainSubscribed;

    [Header("Windthrow (chance per in-game hour)")]
    [SerializeField, Min(0f)] float windthrowBase = 1f / 720f;
    [SerializeField, Min(0f)] float windthrowStorm = 0.12f;
    [SerializeField, Min(0f)] float windthrowAfterStorm = 0.03f;
    [Tooltip("Hours after a Thunderstorm that trees stay likelier to fall.")]
    [SerializeField, Min(0f)] float afterStormHours = 12f;
    [Tooltip("Extra chance at a full Winter's snow load, and the snow hours that count as full.")]
    [SerializeField, Min(0f)] float windthrowSnowLoad = 0.03f;
    [SerializeField, Min(1f)] float fullSnowLoadHours = 120f;
    [Tooltip("Trees closer than this to the player don't blow down (metres).")]
    [SerializeField, Min(0f)] float windthrowClearance = 6f;

    float snowLoadHours;   // snow that fell this Winter, melting off through Spring
    float stormAfterglow;  // hours left of the after-storm risk
    int windthrowCount;
    public int WindthrowCount => windthrowCount;
    public int FelledCount => felled.Count;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        if (!TryGetComponent(out GroundCuts _))
            gameObject.AddComponent<GroundCuts>(); // terrain digging: the holes dug buildings cut, kept beside the piles they come from
        if (!TryGetComponent(out Earthworks _))
            gameObject.AddComponent<Earthworks>(); // free Shovel digging (2026-12-27): the ground dug down and heaped up
        if (!TryGetComponent(out GroundFollowers _))
            gameObject.AddComponent<GroundFollowers>(); // ...and what lies on it following
        if (!TryGetComponent(out EarthworksPaint _))
            gameObject.AddComponent<EarthworksPaint>(); // ...and the dug soil painted on it
        if (!TryGetComponent(out TrenchVisuals _))
            gameObject.AddComponent<TrenchVisuals>(); // ...and the trenches staked out on it
        if (!TryGetComponent(out PanelViews _))
            gameObject.AddComponent<PanelViews>(); // the buildings' electrical panels (buried utilities, 2026-12-27)
        if (!TryGetComponent(out LightViews _))
            gameObject.AddComponent<LightViews>(); // the light fixtures and switches mounted in them (2026-12-28)
    }

    void Start()
    {
        if (Instance == this && SaveManager.Instance != null)
            SaveManager.Instance.Register(this);
        SubscribeToRain();
        SubscribeToDays();
    }

    // Regrowth is checked once per game day (TimeManager.DayChanged fires for every midnight crossed, so sleep and day skips count).
    void SubscribeToDays()
    {
        if (timeSubscribed || Instance != this || TimeManager.Instance == null)
            return;
        TimeManager.Instance.DayChanged += OnDayChanged;
        timeSubscribed = true;
    }

    void OnDayChanged() => regrowDirty = true;

    // Rain Barrels fill once per game hour, from the weather's own HourEnded (so sleep, collapse and day skips count too).
    void SubscribeToRain()
    {
        if (rainSubscribed || Instance != this || WeatherManager.Instance == null)
            return;
        WeatherManager.Instance.HourEnded += CollectRain;
        WeatherManager.Instance.HourEnded += RainOnOpenPiles;
        rainSubscribed = true;
    }

    void OnDestroy()
    {
        if (Instance != this)
            return;

        if (rainSubscribed && WeatherManager.Instance != null)
            WeatherManager.Instance.HourEnded -= CollectRain;
        if (rainSubscribed && WeatherManager.Instance != null)
            WeatherManager.Instance.HourEnded -= RainOnOpenPiles;
        if (timeSubscribed && TimeManager.Instance != null)
            TimeManager.Instance.DayChanged -= OnDayChanged;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (SaveManager.Instance != null)
            SaveManager.Instance.Unregister(this);
        Instance = null;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SubscribeToRain(); // in case the weather didn't exist yet at Start
        SubscribeToDays();
        if (scene.name != GameManager.WorldScene)
            return;

        terrain = Terrain.activeTerrain;
        data = null;
        originalTrees = null;
        growth.Clear(); // a fresh copy of the terrain has every tree full; the first tick grows the sprouts again
        if (terrain != null && terrain.terrainData != null)
        {
            data = RuntimeTerrain.Data(terrain); // a fresh copy each time World loads, with every tree standing
            originalTrees = data.treeInstances;
        }
        Apply();
    }

    bool WorldLoaded => terrain != null && data != null && originalTrees != null;

    // Whether the terrain's trees are loaded (TapManager checks its taps against them once the world is up).
    public bool TreesReady => WorldLoaded;
    public int TreeCount => WorldLoaded ? originalTrees.Length : 0;
    public bool InWorld => WorldLoaded;

    // Takes every felled tree out of the terrain and (re)spawns stumps and piles.
    void Apply()
    {
        foreach (GameObject stump in stumps)
            if (stump != null)
                Destroy(stump);
        stumps.Clear();
        foreach (GameObject view in pileViews.Values)
            if (view != null)
                Destroy(view);
        pileViews.Clear();

        if (!WorldLoaded)
            return;

        RebuildTrees(felled.Count);
        foreach (FelledTree tree in felled)
            if (tree.stump)
                SpawnStump(tree.index);
        foreach (WoodPileState pile in piles)
            SpawnPile(pile);
        regrowDirty = true; // the first Update after a load works out what has sprouted by today's date
    }

    // Bumps each time the standing trees change (felled, sprouted, grown a step, dug out): lists built from them, like the Maple markers', rebuild when it moves.
    public int TreeRevision { get; private set; }

    // The terrain's trees minus the felled ones (a regrowing one scaled by its growth), and the grid used to find the tree being looked at.
    // spotsChanged is only for the dev timing line.
    void RebuildTrees(int spotsChanged = 1)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
#endif
        TreeRevision++;
        var live = new List<TreeInstance>(originalTrees.Length);
        grid.Clear();
        for (int i = 0; i < originalTrees.Length; i++)
        {
            if (felledSet.Contains(i))
                continue;
            TreeInstance instance = originalTrees[i];
            if (growth.TryGetValue(i, out float g))
            {
                float scale = RegrowRules.ScaleOf(g);
                instance.heightScale *= scale;
                instance.widthScale *= scale;
            }
            instance.prototypeIndex = DrawnPrototype(i); // a beech is drawn as one (F2); everything else about it is a Hardwood's
            live.Add(instance);
            Vector3 world = WorldPosition(i);
            var cell = new Vector2Int(Mathf.FloorToInt(world.x / CellSize), Mathf.FloorToInt(world.z / CellSize));
            if (!grid.TryGetValue(cell, out List<int> list))
                grid[cell] = list = new List<int>();
            list.Add(i);
        }
        data.SetTreeInstances(live.ToArray(), true);

        // The terrain collider only picks up tree changes when it's rebuilt.
        if (terrain.TryGetComponent(out TerrainCollider terrainCollider))
        {
            terrainCollider.enabled = false;
            terrainCollider.enabled = true;
        }
        OverheadCover.Refresh();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log($"[Trees] rebuild took {stopwatch.Elapsed.TotalMilliseconds:0.0} ms: {spotsChanged} spot(s) changed, {live.Count} trees standing, {growth.Count} regrowing");
#endif
    }

    public Vector3 WorldPosition(int index)
    {
        Vector3 local = Vector3.Scale(originalTrees[index].position, data.size);
        Vector3 world = terrain.transform.position + local;
        world.y = terrain.SampleHeight(world) + terrain.transform.position.y;
        return world;
    }

    public int Prototype(int index) => originalTrees[index].prototypeIndex;

    // Forest F2: whether a tree is a beech (BeechRules), and the terrain prototype it is drawn with (the beech or young beech art, when the
    // art is there). Felling, yields and every other rule still go by Prototype.
    public bool IsBeech(int index) =>
        WorldLoaded && index >= 0 && index < originalTrees.Length && BeechRules.IsBeech(index, Prototype(index), originalTrees[index].heightScale);

    public int DrawnPrototype(int index) =>
        TreeSpeciesRules.DrawnPrototype(index, Prototype(index), originalTrees[index].heightScale, HeightScale(index), data.treePrototypes.Length);

    // Mike's tree species (TreeSpeciesRules): what a tree is drawn as, which also picks its stump.
    public TreeSpecies SpeciesOf(int index) =>
        index >= 0 && index < originalTrees.Length ? TreeSpeciesRules.SpeciesOf(index, Prototype(index), originalTrees[index].heightScale) : TreeSpecies.Hardwood;

    // Whether the tree is drawn with its species' own art (a species tree whose art is there).
    bool DrawnAsSpecies(int index) => DrawnPrototype(index) >= TreeSpeciesRules.MaplePrototype;

    // What the player sees a tree called: Beech or Young Beech, its species when it is drawn as one (TreeSpeciesRules), else its kind.
    public string NameOf(int index) =>
        IsBeech(index) ? BeechRules.Name(BeechRules.IsYoung(HeightScale(index)))
        : DrawnAsSpecies(index) ? TreeSpeciesRules.Name(SpeciesOf(index)) : TreeName(Prototype(index));
    // A tree's scales as it stands now: the original's, times the growth scale while it regrows (so blows, Logs, trunk, height and whether it is a Maple all
    // follow how grown it is). Full-grown trees and every tree of an old save are exactly the original's.
    public float HeightScale(int index) => originalTrees[index].heightScale * GrowthScale(index);
    public float WidthScale(int index) => originalTrees[index].widthScale * GrowthScale(index);

    float GrowthScale(int index) => growth.TryGetValue(index, out float g) ? RegrowRules.ScaleOf(g) : 1f;

    // How tall a tree stands above its base, in metres: its prototype's own height (measured once from the prefab's meshes) times the tree's height
    // scale. 0 if the prefab has no mesh to measure; the Maple markers then use their fallback height and say so in the Console.
    public float TreeHeight(int index) => PrototypeHeight(Prototype(index)) * HeightScale(index);

    float[] prototypeHeights;

    float PrototypeHeight(int prototype)
    {
        if (data == null || prototype < 0 || prototype >= data.treePrototypes.Length)
            return 0f;
        if (prototypeHeights == null || prototypeHeights.Length != data.treePrototypes.Length)
        {
            prototypeHeights = new float[data.treePrototypes.Length];
            for (int i = 0; i < prototypeHeights.Length; i++)
                prototypeHeights[i] = MeasureHeight(data.treePrototypes[i].prefab);
        }
        return prototypeHeights[prototype];
    }

    // The highest point of a prefab's meshes above its root, in the prefab's own units.
    public static float MeasureHeight(GameObject prefab)
    {
        if (prefab == null)
            return 0f;
        Matrix4x4 toRoot = prefab.transform.worldToLocalMatrix;
        float top = 0f;
        foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>())
        {
            Mesh mesh = filter.sharedMesh;
            if (mesh == null)
                continue;
            Matrix4x4 toPrefab = toRoot * filter.transform.localToWorldMatrix;
            Bounds bounds = mesh.bounds;
            for (int corner = 0; corner < 8; corner++)
            {
                var point = new Vector3(
                    (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                top = Mathf.Max(top, toPrefab.MultiplyPoint3x4(point).y);
            }
        }
        return top;
    }

    public float TrunkRadius(int index)
    {
        int prototype = Prototype(index);
        float radius = prototype < trunkRadius.Length ? trunkRadius[prototype] : 0.3f;
        return radius * WidthScale(index);
    }

    // How many standing trees stand within radius of a point (horizontally): the shade on a Solar Panel Rack (slice E1).
    public int CountTrees(Vector3 point, float radius)
    {
        if (!WorldLoaded)
            return 0;
        int n = 0, cells = Mathf.CeilToInt(radius / CellSize);
        var centre = new Vector2Int(Mathf.FloorToInt(point.x / CellSize), Mathf.FloorToInt(point.z / CellSize));
        for (int dz = -cells; dz <= cells; dz++)
        for (int dx = -cells; dx <= cells; dx++)
        {
            if (!grid.TryGetValue(new Vector2Int(centre.x + dx, centre.y + dz), out List<int> list))
                continue;
            foreach (int index in list)
            {
                Vector3 tree = WorldPosition(index);
                if (new Vector2(point.x - tree.x, point.z - tree.z).magnitude <= radius)
                    n++;
            }
        }
        return n;
    }

    // The standing tree whose trunk is nearest a point (horizontally), within reach of its bark. -1 if none.
    public int FindTree(Vector3 point, float reach)
    {
        if (!WorldLoaded)
            return -1;

        int best = -1;
        float bestDistance = float.MaxValue;
        var centre = new Vector2Int(Mathf.FloorToInt(point.x / CellSize), Mathf.FloorToInt(point.z / CellSize));
        for (int dz = -1; dz <= 1; dz++)
        for (int dx = -1; dx <= 1; dx++)
        {
            if (!grid.TryGetValue(new Vector2Int(centre.x + dx, centre.y + dz), out List<int> list))
                continue;
            foreach (int index in list)
            {
                Vector3 tree = WorldPosition(index);
                float distance = new Vector2(point.x - tree.x, point.z - tree.z).magnitude - TrunkRadius(index);
                if (distance <= reach && distance < bestDistance && point.y > tree.y - 0.5f && point.y < tree.y + 4f)
                {
                    best = index;
                    bestDistance = distance;
                }
            }
        }
        return best;
    }

    public bool IsStanding(int index) => WorldLoaded && index >= 0 && index < originalTrees.Length && !felledSet.Contains(index);

    public static string TreeName(int prototype) =>
        prototype == Shrub ? "Shrub" : prototype == TallHardwood ? "Tall Hardwood" : "Hardwood";

    // What a tree yields when felled, scaled by its size.
    public List<WoodStack> YieldOf(int index)
    {
        float size = HeightScale(index) * Mathf.Sqrt(WidthScale(index));
        var yield = new List<WoodStack>();
        switch (Prototype(index))
        {
            case BroadHardwood:
                AddLogs(yield, 2f, size);
                yield.Add(new WoodStack { itemId = BranchesId, count = Mathf.Max(1, Mathf.RoundToInt(4f * size)) });
                yield.Add(new WoodStack { itemId = SticksId, count = Mathf.Max(1, Mathf.RoundToInt(5f * size)) });
                break;
            case TallHardwood:
                AddLogs(yield, 3f, size);
                yield.Add(new WoodStack { itemId = BranchesId, count = Mathf.Max(1, Mathf.RoundToInt(3f * size)) });
                yield.Add(new WoodStack { itemId = SticksId, count = Mathf.Max(1, Mathf.RoundToInt(4f * size)) });
                break;
            default:
                yield.Add(new WoodStack { itemId = BranchesId, count = 1 });
                yield.Add(new WoodStack { itemId = SticksId, count = Mathf.Max(1, Mathf.RoundToInt(3f * size)) });
                break;
        }
        return yield;
    }

    // Logs in proportion to size, none for a seedling (Branches and Sticks keep their minimum of 1). Full-grown trees are never that small, so they give what they did.
    static void AddLogs(List<WoodStack> yield, float logsAtSize1, float size)
    {
        int logs = RegrowRules.LogsFor(logsAtSize1, size);
        if (logs > 0)
            yield.Add(new WoodStack { itemId = LogsId, count = logs });
    }

    // Stamps every batch of a list of wood with today as the day it was last wet, so it starts wet and seasons from there.
    public static List<WoodStack> WetStamped(List<WoodStack> wood)
    {
        int stamp = WoodMoisture.WetStamp;
        foreach (WoodStack stack in wood)
            if (IsWood(stack.itemId))
                stack.day = stamp;
        return wood;
    }

    // Fells a standing tree, falling away from where the player stands: it topples, and a wood pile holding its
    // yield appears at its base.
    public void Fell(int index, Vector3 from)
    {
        if (!IsStanding(index))
            return;

        int prototype = Prototype(index);
        Vector3 basePosition = WorldPosition(index);
        Vector3 away = Vector3.ProjectOnPlane(basePosition - from, Vector3.up);
        if (away.sqrMagnitude < 0.01f)
            away = Vector3.forward;
        away.Normalize();

        // Everything about the tree as it stands (a sapling is felled at its own size) is read before the spot is marked cut.
        TreeInstance instance = originalTrees[index];
        float scale = GrowthScale(index);
        instance.heightScale *= scale;
        instance.widthScale *= scale;
        int drawn = DrawnPrototype(index);
        GameObject prefab = drawn < data.treePrototypes.Length ? data.treePrototypes[drawn].prefab : null;
        float trunk = TrunkRadius(index);
        List<WoodStack> yield = YieldOf(index);

        // A sapling already has an entry (and maybe its stump): felling it starts the year again.
        int stamp = (TimeManager.Instance != null ? TimeManager.Instance.TotalDays : 0) + 1;
        FelledTree entry = felled.Find(t => t.index == index);
        if (entry == null)
            felled.Add(new FelledTree { index = index, stump = prototype != Shrub, fellStamp = stamp });
        else
        {
            entry.stump = prototype != Shrub;
            entry.fellStamp = stamp;
        }
        felledSet.Add(index);
        if (TapManager.Instance != null)
            TapManager.Instance.OnTreeFelled(index); // a tapped maple gives its Spile and Sap Bucket back (the Axe and a storm both come here)
        DestroyStumpObjects(index);
        if (prototype != Shrub)
            SpawnStump(index, trunk);
        growth.Remove(index);
        RebuildTrees();
        if (prefab != null)
            FallingTree.Spawn(prefab, basePosition, instance, away, prototype == Shrub ? 0.6f : fallSeconds,
                              prototype == Shrub ? 0.5f : lieSeconds, crash: prototype != Shrub);

        // The pile lands just beside the trunk on the side it fell toward.
        Vector3 side = Vector3.Cross(Vector3.up, away);
        // Far enough along that its heap doesn't cover the stump.
        Vector3 pilePosition = basePosition + away * (trunk + 1.8f) + side * 0.5f;
        pilePosition.y = terrain.SampleHeight(pilePosition) + terrain.transform.position.y;
        var pile = new WoodPileState
        {
            id = nextPileId++,
            position = pilePosition,
            yaw = Quaternion.LookRotation(away).eulerAngles.y,
            contents = WetStamped(yield), // freshly felled wood is wet (WoodMoisture)
        };
        piles.Add(pile);
        SpawnPile(pile);
    }

    // --- Regrowth ---

    // Where every felled spot stands today (RegrowRules): sprouts a tree where one is due and clear, grows the sprouts a step, swallows stumps, and drops the
    // spots whose tree is fully back. Stateless from each entry's stamp, so any number of days skipped lands right; the terrain is rebuilt once at the end.
    void RegrowTick(int today)
    {
        regrowDirty = false;
        int changed = 0;
        PlayerController player = null;
        bool playerLooked = false;

        for (int i = felled.Count - 1; i >= 0; i--)
        {
            FelledTree entry = felled[i];
            int index = entry.index;
            if (index < 0 || index >= originalTrees.Length || !RegrowRules.CanRegrow(Prototype(index), entry.stump))
                continue; // a dug-out hardwood: cleared for good

            entry.fellStamp = RegrowRules.StampFor(entry.fellStamp, today);
            int stage = RegrowRules.Stage(RegrowRules.DaysSince(entry.fellStamp, today));
            if (stage == 0)
                continue;

            bool growing = growth.TryGetValue(index, out float was);
            if (stage >= RegrowRules.FullStage)
            {
                felled.RemoveAt(i);
                felledSet.Remove(index);
                growth.Remove(index);
                DestroyStumpObjects(index);
                changed++;
                continue;
            }

            if (!growing)
            {
                if (!playerLooked)
                {
                    player = FindAnyObjectByType<PlayerController>();
                    playerLooked = true;
                }
                if (SproutBlocked(index, player))
                {
                    entry.fellStamp = RegrowRules.HeldStamp(today); // its year waits until the spot is clear
                    continue;
                }
            }

            float g = RegrowRules.GrowthFraction(stage);
            if (growing && Mathf.Approximately(was, g))
                continue;
            growth[index] = g;
            felledSet.Remove(index);
            if (entry.stump && RegrowRules.StumpGone(g))
                DestroyStumpObjects(index);
            changed++;
        }

        if (changed > 0)
            RebuildTrees(changed);
    }

    // Whether something stands where a sprout would come up: a built structure, a Cabin or Kitchen with its clearance, a fire, the player, water or registered cleared ground.
    bool SproutBlocked(int index, PlayerController player)
    {
        Vector3 at = WorldPosition(index);
        WellsAndOuthouses wells = WellsAndOuthouses.Instance;
        float kitchen = wells != null ? wells.kitchenRoofRadiusMetres + wells.setbackKitchenFromTreeMetres : 5.3f;

        foreach (WoodPileState pile in piles)
        {
            if (!pile.IsBuilt)
                continue; // a felled tree's own heap lies clear of the trunk
            RegrowRules.Blocker kind = IsFinishedCabin(pile.kind) || pile.kind == PileKind.CabinSite || pile.kind == PileKind.CabinBlueprintSite ? RegrowRules.Blocker.Cabin
                                     : pile.IsKitchen ? RegrowRules.Blocker.Kitchen
                                     : IsWorkshop(pile.kind) ? RegrowRules.Blocker.Workshop
                                     : IsPotter(pile.kind) ? RegrowRules.Blocker.Pottery
                                     : IsKiln(pile.kind) ? RegrowRules.Blocker.Kiln
                                     : IsCharcoalPit(pile.kind) ? RegrowRules.Blocker.Pit
                                     : IsBloomery(pile.kind) ? RegrowRules.Blocker.Bloomery
                                     : IsSmithy(pile.kind) ? RegrowRules.Blocker.Smithy : RegrowRules.Blocker.Structure;
            if (RegrowRules.Blocks(kind, FlatDistance(pile.position, at), cabinFootprint, kitchen))
                return true;
        }
        if (FireManager.Instance != null)
        {
            foreach (CampfireState fire in FireManager.Instance.Fires)
                if (RegrowRules.Blocks(RegrowRules.Blocker.Fire, FlatDistance(fire.position, at), cabinFootprint, kitchen))
                    return true;
        }
        if (player != null && RegrowRules.Blocks(RegrowRules.Blocker.Player, FlatDistance(player.transform.position, at), cabinFootprint, kitchen))
            return true;
        foreach ((Vector3 centre, float radius) zone in clearedGround.Values)
            if (RegrowRules.Blocks(RegrowRules.Blocker.ClearedGround, FlatDistance(zone.centre, at), cabinFootprint, kitchen, zone.radius))
                return true;
        return Animal.IsOverWater(at, out _);
    }

    static float FlatDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    // Ground kept clear of regrowth (a cleared field, later farming): no sprout comes up within the radius. The caller owns the zone and registers it again after a
    // load, since this is not saved; farming rules are not here.
    public int AddClearedGround(Vector3 centre, float radius)
    {
        int id = nextClearedGroundId++;
        clearedGround[id] = (centre, Mathf.Max(0f, radius));
        return id;
    }

    public void RemoveClearedGround(int id) => clearedGround.Remove(id);

    public int RegrowingCount => growth.Count;

    // Testing only (TimeDebugControls, Ctrl+F5): ages every spot that can grow back to a full year and works it out now. Returns how many spots that was.
    public int DebugRegrowAll()
    {
        if (!WorldLoaded || TimeManager.Instance == null)
            return 0;
        int today = TimeManager.Instance.TotalDays;
        int spots = 0;
        foreach (FelledTree entry in felled)
        {
            if (entry.index < 0 || entry.index >= originalTrees.Length || !RegrowRules.CanRegrow(Prototype(entry.index), entry.stump))
                continue;
            entry.fellStamp = RegrowRules.FullStamp(today);
            spots++;
        }
        RegrowTick(today);
        return spots;
    }

    // Free-range goats browse young trees (FR2): one growing sapling within range of near, below half grown and not inside a deer-fence ring, is
    // set back (RegrowRules.BrowsedStamp). One eaten back to before its sprout is taken off the map until it sprouts again. Returns whether one was browsed.
    public bool BrowseSapling(Vector3 near, float range)
    {
        if (!WorldLoaded || TimeManager.Instance == null)
            return false;
        int today = TimeManager.Instance.TotalDays;
        var choices = new List<FelledTree>();
        foreach (FelledTree entry in felled)
        {
            if (entry.index < 0 || entry.index >= originalTrees.Length || !growth.TryGetValue(entry.index, out float g) || !RegrowRules.Browsable(g))
                continue;
            Vector3 at = WorldPosition(entry.index);
            if (FlatDistance(at, near) > range || FenceProtectionAt(at).deer)
                continue; // out of reach, or deer fence keeps goats out
            choices.Add(entry);
        }
        if (choices.Count == 0)
            return false;
        FelledTree pick = choices[UnityEngine.Random.Range(0, choices.Count)];
        pick.fellStamp = RegrowRules.BrowsedStamp(pick.fellStamp, today);
        if (RegrowRules.Stage(RegrowRules.DaysSince(pick.fellStamp, today)) == 0)
        {
            growth.Remove(pick.index); // eaten to the ground: the spot shows cut until it sprouts again
            felledSet.Add(pick.index);
        }
        regrowDirty = true;
        RebuildTrees(1);
        return true;
    }

    // --- Windthrow ---

    void Update()
    {
        TimeManager time = TimeManager.Instance;
        bool playing = GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;
        if (regrowDirty && time != null && WorldLoaded)
            RegrowTick(time.TotalDays);
        if (time == null || !time.IsRunning || !playing || !WorldLoaded)
            return;
        if (Time.unscaledTime >= nextHearthCheck)
        {
            nextHearthCheck = Time.unscaledTime + 1f;
            MigrateHearths();
        }
        PassHours(Time.deltaTime * time.GameHoursPerRealSecond);
    }

    // The weather's chance of bringing a tree down over some in-game time (also for hours slept, once Sleep exists).
    public void PassHours(float hours)
    {
        if (hours <= 0f || !WorldLoaded)
            return;

        WeatherManager weather = WeatherManager.Instance;
        TimeManager time = TimeManager.Instance;
        bool storm = weather != null && weather.Current == WeatherType.Thunderstorm;
        if (storm)
            stormAfterglow = afterStormHours;
        else
            stormAfterglow = Mathf.Max(0f, stormAfterglow - hours);

        bool winter = time != null && time.CurrentSeason == Season.Winter;
        if (winter && weather != null && weather.IsSnowing)
            snowLoadHours += hours;
        else if (!winter)
            snowLoadHours = Mathf.Max(0f, snowLoadHours - hours); // melts off through the first days of Spring

        float rate = windthrowBase
                   + (storm ? windthrowStorm : stormAfterglow > 0f ? windthrowAfterStorm : 0f)
                   + windthrowSnowLoad * Mathf.Clamp01(snowLoadHours / fullSnowLoadHours);
        if (UnityEngine.Random.value < 1f - Mathf.Exp(-rate * hours))
            Windthrow();
    }

    // Brings down a random standing hardwood somewhere on the property, falling with the wind.
    public bool Windthrow()
    {
        if (!WorldLoaded)
            return false;
        PlayerController player = FindAnyObjectByType<PlayerController>();
        for (int attempt = 0; attempt < 30; attempt++)
        {
            int index = UnityEngine.Random.Range(0, originalTrees.Length);
            if (!IsStanding(index) || Prototype(index) == Shrub)
                continue;
            if (growth.TryGetValue(index, out float grown) && !RegrowRules.WindthrowEligible(grown))
                continue; // a young tree is not blown down
            Vector3 position = WorldPosition(index);
            if (player != null && Vector3.Distance(player.transform.position, position) < windthrowClearance)
                continue;

            float windYaw = (WeatherManager.Instance != null ? WeatherManager.Instance.WindDirection : 0f) +
                            UnityEngine.Random.Range(-35f, 35f);
            Vector3 downwind = Quaternion.Euler(0f, windYaw, 0f) * Vector3.forward;
            Fell(index, position - downwind);
            windthrowCount++;
            return true;
        }
        return false;
    }

    // --- Piles ---

    public void NotifyChanged(WoodPileState pile)
    {
        if (pile.IsEmpty && (!pile.IsBuilt || pile.kind == PileKind.DirtHeap)) // a Dirt Heap is gone once it is all taken (terrain digging)
        {
            RemovePile(pile);
            return;
        }
        if (pileViews.TryGetValue(pile.id, out GameObject view) && view != null && view.TryGetComponent(out WoodPile woodPile))
            woodPile.Rebuild();
        else if (view != null && view.TryGetComponent(out BlueprintSiteView blueprintSite))
            blueprintSite.Refresh();
        else if (view != null && view.TryGetComponent(out PlacedStructure structure))
            structure.Rebuild();
        PileChanged?.Invoke(pile);
    }

    // Takes a pile or shelter out of the world for good (emptied, packed up, taken down).
    public void RemovePile(WoodPileState pile)
    {
        piles.Remove(pile);
        if (pileViews.TryGetValue(pile.id, out GameObject view) && view != null)
            Destroy(view);
        pileViews.Remove(pile.id);
        PileChanged?.Invoke(pile);
    }

    // --- Building storage piles ---

    // CabinSite, not Cabin, is what the player actually builds from the Inventory screen — the finished Cabin only
    // ever comes from CompleteCabin, converting an already-stocked site in place.
    // A garden bed square, dug or raised, or a Raised Bed's site (GB2): they stand side by side.
    public static bool IsBedKind(PileKind kind) => kind == PileKind.GardenBed || kind == PileKind.RaisedBedSite;

    // --- Cold Frames (Greenhouses.md, slice G1; ColdFrameRules) ---

    public static bool IsColdFrame(PileKind kind) => kind == PileKind.ColdFrameSmall || kind == PileKind.ColdFrameMedium || kind == PileKind.ColdFrameLarge;

    public static ColdFrameRules.Size ColdFrameSizeOf(PileKind kind) =>
        kind == PileKind.ColdFrameSmall ? ColdFrameRules.Size.Small : kind == PileKind.ColdFrameMedium ? ColdFrameRules.Size.Medium : ColdFrameRules.Size.Large;

    // A frame's lid (its cropFlags, which a frame has no other use for): propped open, or shut.
    public const int FrameLidOpen = 1;
    public static bool FrameLidIsOpen(WoodPileState frame) => (frame.cropFlags & FrameLidOpen) != 0;

    // The frame's centre line, along its local X: the squares sit on it.
    static FenceRules.Segment FrameLine(Vector3 center, float yaw, ColdFrameRules.Size size) =>
        FenceRules.SegmentOf(center.x, center.z, yaw, ColdFrameRules.Squares(size) * ColdFrameRules.SquareSize, FenceRules.Type.Wattle);

    // The Cold Frame a framed bed sits in (the nearest frame whose line passes under it), or null.
    public WoodPileState ColdFrameOf(WoodPileState bed)
    {
        WoodPileState best = null;
        float bestDistance = 0.3f;
        foreach (WoodPileState pile in piles)
        {
            if (!IsColdFrame(pile.kind))
                continue;
            float d = FenceRules.DistanceToSegment(new FenceRules.Point(bed.position.x, bed.position.z), FrameLine(pile.position, pile.yaw, ColdFrameSizeOf(pile.kind)));
            if (d < bestDistance)
            {
                bestDistance = d;
                best = pile;
            }
        }
        return best;
    }

    // The beds a Cold Frame holds.
    public List<WoodPileState> BedsInFrame(WoodPileState frame)
    {
        var list = new List<WoodPileState>();
        foreach (WoodPileState pile in piles)
            if (pile.kind == PileKind.GardenBed && (pile.cropFlags & GardenRules.FlagInFrame) != 0 && CoverOf(pile) == frame)
                list.Add(pile);
        return list;
    }

    // Its squares: ordinary Garden Beds, already dug, marked as in a frame, in a row along it.
    void BuildFrameBeds(WoodPileState frame)
    {
        ColdFrameRules.Size size = ColdFrameSizeOf(frame.kind);
        Vector3 right = Quaternion.Euler(0f, frame.yaw, 0f) * Vector3.right;
        Terrain terrain = Terrain.activeTerrain;
        for (int i = 0; i < ColdFrameRules.Squares(size); i++)
        {
            Vector3 at = frame.position + right * ColdFrameRules.SquareOffset(size, i);
            if (terrain != null)
                at.y = terrain.SampleHeight(at) + terrain.transform.position.y;
            var bed = new WoodPileState
            {
                id = nextPileId++, kind = PileKind.GardenBed, position = at, yaw = frame.yaw, builtDay = 0,
                digProgress = 1f, soilMoisture = GardenRules.StartMoisture, cropFlags = GardenRules.FlagInFrame,
            };
            piles.Add(bed);
            SpawnPile(bed);
            PileChanged?.Invoke(bed);
        }
    }

    // --- Walk-in houses: Hoop Houses (Greenhouses.md, slice G2; HoopHouseRules) and Glass Greenhouses (G3; GlassHouseRules) ---

    public static bool IsHoopHouse(PileKind kind) => kind == PileKind.HoopHouseSmall || kind == PileKind.HoopHouseMedium || kind == PileKind.HoopHouseLarge;
    public static bool IsHoopSite(PileKind kind) => kind == PileKind.HoopHouseSiteSmall || kind == PileKind.HoopHouseSiteMedium || kind == PileKind.HoopHouseSiteLarge;
    public static bool IsGlassHouse(PileKind kind) => kind == PileKind.GlassHouseSmall || kind == PileKind.GlassHouseMedium || kind == PileKind.GlassHouseLarge;
    public static bool IsGlassSite(PileKind kind) => kind == PileKind.GlassHouseSiteSmall || kind == PileKind.GlassHouseSiteMedium || kind == PileKind.GlassHouseSiteLarge;
    public static bool IsWalkIn(PileKind kind) => IsHoopHouse(kind) || IsGlassHouse(kind);
    public static bool IsWalkInSite(PileKind kind) => IsHoopSite(kind) || IsGlassSite(kind);

    public static HoopHouseRules.Size HoopSizeOf(PileKind kind) =>
        kind == PileKind.HoopHouseSmall || kind == PileKind.HoopHouseSiteSmall ? HoopHouseRules.Size.Small
        : kind == PileKind.HoopHouseMedium || kind == PileKind.HoopHouseSiteMedium ? HoopHouseRules.Size.Medium : HoopHouseRules.Size.Large;

    public static GlassHouseRules.Size GlassSizeOf(PileKind kind) =>
        kind == PileKind.GlassHouseSmall || kind == PileKind.GlassHouseSiteSmall ? GlassHouseRules.Size.Small
        : kind == PileKind.GlassHouseMedium || kind == PileKind.GlassHouseSiteMedium ? GlassHouseRules.Size.Medium : GlassHouseRules.Size.Large;

    static bool IsHoopKind(PileKind kind) => IsHoopHouse(kind) || IsHoopSite(kind);

    // A walk-in house's (or its site's) footprint and squares, from its own rules.
    public static float HouseWidth(PileKind kind) => IsBarnKind(kind) ? BarnRules.Width(BarnSizeOf(kind)) : IsHoopKind(kind) ? HoopHouseRules.Width(HoopSizeOf(kind)) : GlassHouseRules.Width(GlassSizeOf(kind));
    public static float HouseLength(PileKind kind) => IsBarnKind(kind) ? BarnRules.Length(BarnSizeOf(kind)) : IsHoopKind(kind) ? HoopHouseRules.Length(HoopSizeOf(kind)) : GlassHouseRules.Length(GlassSizeOf(kind));

    // --- The Pole Barn (slice B1a; BarnRules): a site in three stages, then a walk-in store ---

    public static bool IsBarnSite(PileKind kind) => kind == PileKind.PoleBarnSiteSmall || kind == PileKind.PoleBarnSiteMedium || kind == PileKind.PoleBarnSiteLarge;
    public static bool IsBarn(PileKind kind) => kind == PileKind.PoleBarnSmall || kind == PileKind.PoleBarnMedium || kind == PileKind.PoleBarnLarge;
    public static bool IsBarnKind(PileKind kind) => IsBarnSite(kind) || IsBarn(kind);

    public static BarnRules.Size BarnSizeOf(PileKind kind) =>
        kind == PileKind.PoleBarnSiteSmall || kind == PileKind.PoleBarnSmall ? BarnRules.Size.Small
        : kind == PileKind.PoleBarnSiteMedium || kind == PileKind.PoleBarnMedium ? BarnRules.Size.Medium : BarnRules.Size.Large;

    public static PileKind BarnOf(BarnRules.Size size) => size == BarnRules.Size.Small ? PileKind.PoleBarnSmall : size == BarnRules.Size.Medium ? PileKind.PoleBarnMedium : PileKind.PoleBarnLarge;

    public static WoodStack[] BarnKit(BarnRules.Size size) => new[]
    {
        new WoodStack { itemId = BarnRules.PostId, count = BarnRules.Posts(size) },
        new WoodStack { itemId = BarnRules.TrussId, count = BarnRules.Trusses(size) },
        new WoodStack { itemId = BarnRules.SheetId, count = BarnRules.Sheets(size) },
    };

    // Whether a point is inside a Pole Barn (or its site).
    public bool InsideAnyBarn(Vector3 point, float margin)
    {
        foreach (WoodPileState pile in piles)
            if (IsBarnKind(pile.kind) && HouseContains(pile.position, pile.yaw, pile.kind, point, margin))
                return true;
        return false;
    }

    // The barn sites marked out, for the Trading Post's kit and crew rows.
    public List<WoodPileState> BarnSites()
    {
        var list = new List<WoodPileState>();
        foreach (WoodPileState pile in piles)
            if (IsBarnSite(pile.kind))
                list.Add(pile);
        return list;
    }

    // --- Slice B1b (Mike, 2026-11-27): what is on a Pole Barn's shelves within 50 m of the player counts for builds, sites and crafting ---

    static PlayerController feedPlayer;

    // Where the player stands, or null outside the World.
    public static Vector3? PlayerSpot
    {
        get
        {
            if (feedPlayer == null)
                feedPlayer = FindAnyObjectByType<PlayerController>();
            return feedPlayer != null ? feedPlayer.transform.position : (Vector3?)null;
        }
    }

    // The finished barns, nearest first.
    public List<WoodPileState> BarnsNearestTo(Vector3 at)
    {
        var list = new List<WoodPileState>();
        foreach (WoodPileState pile in piles)
            if (IsBarn(pile.kind))
                list.Add(pile);
        list.Sort((a, b) => FlatDistance(a.position, at).CompareTo(FlatDistance(b.position, at)));
        return list;
    }

    // The barns that feed a spot: those within BarnRules.FeedRadius, nearest first.
    public List<WoodPileState> BarnsFeeding(Vector3 at)
    {
        List<WoodPileState> list = BarnsNearestTo(at);
        list.RemoveAll(b => !BarnRules.Feeds(b.position.x - at.x, b.position.z - at.z));
        return list;
    }

    public int BarnStock(Vector3 at, string itemId)
    {
        int n = 0;
        foreach (WoodPileState barn in BarnsFeeding(at))
            n += barn.Count(itemId);
        return n;
    }

    // What the barns near the player hold of an item (0 outside the World).
    public static int BarnStockNearPlayer(string itemId) => Instance != null && PlayerSpot is Vector3 at ? Instance.BarnStock(at, itemId) : 0;

    // What the player can spend on a build or a craft: the pack, then the barns near them.
    public static int Have(string itemId)
    {
        int pack = InventoryManager.Instance != null ? InventoryManager.Instance.Player.Count(itemId) : 0;
        return pack + BarnStockNearPlayer(itemId);
    }

    // Takes up to count of an item from the barns that feed a spot, nearest first, and returns what came as (day, count) batches.
    public List<WoodStack> TakeFromBarns(Vector3 at, string itemId, int count)
    {
        var taken = new List<WoodStack>();
        List<WoodPileState> barns = BarnsFeeding(at);
        var have = new List<int>();
        foreach (WoodPileState barn in barns)
            have.Add(barn.Count(itemId));
        int[] take = BarnRules.Allocate(count, have);
        for (int i = 0; i < barns.Count; i++)
        {
            if (take[i] <= 0)
                continue;
            taken.AddRange(barns[i].Take(itemId, take[i]));
            NotifyChanged(barns[i]);
        }
        return taken;
    }

    // The player-built stores: the kinds that open the take-and-put screen on E (WoodPile.UsesTransferScreen reads this), and what the
    // Inventory screen's Stored view and the Trading Post board count (2026-12-23). A felled tree's pile and the building sites are not stores.
    public static bool IsStore(PileKind k) =>
        k == PileKind.WoodStorage || k == PileKind.RockStorage || k == PileKind.WaterBarrel || k == PileKind.RainBarrel ||
        k == PileKind.FoodCache || k == PileKind.StorageBin || k == PileKind.SaltBarrel || k == PileKind.CompostBin || k == PileKind.DryingRack ||
        k == PileKind.ToolRack || k == PileKind.WoodShed || k == PileKind.Shelving || k == PileKind.HandCart || k == PileKind.RootCellar ||
        k == PileKind.DeliveryPad || IsBarn(k) || k == PileKind.FenceSupply || IsStoreSetUp(k);

    // Every item in every store, with each store's distance from the player (the Stored view lists the nearest first).
    public List<StoreEntry> StoreEntries()
    {
        var entries = new List<StoreEntry>();
        Vector3 at = PlayerSpot ?? Vector3.zero;
        foreach (WoodPileState pile in piles)
        {
            if (!IsStore(pile.kind) || pile.contents == null)
                continue;
            float distance = Vector3.Distance(at, pile.position);
            foreach (WoodStack stack in pile.contents)
                if (stack != null && stack.count > 0)
                    entries.Add(new StoreEntry { store = PileName(pile.kind), distance = distance, itemId = stack.itemId, count = stack.count });
        }
        return entries;
    }

    public int CountInStores(string itemId)
    {
        int total = 0;
        foreach (WoodPileState pile in piles)
            if (IsStore(pile.kind))
                total += pile.Count(itemId);
        return total;
    }

    // Takes up to count of an item from the stores on the property, nearest the player first (the Trading Post board's Fill, 2026-12-23).
    public List<WoodStack> TakeFromStores(string itemId, int count)
    {
        var taken = new List<WoodStack>();
        Vector3 at = PlayerSpot ?? Vector3.zero;
        var stores = new List<WoodPileState>();
        foreach (WoodPileState p in piles)
            if (IsStore(p.kind))
                stores.Add(p);
        stores.Sort((a, b) => Vector3.Distance(at, a.position).CompareTo(Vector3.Distance(at, b.position)));
        foreach (WoodPileState pile in stores)
        {
            if (count <= 0)
                break;
            int here = Mathf.Min(count, pile.Count(itemId));
            if (here <= 0)
                continue;
            List<WoodStack> batch = pile.Take(itemId, here);
            foreach (WoodStack b in batch)
                count -= b.count;
            taken.AddRange(batch);
            NotifyChanged(pile);
        }
        return taken;
    }

    // Spends an item for a build or a craft: from the pack first, then from the barns near the player. Returns how many were spent.
    public static int Spend(string itemId, int count)
    {
        if (count <= 0 || InventoryManager.Instance == null)
            return 0;
        int spent = InventoryManager.Instance.RemoveFromPlayer(itemId, count);
        if (spent < count && Instance != null && PlayerSpot is Vector3 at)
            foreach (WoodStack batch in Instance.TakeFromBarns(at, itemId, count - spent))
                spent += batch.count;
        return spent;
    }

    public static int HouseSquares(PileKind kind) => IsHoopKind(kind) ? HoopHouseRules.Squares(HoopSizeOf(kind)) : GlassHouseRules.Squares(GlassSizeOf(kind));
    public static (float x, float z) HouseSquareAt(PileKind kind, int i) => IsHoopKind(kind) ? HoopHouseRules.SquareAt(HoopSizeOf(kind), i) : GlassHouseRules.SquareAt(GlassSizeOf(kind), i);

    public static WoodStack[] HoopHouseCost(HoopHouseRules.Size size) => new[]
    {
        new WoodStack { itemId = HoopHouseRules.LumberId, count = HoopHouseRules.Lumber(size) },
        new WoodStack { itemId = HoopHouseRules.HoopId, count = HoopHouseRules.Hoops(size) },
        new WoodStack { itemId = HoopHouseRules.PlasticId, count = HoopHouseRules.Sheets(size) },
        new WoodStack { itemId = HoopHouseRules.CordageId, count = HoopHouseRules.Cordage(size) },
    };

    public static WoodStack[] GlassHouseCost(GlassHouseRules.Size size) => new[]
    {
        new WoodStack { itemId = GlassHouseRules.LumberId, count = GlassHouseRules.Lumber(size) },
        new WoodStack { itemId = GlassHouseRules.StoneId, count = GlassHouseRules.Stone(size) },
        new WoodStack { itemId = GlassHouseRules.PaneId, count = GlassHouseRules.Panes(size) },
        new WoodStack { itemId = GlassHouseRules.NailsId, count = GlassHouseRules.Nails(size) },
    };

    // A house's flags (its cropFlags, which a house has no other use for). A Hoop House: the sides rolled up, and the plastic torn or worn out (no cover); its snow
    // load (cm) is kept in soilMoisture and the day its plastic was fitted in builtDay. A Glass Greenhouse: the vents open. Either keeps its inside temperature in jobHours.
    public const int HoopSidesUp = 1, HoopTorn = 2, GlassVentsOpen = 1;
    public static bool HoopSidesAreUp(WoodPileState house) => (house.cropFlags & HoopSidesUp) != 0;
    public static bool HoopIsTorn(WoodPileState house) => (house.cropFlags & HoopTorn) != 0;
    public static bool GlassVentsAreOpen(WoodPileState house) => (house.cropFlags & GlassVentsOpen) != 0;

    // A point in a house's own frame (metres; -Z is the door end).
    public static Vector3 HoopLocal(WoodPileState house, Vector3 point) => Quaternion.Euler(0f, -house.yaw, 0f) * (point - house.position);

    static bool HouseContains(Vector3 center, float yaw, PileKind kind, Vector3 point, float margin)
    {
        Vector3 local = Quaternion.Euler(0f, -yaw, 0f) * (point - center);
        return Mathf.Abs(local.x) <= HouseWidth(kind) / 2f + margin && Mathf.Abs(local.z) <= HouseLength(kind) / 2f + margin;
    }

    static Vector3[] HouseCorners(Vector3 center, float yaw, PileKind kind)
    {
        float hx = HouseWidth(kind) / 2f, hz = HouseLength(kind) / 2f;
        Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
        return new[] { center + turn * new Vector3(-hx, 0f, -hz), center + turn * new Vector3(hx, 0f, -hz), center + turn * new Vector3(hx, 0f, hz), center + turn * new Vector3(-hx, 0f, hz) };
    }

    // The walk-in house (finished, not a site) whose footprint holds this point, or null.
    public WoodPileState HouseAt(Vector3 point)
    {
        foreach (WoodPileState pile in piles)
            if (IsWalkIn(pile.kind) && HouseContains(pile.position, pile.yaw, pile.kind, point, 0f))
                return pile;
        return null;
    }

    public bool InsideAnyHouse(Vector3 point, float margin)
    {
        foreach (WoodPileState pile in piles)
            if ((IsWalkIn(pile.kind) || IsWalkInSite(pile.kind)) && HouseContains(pile.position, pile.yaw, pile.kind, point, margin))
                return true;
        return false;
    }

    // What covers a bed marked as under cover: its Cold Frame (G1) or its walk-in house (G2, G3), or null.
    public WoodPileState CoverOf(WoodPileState bed)
    {
        if ((bed.cropFlags & GardenRules.FlagInFrame) == 0)
            return null;
        return ColdFrameOf(bed) ?? HouseAt(bed.position);
    }

    // A Glass Greenhouse's seedling benches.
    public List<WoodPileState> BenchesIn(WoodPileState house)
    {
        var list = new List<WoodPileState>();
        foreach (WoodPileState pile in piles)
            if (pile.kind == PileKind.SeedlingBench && HouseAt(pile.position) == house)
                list.Add(pile);
        return list;
    }

    // A finished house's bed squares (ordinary Garden Beds, already dug, marked as under cover, in rows along it), and a Glass Greenhouse's benches along its back wall.
    public void BuildHouseBeds(WoodPileState house)
    {
        Quaternion turn = Quaternion.Euler(0f, house.yaw, 0f);
        Terrain terrain = Terrain.activeTerrain;
        for (int i = 0; i < HouseSquares(house.kind); i++)
        {
            (float x, float z) = HouseSquareAt(house.kind, i);
            AddHousePile(house, PileKind.GardenBed, turn, terrain, x, z);
        }
        if (IsGlassHouse(house.kind))
        {
            GlassHouseRules.Size size = GlassSizeOf(house.kind);
            for (int i = 0; i < GlassHouseRules.Benches(size); i++)
            {
                (float x, float z) = GlassHouseRules.BenchAt(size, i);
                AddHousePile(house, PileKind.SeedlingBench, turn, terrain, x, z);
            }
        }
    }

    void AddHousePile(WoodPileState house, PileKind kind, Quaternion turn, Terrain terrain, float x, float z)
    {
        Vector3 at = house.position + turn * new Vector3(x, 0f, z);
        if (terrain != null)
            at.y = terrain.SampleHeight(at) + terrain.transform.position.y;
        var pile = new WoodPileState { id = nextPileId++, kind = kind, position = at, yaw = house.yaw, builtDay = 0 };
        if (kind == PileKind.GardenBed)
        {
            pile.digProgress = 1f;
            pile.soilMoisture = GardenRules.StartMoisture;
            pile.cropFlags = GardenRules.FlagInFrame;
        }
        piles.Add(pile);
        SpawnPile(pile);
        PileChanged?.Invoke(pile);
    }

    bool CanBuildHouseAt(PileKind kind, BuildSpot spot, float yaw, bool aimed, out string reason)
    {
        if (!spot.onTerrain)
        {
            reason = aimed ? "No clear ground there." : "No clear ground in front of you.";
            return false;
        }
        if (Vector3.Angle(spot.normal, Vector3.up) > maxSlope)
        {
            reason = aimed ? "The ground there is too steep." : "The ground in front of you is too steep.";
            return false;
        }
        // The whole footprint, on a grid: dry, clear of trees, and near enough level.
        Terrain terrain = Terrain.activeTerrain;
        Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
        float hx = HouseWidth(kind) / 2f, hz = HouseLength(kind) / 2f;
        float low = float.MaxValue, high = float.MinValue;
        for (int i = 0; i <= 4; i++)
        for (int j = 0; j <= 8; j++)
        {
            Vector3 p = spot.point + turn * new Vector3(-hx + 2f * hx * i / 4f, 0f, -hz + 2f * hz * j / 8f);
            if (Animal.IsOverWater(p, out _))
            {
                reason = "Can't build that in water.";
                return false;
            }
            if (FindTree(p, 0.6f) >= 0)
            {
                reason = IsBarnKind(kind) ? "Clear the trees off the site first." : "Clear the trees off the site first - a greenhouse needs open sky.";
                return false;
            }
            if (terrain != null)
            {
                float h = terrain.SampleHeight(p);
                low = Mathf.Min(low, h);
                high = Mathf.Max(high, h);
            }
        }
        if (terrain != null && high - low > 1.0f)
        {
            reason = IsBarnKind(kind) ? "The ground there is too uneven for a barn - find flatter ground." : "The ground there is too uneven for a greenhouse - find flatter ground.";
            return false;
        }
        Vector3[] mine = HouseCorners(spot.point, yaw, kind);
        foreach (WoodPileState other in piles)
        {
            if (IsWalkIn(other.kind) || IsWalkInSite(other.kind) || IsBarnKind(other.kind))
            {
                bool overlap = HouseContains(spot.point, yaw, kind, other.position, 1f) || HouseContains(other.position, other.yaw, other.kind, spot.point, 1f);
                foreach (Vector3 c in mine)
                    overlap |= HouseContains(other.position, other.yaw, other.kind, c, 1f);
                foreach (Vector3 c in HouseCorners(other.position, other.yaw, other.kind))
                    overlap |= HouseContains(spot.point, yaw, kind, c, 1f);
                if (overlap)
                {
                    reason = IsBarnKind(kind) || IsBarnKind(other.kind) ? $"Too close to the {PileName(other.kind)}." : "Too close to the other greenhouse.";
                    return false;
                }
                continue;
            }
            if (other.kind == PileKind.SeedlingBench || IsHouseFitting(other.kind) || (other.kind == PileKind.GardenBed && (other.cropFlags & GardenRules.FlagInFrame) != 0 && HouseAt(other.position) != null))
                continue; // inside another house: that house was checked above
            if (IsFenceLike(other.kind))
            {
                FenceRules.Segment seg = FenceSegmentOf(other);
                var a = new Vector3(seg.a.x, spot.point.y, seg.a.z);
                var b = new Vector3(seg.b.x, spot.point.y, seg.b.z);
                if (HouseContains(spot.point, yaw, kind, a, 0.3f) || HouseContains(spot.point, yaw, kind, b, 0.3f) || HouseContains(spot.point, yaw, kind, (a + b) / 2f, 0.3f))
                {
                    reason = "Runs into a fence.";
                    return false;
                }
                continue;
            }
            if (HouseContains(spot.point, yaw, kind, other.position, IsBedKind(other.kind) ? GardenRules.BedSize / 2f + 0.05f : 0.9f))
            {
                reason = IsBedKind(other.kind) ? "Overlaps a garden bed." : $"Too close to the {PileName(other.kind)}.";
                return false;
            }
        }
        if (FireManager.Instance != null && FireManager.Instance.NearestLit(spot.point, hz + minSpacing) != null)
        {
            reason = "Too close to the fire.";
            return false;
        }
        reason = "";
        return true;
    }

    // --- Greenhouse heat (Greenhouses.md, slice G4; GreenhouseHeatRules): a Wood Stove or Propane Heater in a house's heater spot, Water Barrels in its barrel spot ---

    public static bool IsHeatKind(PileKind kind) => kind == PileKind.GreenhouseStove || kind == PileKind.PropaneHeater || kind == PileKind.WaterBarrels || kind == PileKind.ElectricHeater;

    // The Delivery Pad (slice D1), or null: Trading Post deliveries come to it.
    public WoodPileState DeliveryPad
    {
        get
        {
            foreach (WoodPileState pile in piles)
                if (pile.kind == PileKind.DeliveryPad)
                    return pile;
            return null;
        }
    }

    // The Know-how entry a garden or greenhouse build opens (2026-11-27), or null. JournalManager's backfill asks it of every pile in a loaded game.
    public static KnowHowRules.Happening? KnowHowHappeningFor(PileKind kind)
    {
        if (kind == PileKind.RaisedBedSite) return KnowHowRules.Happening.RaisedBedPlaced;
        if (IsFenceKind(kind)) return KnowHowRules.Happening.FencePlaced;
        if (IsColdFrame(kind)) return KnowHowRules.Happening.ColdFramePlaced;
        if (IsHoopSite(kind) || IsHoopHouse(kind)) return KnowHowRules.Happening.HoopSitePlaced;
        if (IsGlassSite(kind) || IsGlassHouse(kind) || kind == PileKind.SeedlingBench) return KnowHowRules.Happening.GlassSitePlaced;
        if (IsHeatKind(kind) && kind != PileKind.ElectricHeater) return KnowHowRules.Happening.HeatPlaced;
        if (kind == PileKind.HoseBib || kind == PileKind.HoseReel || kind == PileKind.HandPump || kind == PileKind.FuelPump) return KnowHowRules.Happening.WateringPlaced;
        if (kind == PileKind.VentOpener) return KnowHowRules.Happening.VentOpenerPlaced;
        if (PoweredUpgrades.IsKind(kind) || kind == PileKind.ElectricHeater) return KnowHowRules.Happening.PoweredPlaced;
        if (kind == PileKind.BatteryCharger) return KnowHowRules.Happening.CordlessPlaced;
        if (CabinHeat.IsKind(kind)) return KnowHowRules.Happening.HearthUpgraded;
        if (kind == PileKind.PowerShedSite) return KnowHowRules.Happening.ElectricianHired;
        if (ChickenCoop.IsAny(kind)) return KnowHowRules.Happening.ChickensKept; // slice L1a
        if (kind == PileKind.ProcessingStation) return KnowHowRules.Happening.BirdProcessed; // slice L1d
        if (GoatShed.IsAny(kind)) return KnowHowRules.Happening.GoatsKept; // slice L2a
        if (kind == PileKind.MilkStand) return KnowHowRules.Happening.GoatsMilked; // slice L2b
        if (Rabbitry.IsAny(kind)) return KnowHowRules.Happening.RabbitsKept; // slice L3
        if (kind == PileKind.DeliveryPad) return KnowHowRules.Happening.DeliveryPadPlaced;
        if (IsBarnKind(kind)) return KnowHowRules.Happening.BarnPlaced;
        if (kind == PileKind.DrilledWellSite || kind == PileKind.DrilledWell) return KnowHowRules.Happening.DrilledWellPlaced;
        if (PowerStructures.IsPowerKind(kind)) return KnowHowRules.Happening.PowerShedPlaced;
        return null;
    }

    // What is fitted in a spot inside a greenhouse: the heat (G4), the Hose Bib (G5) and the Vent Opener (G6, which also fits a Cold Frame).
    // The Small Cabin's heaters (H1) are fittings too, in the cabin's heater spot.
    public static bool IsHouseFitting(PileKind kind) => IsHeatKind(kind) || kind == PileKind.HoseBib || kind == PileKind.VentOpener || kind == PileKind.ThermostatController || CabinHeat.IsKind(kind)
        || kind == PileKind.CabinWoodStove
        || kind == PileKind.CabinFireplace   // the stone Fireplace & Chimney (2026-12-19): laid out on the cabin, no pile of its own
        || IsAddOnKind(kind);                // and the shutters, flower boxes and porch (2026-12-26), likewise

    // Which spot a fitting takes: the heater spot (stove or heater), the barrel spot, the hose bib's, or the vent opener's.
    static int SpotGroup(PileKind kind) => kind == PileKind.WaterBarrels ? 1 : kind == PileKind.HoseBib ? 2 : kind == PileKind.VentOpener ? 3 : kind == PileKind.ThermostatController ? 4 : CabinHeat.IsKind(kind) ? 5 : kind == PileKind.CabinWoodStove ? 6 : kind == PileKind.CabinFireplace ? 7 : IsAddOnKind(kind) ? 8 + (int)kind - (int)PileKind.CabinShutters : 0;

    // What a fitting can go in: a walk-in greenhouse, or for the Vent Opener (G6) a Cold Frame too.
    public static bool IsFittingHost(PileKind fitting, PileKind host) =>
        fitting == PileKind.CabinWoodStove ? host == PileKind.ModularCabin   // the Wood Stove: only in the modular cabin, at its stove spot (2026-12-18)
        : fitting == PileKind.CabinFireplace ? host == PileKind.ModularCabin   // the Fireplace & Chimney: outside the modular cabin's right gable (2026-12-19)
        : IsAddOnKind(fitting) ? host == PileKind.ModularCabin                 // the shutters, flower boxes and porch: on the modular cabin (2026-12-26)
        : CabinHeat.IsKind(fitting) ? IsFinishedCabin(host) : IsWalkIn(host) || (fitting == PileKind.VentOpener && IsColdFrame(host)); // a cabin heater goes only in a Small Cabin (H1)

    // The Cold Frame or greenhouse a Vent Opener is fitted to (G6), or null.
    public WoodPileState OpenerHost(WoodPileState opener)
    {
        foreach (WoodPileState pile in piles)
            if (IsFittingHost(PileKind.VentOpener, pile.kind) && HeatSlotOf(pile, PileKind.VentOpener, out Vector3 world, out _) &&
                Vector2.Distance(new Vector2(world.x, world.z), new Vector2(opener.position.x, opener.position.z)) < 0.4f)
                return pile;
        return null;
    }

    public static GreenhouseHeatRules.Heat HeatOf(PileKind kind) =>
        kind == PileKind.GreenhouseStove ? GreenhouseHeatRules.Heat.Stove : kind == PileKind.PropaneHeater ? GreenhouseHeatRules.Heat.Propane :
        kind == PileKind.ElectricHeater ? GreenhouseHeatRules.Heat.Electric : GreenhouseHeatRules.Heat.Barrels;

    // 0 small, 1 medium, 2 large, for either kind of house.
    public static int HouseSizeIndex(PileKind houseKind) => IsGlassHouse(houseKind) ? (int)GlassSizeOf(houseKind) : (int)HoopSizeOf(houseKind);

    // Where a heat kind goes in this house (the world point on the ground plane of the house, and the facing), or false if it has no room for it.
    public static bool HeatSlotOf(WoodPileState house, PileKind heatKind, out Vector3 world, out float yaw)
    {
        world = house.position;
        yaw = house.yaw;
        // A cabin heater (H1): the Small Cabin's heater spot on its left wall, facing into the room.
        if (CabinHeat.IsKind(heatKind))
        {
            if (!IsFinishedCabin(house.kind))
                return false;
            world = CabinHeat.SpotOf(house);
            yaw = house.yaw + CabinHeat.SpotYaw;
            return true;
        }
        // The Wood Stove (2026-12-18): the modular cabin's stove spot on its back wall, facing into the room.
        if (heatKind == PileKind.CabinWoodStove)
        {
            if (house.kind != PileKind.ModularCabin)
                return false;
            world = StoveSpotOf(house);
            yaw = house.yaw + StoveRules.SpotYaw;
            return true;
        }
        // The Fireplace & Chimney (2026-12-19): outside the modular cabin's right gable end, centred on its middle wall section.
        if (heatKind == PileKind.CabinFireplace)
        {
            if (house.kind != PileKind.ModularCabin)
                return false;
            world = FireplaceSpotOf(house);
            yaw = house.yaw;   // the Build ghost is the fireplace's own pieces, drawn in the cabin's frame (PlacementGhost)
            return true;
        }
        // The shutters, flower boxes and porch (2026-12-26): each at its own spot on the modular cabin, the ghost drawn in the cabin's frame.
        if (IsAddOnKind(heatKind))
        {
            if (house.kind != PileKind.ModularCabin)
                return false;
            world = AddOnSpotOf(house, AddOnOfKind(heatKind));
            yaw = house.yaw;
            return true;
        }
        // The Vent Opener (G6): inside a Cold Frame's back wall, or inside a greenhouse's front wall right of the door.
        if (heatKind == PileKind.VentOpener)
        {
            (float vx, float vz) = IsColdFrame(house.kind) ? VentRules.FrameSpot() : VentRules.HouseSpot(HouseLength(house.kind));
            world = house.position + Quaternion.Euler(0f, house.yaw, 0f) * new Vector3(vx, 0f, vz);
            yaw = house.yaw + (IsColdFrame(house.kind) ? 180f : 0f); // its back against the wall either way
            return IsFittingHost(heatKind, house.kind);
        }
        // The Thermostat Controller (E2): in the middle of the inside of the back wall, facing into the house.
        if (heatKind == PileKind.ThermostatController)
        {
            world = house.position + Quaternion.Euler(0f, house.yaw, 0f) * new Vector3(0f, 0f, HouseLength(house.kind) / 2f - VentRules.Inset);
            yaw = house.yaw + 180f;
            return IsWalkIn(house.kind);
        }
        // The Hose Bib (G5): on the inside of the front wall, beside the door, in every greenhouse.
        if (heatKind == PileKind.HoseBib)
        {
            (float bx, float bz) = WateringRules.BibSpot(HouseLength(house.kind));
            world = house.position + Quaternion.Euler(0f, house.yaw, 0f) * new Vector3(bx, 0f, bz);
            return true;
        }
        bool glass = IsGlassHouse(house.kind);
        int size = HouseSizeIndex(house.kind);
        GreenhouseHeatRules.Heat heat = HeatOf(heatKind);
        if (!GreenhouseHeatRules.Fits(glass, size, heat))
            return false;
        float x, z;
        bool along = false;
        if (heat == GreenhouseHeatRules.Heat.Barrels ? !GreenhouseHeatRules.BarrelSpot(glass, size, out x, out z, out along) : !GreenhouseHeatRules.HeaterSpot(glass, size, out x, out z))
            return false;
        world = house.position + Quaternion.Euler(0f, house.yaw, 0f) * new Vector3(x, 0f, z);
        yaw = house.yaw + (along ? 90f : 0f);
        return true;
    }

    // What stands in that house's spot for this kind (the stove and the heater share the heater spot), or null.
    public WoodPileState HeatInSlot(WoodPileState house, PileKind heatKind)
    {
        if (!HeatSlotOf(house, heatKind, out Vector3 world, out _))
            return null;
        int group = SpotGroup(heatKind);
        foreach (WoodPileState pile in piles)
            if (IsHouseFitting(pile.kind) && SpotGroup(pile.kind) == group && Vector2.Distance(new Vector2(pile.position.x, pile.position.z), new Vector2(world.x, world.z)) < 0.4f)
                return pile;
        return null;
    }

    // The stove, heater and barrels inside a house.
    public List<WoodPileState> HeatersIn(WoodPileState house)
    {
        var list = new List<WoodPileState>();
        foreach (WoodPileState pile in piles)
            if (IsHouseFitting(pile.kind) && HouseAt(pile.position) == house)
                list.Add(pile);
        return list;
    }

    // Every spot for this kind in the houses within range: Placement Mode snaps to these.
    public List<(Vector3 world, float yaw, WoodPileState house, bool taken)> HeatSlots(PileKind heatKind, Vector3 near, float range)
    {
        var slots = new List<(Vector3 world, float yaw, WoodPileState house, bool taken)>();
        foreach (WoodPileState pile in piles)
        {
            if (!IsFittingHost(heatKind, pile.kind) || Vector3.Distance(pile.position, near) > range + 10f)
                continue;
            if (HeatSlotOf(pile, heatKind, out Vector3 world, out float yaw) && Vector3.Distance(world, near) <= range)
                slots.Add((world, yaw, pile, HeatInSlot(pile, heatKind) != null || (heatKind == PileKind.CabinFireplace && HasAddOn(pile, FireplaceRules.AddOn))
                    || (IsAddOnKind(heatKind) && HasAddOn(pile, AddOnOfKind(heatKind)))));
        }
        return slots;
    }

    bool CanBuildHeatAt(PileKind kind, BuildSpot spot, out string reason)
    {
        WoodPileState house = null;
        foreach (WoodPileState pile in piles)
        {
            if (!IsFittingHost(kind, pile.kind) || !HeatSlotOf(pile, kind, out Vector3 world, out _))
                continue;
            if (Vector2.Distance(new Vector2(world.x, world.z), new Vector2(spot.point.x, spot.point.z)) < 0.5f)
            {
                house = pile;
                break;
            }
        }
        if (house == null)
        {
            WoodPileState inside = HouseAt(spot.point);
            reason = kind == PileKind.CabinFireplace ? FireplaceRules.NotFinished : IsAddOnKind(kind) ? CabinAddOns.ById(AddOnOfKind(kind)).NotFinished : kind == PileKind.CabinWoodStove ? StoveRules.NotInCabin : CabinHeat.IsKind(kind) ? HearthRules.HeaterSpot : kind == PileKind.VentOpener ? VentRules.NoSpot : kind == PileKind.ThermostatController ? PoweredRules.ControllerSpot
                : inside != null && !HeatSlotOf(inside, kind, out _, out _) ? GreenhouseHeatRules.NoRoom(HeatOf(kind)) : GreenhouseHeatRules.NoSpot;
            return false;
        }
        // The Fireplace & Chimney is laid out, not set up: one per cabin, clear ground for the chimney, and no Hammer to lay it out.
        if (kind == PileKind.CabinFireplace)
        {
            reason = HasAddOn(house, FireplaceRules.AddOn) ? FireplaceRules.Taken : IsFireplaceBlocked(house) ? FireplaceRules.Blocked
                // its hearth wall replaces the right side window: not over shutters or a flower box built or stocked there (2026-12-26)
                : ShutterStates.SomethingOnWindow(BlueprintOf(house), house.blueprintPieces, FireplaceRules.ReplacedWall) ? ShutterRules.RightWindowTaken : "";
            return reason == "";
        }
        // The shutters, flower boxes and porch (2026-12-26) are laid out the same way: one of each per cabin, no Hammer to lay them out.
        if (IsAddOnKind(kind))
        {
            string addOn = AddOnOfKind(kind);
            reason = HasAddOn(house, addOn) ? CabinAddOns.ById(addOn).Taken : addOn == PorchRules.AddOn && IsPorchBlocked(house) ? PorchRules.Blocked : "";
            return reason == "";
        }
        if (HeatInSlot(house, kind) != null)
        {
            reason = kind == PileKind.CabinWoodStove ? StoveRules.Taken : GreenhouseHeatRules.SpotTaken;
            return false;
        }
        if (!HammerEquipped && kind != PileKind.CabinWoodStove)   // the stove is set up whole, no Hammer
        {
            reason = WellsAndOuthouses.EquipHammerToBuild;
            return false;
        }
        reason = "";
        return true;
    }

    // Takes a Cold Frame's beds away with it (Dismantle, once they are empty).
    public void RemoveFrameBeds(WoodPileState frame)
    {
        foreach (WoodPileState bed in BedsInFrame(frame))
            RemovePile(bed);
        foreach (WoodPileState bench in BenchesIn(frame))
            RemovePile(bench);
    }

    bool CanBuildColdFrameAt(PileKind kind, BuildSpot spot, float yaw, bool aimed, out string reason)
    {
        ColdFrameRules.Size size = ColdFrameSizeOf(kind);
        FenceRules.Segment line = FrameLine(spot.point, yaw, size);
        if (!spot.onTerrain)
        {
            reason = aimed ? "No clear ground there." : "No clear ground in front of you.";
            return false;
        }
        if (Vector3.Angle(spot.normal, Vector3.up) > maxSlope)
        {
            reason = aimed ? "The ground there is too steep." : "The ground in front of you is too steep.";
            return false;
        }
        for (int i = 0; i <= 4; i++)
        {
            float t = i / 4f;
            var p = new Vector3(line.a.x + (line.b.x - line.a.x) * t, spot.point.y, line.a.z + (line.b.z - line.a.z) * t);
            if (Animal.IsOverWater(p, out _))
            {
                reason = "Can't build that in water.";
                return false;
            }
            if (FindTree(p, GardenRules.TreeClearance) >= 0)
            {
                reason = "Too close to a tree - a cold frame needs open sky.";
                return false;
            }
        }
        foreach (WoodPileState other in piles)
        {
            float off = IsFenceLike(other.kind)
                ? Mathf.Min(FenceRules.DistanceToSegment(line.a, FenceSegmentOf(other)), FenceRules.DistanceToSegment(line.b, FenceSegmentOf(other)),
                            FenceRules.DistanceToSegment(new FenceRules.Point(spot.point.x, spot.point.z), FenceSegmentOf(other)))
                : FenceRules.DistanceToSegment(new FenceRules.Point(other.position.x, other.position.z), line);
            float need = IsFenceLike(other.kind) ? ColdFrameRules.Depth / 2f + 0.05f
                       : IsBedKind(other.kind) ? ColdFrameRules.Depth / 2f + GardenRules.BedSize / 2f + 0.05f
                       : IsColdFrame(other.kind) ? ColdFrameRules.Depth + 0.1f
                       : ColdFrameRules.Depth / 2f + 0.9f;
            if (off < need)
            {
                reason = IsBedKind(other.kind) ? "Overlaps a garden bed." : IsFenceLike(other.kind) ? "Runs into a fence." : $"Too close to the {PileName(other.kind)}.";
                return false;
            }
        }
        if (FireManager.Instance != null && FireManager.Instance.NearestLit(spot.point, minSpacing) != null)
        {
            reason = "Too close to the fire.";
            return false;
        }
        if (!HammerEquipped)
        {
            reason = WellsAndOuthouses.EquipHammerToBuild;
            return false;
        }
        reason = "";
        return true;
    }

    // A garden fence panel or gate (GB4a, FenceRules): placed end to end round beds, its own spacing rules.
    // A Fence Site (Fence_Layout_and_Supply.md) is not one: it keeps nothing out and sets no gate's height until it is built.
    public static bool IsFenceKind(PileKind kind) => kind == PileKind.WattleFence || kind == PileKind.DeerFence || kind == PileKind.FenceGate || kind == PileKind.SplitRailFence;

    public static FenceRules.Type FenceTypeOf(PileKind kind) =>
        kind == PileKind.WattleFence ? FenceRules.Type.Wattle : kind == PileKind.DeerFence ? FenceRules.Type.Deer
        : kind == PileKind.SplitRailFence ? FenceRules.Type.SplitRail : FenceRules.Type.Gate;

    // --- Fence Sites (Fence_Layout_and_Supply.md): a section or gate laid out, waiting for its materials and the Hammer ---

    public static bool IsFenceSite(PileKind kind) => kind == PileKind.FenceSite;

    // --- Modular buildings (docs/superpowers/specs/2026-12-11-modular-buildings-design.md): a blueprint site's pieces ---

    static BuildingBlueprint smallCabinBlueprint;

    // The blueprint a site (or a finished modular cabin) is built from: the Small Cabin's, from Resources/Blueprints/SmallCabin when it is there.
    public BuildingBlueprint BlueprintOf(WoodPileState site) => smallCabinBlueprint != null ? smallCabinBlueprint : (smallCabinBlueprint = SmallCabinBlueprint.Load());

    public BlueprintPiece BlueprintPieceOf(WoodPileState site, string pieceId) => BlueprintOf(site).pieces.Find(p => p.id == pieceId);

    // Gives a site a saved state for every piece of its blueprint (a new site, or a blueprint that gained pieces since it was saved).
    public void EnsureBlueprintStates(WoodPileState site)
    {
        if (site.blueprintPieces == null)
            site.blueprintPieces = new List<BlueprintPieceState>();
        foreach (BlueprintPiece p in BlueprintOf(site).pieces)
            if (BlueprintRules.StateFor(site.blueprintPieces, p.id) == null)
                site.blueprintPieces.Add(new BlueprintPieceState { id = p.id });
    }

    // R on a piece: moves what the player carries into it, only what it still needs and only once its step is open. Returns how many moved.
    public int StockBlueprintPiece(WoodPileState site, string pieceId)
    {
        InventoryManager inventory = InventoryManager.Instance;
        BuildingBlueprint bp = BlueprintOf(site);
        BlueprintPiece piece = BlueprintPieceOf(site, pieceId);
        BlueprintPieceState state = BlueprintRules.StateFor(site.blueprintPieces, pieceId);
        if (inventory == null || piece == null || state == null)
            return 0;
        int moved = 0;
        foreach (BlueprintCost c in piece.cost)
        {
            int take = BlueprintRules.Accepts(bp, site.blueprintPieces, piece, state, c.itemId, inventory.Player.Count(c.itemId));
            int removed = take > 0 ? inventory.Player.Remove(c.itemId, take) : 0;
            if (removed <= 0)
                continue;
            BlueprintCost have = state.stocked.Find(s => s.itemId == c.itemId);
            if (have != null) have.count += removed;
            else state.stocked.Add(new BlueprintCost { itemId = c.itemId, count = removed });
            moved += removed;
        }
        if (moved > 0)
            NotifyChanged(site);
        return moved;
    }

    // E on a piece: gives its stocked materials back to the pack (what doesn't fit is dropped at the site), until the Hammer has started on it.
    public int TakeBackBlueprintPiece(WoodPileState site, string pieceId)
    {
        BlueprintPieceState state = BlueprintRules.StateFor(site.blueprintPieces, pieceId);
        if (!BlueprintRules.CanTakeBack(state) || state.stocked.Count == 0)
            return 0;
        InventoryManager inventory = InventoryManager.Instance;
        int back = 0;
        foreach (BlueprintCost c in state.stocked)
        {
            int added = inventory != null ? inventory.AddToPlayer(c.itemId, c.count) : 0;
            if (added < c.count)
                DropPile(site.position, c.itemId, c.count - added);
            back += c.count;
        }
        state.stocked.Clear();
        NotifyChanged(site);
        return back;
    }

    // One Hammer blow on a piece (AxeTool.UpdateHammering). Returns true on the blow that finishes the piece; the view shows it built.
    public bool BlueprintBlow(WoodPileState site, string pieceId, float efficiency)
    {
        BlueprintPiece piece = BlueprintPieceOf(site, pieceId);
        BlueprintPieceState state = BlueprintRules.StateFor(site.blueprintPieces, pieceId);
        if (piece == null || !BlueprintRules.TryBlow(BlueprintOf(site), site.blueprintPieces, piece, state, efficiency, out bool finished))
            return false;
        if (finished)
            NotifyChanged(site);
        return finished;
    }

    // When the last required piece is in, the site becomes a modular Small Cabin in place. It has no hearth: a fireplace (an add-on, later) or a
    // cabin heater warms it.
    public bool CompleteBlueprint(WoodPileState site)
    {
        if (site.kind != PileKind.CabinBlueprintSite || !BlueprintRules.Complete(BlueprintOf(site), site.blueprintPieces))
            return false;
        site.kind = PileKind.ModularCabin;
        site.buildProgress = 0f;
        if (pileViews.TryGetValue(site.id, out GameObject oldView) && oldView != null)
            Destroy(oldView);
        pileViews.Remove(site.id);
        SpawnPile(site);
        PileChanged?.Invoke(site);
        return true;
    }

    // --- The stone Fireplace & Chimney (docs/superpowers/specs/2026-12-19-stone-fireplace-design.md): an add-on of the modular cabin ---

    public static bool HasAddOn(WoodPileState cabin, string addOn) => cabin != null && cabin.addOns != null && cabin.addOns.Contains(addOn);

    // Each cabin add-on's Build-tab kind (CabinAddOns has the rest; PileKind lives here, out of the Economy rules' reach).
    public static PileKind AddOnKind(string addOn) => addOn switch
    {
        FireplaceRules.AddOn => PileKind.CabinFireplace,
        ShutterRules.AddOn => PileKind.CabinShutters,
        FlowerBoxRules.AddOn => PileKind.CabinFlowerBoxes,
        PorchRules.AddOn => PileKind.CabinPorch,
        _ => PileKind.Felled,
    };

    // The add-on a Build-tab kind lays out, or null.
    public static string AddOnOfKind(PileKind kind) => kind switch
    {
        PileKind.CabinFireplace => FireplaceRules.AddOn,
        PileKind.CabinShutters => ShutterRules.AddOn,
        PileKind.CabinFlowerBoxes => FlowerBoxRules.AddOn,
        PileKind.CabinPorch => PorchRules.AddOn,
        _ => null,
    };

    public static bool IsAddOnKind(PileKind kind) => AddOnOfKind(kind) != null;

    // --- The shutters, flower boxes and porch (docs/superpowers/specs/2026-12-26-cabin-addons-design.md): laid out, cancelled and taken down
    // like the fireplace, without a fire. (The fireplace keeps its own methods below for its fire and chimney.)

    // Where an add-on's Build ghost snaps on the cabin (CabinAddOns' spot, in the blueprint's ring coordinates).
    public static Vector3 AddOnSpotOf(WoodPileState cabin, string addOn)
    {
        if (addOn == FireplaceRules.AddOn || CabinAddOns.ById(addOn) == null)
            return FireplaceSpotOf(cabin);
        return cabin.position + Quaternion.Euler(0f, cabin.yaw, 0f) * AddOnSpotLocal(addOn);
    }

    // The same spot in the cabin's own space (PlacementGhost draws the add-on's pieces around it).
    public static Vector3 AddOnSpotLocal(string addOn)
    {
        CabinAddOn a = CabinAddOns.ById(addOn);
        if (addOn == FireplaceRules.AddOn || a == null)
            return FireplaceSpotLocal;
        return CabinLayout.RingToLocal(new Vector3(a.SpotRingX, a.SpotRingY, 0f));
    }

    // The modular cabin whose spot for this add-on is at this point, or null.
    public WoodPileState AddOnCabinAt(string addOn, Vector3 point)
    {
        foreach (WoodPileState pile in piles)
            if (pile.kind == PileKind.ModularCabin)
            {
                Vector3 spot = AddOnSpotOf(pile, addOn);
                if (Vector2.Distance(new Vector2(spot.x, spot.z), new Vector2(point.x, point.z)) < 0.5f)
                    return pile;
            }
        return null;
    }

    // Whether anything else stands where the porch goes: another pile's centre in front of the cabin's front wall, within the deck and its steps.
    public bool IsPorchBlocked(WoodPileState cabin)
    {
        Quaternion back = Quaternion.Inverse(Quaternion.Euler(0f, cabin.yaw, 0f));
        Vector3 nearCorner = CabinLayout.RingToLocal(new Vector3(-0.1f, -0.15f, 0f)), farCorner = CabinLayout.RingToLocal(new Vector3(6.4f, -PorchRules.FootprintDepth, 0f));
        foreach (WoodPileState pile in piles)
        {
            if (pile == cabin || pile.kind == PileKind.Felled)
                continue;
            Vector3 local = back * (pile.position - cabin.position);
            if (local.x >= nearCorner.x && local.x <= farCorner.x && local.z <= nearCorner.z && local.z >= farCorner.z)
                return true;
        }
        return false;
    }

    // Lays an add-on out on the cabin: its pieces show as ghosts to stock and hammer.
    public string StartAddOn(WoodPileState cabin, string addOn)
    {
        CabinAddOn a = CabinAddOns.ById(addOn);
        if (cabin.addOns == null)
            cabin.addOns = new List<string>();
        if (cabin.addOns.Contains(addOn))
            return a.Taken;
        EnsureBlueprintStates(cabin);
        cabin.addOns.Add(addOn);
        NotifyChanged(cabin);
        return a.LaidOut;
    }

    // Cancels an add-on still going up: what is stocked comes back whole and half of what is built (what doesn't fit is dropped at its spot).
    public string CancelAddOn(WoodPileState cabin, string addOn)
    {
        if (addOn == FireplaceRules.AddOn)
            return CancelFireplace(cabin);
        if (!HasAddOn(cabin, addOn))
            return "";
        BuildingBlueprint bp = BlueprintOf(cabin);
        GiveBack(cabin, BlueprintRules.AddOnRefund(bp, cabin.blueprintPieces, addOn), AddOnDropOf(cabin));
        BlueprintRules.ResetAddOn(bp, cabin.blueprintPieces, addOn);
        cabin.addOns.Remove(addOn);
        NotifyChanged(cabin);
        return CabinAddOns.ById(addOn).Cancelled;
    }

    // With the Hammer: a built add-on comes down, giving back what is stocked whole and half of what is built (the porch's steps give way to
    // the cabin's front steps again). The fireplace comes down at its fire instead (TakeDownFireplace).
    public string TakeDownAddOn(WoodPileState cabin, string addOn, Transform view)
    {
        if (addOn == FireplaceRules.AddOn)
            return TakeDownFireplace(cabin, view);
        if (!HasAddOn(cabin, addOn))
            return "";
        var refund = new StructureRefund(AddOnDropOf(cabin), view);
        BuildingBlueprint bp = BlueprintOf(cabin);
        foreach (BlueprintCost c in BlueprintRules.AddOnRefund(bp, cabin.blueprintPieces, addOn))
            refund.Return(c.itemId, c.count);
        BlueprintRules.ResetAddOn(bp, cabin.blueprintPieces, addOn);
        cabin.addOns.Remove(addOn);
        NotifyChanged(cabin);
        string what = refund.Describe(CabinAddOns.NameOf(addOn));
        return addOn == PorchRules.AddOn ? what + " The front steps are back." : what;
    }

    // E on a built pair of shutters (ShutterView): shut or open, saved with the cabin's pieces.
    public void SetShutterClosed(WoodPileState cabin, string pieceId, bool closed)
    {
        BlueprintPieceState s = BlueprintRules.StateFor(cabin.blueprintPieces, pieceId);
        if (s == null || !s.built || s.closed == closed)
            return;
        s.closed = closed;
        PileChanged?.Invoke(cabin);   // saved; the view swings the leaves itself, so the cabin isn't redrawn
    }

    // Where the Build tab's ghost snaps: outside the right gable end, at the middle of the chimney's footprint.
    public static readonly Vector3 FireplaceSpotLocal = new Vector3((FireplaceRules.FootprintMinX + FireplaceRules.FootprintMaxX) / 2f, 0f, 0f);

    public static Vector3 FireplaceSpotOf(WoodPileState cabin) => cabin.position + Quaternion.Euler(0f, cabin.yaw, 0f) * FireplaceSpotLocal;

    // Where what doesn't fit in the pack is dropped: just beyond the chimney's footprint, so the pile never blocks laying it out again.
    public static Vector3 FireplaceDropOf(WoodPileState cabin) =>
        cabin.position + Quaternion.Euler(0f, cabin.yaw, 0f) * new Vector3(FireplaceRules.FootprintMaxX + 0.8f, 0f, 0f);

    // The modular cabin whose fireplace spot is at this point, or null.
    public WoodPileState FireplaceCabinAt(Vector3 point)
    {
        foreach (WoodPileState pile in piles)
            if (pile.kind == PileKind.ModularCabin)
            {
                Vector3 spot = FireplaceSpotOf(pile);
                if (Vector2.Distance(new Vector2(spot.x, spot.z), new Vector2(point.x, point.z)) < 0.5f)
                    return pile;
            }
        return null;
    }

    // Whether anything else stands where the chimney goes (another pile's centre inside its footprint outside the right wall).
    public bool IsFireplaceBlocked(WoodPileState cabin)
    {
        Quaternion back = Quaternion.Inverse(Quaternion.Euler(0f, cabin.yaw, 0f));
        foreach (WoodPileState pile in piles)
        {
            if (pile == cabin || pile.kind == PileKind.Felled)
                continue;
            Vector3 local = back * (pile.position - cabin.position);
            if (local.x >= FireplaceRules.FootprintMinX && local.x <= FireplaceRules.FootprintMaxX && Mathf.Abs(local.z) <= FireplaceRules.FootprintHalfZ)
                return true;
        }
        return false;
    }

    // Lays the fireplace out on the cabin: its two pieces show as ghosts to stock and hammer.
    public string StartFireplace(WoodPileState cabin)
    {
        if (cabin.addOns == null)
            cabin.addOns = new List<string>();
        if (cabin.addOns.Contains(FireplaceRules.AddOn))
            return FireplaceRules.Taken;
        EnsureBlueprintStates(cabin);
        cabin.addOns.Add(FireplaceRules.AddOn);
        NotifyChanged(cabin);
        return FireplaceRules.LaidOut;
    }

    // Cancels a fireplace still going up: what is stocked comes back whole and half of what is built (what doesn't fit is dropped by the
    // cabin), and the window wall comes back. A finished fireplace is taken down at its fire instead (TakeDownFireplace).
    public string CancelFireplace(WoodPileState cabin)
    {
        if (!HasAddOn(cabin, FireplaceRules.AddOn))
            return "";
        BuildingBlueprint bp = BlueprintOf(cabin);
        GiveBack(cabin, BlueprintRules.AddOnRefund(bp, cabin.blueprintPieces, FireplaceRules.AddOn));
        BlueprintRules.ResetAddOn(bp, cabin.blueprintPieces, FireplaceRules.AddOn);
        cabin.addOns.Remove(FireplaceRules.AddOn);
        NotifyChanged(cabin);
        return FireplaceRules.Cancelled;
    }

    // Materials back to the pack; what doesn't fit is dropped beside the cabin's right gable.
    void GiveBack(WoodPileState cabin, List<BlueprintCost> back) => GiveBack(cabin, back, FireplaceDropOf(cabin));

    // The other add-ons drop what doesn't fit beside the left gable end, clear of the porch, the windows and the chimney (2026-12-26).
    public static Vector3 AddOnDropOf(WoodPileState cabin) => cabin.position + Quaternion.Euler(0f, cabin.yaw, 0f) * CabinLayout.RingToLocal(new Vector3(-1.2f, 1.0f, 0f));

    void GiveBack(WoodPileState cabin, List<BlueprintCost> back, Vector3 drop)
    {
        InventoryManager inventory = InventoryManager.Instance;
        foreach (BlueprintCost c in back)
        {
            int added = inventory != null ? inventory.AddToPlayer(c.itemId, c.count) : 0;
            if (added < c.count)
                DropPile(drop, c.itemId, c.count - added);
        }
    }

    // Where the fireplace's fire burns: in the firebox, just outside the right wall's inside face, on the cabin's floor line.
    public static Vector3 FireplaceFireSpot(WoodPileState cabin) =>
        cabin.position + Quaternion.Euler(0f, cabin.yaw, 0f) * new Vector3(FireplaceRules.FireX, 0f, FireplaceRules.FireZ) + Vector3.up * StoveRules.FloorHeight;

    // The chimney top in the cabin's own space, for the smoke: over the stack, ChimneyAboveRidge above the ridge.
    public static readonly Vector3 FireplaceChimneyTopLocal = new Vector3(FireplaceRules.ChimneyTopX, FireplaceRules.ChimneyTopY, 0f);

    public CampfireState FireplaceFire(WoodPileState cabin) =>
        FireManager.Instance != null && HasAddOn(cabin, FireplaceRules.AddOn) ? FireManager.Instance.FireNear(FireplaceFireSpot(cabin), 0.5f) : null;

    // The modular cabin whose fireplace this fire is, or null.
    public WoodPileState CabinOfFireplace(CampfireState fire)
    {
        if (fire == null)
            return null;
        foreach (WoodPileState pile in piles)
            if (pile.kind == PileKind.ModularCabin && HasAddOn(pile, FireplaceRules.AddOn) && FireplaceFire(pile) == fire)
                return pile;
        return null;
    }

    // After a Hammer blow on a finished cabin: once the fireplace's last piece is in, its fire appears (unlit, no fuel). False otherwise.
    public bool CompleteFireplace(WoodPileState cabin)
    {
        if (cabin == null || cabin.kind != PileKind.ModularCabin || !HasAddOn(cabin, FireplaceRules.AddOn) ||
            !BlueprintRules.AddOnComplete(BlueprintOf(cabin), cabin.blueprintPieces, FireplaceRules.AddOn) || FireManager.Instance == null)
            return false;
        if (FireplaceFire(cabin) != null)
            return false;
        FireManager.Instance.BuildFurnished(FireplaceFireSpot(cabin), cabin.yaw + FireplaceRules.FireYaw);
        return true;
    }

    // With the Hammer, the fire out and its pieces out: the fireplace comes down. Its fire's pot, unburnt Firewood and Ash come back, and half
    // the Stone and Clay of its pieces; the window wall comes back.
    public string TakeDownFireplace(WoodPileState cabin, Transform view)
    {
        if (!HasAddOn(cabin, FireplaceRules.AddOn))
            return "";
        CampfireState fire = FireplaceFire(cabin);
        if (fire != null && fire.lit)
            return FireplaceRules.StillLit;
        var refund = new StructureRefund(FireplaceDropOf(cabin), view);
        FireManager fires = FireManager.Instance;
        if (fire != null && fires != null)
        {
            refund.Return(FireManager.FirewoodId, Mathf.FloorToInt(fire.fuelHours / fires.HoursPerFirewood));
            refund.Return(AshRules.ItemId, FireManager.AshReady(fire));
            fires.RemoveFire(fire);   // gives back its fitted pieces and a pot on it
        }
        BuildingBlueprint bp = BlueprintOf(cabin);
        foreach (BlueprintCost c in BlueprintRules.AddOnRefund(bp, cabin.blueprintPieces, FireplaceRules.AddOn))
            refund.Return(c.itemId, c.count);
        BlueprintRules.ResetAddOn(bp, cabin.blueprintPieces, FireplaceRules.AddOn);
        cabin.addOns.Remove(FireplaceRules.AddOn);
        NotifyChanged(cabin);
        return refund.Describe(FireplaceRules.Name);
    }

    // A Small Cabin you can live in: the old one, or the modular one once its last piece is in. Neither its site counts.
    public static bool IsFinishedCabin(PileKind k) => k == PileKind.Cabin || k == PileKind.ModularCabin;

    public static bool IsModularCabin(PileKind k) => k == PileKind.ModularCabin || k == PileKind.CabinBlueprintSite;

    // Where a modular cabin site actually stands for an aimed point: level, on the highest ground under its footing with
    // CabinLayout.FootingShowing of stone above it. Every other kind stands where it is aimed.
    public static Vector3 SitePoint(PileKind kind, Vector3 point, float yaw) =>
        kind == PileKind.CabinBlueprintSite ? CabinSiteOn(point, yaw, out _)
        : kind == PileKind.WallToolRack ? WallRackSnap(SetUpFeetPoint(kind, point, yaw), yaw)   // the Wall Tool Rack, back against a wall (2026-12-23)
        : IsSetUpKind(kind) ? SetUpFeetPoint(kind, point, yaw)   // a Step Ladder, bed, seat or table stands on its feet, not on whatever was aimed at
        : point;

    // The ground is read under the footing's corners, the middles of its sides and its centre (CabinLayout.RingToLocal: 6.3 x 4.8 m).
    static Vector3 CabinSiteOn(Vector3 point, float yaw, out float fall)
    {
        var heights = new List<float>(9);
        Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
        for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
                if (TerrainHeightAt(point + turn * new Vector3(i * 3.15f, 0f, j * 2.4f), out float h))
                    heights.Add(h);
        if (heights.Count == 0)
        {
            fall = 0f;
            return point;
        }
        return new Vector3(point.x, CabinLayout.SiteHeight(heights, out fall), point.z);
    }

    // The terrain's height under a point, ignoring everything standing on it (the cabin's own pieces included).
    static bool TerrainHeightAt(Vector3 at, out float height)
    {
        height = 0f;
        float best = float.MaxValue;
        foreach (RaycastHit hit in Physics.RaycastAll(at + Vector3.up * 30f, Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!(hit.collider is TerrainCollider) || hit.distance >= best)
                continue;
            best = hit.distance;
            height = hit.point.y;
        }
        return best < float.MaxValue;
    }

    // The modular cabin's shape for placement, eaves and rain. Only the modular kinds have one; the old cabin keeps Shelter's own numbers.
    public static CabinLayout CabinLayoutFor(PileKind kind) => CabinLayout.Modular;

    // How far other things keep from a cabin's centre: the old cabin's cabinFootprint, or the modular cabin's half length plus a metre to walk round it.
    float CabinClearance(PileKind kind) => IsModularCabin(kind) ? Mathf.Max(cabinFootprint, CabinLayoutFor(kind).FootprintHalf.x + 1f) : cabinFootprint;

    // What taking a modular cabin down gives back: a finished one half of what its required pieces took (the old cabin's rule); a site still going up
    // everything stocked into unbuilt pieces and half of what the built ones took (BlueprintRules.Refund).
    public List<BlueprintCost> DismantleRefund(WoodPileState pile)
    {
        if (pile == null)
            return new List<BlueprintCost>();
        if (pile.kind == PileKind.ModularCabin)
            return BlueprintRules.FinishedRefund(BlueprintOf(pile));
        if (pile.kind == PileKind.CabinBlueprintSite)
            return BlueprintRules.Refund(BlueprintOf(pile), pile.blueprintPieces);
        return new List<BlueprintCost>();
    }

    // --- Set-up pieces: the Step Ladders (docs/superpowers/specs/2026-12-12-step-ladders-design.md) and, since 2026-12-18, the beds, seats
    // and tables (docs/superpowers/specs/2026-12-18-furniture-design.md). Each is a carried item, set up whole from the Build tab where it is
    // aimed and picked up whole with the Hammer; its footprint and height are its row in SetUpRules. ---

    public static bool IsLadderKind(PileKind k) => k == PileKind.StepLadder6 || k == PileKind.StepLadder8 || k == PileKind.StepLadder10;

    public static int LadderFeet(PileKind k) => k == PileKind.StepLadder6 ? 6 : k == PileKind.StepLadder8 ? 8 : k == PileKind.StepLadder10 ? 10 : 0;

    public static bool IsSetUpKind(PileKind k) => IsLadderKind(k) || (k >= PileKind.RoughStool && k <= PileKind.BedStore) || k == PileKind.WallToolRack;

    public static readonly PileKind[] SetUpKinds =
    {
        PileKind.StepLadder6, PileKind.StepLadder8, PileKind.StepLadder10, PileKind.RoughStool, PileKind.Chair, PileKind.Table, PileKind.EndTable,
        PileKind.BedRough, PileKind.BedMattress, PileKind.BedStore, PileKind.WallToolRack,
    };

    // The item a set-up piece is (and comes back as), or null for any other kind.
    public static string SetUpItemOf(PileKind k)
    {
        if (IsLadderKind(k))
            return LadderRules.IdFor(LadderFeet(k));
        switch (k)
        {
            case PileKind.RoughStool: return WorkshopRules.StoolId;
            case PileKind.Chair: return WorkshopRules.ChairId;
            case PileKind.Table: return WorkshopRules.TableId;
            case PileKind.EndTable: return WorkshopRules.EndTableId;
            case PileKind.BedRough: return FurnitureRules.BedRoughId;
            case PileKind.BedMattress: return FurnitureRules.BedMattressId;
            case PileKind.BedStore: return FurnitureRules.BedStoreId;
            case PileKind.WallToolRack: return WallRackRules.ItemId;
            default: return null;
        }
    }

    public static bool TrySetUpKindOf(string itemId, out PileKind kind)
    {
        foreach (PileKind k in SetUpKinds)
        {
            if (SetUpItemOf(k) == itemId)
            {
                kind = k;
                return true;
            }
        }
        kind = default;
        return false;
    }

    public static SetUpUse SetUpUseOf(PileKind k) => SetUpRules.RowFor(SetUpItemOf(k)).use;

    // A set-up piece that is also a store, drawn by WoodPile: the Table and End Table, and the Wall Tool Rack (2026-12-23).
    public static bool IsStoreSetUp(PileKind k) => IsSetUpKind(k) && (SetUpUseOf(k) == SetUpUse.Table || SetUpUseOf(k) == SetUpUse.Rack);

    // The art a set-up piece stands as: the ladders and beds as structures (structure_step_ladder_8ft, structure_bed_rough), the stools,
    // chairs and tables as their own item art, full size (item_chair).
    public static string SetUpArtId(PileKind k)
    {
        string item = SetUpItemOf(k);
        SetUpUse use = SetUpRules.RowFor(item).use;
        return (use == SetUpUse.Ladder || use == SetUpUse.Bed || use == SetUpUse.Rack ? "structure_" : "item_") + item;
    }

    // What the placing messages call it: "ladder", "bed", "rough stool", "chair", "table", "end table".
    static string SetUpNoun(PileKind k) =>
        IsLadderKind(k) ? "ladder" : SetUpUseOf(k) == SetUpUse.Bed ? "bed" : PileName(k).ToLowerInvariant();

    static string AOrAn(string noun) => "aeiou".IndexOf(noun[0]) >= 0 ? "an " + noun : "a " + noun;

    // A set-up piece stands on any upward, near-level surface: the ground, a cabin floor, a deck. Not on a piece that is only a ghost (it
    // isn't there yet). All four feet must touch something within LadderRules.MaxFootFall of each other, and the space it stands in, from
    // just above its feet to its top, must be clear (terrain, the surface under it and unbuilt ghost pieces apart).
    bool CanSetUpAt(PileKind kind, BuildSpot spot, float yaw, bool aimed, out string reason)
    {
        SetUpRow row = SetUpRules.RowFor(SetUpItemOf(kind));
        string noun = SetUpNoun(kind);
        if (spot.normal.y < 0.85f)
        {
            reason = aimed ? $"Too steep there to stand {AOrAn(noun)}." : $"Too steep in front of you to stand {AOrAn(noun)}.";
            return false;
        }
        if (Animal.IsOverWater(spot.point, out _))
        {
            reason = $"Can't stand {AOrAn(noun)} in water.";
            return false;
        }
        Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
        float hx = row.footX / 2f, hz = row.footZ / 2f;
        var under = new HashSet<Collider>();
        float highest = float.MinValue, lowest = float.MaxValue;
        var probes = new[] { Vector2.zero, new Vector2(-hx, -hz), new Vector2(hx, -hz), new Vector2(hx, hz), new Vector2(-hx, hz) };
        for (int i = 0; i < probes.Length; i++)
        {
            Vector3 from = spot.point + turn * new Vector3(probes[i].x, 0f, probes[i].y) + Vector3.up;
            if (!SetUpFootHit(from, out RaycastHit hit))
            {
                reason = $"A foot of the {noun} would hang in the air there.";
                return false;
            }
            BlueprintPieceView piece = hit.collider.GetComponentInParent<BlueprintPieceView>();
            if (piece != null && piece.IsGhost)
            {
                reason = "That piece isn't built yet - hammer it in first.";
                return false;
            }
            if (i > 0)
                under.Add(hit.collider);   // what the feet touch is the surface; the middle only says it isn't a ghost
            if (i == 0)
                continue;
            highest = Mathf.Max(highest, hit.point.y);
            lowest = Mathf.Min(lowest, hit.point.y);
        }
        if (!LadderRules.FeetLevelEnough(highest, lowest))
        {
            reason = $"Too uneven there for the {noun}'s feet.";
            return false;
        }
        float tall = row.height;
        // It stands at its highest foot (SitePoint), so the space it needs starts there, whatever was aimed at.
        Vector3 feetAt = new Vector3(spot.point.x, highest, spot.point.z);
        Vector3 centre = feetAt + Vector3.up * (0.1f + tall / 2f);
        var half = new Vector3(hx - 0.02f, (tall - 0.1f) / 2f, hz - 0.02f);
        foreach (Collider c in Physics.OverlapBox(centre, half, turn, ~0, QueryTriggerInteraction.Ignore))
        {
            if (c is TerrainCollider || c is CharacterController || under.Contains(c))
                continue;
            BlueprintPieceView piece = c.GetComponentInParent<BlueprintPieceView>();
            if (piece != null && piece.IsGhost)
                continue;
            reason = $"Something's in the way of the {noun} there.";
            return false;
        }
        reason = "";
        return true;
    }

    // Where a set-up piece aimed at a point stands: at its highest foot, the feet read at its four corners (the point itself if none reach anything).
    static Vector3 SetUpFeetPoint(PileKind kind, Vector3 point, float yaw)
    {
        SetUpRow row = SetUpRules.RowFor(SetUpItemOf(kind));
        Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
        float hx = row.footX / 2f, hz = row.footZ / 2f;
        float highest = float.MinValue;
        foreach (Vector2 c in new[] { new Vector2(-hx, -hz), new Vector2(hx, -hz), new Vector2(hx, hz), new Vector2(-hx, hz) })
            if (SetUpFootHit(point + turn * new Vector3(c.x, 0f, c.y) + Vector3.up, out RaycastHit hit))
                highest = Mathf.Max(highest, hit.point.y);
        return highest > float.MinValue ? new Vector3(point.x, highest, point.z) : point;
    }

    // The Wall Tool Rack (2026-12-23): its back is its +Z. Feelers go straight back from its back edge at three heights; the nearest near-vertical
    // surface within reach (not the terrain, not a ghost piece) pulls it back flat against it (WallRackRules.SnapBack).
    static Vector3 WallRackSnap(Vector3 feet, float yaw)
    {
        Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
        Vector3 back = turn * Vector3.forward;
        float nearest = float.MaxValue;
        foreach (float h in new[] { 0.3f, 1.0f, 1.6f })
        {
            Vector3 from = feet + Vector3.up * h + back * (WallRackRules.FootZ / 2f);
            foreach (RaycastHit hit in Physics.RaycastAll(from, back, WallRackRules.WallSnapMetres + 0.01f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider is TerrainCollider || hit.collider is CharacterController || Mathf.Abs(hit.normal.y) > 0.3f)
                    continue;
                BlueprintPieceView piece = hit.collider.GetComponentInParent<BlueprintPieceView>();
                if (piece != null && piece.IsGhost)
                    continue;
                nearest = Mathf.Min(nearest, hit.distance);
            }
        }
        float slide = nearest < float.MaxValue ? WallRackRules.SnapBack(Mathf.Max(0.001f, nearest - 0.005f)) : 0f;
        return feet + back * slide;
    }

    // The first solid thing straight down from a point (1 m above the aimed spot): not the player, not a trigger.
    static bool SetUpFootHit(Vector3 from, out RaycastHit found)
    {
        found = default;
        float best = float.MaxValue;
        foreach (RaycastHit hit in Physics.RaycastAll(from, Vector3.down, 2.5f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider is CharacterController || hit.distance >= best)
                continue;
            best = hit.distance;
            found = hit;
        }
        return best < float.MaxValue;
    }

    // Picking a set-up piece up (E with the Hammer, LadderView or FurnitureView): it comes back whole, and a table gives back what is on it,
    // into the pack or, with no room, onto the ground beside it.
    public string PickUpSetUp(WoodPileState piece, Transform view)
    {
        if (piece == null || !IsSetUpKind(piece.kind))
            return "Nothing to pick up.";
        var refund = new StructureRefund(piece.position, view);
        refund.Return(SetUpItemOf(piece.kind), 1);
        foreach (WoodStack c in piece.contents)
            refund.Return(c.itemId, c.count);
        RemovePile(piece);
        return refund.Describe(PileName(piece.kind));
    }

    // --- The modular cabin's Wood Stove (docs/superpowers/specs/2026-12-18-wood-stove-design.md) ---

    // The stove spot of a modular cabin, on the ground plane under it (the stove stands on the floor, StoveRules.FloorHeight above).
    public static Vector3 StoveSpotOf(WoodPileState cabin) =>
        cabin.position + Quaternion.Euler(0f, cabin.yaw, 0f) * new Vector3(StoveRules.SpotX, 0f, StoveRules.SpotZ);

    // Where its fire stands: on the cabin's floor at the stove's spot.
    public static Vector3 FireboxOf(WoodPileState stove) => stove.position + Vector3.up * StoveRules.FloorHeight;

    // The stove's fire, found by its spot (the fires and the piles load separately), or null.
    public CampfireState StoveFire(WoodPileState stove)
    {
        return FireManager.Instance != null ? FireManager.Instance.FireNear(FireboxOf(stove), 0.5f) : null;
    }

    // The Wood Stove whose fire this is, or null.
    public WoodPileState StoveOwning(CampfireState fire)
    {
        if (fire == null)
            return null;
        foreach (WoodPileState pile in piles)
            if (pile.kind == PileKind.CabinWoodStove)
                if (StoveFire(pile) == fire)
                    return pile;
        return null;
    }

    // Taking the Wood Stove out (the Hammer and R at its fire, or the cabin dismantled): not while its fire burns. The fire goes with it, and its
    // pieces bring the stove back, with a pot on its top (FireManager.RemoveFire); the unburnt Firewood and the Ash come back here.
    public string TakeOutStove(WoodPileState stove, Transform view)
    {
        if (stove == null || stove.kind != PileKind.CabinWoodStove)
            return "Not a stove.";
        CampfireState fire = StoveFire(stove);
        if (fire != null && fire.lit)
            return StoveRules.StillLit;
        var refund = new StructureRefund(FireboxOf(stove), view);
        FireManager fires = FireManager.Instance;
        if (fire != null && fires != null)
        {
            refund.Return(FireManager.FirewoodId, Mathf.FloorToInt(fire.fuelHours / fires.HoursPerFirewood));
            refund.Return(AshRules.ItemId, FireManager.AshReady(fire));
            fires.RemoveFire(fire);   // gives back the stove and a pot on it
        }
        else
            refund.Return(HearthRules.StoveId, 1);   // its fire was lost: the stove still comes back
        RemovePile(stove);
        return refund.Describe(StoveRules.Name);
    }

    // Taking a modular cabin site down (two presses of E with the Hammer, BlueprintPieceView). What the pack can't carry is left on the ground.
    public string DismantleBlueprintSite(WoodPileState site, Transform view)
    {
        if (site == null || site.kind != PileKind.CabinBlueprintSite)
            return "Not a cabin site.";
        if (!HammerEquipped)
            return "Equip the Hammer to take the site down.";
        var refund = new StructureRefund(site.position, view);
        foreach (BlueprintCost c in DismantleRefund(site))
            refund.Return(c.itemId, c.count);
        RemovePile(site);
        return refund.Describe("Small Cabin site");
    }

    // A built panel or a laid-out site: what other builds keep clear of (a line on the ground either way).
    public static bool IsFenceLike(PileKind kind) => IsFenceKind(kind) || IsFenceSite(kind);

    public static FenceRules.Type SiteTypeOf(WoodPileState site) => (FenceRules.Type)site.fenceSiteType;

    public static FenceRules.Type SiteLineOf(WoodPileState site) => (FenceRules.Type)site.fenceLineType;

    public static PileKind PanelKindFor(FenceRules.Type type) =>
        type == FenceRules.Type.Wattle ? PileKind.WattleFence : type == FenceRules.Type.Deer ? PileKind.DeerFence
        : type == FenceRules.Type.SplitRail ? PileKind.SplitRailFence : PileKind.FenceGate;

    // "Wattle Fence site", "Gate site".
    public static string FenceSiteName(WoodPileState site) => $"{FenceRules.Name(SiteTypeOf(site))} site";

    // A site's line when aimed at: its name and length, and what building it still needs from the pack, a Fence Supply or a Pole Barn near it.
    public string FenceSiteHeader(WoodPileState site)
    {
        string head = $"{FenceSiteName(site)} ({FenceRules.LengthOf(SiteTypeOf(site), site.jobHours):0.0} m)";
        if (site.buildProgress > 0f)
            return head + " - being built; hold click with the Hammer";
        string needs = FenceSiteNeeds(site);
        return needs == null ? head + " - ready: hold click with the Hammer to build it" : head + " - " + FenceNeedText(needs);
    }

    public static string FenceNeedText(string needs) => $"Need {needs} - bring them to a Fence Supply, a Pole Barn or your pack";

    // --- Fence supply (Fence_Layout_and_Supply.md): a site draws from the pack, then Fence Supply piles, then Pole Barns within BarnRules.FeedRadius of it ---

    // The Fence Supply piles that feed a spot, nearest first.
    public List<WoodPileState> SuppliesFeeding(Vector3 at)
    {
        var list = new List<WoodPileState>();
        foreach (WoodPileState pile in piles)
            if (pile.kind == PileKind.FenceSupply && BarnRules.Feeds(pile.position.x - at.x, pile.position.z - at.z))
                list.Add(pile);
        list.Sort((p, q) => (p.position - at).sqrMagnitude.CompareTo((q.position - at).sqrMagnitude));
        return list;
    }

    // What a fence site at a spot can draw of an item: the pack, the supplies and the barns that feed it.
    public int FenceHave(Vector3 at, string itemId)
    {
        int n = InventoryManager.Instance != null ? InventoryManager.Instance.Player.Count(itemId) : 0;
        foreach (WoodPileState supply in SuppliesFeeding(at))
            n += supply.Count(itemId);
        return n + BarnStock(at, itemId);
    }

    // Spends an item for a fence site at a spot, in FenceRules.SupplyTake's order. Returns how many were spent.
    public int SpendForFence(Vector3 at, string itemId, int count)
    {
        if (count <= 0)
            return 0;
        int pack = InventoryManager.Instance != null ? InventoryManager.Instance.Player.Count(itemId) : 0;
        List<WoodPileState> supplies = SuppliesFeeding(at);
        var supplyHave = new List<int>();
        foreach (WoodPileState s in supplies)
            supplyHave.Add(s.Count(itemId));
        List<WoodPileState> barns = BarnsFeeding(at);
        var barnHave = new List<int>();
        foreach (WoodPileState b in barns)
            barnHave.Add(b.Count(itemId));
        int[] take = FenceRules.SupplyTake(count, pack, supplyHave, barnHave);
        int spent = take[0] > 0 && InventoryManager.Instance != null ? InventoryManager.Instance.RemoveFromPlayer(itemId, take[0]) : 0;
        for (int i = 0; i < supplies.Count; i++)
            if (take[1 + i] > 0)
            {
                foreach (WoodStack batch in supplies[i].Take(itemId, take[1 + i]))
                    spent += batch.count;
                NotifyChanged(supplies[i]);
            }
        for (int i = 0; i < barns.Count; i++)
            if (take[1 + supplies.Count + i] > 0)
            {
                foreach (WoodStack batch in barns[i].Take(itemId, take[1 + supplies.Count + i]))
                    spent += batch.count;
                NotifyChanged(barns[i]);
            }
        return spent;
    }

    // What a site still lacks to be built ("2 Logs, 1 Cordage"), or null when the pack, supplies and barns near it have it all.
    public string FenceSiteNeeds(WoodPileState site)
    {
        var missing = new List<string>();
        foreach (WoodStack cost in FenceSiteCost(site))
        {
            int lack = cost.count - FenceHave(site.position, cost.itemId);
            if (lack > 0)
                missing.Add($"{lack} more {ItemDatabase.Get(cost.itemId)?.DisplayName ?? cost.itemId}");
        }
        return missing.Count == 0 ? null : string.Join(", ", missing);
    }

    // Lays out one section or gate of a fence line (Fence_Layout_and_Supply.md): free, no Hammer, the same ground rules as the panel itself. The site
    // remembers what it becomes and the line it is in. Returns null where it can't go (CanPlanFenceAt says why).
    public WoodPileState PlanFenceSite(FenceRules.Type siteType, FenceRules.Type lineType, BuildSpot spot, float yaw, float length)
    {
        if (!CanPlanFenceAt(siteType, spot, yaw, length, out _))
            return null;
        var site = new WoodPileState
        {
            id = nextPileId++,
            kind = PileKind.FenceSite,
            position = spot.point,
            yaw = yaw,
            jobHours = length,
            fenceSiteType = (int)siteType,
            fenceLineType = (int)lineType,
        };
        piles.Add(site);
        SpawnPile(site);
        PileChanged?.Invoke(site);
        return site;
    }

    public bool CanPlanFenceAt(FenceRules.Type siteType, BuildSpot spot, float yaw, float length, out string reason) =>
        CanBuildFenceAt(PanelKindFor(siteType), spot, yaw, length, true, out reason, false);

    // One Hammer blow on a Fence Site. The first takes its whole cost (pack, then supplies, then barns near it) and locks it in; with anything missing
    // it does nothing. Returns true on the blow that finishes it (the caller then completes it).
    public bool FenceBlow(WoodPileState site, float efficiency)
    {
        if (site == null || !IsFenceSite(site.kind))
            return false;
        if (site.buildProgress <= 0f)
        {
            if (FenceSiteNeeds(site) != null)
                return false;
            foreach (WoodStack cost in FenceSiteCost(site))
                SpendForFence(site.position, cost.itemId, cost.count);
        }
        int blows = SiteTypeOf(site) == FenceRules.Type.Gate ? FenceRules.GateBlows : FenceRules.SectionBlows;
        site.buildProgress = WellsAndOuthouses.AdvanceBuild(Mathf.Max(site.buildProgress, 0.0001f), efficiency, blows);
        return site.buildProgress >= 1f;
    }

    // Turns a finished Fence Site into the panel or gate it was laid out as, in place: the same kind, length and saves as a panel built before layouts.
    public bool CompleteFenceSite(WoodPileState site)
    {
        if (site == null || !IsFenceSite(site.kind))
            return false;
        FenceRules.Type type = SiteTypeOf(site);
        site.kind = PanelKindFor(SiteTypeOf(site));
        site.buildProgress = 0f;
        site.fenceSiteType = 0;
        site.fenceLineType = 0;
        if (Mathf.Abs(site.jobHours - FenceRules.FullLength(type)) <= 0.01f)
            site.jobHours = 0f; // a full-length panel saves 0, as BuildPile does
        Respawn(site);
        RefreshGatesBeside(site); // a gate beside the new section takes its height
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.FencePlaced);
        return true;
    }

    // E on a laid-out site that has not been started: a section becomes a gate and a gate a section (of the line it was laid in). Built panels never swap.
    public bool ToggleSiteGate(WoodPileState site)
    {
        if (site == null || !IsFenceSite(site.kind) || site.buildProgress > 0f)
            return false;
        FenceRules.Type now = SiteTypeOf(site);
        site.fenceSiteType = (int)(now == FenceRules.Type.Gate ? SiteLineOf(site) : FenceRules.Type.Gate);
        Respawn(site);
        return true;
    }

    // Clearing a laid-out site: nothing was spent on it, so nothing comes back; a started one gives back what its first blow took.
    public void ClearFenceSite(WoodPileState site)
    {
        if (site == null || !IsFenceSite(site.kind))
            return;
        if (site.buildProgress > 0f && InventoryManager.Instance != null)
            foreach (WoodStack cost in FenceSiteCost(site))
                InventoryManager.Instance.AddToPlayer(cost.itemId, cost.count);
        RemovePile(site);
    }

    // What a site will cost to build: a Gate is made of what its line is.
    public static WoodStack[] FenceSiteCost(WoodPileState site) => Stacks(FenceRules.CostOf(SiteTypeOf(site), SiteLineOf(site)));

    static WoodStack[] Stacks(FenceRules.Cost[] costs)
    {
        var stacks = new WoodStack[costs.Length];
        for (int i = 0; i < costs.Length; i++)
            stacks[i] = new WoodStack { itemId = costs[i].itemId, count = costs[i].count };
        return stacks;
    }

    // The type a fence pile stands for: a panel's own, or what a site will become.
    public static FenceRules.Type LineTypeOf(WoodPileState pile) => IsFenceSite(pile.kind) ? SiteTypeOf(pile) : FenceTypeOf(pile.kind);

    public static FenceRules.Segment FenceSegmentOf(WoodPileState pile)
    {
        FenceRules.Type type = LineTypeOf(pile);
        return FenceRules.SegmentOf(pile.position.x, pile.position.z, pile.yaw, FenceRules.LengthOf(type, pile.jobHours), type);
    }

    // Every fence panel and gate standing, as segments on the ground.
    public List<FenceRules.Segment> FenceSegments() => FenceSegments(false);

    // With includeSites, the laid-out Fence Sites too (what a new line snaps to and must not run over).
    public List<FenceRules.Segment> FenceSegments(bool includeSites)
    {
        var list = new List<FenceRules.Segment>();
        foreach (WoodPileState pile in piles)
            if (IsFenceKind(pile.kind) || (includeSites && IsFenceSite(pile.kind)))
                list.Add(FenceSegmentOf(pile));
        return list;
    }

    // A Gate's height (FenceRules.GateHeight): from the sections joined to its ends.
    public float GateHeightOf(WoodPileState gate)
    {
        FenceRules.Segment g = FenceSegmentOf(gate);
        bool deer = false, wattle = false, split = false;
        foreach (WoodPileState pile in piles)
        {
            if (pile == gate || !IsFenceKind(pile.kind) || pile.kind == PileKind.FenceGate)
                continue;
            FenceRules.Segment s = FenceSegmentOf(pile);
            bool joined = false;
            foreach (FenceRules.Point end in new[] { g.a, g.b })
                if (FenceRules.Point.Distance(end, s.a) <= FenceRules.JoinMetres || FenceRules.Point.Distance(end, s.b) <= FenceRules.JoinMetres)
                    joined = true;
            if (!joined)
                continue;
            if (pile.kind == PileKind.DeerFence) deer = true;
            else if (pile.kind == PileKind.SplitRailFence) split = true;
            else wattle = true;
        }
        return FenceRules.GateHeight(deer, wattle, split);
    }

    // Redraws the Gates joined to this section, so their height follows it (a section built or taken down beside a gate).
    public void RefreshGatesBeside(WoodPileState section)
    {
        if (!IsFenceKind(section.kind) || section.kind == PileKind.FenceGate)
            return;
        FenceRules.Segment s = FenceSegmentOf(section);
        foreach (WoodPileState pile in piles)
        {
            if (pile.kind != PileKind.FenceGate)
                continue;
            FenceRules.Segment g = FenceSegmentOf(pile);
            foreach (FenceRules.Point end in new[] { g.a, g.b })
            {
                if (FenceRules.Point.Distance(end, s.a) <= FenceRules.JoinMetres || FenceRules.Point.Distance(end, s.b) <= FenceRules.JoinMetres)
                {
                    NotifyChanged(pile);
                    break;
                }
            }
        }
    }

    // What the fences keep out at a point (a bed's centre), structure walls closing rings with them.
    public FenceRules.Protection FenceProtectionAt(Vector3 point) =>
        FenceRules.ProtectionAt(FenceSegments(), new FenceRules.Point(point.x, point.z), StructureWalls());

    // Whether a structure is one a fence can butt up to and close a ring on (Mike, 2026-12-23): not fences, fence sites, garden beds or the cart.
    public static bool CountsAsWall(WoodPileState state) =>
        state != null && !IsFenceLike(state.kind) && !IsBedKind(state.kind) && state.kind != PileKind.HandCart;

    List<FenceRules.Wall> wallsCache;
    int wallsFrame = -1;

    // The footprint of every structure standing that counts as a wall: the box round its solid colliders, turned with it. Worked out once a frame.
    public List<FenceRules.Wall> StructureWalls()
    {
        if (wallsCache != null && wallsFrame == Time.frameCount)
            return wallsCache;
        wallsFrame = Time.frameCount;
        wallsCache = new List<FenceRules.Wall>();
        foreach (PlacedStructure s in FindObjectsByType<PlacedStructure>(FindObjectsSortMode.None))
            AddWall(s.transform, s.State);
        foreach (WoodPile p in FindObjectsByType<WoodPile>(FindObjectsSortMode.None))
            AddWall(p.transform, p.State);
        foreach (Shelter s in FindObjectsByType<Shelter>(FindObjectsSortMode.None))
            AddWall(s.transform, s.State);
        return wallsCache;
    }

    void AddWall(Transform root, WoodPileState state)
    {
        if (!CountsAsWall(state))
            return;
        bool any = false;
        float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
        foreach (Collider c in root.GetComponentsInChildren<Collider>())
        {
            if (!c.enabled || c.isTrigger)
                continue;
            Bounds b = c.bounds;
            for (int i = 0; i < 4; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, b.center.y, (i & 2) == 0 ? b.min.z : b.max.z);
                if (c is BoxCollider box)
                {
                    Vector3 h = box.size * 0.5f;
                    corner = box.transform.TransformPoint(box.center + new Vector3((i & 1) == 0 ? -h.x : h.x, 0f, (i & 2) == 0 ? -h.z : h.z));
                }
                Vector3 local = root.InverseTransformPoint(corner);
                minX = Mathf.Min(minX, local.x);
                maxX = Mathf.Max(maxX, local.x);
                minZ = Mathf.Min(minZ, local.z);
                maxZ = Mathf.Max(maxZ, local.z);
                any = true;
            }
        }
        if (!any)
            return;
        FenceRules.Point W(float x, float z)
        {
            Vector3 w = root.TransformPoint(new Vector3(x, 0f, z));
            return new FenceRules.Point(w.x, w.z);
        }
        wallsCache.Add(new FenceRules.Wall { a = W(minX, minZ), b = W(maxX, minZ), c = W(maxX, maxZ), d = W(minX, maxZ) });
    }

    public static readonly PileKind[] Buildable =
        { PileKind.WoodStorage, PileKind.RockStorage, PileKind.WaterBarrelSite, PileKind.RainBarrelSite, PileKind.FoodCacheSite, PileKind.WoodShedSite, PileKind.StorageBin, PileKind.SaltBarrel, PileKind.CompostBin, PileKind.DryingRack, PileKind.HideFrame, PileKind.ToolRack, PileKind.TarpShelter, PileKind.Tent, PileKind.LeanTo, PileKind.CabinBlueprintSite, PileKind.StepLadder6, PileKind.StepLadder8, PileKind.StepLadder10,
          PileKind.BedRough, PileKind.BedMattress, PileKind.BedStore, PileKind.RoughStool, PileKind.Chair, PileKind.Table, PileKind.EndTable, PileKind.WallToolRack, PileKind.CabinWoodStove, PileKind.CabinFireplace,
        PileKind.CabinShutters, PileKind.CabinFlowerBoxes, PileKind.CabinPorch,   // the cabin add-ons (2026-12-26)
          PileKind.WellSite, PileKind.OuthouseSite, PileKind.KitchenSite, PileKind.LeachHopperSite, PileKind.HandCartSite, PileKind.WorkshopSite, PileKind.PotterSite, PileKind.KilnSite, PileKind.CharcoalPitSite, PileKind.BloomerySite, PileKind.SmithySite, PileKind.SmokehouseSite, PileKind.RootCellarSite, PileKind.SawPitSite, PileKind.SawmillSite, PileKind.GardenBed, PileKind.RaisedBedSite, PileKind.WattleFence, PileKind.DeerFence, PileKind.SplitRailFence, PileKind.FenceGate, PileKind.FenceSupply, PileKind.ColdFrameSmall, PileKind.ColdFrameMedium, PileKind.ColdFrameLarge, PileKind.HoopHouseSiteSmall, PileKind.HoopHouseSiteMedium, PileKind.HoopHouseSiteLarge, PileKind.GlassHouseSiteSmall, PileKind.GlassHouseSiteMedium, PileKind.GlassHouseSiteLarge, PileKind.GreenhouseStove, PileKind.PropaneHeater, PileKind.WaterBarrels, PileKind.HoseBib, PileKind.HoseReel, PileKind.HandPump, PileKind.FuelPump, PileKind.VentOpener, PileKind.DeliveryPad, PileKind.PoleBarnSiteSmall, PileKind.PoleBarnSiteMedium, PileKind.PoleBarnSiteLarge, PileKind.DrilledWellSite, PileKind.PowerShed, PileKind.SolarRack, PileKind.Generator, PileKind.ThermostatController, PileKind.ElectricHeater, PileKind.SinkFaucet, PileKind.BatteryCharger, PileKind.PowerShedSite, PileKind.CabinPropaneHeater, PileKind.CabinElectricHeater, PileKind.TanningVatSite, PileKind.ChickenCoopSite, PileKind.ChickenCoopKitSite, PileKind.ProcessingStation, PileKind.GoatShedSite, PileKind.MilkStand, PileKind.RabbitrySite,
          PileKind.Countertop, PileKind.Shelving, PileKind.Grill, PileKind.SlopSink };

    public const string TentId = "tent";
    // The Tarp Shelter's stakes and ridgeline: 2 Sticks and 1 Cordage, plus the Tarp itself. Taking it down returns the
    // Tarp and half the Sticks (rounded down) — the Tarp is placed, not used up.
    public const int TarpShelterSticks = 2;

    // Add-on naming convention: <Building>-<Item>, each part capitalised (Kitchen-Countertop). A future Cabin-... or Shed-... add-on
    // gets its own prefix constant and goes through AddonName. Names are derived from the kind here, never saved.
    public const string KitchenAddonPrefix = "Kitchen";
    public static string AddonName(string building, string item) => building + "-" + item;

    public static string PileName(PileKind kind)
    {
        switch (kind)
        {
            case PileKind.StepLadder6:
            case PileKind.StepLadder8:
            case PileKind.StepLadder10: return LadderRules.NameFor(LadderFeet(kind));
            case PileKind.RoughStool: return "Rough Stool";
            case PileKind.Chair: return "Chair";
            case PileKind.Table: return "Table";
            case PileKind.WallToolRack: return WallRackRules.Name;
            case PileKind.EndTable: return "End Table";
            case PileKind.BedRough:
            case PileKind.BedMattress:
            case PileKind.BedStore: return FurnitureRules.NameOf(SetUpItemOf(kind));
            case PileKind.RockStorage: return "Rock Pile";
            case PileKind.DirtHeap: return "Dirt Heap";
            case PileKind.TrenchSpoil: return "Spoil Bank";
            case PileKind.WaterBarrel: return "Water Barrel";
            case PileKind.RainBarrel: return "Rain Barrel";
            case PileKind.FoodCache: return "Food Cache";
            case PileKind.StorageBin: return "Storage Bin";
            case PileKind.SaltBarrel: return "Salt Barrel";
            case PileKind.CompostBin: return "Compost Bin";
            case PileKind.DryingRack: return "Drying Rack";
            case PileKind.HideFrame: return "Hide Frame";
            case PileKind.TanningVat: return "Tanning Vat";
            case PileKind.TanningVatSite: return "Tanning Vat Site";
            case PileKind.RaisedBedSite: return "Raised Bed Site";
            case PileKind.SawmillSite: return "Sawmill Site";
            case PileKind.Sawmill: return "Sawmill";
            case PileKind.GardenBed: return "Garden Bed";
            case PileKind.WattleFence: return "Wattle Fence";
            case PileKind.DeerFence: return "Deer Fence";
            case PileKind.FenceGate: return "Gate";
            case PileKind.SplitRailFence: return "Split Rail Fence";
            case PileKind.FenceSite: return "Fence Site";   // FenceSiteName says which
            case PileKind.FenceSupply: return "Fence Supply";
            case PileKind.ColdFrameSmall: return "Small Cold Frame";
            case PileKind.ColdFrameMedium: return "Medium Cold Frame";
            case PileKind.ColdFrameLarge: return "Large Cold Frame";
            case PileKind.HoopHouseSiteSmall: return HoopHouseRules.SiteName(HoopHouseRules.Size.Small);
            case PileKind.HoopHouseSiteMedium: return HoopHouseRules.SiteName(HoopHouseRules.Size.Medium);
            case PileKind.HoopHouseSiteLarge: return HoopHouseRules.SiteName(HoopHouseRules.Size.Large);
            case PileKind.HoopHouseSmall: return HoopHouseRules.Name(HoopHouseRules.Size.Small);
            case PileKind.HoopHouseMedium: return HoopHouseRules.Name(HoopHouseRules.Size.Medium);
            case PileKind.HoopHouseLarge: return HoopHouseRules.Name(HoopHouseRules.Size.Large);
            case PileKind.GlassHouseSiteSmall: return GlassHouseRules.SiteName(GlassHouseRules.Size.Small);
            case PileKind.GlassHouseSiteMedium: return GlassHouseRules.SiteName(GlassHouseRules.Size.Medium);
            case PileKind.GlassHouseSiteLarge: return GlassHouseRules.SiteName(GlassHouseRules.Size.Large);
            case PileKind.GlassHouseSmall: return GlassHouseRules.Name(GlassHouseRules.Size.Small);
            case PileKind.GlassHouseMedium: return GlassHouseRules.Name(GlassHouseRules.Size.Medium);
            case PileKind.GlassHouseLarge: return GlassHouseRules.Name(GlassHouseRules.Size.Large);
            case PileKind.SeedlingBench: return "Seedling Bench";
            case PileKind.GreenhouseStove: return "Wood Stove";
            case PileKind.PropaneHeater: return "Propane Heater";
            case PileKind.WaterBarrels: return "Water Barrels";
            case PileKind.HoseBib: return "Hose Bib";
            case PileKind.HoseReel: return "Hose Reel";
            case PileKind.HandPump: return "Hand Pump";
            case PileKind.FuelPump: return "Fuel Pump";
            case PileKind.VentOpener: return VentRules.Name;
            case PileKind.DeliveryPad: return DeliveryRules.PadName;
            case PileKind.PoleBarnSiteSmall:
            case PileKind.PoleBarnSiteMedium:
            case PileKind.PoleBarnSiteLarge: return BarnRules.SiteName(BarnSizeOf(kind));
            case PileKind.PoleBarnSmall:
            case PileKind.PoleBarnMedium:
            case PileKind.PoleBarnLarge: return BarnRules.Name(BarnSizeOf(kind));
            case PileKind.ToolRack: return "Tool Rack";
            case PileKind.Tent: return "Tent";
            case PileKind.TarpShelter: return "Tarp Shelter";
            case PileKind.LeanTo: return "Lean-To";
            case PileKind.Cabin: return "Small Cabin";
            case PileKind.ModularCabin: return "Small Cabin";
            case PileKind.CabinBlueprintSite: return "Small Cabin (being built)";
            case PileKind.CabinSite: return "Small Cabin Site";
            case PileKind.WellSite: return "Well Site";
            case PileKind.Well: return "Well";
            case PileKind.DrilledWellSite: return DrillRules.SiteName;
            case PileKind.DrilledWell: return DrillRules.Name;
            case PileKind.PowerShed: return "Power Shed";
            case PileKind.SolarRack: return "Solar Panel Rack";
            case PileKind.Generator: return "Generator";
            case PileKind.ThermostatController: return PoweredRules.ControllerName;
            case PileKind.ElectricHeater: return PoweredRules.HeaterName;
            case PileKind.SinkFaucet: return PoweredRules.SinkName;
            case PileKind.BatteryCharger: return CordlessRules.ChargerName;
            case PileKind.CabinPropaneHeater: return HearthRules.HeaterName(true);
            case PileKind.CabinWoodStove: return StoveRules.Name;
            case PileKind.CabinFireplace: return FireplaceRules.Name;
            case PileKind.CabinShutters: return ShutterRules.Name;
            case PileKind.CabinFlowerBoxes: return FlowerBoxRules.Name;
            case PileKind.CabinPorch: return PorchRules.Name;
            case PileKind.CabinElectricHeater: return HearthRules.HeaterName(false);
            case PileKind.PowerShedSite: return ElectricRules.SiteName;
            case PileKind.Outhouse: return "Outhouse";
            case PileKind.OuthouseSite: return "Outhouse Site";
            case PileKind.WaterBarrelSite: return "Water Barrel Site";
            case PileKind.RainBarrelSite: return "Rain Barrel Site";
            case PileKind.FoodCacheSite: return "Food Cache Site";
            case PileKind.WoodShedSite: return "Wood Shed Site";
            case PileKind.WoodShed: return "Wood Shed";
            case PileKind.KitchenSite: return "Covered Kitchen Site";
            case PileKind.KitchenRoofSite: return "Covered Kitchen Site (roof)";
            case PileKind.Kitchen: return "Covered Outdoor Kitchen";
            case PileKind.Countertop: return AddonName(KitchenAddonPrefix, "Countertop");
            case PileKind.Shelving: return AddonName(KitchenAddonPrefix, "Shelves");
            case PileKind.Grill: return AddonName(KitchenAddonPrefix, "Grill");
            case PileKind.SlopSink: return AddonName(KitchenAddonPrefix, "Sink");
            case PileKind.LeachHopperSite: return "Leach Hopper Site";
            case PileKind.LeachHopper: return "Leach Hopper";
            case PileKind.HandCartSite: return "Hand Cart Site";
            case PileKind.HandCart: return "Hand Cart";
            case PileKind.WorkshopSite: return "Workshop Site";
            case PileKind.Workshop: return "Workshop";
            case PileKind.PotterSite: return "Potter's Shed Site";
            case PileKind.PotterShed: return "Potter's Shed";
            case PileKind.KilnSite: return "Kiln Site";
            case PileKind.Kiln: return "Kiln";
            case PileKind.CharcoalPitSite: return "Charcoal Pit Site";
            case PileKind.CharcoalPit: return "Charcoal Pit";
            case PileKind.BloomerySite: return "Bloomery Site";
            case PileKind.Bloomery: return "Bloomery";
            case PileKind.SmithySite: return "Smithy Site";
            case PileKind.Smithy: return "Smithy";
            case PileKind.SmokehouseSite: return "Smokehouse Site";
            case PileKind.Smokehouse: return "Smokehouse";
            case PileKind.ChickenCoopSite: return ChickenRules.SiteName;     // slice L1a
            case PileKind.ChickenCoopKitSite: return ChickenRules.KitSiteName;
            case PileKind.ChickenCoop: return ChickenRules.CoopName;
            case PileKind.ProcessingStation: return ProcessingRules.StationName; // slice L1d
            case PileKind.GoatShedSite: return GoatRules.SiteName;     // slice L2a
            case PileKind.GoatShed: return GoatRules.ShedName;
            case PileKind.MilkStand: return GoatRules.StandName;      // slice L2b
            case PileKind.RabbitrySite: return RabbitRules.SiteName;  // slice L3
            case PileKind.Rabbitry: return RabbitRules.ShedName;
            case PileKind.RootCellarSite: return "Root Cellar Site";
            case PileKind.RootCellar: return "Root Cellar";
            case PileKind.SawPitSite: return "Saw Pit Site";
            case PileKind.SawPit: return "Saw Pit";
            default: return "Wood Pile";
        }
    }

    // What building one takes. A CabinSite is free to place — what Small Cabin needs is deposited into it afterwards,
    // over as many trips as it takes (WoodPileState.Accepts caps each material at CabinRequired).
    // What this one standing structure took: the same as its kind's, except a Well, whose Stone lining is its own depth's (what Dismantle halves).
    // A Gate in a split rail line was made of Logs (Fence_Layout_and_Supply.md), so that is what taking it down gives back.
    public WoodStack[] CostOf(WoodPileState pile) =>
        pile.kind == PileKind.Well ? WellsAndOuthouses.WellCostFor(pile)
        : pile.kind == PileKind.FenceGate && Mathf.Approximately(GateHeightOf(pile), FenceRules.SplitRailHeight) ? Stacks(FenceRules.CostOf(FenceRules.Type.Gate, FenceRules.Type.SplitRail))
        : CostOf(pile.kind);

    public WoodStack[] CostOf(PileKind kind)
    {
        switch (kind)
        {
            // A Step Ladder (2026-12-12), bed, seat or table (2026-12-18) is made elsewhere and set up as it is: setting it up takes the piece itself.
            case PileKind.StepLadder6:
            case PileKind.StepLadder8:
            case PileKind.StepLadder10:
            case PileKind.RoughStool:
            case PileKind.Chair:
            case PileKind.Table:
            case PileKind.EndTable:
            case PileKind.BedRough:
            case PileKind.BedMattress:
            case PileKind.BedStore:
            case PileKind.WallToolRack:
                return new[] { new WoodStack { itemId = SetUpItemOf(kind), count = 1 } };
            case PileKind.WoodStorage: return new[] { new WoodStack { itemId = SticksId, count = woodPileSticks } };
            case PileKind.WaterBarrel: return new[] { new WoodStack { itemId = LogsId, count = 3 } };
            case PileKind.RainBarrel: return new[] { new WoodStack { itemId = LogsId, count = rainBarrelLogCount }, new WoodStack { itemId = BranchesId, count = rainBarrelBranches } };
            case PileKind.FoodCache: return new[] { new WoodStack { itemId = LogsId, count = 2 }, new WoodStack { itemId = BranchesId, count = 4 } };
            case PileKind.StorageBin: return new[] { new WoodStack { itemId = BranchesId, count = 6 }, new WoodStack { itemId = SticksId, count = 6 } };
            case PileKind.SaltBarrel: return new[] { new WoodStack { itemId = LogsId, count = SaltBarrelRules.Logs }, new WoodStack { itemId = SaltBarrelRules.CordageId, count = SaltBarrelRules.Cordage } };
            case PileKind.CompostBin: return new[] { new WoodStack { itemId = SticksId, count = 6 }, new WoodStack { itemId = "cordage", count = 2 } };
            case PileKind.DryingRack: return new[] { new WoodStack { itemId = SticksId, count = 4 }, new WoodStack { itemId = BranchesId, count = 2 }, new WoodStack { itemId = "cordage", count = 2 } };
            case PileKind.TanningVat: return new[] { new WoodStack { itemId = LogsId, count = TanningVatRules.Logs }, new WoodStack { itemId = TanningVatRules.ClayId, count = TanningVatRules.Clay } };
            case PileKind.HideFrame: return new[] { new WoodStack { itemId = SticksId, count = HideFrameRules.Sticks }, new WoodStack { itemId = BranchesId, count = HideFrameRules.Branches }, new WoodStack { itemId = "cordage", count = HideFrameRules.Cordage } };
            case PileKind.ToolRack: return new[] { new WoodStack { itemId = BranchesId, count = 4 }, new WoodStack { itemId = SticksId, count = 4 } };
            // Garden fences (GB4a): one panel or gate each.
            case PileKind.WattleFence: return new[] { new WoodStack { itemId = FenceRules.SticksId, count = FenceRules.WattleSticks }, new WoodStack { itemId = FenceRules.BranchesId, count = FenceRules.WattleBranches } };
            case PileKind.DeerFence: return new[] { new WoodStack { itemId = FenceRules.LogsId, count = FenceRules.DeerLogs }, new WoodStack { itemId = FenceRules.WireMeshId, count = FenceRules.DeerWire } };
            case PileKind.FenceGate: return new[] { new WoodStack { itemId = FenceRules.LumberId, count = FenceRules.GateLumber }, new WoodStack { itemId = FenceRules.CordageId, count = FenceRules.GateCordage } };
            case PileKind.SplitRailFence: return Stacks(FenceRules.CostOf(FenceRules.Type.SplitRail, FenceRules.Type.SplitRail));
            // Laying out a fence and marking a Fence Supply cost nothing (Fence_Layout_and_Supply.md); a site's own cost is FenceSiteCost.
            case PileKind.FenceSite:
            case PileKind.FenceSupply: return new WoodStack[0];
            // Cold Frames (G1): old Window Sashes (Trading Post) and Lumber, by the bed squares.
            case PileKind.ColdFrameSmall:
            case PileKind.ColdFrameMedium:
            case PileKind.ColdFrameLarge:
                return new[] { new WoodStack { itemId = ColdFrameRules.SashId, count = ColdFrameRules.Sashes(ColdFrameSizeOf(kind)) },
                               new WoodStack { itemId = ColdFrameRules.LumberId, count = ColdFrameRules.Lumber(ColdFrameSizeOf(kind)) } };
            // Hoop Houses (G2): a Hoop House Site is free to mark out; the finished house holds its total and what Dismantle halves.
            case PileKind.HoopHouseSmall:
            case PileKind.HoopHouseMedium:
            case PileKind.HoopHouseLarge:
                return HoopHouseCost(HoopSizeOf(kind));
            // Glass Greenhouses (G3): likewise; their benches come with them and cost nothing of their own.
            case PileKind.GlassHouseSmall:
            case PileKind.GlassHouseMedium:
            case PileKind.GlassHouseLarge:
                return GlassHouseCost(GlassSizeOf(kind));
            // Greenhouse heat (G4).
            case PileKind.GreenhouseStove: return new[] { new WoodStack { itemId = GreenhouseHeatRules.StoveItemId, count = 1 }, new WoodStack { itemId = GreenhouseHeatRules.StoneId, count = GreenhouseHeatRules.StoveStone } };
            case PileKind.PropaneHeater: return new[] { new WoodStack { itemId = GreenhouseHeatRules.HeaterItemId, count = 1 } };
            case PileKind.WaterBarrels: return new[] { new WoodStack { itemId = GreenhouseHeatRules.LogsId, count = GreenhouseHeatRules.BarrelLogs } };
            // Watering (G5).
            case PileKind.HoseBib: return new[] { new WoodStack { itemId = WateringRules.HoseId, count = 1 } };
            case PileKind.HoseReel: return new[] { new WoodStack { itemId = WateringRules.HoseId, count = 1 }, new WoodStack { itemId = WateringRules.LumberId, count = WateringRules.ReelLumber } };
            case PileKind.HandPump: return new[] { new WoodStack { itemId = WateringRules.HandPumpId, count = 1 }, new WoodStack { itemId = WateringRules.LumberId, count = WateringRules.PumpLumber } };
            // The power system (slice E1): the shed is built round its inverter; the rack is a lumber frame; the generator is set down as it is.
            case PileKind.PowerShed: return new[] { new WoodStack { itemId = PowerRules.InverterId, count = 1 }, new WoodStack { itemId = WateringRules.LumberId, count = 12 } };
            case PileKind.SolarRack: return new[] { new WoodStack { itemId = WateringRules.LumberId, count = 6 } };
            case PileKind.Generator: return new[] { new WoodStack { itemId = PowerRules.GeneratorId, count = 1 } };
            // Slice E2: each is fitted as it comes.
            case PileKind.ThermostatController: return new[] { new WoodStack { itemId = PoweredRules.ControllerId, count = 1 } };
            case PileKind.ElectricHeater: return new[] { new WoodStack { itemId = PoweredRules.HeaterId, count = 1 } };
            case PileKind.SinkFaucet: return new[] { new WoodStack { itemId = PoweredRules.SinkId, count = 1 } };
            case PileKind.BatteryCharger: return new[] { new WoodStack { itemId = CordlessRules.ChargerId, count = 1 } };   // slice E3
            case PileKind.CabinPropaneHeater: return new[] { new WoodStack { itemId = HearthRules.PropaneHeaterId, count = 1 } };   // slice H1
            case PileKind.CabinWoodStove: return new[] { new WoodStack { itemId = HearthRules.StoveId, count = 1 } };   // the store-bought stove (2026-12-18)
            case PileKind.CabinElectricHeater: return new[] { new WoodStack { itemId = HearthRules.ElectricHeaterId, count = 1 } };
            case PileKind.FuelPump: return new[] { new WoodStack { itemId = WateringRules.FuelPumpId, count = 1 }, new WoodStack { itemId = WateringRules.LumberId, count = WateringRules.PumpLumber } };
            // Automatic venting (G6).
            case PileKind.VentOpener: return new[] { new WoodStack { itemId = VentRules.ItemId, count = 1 } };
            // A Pole Barn (B1a): its kit, which Dismantle halves (the site itself is free to mark out).
            case PileKind.PoleBarnSmall:
            case PileKind.PoleBarnMedium:
            case PileKind.PoleBarnLarge: return BarnKit(BarnSizeOf(kind));
            case PileKind.Tent: return new[] { new WoodStack { itemId = TentId, count = 1 } };
            case PileKind.TarpShelter: return new[] { new WoodStack { itemId = SleepManager.TarpId, count = 1 }, new WoodStack { itemId = SticksId, count = TarpShelterSticks },
                                                      new WoodStack { itemId = "cordage", count = 1 } };
            case PileKind.LeanTo: return new[] { new WoodStack { itemId = BranchesId, count = 8 }, new WoodStack { itemId = SticksId, count = 4 },
                                                 new WoodStack { itemId = "cordage", count = 1 } };
            // Not what a CabinSite costs to place (free) — what Small Cabin needs deposited into one before it can be
            // completed. Kept under PileKind.Cabin as the single source of truth CabinRequired reads from.
            case PileKind.Cabin: return new[] { new WoodStack { itemId = LogsId, count = cabinLogs }, new WoodStack { itemId = BranchesId, count = cabinBranches },
                                                new WoodStack { itemId = TallGrassId, count = cabinTallGrass }, new WoodStack { itemId = StoneId, count = cabinStone },
                                                new WoodStack { itemId = ClayId, count = cabinClay } };
            // A Well Site is free to mark out (like a Cabin Site); PileKind.Well holds what the finished Well takes in total, delivered
            // to the site over several trips (WellsAndOuthouses.WellSiteAccepts) and halved by Dismantle.
            // (an Outhouse Site is free to mark out the same way; PileKind.Outhouse holds its total.)
            case PileKind.Well: return WellsAndOuthouses.WellCost();
            case PileKind.Outhouse: return WellsAndOuthouses.OuthouseCost();
            // A Wood Shed Site is free to mark out the same way; PileKind.WoodShed holds its total and what Dismantle halves.
            case PileKind.WoodShed: return WellsAndOuthouses.WoodShedCost();
            // A Leach Hopper Site is free to mark out the same way; PileKind.LeachHopper holds its total and what Dismantle halves.
            case PileKind.LeachHopper: return WellsAndOuthouses.LeachHopperCost();
            // A Hand Cart Site is free to mark out the same way; PileKind.HandCart holds its total and what Dismantle halves.
            case PileKind.HandCart: return WellsAndOuthouses.HandCartCost();
            // A Workshop Site is free to mark out the same way; PileKind.Workshop holds its total and what Dismantle halves.
            case PileKind.Workshop: return WellsAndOuthouses.WorkshopCost();
            // A Potter's Shed Site is free to mark out the same way; PileKind.PotterShed holds its total and what Dismantle halves.
            case PileKind.PotterShed: return WellsAndOuthouses.PotterCost();
            // A Kiln Site is free to mark out; PileKind.Kiln holds its total and what Dismantle halves.
            case PileKind.Kiln: return WellsAndOuthouses.KilnCost();
            // A Charcoal Pit Site is free to mark out; PileKind.CharcoalPit holds its total and what Dismantle halves.
            case PileKind.CharcoalPit: return WellsAndOuthouses.CharcoalPitCost();
            // A Bloomery Site is free to mark out; PileKind.Bloomery holds its total and what Dismantle halves.
            case PileKind.Bloomery: return WellsAndOuthouses.BloomeryCost();
            // A Smithy Site is free to mark out; PileKind.Smithy holds its total and what Dismantle halves.
            case PileKind.Smithy: return WellsAndOuthouses.SmithyCost();
            // A Smokehouse Site is free to mark out; PileKind.Smokehouse holds its total and what Dismantle halves.
            case PileKind.Smokehouse: return WellsAndOuthouses.SmokehouseCost();
            // A Chicken Coop Site is free to mark out; PileKind.ChickenCoop holds its materials and what Dismantle halves (L1a).
            case PileKind.ChickenCoop: return WellsAndOuthouses.ChickenCoopCost();
            case PileKind.ProcessingStation: return new[] { new WoodStack { itemId = ChickenRules.LumberId, count = ProcessingRules.StationLumber }, new WoodStack { itemId = ChickenRules.NailsId, count = ProcessingRules.StationNails } }; // L1d
            // A Goat Shed Site is free to mark out; PileKind.GoatShed holds its materials and what Dismantle halves (L2a).
            case PileKind.GoatShed: return WellsAndOuthouses.GoatShedCost();
            case PileKind.MilkStand: return new[] { new WoodStack { itemId = GoatRules.LumberId, count = GoatRules.StandLumber }, new WoodStack { itemId = GoatRules.NailsId, count = GoatRules.StandNails } }; // L2b
            case PileKind.Rabbitry: return WellsAndOuthouses.RabbitryCost(); // L3
            // A Root Cellar Site is free to mark out (the digging is the work); PileKind.RootCellar holds its total and what Dismantle halves.
            case PileKind.RootCellar: return WellsAndOuthouses.RootCellarCost();
            case PileKind.SawPit: return WellsAndOuthouses.SawPitCost();
            // A Sawmill Site is free to mark out on the creek bank; PileKind.Sawmill holds its total and what Dismantle halves.
            case PileKind.Sawmill: return WellsAndOuthouses.SawmillCost();
            // A Kitchen Site is free to mark out too; PileKind.Kitchen holds both stages' materials in total, what Dismantle halves line by line.
            case PileKind.Kitchen: return WellsAndOuthouses.KitchenCost();
            // The Kitchen add-ons are single-step builds (each under the 15 kg staged line); WellsAndOuthouses holds the numbers.
            case PileKind.Countertop: return WellsAndOuthouses.CountertopCost();
            case PileKind.Shelving: return WellsAndOuthouses.ShelvingCost();
            case PileKind.Grill: return WellsAndOuthouses.GrillCost();
            case PileKind.SlopSink: return WellsAndOuthouses.SlopSinkCost();
            default: return new WoodStack[0];
        }
    }

    // How much of a material a Small Cabin needs in total, for CabinSite's per-material cap and CompleteCabin.
    public int CabinRequired(string itemId)
    {
        foreach (WoodStack c in CostOf(PileKind.Cabin))
            if (c.itemId == itemId)
                return c.count;
        return 0;
    }

    // e.g. "3 Logs" or "free".
    public string CostText(PileKind kind)
    {
        if (kind == PileKind.ChickenCoopKitSite)
            return $"free to mark out; the {ChickenRules.CoopName} then takes {ChickenRules.KitBoxes} {ItemDatabase.Get(ChickenRules.KitId)?.DisplayName ?? ChickenRules.KitId} (Trading Post)"; // slice L1a
        if (WellsAndOuthouses.IsStagedSite(kind))
        {
            PileKind finished = WellsAndOuthouses.FinalKind(kind);
            return $"free to mark out; the {PileName(finished)} then takes " + CostText(finished) + " over several trips";
        }
        WoodStack[] cost = CostOf(kind);
        // A fence is laid out free; each section is built from the pack, a Fence Supply or a Pole Barn within 50 m (Fence_Layout_and_Supply.md).
        if (IsFenceKind(kind))
        {
            var each = new List<string>();
            foreach (WoodStack c in cost)
                each.Add($"{c.count} {ItemDatabase.Get(c.itemId)?.DisplayName ?? c.itemId}");
            return $"free to lay out; each {(kind == PileKind.FenceGate ? "gate" : "section")} then takes {string.Join(", ", each)}";
        }
        if (cost.Length == 0)
            return "free";
        var parts = new List<string>();
        foreach (WoodStack c in cost)
            parts.Add($"{c.count} {ItemDatabase.Get(c.itemId)?.DisplayName ?? c.itemId}");
        return string.Join(", ", parts);
    }

    // Whether building this can start at all — the player is in the World, the materials are in the pack, and for a Cabin Site
    // no other site is waiting — before any spot is looked at. The Craft and Build screen asks this to start Placement Mode.
    public bool CanStartBuild(PileKind kind, PlayerController player, out string reason)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (player == null || inventory == null || !WorldLoaded)
        {
            reason = "Not available here.";
            return false;
        }

        // Placing a CabinSite is free and needs no tool — the Hammer only gates CompleteCabin, once it's fully stocked.
        bool cabin = kind == PileKind.CabinSite || kind == PileKind.CabinBlueprintSite;


        // One site in progress at a time (Mike placed two by accident, 2026-10-04). A finished cabin isn't a site, so
        // another can be started once the first is built — only an unfinished one blocks it.
        if (cabin)
        {
            foreach (WoodPileState other in piles)
            {
                if (other.kind == PileKind.CabinSite || other.kind == PileKind.CabinBlueprintSite)
                {
                    float away = Vector3.Distance(other.position, player.transform.position);
                    reason = $"You already have a Small Cabin site, {away:0} m away — finish it (stock it and pound it with the Hammer), or take it down first.";
                    return false;
                }
            }
        }

        // A Kitchen add-on needs a finished Covered Outdoor Kitchen to stand in (its slots), before any materials are asked for.
        if (IsKitchenAddon(kind) && !AnyFinishedKitchen)
        {
            reason = NeedsKitchenReason;
            return false;
        }

        var shortfalls = new List<(string, int)>();
        // Laying out a fence is free (Fence_Layout_and_Supply.md): each section's materials are asked for when the Hammer builds it.
        foreach (WoodStack c in IsFenceKind(kind) ? new WoodStack[0] : CostOf(kind))
            shortfalls.Add((c.itemId, c.count - Have(c.itemId))); // the pack and the barns near the player (B1b)
        string needs = Crafting.NeedsText(shortfalls);
        if (needs != null)
        {
            reason = needs;
            return false;
        }

        reason = "";
        return true;
    }

    // The old fixed spot: a probe the build distance ahead of the player (further for a Cabin Site) and the ground under it.
    // Placement Mode aims instead; this stays for anything that still builds "just in front of you".
    BuildSpot ProbeAhead(PileKind kind, PlayerController player)
    {
        float distance = kind == PileKind.CabinSite || kind == PileKind.CabinBlueprintSite ? cabinBuildDistance : buildDistance;
        Vector3 forward = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized;
        Vector3 probe = player.transform.position + forward * distance + Vector3.up * 3f;
        if (!Physics.Raycast(probe, Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore))
            return new BuildSpot { point = probe, normal = Vector3.up, onTerrain = false };
        return new BuildSpot
        {
            point = hit.point,
            normal = hit.normal,
            onTerrain = !hit.collider.transform.IsChildOf(player.transform) && hit.collider is TerrainCollider,
        };
    }

    // Where a storage pile would go if built now in front of the player, or why it can't be built there.
    public bool CanBuildPile(PileKind kind, PlayerController player, out Vector3 position, out string reason)
    {
        position = Vector3.zero;
        if (player == null)
        {
            reason = "Not available here.";
            return false;
        }

        BuildSpot spot = ProbeAhead(kind, player);
        if (!CanBuildPileAt(kind, player, spot, player.transform.eulerAngles.y, false, out reason))
            return false;
        position = spot.point;
        return true;
    }

    // Every rule for building this kind at a given spot and facing. aimed only changes the wording of the ground messages
    // ("in front of you" makes no sense for a spot you chose); the rules themselves are the same for the fixed probe and
    // for Placement Mode, so a ghost can never disagree with the build. Facing is not a rule today (it is only saved).
    public bool CanBuildPileAt(PileKind kind, PlayerController player, BuildSpot spot, float yaw, bool aimed, out string reason) =>
        CanBuildPileAt(kind, player, spot, yaw, aimed, out reason, 0f);

    // fenceLength: a fence panel's length (0: its full length); Placement Mode passes the cut-to-fit length of a panel that closes a ring.
    public bool CanBuildPileAt(PileKind kind, PlayerController player, BuildSpot spot, float yaw, bool aimed, out string reason, float fenceLength)
    {
        if (!CanStartBuild(kind, player, out reason))
            return false;

        // A Step Ladder (2026-12-12), and since 2026-12-18 a bed, seat or table, answers to its own rules: any level surface, the ground
        // or a built floor, with room to stand it.
        if (IsSetUpKind(kind))
            return CanSetUpAt(kind, spot, yaw, aimed, out reason);

        // A Hoop House Site (G2) or a Glass Greenhouse Site (G3): over its whole footprint.
        if (IsWalkInSite(kind) || IsBarnSite(kind))
            return CanBuildHouseAt(kind, spot, yaw, aimed, out reason);
        // Nothing is built inside a Pole Barn (B1a) for now: its floor is kept for storage and, later, its fit-outs.
        if (InsideAnyBarn(spot.point, 0.3f))
        {
            reason = "That's inside the barn - its floor is kept clear";
            return false;
        }
        // One Delivery Pad at a time (slice D1): it is taken up and built again to move it.
        if (kind == PileKind.DeliveryPad && DeliveryPad != null)
        {
            reason = DeliveryRules.OnlyOnePad;
            return false;
        }
        // A stove, heater or barrels (G4) goes in its spot inside a finished greenhouse.
        if (IsHouseFitting(kind))
            return CanBuildHeatAt(kind, spot, out reason);
        // One Power Shed Site (E4), and none once a Power Shed stands: the electrician installs one system.
        if (kind == PileKind.PowerShedSite)
        {
            foreach (WoodPileState other in piles)
                if (other.kind == PileKind.PowerShed || other.kind == PileKind.PowerShedSite)
                {
                    reason = other.kind == PileKind.PowerShed ? ElectricRules.HaveShed : "One Power Shed Site at a time.";
                    return false;
                }
        }
        // A Battery Charger (E3) plugs into a building it can be wired through, close by; then the open-ground rules below.
        if (kind == PileKind.BatteryCharger && CordlessTools.BuildingNear(this, spot.point) == null)
        {
            reason = CordlessRules.ChargerSpot;
            return false;
        }
        // A Hand Pump or Fuel Pump (G5) stands on the bank of the creek or a pond (a Hand Pump beside a Well too); then the open-ground rules below.
        if (WateringFittings.IsPump(kind) && !WateringFittings.PumpSiteOk(kind, spot.point))
        {
            reason = kind == PileKind.HandPump ? WateringRules.HandPumpNotNearWater : WateringRules.NotNearWater;
            return false;
        }
        // Nothing else is built inside a greenhouse or on its site: its beds come with it.
        if (InsideAnyHouse(spot.point, 0.3f))
        {
            reason = "That's inside a greenhouse - its beds come with it.";
            return false;
        }
        // A garden fence panel or gate (GB4a) answers to its own rules: along its whole length.
        if (IsFenceKind(kind))
            return CanBuildFenceAt(kind, spot, yaw, fenceLength, aimed, out reason);
        // A Cold Frame (G1) too: along its row of squares.
        if (IsColdFrame(kind))
            return CanBuildColdFrameAt(kind, spot, yaw, aimed, out reason);

        // A Kitchen add-on goes in a slot of a finished Kitchen and answers to its own rules (CanBuildAddonAt), not the open-ground ones below.
        if (IsKitchenAddon(kind))
            return CanBuildAddonAt(kind, spot, out reason);

        bool cabin = kind == PileKind.CabinSite || kind == PileKind.CabinBlueprintSite;
        // The modular cabin stands level on the highest ground under its footing; ground falling more than the footing can cover is refused.
        if (kind == PileKind.CabinBlueprintSite)
        {
            CabinSiteOn(spot.point, yaw, out float fall);
            if (fall > CabinLayout.MaxGroundFall)
            {
                reason = $"Too uneven here for the cabin (the ground falls {fall:0.0} m across it) - find flatter ground";
                return false;
            }
        }
        bool workshop = IsWideShed(kind); // the Workshop or the Potter's Shed: the same wide-shed clearances
        float spacing = cabin ? CabinClearance(kind) : workshop ? WorkshopRules.SpacingMetres : minSpacing;
        if (!spot.onTerrain)
        {
            reason = aimed ? "No clear ground there." : "No clear ground in front of you.";
            return false;
        }
        if (Animal.IsOverWater(spot.point, out _))
        {
            reason = "Can't build that in water.";
            return false;
        }
        if (Vector3.Angle(spot.normal, Vector3.up) > maxSlope)
        {
            reason = aimed ? "The ground there is too steep." : "The ground in front of you is too steep.";
            return false;
        }
        // A Garden Bed (and a Raised Bed's site) wants open sky: no tree trunk on it or right beside it.
        if (IsBedKind(kind) && FindTree(spot.point, GardenRules.TreeClearance) >= 0)
        {
            reason = "Too close to a tree - a garden bed needs open sky.";
            return false;
        }
        if (cabin && FindTree(spot.point, CabinClearance(kind)) >= 0)
        {
            reason = "Clear the trees off the building site first.";
            return false;
        }
        // The Workshop is a wide shed: no tree trunk inside its footprint (stumps are left to the Cabin's rule).
        if (workshop && FindTree(spot.point, WorkshopRules.TreeClearanceMetres) >= 0)
        {
            reason = "Clear the trees off the building site first.";
            return false;
        }
        if (cabin)
        {
            foreach (Collider nearby in Physics.OverlapSphere(spot.point, CabinClearance(kind), ~0, QueryTriggerInteraction.Ignore))
            {
                if (nearby.GetComponent<Stump>() == null)
                    continue;
                reason = "Dig out the stumps on the building site first (Primitive Shovel).";
                return false;
            }
        }
        // A Rain Barrel only goes at the eave of a finished Small Cabin's long wall.
        bool rainBarrel = IsRainBarrel(kind);
        if (rainBarrel && !AtAnEave(spot.point, out _, out _))
        {
            reason = NotAtAnEaveReason;
            return false;
        }
        // A Well and an Outhouse keep their real-world distances from water, each other and buildings, off floodplain and out of
        // hollows (WellsAndOuthouses.CanPlace); the refusal names what it is too close to.
        // A Wood Shed Site keeps off floodplain and 3 m from the cabin (the same call).

        if ((kind == PileKind.WellSite || kind == PileKind.DrilledWellSite || kind == PileKind.OuthouseSite || kind == PileKind.WoodShedSite || kind == PileKind.KitchenSite || kind == PileKind.LeachHopperSite || kind == PileKind.HandCartSite || kind == PileKind.WorkshopSite || kind == PileKind.PotterSite || kind == PileKind.KilnSite || kind == PileKind.CharcoalPitSite || kind == PileKind.BloomerySite || kind == PileKind.SmithySite) && WellsAndOuthouses.Instance != null &&
            !WellsAndOuthouses.Instance.CanPlace(kind, spot.point, null, out reason))
            return false;
        // The Smokehouse (Food_Spoilage_and_Preservation.md 5) keeps the Kiln's clear air from buildings and trees, off floodplain (the same call).
        if (kind == PileKind.SmokehouseSite && WellsAndOuthouses.Instance != null && !WellsAndOuthouses.Instance.CanPlace(kind, spot.point, null, out reason))
            return false;
        // The Root Cellar (Food_Spoilage_and_Preservation.md 6): dry ground out of hollows, trees cleared off its mound, spaced like a wide shed (the same call).
        // The Sawmill (Saw_Pit_Sawmill_and_Salt_Barrel.md 2): on the creek bank, within reach of the water but out of the channel (the same call).
        if ((kind == PileKind.RootCellarSite || kind == PileKind.SawPitSite || kind == PileKind.SawmillSite) && WellsAndOuthouses.Instance != null && !WellsAndOuthouses.Instance.CanPlace(kind, spot.point, null, out reason))
            return false;
        // The sunken Tanning Vat (final review, 2026-12-26): no trunk may stand in its open pit or on its rim. Only this; its other rules are unchanged.
        if (kind == PileKind.TanningVatSite && FindTree(spot.point, TanningVatRules.ReachMetres) >= 0)
        {
            reason = "Clear the trees off the vat site first.";
            return false;
        }
        // The Kiln's clearance holds both ways (Pottery P2): a Kiln or its site that stands already keeps everything built later (a Cabin, Workshop, Potter's Shed, Kitchen and the rest) its
        // 3 m of clear air away, as it keeps itself clear of them. A parked Hand Cart is exempt, as it is from the 2 m spacing, so it can stand beside the site it feeds.
        if (!IsKiln(kind) && !IsHandCart(kind) && !IsCharcoalPit(kind) && !IsBloomery(kind) && !IsSmokehouse(kind) && WellsAndOuthouses.Instance != null &&
            !WellsAndOuthouses.Instance.CanPlaceBesideKiln(kind, spot.point, out reason))
            return false;
        foreach (WoodPileState other in piles)
        {
            // A walk-in house or its site (G2, G3), and a bench in one: the footprint was checked above, against its walls, not its centre.
            if (IsWalkIn(other.kind) || IsWalkInSite(other.kind) || IsBarnKind(other.kind) || other.kind == PileKind.SeedlingBench || IsHouseFitting(other.kind))
                continue;
            // A Cold Frame (G1) keeps its row clear: its own beds are inside it, others stand off its edge.
            if (IsColdFrame(other.kind))
            {
                float off = FenceRules.DistanceToSegment(new FenceRules.Point(spot.point.x, spot.point.z), FrameLine(other.position, other.yaw, ColdFrameSizeOf(other.kind)));
                if (off < ColdFrameRules.Depth / 2f + (IsBedKind(kind) ? GardenRules.BedSize / 2f + 0.05f : 0.9f))
                {
                    reason = "Too close to the cold frame.";
                    return false;
                }
                continue;
            }
            // A framed bed is part of its frame: the frame's own rule above already keeps things off it.
            if (other.kind == PileKind.GardenBed && (other.cropFlags & GardenRules.FlagInFrame) != 0)
                continue;
            // A fence (GB4a) keeps only its own line clear: a bed may stand right beside it, anything else a little off it.
            if (IsFenceLike(other.kind))
            {
                float off = FenceRules.DistanceToSegment(new FenceRules.Point(spot.point.x, spot.point.z), FenceSegmentOf(other));
                if (off < (IsBedKind(kind) ? GardenRules.BedSize / 2f + FenceBedGap : FenceOtherGap))
                {
                    reason = IsBedKind(kind) ? "Runs into a fence." : "Too close to a fence.";
                    return false;
                }
                continue;
            }
            // Garden Beds stand side by side (a bed square each, a Raised Bed's site too): only the beds themselves must not overlap.
            if (IsBedKind(kind) && IsBedKind(other.kind))
            {
                if (Vector3.Distance(other.position, spot.point) < GardenRules.BedClearance)
                {
                    reason = "Overlaps another garden bed.";
                    return false;
                }
                continue;
            }
            if (rainBarrel && IsFinishedCabin(other.kind))
                continue; // the eave band already keeps it off the wall; the 3.2 m cabin clearance would rule out every eave
            bool otherIsCabin = IsFinishedCabin(other.kind) || other.kind == PileKind.CabinSite || other.kind == PileKind.CabinBlueprintSite;
            // The modular cabin is bigger than the old one (7.2 x 5.8 m with its roof), so either side's own clearance counts.
            float cabinGap = Mathf.Max(cabin ? CabinClearance(kind) : 0f, otherIsCabin ? CabinClearance(other.kind) : 0f);
            float clearance = rainBarrel && IsRainBarrel(other.kind)
                ? rainBarrelSpacing
                // The Workshop is a wide shed: its own clearance from every pile, and from a parked cart (so the cart's exemption cannot put one on the other).
                : workshop || IsWideShed(other.kind)
                    ? WorkshopRules.PairClearance(IsHandCart(kind) || IsHandCart(other.kind), cabin || otherIsCabin, cabinGap)
                : IsHandCart(kind) || IsHandCart(other.kind)
                    // A parked cart is exempt from the 2 m spacing so it can stand beside a site it feeds (Mike, 2026-10-30): only enough
                    // room that two things do not overlap, and still the full cabin clearance next to a cabin or a cabin site.
                    ? (cabin || otherIsCabin ? cabinGap : CartRules.SpacingMetres)
                    : Mathf.Max(spacing, otherIsCabin ? cabinGap : minSpacing);
            // A sunken pit keeps its dirt rim clear of its neighbours, and theirs off it (final review, 2026-12-26).
            // A Hand Pump counts no size of its own, so it still goes beside a hand-dug Well (WateringFittings.PumpSiteOk: within PumpWellMetres + 1).
            float plainHalf = kind == PileKind.HandPump || other.kind == PileKind.HandPump ? 0f : minSpacing / 2f;
            clearance = Mathf.Max(clearance, GroundCutRules.Spacing(GroundCuts.ShapeOf(kind), GroundCuts.ShapeOf(other.kind), plainHalf));
            if (Vector3.Distance(other.position, spot.point) < clearance)
            {
                reason = cabin ? "Too close to another pile or building." : "Too close to another pile.";
                return false;
            }
        }
        if (FireManager.Instance != null && FireManager.Instance.NearestLit(spot.point, spacing) != null)
        {
            reason = "Too close to the fire.";
            return false;
        }

        // The Hammer does the building (Mike's rule): the ghost shows without it, but red, and the click builds nothing. Last, so a
        // bad spot still says what is wrong with the spot first. Staged sites and the Tent, Lean-To and Tarp are not on this list.
        if (NeedsHammerToBuild(kind) && !HammerEquipped)
        {
            reason = WellsAndOuthouses.EquipHammerToBuild;
            return false;
        }

        reason = "";
        return true;
    }

    // --- Garden fences (GB4a) ---

    const float FenceBedGap = 0.05f;    // a fence may run this close to a bed's edge
    const float FenceOtherGap = 0.9f;   // and this close to the middle of anything else built
    const float FenceTreeGap = 0.35f;   // no trunk this close to its line
    const float FenceSlope = 30f;       // steeper than this along its line and the panel won't stand

    // needHammer false: the line is only being laid out (PlanFenceSite); the Hammer comes in when each site is built.
    bool CanBuildFenceAt(PileKind kind, BuildSpot spot, float yaw, float fenceLength, bool aimed, out string reason, bool needHammer = true)
    {
        FenceRules.Type type = FenceTypeOf(kind);
        float length = fenceLength > 0f ? fenceLength : FenceRules.FullLength(type);
        FenceRules.Segment seg = FenceRules.SegmentOf(spot.point.x, spot.point.z, yaw, length, type);
        if (!spot.onTerrain)
        {
            reason = aimed ? "No clear ground there." : "No clear ground in front of you.";
            return false;
        }
        if (length < FenceRules.MinLength)
        {
            reason = "Too short a gap to fence.";
            return false;
        }
        // Along its line: dry ground, not too steep end to end, and no tree trunk in the way.
        Terrain terrain = Terrain.activeTerrain;
        for (int i = 0; i <= 4; i++)
        {
            float t = i / 4f;
            var p = new Vector3(seg.a.x + (seg.b.x - seg.a.x) * t, spot.point.y, seg.a.z + (seg.b.z - seg.a.z) * t);
            if (terrain != null)
                p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
            if (Animal.IsOverWater(p, out _))
            {
                reason = "Can't build a fence in water.";
                return false;
            }
            if (FindTree(p, FenceTreeGap) >= 0)
            {
                reason = "A tree is in the way of the fence.";
                return false;
            }
        }
        if (terrain != null)
        {
            float ya = terrain.SampleHeight(new Vector3(seg.a.x, 0f, seg.a.z)), yb = terrain.SampleHeight(new Vector3(seg.b.x, 0f, seg.b.z));
            if (Mathf.Abs(ya - yb) > Mathf.Tan(FenceSlope * Mathf.Deg2Rad) * length)
            {
                reason = aimed ? "The ground there is too steep." : "The ground in front of you is too steep.";
                return false;
            }
        }
        var mid = new FenceRules.Point(spot.point.x, spot.point.z);
        foreach (WoodPileState other in piles)
        {
            // A laid-out Fence Site counts here like a built panel: a new section may not lie on it, and it does not push other fence away.
            if (IsFenceKind(other.kind) || IsFenceSite(other.kind))
            {
                FenceRules.Segment o = FenceSegmentOf(other);
                // The same line twice: one fence there already.
                if (FenceRules.DistanceToSegment(mid, o) < 0.3f && Mathf.Abs(Mathf.DeltaAngle(other.yaw, yaw) % 180f) < 20f)
                {
                    reason = "There's a fence there already.";
                    return false;
                }
                continue;
            }
            float off = FenceRules.DistanceToSegment(new FenceRules.Point(other.position.x, other.position.z), seg);
            if (IsBedKind(other.kind) ? off < GardenRules.BedSize / 2f + FenceBedGap : off < FenceOtherGap)
            {
                reason = IsBedKind(other.kind) ? "Runs over a garden bed." : $"Runs into the {PileName(other.kind)}.";
                return false;
            }
        }
        if (FireManager.Instance != null && FireManager.Instance.NearestLit(spot.point, minSpacing) != null)
        {
            reason = "Too close to the fire.";
            return false;
        }
        if (needHammer && !HammerEquipped)
        {
            reason = WellsAndOuthouses.EquipHammerToBuild;
            return false;
        }
        reason = "";
        return true;
    }

    // The single-step structures on the Build screen: the click that builds them takes the Hammer in hand. (A staged site is placed
    // and stocked freely and finished with the Hammer; the Craft tab never needs it.)
    public static bool NeedsHammerToBuild(PileKind kind)
    {
        switch (kind)
        {
            case PileKind.PowerShed:
            case PileKind.SolarRack:
            case PileKind.WoodStorage:
            case PileKind.RockStorage:
            case PileKind.StorageBin:
            case PileKind.SaltBarrel:
            case PileKind.CompostBin:
            case PileKind.DryingRack:
            case PileKind.HideFrame:
            case PileKind.TanningVat:
            case PileKind.ToolRack:
            case PileKind.Countertop:
            case PileKind.Shelving:
            case PileKind.Grill:
            case PileKind.SlopSink:
            // Fences are laid out without it and built with it, site by site (Fence_Layout_and_Supply.md), so they are not on this list.
            case PileKind.ColdFrameSmall:
            case PileKind.ColdFrameMedium:
            case PileKind.ColdFrameLarge:
            case PileKind.GreenhouseStove:
            case PileKind.PropaneHeater:
            case PileKind.WaterBarrels:
            case PileKind.HoseBib:
            case PileKind.HoseReel:
            case PileKind.HandPump:
            case PileKind.FuelPump:
            case PileKind.VentOpener:
            case PileKind.ThermostatController:
            case PileKind.ElectricHeater:
            case PileKind.SinkFaucet:
            case PileKind.BatteryCharger:
            case PileKind.CabinPropaneHeater:
            case PileKind.CabinElectricHeater:
            case PileKind.ProcessingStation:   // slice L1d
            case PileKind.MilkStand:           // slice L2b
                return true;
            default:
                return false;
        }
    }

    // A Hand Cart or its staged site (CartRules.SpacingMetres instead of the 2 m building spacing).
    public static bool IsHandCart(PileKind kind) => kind == PileKind.HandCart || kind == PileKind.HandCartSite;

    // The Workshop or its staged site (WorkshopRules' wider clearances).
    public static bool IsWorkshop(PileKind kind) => kind == PileKind.Workshop || kind == PileKind.WorkshopSite;

    // The Potter's Shed or its staged site (about 2.4 m by 2.0 m; it keeps the Workshop's spacing, tree and cart clearances, PotteryRules says so).
    public static bool IsPotter(PileKind kind) => kind == PileKind.PotterShed || kind == PileKind.PotterSite;

    // The Kiln or its staged site (open air; its own clearances, PotteryRules and Setbacks.CanPlaceKiln).
    public static bool IsKiln(PileKind kind) => kind == PileKind.Kiln || kind == PileKind.KilnSite;

    // The Charcoal Pit or its staged site (open air; the Kiln's clearances with its own smaller reach: CharcoalRules).
    public static bool IsCharcoalPit(PileKind kind) => kind == PileKind.CharcoalPit || kind == PileKind.CharcoalPitSite;

    // The Bloomery or its staged site (open air; the Kiln's clearances with its own reach: BloomeryRules).
    public static bool IsBloomery(PileKind kind) => kind == PileKind.Bloomery || kind == PileKind.BloomerySite;

    // The Smokehouse or its staged site (a fire under a small roof: the Kiln's clearances with its own reach, SmokeRules).
    public static bool IsSmokehouse(PileKind kind) => kind == PileKind.Smokehouse || kind == PileKind.SmokehouseSite;

    // The Smithy or its staged site (a wide roofed shed like the Workshop, with 3 m of clear air from trees for the forge fire: SmithyRules).
    public static bool IsSmithy(PileKind kind) => kind == PileKind.Smithy || kind == PileKind.SmithySite;

    // A wide roofed shed: the Workshop or the Potter's Shed.
    public static bool IsWideShed(PileKind kind) => IsWorkshop(kind) || IsPotter(kind) || IsSmithy(kind) || ChickenCoop.IsAny(kind) || GoatShed.IsAny(kind) || Rabbitry.IsAny(kind); // and the Rabbitry (L3); and the Chicken Coop with its run (L1a), and the Goat Shed (L2a)

    // A Rain Barrel or its staged site: both stand at an eave and keep the barrel spacing from each other.
    public static bool IsRainBarrel(PileKind kind) => kind == PileKind.RainBarrel || kind == PileKind.RainBarrelSite;

    // Drops a pile's view and draws it again as whatever its kind is now (a completed staged site that becomes a WoodPile).
    public void Respawn(WoodPileState pile)
    {
        if (pileViews.TryGetValue(pile.id, out GameObject oldView) && oldView != null)
            Destroy(oldView);
        pileViews.Remove(pile.id);
        SpawnPile(pile);
        PileChanged?.Invoke(pile);
    }

    // A crew (the electrician, E4) stands a finished pile of this kind at a spot on the ground, free of cost and of the placement rules.
    public WoodPileState PlaceByCrew(PileKind kind, Vector3 point, float yaw)
    {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain != null)
            point.y = terrain.SampleHeight(point) + terrain.transform.position.y;
        var pile = new WoodPileState { id = nextPileId++, kind = kind, position = point, yaw = yaw, builtDay = 0 };
        piles.Add(pile);
        SpawnPile(pile);
        PileChanged?.Invoke(pile);
        return pile;
    }

    // Testing only (TimeDebugControls): stands a finished pile of this kind at a spot, free of cost and of the placement rules.
    public WoodPileState DebugPlace(PileKind kind, Vector3 point, float yaw)
    {
        var pile = new WoodPileState { id = nextPileId++, kind = kind, position = point, yaw = yaw, builtDay = 0 };
        piles.Add(pile);
        SpawnPile(pile);
        PileChanged?.Invoke(pile);
        return pile;
    }

    // Builds it in front of the player (the fixed probe), facing the way the player does.
    public bool BuildPile(PileKind kind, PlayerController player)
    {
        if (player == null)
            return false;
        return BuildPile(kind, player, ProbeAhead(kind, player), player.transform.eulerAngles.y);
    }

    // Builds it at a chosen spot and facing, spending the materials only now.
    public bool BuildPile(PileKind kind, PlayerController player, BuildSpot spot, float yaw) => BuildPile(kind, player, spot, yaw, 0f);

    // fenceLength: a fence panel's cut-to-fit length (0: full), saved in its jobHours (FenceRules.LengthOf).
    public bool BuildPile(PileKind kind, PlayerController player, BuildSpot spot, float yaw, float fenceLength)
    {
        if (kind == PileKind.Felled || kind == PileKind.Cabin || kind == PileKind.ModularCabin || kind == PileKind.Well || kind == PileKind.Outhouse ||
            kind == PileKind.WaterBarrel || kind == PileKind.RainBarrel || kind == PileKind.FoodCache || kind == PileKind.WoodShed || kind == PileKind.LeachHopper || kind == PileKind.HandCart || kind == PileKind.KitchenRoofSite || kind == PileKind.Kitchen || !CanBuildPileAt(kind, player, spot, yaw, true, out _, fenceLength))
            return false;

        foreach (WoodStack c in CostOf(kind))
            Spend(c.itemId, c.count); // the pack first, then the barns near the player (B1b)
        // An add-on is built exactly in its slot, facing the middle of the kitchen, whatever the ghost said.
        if (IsKitchenAddon(kind) && KitchenForSlot(spot.point, out WoodPileState slotKitchen, out int slotIndex))
            yaw = Setbacks.KitchenLayout.SlotYaw(slotKitchen.yaw, slotIndex);
        // A stove, heater or barrels (G4) stands exactly in its spot, facing the way the house says.
        if (IsHouseFitting(kind))
            foreach (WoodPileState house in piles)
                if (IsFittingHost(kind, house.kind) && HeatSlotOf(house, kind, out Vector3 slot, out float slotYaw) &&
                    Vector2.Distance(new Vector2(slot.x, slot.z), new Vector2(spot.point.x, spot.point.z)) < 0.5f)
                {
                    yaw = slotYaw;
                    break;
                }
        // The Fireplace & Chimney (2026-12-19) makes no pile: it lays out the cabin's own add-on pieces, built later with the Hammer.
        if (kind == PileKind.CabinFireplace)
        {
            WoodPileState cabin = FireplaceCabinAt(spot.point);
            if (cabin == null)
                return false;
            ToolStatus.Flash(StartFireplace(cabin), 5f);
            return true;
        }
        // The shutters, flower boxes and porch (2026-12-26) likewise lay out the cabin's own add-on pieces.
        if (IsAddOnKind(kind))
        {
            string addOn = AddOnOfKind(kind);
            WoodPileState cabin = AddOnCabinAt(addOn, spot.point);
            if (cabin == null)
                return false;
            ToolStatus.Flash(StartAddOn(cabin, addOn), 5f);
            return true;
        }

        var pile = new WoodPileState
        {
            id = nextPileId++,
            kind = kind,
            position = SitePoint(kind, spot.point, yaw),
            yaw = yaw,
            builtDay = 0, // an Outhouse's pit starts when its site is completed (WellsAndOuthouses.FinishSite)
        };
        // A Well Site remembers how deep the water is where it was placed (the same lookup the ghost's preview showed).
        if (kind == PileKind.WellSite && WellsAndOuthouses.Instance != null && WellsAndOuthouses.Instance.WellWaterAt(spot.point, out WellWaterResult water) && water.Diggable)
            pile.depthToWater = water.depthToWater;
        // A Drilled Well Site remembers it too, however deep (slice P2): the driller's quote is by it.
        if (kind == PileKind.DrilledWellSite && WellsAndOuthouses.Instance != null && WellsAndOuthouses.Instance.WellWaterAt(spot.point, out WellWaterResult deep))
            pile.depthToWater = deep.depthToWater;
        piles.Add(pile);
        if (kind == PileKind.LeachHopperSite && JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.HopperSitePlaced);
        if (kind == PileKind.CharcoalPitSite && JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.PitSitePlaced);
        if (kind == PileKind.BloomerySite && JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.BloomerySitePlaced);
        if (kind == PileKind.SmithySite && JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.SmithySitePlaced);
        if (kind == PileKind.SmokehouseSite && JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.SmokehouseSitePlaced);
        if (kind == PileKind.RootCellarSite && JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.RootCellarSitePlaced);
        if (kind == PileKind.SawPitSite && JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.SawPitSitePlaced);
        if (kind == PileKind.SawmillSite && JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.SawmillSitePlaced);
        if ((kind == PileKind.GardenBed || kind == PileKind.RaisedBedSite) && JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.GardenBedPlaced);
        if (kind == PileKind.GardenBed)
            pile.soilMoisture = GardenRules.StartMoisture;
        if (IsFenceKind(kind) && fenceLength > 0f && Mathf.Abs(fenceLength - FenceRules.FullLength(FenceTypeOf(kind))) > 0.01f)
            pile.jobHours = fenceLength;
        if (kind == PileKind.HideFrame && JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.HideFramePlaced);
        if ((kind == PileKind.TanningVat || kind == PileKind.TanningVatSite) && JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.TanningVatPlaced);
        // The garden and greenhouse builds (2026-11-27) open their Know-how entries.
        if (KnowHowHappeningFor(kind) is KnowHowRules.Happening built && JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(built);
        // A Wood-Fired Grill comes with its fire: a second furnished campfire in the firebox, unlit and out of fuel like the hearth.
        if (kind == PileKind.Grill && FireManager.Instance != null)
            FireManager.Instance.BuildFurnished(GrillFireSpot(pile), pile.yaw);
        // So does the modular cabin's Wood Stove (2026-12-18): the cabin's fire, on its floor, the Stove piece fitted (the fire draws the stove).
        if (kind == PileKind.CabinWoodStove && FireManager.Instance != null)
            FireManager.Instance.BuildFurnished(FireboxOf(pile), pile.yaw, (int)HearthRules.Piece.Stove);
        SpawnPile(pile);
        PileChanged?.Invoke(pile);
        RefreshGatesBeside(pile); // a gate beside a new section takes its height
        if (IsColdFrame(kind))
            BuildFrameBeds(pile); // its soil: Garden Beds, dug and ready, inside it
        return true;
    }

    // --- Rain Barrels (Water_System.md's Rainwater Collection) ---

    // Whether a spot is at the eave of a finished Small Cabin's long wall, and which cabin and which slope (-1 left, +1 right
    // of the ridge in the cabin's own space). A barrel's roof is found this way each hour rather than saved, so a dismantled
    // cabin just means its barrels stop filling.
    public bool AtAnEave(Vector3 spot, out WoodPileState cabin, out int side)
    {
        foreach (WoodPileState pile in piles)
        {
            bool atEave = pile.kind == PileKind.Cabin
                ? RainCatchment.IsAtEave(pile.position, pile.yaw, spot, eaveMinOutside, eaveMaxOutside, out side)
                : pile.kind == PileKind.ModularCabin
                    ? RainCatchment.IsAtEave(CabinLayout.Modular, pile.position, pile.yaw, spot, eaveMinOutside, eaveMaxOutside, out side)
                    : (side = 0) != 0;
            if (atEave)
            {
                cabin = pile;
                return true;
            }
        }
        cabin = null;
        side = 0;
        return false;
    }

    public const string NotAtAnEaveReason = "A Rain Barrel stands just outside a Small Cabin's long wall, under the roof's edge.";

    // The bark material the piles and shelters are drawn with, for Placement Mode's ghosts.
    public Material SharedBark => BarkMaterial();

    // The spots a Rain Barrel snaps to along every finished cabin's two long walls within range of a point: in the middle of
    // the eave band, one every rainBarrelSpacing metres along the roof's depth. Only the ground position (x, z) matters;
    // the caller finds the ground height. Used by Placement Mode, which then asks CanBuildPileAt about each one.
    public List<(Vector3 spot, int side, WoodPileState cabin)> EaveSpots(Vector3 near, float range)
    {
        var spots = new List<(Vector3 spot, int side, WoodPileState cabin)>();
        float outside = Shelter.RoofEaveX + (eaveMinOutside + eaveMaxOutside) / 2f;
        // A hair over the spacing rule's distance, so a barrel stood on one spot never fails the 1.2 m test against its neighbour
        // through float rounding.
        float step = rainBarrelSpacing + 0.02f;
        int steps = Mathf.FloorToInt(Shelter.RoofPanelDepth / 2f / step);
        foreach (WoodPileState pile in piles)
        {
            if (!IsFinishedCabin(pile.kind) || Vector3.Distance(pile.position, near) > range + Shelter.CabinDepth + 2f)
                continue;
            Quaternion turn = Quaternion.Euler(0f, pile.yaw, 0f);
            if (pile.kind == PileKind.ModularCabin)
            {
                // The modular cabin's ridge runs along its width (local X), so its eaves are the front and back walls (local -Z and +Z).
                CabinLayout layout = CabinLayout.Modular;
                float across = layout.EaveOffset + (eaveMinOutside + eaveMaxOutside) / 2f;
                int along = Mathf.FloorToInt(layout.RoofHalfLength / step);
                foreach (int side in new[] { -1, 1 })
                    for (int k = -along; k <= along; k++)
                    {
                        Vector3 spot = pile.position + turn * new Vector3(k * step, 0f, side * across);
                        if (Vector3.Distance(spot, near) <= range)
                            spots.Add((spot, side, pile));
                    }
                continue;
            }
            foreach (int side in new[] { -1, 1 })
            {
                for (int k = -steps; k <= steps; k++)
                {
                    Vector3 spot = pile.position + turn * new Vector3(side * outside, 0f, k * step);
                    if (Vector3.Distance(spot, near) <= range)
                        spots.Add((spot, side, pile));
                }
            }
        }
        return spots;
    }

    // One game hour of weather has ended: if it rained, each roof slope sends its litres into the Rain Barrels beneath it,
    // the first barrel (lowest id) first, overflowing to the next, and anything past the last full barrel is lost. Rain water
    // is Good quality and, in version 1, does not spoil. Snow is not rain (RainMmPerHour is 0 for it). Whole litres only; the
    // part of a litre left over carries to the next hour.
    void CollectRain(WeatherType precipitation)
    {
        WeatherManager weather = WeatherManager.Instance;
        float mm = weather != null ? weather.RainMmPerHour(precipitation) : 0f;
        if (mm <= 0f)
            return;

        float slopeLitres = RainCatchment.LitresPerHour(mm, rainEfficiency);
        string goodWater = WaterQualities.ItemId(WaterQuality.Good);
        var remaining = new Dictionary<(int cabin, int side), float>();
        foreach (WoodPileState barrel in piles)
        {
            if (barrel.kind != PileKind.RainBarrel || !AtAnEave(barrel.position, out WoodPileState cabin, out int side))
                continue;

            (int, int) slope = (cabin.id, side);
            if (!remaining.TryGetValue(slope, out float pool))
                pool = cabin.kind == PileKind.ModularCabin ? RainCatchment.LitresPerHour(CabinLayout.Modular, mm, rainEfficiency) : slopeLitres;
            rainCarry.TryGetValue(barrel.id, out float carry);

            float available = pool + carry;
            int whole = Mathf.FloorToInt(available);
            int taken = Mathf.Min(whole, Mathf.Max(0, rainBarrelLitres - barrel.Total));
            if (taken > 0)
            {
                barrel.Add(goodWater, taken);
                NotifyChanged(barrel); // redraws the water level
            }

            if (taken == whole)
            {
                rainCarry[barrel.id] = available - whole;
                remaining[slope] = 0f;
            }
            else
            {
                rainCarry[barrel.id] = 0f;
                remaining[slope] = available - taken; // this barrel is full: the rest runs on to the next
            }
        }
    }

    // --- Wet and dry wood (WoodMoisture) ---

    // One game hour of rain or snow has ended: the wood in every open Wood Pile is wet again (restamped to today), so a pile that keeps
    // being rained on never finishes seasoning. A Wood Shed has a roof and is left alone.
    void RainOnOpenPiles(WeatherType precipitation)
    {
        if (WoodMoisture.Wets(precipitation))
            WetOpenPiles();
    }

    // Wets the wood in every open Wood Pile. Returns how many piles changed.
    public int WetOpenPiles()
    {
        int stamp = WoodMoisture.WetStamp;
        int changed = 0;
        foreach (WoodPileState pile in piles)
            if (pile.IsOpenWoodPile && pile.RestampWood(stamp))
                changed++;
        return changed;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // Testing only (RainDebugControls): the Rain Barrel nearest a point within reach, or null.
    public WoodPileState DebugNearestRainBarrel(Vector3 from, float reach)
    {
        WoodPileState best = null;
        float bestDistance = reach;
        foreach (WoodPileState pile in piles)
        {
            float d = Vector3.Distance(pile.position, from);
            if (pile.kind == PileKind.RainBarrel && d <= bestDistance)
            {
                best = pile;
                bestDistance = d;
            }
        }
        return best;
    }

    // Testing only: sets a barrel to this many litres of Good water (0 empties it).
    public void DebugSetBarrelLitres(WoodPileState barrel, int litres)
    {
        barrel.contents.Clear();
        barrel.Add(WaterQualities.ItemId(WaterQuality.Good), Mathf.Clamp(litres, 0, CapacityOf(barrel.kind)));
        rainCarry.Remove(barrel.id);
        NotifyChanged(barrel);
    }
#endif

    // --- Completing a Small Cabin ---

    // The nearest unfinished Small Cabin site within cabinCompleteReach of the player, stocked or not, or null.
    public WoodPileState SiteInReach(PlayerController player)
    {
        if (player == null)
            return null;
        WoodPileState nearest = null;
        float bestDistance = cabinCompleteReach;
        foreach (WoodPileState p in piles)
        {
            if (p.kind != PileKind.CabinSite)
                continue;
            float d = Vector3.Distance(p.position, player.transform.position);
            if (d <= bestDistance)
            {
                nearest = p;
                bestDistance = d;
            }
        }
        return nearest;
    }

    // What a site still lacks, quantity first: "17 Logs, 10 Branches". Null when every material is at its requirement.
    public string SiteNeeds(WoodPileState site)
    {
        var parts = new List<string>();
        foreach (string itemId in CabinMaterialIds)
        {
            int missing = CabinRequired(itemId) - site.Count(itemId);
            if (missing > 0)
                parts.Add($"{missing} {ItemDatabase.Get(itemId)?.DisplayName ?? itemId}");
        }
        return parts.Count == 0 ? null : string.Join(", ", parts);
    }

    // What a Small Cabin site still lacks, one line per short material with the pack beside it: "Logs: 2 of 20 delivered, 1 in your pack".
    // Null when every material is at its requirement. Display only; sep joins the lines (a newline for the look prompt).
    public string SiteNeedsDetail(WoodPileState site, string sep = "\n")
    {
        InventoryManager inventory = InventoryManager.Instance;
        var lines = new List<string>();
        foreach (string itemId in CabinMaterialIds)
        {
            int need = CabinRequired(itemId);
            int have = site.Count(itemId);
            if (have < need)
                lines.Add(MaterialCheckRules.SiteProgress(ItemDatabase.Get(itemId)?.DisplayName ?? itemId, have, need, inventory != null ? inventory.Player.Count(itemId) : 0));
        }
        return lines.Count == 0 ? null : string.Join(sep, lines);
    }

    // Have / need for every material: "Logs 3 / 20, Branches 0 / 10, ...".
    public string SiteProgress(WoodPileState site)
    {
        var parts = new List<string>();
        foreach (string itemId in CabinMaterialIds)
            parts.Add($"{ItemDatabase.Get(itemId)?.DisplayName ?? itemId} {site.Count(itemId)} / {CabinRequired(itemId)}");
        return string.Join(", ", parts);
    }

    // The nearest CabinSite within reach that's fully stocked, the Hammer equipped and ready to complete — or why not.
    public bool CanCompleteCabin(PlayerController player, out WoodPileState site, out string reason)
    {
        site = null;
        if (player == null || !WorldLoaded)
        {
            reason = "Not available here.";
            return false;
        }

        WoodPileState nearest = SiteInReach(player);
        if (nearest == null)
        {
            reason = "No Small Cabin site nearby — build one first.";
            return false;
        }

        var missing = new List<(string, int)>();
        foreach (string itemId in CabinMaterialIds)
            missing.Add((itemId, CabinRequired(itemId) - nearest.Count(itemId)));
        string needsAtSite = Crafting.NeedsText(missing);
        if (needsAtSite != null)
        {
            reason = needsAtSite.TrimEnd('.') + " at the site.";
            return false;
        }

        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null || inventory.EquippedTool == null || inventory.EquippedTool.Id != HammerId)
        {
            reason = "Fully stocked — equip the Hammer to build it.";
            return false;
        }

        site = nearest;
        reason = "";
        return true;
    }

    // Converts a fully-stocked CabinSite into the real thing, in place: consumes the deposited materials, swaps its
    // WoodPile view for a Shelter (Small Cabin) view, and furnishes it with a hearth.
    public bool CompleteCabin(PlayerController player)
    {
        if (!CanCompleteCabin(player, out WoodPileState site, out _))
            return false;

        foreach (string itemId in CabinMaterialIds)
            site.Remove(itemId, CabinRequired(itemId));
        site.contents.Clear(); // nothing else should be left — Accepts() caps every material at what's required
        site.kind = PileKind.Cabin;
        site.buildProgress = 0f; // the Hammer finished it (AxeTool.UpdateHammering)

        if (pileViews.TryGetValue(site.id, out GameObject oldView) && oldView != null)
            Destroy(oldView);
        pileViews.Remove(site.id);
        SpawnPile(site);
        PileChanged?.Invoke(site);

        // Furnished with a hearth — a real campfire, unlit and unfuelled until the player tends it, so
        // Warmth-by-proximity and Cooking work there exactly as at any other campfire.
        if (FireManager.Instance != null)
            FireManager.Instance.BuildFurnished(HearthSpot(site), site.yaw);
        return true;
    }

    // Where a Small Cabin's hearth sits: inside, against the back wall (Shelter.HearthLocal; the slab under it is built by
    // the cabin's view).
    static Vector3 HearthSpot(WoodPileState cabin) =>
        cabin.position + Quaternion.Euler(0f, cabin.yaw, 0f) * Shelter.HearthLocal;

    // Where cabins used to put it: just outside the walls. Only read to find and move a hearth saved that way.
    static Vector3 OldHearthSpot(WoodPileState cabin) =>
        cabin.position + Quaternion.Euler(0f, cabin.yaw, 0f) * new Vector3(Shelter.CabinWidth / 2f + 1.1f, 0f, 0f);

    // Cabins whose hearth is known to be at the indoor spot this session (so they aren't searched again).
    readonly HashSet<int> hearthSettled = new HashSet<int>();
    float nextHearthCheck;

    // A cabin saved with its hearth outside gets it moved indoors, fuel and lit state intact (the fire is moved, not
    // rebuilt). Run about once a second from Update, because the fires and the piles load separately and either can come
    // first; a cabin is settled once a fire is found at the new spot, or the old one has been moved there.
    void MigrateHearths()
    {
        FireManager fires = FireManager.Instance;
        if (fires == null)
            return;
        foreach (WoodPileState cabin in piles)
        {
            if (cabin.kind != PileKind.Cabin || hearthSettled.Contains(cabin.id))
                continue;
            if (fires.FireNear(HearthSpot(cabin), 0.75f) != null)
            {
                hearthSettled.Add(cabin.id);
                continue;
            }
            CampfireState old = fires.FireNear(OldHearthSpot(cabin), 0.75f);
            if (old != null)
            {
                fires.MoveFire(old, HearthSpot(cabin), cabin.yaw);
                hearthSettled.Add(cabin.id);
            }
        }
    }

    // --- Dismantling a finished Small Cabin (Building_Housing_System.md, Tools: Hammer) ---

    // The Hammer is what dismantles anything finished, the way it's what completes a cabin.
    public static bool HammerEquipped =>
        InventoryManager.Instance != null && InventoryManager.Instance.EquippedTool != null &&
        (InventoryManager.Instance.EquippedTool.Id == HammerId || InventoryManager.Instance.EquippedTool.Id == CordlessRules.DriverId);   // the Impact Driver builds too (E3)

    // The cabin's hearth, found by where CompleteCabin put it — or, for a cabin saved before the hearth moved indoors and
    // not yet migrated, where it used to be.
    CampfireState HearthOf(WoodPileState cabin) =>
        FireManager.Instance == null ? null
        : FireManager.Instance.FireNear(HearthSpot(cabin), 0.75f) ?? FireManager.Instance.FireNear(OldHearthSpot(cabin), 0.75f);

    // The cabin whose hearth this fire is, or null (slice H1: the stove, fire back and screen go only in a cabin's hearth).
    public WoodPileState CabinOfHearth(CampfireState fire)
    {
        if (fire == null)
            return null;
        foreach (WoodPileState pile in piles)
            if (pile.kind == PileKind.Cabin && HearthOf(pile) == fire)
                return pile;
        return null;
    }

    // Whether the player can dismantle this cabin now, and why not if not: the Hammer in hand, and the hearth out — a
    // lit fire shouldn't just vanish with the house.
    public bool CanDismantleCabin(WoodPileState cabin, out string reason)
    {
        reason = "";
        if (cabin == null || !IsFinishedCabin(cabin.kind))
        {
            reason = "not a finished cabin";
            return false;
        }
        if (!HammerEquipped)
        {
            reason = "equip the Hammer";
            return false;
        }
        CampfireState hearth = cabin.kind == PileKind.Cabin ? HearthOf(cabin) : null; // the modular cabin has no hearth of its own
        if (hearth != null && hearth.lit)
        {
            reason = "put the hearth fire out first";
            return false;
        }
        if (CabinHeat.HeaterIn(cabin) != null)
        {
            reason = "take the heater out first"; // slice H1
            return false;
        }
        return true;
    }

    // Takes a finished Small Cabin down for good: half its building materials back (rounded down, the Lean-To's
    // precedent), its hearth removed with it and any Firewood still in the hearth returned too. What the pack can't
    // carry is left on the ground as pickup piles. The caller has already confirmed it with the player.
    public string DismantleCabin(WoodPileState cabin, Transform view)
    {
        if (!CanDismantleCabin(cabin, out string reason))
            return $"Can't dismantle the Small Cabin — {reason}.";

        var refund = new StructureRefund(cabin.position, view);
        if (cabin.kind == PileKind.ModularCabin)
        {
            // Its stone fireplace (2026-12-19) comes down first, or is cancelled if still going up: not while its fire burns.
            CampfireState fireplace = FireplaceFire(cabin);
            if (fireplace != null && fireplace.lit)
                return FireplaceRules.DismantleLit;
            // Its Wood Stove comes out first, whole (2026-12-18): not while its fire burns.
            WoodPileState stove = HeatInSlot(cabin, PileKind.CabinWoodStove);
            if (stove != null)
            {
                CampfireState stoveFire = StoveFire(stove);
                if (stoveFire != null && stoveFire.lit)
                    return "Can't dismantle the Small Cabin — let the stove's fire burn out first.";
                TakeOutStove(stove, view);
            }
            if (HasAddOn(cabin, FireplaceRules.AddOn))
            {
                if (BlueprintRules.AddOnComplete(BlueprintOf(cabin), cabin.blueprintPieces, FireplaceRules.AddOn))
                    TakeDownFireplace(cabin, view);
                else
                    CancelFireplace(cabin);
            }
            // Its shutters, flower boxes and porch (2026-12-26) come down first too, each giving back once.
            foreach (CabinAddOn addOn in CabinAddOns.All)
                if (addOn.Id != FireplaceRules.AddOn && HasAddOn(cabin, addOn.Id))
                    TakeDownAddOn(cabin, addOn.Id, view);
            foreach (BlueprintCost c in DismantleRefund(cabin))
                refund.Return(c.itemId, c.count);
            RemovePile(cabin);
            return refund.Describe("Small Cabin");
        }
        foreach (WoodStack cost in CostOf(PileKind.Cabin))
            refund.Return(cost.itemId, cost.count / 2);

        CampfireState hearth = HearthOf(cabin);
        if (hearth != null)
        {
            FireManager fires = FireManager.Instance;
            refund.Return(FireManager.FirewoodId, Mathf.FloorToInt(hearth.fuelHours / fires.HoursPerFirewood));
            refund.Return(AshRules.ItemId, FireManager.AshReady(hearth));
            fires.RemoveFire(hearth);
        }

        RemovePile(cabin);
        return refund.Describe("Small Cabin");
    }

    // --- The Covered Outdoor Kitchen (Structures Slice 1, phase C) ---
    // Its hearth is an ordinary Campfire (CampfireState, saved by FireManager) that the hearth stage's last Hammer blow puts on the
    // stone slab under the roof (WellsAndOuthouses.FinishSite); like the cabin's it is found again by where it stands, not saved on the pile.

    public static Vector3 KitchenHearthSpot(WoodPileState kitchen) => Setbacks.KitchenLayout.HearthAt(kitchen.position, kitchen.yaw);

    public CampfireState KitchenHearthOf(WoodPileState kitchen) =>
        FireManager.Instance == null ? null : FireManager.Instance.FireNear(KitchenHearthSpot(kitchen), 0.75f);

    // The finished kitchen whose roof the point stands under, or null (the sheltered meal asks this).
    public WoodPileState KitchenRoofAt(Vector3 point)
    {
        foreach (WoodPileState pile in piles)
            if (pile.kind == PileKind.Kitchen && Setbacks.KitchenLayout.UnderRoof(pile.position, pile.yaw, point))
                return pile;
        return null;
    }

    // Dismantle works on the finished kitchen, and on a hearth-built site that has no roof materials in it (or whose roof is built in).
    public bool CanDismantleKitchen(WoodPileState kitchen, out string reason)
    {
        reason = "";
        if (kitchen == null || (kitchen.kind != PileKind.Kitchen && kitchen.kind != PileKind.KitchenRoofSite))
        {
            reason = "not a kitchen";
            return false;
        }
        if (!HammerEquipped)
        {
            reason = "equip the Hammer";
            return false;
        }
        if (kitchen.kind == PileKind.KitchenRoofSite && !kitchen.IsEmpty && !WellsAndOuthouses.MaterialsLocked(kitchen))
        {
            reason = "take the roof materials back first (E)";
            return false;
        }
        // Anything standing in a slot (a countertop, shelving, grill or sink) comes down first; a kitchen site has none.
        if (kitchen.kind == PileKind.Kitchen && KitchenHasAddons(kitchen))
        {
            reason = "remove the add-ons first";
            return false;
        }
        CampfireState hearth = KitchenHearthOf(kitchen);
        if (hearth != null && hearth.lit)
        {
            reason = "put the hearth fire out first";
            return false;
        }
        return true;
    }

    // Takes the kitchen down: half of each cost line back, rounded down (a single item refunds nothing), as dry wood. A hearth-only site
    // gives back half the hearth, and half the roof too once the roof is built in. The hearth goes with it, its Firewood returned.
    public string DismantleKitchen(WoodPileState kitchen, Transform view)
    {
        if (!CanDismantleKitchen(kitchen, out string reason))
            return $"Can't dismantle the kitchen - {reason}.";

        var refund = new StructureRefund(kitchen.position, view);
        if (kitchen.kind == PileKind.Kitchen)
        {
            foreach (WoodStack cost in CostOf(PileKind.Kitchen))
                refund.Return(cost.itemId, cost.count / 2);
        }
        else
        {
            foreach (WoodStack cost in WellsAndOuthouses.KitchenHearthCost())
                refund.Return(cost.itemId, cost.count / 2);
            if (WellsAndOuthouses.MaterialsLocked(kitchen))
                foreach (WoodStack cost in WellsAndOuthouses.KitchenRoofCost())
                    refund.Return(cost.itemId, cost.count / 2);
        }

        CampfireState hearth = KitchenHearthOf(kitchen);
        if (hearth != null)
        {
            FireManager fires = FireManager.Instance;
            refund.Return(FireManager.FirewoodId, Mathf.FloorToInt(hearth.fuelHours / fires.HoursPerFirewood));
            refund.Return(AshRules.ItemId, FireManager.AshReady(hearth));
            fires.RemoveFire(hearth);
        }

        RemovePile(kitchen);
        return refund.Describe("Covered Outdoor Kitchen");
    }

    // --- Kitchen add-ons, batch 1 (Countertop, Shelving, Wood-Fired Grill, Slop Sink) ---
    // They stand in the four fixed slots of a finished Kitchen (Setbacks.KitchenLayout). A slot is only a position: an add-on belongs to the
    // kitchen whose slot its position is in, found each time (KitchenForSlot), so nothing about the link is saved.

    public const string NeedsKitchenReason = "Needs a finished Covered Outdoor Kitchen.";
    public const string SlotTakenReason = "That spot is taken.";
    // A Wood-Fired Grill's fire sits on top of the firebox, drawn smaller than a ring campfire so it fits the slot.
    public const float GrillFireHeight = 0.45f;
    public const float GrillFireScale = 0.6f;

    public bool AnyFinishedKitchen
    {
        get
        {
            foreach (WoodPileState pile in piles)
                if (pile.kind == PileKind.Kitchen)
                    return true;
            return false;
        }
    }

    // The finished kitchen whose slot the point stands in, and which slot (false if none).
    public bool KitchenForSlot(Vector3 point, out WoodPileState kitchen, out int index)
    {
        foreach (WoodPileState pile in piles)
        {
            if (pile.kind != PileKind.Kitchen)
                continue;
            int found = Setbacks.KitchenLayout.SlotIndexOf(pile.position, pile.yaw, point);
            if (found >= 0)
            {
                kitchen = pile;
                index = found;
                return true;
            }
        }
        kitchen = null;
        index = -1;
        return false;
    }

    // The add-on standing in a kitchen's slot, or null.
    public WoodPileState AddonInSlot(WoodPileState kitchen, int index)
    {
        Vector3 slot = Setbacks.KitchenLayout.SlotAt(kitchen.position, kitchen.yaw, index);
        foreach (WoodPileState pile in piles)
            if (pile.IsKitchenAddon && Vector2.Distance(new Vector2(pile.position.x, pile.position.z), new Vector2(slot.x, slot.z)) <= Setbacks.KitchenLayout.SlotTolerance)
                return pile;
        return null;
    }

    public List<WoodPileState> AddonsOf(WoodPileState kitchen)
    {
        var found = new List<WoodPileState>();
        for (int i = 0; i < Setbacks.KitchenLayout.SlotCount; i++)
        {
            WoodPileState addon = AddonInSlot(kitchen, i);
            if (addon != null)
                found.Add(addon);
        }
        return found;
    }

    public bool KitchenHasAddons(WoodPileState kitchen) => AddonsOf(kitchen).Count > 0;

    // Every slot of every finished kitchen within range of a point: where it stands (the pivot's height; the caller finds the ground), the
    // way an add-on there faces, which kitchen and slot, and whether something already stands in it. Placement Mode snaps to these.
    public List<(Vector3 world, float yaw, WoodPileState kitchen, int index, bool taken)> AddonSlots(Vector3 near, float range)
    {
        var slots = new List<(Vector3 world, float yaw, WoodPileState kitchen, int index, bool taken)>();
        foreach (WoodPileState pile in piles)
        {
            if (pile.kind != PileKind.Kitchen || Vector3.Distance(pile.position, near) > range + 3f)
                continue;
            for (int i = 0; i < Setbacks.KitchenLayout.SlotCount; i++)
            {
                Vector3 world = Setbacks.KitchenLayout.SlotAt(pile.position, pile.yaw, i);
                if (Vector3.Distance(world, near) <= range)
                    slots.Add((world, Setbacks.KitchenLayout.SlotYaw(pile.yaw, i), pile, i, AddonInSlot(pile, i) != null));
            }
        }
        return slots;
    }

    // The one place a Kitchen add-on is allowed or refused (CanBuildPileAt hands it over, so the ghost and the real build never differ). It
    // must stand in a free slot of a finished kitchen; it skips the 2 m pile spacing against its own kitchen and that kitchen's other add-ons
    // and the lit-fire rule against that kitchen's hearth and grills, and still keeps both against anything unrelated.
    public bool CanBuildAddonAt(PileKind kind, BuildSpot spot, out string reason)
    {
        if (!KitchenForSlot(spot.point, out WoodPileState kitchen, out int index))
        {
            reason = NeedsKitchenReason;
            return false;
        }
        if (AddonInSlot(kitchen, index) != null)
        {
            reason = SlotTakenReason;
            return false;
        }

        foreach (WoodPileState other in piles)
        {
            if (other == kitchen || (other.IsKitchenAddon && KitchenForSlot(other.position, out WoodPileState ownerKitchen, out _) && ownerKitchen == kitchen))
                continue;
            if (Vector3.Distance(other.position, spot.point) < minSpacing)
            {
                reason = "Too close to another pile.";
                return false;
            }
        }
        FireManager fires = FireManager.Instance;
        if (fires != null)
        {
            CampfireState hearth = KitchenHearthOf(kitchen);
            foreach (CampfireState fire in fires.Fires)
            {
                if (!fire.lit || fire == hearth || IsGrillFire(fire) || Vector3.Distance(fire.position, spot.point) >= minSpacing)
                    continue;
                reason = "Too close to the fire.";
                return false;
            }
        }

        if (NeedsHammerToBuild(kind) && !HammerEquipped)
        {
            reason = WellsAndOuthouses.EquipHammerToBuild;
            return false;
        }
        reason = "";
        return true;
    }

    // The Wood-Fired Grill's fire stands on the firebox, at the slot's middle; a second furnished campfire (FireManager.BuildFurnished).
    public static Vector3 GrillFireSpot(WoodPileState grill) => grill.position + Vector3.up * GrillFireHeight;

    public CampfireState GrillFireOf(WoodPileState grill) =>
        FireManager.Instance == null ? null : FireManager.Instance.FireNear(GrillFireSpot(grill), 0.4f);

    // Whether a fire is a grill's (the fire's prompt says "Wood-Fired Grill"; its view is drawn smaller).
    public bool IsGrillFire(CampfireState fire)
    {
        foreach (WoodPileState pile in piles)
            if (pile.kind == PileKind.Grill && Vector3.Distance(GrillFireSpot(pile), fire.position) < 0.4f)
                return true;
        return false;
    }

    public float FireViewScale(CampfireState fire) => IsGrillFire(fire) ? GrillFireScale : 1f;

    // Whether a fire belongs to a structure (a Grill, a Small Cabin's hearth, a Kitchen's hearth): those are taken down with the structure,
    // never as a plain Campfire.
    public bool IsStructureFire(CampfireState fire)
    {
        if (fire == null)
            return false;
        if (IsGrillFire(fire))
            return true;
        if (StoveOwning(fire) != null)
            return true;   // the modular cabin's Wood Stove (2026-12-18): it comes out with the stove
        if (CabinOfFireplace(fire) != null)
            return true;   // the stone fireplace's (2026-12-19): it comes down with the fireplace
        foreach (WoodPileState pile in piles)
        {
            if (pile.kind == PileKind.Cabin && HearthOf(pile) == fire)
                return true;
            if ((pile.kind == PileKind.Kitchen || pile.kind == PileKind.KitchenSite || pile.kind == PileKind.KitchenRoofSite) && KitchenHearthOf(pile) == fire)
                return true;
        }
        return false;
    }

    // Dismantling a Countertop, Grill or Slop Sink: the Hammer, a grill must be out, a sink empty (Shelving is WoodPile's, emptied first).
    public bool CanDismantleAddon(WoodPileState addon, out string reason)
    {
        reason = "";
        if (addon == null || !addon.IsKitchenAddon)
        {
            reason = "not a kitchen add-on";
            return false;
        }
        if (!HammerEquipped)
        {
            reason = "equip the Hammer";
            return false;
        }
        if (addon.kind == PileKind.Grill)
        {
            CampfireState fire = GrillFireOf(addon);
            if (fire != null && fire.lit)
            {
                reason = "put the grill's fire out first";                return false;
            }
        }
        if (addon.kind == PileKind.SlopSink && !addon.IsEmpty)
        {
            reason = $"drain the {PileName(addon.kind)} first";
            return false;
        }
        return true;
    }

    // Half of each cost line back, rounded down, as dry wood; a grill's fire goes with it and its Firewood is returned like the hearth's.
    public string DismantleAddon(WoodPileState addon, Transform view)
    {
        string name = PileName(addon.kind);
        if (!CanDismantleAddon(addon, out string reason))
            return $"Can't take the {name} down - {reason}.";

        var refund = new StructureRefund(addon.position, view);
        foreach (WoodStack cost in CostOf(addon.kind))
            refund.Return(cost.itemId, cost.count / 2);
        if (addon.kind == PileKind.Grill)
        {
            CampfireState fire = GrillFireOf(addon);
            if (fire != null)
            {
                FireManager fires = FireManager.Instance;
                refund.Return(FireManager.FirewoodId, Mathf.FloorToInt(fire.fuelHours / fires.HoursPerFirewood));
                refund.Return(AshRules.ItemId, FireManager.AshReady(fire));
                fires.RemoveFire(fire);
            }
        }
        RemovePile(addon);
        return refund.Describe(name);
    }

    void SpawnPile(WoodPileState pile)
    {
        // A modular cabin site stands on the highest ground under its footing (a site placed before 2026-12-12 sat with its footing buried).
        if (pile.kind == PileKind.CabinBlueprintSite)
            pile.position = SitePoint(pile.kind, pile.position, pile.yaw);
        var go = new GameObject($"{PileName(pile.kind)} {pile.id}");
        go.transform.SetPositionAndRotation(pile.position, Quaternion.Euler(0f, pile.yaw, 0f));
        if (pile.kind == PileKind.CabinBlueprintSite)
            go.AddComponent<BlueprintSiteView>().Bind(pile);   // a modular Small Cabin going up piece by piece
        else if (pile.kind == PileKind.CabinWoodStove)
            go.AddComponent<CabinStovePipe>().Bind(pile);   // the Wood Stove's own art is its stovepipe; its fire draws the stove (2026-12-18)
        else if (IsLadderKind(pile.kind))
            go.AddComponent<LadderView>().Bind(pile);   // a Step Ladder, to climb or pick up
        else if (IsSetUpKind(pile.kind) && !IsStoreSetUp(pile.kind))
            go.AddComponent<FurnitureView>().Bind(pile);   // a bed or seat (2026-12-18), to use or pick up; a table is a store (WoodPile, below)
        else if (pile.IsShelter)
        {
            go.AddComponent<Shelter>().Bind(pile, BarkMaterial());
            if (pile.kind == PileKind.ModularCabin)
                go.AddComponent<FireplaceSmoke>().Bind(pile);   // its chimney's smoke, once it has a lit fireplace (2026-12-19)
        }
        else if (pile.IsPlacedStructure)
            go.AddComponent<PlacedStructure>().Bind(pile, BarkMaterial());
        else
            go.AddComponent<WoodPile>().Bind(pile, BarkMaterial());
        pileViews[pile.id] = go;

        // A grill's fire may already be standing (loaded, or just built): draw it at the grill's size.
        if (pile.kind == PileKind.Grill && FireManager.Instance != null)
        {
            CampfireState fire = GrillFireOf(pile);
            if (fire != null)
                FireManager.Instance.SetViewScale(fire, GrillFireScale);
        }
    }

    // The Primitive Shovel digging a stump out: it's gone for good, and its roots make a Firewood.
    public void RemoveStump(int index)
    {
        FelledTree tree = felled.Find(t => t.index == index);
        if (tree == null || !tree.stump)
            return;
        tree.stump = false; // a dug-out hardwood never regrows (RegrowRules.CanRegrow)
        DestroyStumpObjects(index);
        if (growth.Remove(index)) // the sprout comes out with its stump, and the spot stays clear
        {
            felledSet.Add(index);
            RebuildTrees();
        }

        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null || inventory.AddToPlayer(FireManager.FirewoodId, 1) < 1)
            DropPile(WorldPosition(index), FireManager.FirewoodId, 1);
    }

    // Leaves a small felled-type pile on the ground (what didn't fit in the player's arms).
    public void DropPile(Vector3 at, string itemId, int count)
    {
        var pile = new WoodPileState { id = nextPileId++, kind = PileKind.Felled, position = at };
        pile.Add(itemId, count, IsWood(itemId) ? WoodMoisture.WetStamp : 0);
        piles.Add(pile);
        SpawnPile(pile);
    }

    // Takes away the stump object(s) standing at a spot (swallowed by the growing tree, dug out, or replaced by a new stump).
    void DestroyStumpObjects(int index)
    {
        for (int i = stumps.Count - 1; i >= 0; i--)
        {
            if (stumps[i] == null)
                stumps.RemoveAt(i);
            else if (stumps[i].TryGetComponent(out Stump marker) && marker.TreeIndex == index)
            {
                Destroy(stumps[i]);
                stumps.RemoveAt(i);
            }
        }
    }

    // radius: the trunk it was cut at (a sapling leaves a small stump); omitted, the tree's full trunk.
    void SpawnStump(int index, float radius = -1f)
    {
        if (radius < 0f)
            radius = TrunkRadius(index);
        var stump = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stump.name = "Stump";
        stump.AddComponent<Stump>().TreeIndex = index;
        // A true cylinder to look at and dig: the primitive's capsule is nearly a ball at this height and misses its rim.
        Mesh cylinder = stump.GetComponent<MeshFilter>().sharedMesh;
        Destroy(stump.GetComponent<Collider>());
        var stumpCollider = stump.AddComponent<MeshCollider>();
        stumpCollider.sharedMesh = cylinder;
        stumpCollider.convex = true;
        const float height = 0.45f;
        stump.transform.position = WorldPosition(index) + Vector3.up * (height / 2f - 0.05f);
        stump.transform.localScale = new Vector3(radius * 2.1f, height / 2f, radius * 2.1f);
        stump.transform.rotation = Quaternion.Euler(0f, originalTrees[index].rotation * Mathf.Rad2Deg, 0f);
        Material bark = BarkMaterial();
        if (bark != null)
            stump.GetComponent<MeshRenderer>().sharedMaterial = bark;
        UseStumpArtFrom(stump, radius, height, 0.05f, StumpArtFor(SpeciesOf(index)));
        stumps.Add(stump);
    }

    // Art Wave 4 (2026-11-16): Resources/Art/world_stump, authored for a 0.30 m trunk with its pivot at ground level and its
    // cut about 0.41 m up, is shown instead of the cylinder. It is widened with the trunk (a sapling's small stump, a big
    // hardwood's wide one) but keeps its height. The cylinder stays as the collider the Shovel digs at, its renderer hidden.
    internal const string StumpArtPath = "Art/world_stump";
    // Mike's species stumps (2026-12-06), each made to the same 0.30 m trunk with its pivot at the ground. A felled tree leaves
    // its own species' stump: a maple a maple stump, a tall hardwood (tulip poplar) a poplar stump, a beech a beech stump.
    // Oak, birch, sycamore and walnut trees (TreeSpeciesRules) leave theirs too.
    internal const string StumpArtMaple = "Art/world_stump_maple";
    internal const string StumpArtPoplar = "Art/world_stump_poplar";
    internal const string StumpArtBeech = "Art/world_stump_beech";

    internal const string StumpArtArtPrefix = "Art/world_stump_";

    internal static string StumpArtFor(TreeSpecies species)
    {
        switch (species)
        {
            case TreeSpecies.Maple: return StumpArtMaple;
            case TreeSpecies.Poplar: return StumpArtPoplar;
            case TreeSpecies.Beech: return StumpArtBeech;
            case TreeSpecies.Oak:
            case TreeSpecies.Birch:
            case TreeSpecies.Sycamore:
            case TreeSpecies.Walnut: return StumpArtArtPrefix + species.ToString().ToLowerInvariant();
            default: return StumpArtPath;
        }
    }
    internal const float StumpArtRadius = 0.30f;

    internal static void UseStumpArt(GameObject stump, float radius, float height, float sink) => UseStumpArtFrom(stump, radius, height, sink, StumpArtPath);

    internal static void UseStumpArtFrom(GameObject stump, float radius, float height, float sink, string artPath)
    {
        GameObject prefab = artPath != StumpArtPath ? Resources.Load<GameObject>(artPath) : null;
        if (prefab == null)
            prefab = Resources.Load<GameObject>(StumpArtPath);
        if (prefab == null)
            return;
        stump.GetComponent<MeshRenderer>().enabled = false;
        GameObject art = Instantiate(prefab, stump.transform, false);
        art.name = "Art";
        foreach (Collider c in art.GetComponentsInChildren<Collider>(true))
        {
            if (Application.isPlaying)
                Destroy(c);
            else
                DestroyImmediate(c);
        }
        // The cylinder's local units: radius*2.1 across, height/2 per unit up, centre (height/2 - sink) above the ground.
        Vector3 s = stump.transform.localScale;
        float widen = radius / StumpArtRadius;
        art.transform.localRotation = Quaternion.identity;
        art.transform.localScale = new Vector3(widen / s.x, 1f / s.y, widen / s.z);
        art.transform.localPosition = new Vector3(0f, -(height / 2f - sink) / s.y, 0f);
    }

    Material bark;

    // The trees' own bark, so stumps and logs match them.
    Material BarkMaterial()
    {
        if (bark != null)
            return bark;
        if (data == null || data.treePrototypes.Length == 0 || data.treePrototypes[0].prefab == null)
            return null;
        MeshRenderer renderer = data.treePrototypes[0].prefab.GetComponentInChildren<MeshRenderer>();
        bark = renderer != null && renderer.sharedMaterials.Length > 0 ? renderer.sharedMaterials[0] : null;
        return bark;
    }

    public void ResetWood()
    {
        felled.Clear();
        felledSet.Clear();
        growth.Clear();
        piles.Clear();
        hearthSettled.Clear();
        nextPileId = 1;
        snowLoadHours = stormAfterglow = 0f;
        bark = null;
        if (WorldLoaded)
            Apply();
    }

    public WoodSaveData CaptureState() => new WoodSaveData
    {
        felled = new List<FelledTree>(felled),
        piles = new List<WoodPileState>(piles),
        nextPileId = nextPileId,
        snowLoadHours = snowLoadHours,
        stormAfterglow = stormAfterglow,
    };

    // Runs after the World has loaded (GameManager.ContinueGame), so the terrain is updated straight away.
    public void RestoreState(WoodSaveData saved)
    {
        felled.Clear();
        felledSet.Clear();
        growth.Clear(); // worked out again from the stamps by the first tick (older saves have none: stamp 0)
        if (saved.felled != null)
        {
            foreach (FelledTree tree in saved.felled)
            {
                if (felledSet.Add(tree.index))
                    felled.Add(tree);
            }
        }
        piles.Clear();
        hearthSettled.Clear();
        if (saved.piles != null)
            piles.AddRange(saved.piles);
        nextPileId = Mathf.Max(1, saved.nextPileId);
        snowLoadHours = saved.snowLoadHours;
        stormAfterglow = saved.stormAfterglow;
        Apply();
        Restored?.Invoke();
    }

    string ISaveable.SaveFile => "world";
    string ISaveable.SaveKey => "wood";
    object ISaveable.CaptureState() => CaptureState();
    void ISaveable.RestoreState(string json) => RestoreState(JsonUtility.FromJson<WoodSaveData>(json));
}
