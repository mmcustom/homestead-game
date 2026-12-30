using System;

// Dirt (terrain digging, 2026-12-24; Mike: "when we dig out the dirt, we see it pile up next to our hole... it can be used as another resource for building
// up mounds and adding topsoil to garden beds", "digging should also dig up some rock or stone"). Dirt is a Material, 10 kg a load. Digging out a Root
// Cellar heaps its Dirt, and the Stone it turns up, on a Dirt Heap beside the hole; how much is worked out from the dig's progress, not the blows, so the
// iron Shovel's fewer blows, work efficiency or a save half way through give the same in the end. Pure and engine-free.
public static class DirtRules
{
    public const string DirtId = "dirt";
    public const long DirtCents = 100;   // about a dollar a load at the Trading Post; it buys none back
    public const float DirtKg = 10f;

    // --- Dirt that won't fit in the pack (playtest, 2026-12-29: dropped down in the hole, it stopped the Shovel as "something built") ---

    public const float SpillAhead = 0.8f;   // on undug ground it goes just in front, as before
    public const float SpillReach = 8f;     // otherwise on the nearest undug ground within this, a little back from the edge
    const float SpillBack = 1.5f;           // clear of the Shovel's 1.4 m brush, so the heap doesn't stop the hole being dug wider

    // Where Dirt the pack can't hold is heaped: just in front of the homesteader (facing yawDegrees, 0 = +z) if that ground isn't dug, else the nearest
    // undug ground round them (null if there is none within SpillReach). dug(x, z): whether the ground there has been dug down.
    public static (float x, float z)? SpillSpot(float px, float pz, float yawDegrees, Func<float, float, bool> dug)
    {
        double yaw = yawDegrees * Math.PI / 180.0;
        float ax = px + (float)Math.Sin(yaw) * SpillAhead, az = pz + (float)Math.Cos(yaw) * SpillAhead;
        if (!dug(ax, az))
            return (ax, az);
        for (float r = 1f; r <= SpillReach; r += 0.5f)
            for (int k = 0; k < 16; k++)
            {
                double a = yaw + k * Math.PI / 8.0;
                float dx = (float)Math.Sin(a), dz = (float)Math.Cos(a);
                if (dug(px + dx * r, pz + dz * r))
                    continue;
                float back = Math.Min(r + SpillBack, SpillReach);
                return dug(px + dx * back, pz + dz * back) ? (px + dx * r, pz + dz * r) : (px + dx * back, pz + dz * back);
            }
        return null;
    }

    // What a dig has given by a progress (0 to 1), of a full dig's fullDirt Dirt and fullStone Stone.
    public static int DirtUpTo(float progress, int fullDirt) => UpTo(progress, fullDirt);

    public static int StoneUpTo(float progress, int fullStone) => UpTo(progress, fullStone);

    static int UpTo(float progress, int full) => (int)Math.Floor(Math.Max(0f, Math.Min(1f, progress)) * full + 1e-4);

    // What one blow gives, from the dig's progress before it to the progress after.
    public static (int dirt, int stone) YieldBetween(float before, float after, int fullDirt, int fullStone) =>
        (DirtUpTo(after, fullDirt) - DirtUpTo(before, fullDirt), StoneUpTo(after, fullStone) - StoneUpTo(before, fullStone));

    // How big a heap is drawn for what is on it: from 0.3 for a single load up to 1 (its full size) for a whole cellar's 60 Dirt and 10 Stone.
    public const int FullHeap = 70;

    public static float HeapScale(int dirt, int stone)
    {
        int load = Math.Max(0, dirt) + Math.Max(0, stone);
        if (load <= 0)
            return 0f;
        float t = (float)Math.Pow(Math.Min(1f, load / (float)FullHeap), 1.0 / 3.0);
        return 0.3f + 0.7f * t;
    }

    // --- Dirt from plain open ground (Mike: "do both") ---

    public const int GroundBlowsPerDirt = 4;      // the stone Shovel's blows for one Dirt (the iron Shovel's factor applies, as on every dig)
    public const int StoneOneIn = 8;              // about one Dirt in eight turns up a Stone with it

    // Free Shovel digging (2026-12-27): why the ground can't be dug down or heaped up here, and what heaping needs.
    public const string TooCloseToTree = "too close to the tree";
    public const string NearWater = "too near the water";
    public const string UnderBuilding = "can't dig under something built";
    public const string AtTheLimitDown = "as deep as you can dig here";
    public const string AtTheLimitUp = "as high as you can heap it here";
    public const string NeedsDirt = "needs Dirt: dig some up with the Shovel";
    public const string OnTrenchLine = "can't dig on the trench line";
    public const float PileClearMetres = 1.5f;    // not right up against anything built or piled

    // Whether the Shovel's aim point is open ground to dig Dirt from: the terrain itself, not a bank or the water (Clay and Sand are dug there), nothing
    // built or piled within PileClearMetres, and not in a dug cellar's hole.
    public static bool IsOpenGround(bool hitTerrain, bool bankOrWater, float nearestPileMetres, bool insideCut) =>
        hitTerrain && !bankOrWater && nearestPileMetres >= PileClearMetres && !insideCut;

    // Whether the dirtCount-th Dirt dug from open ground comes with a Stone: one in StoneOneIn, spread by a hash of the count and a seed, so it is the
    // same every time for the same numbers (tests) and never falls in a fixed rhythm.
    public static bool StoneWith(int dirtCount, int seed)
    {
        unchecked
        {
            uint h = (uint)dirtCount * 2654435761u ^ (uint)seed * 2246822519u;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            h *= 3266489917u;
            h ^= h >> 16;
            return h % StoneOneIn == 0;
        }
    }

    // The heap's E: the Stone comes off first (it is lighter), then the Dirt.
    public static string TakeOrder(int stone, int dirt)
    {
        if (stone > 0)
            return dirt > 0 ? $"Take the Stone ({stone}), then the Dirt ({dirt})" : $"Take the Stone ({stone})";
        return dirt > 0 ? $"Take the Dirt ({dirt})" : null;
    }
}
