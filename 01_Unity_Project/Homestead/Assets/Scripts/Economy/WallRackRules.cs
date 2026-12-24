using System;
using System.Collections.Generic;

// The Wall Tool Rack (docs/superpowers/specs/2026-12-23-wall-tool-rack-design.md; Mike, 2026-12-23): a second, better rack (the branch Tool
// Rack stays), made from Mike's model. Carried and set up against a wall like the furniture (SetUpRules), and a small store: every Tool, the
// cordless tools, Battery Packs and a fitted Battery Charger. Each kind shows once, in a spot that suits it. Pure and engine-free.
public static class WallRackRules
{
    public const string ItemId = "wall_tool_rack";
    public const string Name = "Wall Tool Rack";
    public const int Capacity = 20;
    public const float WeightKg = 30f;
    public const long StoreCents = 18000;
    public static long SellCents => StoreCents * 2 / 5;

    // Its footprint (x across, z front to back) and height, as a set-up piece; a wall this close behind it pulls it back flat against it.
    public const float FootX = 2.4f, FootZ = 0.35f, Height = 1.9f;
    public const float WallSnapMetres = 0.3f;

    // The Craft tab recipe.
    public const string LumberId = "lumber", IronBarId = "iron_bar", NailsId = "nails_box";
    public const int Lumber = 6, IronBars = 2, Nails = 1;

    public enum Spot { Hook, Long, Holster, Shelf }

    // How many of each kind of spot the model has, in Spot order: hooks on the top rails, long-tool hooks on the right, the cordless holsters,
    // and the shelf (packs, the charger, and the pots, buckets and lights that sit rather than hang).
    public static readonly int[] SpotCounts = { 8, 4, 4, 6 };

    static readonly string[] LongTools =
        { "shovel", "iron_shovel", "hoe", "rake", "fishing_rod", "cane_pole", "bolt_action_rifle", "recurve_bow", "primitive_bow", "iron_pick_axe", "stone_pick_axe" };

    static readonly string[] ShelfTools =
        { "bucket", "sap_bucket", "cooking_pot", "clay_pot", "potash_kettle", "watering_can", "canteen", "lantern", "box_trap", "fish_trap", "tarp", "pouch" };

    public static bool IsBatteryThing(string itemId) =>
        itemId == CordlessRules.PackId || itemId == CordlessRules.EmptyPackId || itemId == CordlessRules.ChargerId;

    public static bool Holds(string itemId, bool isTool) => itemId != null && (isTool || IsBatteryThing(itemId));

    public static Spot SpotFor(string itemId, bool isTool)
    {
        if (IsBatteryThing(itemId) || Array.IndexOf(ShelfTools, itemId) >= 0)
            return Spot.Shelf;
        if (CordlessRules.IsCordless(itemId))
            return Spot.Holster;
        return Array.IndexOf(LongTools, itemId) >= 0 ? Spot.Long : Spot.Hook;
    }

    public static int Room(int total) => Math.Max(0, Capacity - total);

    // How far back to slide it when a wall stands this far behind its back edge: all the way, within reach; otherwise not at all.
    public static float SnapBack(float gap) => gap > 0f && gap <= WallSnapMetres ? gap : 0f;

    public struct Placed
    {
        public string itemId;
        public Spot spot;
        public int index;
    }

    // Where each kind shows, in the order given: the first free spot of its own type, else the first free hook. Kinds beyond the free spots are left out.
    public static List<Placed> Layout(IList<string> kindsInOrder, Func<string, bool> isTool)
    {
        var used = new int[SpotCounts.Length];
        var laid = new List<Placed>();
        var seen = new HashSet<string>();
        foreach (string id in kindsInOrder)
        {
            if (id == null || !seen.Add(id))
                continue;
            Spot want = SpotFor(id, isTool(id));
            Spot spot = used[(int)want] < SpotCounts[(int)want] ? want : Spot.Hook;
            if (used[(int)spot] >= SpotCounts[(int)spot])
                continue;
            laid.Add(new Placed { itemId = id, spot = spot, index = used[(int)spot]++ });
        }
        return laid;
    }

    public static string SpotName(Spot spot, int index) => $"Spot_{spot}_{index}";

    // The spots when the art has none (x across, y up from the floor, z out from the rack's face toward the wall): hand tools along the upper
    // rail, the long tools at the right end, the holsters and the shelf low down.
    public static void FallbackSpot(Spot spot, int i, out float x, out float y, out float z)
    {
        z = 0.02f;
        switch (spot)
        {
            case Spot.Long: x = 0.62f + i * 0.15f; y = 1.75f; return;
            case Spot.Holster: x = -1.0f + i * 0.25f; y = 0.95f; return;
            case Spot.Shelf: x = -1.05f + i * 0.2f; y = 0.42f; return;
            default: x = -1.05f + i * 0.21f; y = 1.5f; return;
        }
    }

    // --- Words ---

    public static string Prompt(int total) => $"{Name}  ({total}/{Capacity})";
    public static string HangPrompt(int n) => n == 1 ? "Hang it on the rack" : $"Hang {n} things on the rack";
    public const string Full = "The rack is full (20 things).";
    public const string ChargerFitPrompt = "Fit the Battery Charger to the rack";
    public const string ChargerFitted = "Fitted the Battery Charger - it charges the empty packs on the rack.";
    public static string Hung(int n) => n == 1 ? "Hung 1 thing on the rack." : $"Hung {n} things on the rack.";
}
