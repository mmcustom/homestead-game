using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

// Homestead > Place Spring Cascade (Mike, 2026-12-25, docs/superpowers/specs/2026-12-25-rock-art-and-spring-cascade-design.md): where the
// spring comes up in Spring Hollow, a short face of mossy rocks on its upstream side, a thin trickle falling about 1.2 m off its lip into the
// pool (drawn at play time by SpringCascade), the sound of running water, and mossy stones along the first stretch of the creek.
// Looks and sound only: nothing here changes water, drinking or the creek. Re-running replaces the previous cascade.
public static class SpringCascadePlacer
{
    public const string RootName = "Spring Cascade";
    const string NM = "Assets/NatureManufacture Assets/Forest Environment Dynamic Nature/Rocks/Prefabs/";
    const string TD = "Assets/TerrainDemoScene_HDRP/Prefabs/Rocks/";
    static readonly string[] FacePrefabs =
    {
        NM + "prefab_beech_forest_stones_01_10.prefab", NM + "prefab_beech_forest_stones_01_2.prefab", TD + "Rock_C_01.prefab",
        NM + "prefab_beech_forest_stones_01_2.prefab", NM + "prefab_beech_forest_stones_01_10.prefab",
    };
    static readonly string[] BankPrefabs = { NM + "prefab_beech_forest_stones_01_14.prefab", NM + "prefab_beech_forest_stones_01_1.prefab" };
    const string WaterClip = "Assets/Audio/Ambient/Water.wav";

    public const float Radius = 3.5f, Spread = 100f, LipAboveWater = 1.2f, Sink = 0.2f, SoundRange = 25f;
    const int CreekStones = 6;

    // PropertyTerrainBuilder's Spring Hollow centre and the creek's first bend below it.
    static readonly Vector2 SpringCenter = new Vector2(-15f, 115f);
    static readonly Vector2 FirstBend = new Vector2(-35f, 92f);

    [MenuItem("Homestead/Place Spring Cascade")]
    public static void Place()
    {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            Debug.LogError("[SpringCascade] Needs the property terrain in the open scene.");
            return;
        }
        float ground = terrain.SampleHeight(new Vector3(SpringCenter.x, 0f, SpringCenter.y)) + terrain.transform.position.y;
        float water = Animal.IsOverWater(new Vector3(SpringCenter.x, ground + 0.5f, SpringCenter.y), out float level) ? level : ground;
        GameObject root = Build(terrain, SpringCenter, FirstBend - SpringCenter, water);
        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log($"[SpringCascade] Placed at the spring (water at {water:F2} m).");
    }

    // count points on an arc of Radius round the spring, centred on the side away from the creek, Spread degrees end to end.
    public static Vector2[] FacePoints(Vector2 spring, Vector2 downstream, int count)
    {
        Vector2 up = -downstream.normalized;
        float centre = Mathf.Atan2(up.y, up.x) * Mathf.Rad2Deg;
        var points = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            float a = (centre - Spread / 2f + Spread * (count == 1 ? 0.5f : i / (float)(count - 1))) * Mathf.Deg2Rad;
            points[i] = spring + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Radius;
        }
        return points;
    }

    public static GameObject Build(Terrain terrain, Vector2 spring, Vector2 downstream, float waterLevel)
    {
        GameObject old = GameObject.Find(RootName);
        while (old != null)
        {
            Undo.DestroyObjectImmediate(old);
            old = GameObject.Find(RootName);
        }
        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Place Spring Cascade");
        root.transform.position = new Vector3(spring.x, waterLevel, spring.y);
        var face = new GameObject("Face").transform;
        face.SetParent(root.transform, false);
        var creek = new GameObject("Creek Stones").transform;
        creek.SetParent(root.transform, false);

        // The face: each rock scaled so its top stands LipAboveWater over the pool, sunk Sink into the ground, turned toward the spring.
        Vector2[] points = FacePoints(spring, downstream, FacePrefabs.Length);
        float lipTop = waterLevel + LipAboveWater;
        for (int i = 0; i < points.Length; i++)
        {
            float ground = Ground(terrain, points[i]);
            float height = Mathf.Max(0.6f, lipTop - ground + Sink + -0.15f * Mathf.Abs(i - 2));
            Vector2 toSpring = spring - points[i];
            GameObject rock = Rock(FacePrefabs[i], face, points[i], ground, height, Mathf.Atan2(toSpring.x, toSpring.y) * Mathf.Rad2Deg + i * 37f, null);
            MakeSolid(rock);
        }

        // The lip: just in front of the middle rock, where the trickle leaves the face.
        Vector2 middle = points[points.Length / 2];
        Vector2 lipFlat = middle + (spring - middle).normalized * 0.6f;
        var lip = new GameObject("Lip").transform;
        lip.SetParent(root.transform, false);
        lip.position = new Vector3(lipFlat.x, lipTop - 0.1f, lipFlat.y);

        // Mossy stones along the first stretch of the creek, alternately on each bank.
        Material bank = AssetDatabase.LoadAssetAtPath<Material>(RockArt.BankPath);
        Vector2 along = downstream.normalized, side = new Vector2(-along.y, along.x);
        for (int i = 0; i < CreekStones; i++)
        {
            Vector2 p = spring + along * (Radius + 2f + i * 2f) + side * ((i % 2 == 0 ? 1f : -1f) * (1.6f + 0.3f * (i % 3)));
            float ground = Ground(terrain, p);
            Rock(BankPrefabs[i % BankPrefabs.Length], creek, p, ground, 0.35f + 0.1f * (i % 3), i * 71f, bank);
        }

        // The sound of running water at the lip.
        var sound = new GameObject("Cascade Sound").AddComponent<AudioSource>();
        sound.transform.SetParent(root.transform, false);
        sound.transform.position = lip.position;
        sound.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(WaterClip);
        sound.loop = true;
        sound.playOnAwake = true;
        sound.spatialBlend = 1f;
        sound.rolloffMode = AudioRolloffMode.Linear;
        sound.minDistance = 2f;
        sound.maxDistance = SoundRange;
        sound.volume = 0.8f;
        sound.outputAudioMixerGroup = AmbientGroup();

        var cascade = root.AddComponent<SpringCascade>();
        cascade.Setup(lip, waterLevel);
        return root;
    }

    static float Ground(Terrain terrain, Vector2 p) => terrain.SampleHeight(new Vector3(p.x, 0f, p.y)) + terrain.transform.position.y;

    // A pack rock (with its LODs) scaled so its height is `height`, sunk Sink into the ground at p, turned `yaw` degrees.
    static GameObject Rock(string prefabPath, Transform parent, Vector2 p, float ground, float height, float yaw, Material material)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        var rock = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        rock.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, yaw, 0f));
        rock.transform.localScale = Vector3.one;
        Bounds b = Bounds(rock);
        float s = height / Mathf.Max(0.01f, b.size.y);
        rock.transform.localScale = Vector3.one * s;
        rock.transform.position = new Vector3(p.x, ground - Sink - b.min.y * s, p.y);
        rock.transform.SetParent(parent, true);
        if (material != null)
            foreach (Renderer r in rock.GetComponentsInChildren<Renderer>())
                r.sharedMaterial = material;
        GameObjectUtility.SetStaticEditorFlags(rock, StaticEditorFlags.BatchingStatic);
        return rock;
    }

    // Some pack prefabs (the Terrain Demo rocks) come without a collider: give the most detailed mesh one so the player can't walk through.
    static void MakeSolid(GameObject rock)
    {
        foreach (Collider c in rock.GetComponentsInChildren<Collider>())
            if (c.enabled && !c.isTrigger)
                return;
        MeshFilter best = null;
        LODGroup group = rock.GetComponent<LODGroup>();
        if (group != null && group.GetLODs().Length > 0)
            foreach (Renderer r in group.GetLODs()[0].renderers)
                if (r != null && r.GetComponent<MeshFilter>() != null) { best = r.GetComponent<MeshFilter>(); break; }
        if (best == null)
            best = rock.GetComponentInChildren<MeshFilter>();
        if (best != null)
            best.gameObject.AddComponent<MeshCollider>().sharedMesh = best.sharedMesh;
    }

    static Bounds Bounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers)
            b.Encapsulate(r.bounds);
        return b;
    }

    // The game's Ambient mixer group, so the cascade follows the ambient volume setting like the other water sounds.
    static AudioMixerGroup AmbientGroup()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:AudioMixer"))
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(AssetDatabase.GUIDToAssetPath(guid));
            foreach (AudioMixerGroup g in mixer.FindMatchingGroups("Ambient"))
                if (g.name == "Ambient")
                    return g;
        }
        return null;
    }
}
