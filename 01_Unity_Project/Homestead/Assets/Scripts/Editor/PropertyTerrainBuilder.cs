using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Builds World.unity's property from Property_Layout.md: rolling ground with the South Ridge high point, the
// Spring Hollow -> creek -> Bass Hole water system, forest over about two-thirds of the land thickening at the
// edges, open pasture around the cabin site, and texture layers matched to GroundSurface's footstep tags. Also
// moves the five Discovery_Test_Sites.md sites and the player spawn onto the new ground.
//
// Deterministic and rerunnable: running it again replaces the generated assets and the scene's "Property"
// object, so layout changes are made here rather than by hand-painting the terrain (hand edits would be lost).
public static class PropertyTerrainBuilder
{
    const string WorldScenePath = "Assets/Scenes/World.unity";
    const string ArtFolder = "Assets/Art/Terrain";
    const string PrefabFolder = "Assets/Prefabs/Environment";
    const string RootName = "Property";
    const int Seed = 1851;

    // Property_Layout.md: roughly 400-500m across.
    const float Size = 480f;
    const float MaxHeight = 60f;
    const int HeightRes = 513;
    const int AlphaRes = 1024; // ~0.47m texels, fine enough for a footpath
    static readonly Vector2 Origin = new Vector2(-Size / 2f, -Size / 2f);

    // Layout, in world metres (x east, y north). Trail and Briar Patch sit on the pasture's edge, so they're
    // derived from it below rather than fixed here.
    static readonly Vector2 CabinSite = new Vector2(18f, -68f);
    static readonly Vector2 SpringCenter = new Vector2(-15f, 115f);
    static readonly Vector2 PondCenter = new Vector2(-185f, -150f);
    const float PondRadius = 24f;
    static readonly Vector2 RidgeCenter = new Vector2(12f, -80f);
    static readonly Vector2 PastureCenter = new Vector2(25f, -5f);
    static readonly Vector2 PastureRadii = new Vector2(165f, 100f);
    const float PastureAngle = 10f;
    static readonly Vector2 NorthEastGlade = new Vector2(140f, 140f);
    static readonly Vector2 OldField = new Vector2(135f, -125f);
    static readonly Vector2 CreekBottom = new Vector2(-75f, 45f);
    static readonly Vector2 PlayerSpawn = new Vector2(20f, -40f);
    const float PlayerSpawnYaw = 180f; // facing the cabin site up the ridge, as the old flat spawn did

    // Creek from the spring, south and west into the pond.
    static readonly Vector2[] CreekControl =
    {
        SpringCenter, new Vector2(-35f, 92f), new Vector2(-62f, 70f), new Vector2(-88f, 42f), new Vector2(-104f, 8f),
        new Vector2(-118f, -30f), new Vector2(-136f, -68f), new Vector2(-155f, -102f), new Vector2(-172f, -128f),
        PondCenter,
    };

    const float EdgeBand = 30f; // forest thickens over this distance from the property edge

    // Trees alone leave gaps a player can squeeze through, and past the terrain's edge there's nothing to stand
    // on. Invisible walls sit this far inside the edge, deep in the thickest forest, so the edge is never reached.
    const float BoundaryInset = 12f;

    enum Layer { Grass, Dirt, Gravel }

    static Vector2[] noiseOffsets;

    [MenuItem("Homestead/Build Property Terrain")]
    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != WorldScenePath)
        {
            Debug.LogError($"[PropertyTerrainBuilder] Open {WorldScenePath} first.");
            return;
        }

        var random = new System.Random(Seed);
        noiseOffsets = new Vector2[16];
        for (int i = 0; i < noiseOffsets.Length; i++)
            noiseOffsets[i] = new Vector2(random.Next(1000, 9000), random.Next(1000, 9000));

        EnsureFolder(ArtFolder);
        EnsureFolder(ArtFolder + "/Textures");
        EnsureFolder(PrefabFolder);

        // Sites that sit on the pasture's edge.
        Vector2 trailSite = PastureEdge((SpringCenter - PastureCenter).normalized, -2f);
        Vector2 briarSite = PastureEdge(Vector2.right, 2f);
        Vector2 bassDir = (CabinSite - PondCenter).normalized;
        Vector2 bassSite = PondCenter + bassDir * (PondRadiusAt(bassDir) + 3f);

        var trail = new List<Vector2>();
        float springAngle = Mathf.Atan2(SpringCenter.y - PastureCenter.y, SpringCenter.x - PastureCenter.x) * Mathf.Rad2Deg;
        for (float a = springAngle - 40f; a <= springAngle + 40f; a += 4f)
            trail.Add(PastureEdge(Dir(a), -2.5f));

        var paths = new List<List<Vector2>>
        {
            WanderingPath(CabinSite, trailSite, 1),
            WanderingPath(trailSite, SpringCenter + (trailSite - SpringCenter).normalized * 7f, 2),
            WanderingPath(CabinSite, briarSite, 3),
            WanderingPath(CabinSite, bassSite, 4),
        };

        // Creek centreline, water level (never rising downstream), channel half-width and depth.
        List<Vector2> creek = CatmullRom(CreekControl, 1f);
        float springLevel = NaturalHeight(SpringCenter) - 0.3f;
        float pondLevel = float.MaxValue;
        for (int i = 0; i < 64; i++)
        {
            Vector2 dir = Dir(i * 360f / 64f);
            for (float r = PondRadiusAt(dir); r <= PondRadiusAt(dir) + 6f; r += 1f)
                pondLevel = Mathf.Min(pondLevel, NaturalHeight(PondCenter + dir * r) - 0.5f);
        }

        int n = creek.Count;
        var creekLevel = new float[n];
        var creekHalf = new float[n];
        var creekDepth = new float[n];
        float length = 0f, minClearance = float.MaxValue;
        var along = new float[n];
        for (int i = 1; i < n; i++)
            along[i] = length += Vector2.Distance(creek[i - 1], creek[i]);
        for (int i = 0; i < n; i++)
        {
            float t = along[i] / length;
            float fromPond = Vector2.Distance(creek[i], PondCenter);
            float clearance = Mathf.Lerp(0.3f, 1.1f, along[i] / 20f);
            float level = Mathf.Min(i > 0 ? creekLevel[i - 1] : springLevel, Mathf.Lerp(springLevel, pondLevel, t),
                                    NaturalHeight(creek[i]) - clearance);
            creekLevel[i] = Mathf.Max(level, pondLevel);
            creekHalf[i] = Mathf.Lerp(0.9f, 1.8f, t) + Mathf.Lerp(2.2f, 0f, Mathf.InverseLerp(PondRadius, PondRadius + 25f, fromPond));
            creekDepth[i] = Mathf.Lerp(0.45f, 0.8f, t);
            if (fromPond > PondRadius + 4f && Vector2.Distance(creek[i], SpringCenter) > 6f)
                minClearance = Mathf.Min(minClearance, NaturalHeight(creek[i]) - creekLevel[i]);
        }

        // Heights.
        var heightCreek = new DistanceField(HeightRes, Size / (HeightRes - 1), 0f);
        heightCreek.Stamp(creek, 12f);
        var heights = new float[HeightRes, HeightRes];
        float highest = 0f, highestAwayFromRidge = 0f;
        Vector2 highestAt = Vector2.zero;
        for (int z = 0; z < HeightRes; z++)
        for (int x = 0; x < HeightRes; x++)
        {
            Vector2 p = heightCreek.Position(x, z);
            float h = NaturalHeight(p);
            h = CarvePond(p, h, pondLevel);
            h = CarveSpring(p, h, springLevel);

            int k = z * HeightRes + x;
            float d = heightCreek.Distance[k];
            if (d < 12f)
            {
                int i = heightCreek.Nearest[k];
                h = CarveCreek(d, h, creekLevel[i], creekHalf[i], creekDepth[i]);
            }

            heights[z, x] = Mathf.Clamp01(h / MaxHeight);
            if (h > highest)
            {
                highest = h;
                highestAt = p;
            }
            if (Vector2.Distance(p, RidgeCenter) > 110f)
                highestAwayFromRidge = Mathf.Max(highestAwayFromRidge, h);
        }

        // Ground surfaces, and the distance fields trees keep clear of.
        float cell = Size / AlphaRes;
        var creekField = new DistanceField(AlphaRes, cell, 0.5f);
        creekField.Stamp(creek, 8f);
        var trailField = new DistanceField(AlphaRes, cell, 0.5f);
        trailField.Stamp(trail, 5f);
        var pathField = new DistanceField(AlphaRes, cell, 0.5f);
        foreach (List<Vector2> path in paths)
            pathField.Stamp(path, 5f);

        var alphas = new float[AlphaRes, AlphaRes, 3];
        for (int z = 0; z < AlphaRes; z++)
        for (int x = 0; x < AlphaRes; x++)
        {
            Vector2 p = creekField.Position(x, z);
            int k = z * AlphaRes + x;
            float edgeNoise = Noise(p, 1f / 6f, 5) * 0.8f;

            float gravel = 0f;
            if (creekField.Distance[k] < 8f)
            {
                float half = creekHalf[creekField.Nearest[k]];
                gravel = 1f - Smooth(half + 2.2f, half + 3.2f, creekField.Distance[k] + edgeNoise);
            }
            Vector2 fromPond = p - PondCenter;
            float pondR = fromPond.sqrMagnitude > 0.01f ? PondRadiusAt(fromPond.normalized) : PondRadius;
            gravel = Mathf.Max(gravel, 1f - Smooth(pondR + 4f, pondR + 5.5f, fromPond.magnitude + edgeNoise));
            gravel = Mathf.Max(gravel, 1f - Smooth(7f, 8.5f, Vector2.Distance(p, SpringCenter) + edgeNoise));

            float dirt = Mathf.Max(1f - Smooth(1.3f, 2.1f, trailField.Distance[k] + edgeNoise),
                                   1f - Smooth(0.9f, 1.7f, pathField.Distance[k] + edgeNoise));
            dirt *= 1f - gravel;

            alphas[z, x, (int)Layer.Gravel] = gravel;
            alphas[z, x, (int)Layer.Dirt] = dirt;
            alphas[z, x, (int)Layer.Grass] = 1f - gravel - dirt;
        }

        // Assets.
        TerrainLayer[] layers =
        {
            MakeLayer("Grass", GrassTexture(), 4f),
            MakeLayer("Dirt", DirtTexture(), 3f),
            MakeLayer("Gravel", GravelTexture(), 2f),
        };

        string dataPath = ArtFolder + "/PropertyTerrainData.asset";
        AssetDatabase.DeleteAsset(dataPath);
        // Created as an asset before filling it: creating it afterwards drops the painted alphamaps.
        var data = new TerrainData();
        AssetDatabase.CreateAsset(data, dataPath);
        data.heightmapResolution = HeightRes;
        data.size = new Vector3(Size, MaxHeight, Size);
        data.alphamapResolution = AlphaRes;
        data.baseMapResolution = 1024;
        data.SetHeights(0, 0, heights);
        data.terrainLayers = layers;
        data.SetAlphamaps(0, 0, alphas);
        Texture2D foliageMask = FoliageMask();
        data.treePrototypes = new[]
        {
            new TreePrototype { prefab = TreePrefab("Hardwood Broad", 0, foliageMask) },
            new TreePrototype { prefab = TreePrefab("Hardwood Tall", 1, foliageMask) },
            new TreePrototype { prefab = TreePrefab("Understory Shrub", 2, foliageMask) },
        };

        // Trees.
        var sites = new[] { CabinSite, SpringCenter, trailSite, briarSite, bassSite, PlayerSpawn };
        var trees = new List<TreeInstance>();
        var treeRandom = new System.Random(Seed + 7);
        const float TreeCell = 3.2f;
        int forestTexels = 0;
        for (float cz = Origin.y; cz < Origin.y + Size; cz += TreeCell)
        for (float cx = Origin.x; cx < Origin.x + Size; cx += TreeCell)
        {
            float edge = EdgeDistance(new Vector2(cx, cz));
            int candidates = edge < 15f ? 2 : 1;
            for (int c = 0; c < candidates; c++)
            {
                var p = new Vector2(cx + (float)treeRandom.NextDouble() * TreeCell, cz + (float)treeRandom.NextDouble() * TreeCell);
                float roll = (float)treeRandom.NextDouble();
                int kind = treeRandom.Next(100);
                float scale = 0.8f + (float)treeRandom.NextDouble() * 0.55f;
                float width = scale * (0.85f + (float)treeRandom.NextDouble() * 0.3f);
                float rotation = (float)treeRandom.NextDouble() * Mathf.PI * 2f;

                edge = EdgeDistance(p);
                if (edge < 0.5f)
                    continue;
                float forest = 1f - Openness(p);
                float chance = forest * (0.4f + 0.2f * Noise(p, 1f / 60f, 6));
                chance = Mathf.Max(chance, forest * (1f - edge / EdgeBand));
                if (roll >= chance || Blocked(p, creekField, creekHalf, trailField, pathField, sites))
                    continue;

                // Brushier where forest meets open ground.
                bool forestEdge = forest < 0.85f;
                int prototype = kind < (forestEdge ? 35 : 18) ? 2 : kind < 65 ? 0 : 1;
                trees.Add(new TreeInstance
                {
                    position = new Vector3((p.x - Origin.x) / Size, 0f, (p.y - Origin.y) / Size),
                    prototypeIndex = prototype,
                    heightScale = prototype == 2 ? scale * 0.9f : scale,
                    widthScale = prototype == 2 ? width * 1.1f : width,
                    rotation = rotation,
                    color = Color.white,
                    lightmapColor = Color.white,
                });
            }
        }
        data.SetTreeInstances(trees.ToArray(), true);
        EditorUtility.SetDirty(data);

        for (int z = 0; z < AlphaRes; z += 4)
        for (int x = 0; x < AlphaRes; x += 4)
            if (Openness(creekField.Position(x, z)) < 0.5f)
                forestTexels++;
        float forestShare = forestTexels / (float)((AlphaRes / 4) * (AlphaRes / 4));

        // Scene objects.
        GameObject oldRoot = GameObject.Find(RootName);
        if (oldRoot != null)
            Undo.DestroyObjectImmediate(oldRoot);
        GameObject placeholder = GameObject.Find("Ground (Placeholder)");
        if (placeholder != null)
            Undo.DestroyObjectImmediate(placeholder);

        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Build Property Terrain");

        GameObject terrainObject = Terrain.CreateTerrainGameObject(data);
        terrainObject.name = "Property Terrain";
        terrainObject.transform.SetParent(root.transform);
        terrainObject.transform.position = new Vector3(Origin.x, 0f, Origin.y);
        GameObjectUtility.SetStaticEditorFlags(terrainObject, (StaticEditorFlags)~0);
        var terrain = terrainObject.GetComponent<Terrain>();
        terrain.materialTemplate = TerrainMaterial();
        terrain.drawInstanced = true;
        terrain.heightmapPixelError = 4f;
        terrain.basemapDistance = 300f;
        terrain.treeDistance = 350f;
        terrain.treeBillboardDistance = 350f;

        var surface = terrainObject.AddComponent<GroundSurface>();
        var serialized = new SerializedObject(surface);
        SerializedProperty mappings = serialized.FindProperty("terrainLayers");
        mappings.arraySize = layers.Length;
        for (int i = 0; i < layers.Length; i++)
        {
            SerializedProperty mapping = mappings.GetArrayElementAtIndex(i);
            mapping.FindPropertyRelative("layer").objectReferenceValue = layers[i];
            mapping.FindPropertyRelative("surface").enumValueIndex = (int)(SurfaceType)i;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var water = new GameObject("Water (Placeholder)");
        water.transform.SetParent(root.transform);
        Mesh waterMesh = WaterMesh(creek, creekLevel, creekHalf, springLevel, pondLevel);
        water.AddComponent<MeshFilter>().sharedMesh = waterMesh;
        water.AddComponent<MeshRenderer>().sharedMaterial = UseWater(LitMaterial("Water", new Color(0.08f, 0.16f, 0.18f), 0.95f));
        // Drinkable (Core_Survival_System.md Hydration). The collider is only for looking at the water; the Water layer
        // is excluded from the player's CharacterController, so the player still wades in.
        water.layer = LayerMask.NameToLayer("Water");
        water.AddComponent<MeshCollider>().sharedMesh = waterMesh;
        // Water_System.md's quality levels along the one water system: the spring itself Excellent, the running creek
        // Good (the default), and the creek-fed pond Questionable — slow, warm water, but not stagnant enough for Unsafe.
        water.AddComponent<WaterSource>().Configure(WaterQuality.Good, WaterQualityZones());
        GameObjectUtility.SetStaticEditorFlags(water, (StaticEditorFlags)~0);

        var boundary = new GameObject("Property Boundary");
        boundary.transform.SetParent(root.transform);
        float span = Size - BoundaryInset * 2f, offset = Size / 2f - BoundaryInset;
        const float WallHeight = 120f, WallThickness = 2f;
        foreach (Vector2 side in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
        {
            var wall = boundary.AddComponent<BoxCollider>();
            wall.center = new Vector3(side.x * (offset + WallThickness / 2f), WallHeight / 2f - 20f, side.y * (offset + WallThickness / 2f));
            wall.size = side.x != 0f
                ? new Vector3(WallThickness, WallHeight, span + WallThickness * 2f)
                : new Vector3(span + WallThickness * 2f, WallHeight, WallThickness);
        }
        GameObjectUtility.SetStaticEditorFlags(boundary, (StaticEditorFlags)~0);

        // Sites and spawn onto the new ground.
        MoveSite("South Ridge Cabin Site", CabinSite, terrain);
        MoveSite("Spring Hollow", SpringCenter + (trailSite - SpringCenter).normalized * 6f, terrain);
        MoveSite("Old Fence Line Trail", trailSite, terrain);
        MoveSite("Briar Patch", briarSite, terrain);
        MoveSite("Bass Hole", bassSite, terrain);

        GameObject player = GameObject.Find("Player");
        if (player != null)
        {
            Undo.RecordObject(player.transform, "Build Property Terrain");
            player.transform.SetPositionAndRotation(OnGround(PlayerSpawn, terrain) + Vector3.up * 0.05f,
                                                    Quaternion.Euler(0f, PlayerSpawnYaw, 0f));
        }

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();

        Debug.Log($"[PropertyTerrainBuilder] Built {Size}m property: highest point {highest:F1}m at {highestAt} " +
                  $"(highest away from South Ridge {highestAwayFromRidge:F1}m), spring {springLevel:F1}m -> pond {pondLevel:F1}m, " +
                  $"creek {length:F0}m long with at least {minClearance:F2}m bank above water, forest {forestShare:P0}, " +
                  $"{data.treeInstanceCount} trees. Sites from cabin: spring {Vector2.Distance(CabinSite, SpringCenter):F0}m, " +
                  $"trail {Vector2.Distance(CabinSite, trailSite):F0}m, briar {Vector2.Distance(CabinSite, briarSite):F0}m, " +
                  $"bass hole {Vector2.Distance(CabinSite, bassSite):F0}m.");
    }

    // --- Shape -------------------------------------------------------------------------------------------------

    // Gently rolling ground tilting down toward the pond, with the South Ridge rise, the spring's hollow and a
    // broad bowl around the pond. Channels are carved into this afterwards.
    static float NaturalHeight(Vector2 p)
    {
        float h = 21f + 2.6f * Noise(p, 1f / 140f, 0) + 1.2f * Noise(p, 1f / 55f, 1) + 0.35f * Noise(p, 1f / 18f, 2);
        h += 0.010f * p.x + 0.006f * p.y;

        Vector2 q = Rotate(p - RidgeCenter, -15f);
        h += 11.5f * Mathf.Exp(-(q.x * q.x / (2f * 80f * 80f) + q.y * q.y / (2f * 40f * 40f)));

        h -= 4f * Bump(Vector2.Distance(p, SpringCenter), 34f);
        h -= 2.5f * Bump(Vector2.Distance(p, PondCenter), 70f);
        return h;
    }

    static float CarvePond(Vector2 p, float h, float level)
    {
        Vector2 offset = p - PondCenter;
        float r = offset.magnitude;
        float radius = r > 0.01f ? PondRadiusAt(offset / r) : PondRadius;
        if (r < radius)
            return Mathf.Min(h, level - 0.25f - 2.8f * (1f - r * r / (radius * radius)));
        if (r < radius + 2.5f)
            return Mathf.Min(h, Mathf.Lerp(level - 0.25f, level + 0.3f, (r - radius) / 2.5f));
        return Mathf.Min(h, Mathf.Lerp(level + 0.3f, h, Smooth(radius + 2.5f, radius + 16f, r)));
    }

    static float CarveSpring(Vector2 p, float h, float level)
    {
        float r = Vector2.Distance(p, SpringCenter);
        if (r < 4.5f)
            return Mathf.Min(h, level - 0.12f - 0.7f * (1f - r * r / 20.25f));
        if (r < 5.5f)
            return Mathf.Min(h, Mathf.Lerp(level - 0.12f, level + 0.3f, r - 4.5f));
        return Mathf.Min(h, Mathf.Lerp(level + 0.3f, h, Smooth(5.5f, 12f, r)));
    }

    static float CarveCreek(float d, float h, float level, float half, float depth)
    {
        if (d <= half)
            return Mathf.Min(h, level - 0.12f - depth * (1f - d * d / (half * half)));
        if (d <= half + 1f)
            return Mathf.Min(h, Mathf.Lerp(level - 0.12f, level + 0.35f, d - half));
        return Mathf.Min(h, Mathf.Lerp(level + 0.35f, h, Smooth(half + 1f, half + 7f, d)));
    }

    static float PondRadiusAt(Vector2 dir) =>
        PondRadius * (1f + 0.18f * Noise(dir * 1.5f, 1f, 7) + 0.06f * Noise(dir * 4f, 1f, 8));

    static float Pasture(Vector2 p)
    {
        Vector2 q = Rotate(p - PastureCenter, -PastureAngle);
        float m = Mathf.Sqrt(q.x * q.x / (PastureRadii.x * PastureRadii.x) + q.y * q.y / (PastureRadii.y * PastureRadii.y));
        m += 0.16f * Noise(p, 1f / 45f, 10) + 0.05f * Noise(p, 1f / 12f, 11);
        return 1f - Smooth(0.94f, 1.06f, m);
    }

    // 1 = open ground, 0 = forest.
    static float Openness(Vector2 p)
    {
        float open = Pasture(p);
        open = Mathf.Max(open, 1f - Smooth(PondRadius + 12f, PondRadius + 20f, Vector2.Distance(p, PondCenter)));
        open = Mathf.Max(open, 0.85f * (1f - Smooth(16f, 22f, Vector2.Distance(p, SpringCenter))));
        open = Mathf.Max(open, Glade(p, NorthEastGlade, 36f));
        open = Mathf.Max(open, Glade(p, OldField, 46f));
        open = Mathf.Max(open, Glade(p, CreekBottom, 30f));
        return open;
    }

    static float Glade(Vector2 p, Vector2 center, float radius) =>
        1f - Smooth(radius, radius + 8f, Vector2.Distance(p, center) + 6f * Noise(p, 1f / 20f, 12));

    // The point where the pasture gives way to forest, walking out from its centre; negative offset = pasture side.
    static Vector2 PastureEdge(Vector2 dir, float offset)
    {
        float r = 0f;
        while (r < Size && Pasture(PastureCenter + dir * r) >= 0.5f)
            r += 0.5f;
        return PastureCenter + dir * (r + offset);
    }

    static bool Blocked(Vector2 p, DistanceField creek, float[] creekHalf, DistanceField trail, DistanceField paths, Vector2[] sites)
    {
        int k = creek.Index(p);
        if (creek.Distance[k] < 8f && creek.Distance[k] < creekHalf[creek.Nearest[k]] + 1.6f)
            return true;
        if (trail.Distance[k] < 2.6f || paths.Distance[k] < 2.2f)
            return true;
        Vector2 fromPond = p - PondCenter;
        if (fromPond.magnitude < (fromPond.sqrMagnitude > 0.01f ? PondRadiusAt(fromPond.normalized) : PondRadius) + 2.5f)
            return true;
        if (Vector2.Distance(p, SpringCenter) < 7f)
            return true;
        foreach (Vector2 site in sites)
        {
            if (Vector2.Distance(p, site) < 5f)
                return true;
        }
        return false;
    }

    static float EdgeDistance(Vector2 p) =>
        Mathf.Min(Mathf.Min(p.x - Origin.x, Origin.x + Size - p.x), Mathf.Min(p.y - Origin.y, Origin.y + Size - p.y));

    static List<Vector2> WanderingPath(Vector2 from, Vector2 to, int seed)
    {
        float distance = Vector2.Distance(from, to);
        int segments = Mathf.Max(2, Mathf.RoundToInt(distance / 25f));
        Vector2 across = Vector2.Perpendicular((to - from).normalized);
        float amplitude = Mathf.Min(8f, distance * 0.06f);
        var control = new Vector2[segments + 1];
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float sway = Mathf.Sin(t * Mathf.PI) * amplitude * Noise(new Vector2(t * 3f, seed * 10f), 1f, 13);
            control[i] = Vector2.Lerp(from, to, t) + across * sway;
        }
        return CatmullRom(control, 1f);
    }

    static void MoveSite(string siteName, Vector2 position, Terrain terrain)
    {
        foreach (DiscoverySite site in Object.FindObjectsByType<DiscoverySite>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (site.name != siteName)
                continue;
            Undo.RecordObject(site.transform, "Build Property Terrain");
            site.transform.position = OnGround(position, terrain);
            return;
        }
        Debug.LogWarning($"[PropertyTerrainBuilder] No discovery site named '{siteName}' in the scene.");
    }

    static Vector3 OnGround(Vector2 p, Terrain terrain)
    {
        var world = new Vector3(p.x, 0f, p.y);
        world.y = terrain.SampleHeight(world) + terrain.transform.position.y;
        return world;
    }

    // --- Water -------------------------------------------------------------------------------------------------

    // Flat surfaces for the spring pool, creek and pond, each overlapping its banks so the edges hide under ground.
    // Also used by Homestead > Apply Water Quality to update the water in the open scene without a full rebuild.
    public static WaterSource.QualityZone[] WaterQualityZones() => new[]
    {
        new WaterSource.QualityZone { name = "Spring Hollow", center = new Vector3(SpringCenter.x, 0f, SpringCenter.y), radius = 14f, quality = WaterQuality.Excellent },
        new WaterSource.QualityZone { name = "Bass Hole pond", center = new Vector3(PondCenter.x, 0f, PondCenter.y), radius = PondRadius + 8f, quality = WaterQuality.Questionable },
    };

    [MenuItem("Homestead/Apply Water Quality")]
    static void ApplyWaterQuality()
    {
        foreach (WaterSource source in Object.FindObjectsByType<WaterSource>(FindObjectsSortMode.None))
        {
            Undo.RecordObject(source, "Apply Water Quality");
            source.Configure(WaterQuality.Good, WaterQualityZones());
            EditorUtility.SetDirty(source);
        }
    }

    static Mesh WaterMesh(List<Vector2> creek, float[] level, float[] half, float springLevel, float pondLevel)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();

        void Disc(Vector2 center, float y, System.Func<Vector2, float> radius)
        {
            int start = vertices.Count;
            vertices.Add(new Vector3(center.x, y, center.y));
            const int Segments = 64;
            for (int i = 0; i < Segments; i++)
            {
                Vector2 dir = Dir(i * 360f / Segments);
                Vector2 edge = center + dir * radius(dir);
                vertices.Add(new Vector3(edge.x, y, edge.y));
            }
            for (int i = 0; i < Segments; i++)
                triangles.AddRange(new[] { start, start + 1 + (i + 1) % Segments, start + 1 + i });
        }

        Disc(SpringCenter, springLevel, _ => 5.2f);
        Disc(PondCenter, pondLevel, dir => PondRadiusAt(dir) + 2f);

        int previous = -1;
        for (int i = 0; i < creek.Count; i++)
        {
            if (Vector2.Distance(creek[i], SpringCenter) < 4f)
                continue;
            if (Vector2.Distance(creek[i], PondCenter) < PondRadius * 0.7f)
                break;

            Vector2 forward = (creek[Mathf.Min(i + 1, creek.Count - 1)] - creek[Mathf.Max(i - 1, 0)]).normalized;
            Vector2 side = Vector2.Perpendicular(forward) * (half[i] + 0.6f);
            int start = vertices.Count;
            vertices.Add(new Vector3(creek[i].x - side.x, level[i], creek[i].y - side.y));
            vertices.Add(new Vector3(creek[i].x + side.x, level[i], creek[i].y + side.y));
            if (previous >= 0)
                triangles.AddRange(new[] { previous, previous + 1, start, start, previous + 1, start + 1 });
            previous = start;
        }

        var mesh = new Mesh { name = "Property Water", indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        FaceUp(mesh);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        WaterFlow(mesh);
        return SaveAsset(mesh, ArtFolder + "/PropertyWater.asset");
    }

    // The water art (Mike, 2026-11-19): Homestead/HomesteadWater, see-through water that clears in the shallows and darkens
    // with depth, ripples carried by the flow, foam along the bank. The flow is stored in the mesh's UV1 (x, z = the
    // direction on the ground, z = speed in m/s): the spring wells gently outward, the pond barely drifts, the creek runs
    // downstream. The mesh is WaterMesh's layout: the spring disc, then the pond disc (centre + 64 edge vertices each), then
    // the creek as pairs of bank vertices from the spring down to the pond.
    public const string WaterShaderPath = "Assets/Shaders/HomesteadWater.shadergraph";
    const int WaterDiscVertices = 65;
    public const float SpringOutflow = 0.12f, PondDrift = 0.03f, CreekSpeed = 0.5f;

    public static void WaterFlow(Mesh mesh)
    {
        Vector3[] v = mesh.vertices;
        var flow = new Vector4[v.Length];
        for (int i = 0; i < Mathf.Min(WaterDiscVertices, v.Length); i++)
        {
            Vector3 outward = v[i] - v[0];
            var d = new Vector2(outward.x, outward.z);
            d = d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.zero;
            flow[i] = new Vector4(d.x, d.y, SpringOutflow, 0f);
        }
        for (int i = WaterDiscVertices; i < Mathf.Min(WaterDiscVertices * 2, v.Length); i++)
            flow[i] = new Vector4(0.8f, 0.6f, PondDrift, 0f);
        int first = WaterDiscVertices * 2, pairs = (v.Length - first) / 2;
        for (int k = 0; k < pairs; k++)
        {
            Vector3 before = Centre(v, first, Mathf.Max(k - 1, 0)), after = Centre(v, first, Mathf.Min(k + 1, pairs - 1));
            var d = new Vector2(after.x - before.x, after.z - before.z);
            d = d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.zero;
            float speed = CreekSpeed * Mathf.Clamp01(k / 4f + 0.3f);   // gathering pace below the spring
            flow[first + k * 2] = flow[first + k * 2 + 1] = new Vector4(d.x, d.y, speed, 0f);
        }
        mesh.SetUVs(1, flow);
    }

    static Vector3 Centre(Vector3[] v, int first, int pair) => (v[first + pair * 2] + v[first + pair * 2 + 1]) * 0.5f;

    static Material UseWater(Material material)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(WaterShaderPath);
        if (shader == null)
            return material;
        if (material.shader != shader)
            material.shader = shader;
        material.SetTexture("_RippleMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ArtFolder + "/Textures/water_ripple_normal.png"));
        material.SetTexture("_FoamMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ArtFolder + "/Textures/water_foam.png"));
        // HDRP keeps the surface type on the material: a material switched from the opaque Lit water must be made transparent.
        material.SetFloat("_SurfaceType", 1f);
        material.SetFloat("_BlendMode", 0f);
        material.SetFloat("_RenderQueueType", 5f);
        material.SetFloat("_AlphaCutoffEnable", 0f);
        material.SetFloat("_DoubleSidedEnable", 0f);
        material.renderQueue = -1;
        HDMaterial.ValidateMaterial(material);
        EditorUtility.SetDirty(material);
        return material;
    }

    // The water art onto the water already in the scene, without a rebuild: flow into the existing mesh, the shader onto Water.mat.
    [MenuItem("Homestead/Art/Apply Water Art")]
    public static void ApplyWaterArt()
    {
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtFolder + "/PropertyWater.asset");
        if (mesh != null)
        {
            WaterFlow(mesh);
            EditorUtility.SetDirty(mesh);
        }
        var material = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/Water.mat");
        if (material != null)
            UseWater(material);
        AssetDatabase.SaveAssets();
        Debug.Log("[PropertyTerrainBuilder] Water art applied: flow in the water mesh, HomesteadWater on Water.mat.");
    }

    // Flips any triangle facing down, so winding mistakes can't make water invisible from above.
    static void FaceUp(Mesh mesh)
    {
        Vector3[] v = mesh.vertices;
        int[] t = mesh.triangles;
        for (int i = 0; i < t.Length; i += 3)
        {
            if (Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).y < 0f)
                (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
        }
        mesh.triangles = t;
    }

    // --- Trees -------------------------------------------------------------------------------------------------

    // Low-poly placeholder hardwoods and a leafy understory shrub. Hardwood trunks get a collider, which the terrain
    // uses for its tree colliders; shrubs can be walked through. Material slots: 0 bark (trunk and branches), 1 leaves,
    // 2 snow on the crown, 3 snow on the branches. Every leaf face and snow cap carries a random value in the foliage
    // mask's alpha, which SeasonalTrees raises the alpha cutoff through to drop leaves and add snow a face at a time.
    // Branches sit inside the crown and show once the leaves are down.
    static GameObject TreePrefab(string prefabName, int kind, Texture2D foliageMask)
    {
        var random = new System.Random(Seed + 100 + kind);
        var branchRandom = new System.Random(Seed + 300 + kind); // separate, so crown shapes don't change
        var builder = new MeshBuilder(4, new System.Random(Seed + 200 + kind));
        switch (kind)
        {
            case 0:
                builder.Trunk(6.5f, 0.3f, 0.2f);
                builder.Branches(6, 4.2f, 6.3f, new Vector2(35f, 55f), new Vector2(2.6f, 3.4f), 0.12f, branchRandom);
                builder.Blob(new Vector3(0f, 8.6f, 0f), 3.8f, new Vector3(1f, 0.8f, 1f), 0.35f, random);
                builder.Blob(new Vector3(1.4f, 10f, 0.6f), 2.5f, new Vector3(1f, 0.85f, 1f), 0.3f, random);
                builder.Blob(new Vector3(-1.2f, 9.6f, -1f), 2.3f, new Vector3(1f, 0.85f, 1f), 0.3f, random);
                break;
            case 1:
                builder.Trunk(9.5f, 0.27f, 0.16f);
                builder.Branches(5, 6f, 9.2f, new Vector2(40f, 60f), new Vector2(1.6f, 2.4f), 0.1f, branchRandom);
                builder.Blob(new Vector3(0f, 11.8f, 0f), 2.7f, new Vector3(1f, 1.7f, 1f), 0.3f, random);
                builder.Blob(new Vector3(0.6f, 9.2f, 0.4f), 2.1f, new Vector3(1f, 1f, 1f), 0.3f, random);
                break;
            default:
                builder.Branches(6, 0f, 0.15f, new Vector2(50f, 70f), new Vector2(0.9f, 1.3f), 0.03f, branchRandom);
                builder.Blob(new Vector3(0f, 0.8f, 0f), 1.3f, new Vector3(1f, 0.75f, 1f), 0.3f, random);
                builder.Blob(new Vector3(0.9f, 0.6f, 0.3f), 0.9f, new Vector3(1f, 0.8f, 1f), 0.3f, random);
                builder.Blob(new Vector3(-0.7f, 0.65f, -0.5f), 1f, new Vector3(1f, 0.8f, 1f), 0.3f, random);
                break;
        }

        Color summer = kind == 2 ? new Color(0.2f, 0.28f, 0.11f) : new Color(0.19f, 0.33f, 0.12f);
        // The tree parts sway in the wind together (WindShaderDriver): the same bend on all of them, a flutter on the leaves and crown snow.
        Material snow = UseWind(LitMaterial("Tree Snow", new Color(0.9f, 0.92f, 0.95f), 0.3f, foliageMask, alphaCutoff: 1f), TreeLeafFlutter);
        var go = new GameObject(prefabName);
        GameObject art = TreeArtModel(kind);
        // Art trees' leaf textures are mid-toned, so their season colours are brighter to land on the same greens.
        float tintBoost = art != null ? ArtLeafTintBoost : 1f;
        if (art != null)
            BuildArtTree(go, art, kind, Brighter(summer, tintBoost), snow);
        else
        {
            Mesh mesh = SaveAsset(builder.ToMesh(prefabName), $"{ArtFolder}/{prefabName}.asset");
            Material bark = UseWind(LitMaterial("Bark", new Color(0.27f, 0.2f, 0.14f), 0.1f), 0f);
            Material leaves = UseWind(LitMaterial(kind == 2 ? "Shrub Leaves" : "Leaves", summer, 0.15f, foliageMask, alphaCutoff: 0f), TreeLeafFlutter);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { bark, leaves, snow, snow };
            // A LODGroup makes the terrain draw this as a plain mesh tree (no Soft Occlusion billboards).
            go.AddComponent<LODGroup>().SetLODs(new[] { new LOD(0.004f, new Renderer[] { renderer }) });
        }

        // Season_System.md's Fall colours: red-orange broad hardwoods, golden tall ones, red understory.
        var foliage = go.AddComponent<SeasonalFoliage>();
        foliage.springColor = Brighter(new Color(0.3f, 0.44f, 0.15f), tintBoost);
        foliage.summerColor = Brighter(summer, tintBoost);
        foliage.fallColor = Brighter(kind == 0 ? new Color(0.58f, 0.2f, 0.05f)
                          : kind == 1 ? new Color(0.66f, 0.48f, 0.08f)
                          : new Color(0.5f, 0.1f, 0.07f), tintBoost);
        // The second fall colour a share of each kind's trees turns (SeasonalFoliage.fallAltColor): golden-orange maples,
        // russet poplars, purple viburnums.
        foliage.fallAltColor = Brighter(kind == 0 ? new Color(0.72f, 0.46f, 0.05f)
                             : kind == 1 ? new Color(0.48f, 0.26f, 0.06f)
                             : new Color(0.34f, 0.07f, 0.17f), tintBoost);
        if (kind != 2)
        {
            var trunk = go.AddComponent<CapsuleCollider>();
            float height = kind == 0 ? 6.5f : 9.5f;
            trunk.radius = kind == 0 ? 0.3f : 0.27f;
            trunk.height = height;
            trunk.center = new Vector3(0f, height / 2f, 0f);
        }

        string path = $"{PrefabFolder}/{prefabName}.prefab";
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);

        // The in-memory prefab can keep a stale mesh reference until reimported, which leaves the terrain's
        // trees invisible even though the file on disk is correct.
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    // --- Tree art (Art_Needed_List.md: world_trees) ---------------------------------------------------------
    // A Blender tree model (Resources/Art/world_tree_<species>_model) with children *_LOD0..2, each mesh with the four
    // tree material slots. UV0: bark tiles / leaf atlas / foliage-mask texel for branch snow. UV1.x: each leaf card's
    // drop value, which the wind shader's _UseFaceValue reads so SeasonalTrees drops leaves a cluster at a time.
    static readonly string[] TreeArt = { "maple", "poplar", "viburnum" };
    const string TreeArtFolder = "Assets/Resources/Art";
    const float ArtLeafTintBoost = 1.3f;
    // Screen heights where each detail level hands over, per tree kind: the 11 m maple at about 40 m and 120 m,
    // the 17 m poplar at about 42 m and 135 m, the 3 m viburnum shrub at about 20 m and 80 m (and gone past about 400 m).
    static readonly float[][] TreeLodHeights = { new[] { 0.25f, 0.08f, 0.004f }, new[] { 0.35f, 0.11f, 0.004f }, new[] { 0.12f, 0.03f, 0.006f } };

    // Brighter colour, same alpha (the leaves' alpha is their clip value).
    static Color Brighter(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

    static GameObject TreeArtModel(int kind)
    {
        string species = kind < TreeArt.Length ? TreeArt[kind] : null;
        return species == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>($"{TreeArtFolder}/world_tree_{species}_model.fbx");
    }

    static void BuildArtTree(GameObject go, GameObject art, int kind, Color summer, Material branchSnow)
    {
        string species = TreeArt[kind];
        string prefix = $"{TreeArtFolder}/world_tree_{species}";
        Material bark = ArtTreeMaterial($"world_tree_{species}_bark", Color.white, 0.2f, -1f, false, 0f,
            AssetDatabase.LoadAssetAtPath<Texture2D>(prefix + "_bark_basecolor.png"),
            AssetDatabase.LoadAssetAtPath<Texture2D>(prefix + "_bark_normal.png"),
            AssetDatabase.LoadAssetAtPath<Texture2D>(prefix + "_bark_mask.png"));
        var leafMap = AssetDatabase.LoadAssetAtPath<Texture2D>(prefix + "_leaves_basecolor.png");
        var leafNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(prefix + "_leaves_normal.png");
        Material leaves = ArtTreeMaterial($"world_tree_{species}_leaves", summer, 0.25f, 0f, true, TreeLeafFlutter, leafMap, leafNormal, null);
        Material crownSnow = ArtTreeMaterial($"world_tree_{species}_snow_leaves", new Color(0.95f, 0.96f, 1f), 0.3f, 1f, true, TreeLeafFlutter, leafMap, leafNormal, null);

        var parts = new List<Transform>();
        foreach (Transform part in art.transform)
            if (part.GetComponent<MeshFilter>() != null)
                parts.Add(part);
        parts.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        var lods = new List<LOD>();
        for (int i = 0; i < parts.Count; i++)
        {
            var child = new GameObject("LOD" + i);
            child.transform.SetParent(go.transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = parts[i].GetComponent<MeshFilter>().sharedMesh;
            var renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { bark, leaves, crownSnow, branchSnow };
            float[] heights = TreeLodHeights[kind];
            lods.Add(new LOD(heights[Mathf.Min(i, heights.Length - 1)], new Renderer[] { renderer }));
        }
        var group = go.AddComponent<LODGroup>();
        group.SetLODs(lods.ToArray());
        group.RecalculateBounds();
    }

    static Material ArtTreeMaterial(string materialName, Color color, float smoothness, float alphaCutoff, bool faceValue,
                                    float flutter, Texture2D baseMap, Texture2D normalMap, Texture2D maskMap)
    {
        string path = $"{TreeArtFolder}/{materialName}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(AssetDatabase.LoadAssetAtPath<Shader>(WindShaderPath));
            AssetDatabase.CreateAsset(material, path);
        }
        UseWind(material, flutter);
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetTexture("_BaseColorMap", baseMap);
        material.SetTexture("_NormalMap", normalMap);
        material.SetTexture("_MaskMap", maskMap);
        material.SetFloat("_UseMask", maskMap != null ? 1f : 0f);
        material.SetFloat("_UseFaceValue", faceValue ? 1f : 0f);
        material.SetFloat("_AlphaCutoffEnable", alphaCutoff >= 0f ? 1f : 0f);
        material.SetFloat("_AlphaCutoff", Mathf.Max(0f, alphaCutoff));
        material.enableInstancing = true;
        HDMaterial.ValidateMaterial(material);
        EditorUtility.SetDirty(material);
        return material;
    }

    // --- Beech (Forest Environment F2, Forest_Environment.md) ------------------------------------------------------
    // The NatureManufacture pack's beech_tree_06 (mature, scaled to 12 m) and beech_tree_01 (young, 7.4 m), reworked in Blender
    // (Art/Blender_Work/world_tree_beech) into the tree art's four slots: bark, leaves, crown snow (copies of the upward leaf cards) and
    // branch snow, with each leaf card's drop value in UV1.x. Their materials are the game's own wind shader (not the pack's, whose
    // foliage shows magenta here) on the pack's bark textures and a pale copy of its leaf atlas, so SeasonalTrees can tint them through
    // the year. The prefabs go in Resources/Art, and BeechPrototypes adds them to the terrain at play time; the terrain asset is untouched.
    const string BeechPackTextures = "Assets/NatureManufacture Assets/Forest Environment Dynamic Nature/Beech Trees/Models/Textures/";

    [MenuItem("Homestead/Art/Build Beech Trees")]
    public static void BuildBeechTrees()
    {
        var foliageMask = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtFolder + "/Textures/Foliage Mask.png");
        int built = 0;
        if (BuildBeech("world_tree_beech", "T_beech_trunk_06", 0.3f, 6.5f, 0f, new[] { 0.25f, 0.08f, 0.004f }, foliageMask))
            built++;
        if (BuildBeech("world_tree_beech_young", "T_beech_bark_02", 0.12f, 4f, 0.7f, new[] { 0.16f, 0.05f, 0.005f }, foliageMask))
            built++;
        AssetDatabase.SaveAssets();
        Debug.Log($"[PropertyTerrainBuilder] Built {built} of 2 beech tree prefab(s).");
    }

    static bool BuildBeech(string species, string barkTextures, float trunkRadius, float trunkHeight, float winterKeep, float[] lodHeights,
                           Texture2D foliageMask)
    {
        string prefix = $"{TreeArtFolder}/{species}";
        var art = AssetDatabase.LoadAssetAtPath<GameObject>(prefix + "_model.fbx");
        var barkMap = AssetDatabase.LoadAssetAtPath<Texture2D>(BeechPackTextures + barkTextures + "_BC.tga");
        if (art == null || barkMap == null)
        {
            Debug.LogWarning($"[PropertyTerrainBuilder] {species}: the model or the pack's bark is missing, skipped.");
            return false;
        }

        // Summer as the other art trees; Fall copper-gold with a bronze share; the young ones' dead leaves pale tan all Winter.
        Color summer = Brighter(new Color(0.19f, 0.33f, 0.12f), ArtLeafTintBoost);
        Material bark = ArtTreeMaterial(species + "_bark", Color.white, 0.2f, -1f, false, 0f, barkMap,
            AssetDatabase.LoadAssetAtPath<Texture2D>(BeechPackTextures + barkTextures + "_N.tga"),
            AssetDatabase.LoadAssetAtPath<Texture2D>(BeechPackTextures + barkTextures + "_MaskMap.tga"));
        var leafMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TreeArtFolder + "/world_tree_beech_leaves_basecolor.png");
        var leafNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(BeechPackTextures + "T_beech_atlas_N.tga");
        Material leaves = ArtTreeMaterial(species + "_leaves", summer, 0.25f, 0f, true, TreeLeafFlutter, leafMap, leafNormal, null);
        Material crownSnow = ArtTreeMaterial(species + "_snow_leaves", new Color(0.95f, 0.96f, 1f), 0.3f, 1f, true, TreeLeafFlutter, leafMap, leafNormal, null);
        Material branchSnow = UseWind(LitMaterial("Tree Snow", new Color(0.9f, 0.92f, 0.95f), 0.3f, foliageMask, alphaCutoff: 1f), TreeLeafFlutter);

        var go = new GameObject(species);
        var parts = new List<Transform>();
        foreach (Transform part in art.transform)
            if (part.GetComponent<MeshFilter>() != null)
                parts.Add(part);
        parts.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        var lods = new List<LOD>();
        for (int i = 0; i < parts.Count; i++)
        {
            var child = new GameObject("LOD" + i);
            child.transform.SetParent(go.transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = parts[i].GetComponent<MeshFilter>().sharedMesh;
            var renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { bark, leaves, crownSnow, branchSnow };
            lods.Add(new LOD(lodHeights[Mathf.Min(i, lodHeights.Length - 1)], new Renderer[] { renderer }));
        }
        var group = go.AddComponent<LODGroup>();
        group.SetLODs(lods.ToArray());
        group.RecalculateBounds();

        var foliage = go.AddComponent<SeasonalFoliage>();
        foliage.springColor = Brighter(new Color(0.34f, 0.48f, 0.16f), ArtLeafTintBoost); // beech leaves come out a bright, fresh green
        foliage.summerColor = summer;
        foliage.fallColor = Brighter(new Color(0.7f, 0.42f, 0.1f), ArtLeafTintBoost);
        foliage.fallAltColor = Brighter(new Color(0.56f, 0.28f, 0.08f), ArtLeafTintBoost);
        foliage.winterKeep = winterKeep;
        foliage.winterColor = Brighter(new Color(0.6f, 0.46f, 0.28f), ArtLeafTintBoost);

        var trunk = go.AddComponent<CapsuleCollider>();
        trunk.radius = trunkRadius;
        trunk.height = trunkHeight;
        trunk.center = new Vector3(0f, trunkHeight / 2f, 0f);

        string path = prefix + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return true;
    }

    // --- Mike's tree species (TreeSpeciesRules, 2026-12-06) -------------------------------------------------------------
    // His generated Maple, Oak, Birch, Sycamore and Walnut trees, rebuilt in Blender (Art/Blender_Work/world_trees/tree_mike_bg.py) into
    // the tree art's four slots: bark and leaves split by colour, remeshed and baked from his model (the leaves baked pale so SeasonalTrees
    // tints them), crown snow, branch snow, and a drop value per clump of leaves in UV1.x. SpeciesPrototypes adds them at play time.
    sealed class SpeciesLook
    {
        public string id; public float trunkRadius; public float[] lods;
        public Color spring, summer, fall, fallAlt, winter; public float winterKeep;
    }

    static readonly SpeciesLook[] SpeciesLooks =
    {
        // Sugar maple: blazing orange-red, with yellow-orange ones among them.
        new SpeciesLook { id = "sugarmaple", trunkRadius = 0.26f, lods = new[] { 0.25f, 0.08f, 0.004f },
            spring = new Color(0.32f, 0.46f, 0.15f), summer = new Color(0.19f, 0.33f, 0.12f), fall = new Color(0.74f, 0.26f, 0.05f), fallAlt = new Color(0.8f, 0.52f, 0.07f) },
        // Oak: russet and deep red, holding some dead brown leaves into Winter.
        new SpeciesLook { id = "oak", trunkRadius = 0.22f, lods = new[] { 0.25f, 0.08f, 0.004f },
            spring = new Color(0.33f, 0.44f, 0.14f), summer = new Color(0.17f, 0.3f, 0.11f), fall = new Color(0.5f, 0.18f, 0.07f), fallAlt = new Color(0.52f, 0.32f, 0.1f),
            winterKeep = 0.2f, winter = new Color(0.48f, 0.34f, 0.2f) },
        // Birch: clear bright yellow.
        new SpeciesLook { id = "birch", trunkRadius = 0.22f, lods = new[] { 0.25f, 0.08f, 0.004f },
            spring = new Color(0.36f, 0.5f, 0.16f), summer = new Color(0.22f, 0.36f, 0.12f), fall = new Color(0.82f, 0.66f, 0.1f), fallAlt = new Color(0.74f, 0.56f, 0.08f) },
        // Sycamore: dull yellow-tan going brown.
        new SpeciesLook { id = "sycamore", trunkRadius = 0.3f, lods = new[] { 0.3f, 0.1f, 0.004f },
            spring = new Color(0.32f, 0.45f, 0.16f), summer = new Color(0.2f, 0.34f, 0.13f), fall = new Color(0.62f, 0.46f, 0.15f), fallAlt = new Color(0.5f, 0.34f, 0.12f) },
        // Black walnut: yellow, early.
        new SpeciesLook { id = "walnut", trunkRadius = 0.3f, lods = new[] { 0.25f, 0.08f, 0.004f },
            spring = new Color(0.34f, 0.47f, 0.16f), summer = new Color(0.2f, 0.34f, 0.12f), fall = new Color(0.74f, 0.64f, 0.14f), fallAlt = new Color(0.62f, 0.52f, 0.12f) },
    };

    [MenuItem("Homestead/Art/Build Species Trees")]
    static void BuildSpeciesTreesMenu() => BuildSpeciesTrees();

    public static string BuildSpeciesTrees()
    {
        var foliageMask = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtFolder + "/Textures/Foliage Mask.png");
        Material branchSnow = UseWind(LitMaterial("Tree Snow", new Color(0.9f, 0.92f, 0.95f), 0.3f, foliageMask, alphaCutoff: 1f), TreeLeafFlutter);
        var built = new List<string>();
        foreach (SpeciesLook look in SpeciesLooks)
            if (BuildSpecies(look, branchSnow))
                built.Add(look.id);
        AssetDatabase.SaveAssets();
        string report = $"[PropertyTerrainBuilder] Built {built.Count} of {SpeciesLooks.Length} species tree(s): {string.Join(", ", built)}";
        Debug.Log(report);
        return report;
    }

    static bool BuildSpecies(SpeciesLook look, Material branchSnow)
    {
        string species = "world_tree_" + look.id;
        string prefix = $"{TreeArtFolder}/{species}";
        var art = AssetDatabase.LoadAssetAtPath<GameObject>(prefix + "_model.fbx");
        if (art == null)
            return false;
        foreach (string map in new[] { "_bark_normal.png", "_leaves_normal.png" })
            if (AssetImporter.GetAtPath(prefix + map) is TextureImporter normal && normal.textureType != TextureImporterType.NormalMap)
            {
                normal.textureType = TextureImporterType.NormalMap;
                normal.SaveAndReimport();
            }

        float k = ArtLeafTintBoost;
        Material bark = ArtTreeMaterial(species + "_bark", Color.white, 0.15f, -1f, false, 0f,
            AssetDatabase.LoadAssetAtPath<Texture2D>(prefix + "_bark_basecolor.png"),
            AssetDatabase.LoadAssetAtPath<Texture2D>(prefix + "_bark_normal.png"), null);
        var leafMap = AssetDatabase.LoadAssetAtPath<Texture2D>(prefix + "_leaves_basecolor.png");
        var leafNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(prefix + "_leaves_normal.png");
        Material leaves = ArtTreeMaterial(species + "_leaves", Brighter(look.summer, k), 0.2f, 0f, true, TreeLeafFlutter, leafMap, leafNormal, null);
        Material crownSnow = ArtTreeMaterial(species + "_snow_leaves", new Color(0.95f, 0.96f, 1f), 0.3f, 1f, true, TreeLeafFlutter, leafMap, leafNormal, null);

        var go = new GameObject(species);
        var parts = new List<Transform>();
        foreach (Transform part in art.transform)
            if (part.GetComponent<MeshFilter>() != null)
                parts.Add(part);
        parts.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        var lods = new List<LOD>();
        for (int i = 0; i < parts.Count; i++)
        {
            var child = new GameObject("LOD" + i);
            child.transform.SetParent(go.transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = parts[i].GetComponent<MeshFilter>().sharedMesh;
            var renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { bark, leaves, crownSnow, branchSnow };
            lods.Add(new LOD(look.lods[Mathf.Min(i, look.lods.Length - 1)], new Renderer[] { renderer }));
        }
        var group = go.AddComponent<LODGroup>();
        group.SetLODs(lods.ToArray());
        group.RecalculateBounds();

        var foliage = go.AddComponent<SeasonalFoliage>();
        foliage.springColor = Brighter(look.spring, k);
        foliage.summerColor = Brighter(look.summer, k);
        foliage.fallColor = Brighter(look.fall, k);
        foliage.fallAltColor = Brighter(look.fallAlt, k);
        foliage.winterKeep = look.winterKeep;
        if (look.winterKeep > 0f)
            foliage.winterColor = Brighter(look.winter, k);

        var trunk = go.AddComponent<CapsuleCollider>();
        trunk.radius = look.trunkRadius;
        trunk.height = 6f;
        trunk.center = new Vector3(0f, 3f, 0f);

        string path = prefix + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return true;
    }

    // The tree art onto the existing tree prefabs, in place (same prefab files, so every placed tree swaps over).
    [MenuItem("Homestead/Art/Apply Tree Art")]
    public static void ApplyTreeArt()
    {
        var foliageMask = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtFolder + "/Textures/Foliage Mask.png");
        string[] names = { "Hardwood Broad", "Hardwood Tall", "Understory Shrub" };
        int applied = 0;
        for (int kind = 0; kind < names.Length; kind++)
        {
            if (TreeArtModel(kind) == null)
                continue;
            TreePrefab(names[kind], kind, foliageMask);
            applied++;
        }
        var terrain = Terrain.activeTerrain;
        if (terrain != null && terrain.terrainData != null)
        {
            terrain.terrainData.RefreshPrototypes();
            EditorUtility.SetDirty(terrain.terrainData);
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[PropertyTerrainBuilder] Tree art applied to {applied} tree prefab(s).");
    }

    sealed class MeshBuilder
    {
        const int Bark = 0, Leaves = 1, CrownSnow = 2, BranchSnow = 3;
        const float SnowLift = 0.05f; // snow caps sit just above the face they cover

        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int>[] submeshes;
        readonly System.Random faceRandom;

        public MeshBuilder(int submeshCount, System.Random faceRandom)
        {
            this.faceRandom = faceRandom;
            submeshes = new List<int>[submeshCount];
            for (int i = 0; i < submeshCount; i++)
                submeshes[i] = new List<int>();
        }

        // A random texel centre of the foliage mask: the whole face reads one value from it.
        Vector2 FaceValue()
        {
            int x = faceRandom.Next(FoliageMaskSize), y = faceRandom.Next(FoliageMaskSize);
            return new Vector2((x + 0.5f) / FoliageMaskSize, (y + 0.5f) / FoliageMaskSize);
        }

        // Flat-shaded triangle, wound to face away from `inside`. Returns its outward normal.
        Vector3 Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 inside, int submesh, Vector2 uv)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(normal, (a + b + c) / 3f - inside) < 0f)
            {
                (b, c) = (c, b);
                normal = -normal;
            }
            foreach (Vector3 v in new[] { a, b, c })
            {
                submeshes[submesh].Add(vertices.Count);
                vertices.Add(v);
                normals.Add(normal);
                uvs.Add(uv);
            }
            return normal;
        }

        // A face plus, if it faces up enough to hold snow, a snow cap just above it. Crown snow reuses its leaf's
        // value, so it only ever covers leaves that are still on the tree.
        void SnowableTriangle(Vector3 a, Vector3 b, Vector3 c, Vector3 inside, int submesh, int snowSubmesh, Vector2 uv)
        {
            Vector3 normal = Triangle(a, b, c, inside, submesh, uv);
            if (normal.y > 0.25f)
            {
                Vector3 lift = normal * SnowLift;
                Triangle(a + lift, b + lift, c + lift, inside, snowSubmesh, submesh == Leaves ? uv : FaceValue());
            }
        }

        public void Trunk(float height, float bottomRadius, float topRadius)
        {
            const int Sides = 7;
            for (int i = 0; i < Sides; i++)
            {
                Vector2 d0 = Dir(i * 360f / Sides), d1 = Dir((i + 1) * 360f / Sides);
                var b0 = new Vector3(d0.x * bottomRadius, -0.3f, d0.y * bottomRadius);
                var b1 = new Vector3(d1.x * bottomRadius, -0.3f, d1.y * bottomRadius);
                var t0 = new Vector3(d0.x * topRadius, height, d0.y * topRadius);
                var t1 = new Vector3(d1.x * topRadius, height, d1.y * topRadius);
                Triangle(b0, b1, t1, new Vector3(0f, height / 2f, 0f), Bark, Vector2.one * 0.5f);
                Triangle(b0, t1, t0, new Vector3(0f, height / 2f, 0f), Bark, Vector2.one * 0.5f);
            }
        }

        // Tapering limbs leaving the trunk between two heights, spiralling round it, angled up within `elevation`.
        public void Branches(int count, float lowest, float highest, Vector2 elevation, Vector2 length, float radius,
                             System.Random random)
        {
            const int Sides = 5;
            for (int i = 0; i < count; i++)
            {
                float t = count > 1 ? i / (count - 1f) : 0f;
                float azimuth = i * 137.5f + (float)random.NextDouble() * 20f;
                float lift = Mathf.Lerp(elevation.x, elevation.y, (float)random.NextDouble());
                float reach = Mathf.Lerp(length.x, length.y, (float)random.NextDouble());
                var start = new Vector3(0f, Mathf.Lerp(lowest, highest, t), 0f);
                Vector3 direction = Quaternion.Euler(-lift, azimuth, 0f) * Vector3.forward;
                Vector3 end = start + direction * reach;

                // Two axes across the limb.
                Vector3 side = Vector3.Cross(direction, Vector3.up).normalized;
                Vector3 up = Vector3.Cross(side, direction).normalized;
                Vector3 inside = (start + end) / 2f;
                for (int k = 0; k < Sides; k++)
                {
                    float a0 = k * Mathf.PI * 2f / Sides, a1 = (k + 1) * Mathf.PI * 2f / Sides;
                    Vector3 o0 = side * Mathf.Cos(a0) + up * Mathf.Sin(a0);
                    Vector3 o1 = side * Mathf.Cos(a1) + up * Mathf.Sin(a1);
                    Vector3 b0 = start + o0 * radius, b1 = start + o1 * radius;
                    Vector3 e0 = end + o0 * radius * 0.3f, e1 = end + o1 * radius * 0.3f;
                    SnowableTriangle(b0, b1, e1, inside, Bark, BranchSnow, Vector2.one * 0.5f);
                    SnowableTriangle(b0, e1, e0, inside, Bark, BranchSnow, Vector2.one * 0.5f);
                }
            }
        }

        // A lumpy, once-subdivided icosphere.
        public void Blob(Vector3 center, float radius, Vector3 scale, float jitter, System.Random random)
        {
            Icosphere(out List<Vector3> points, out List<int> faces);
            for (int i = 0; i < points.Count; i++)
            {
                float lump = 1f + jitter * ((float)random.NextDouble() * 2f - 1f);
                points[i] = center + Vector3.Scale(points[i] * radius * lump, scale);
            }
            for (int i = 0; i < faces.Count; i += 3)
                SnowableTriangle(points[faces[i]], points[faces[i + 1]], points[faces[i + 2]], center, Leaves, CrownSnow,
                                 FaceValue());
        }

        public Mesh ToMesh(string meshName)
        {
            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = submeshes.Length;
            for (int i = 0; i < submeshes.Length; i++)
                mesh.SetTriangles(submeshes[i], i);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    static void Icosphere(out List<Vector3> points, out List<int> faces)
    {
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        points = new List<Vector3>
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
        };
        int[] ico =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
        };

        var midpoints = new Dictionary<long, int>();
        var pointList = points;
        int Midpoint(int a, int b)
        {
            long key = ((long)Mathf.Min(a, b) << 32) | (uint)Mathf.Max(a, b);
            if (!midpoints.TryGetValue(key, out int index))
            {
                index = pointList.Count;
                pointList.Add((pointList[a] + pointList[b]) / 2f);
                midpoints[key] = index;
            }
            return index;
        }

        faces = new List<int>();
        for (int i = 0; i < ico.Length; i += 3)
        {
            int a = ico[i], b = ico[i + 1], c = ico[i + 2];
            int ab = Midpoint(a, b), bc = Midpoint(b, c), ca = Midpoint(c, a);
            faces.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
        }
        for (int i = 0; i < points.Count; i++)
            points[i] = points[i].normalized;
    }

    // --- Textures and materials --------------------------------------------------------------------------------

    const int TextureSize = 512;

    static Texture2D GrassTexture() => PaintTexture("Grass", (u, v) =>
    {
        float body = Fbm(u, v, 4, 5, 1);
        float blades = TileNoise(u, v, 128, 2);
        float dry = Fbm(u, v, 3, 3, 3);
        Color c = Color.Lerp(new Color(0.18f, 0.27f, 0.1f), new Color(0.3f, 0.42f, 0.17f), body * 0.7f + blades * 0.3f);
        return Color.Lerp(c, new Color(0.42f, 0.43f, 0.22f), Smooth(0.6f, 0.8f, dry) * 0.6f);
    });

    static Texture2D DirtTexture() => PaintTexture("Dirt", (u, v) =>
    {
        float body = Fbm(u, v, 4, 5, 4);
        Cellular(u, v, 40, 5, out float f1, out _, out int id);
        Color c = Color.Lerp(new Color(0.24f, 0.17f, 0.11f), new Color(0.38f, 0.29f, 0.19f), body);
        return f1 < 0.12f && Hash(id, 0, 6) > 0.6f ? Color.Lerp(c, new Color(0.45f, 0.4f, 0.33f), 0.6f) : c;
    });

    static Texture2D GravelTexture() => PaintTexture("Gravel", (u, v) =>
    {
        Cellular(u, v, 24, 7, out float f1, out float f2, out int id);
        float tone = Hash(id, 1, 8);
        Color stone = Color.Lerp(new Color(0.33f, 0.32f, 0.3f), new Color(0.55f, 0.53f, 0.49f), tone);
        stone *= 0.85f + 0.3f * TileNoise(u, v, 96, 9);
        return Color.Lerp(new Color(0.16f, 0.15f, 0.13f), stone, Smooth(0.02f, 0.09f, f2 - f1));
    });

    static Texture2D PaintTexture(string textureName, System.Func<float, float, Color> paint)
    {
        var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGB24, false);
        var pixels = new Color[TextureSize * TextureSize];
        for (int y = 0; y < TextureSize; y++)
        for (int x = 0; x < TextureSize; x++)
            pixels[y * TextureSize + x] = paint((x + 0.5f) / TextureSize, (y + 0.5f) / TextureSize);
        texture.SetPixels(pixels);

        string path = $"{ArtFolder}/Textures/{textureName}.png";
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.sRGBTexture = true;
        importer.mipmapEnabled = true;
        importer.maxTextureSize = TextureSize;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // One random value per texel: RGB a slight brightness variation per leaf face, alpha the face's drop/snow order
    // (0.02-0.98, so an alpha cutoff of 0 shows every face and 1 hides them all). Point-filtered and uncompressed so
    // each face reads its exact value.
    const int FoliageMaskSize = 64;

    static Texture2D FoliageMask()
    {
        var random = new System.Random(Seed + 50);
        var texture = new Texture2D(FoliageMaskSize, FoliageMaskSize, TextureFormat.RGBA32, false);
        for (int y = 0; y < FoliageMaskSize; y++)
        for (int x = 0; x < FoliageMaskSize; x++)
        {
            float shade = 0.8f + 0.2f * (float)random.NextDouble();
            float order = 0.02f + 0.96f * (float)random.NextDouble();
            texture.SetPixel(x, y, new Color(shade, shade, shade, order));
        }

        string path = $"{ArtFolder}/Textures/Foliage Mask.png";
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.sRGBTexture = false;
        importer.alphaIsTransparency = false;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static TerrainLayer MakeLayer(string layerName, Texture2D texture, float tileSize)
    {
        string path = $"{ArtFolder}/{layerName}.terrainlayer";
        var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (layer == null)
        {
            layer = new TerrainLayer();
            AssetDatabase.CreateAsset(layer, path);
        }
        layer.diffuseTexture = texture;
        layer.tileSize = new Vector2(tileSize, tileSize);
        layer.smoothness = 0f;
        layer.metallic = 0f;
        // The terrain art (Mike, 2026-11-19): when Textures/terrain_<layer>_basecolor, _normal and _mask exist (made by
        // Art/Blender_Work/world_terrain/gen_terrain_textures.py), the layer uses them instead of the plain generated colour.
        string art = $"{ArtFolder}/Textures/terrain_{layerName.ToLowerInvariant()}_";
        var artColour = AssetDatabase.LoadAssetAtPath<Texture2D>(art + "basecolor.png");
        if (artColour != null)
        {
            layer.diffuseTexture = artColour;
            layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(art + "normal.png");
            layer.maskMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(art + "mask.png");
            layer.normalScale = 1f;
            layer.smoothness = 1f;
            layer.maskMapRemapMin = Vector4.zero;
            layer.maskMapRemapMax = Vector4.one;
        }
        EditorUtility.SetDirty(layer);
        return layer;
    }

    // A project copy of HDRP's default terrain material, so terrain settings never write into the package.
    static Material TerrainMaterial()
    {
        string path = ArtFolder + "/Property Terrain.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null && GraphicsSettings.defaultRenderPipeline != null)
        {
            material = new Material(GraphicsSettings.defaultRenderPipeline.defaultTerrainMaterial);
            AssetDatabase.CreateAsset(material, path);
        }
        return material;
    }

    // Plants that sway (Mike, 2026-11-19): the wind shader graph takes the same property names as HDRP/Lit, so a tree material
    // keeps its colour, map and alpha cutoff (which SeasonalTrees drives). Every tree part uses one bend, measured against a
    // 15 m tree, so branches, leaves and snow stay together; leaves and crown snow add a small flutter.
    public const string WindShaderPath = "Assets/Shaders/HomesteadWindLit.shadergraph";
    public const float TreeWindHeight = 15f, TreeWindSway = 0.45f, TreeLeafFlutter = 0.04f;

    static Material UseWind(Material material, float flutter)
    {
        var wind = AssetDatabase.LoadAssetAtPath<Shader>(WindShaderPath);
        if (wind == null)
            return material;
        if (material.shader != wind)
            material.shader = wind;   // same-named properties carry over
        material.SetFloat("_WindHeight", TreeWindHeight);
        material.SetFloat("_WindSway", TreeWindSway);
        material.SetFloat("_WindFlutter", flutter);
        material.SetFloat("_UseMask", 0f);
        HDMaterial.ValidateMaterial(material);
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material LitMaterial(string materialName, Color color, float smoothness, Texture2D baseMap = null,
                                float alphaCutoff = -1f)
    {
        string path = $"{ArtFolder}/{materialName}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("HDRP/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetTexture("_BaseColorMap", baseMap);
        // Alpha clipping on means the variant is built even at a cutoff that shows everything.
        material.SetFloat("_AlphaCutoffEnable", alphaCutoff >= 0f ? 1f : 0f);
        material.SetFloat("_AlphaCutoff", Mathf.Max(0f, alphaCutoff));
        material.enableInstancing = true;
        HDMaterial.ValidateMaterial(material);
        EditorUtility.SetDirty(material);
        return material;
    }

    // --- Helpers -----------------------------------------------------------------------------------------------

    // Nearest distance from each grid point to a polyline, and which polyline point is closest.
    sealed class DistanceField
    {
        public readonly float[] Distance;
        public readonly int[] Nearest;
        readonly int res;
        readonly float cell, offset;

        public DistanceField(int res, float cell, float offset)
        {
            this.res = res;
            this.cell = cell;
            this.offset = offset;
            Distance = new float[res * res];
            Nearest = new int[res * res];
            for (int i = 0; i < Distance.Length; i++)
                Distance[i] = float.MaxValue;
        }

        public Vector2 Position(int x, int z) => Origin + new Vector2((x + offset) * cell, (z + offset) * cell);

        public int Index(Vector2 p)
        {
            int x = Mathf.Clamp((int)((p.x - Origin.x) / cell - offset + 0.5f), 0, res - 1);
            int z = Mathf.Clamp((int)((p.y - Origin.y) / cell - offset + 0.5f), 0, res - 1);
            return z * res + x;
        }

        public void Stamp(List<Vector2> line, float reach)
        {
            for (int i = 0; i + 1 < line.Count; i++)
            {
                Vector2 a = line[i], b = line[i + 1];
                Vector2 min = Vector2.Min(a, b) - Vector2.one * reach, max = Vector2.Max(a, b) + Vector2.one * reach;
                int x0 = Mathf.Max(0, (int)((min.x - Origin.x) / cell - offset));
                int x1 = Mathf.Min(res - 1, (int)((max.x - Origin.x) / cell - offset) + 1);
                int z0 = Mathf.Max(0, (int)((min.y - Origin.y) / cell - offset));
                int z1 = Mathf.Min(res - 1, (int)((max.y - Origin.y) / cell - offset) + 1);
                Vector2 ab = b - a;
                float lengthSq = Mathf.Max(ab.sqrMagnitude, 1e-6f);
                for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 p = Position(x, z);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSq);
                    float d = Vector2.Distance(p, a + ab * t);
                    int k = z * res + x;
                    if (d < Distance[k])
                    {
                        Distance[k] = d;
                        Nearest[k] = t < 0.5f ? i : i + 1;
                    }
                }
            }
        }
    }

    static List<Vector2> CatmullRom(IList<Vector2> control, float step)
    {
        var points = new List<Vector2> { control[0] };
        for (int i = 0; i + 1 < control.Count; i++)
        {
            Vector2 p0 = control[Mathf.Max(i - 1, 0)], p1 = control[i], p2 = control[i + 1];
            Vector2 p3 = control[Mathf.Min(i + 2, control.Count - 1)];
            int samples = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(p1, p2) / step));
            for (int s = 1; s <= samples; s++)
            {
                float t = s / (float)samples;
                points.Add(0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * (t * t) +
                                   (3f * p1 - p0 - 3f * p2 + p3) * (t * t * t)));
            }
        }
        return points;
    }

    // Perlin noise in -1..1.
    static float Noise(Vector2 p, float frequency, int channel)
    {
        Vector2 o = noiseOffsets[channel % noiseOffsets.Length];
        return Mathf.PerlinNoise(p.x * frequency + o.x, p.y * frequency + o.y) * 2f - 1f;
    }

    static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));

    // Smooth dome: 1 at the centre, 0 at `radius`.
    static float Bump(float distance, float radius) =>
        distance >= radius ? 0f : 0.5f + 0.5f * Mathf.Cos(Mathf.PI * distance / radius);

    static Vector2 Dir(float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

    static Vector2 Rotate(Vector2 v, float degrees)
    {
        float c = Mathf.Cos(degrees * Mathf.Deg2Rad), s = Mathf.Sin(degrees * Mathf.Deg2Rad);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }

    // Tileable noise for the terrain textures, 0..1.
    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + (seed + Seed) * 982451653);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777216f;
        }
    }

    static float TileNoise(float u, float v, int period, int seed)
    {
        float x = u * period, y = v * period;
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = Mathf.SmoothStep(0f, 1f, x - x0), fy = Mathf.SmoothStep(0f, 1f, y - y0);
        float Corner(int cx, int cy) => Hash(((cx % period) + period) % period, ((cy % period) + period) % period, seed);
        return Mathf.Lerp(Mathf.Lerp(Corner(x0, y0), Corner(x0 + 1, y0), fx),
                          Mathf.Lerp(Corner(x0, y0 + 1), Corner(x0 + 1, y0 + 1), fx), fy);
    }

    static float Fbm(float u, float v, int basePeriod, int octaves, int seed)
    {
        float sum = 0f, amplitude = 0.5f, total = 0f;
        for (int i = 0; i < octaves; i++)
        {
            sum += TileNoise(u, v, basePeriod << i, seed + i) * amplitude;
            total += amplitude;
            amplitude *= 0.5f;
        }
        return sum / total;
    }

    // Distances to the nearest and second-nearest scattered point (wrapping), and the nearest point's cell id.
    static void Cellular(float u, float v, int period, int seed, out float f1, out float f2, out int id)
    {
        float x = u * period, y = v * period;
        int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
        f1 = f2 = float.MaxValue;
        id = 0;
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            int wx = ((cx + dx) % period + period) % period, wy = ((cy + dy) % period + period) % period;
            float px = cx + dx + Hash(wx, wy, seed), py = cy + dy + Hash(wx, wy, seed + 1);
            float d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
            if (d < f1)
            {
                f2 = f1;
                f1 = d;
                id = wy * period + wx;
            }
            else if (d < f2)
            {
                f2 = d;
            }
        }
    }

    // Overwrites an existing asset in place, so prefabs and scene objects already pointing at it stay linked.
    static T SaveAsset<T>(T asset, string path) where T : Object
    {
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
        EditorUtility.CopySerialized(asset, existing);
        existing.name = Path.GetFileNameWithoutExtension(path);
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(asset);
        return existing;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
