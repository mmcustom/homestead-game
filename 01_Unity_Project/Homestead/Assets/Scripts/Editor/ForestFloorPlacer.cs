using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Homestead > Dress the Woods (slice F1, ForestFloorRules has the numbers): the forest floor from the NatureManufacture Forest Environment pack.
//   Ground cover: puts a ForestFloor on the property's terrain with the pack's terrain-ready ferns, grasses, ivy, lily of the valley and small plants;
//   it grows them when the world loads (RuntimeTerrain's copy), so the TerrainData asset is not changed.
//   Clutter: places logs, branches, stumps, old roots, fallen boughs, leafy rocks and pebbles, leaf and moss patches and black cherry bushes under a
//   "Forest Floor" object, as prefab instances: in the woods (by the number of trees near), off paths (the dirt and gravel painting), water and steep
//   ground, clear of the trees and of anything the player uses. Small pieces lose their colliders so there is nothing to trip on.
//   Deterministic (fixed seed) and rerunnable: running it again replaces the previous set. Needs the pack imported (Assets/NatureManufacture Assets).
public static class ForestFloorPlacer
{
    const string RootName = "Forest Floor";
    internal const string Pack = "Assets/NatureManufacture Assets/Forest Environment Dynamic Nature/";
    const int Seed = 20261129;

    class Kind
    {
        public string name;
        public string folder;
        public string[] prefabs;
        public int count;
        public float spacing, woodedMin, woodedMax, align, sink;
        public readonly List<GameObject> loaded = new List<GameObject>();
    }

    static readonly Kind[] Kinds =
    {
        new Kind { name = "Logs and branches", folder = "Stumps Roots and Branches", count = 140, spacing = 5f, woodedMin = 0.3f, woodedMax = 1f, align = 1f, sink = 0.03f,
            prefabs = new[] { "prefab_dead_log_01", "prefab_dead_log_02", "prefab_dead_log_03", "prefab_dead_log_04", "prefab_dead_log_01_Leaves", "prefab_dead_log_03_Leaves",
                              "prefab_dead_log_04_Leaves", "prefab_dead_log_01_Moss", "prefab_dead_log_02_Moss", "prefab_dead_log_03_Moss",
                              "prefab_beech_forest_branch_01_1", "prefab_beech_forest_branch_01_2", "prefab_beech_forest_branch_01_3", "prefab_beech_forest_branch_01_4" } },
        new Kind { name = "Stumps", folder = "Stumps Roots and Branches", count = 45, spacing = 12f, woodedMin = 0.4f, woodedMax = 1f, align = 0.3f, sink = 0.08f,
            prefabs = new[] { "prefab_beech_forest_stump_01_1", "prefab_beech_forest_stump_01_3", "prefab_Beech_forest_stump_02_01", "prefab_Beech_forest_stump_02_03",
                              "prefab_beech_forest_stump_01_1_Leaves", "prefab_beech_forest_stump_01_1_Moss" } },
        new Kind { name = "Old roots", folder = "Stumps Roots and Branches", count = 30, spacing = 15f, woodedMin = 0.5f, woodedMax = 1f, align = 0.8f, sink = 0.1f,
            prefabs = new[] { "prefab_beech_old_roots_01", "prefab_beech_old_roots_02", "prefab_beech_old_roots_01_Leaves", "prefab_beech_old_roots_02_Moss" } },
        new Kind { name = "Fallen boughs", folder = "Stumps Roots and Branches", count = 25, spacing = 20f, woodedMin = 0.4f, woodedMax = 1f, align = 0.9f, sink = 0.05f,
            prefabs = new[] { "prefab_beech_dry_bough_01_NoLeaves", "prefab_beech_dry_bough_02" } },
        new Kind { name = "Rocks", folder = "Rocks", count = 60, spacing = 10f, woodedMin = 0.3f, woodedMax = 1f, align = 0.5f, sink = 0.1f,
            prefabs = new[] { "prefab_beech_forest_stones_01_1", "prefab_beech_forest_stones_01_3", "prefab_beech_forest_stones_01_6", "prefab_beech_forest_stones_01_8",
                              "prefab_beech_forest_stones_01_9", "prefab_beech_forest_stones_01_1_Leaves", "prefab_beech_forest_stones_01_4_Leaves",
                              "prefab_beech_forest_stones_01_7_Leaves", "prefab_beech_forest_stones_01_10_Leaves" } },
        new Kind { name = "Pebbles", folder = "Rocks", count = 100, spacing = 3f, woodedMin = 0.25f, woodedMax = 1f, align = 0.8f, sink = 0.03f,
            prefabs = new[] { "prefab_beech_forest_stones_01_11", "prefab_beech_forest_stones_01_12", "prefab_beech_forest_stones_01_13", "prefab_beech_forest_stones_01_14" } },
        new Kind { name = "Leaves and moss", folder = "Details", count = 180, spacing = 4f, woodedMin = 0.35f, woodedMax = 1f, align = 1f, sink = 0.01f,
            prefabs = new[] { "prefab_detail_leaves_01", "prefab_detail_leaves_02", "prefab_detail_leaves_03", "prefab_detail_moss_01_1", "prefab_detail_moss_01_2",
                              "prefab_detail_branches_01", "prefab_detail_branches_02" } },
        new Kind { name = "Black cherry", folder = "Bushes", count = 50, spacing = 9f, woodedMin = 0.15f, woodedMax = 0.65f, align = 0f, sink = 0.05f,
            prefabs = new[] { "Prefab_Forest_black_cherry_00", "Prefab_Forest_black_cherry_01", "Prefab_Forest_black_cherry_02", "Prefab_Forest_black_cherry_03",
                              "Prefab_Forest_black_cherry_04", "Prefab_Forest_black_cherry_05" } },
    };

    // The ground-cover mix (Mike, 2026-11-30, once the magenta leaves were fixed by listing the packs' diffusion profiles in HDRP's settings):
    // NatureManufacture ferns, grasses, ivy, lily of the valley and leafy plants, plus heather and dry grass from Unity's HDRP terrain sample.
    static readonly (string prefab, ForestFloorRules.Cover cover)[] Covers =
    {
        ("prefab_Unity_Terrain_fern_01_1", ForestFloorRules.Cover.Fern), ("prefab_Unity_Terrain_fern_01_2", ForestFloorRules.Cover.Fern),
        ("prefab_Unity_Terrain_fern_01_3", ForestFloorRules.Cover.Fern), ("prefab_Unity_Terrain_fern_01_4", ForestFloorRules.Cover.Fern),
        ("prefab_Unity_Terrain_grass_01_1", ForestFloorRules.Cover.Grass), ("prefab_Unity_Terrain_grass_01_3", ForestFloorRules.Cover.Grass),
        ("prefab_Unity_Terrain_grass_02_1", ForestFloorRules.Cover.Grass), ("prefab_Unity_Terrain_grass_02_3", ForestFloorRules.Cover.Grass),
        ("prefab_Unity_Terrain_grass_03_1", ForestFloorRules.Cover.Grass), ("prefab_Unity_Terrain_grass_03_2", ForestFloorRules.Cover.Grass),
        ("prefab_Unity_Terrain_ivy_01_1", ForestFloorRules.Cover.Ivy), ("prefab_Unity_Terrain_ivy_01_2", ForestFloorRules.Cover.Ivy),
        ("prefab_Unity_Terrain_ivy_01_3", ForestFloorRules.Cover.Ivy),
        ("prefab_Unity_Terrain_lily_valley_01_1", ForestFloorRules.Cover.Lily), ("prefab_Unity_Terrain_lily_valley_01_2", ForestFloorRules.Cover.Lily),
        ("prefab_Unity_Terrain_lily_valley_01_3", ForestFloorRules.Cover.Lily),
        ("prefab_Unity_Terrain_plant_01_1", ForestFloorRules.Cover.Plant), ("prefab_Unity_Terrain_plant_02_1", ForestFloorRules.Cover.Plant),
        ("prefab_Unity_Terrain_plant_03_1", ForestFloorRules.Cover.Plant),
        ("sample:Heather_A", ForestFloorRules.Cover.Heather), ("sample:Heather_B", ForestFloorRules.Cover.Heather),
        ("sample:GrassDry_A", ForestFloorRules.Cover.DryGrass), ("sample:GrassDry_B", ForestFloorRules.Cover.DryGrass),
        ("sample:GrassDry_C", ForestFloorRules.Cover.DryGrass), ("sample:GrassDry_D", ForestFloorRules.Cover.DryGrass),
    };
    const string SampleDetails = "Assets/TerrainDemoScene_HDRP/Prefabs/Details/";

    internal static GameObject Load(string folder, string name)
    {
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Prefab", new[] { Pack + folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == name)
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        return null;
    }

    [MenuItem("Homestead/Dress the Woods")]
    public static void Place() => Place(out _);

    public static void Place(out string report)
    {
        report = null;
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null || !AssetDatabase.IsValidFolder("Assets/NatureManufacture Assets"))
        {
            report = "[ForestFloorPlacer] Needs the property terrain in the open scene and the NatureManufacture Forest Environment pack.";
            Debug.LogError(report);
            return;
        }

        GameObject old = GameObject.Find(RootName);
        if (old != null)
            Undo.DestroyObjectImmediate(old);
        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Dress the Woods");

        // The ground cover, grown at load by ForestFloor.
        var covers = new List<ForestFloor.CoverPrefab>();
        int missing = 0;
        foreach (var (name, cover) in Covers)
        {
            GameObject prefab = name.StartsWith("sample:")
                ? AssetDatabase.LoadAssetAtPath<GameObject>(SampleDetails + name.Substring(7) + ".prefab")
                : Load("Foliage and Grass", name);
            if (prefab == null) { missing++; continue; }
            covers.Add(new ForestFloor.CoverPrefab { prefab = prefab, cover = cover });
        }
        ForestFloor floor = terrain.GetComponent<ForestFloor>();
        if (floor == null)
            floor = Undo.AddComponent<ForestFloor>(terrain.gameObject);
        Undo.RecordObject(floor, "Dress the Woods");
        floor.Configure(covers.ToArray(), root.transform);
        EditorUtility.SetDirty(floor);

        // The clutter.
        TerrainData data = terrain.terrainData;
        Vector3 origin = terrain.transform.position, size = data.size;
        var trees = new List<Vector3>();
        foreach (TreeInstance t in data.treeInstances)
            trees.Add(origin + Vector3.Scale(t.position, size));
        var treeGrid = new Dictionary<Vector2Int, List<Vector3>>();
        foreach (Vector3 t in trees)
        {
            var key = new Vector2Int(Mathf.FloorToInt(t.x / 8f), Mathf.FloorToInt(t.z / 8f));
            if (!treeGrid.TryGetValue(key, out List<Vector3> list))
                treeGrid[key] = list = new List<Vector3>();
            list.Add(t);
        }
        int ares = data.alphamapResolution;
        float[,,] alpha = data.GetAlphamaps(0, 0, ares, ares);
        int layers = alpha.GetLength(2);
        Physics.SyncTransforms();

        var random = new System.Random(Seed);
        var placedAll = new List<Vector3>();
        var counts = new List<string>();
        foreach (Kind kind in Kinds)
        {
            kind.loaded.Clear();
            foreach (string name in kind.prefabs)
            {
                GameObject prefab = Load(kind.folder, name);
                if (prefab != null) kind.loaded.Add(prefab); else missing++;
            }
            if (kind.loaded.Count == 0)
                continue;
            var group = new GameObject(kind.name);
            group.transform.SetParent(root.transform, false);
            var placed = new List<Vector3>();
            for (int attempt = 0; attempt < kind.count * 60 && placed.Count < kind.count; attempt++)
            {
                // Start beside a random tree so it lands in the woods.
                Vector3 tree = trees[random.Next(trees.Count)];
                float angle = (float)(random.NextDouble() * Mathf.PI * 2.0);
                float distance = 2f + (float)random.NextDouble() * 6f;
                Vector3 p = tree + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                float u = (p.x - origin.x) / size.x, v = (p.z - origin.z) / size.z;
                if (u < 0.05f || u > 0.95f || v < 0.05f || v > 0.95f)
                    continue;
                if (data.GetSteepness(u, v) > ForestFloorRules.MaxClutterSlope)
                    continue;
                int ax = Mathf.Min(ares - 1, (int)(u * ares)), ay = Mathf.Min(ares - 1, (int)(v * ares));
                float path = (layers > 1 ? alpha[ay, ax, 1] : 0f) + (layers > 2 ? alpha[ay, ax, 2] : 0f);
                if (path > ForestFloorRules.PathWeight)
                    continue;
                int near = 0;
                bool tooClose = false;
                var cell = new Vector2Int(Mathf.FloorToInt(p.x / 8f), Mathf.FloorToInt(p.z / 8f));
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        if (treeGrid.TryGetValue(cell + new Vector2Int(dx, dy), out List<Vector3> list))
                            foreach (Vector3 t in list)
                            {
                                float d = Vector2.Distance(new Vector2(t.x, t.z), new Vector2(p.x, p.z));
                                if (d < ForestFloorRules.TreeReachMetres) near++;
                                if (d < ForestFloorRules.ClearOfTreesMetres) tooClose = true;
                            }
                float wooded = ForestFloorRules.Woodedness(near);
                if (tooClose || wooded < kind.woodedMin || wooded > kind.woodedMax)
                    continue;
                p.y = origin.y + data.GetInterpolatedHeight(u, v);
                if (Physics.Raycast(p + Vector3.up * 5f, Vector3.down, out RaycastHit water, 10f, ~0, QueryTriggerInteraction.Collide) &&
                    water.collider.GetComponentInParent<WaterSource>() != null)
                    continue;
                if (Physics.CheckSphere(p, 3f, 1 << LayerMask.NameToLayer("Water"), QueryTriggerInteraction.Collide))
                    continue;
                bool blocked = false;
                foreach (Collider c in Physics.OverlapSphere(p + Vector3.up * 0.5f, ForestFloorRules.ClearOfThingsMetres, ~0, QueryTriggerInteraction.Collide))
                    if (!(c is TerrainCollider) && !c.transform.IsChildOf(root.transform))
                    {
                        blocked = true;
                        break;
                    }
                if (blocked)
                    continue;
                bool crowded = false;
                foreach (Vector3 other in placed)
                    if ((other - p).sqrMagnitude < kind.spacing * kind.spacing) { crowded = true; break; }
                foreach (Vector3 other in placedAll)
                    if ((other - p).sqrMagnitude < 1.2f * 1.2f) { crowded = true; break; }
                if (crowded)
                    continue;

                GameObject prefab = kind.loaded[random.Next(kind.loaded.Count)];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group.transform);
                Vector3 normal = data.GetInterpolatedNormal(u, v);
                Quaternion tilt = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, normal), kind.align);
                go.transform.SetPositionAndRotation(p - Vector3.up * kind.sink, tilt * Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f));
                float scale = 0.85f + (float)random.NextDouble() * 0.3f;
                go.transform.localScale = Vector3.one * scale;
                Bounds b = BoundsOf(go);
                if (Mathf.Max(b.size.x, b.size.z) < ForestFloorRules.SmallClutterMetres || b.size.y < 0.3f)
                    foreach (Collider c in go.GetComponentsInChildren<Collider>())
                        Object.DestroyImmediate(c);
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
                placed.Add(p);
                placedAll.Add(p);
                Physics.SyncTransforms();
            }
            counts.Add($"{kind.name} {placed.Count}");
        }

        EditorSceneManager.MarkSceneDirty(root.scene);
        report = $"[ForestFloorPlacer] {covers.Count} ground-cover kinds; clutter: {string.Join(", ", counts)}" + (missing > 0 ? $"; {missing} pack prefabs not found" : "");
        Debug.Log(report);
    }

    static Bounds BoundsOf(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0)
            return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs)
            b.Encapsulate(r.bounds);
        return b;
    }
}
