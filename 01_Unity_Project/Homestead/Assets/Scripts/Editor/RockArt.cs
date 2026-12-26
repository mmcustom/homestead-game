using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

// The rock art (Mike, 2026-12-25, docs/superpowers/specs/2026-12-25-rock-art-and-spring-cascade-design.md).
// Homestead > Art > Build Rock Art turns the owned pack rocks into the mesh assets StonePlacer's stones and outcrop boulders use:
//   Rock A, B, C (every loose stone): NatureManufacture beech forest stones 5, 14 and 1 (their LOD1, small and many) on Stone.mat,
//   which takes the pack's forest-stone material; StoneBank.mat (the pack's leaf-covered version) for stones by the water.
//   Boulder TD B, NM 1, TD C, NM 6 (the South Ridge outcrop): Terrain Demo Rock B and C on their own materials, and stones 1 and 6.
// Each mesh is laid flat (thinnest side down, longest side along x), scaled to 1 across and set with its bottom at -0.17 — the size
// the placer has always expected — so stones already placed take the new art without moving. Mike's Blender rocks stay as fallback.
public static class RockArt
{
    public const string ArtFolder = "Assets/Art/Rocks";
    const string NM = "Assets/NatureManufacture Assets/Forest Environment Dynamic Nature/Rocks/";
    const string TD = "Assets/TerrainDemoScene_HDRP/Prefabs/Rocks/";
    public const string StonePath = ArtFolder + "/Stone.mat", BankPath = ArtFolder + "/StoneBank.mat";

    // name, source FBX, source mesh, material (null = Stone.mat)
    static readonly (string name, string fbx, string mesh, string material)[] Sources =
    {
        ("Rock A", NM + "Models/beech_forest_stones_01_5.fbx", "beech_forest_stones_01_5_LOD1", null),
        ("Rock B", NM + "Models/beech_forest_stones_01_14.fbx", "beech_forest_stones_01_14_LOD1", null),
        ("Rock C", NM + "Models/beech_forest_stones_01_1.fbx", "beech_forest_stones_01_1_LOD1", null),
        ("Boulder TD B", TD + "Models/Rock_B_01.fbx", "Rock_B_01_LOD00", TD + "Materials/Rock_B.mat"),
        ("Boulder NM 1", NM + "Models/beech_forest_stones_01_1.fbx", "beech_forest_stones_01_1_LOD0", null),
        ("Boulder TD C", TD + "Models/Rock_C_01.fbx", "Rock_C_01_LOD00", TD + "Materials/Rock_C.mat"),
        ("Boulder NM 6", NM + "Models/beech_forest_stones_01_6.fbx", "beech_forest_stones_01_6_LOD0", null),
    };
    static readonly string[] BoulderNames = { "Boulder TD B", "Boulder NM 1", "Boulder TD C", "Boulder NM 6" };

    public static int BoulderCount => BoulderNames.Length;
    public static Mesh BoulderMesh(int i) => AssetDatabase.LoadAssetAtPath<Mesh>($"{ArtFolder}/{BoulderNames[i]}.asset");
    public static Material BoulderMaterial(int i)
    {
        foreach (var s in Sources)
            if (s.name == BoulderNames[i])
                return AssetDatabase.LoadAssetAtPath<Material>(s.material ?? StonePath);
        return null;
    }
    public static Mesh LooseMesh(int i) => AssetDatabase.LoadAssetAtPath<Mesh>($"{ArtFolder}/Rock {(char)('A' + i)}.asset");

    // True when every pack the art needs is in the project (so callers can fall back to the old rocks when it isn't).
    public static bool PacksPresent()
    {
        foreach (var s in Sources)
            if (AssetDatabase.LoadAssetAtPath<GameObject>(s.fbx) == null)
                return false;
        return true;
    }

    // The pack art onto the stones and outcrop already in the scene, without moving, renaming or re-numbering anything:
    // each loose stone keeps its Rock A/B/C slot (those assets now hold the pack stones) and takes StoneBank.mat when it lies by
    // the water, Stone.mat otherwise; boulder i takes the mix's rock i % 4 with its material, and its collider follows the new shape.
    public static void ApplyToScene(Transform stonesRoot, Transform outcropRoot, System.Func<Vector3, bool> nearWater)
    {
        Material stone = AssetDatabase.LoadAssetAtPath<Material>(StonePath), bank = AssetDatabase.LoadAssetAtPath<Material>(BankPath);
        if (stonesRoot != null)
            foreach (Transform t in stonesRoot)
            {
                var renderer = t.GetComponent<MeshRenderer>();
                if (renderer == null)
                    continue;
                Material wanted = nearWater(t.position) ? bank : stone;
                if (renderer.sharedMaterial != wanted)
                {
                    Undo.RecordObject(renderer, "Apply Rock Art");
                    renderer.sharedMaterial = wanted;
                }
            }
        if (outcropRoot != null)
        {
            int i = 0;
            foreach (Transform b in outcropRoot)
            {
                var filter = b.GetComponent<MeshFilter>();
                if (filter == null || !b.name.StartsWith("Boulder"))
                    continue;
                Mesh mesh = BoulderMesh(i % BoulderCount);
                Material material = BoulderMaterial(i % BoulderCount);
                i++;
                Undo.RecordObject(filter, "Apply Rock Art");
                filter.sharedMesh = mesh;
                var renderer = b.GetComponent<MeshRenderer>();
                Undo.RecordObject(renderer, "Apply Rock Art");
                renderer.sharedMaterial = material;
                var collider = b.GetComponent<MeshCollider>();
                if (collider != null)
                {
                    Undo.RecordObject(collider, "Apply Rock Art");
                    collider.sharedMesh = mesh;
                }
            }
        }
    }

    public const string LedgePrefab = TD + "Rock_D.prefab";
    public const string RockFaceName = "Rock Face";
    const float LedgeUphill = 3f, LedgeExposed = 2.5f, LedgeMinSink = 0.3f;

    // Where the South Ridge rock face goes: LedgeUphill metres uphill of the outcrop's centre, its long side (local x) across the slope
    // and its face (local +z) downhill, with `exposed` metres of it above the ground. ledgeBounds are the ledge's bounds placed at the
    // origin unturned.
    public static (Vector3 position, Quaternion rotation) LedgePose(Vector3 site, Vector3 downhill, float groundY, Bounds ledgeBounds, float exposed)
    {
        downhill.y = 0f;
        downhill = downhill.sqrMagnitude > 0.0001f ? downhill.normalized : Vector3.forward;
        Vector3 position = site - downhill * LedgeUphill;
        position.y = groundY + exposed - ledgeBounds.max.y;
        return (position, Quaternion.LookRotation(downhill, Vector3.up));
    }

    // The ledge's height: `exposed` metres showing over the ground at its centre, but never so high that its bottom comes within
    // LedgeMinSink of the lowest ground under its footprint (a slope's downhill edge or a ridge's ends), so the underside never shows.
    public static float LedgeHeight(float centreGround, float lowestGround, Bounds ledgeBounds, float exposed) =>
        Mathf.Min(centreGround + exposed - ledgeBounds.max.y, lowestGround - LedgeMinSink - ledgeBounds.min.y);

    // The Terrain Demo ledge (with its LODs and collider) as the outcrop's child "Rock Face", replacing any earlier one. The outcrop's
    // root faces downhill (StonePlacer), so its forward is the slope's fall. Being under the outcrop, it is mined with it.
    public static GameObject PlaceLedge(Transform outcropRoot, Terrain terrain)
    {
        Transform old = outcropRoot.Find(RockFaceName);
        while (old != null)
        {
            Undo.DestroyObjectImmediate(old.gameObject);
            old = outcropRoot.Find(RockFaceName);
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LedgePrefab);
        if (prefab == null)
            return null;
        var face = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(face, "Place Rock Face");
        face.name = RockFaceName;
        face.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Bounds bounds = RendererBounds(face);

        Vector3 downhill = outcropRoot.forward;
        Vector3 spot = outcropRoot.position - new Vector3(downhill.x, 0f, downhill.z).normalized * LedgeUphill;
        float ground = terrain.SampleHeight(spot) + terrain.transform.position.y;
        float exposed = Mathf.Min(LedgeExposed, bounds.size.y - LedgeMinSink);
        var (position, rotation) = LedgePose(outcropRoot.position, downhill, ground, bounds, exposed);
        // The lowest ground under the turned footprint: its four corners, edge middles and centre.
        float lowest = ground;
        for (int i = -1; i <= 1; i++)
            for (int k = -1; k <= 1; k++)
            {
                Vector3 local = new Vector3(bounds.center.x + i * bounds.extents.x, 0f, bounds.center.z + k * bounds.extents.z);
                Vector3 world = new Vector3(position.x, 0f, position.z) + rotation * local;
                lowest = Mathf.Min(lowest, terrain.SampleHeight(world) + terrain.transform.position.y);
            }
        position.y = LedgeHeight(ground, lowest, bounds, exposed);
        face.transform.SetParent(outcropRoot, true);
        face.transform.SetPositionAndRotation(position, rotation);
        GameObjectUtility.SetStaticEditorFlags(face, StaticEditorFlags.BatchingStatic);
        return face;
    }

    static Bounds RendererBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers)
            b.Encapsulate(r.bounds);
        return b;
    }

    // By the creek or pond: open water within 4 m of the stone in any of eight directions (or under it).
    public static bool NearWater(Vector3 p)
    {
        if (Animal.IsOverWater(p, out _))
            return true;
        for (int k = 0; k < 8; k++)
        {
            float a = k * Mathf.PI / 4f;
            if (Animal.IsOverWater(p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 4f, out _))
                return true;
        }
        return false;
    }

    [MenuItem("Homestead/Art/Build Rock Art")]
    public static void BuildAssets()
    {
        if (!PacksPresent())
        {
            Debug.LogError("[RockArt] The NatureManufacture Forest Environment and Terrain Demo Scene HDRP rocks are needed.");
            return;
        }
        if (!AssetDatabase.IsValidFolder(ArtFolder))
            AssetDatabase.CreateFolder("Assets/Art", "Rocks");
        foreach (var s in Sources)
        {
            Build(s);
            if (s.material != null)
                Instanced(AssetDatabase.LoadAssetAtPath<Material>(s.material));
        }
        CopyMaterial(NM + "Models/Materials/M_beech_forest_stones_01.mat", StonePath);
        CopyMaterial(NM + "Models/Materials/M_beech_forest_stones_01_Blend_Leaves.mat", BankPath);
        BuildPileAndItemStones();
        AssetDatabase.SaveAssets();
        Debug.Log("[RockArt] Rock A, B, C, the four boulders, Stone.mat, StoneBank.mat, the pile stones and the Stone item built from the pack rocks.");
    }

    public const string PileStoneA = "Assets/Resources/Art/stone_pile_a.prefab", PileStoneB = "Assets/Resources/Art/stone_pile_b.prefab";
    public const string ItemStonePrefab = "Assets/Resources/Art/item_stone.prefab", ItemStoneMesh = ArtFolder + "/Item Stone.asset";

    // The pile stones (WoodPile's swap points: Rock B and Rock A on Stone.mat, no collider) and the carried Stone's model (stone 14 at
    // the old item's size, 0.213 m across, sitting on its base), put into the existing item_stone prefab so everything using it keeps its link.
    static void BuildPileAndItemStones()
    {
        Material stone = AssetDatabase.LoadAssetAtPath<Material>(StonePath);
        foreach ((string path, string mesh) in new[] { (PileStoneA, "Rock B"), (PileStoneB, "Rock A") })
        {
            var go = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            go.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{ArtFolder}/{mesh}.asset");
            go.AddComponent<MeshRenderer>().sharedMaterial = stone;
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        (Mesh source, Matrix4x4 node) = Find(NM + "Models/beech_forest_stones_01_14.fbx", "beech_forest_stones_01_14_LOD0");
        Mesh item = Normalise(source, node, ItemStoneMesh, "Item Stone", width: 0.213f, bottom: 0f);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ItemStonePrefab) == null)
            return;
        GameObject contents = PrefabUtility.LoadPrefabContents(ItemStonePrefab);
        try
        {
            MeshFilter body = contents.GetComponentInChildren<MeshFilter>(true);
            body.sharedMesh = item;
            body.GetComponent<MeshRenderer>().sharedMaterial = stone;
            PrefabUtility.SaveAsPrefabAsset(contents, ItemStonePrefab);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    // One named rock (Rock A, Boulder NM 6, ...) built from its pack mesh and returned; StonePlacer uses this so Place Stone keeps the
    // pack art. Null when the name isn't one of ours.
    public static Mesh EnsureBuilt(string name)
    {
        foreach (var s in Sources)
            if (s.name == name)
                return Build(s);
        return null;
    }

    public const float BoulderTop = 0.5f;

    static Mesh Build((string name, string fbx, string mesh, string material) s)
    {
        (Mesh source, Matrix4x4 node) = Find(s.fbx, s.mesh);
        bool boulder = s.name.StartsWith("Boulder");
        return Normalise(source, node, $"{ArtFolder}/{s.name}.asset", s.name, top: boulder ? BoulderTop : (float?)null);
    }

    // Stone.mat and StoneBank.mat from the pack's materials; returns Stone.mat.
    public static Material EnsureMaterials()
    {
        CopyMaterial(NM + "Models/Materials/M_beech_forest_stones_01.mat", StonePath);
        CopyMaterial(NM + "Models/Materials/M_beech_forest_stones_01_Blend_Leaves.mat", BankPath);
        return AssetDatabase.LoadAssetAtPath<Material>(StonePath);
    }

    // The named mesh inside an FBX and its node's transform from the model's root (the FBX import's axis turn lives there).
    static (Mesh, Matrix4x4) Find(string fbx, string meshName)
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            if (mf.sharedMesh != null && mf.sharedMesh.name == meshName)
                return (mf.sharedMesh, root.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix);
        throw new System.Exception($"[RockArt] {meshName} not found in {fbx}");
    }

    // Copies the mesh with node applied, turned so its thinnest side is down and longest along x, scaled to `width` across x,
    // centred on x/z with its bottom at `bottom`; saves (or overwrites, keeping the asset's GUID) at assetPath.
    // With `top` given the mesh is set by its top instead (boulders: StonePlacer sinks them 30% of their size, so a flat boulder set by
    // its bottom would end up under the ground; set by its top it shows as much as the old rocks did).
    public static Mesh Normalise(Mesh source, Matrix4x4 node, string assetPath, string name, float width = 1f, float bottom = -0.17f,
                                 float? top = null)
    {
        Vector3[] v = source.vertices, n = source.normals;
        Vector4[] t = source.tangents;
        for (int i = 0; i < v.Length; i++)
            v[i] = node.MultiplyPoint3x4(v[i]);
        for (int i = 0; i < n.Length; i++)
            n[i] = node.MultiplyVector(n[i]).normalized;
        for (int i = 0; i < t.Length; i++)
        {
            Vector3 d = node.MultiplyVector(new Vector3(t[i].x, t[i].y, t[i].z)).normalized;
            t[i] = new Vector4(d.x, d.y, d.z, t[i].w);
        }

        Matrix4x4 lay = LayFlat(Bounds(v).size);
        for (int i = 0; i < v.Length; i++) v[i] = lay.MultiplyPoint3x4(v[i]);
        for (int i = 0; i < n.Length; i++) n[i] = lay.MultiplyVector(n[i]);
        for (int i = 0; i < t.Length; i++)
        {
            Vector3 d = lay.MultiplyVector(new Vector3(t[i].x, t[i].y, t[i].z));
            t[i] = new Vector4(d.x, d.y, d.z, t[i].w);
        }

        Bounds b = Bounds(v);
        float s = width / b.size.x;
        float y = top.HasValue ? top.Value - b.max.y * s : bottom - b.min.y * s;
        var offset = new Vector3(-b.center.x * s, y, -b.center.z * s);
        for (int i = 0; i < v.Length; i++)
            v[i] = v[i] * s + offset;

        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        bool created = mesh == null;
        if (created)
            mesh = new Mesh();
        mesh.Clear();
        mesh.name = name;
        mesh.indexFormat = source.indexFormat;
        mesh.vertices = v;
        if (n.Length == v.Length) mesh.normals = n;
        if (t.Length == v.Length) mesh.tangents = t;
        mesh.uv = source.uv;
        if (source.uv2 != null && source.uv2.Length == v.Length) mesh.uv2 = source.uv2;
        if (source.colors != null && source.colors.Length == v.Length) mesh.colors = source.colors;
        mesh.subMeshCount = 1;
        mesh.triangles = source.triangles;
        mesh.RecalculateBounds();
        if (created)
            AssetDatabase.CreateAsset(mesh, assetPath);
        else
            EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // A pure rotation taking the thinnest axis to y and the longest to x (the middle to z), keeping handedness.
    public static Matrix4x4 LayFlat(Vector3 size)
    {
        int[] order = { 0, 1, 2 };
        System.Array.Sort(order, (a, b) => size[b].CompareTo(size[a])); // longest first
        int longest = order[0], middle = order[1], thinnest = order[2];
        var m = Matrix4x4.zero;
        m[0, longest] = 1f;  // new x <- old longest
        m[1, thinnest] = 1f; // new y <- old thinnest
        m[2, middle] = 1f;   // new z <- old middle
        m[3, 3] = 1f;
        if (m.determinant < 0f)
            m[2, middle] = -1f;
        return m;
    }

    static Bounds Bounds(Vector3[] v)
    {
        var b = new Bounds(v[0], Vector3.zero);
        foreach (Vector3 p in v)
            b.Encapsulate(p);
        return b;
    }

    // Copies a pack material onto ours, keeping ours' GUID so everything already pointing at it updates.
    static void CopyMaterial(string sourcePath, string path)
    {
        var source = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(source);
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = source.shader;
        material.CopyPropertiesFromMaterial(source);
        Instanced(material);
    }

    static void Instanced(Material material)
    {
        material.enableInstancing = true;
        try { HDMaterial.ValidateMaterial(material); } catch (System.Exception) { /* shader-graph materials validate themselves */ }
        EditorUtility.SetDirty(material);
    }
}
