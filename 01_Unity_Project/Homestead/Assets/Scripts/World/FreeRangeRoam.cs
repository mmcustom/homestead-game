using System;
using System.Collections.Generic;
using UnityEngine;

// Free range (FR1, shared by every animal that free-ranges): picks spots on open ground within range of home for the drawn animals to walk to.
// Spots keep off water, clear of buildings, and on home's side of every closed fence ring (a fence is a wall to them). Wattle-hoppers (goats)
// only count deer-fence rings. If no spot is found the animal stays at home: never stuck.
public static class FreeRangeRoam
{
    const int Tries = 12;
    const float BuildingClear = 1.5f, BigBuildingClear = 5f;
    const float RingCacheSeconds = 5f;

    static float ringsAt = -100f;
    static List<FenceRules.Segment> allRings, deerRings, solidSegments, tallSegments;

    public static Vector3 Spot(Vector3 home, float range, Func<Vector3, bool> allowed)
    {
        for (int i = 0; i < Tries; i++)
        {
            FreeRangeRules.SpotAround(home.x, home.z, range, UnityEngine.Random.value, UnityEngine.Random.value, out float x, out float z);
            var p = new Vector3(x, 0f, z);
            p.y = Ground(p);
            if (allowed == null || allowed(p))
                return p;
        }
        return home;
    }

    public static bool OpenGround(Vector3 p, Vector3 home, bool hopsWattle)
    {
        if (Animal.IsOverWater(p, out _))
            return false;
        if (GroundCuts.Covers(p))
            return false; // a dug site's pit and dirt ring, or a cellar's (terrain digging, 2026-12-24)
        WoodManager wood = WoodManager.Instance;
        if (wood == null)
            return true;
        foreach (WoodPileState pile in wood.Piles)
        {
            if (!pile.IsBuilt || pile.kind == PileKind.GardenBed)
                continue; // beds are where the trouble is: animals may walk to them
            float clear = Big(pile.kind) ? BigBuildingClear : BuildingClear;
            float dx = pile.position.x - p.x, dz = pile.position.z - p.z;
            if (dx * dx + dz * dz < clear * clear)
                return false;
        }
        List<FenceRules.Segment> rings = Rings(wood, hopsWattle);
        if (rings.Count == 0)
            return true;
        return FenceRules.Inside(rings, new FenceRules.Point(p.x, p.z)) == FenceRules.Inside(rings, new FenceRules.Point(home.x, home.z));
    }

    // Whether an animal can walk straight from one point to another without going through a fence panel or gate (playtest 2026-12-23: hens
    // walked through a wattle garden). Split rail keeps nothing out; a wattle-hopper (goat) only minds deer fence and gates.
    public static bool ClearPath(Vector3 from, Vector3 to, bool hopsWattle)
    {
        WoodManager wood = WoodManager.Instance;
        if (wood == null)
            return true;
        Rings(wood, hopsWattle); // refreshes the cached segments with the rings
        return !FenceRules.PathCrosses(hopsWattle ? tallSegments : solidSegments, new FenceRules.Point(from.x, from.z), new FenceRules.Point(to.x, to.z));
    }

    static bool Big(PileKind kind) =>
        kind == PileKind.Cabin || kind == PileKind.ModularCabin || kind == PileKind.CabinBlueprintSite || kind == PileKind.Kitchen ||
        kind == PileKind.PoleBarnSmall || kind == PileKind.PoleBarnMedium || kind == PileKind.PoleBarnLarge;

    // The closed fence rings, worked out again every few seconds (fences change rarely; spots are picked often).
    static List<FenceRules.Segment> Rings(WoodManager wood, bool deerOnly)
    {
        if (allRings == null || Time.time - ringsAt > RingCacheSeconds)
        {
            ringsAt = Time.time;
            var all = new List<FenceRules.Segment>(wood.FenceSegments());
            var tall = all.FindAll(s => FenceRules.DeerProof(s.type));
            solidSegments = all.FindAll(s => s.type != FenceRules.Type.SplitRail);
            tallSegments = tall;
            // A pen fenced against a building's walls is closed by them (Mike, 2026-12-23).
            List<FenceRules.Wall> walls = wood.StructureWalls();
            allRings = FenceRules.Rings(FenceRules.WithWalls(all, walls));
            deerRings = FenceRules.Rings(FenceRules.WithWalls(tall, walls));
        }
        return deerOnly ? deerRings : allRings;
    }

    public static float Ground(Vector3 at)
    {
        Terrain terrain = Terrain.activeTerrain;
        return terrain != null ? terrain.SampleHeight(at) + terrain.transform.position.y : at.y;
    }
}
