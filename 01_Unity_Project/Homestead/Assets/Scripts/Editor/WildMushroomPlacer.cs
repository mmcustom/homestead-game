using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Forest F3 (Forest_Environment.md): scatters single wild mushrooms (WildMushroom) through the woods of the World scene, under a
// "Wild Mushrooms" object, with stable ids (1000s Honey, 2000s Beech, 3000s Russula, 4000s Milk Cap) and a fixed seed, so a rerun puts
// them back in the same places with the same ids. Each is a small clump of the NatureManufacture pack's models with a box to look at:
//   Honey Mushrooms  beside the stumps and old roots that Homestead > Dress the Woods laid down.
//   Beech Mushrooms  at the foot of full-grown beech (BeechRules).
//   Russula, Milk Cap on the woods floor a few metres from a tree.
// Never on a path, in water, on a steep slope or within reach of anything the player uses.
public static class WildMushroomPlacer
{
    const string RootName = "Wild Mushrooms";
    const string Folder = "Mushrooms/Prefabs";
    const int Seed = 30113;

    static readonly (MushroomRules.Kind kind, int count, string[] prefabs, int clump, float scale)[] Kinds =
    {
        (MushroomRules.Kind.Honey, 30, new[] { "prefab_Mushroom_Armillaria_01", "prefab_Mushroom_Armillaria_02" }, 3, 2.1f),
        (MushroomRules.Kind.Beech, 24, new[] { "prefab_Beech_mushroom_01", "prefab_Beech_mushroom_02A", "prefab_Beech_mushroom_03B" }, 2, 1f),
        (MushroomRules.Kind.Russula, 36, new[] { "prefab_Mushroom_Russula_01", "prefab_Mushroom_Russula_02" }, 2, 1.2f),
        (MushroomRules.Kind.MilkCap, 36, new[] { "prefab_Mushroom_Lactarius_01", "prefab_Mushroom_Lactarius_02", "prefab_Mushroom_Lactarius_03" }, 2, 1.2f),
    };

    [MenuItem("Homestead/Place Wild Mushrooms")]
    public static void Place() => Place(out _);

    public static void Place(out string report)
    {
        report = null;
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null || !AssetDatabase.IsValidFolder("Assets/NatureManufacture Assets"))
        {
            report = "[WildMushroomPlacer] Needs the property terrain in the open scene and the NatureManufacture Forest Environment pack.";
            Debug.LogError(report);
            return;
        }

        GameObject old = GameObject.Find(RootName);
        if (old != null)
            Undo.DestroyObjectImmediate(old);
        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Place Wild Mushrooms");

        TerrainData data = terrain.terrainData;
        Vector3 origin = terrain.transform.position, size = data.size;
        TreeInstance[] treeInstances = data.treeInstances;
        var trees = new List<Vector3>();
        var beech = new List<Vector3>();
        for (int i = 0; i < treeInstances.Length; i++)
        {
            Vector3 t = origin + Vector3.Scale(treeInstances[i].position, size);
            trees.Add(t);
            if (BeechRules.IsBeech(i, treeInstances[i].prototypeIndex, treeInstances[i].heightScale) && !BeechRules.IsYoung(treeInstances[i].heightScale))
                beech.Add(t);
        }
        var stumps = new List<Vector3>();
        GameObject floor = GameObject.Find("Forest Floor");
        if (floor != null)
            foreach (Transform group in floor.transform)
                if (group.name == "Stumps" || group.name == "Old roots")
                    foreach (Transform s in group)
                        stumps.Add(s.position);

        int ares = data.alphamapResolution;
        float[,,] alpha = data.GetAlphamaps(0, 0, ares, ares);
        int layers = alpha.GetLength(2);
        Physics.SyncTransforms();

        var sites = new List<Vector3>();
        foreach (DiscoverySite site in Object.FindObjectsByType<DiscoverySite>(FindObjectsSortMode.None))
            sites.Add(site.transform.position);

        var random = new System.Random(Seed);
        var placedAll = new List<Vector3>();
        var counts = new List<string>();
        int missing = 0;
        foreach (var k in Kinds)
        {
            var loaded = new List<GameObject>();
            foreach (string name in k.prefabs)
            {
                GameObject prefab = ForestFloorPlacer.Load(Folder, name);
                if (prefab != null) loaded.Add(prefab); else missing++;
            }
            List<Vector3> anchors = k.kind == MushroomRules.Kind.Honey ? stumps : k.kind == MushroomRules.Kind.Beech ? beech : trees;
            if (loaded.Count == 0 || anchors.Count == 0)
            {
                counts.Add($"{MushroomRules.Name(k.kind)} 0");
                continue;
            }
            var group = new GameObject(MushroomRules.Name(k.kind));
            group.transform.SetParent(root.transform, false);
            int placed = 0, idBase = 1000 * ((int)k.kind + 1);
            float near = k.kind == MushroomRules.Kind.Honey ? 0.7f : k.kind == MushroomRules.Kind.Beech ? 0.55f : 1.5f;
            float far = k.kind == MushroomRules.Kind.Honey ? 1.1f : k.kind == MushroomRules.Kind.Beech ? 0.8f : 5f;
            for (int attempt = 0; attempt < k.count * 80 && placed < k.count; attempt++)
            {
                Vector3 anchor = anchors[random.Next(anchors.Count)];
                float angle = (float)(random.NextDouble() * Mathf.PI * 2.0);
                float distance = near + (float)random.NextDouble() * (far - near);
                Vector3 p = anchor + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                float u = (p.x - origin.x) / size.x, v = (p.z - origin.z) / size.z;
                if (u < 0.05f || u > 0.95f || v < 0.05f || v > 0.95f || data.GetSteepness(u, v) > 28f)
                    continue;
                int ax = Mathf.Min(ares - 1, (int)(u * ares)), ay = Mathf.Min(ares - 1, (int)(v * ares));
                float path = (layers > 1 ? alpha[ay, ax, 1] : 0f) + (layers > 2 ? alpha[ay, ax, 2] : 0f);
                if (path > ForestFloorRules.PathWeight)
                    continue;
                p.y = origin.y + data.GetInterpolatedHeight(u, v);
                if (Physics.CheckSphere(p, 3f, 1 << LayerMask.NameToLayer("Water"), QueryTriggerInteraction.Collide))
                    continue;
                bool blocked = false;
                foreach (Collider c in Physics.OverlapSphere(p + Vector3.up * 0.3f, 0.5f, ~0, QueryTriggerInteraction.Collide))
                    if (!(c is TerrainCollider) && !c.transform.IsChildOf(root.transform) && (floor == null || !c.transform.IsChildOf(floor.transform)))
                    {
                        blocked = true;
                        break;
                    }
                foreach (Vector3 site in sites)
                    if ((site - p).sqrMagnitude < 3f * 3f) { blocked = true; break; }
                if (blocked)
                    continue;
                bool crowded = false;
                foreach (Vector3 other in placedAll)
                    if ((other - p).sqrMagnitude < 6f * 6f) { crowded = true; break; }
                if (crowded)
                    continue;

                int id = idBase + placed;
                var go = new GameObject($"{MushroomRules.Name(k.kind)} {id}");
                go.transform.SetParent(group.transform, false);
                go.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f));
                int pieces = 1 + random.Next(k.clump);
                for (int i = 0; i < pieces; i++)
                {
                    var piece = (GameObject)PrefabUtility.InstantiatePrefab(loaded[random.Next(loaded.Count)], go.transform);
                    Vector3 local = i == 0 ? Vector3.zero : new Vector3((float)random.NextDouble() * 0.3f - 0.15f, 0f, (float)random.NextDouble() * 0.3f - 0.15f);
                    Vector3 world = go.transform.TransformPoint(local);
                    float wu = (world.x - origin.x) / size.x, wv = (world.z - origin.z) / size.z;
                    world.y = origin.y + data.GetInterpolatedHeight(wu, wv) - 0.01f;
                    piece.transform.SetPositionAndRotation(world, Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f));
                    piece.transform.localScale = Vector3.one * k.scale * (0.85f + (float)random.NextDouble() * 0.3f);
                }
                var box = go.AddComponent<BoxCollider>(); // generous, so a small mushroom is easy to look at
                box.size = new Vector3(0.6f, 0.35f, 0.6f);
                box.center = new Vector3(0f, 0.15f, 0f);
                go.AddComponent<WildMushroom>().Setup(id, k.kind);
                placed++;
                placedAll.Add(p);
            }
            counts.Add($"{MushroomRules.Name(k.kind)} {placed}");
        }

        EditorSceneManager.MarkSceneDirty(root.scene);
        report = "[WildMushroomPlacer] " + string.Join(", ", counts) + (missing > 0 ? $"; {missing} pack prefabs not found" : "");
        Debug.Log(report);
    }
}
