using System.Collections.Generic;
using UnityEngine;

// Mike, 2026-12-23 (AnimalSupplyRules): where the coop, goat shed and rabbitry get their feed and water. Feed and Hay: the pack first, then the Pole
// Barns within reach of the building, nearest first (WoodManager.TakeFromBarns, as builds do). Water: what is carried (worst first, as pouring always
// has), then Water and Rain Barrels and wells within reach, nearest first. Each fill notes where it drew from, so one message can say so.
public static class LivestockSupply
{
    static InventoryManager Inventory => InventoryManager.Instance;
    static WoodManager Wood => WoodManager.Instance;

    static readonly List<string> sources = new List<string>();

    // Where the fills since the last Begin drew from, beyond the pack (the barn, the barrel, the well), in the order first used.
    public static IList<string> Sources => sources;
    public static void Begin() => sources.Clear();

    static void Note(string from)
    {
        if (!sources.Contains(from))
            sources.Add(from);
    }

    static bool Reaches(Vector3 from, Vector3 at) => AnimalSupplyRules.InReach(from.x - at.x, from.z - at.z);

    // --- Feed and Hay ---

    public static int HaveItem(string itemId, Vector3 at)
    {
        int pack = Inventory != null ? Inventory.Player.Count(itemId) : 0;
        return pack + (Wood != null ? Wood.BarnStock(at, itemId) : 0);
    }

    // One of an item (a bag or a bale): from the pack, else the nearest barn within reach. False when there is none.
    public static bool TakeItem(string itemId, Vector3 at)
    {
        if (Inventory != null && Inventory.Player.Count(itemId) > 0)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.SilenceNextRemoval();
            return Inventory.RemoveFromPlayer(itemId, 1) > 0;
        }
        if (Wood == null)
            return false;
        int got = 0;
        foreach (WoodStack batch in Wood.TakeFromBarns(at, itemId, 1))
            got += batch.count;
        if (got > 0)
            Note(AnimalSupplyRules.FromBarn);
        return got > 0;
    }

    // --- Water ---

    static int Carried()
    {
        int n = 0;
        if (Inventory != null)
            foreach (string id in PotashRules.WaterWorstFirst)
                n += Inventory.Player.Count(id);
        return n;
    }

    static int BarrelLitres(WoodPileState barrel)
    {
        int n = 0;
        foreach (string id in PotashRules.WaterWorstFirst)
            n += barrel.Count(id);
        return n;
    }

    // The barrels and wells within reach that hold water, nearest first.
    static List<WoodPileState> WaterSources(Vector3 at)
    {
        var list = new List<WoodPileState>();
        if (Wood == null)
            return list;
        foreach (WoodPileState pile in Wood.Piles)
        {
            if (pile == null || !Reaches(pile.position, at))
                continue;
            if (pile.IsWaterBarrel && BarrelLitres(pile) > 0 || pile.kind == PileKind.Well && pile.litres > 0)
                list.Add(pile);
        }
        list.Sort((a, b) => Flat(a.position, at).CompareTo(Flat(b.position, at)));
        return list;
    }

    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    public static int WaterHave(Vector3 at)
    {
        int n = Carried();
        foreach (WoodPileState source in WaterSources(at))
            n += source.IsWaterBarrel ? BarrelLitres(source) : source.litres;
        return n;
    }

    // Up to litres of water: carried first (worst first), then the barrels and wells within reach, nearest first. Returns the litres taken.
    public static int TakeWater(int litres, Vector3 at)
    {
        if (litres <= 0)
            return 0;
        int taken = 0;
        if (Inventory != null)
            foreach (string id in PotashRules.WaterWorstFirst)
            {
                if (taken >= litres)
                    break;
                int n = Mathf.Min(litres - taken, Inventory.Player.Count(id));
                if (n > 0)
                    taken += Inventory.RemoveFromPlayer(id, n);
            }
        if (taken >= litres)
            return taken;
        foreach (WoodPileState source in WaterSources(at))
        {
            if (taken >= litres)
                break;
            int before = taken;
            if (source.IsWaterBarrel)
            {
                foreach (string id in PotashRules.WaterWorstFirst)
                {
                    int n = Mathf.Min(litres - taken, source.Count(id));
                    if (n <= 0)
                        continue;
                    foreach (WoodStack batch in source.Take(id, n))
                        taken += batch.count;
                }
                if (taken > before)
                    Note(AnimalSupplyRules.FromBarrel);
            }
            else
            {
                int n = Mathf.Min(litres - taken, source.litres);
                source.litres -= n;
                taken += n;
                if (n > 0)
                    Note(AnimalSupplyRules.FromWell);
            }
            if (taken > before && Wood != null)
                Wood.NotifyChanged(source);
        }
        return taken;
    }
}
