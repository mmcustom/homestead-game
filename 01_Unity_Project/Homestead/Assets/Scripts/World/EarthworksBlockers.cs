using System;
using System.Collections.Generic;
using UnityEngine;

// Free Shovel digging (2026-12-27): where the ground may not be dug down or heaped up, and why (DirtRules' words). Why answers for the Shovel's aim:
// the whole brush (the height point and its neighbours, 1.4 m round) must be clear of anything built, 2 m clear of a tree's trunk and 1 m clear of
// water. Protected answers for each point a dig would actually move, the slump of a deep hole included (Earthworks.ProtectedAt), so nothing built,
// no tree and no water's edge is ever lifted or sunk.
public static class EarthworksBlockers
{
    const float BrushReach = 1.4f;      // the height point's neighbours, 0.94 m and 1.33 m away
    const float PointReach = 0.5f;      // round one point that moves
    const float TreePointClear = 1f;    // a moving point this near a trunk would sink or lift the tree

    // Replaceable for tests: the world positions of a terrain's trees.
    public static Func<Terrain, List<Vector3>> TreesOf = TerrainTrees;

    // Why the Shovel can't dig or heap at `world` (null when it can). terrain: the ground's own (Terrain.activeTerrain when null).
    public static string Why(Vector3 world, Terrain terrain = null)
    {
        Terrain t = terrain != null ? terrain : Terrain.activeTerrain;
        Vector3 centre = BrushCentre(world, t);
        if (t != null && TreeWithin(t, centre, EarthworksRules.TreeClear))
            return DirtRules.TooCloseToTree;
        if (WaterWithin(centre, EarthworksRules.WaterClear))
            return DirtRules.NearWater;
        if (BuiltWithin(centre, BrushReach) || GroundCuts.Covers(centre))
            return DirtRules.UnderBuilding;
        return null;
    }

    // Why a dig may not move the ground at `world` (null when it may).
    public static string Protected(Vector3 world)
    {
        Terrain t = Terrain.activeTerrain;
        if (t != null && TreeWithin(t, world, TreePointClear))
            return DirtRules.TooCloseToTree;
        if (WaterWithin(world, PointReach))
            return DirtRules.NearWater;
        if (BuiltWithin(world, PointReach) || GroundCuts.Covers(world))
            return DirtRules.UnderBuilding;
        return null;
    }

    // The height point the aim falls on, in the world: the aim itself with no terrain or Earthworks.
    static Vector3 BrushCentre(Vector3 world, Terrain t)
    {
        if (t == null || t.terrainData == null)
            return world;
        TerrainData data = t.terrainData;
        int res = data.heightmapResolution;
        Vector3 local = world - t.transform.position;
        float sx = data.size.x / (res - 1), sz = data.size.z / (res - 1);
        float x = Mathf.Round(local.x / sx) * sx, z = Mathf.Round(local.z / sz) * sz;
        return new Vector3(t.transform.position.x + x, world.y, t.transform.position.z + z);
    }

    static bool BuiltWithin(Vector3 at, float radius)
    {
        Physics.SyncTransforms();
        foreach (Collider c in Physics.OverlapSphere(at, radius, ~0, QueryTriggerInteraction.Collide))
        {
            if (c is TerrainCollider)
                continue;
            if (c.GetComponentInParent<WoodPile>() != null || c.GetComponentInParent<PlacedStructure>() != null)
                return true;
        }
        return false;
    }

    static bool WaterWithin(Vector3 at, float radius)
    {
        int water = LayerMask.NameToLayer("Water");
        if (water < 0)
            return false;
        Physics.SyncTransforms();
        // The water's surface lies below the bank: reach down for it too.
        return Physics.CheckCapsule(at + Vector3.up * 1f, at + Vector3.down * 3f, radius, 1 << water, QueryTriggerInteraction.Collide);
    }

    // --- Trees: the terrain's tree instances, kept in 4 m cells and rebuilt when a tree is felled or grows back ---

    const float Cell = 4f;
    static Terrain cachedFor;
    static int cachedCount = -1;
    static readonly Dictionary<(int, int), List<Vector3>> cells = new Dictionary<(int, int), List<Vector3>>();

    static bool TreeWithin(Terrain t, Vector3 at, float radius)
    {
        if (TreesOf != (Func<Terrain, List<Vector3>>)TerrainTrees)
        {
            // A test's own list: checked whole.
            foreach (Vector3 p in TreesOf(t))
                if (Flat(p, at) <= radius * radius)
                    return true;
            return false;
        }
        TerrainData data = t.terrainData;
        if (data == null)
            return false;
        if (cachedFor != t || cachedCount != data.treeInstanceCount)
        {
            cells.Clear();
            foreach (Vector3 p in TerrainTrees(t))
            {
                var key = (Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell));
                if (!cells.TryGetValue(key, out List<Vector3> list))
                    cells[key] = list = new List<Vector3>();
                list.Add(p);
            }
            cachedFor = t;
            cachedCount = data.treeInstanceCount;
        }
        int cx = Mathf.FloorToInt(at.x / Cell), cz = Mathf.FloorToInt(at.z / Cell);
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
                if (cells.TryGetValue((cx + dx, cz + dz), out List<Vector3> list))
                    foreach (Vector3 p in list)
                        if (Flat(p, at) <= radius * radius)
                            return true;
        return false;
    }

    static float Flat(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return dx * dx + dz * dz;
    }

    static List<Vector3> TerrainTrees(Terrain t)
    {
        var list = new List<Vector3>();
        TerrainData data = t != null ? t.terrainData : null;
        if (data == null)
            return list;
        Vector3 corner = t.transform.position, size = data.size;
        foreach (TreeInstance tree in data.treeInstances)
            list.Add(corner + Vector3.Scale(tree.position, size));
        return list;
    }
}
