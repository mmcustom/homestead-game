using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Forest F4 (Forest_Environment.md, Mike 2026-11-30): Homestead > Build the Horizon puts a "Horizon" object in the open World scene:
//   Wooded foothills: a generated ground mesh from the property's edge out to 1.8 km, meeting the terrain's edge height there and rising
//     into hills, higher toward the north. Its forest-canopy texture and material are generated too (Assets/Art/Horizon, in Git), so the
//     foothills work on any machine.
//   The range: seven of the Winter Background Mountains pack's mountains, 2 to 3.3 km to the north, stretched taller. For each one, two
//     more looks of its texture are made into Resources/Art (snow only down to the middle slopes, and only on the peaks), by taking the
//     snow off the texture below a snow line worked out from the mountain's own heights. Needs the pack (Mike's PC only).
//   HorizonSeasons on the root picks the look and tints the foothills through the year.
// Fixed seed and rerunnable: a rerun replaces the Horizon object and the generated files.
public static class HorizonBuilder
{
    const string RootName = "Horizon";
    const string Folder = "Assets/Art/Horizon";
    const string MountainPrefabs = "Assets/NatureManufacture Assets/Winter Background Mountains/Prefabs/";
    const float Half = 240f;          // the property terrain runs -240..240 on x and z
    const float FineExtent = 560f, FineStep = 8f, CoarseExtent = 1800f, CoarseStep = 40f;
    const float UvTile = 48f;         // metres of foothills per repeat of the canopy texture

    static readonly (string prefab, Vector2 at)[] Range =
    {
        ("Prefab_Mountain_47", new Vector2(-2300f, 2050f)), ("Prefab_Mountain_23", new Vector2(-1450f, 2450f)),
        ("Prefab_Mountain_22", new Vector2(-600f, 2000f)), ("Prefab_Mountain_2", new Vector2(250f, 2550f)),
        ("Prefab_Mountain_20", new Vector2(1050f, 2100f)), ("Prefab_Mountain_47", new Vector2(1900f, 2450f)),
        ("Prefab_Mountain_23", new Vector2(2650f, 2000f)),
    };
    const float RangeWidthScale = 1.5f, RangeHeightScale = 2.4f, RangeSink = 40f;

    [MenuItem("Homestead/Build the Horizon")]
    public static void Build() => Build(out _);

    public static void Build(out string report)
    {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            report = "[HorizonBuilder] Open the World scene with the property terrain first.";
            Debug.LogError(report);
            return;
        }
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Art", "Horizon");

        GameObject old = GameObject.Find(RootName);
        if (old != null)
            Undo.DestroyObjectImmediate(old);
        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Build the Horizon");

        // --- Foothills ---
        Material foothillMaterial = FoothillMaterial();
        float edgeMean = EdgeMean(terrain);
        Mesh fine = FoothillMesh(terrain, edgeMean, FineExtent, FineStep, Half, "horizon_foothills_near");
        Mesh coarse = FoothillMesh(terrain, edgeMean, CoarseExtent, CoarseStep, FineExtent, "horizon_foothills_far");
        var foothills = new List<Renderer>
        {
            Part(root.transform, "Foothills Near", fine, foothillMaterial),
            Part(root.transform, "Foothills Far", coarse, foothillMaterial),
        };

        // --- The range ---
        var mountains = new List<HorizonSeasons.Mountain>();
        var made = new Dictionary<string, (Texture mid, Texture peaks)>();
        var rangeRoot = new GameObject("Mountains");
        rangeRoot.transform.SetParent(root.transform, false);
        var random = new System.Random(4407);
        int missing = 0;
        foreach (var (name, at) in Range)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MountainPrefabs + name + ".prefab");
            if (prefab == null) { missing++; continue; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, rangeRoot.transform);
            go.transform.SetPositionAndRotation(new Vector3(at.x, -RangeSink, at.y), Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f));
            go.transform.localScale = new Vector3(RangeWidthScale, RangeHeightScale, RangeWidthScale);
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
            foreach (Renderer r in renderers)
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            Material material = renderers.Length > 0 ? renderers[0].sharedMaterial : null;
            Texture full = material != null ? material.GetTexture("_BaseColorMap") : null;
            if (!made.TryGetValue(name, out var looks) && full is Texture2D albedo)
            {
                Mesh mesh = go.GetComponentInChildren<MeshFilter>().sharedMesh;
                looks = (SnowLook(albedo, mesh, HorizonRules.MidSnowLine, name + "_mid"), SnowLook(albedo, mesh, HorizonRules.PeaksSnowLine, name + "_peaks"));
                made[name] = looks;
            }
            mountains.Add(new HorizonSeasons.Mountain { renderers = renderers, fullSnow = full, midSnow = looks.mid, peaksOnly = looks.peaks });
        }

        root.AddComponent<HorizonSeasons>().Configure(foothills.ToArray(), mountains.ToArray());
        EditorSceneManager.MarkSceneDirty(root.scene);
        AssetDatabase.SaveAssets();
        report = $"[HorizonBuilder] Foothills {fine.triangles.Length / 3 + coarse.triangles.Length / 3} tris; {mountains.Count} mountains"
                 + (missing > 0 ? $"; {missing} pack prefabs not found (the range needs the Winter Background Mountains pack)" : "");
        Debug.Log(report);
    }

    static Renderer Part(Transform parent, string name, Mesh mesh, Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        return renderer;
    }

    // --- Foothill shape ---

    static float EdgeMean(Terrain terrain)
    {
        float sum = 0f;
        int n = 0;
        for (float t = -Half; t <= Half; t += 8f)
        {
            sum += EdgeHeight(terrain, t, -Half) + EdgeHeight(terrain, t, Half) + EdgeHeight(terrain, -Half, t) + EdgeHeight(terrain, Half, t);
            n += 4;
        }
        return sum / n;
    }

    static float EdgeHeight(Terrain terrain, float x, float z)
    {
        var p = new Vector3(Mathf.Clamp(x, -Half + 0.01f, Half - 0.01f), 0f, Mathf.Clamp(z, -Half + 0.01f, Half - 0.01f));
        return terrain.SampleHeight(p) + terrain.transform.position.y;
    }

    static float Fbm(float x, float z)
    {
        float sum = 0f, amp = 1f, freq = 1f, norm = 0f;
        for (int o = 0; o < 4; o++)
        {
            sum += amp * Mathf.PerlinNoise(x * freq + 31.7f + o * 17.3f, z * freq + 12.9f + o * 9.1f);
            norm += amp;
            amp *= 0.5f;
            freq *= 2.1f;
        }
        return sum / norm;
    }

    static float Smooth(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    // Matches the terrain at the property's edge, blends out to rolling wooded hills, and lifts toward the northern range.
    static float Height(Terrain terrain, float edgeMean, float x, float z)
    {
        float ex = Mathf.Max(Mathf.Abs(x) - Half, 0f), ez = Mathf.Max(Mathf.Abs(z) - Half, 0f);
        float d = Mathf.Sqrt(ex * ex + ez * ez);
        float edge = EdgeHeight(terrain, x, z);
        float north = Smooth(z / 1500f);
        float hills = (Fbm(x / 420f, z / 420f) - 0.35f) * (40f + 110f * north) + (Fbm(x / 110f, z / 110f) - 0.5f) * 10f;
        float h = Mathf.Lerp(edge, edgeMean, Smooth(d / 220f)) + hills * Smooth(d / 380f);
        return d < 0.01f ? edge - 0.3f : h;
    }

    static Mesh FoothillMesh(Terrain terrain, float edgeMean, float extent, float step, float hole, string name)
    {
        int n = Mathf.RoundToInt(extent * 2f / step);
        var vertices = new Vector3[(n + 1) * (n + 1)];
        var uvs = new Vector2[vertices.Length];
        for (int j = 0; j <= n; j++)
            for (int i = 0; i <= n; i++)
            {
                float x = -extent + i * step, z = -extent + j * step;
                vertices[j * (n + 1) + i] = new Vector3(x, Height(terrain, edgeMean, x, z), z);
                uvs[j * (n + 1) + i] = new Vector2(x / UvTile, z / UvTile);
            }
        var triangles = new List<int>();
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float cx = -extent + (i + 0.5f) * step, cz = -extent + (j + 0.5f) * step;
                if (Mathf.Abs(cx) < hole && Mathf.Abs(cz) < hole)
                    continue; // inside the property (or the near ring, for the far mesh)
                int a = j * (n + 1) + i, b = a + 1, c = a + n + 1, d = c + 1;
                triangles.AddRange(new[] { a, c, b, b, c, d });
            }
        var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        string path = $"{Folder}/{name}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
        {
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // A pale, tiling forest canopy seen from far off: rounded crowns with dark gaps between, tinted by HorizonSeasons.
    static Material FoothillMaterial()
    {
        string texturePath = Folder + "/horizon_foothills_basecolor.png";
        const int size = 512;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var random = new System.Random(77);
        var shade = new float[size * size];
        for (int i = 0; i < shade.Length; i++) shade[i] = 0.35f;
        for (int k = 0; k < 900; k++)
        {
            float cx = (float)random.NextDouble() * size, cy = (float)random.NextDouble() * size, r = 6f + (float)random.NextDouble() * 12f;
            float lift = 0.75f + (float)random.NextDouble() * 0.25f;
            for (int y = (int)(cy - r); y <= (int)(cy + r); y++)
                for (int x = (int)(cx - r); x <= (int)(cx + r); x++)
                {
                    float dx = x - cx, dy = y - cy, q = (dx * dx + dy * dy) / (r * r);
                    if (q > 1f) continue;
                    int wx = ((x % size) + size) % size, wy = ((y % size) + size) % size;
                    float v = lift * (1f - 0.45f * q) * (0.9f + 0.1f * (dy < 0 ? 1f : 0.6f)); // lit from above
                    if (v > shade[wy * size + wx]) shade[wy * size + wx] = v;
                }
        }
        var pixels = new Color[shade.Length];
        for (int i = 0; i < shade.Length; i++) pixels[i] = new Color(shade[i], shade[i], shade[i], 1f);
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(texturePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.maxTextureSize = 512;
        importer.SaveAndReimport();

        string materialPath = Folder + "/horizon_foothills.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("HDRP/Lit"));
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        material.SetColor("_BaseColor", new Color(0.2f, 0.3f, 0.13f));
        material.SetFloat("_Smoothness", 0.05f);
        material.SetFloat("_Metallic", 0f);
        foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            var t = asm.GetType("UnityEditor.Rendering.HighDefinition.HDShaderUtils");
            if (t == null) continue;
            foreach (var mm in t.GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
                if (mm.Name == "ResetMaterialKeywords" && mm.GetParameters().Length == 1)
                {
                    mm.Invoke(null, new object[] { material });
                    break;
                }
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    // --- Snow looks for a mountain ---

    // The mountain's albedo with the snow taken off below snowLine (a share of the mountain's height, from its own mesh: the pack maps the
    // texture straight down onto the mountain). Snow is the bright, colourless texels; below the line they become rock, greening lower down,
    // keeping the texture's shading. Saved to Resources/Art as horizon_<prefab>_<suffix>.png.
    static Texture SnowLook(Texture2D albedo, Mesh mesh, float snowLine, string suffix)
    {
        const int grid = 256;
        float[] heights = HeightGrid(mesh, grid, out float minY, out float maxY);
        int size = Mathf.Min(albedo.width, 2048);
        var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(albedo, rt);
        var active = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
        tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        tex.Apply();
        RenderTexture.active = active;
        RenderTexture.ReleaseTemporary(rt);

        Color32[] px = tex.GetPixels32();
        var green = new Vector3(0.17f, 0.22f, 0.12f);
        var rock = new Vector3(0.40f, 0.38f, 0.35f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x;
                Color32 c = px[i];
                float r = c.r / 255f, g = c.g / 255f, b = c.b / 255f;
                float lum = (r + g + b) / 3f, sat = Mathf.Max(r, Mathf.Max(g, b)) - Mathf.Min(r, Mathf.Min(g, b));
                float snowy = Smooth((lum - 0.5f) / 0.2f) * (1f - Smooth((sat - 0.06f) / 0.1f));
                if (snowy <= 0f)
                    continue;
                float h = (Sample(heights, grid, (x + 0.5f) / size, (y + 0.5f) / size) - minY) / Mathf.Max(1f, maxY - minY);
                float keep = Smooth((h - snowLine) / 0.08f + 0.5f);
                float take = snowy * (1f - keep);
                if (take <= 0f)
                    continue;
                Vector3 ground = Vector3.Lerp(green, rock, Smooth((h - 0.12f) / 0.35f)) * Mathf.Clamp(lum / 0.8f, 0.5f, 1.15f);
                px[i] = new Color32((byte)(Mathf.Lerp(r, ground.x, take) * 255f), (byte)(Mathf.Lerp(g, ground.y, take) * 255f),
                                    (byte)(Mathf.Lerp(b, ground.z, take) * 255f), c.a);
            }
        tex.SetPixels32(px);
        tex.Apply();
        string path = $"Assets/Resources/Art/horizon_{suffix.Replace("Prefab_", "").ToLowerInvariant()}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.maxTextureSize = 2048;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // The mesh's height at each cell of a grid laid over its UVs (triangles rasterised in UV space; each cell keeps its highest point).
    static float[] HeightGrid(Mesh mesh, int grid, out float minY, out float maxY)
    {
        Vector3[] v = mesh.vertices;
        Vector2[] uv = mesh.uv;
        int[] t = mesh.triangles;
        var h = new float[grid * grid];
        for (int i = 0; i < h.Length; i++) h[i] = float.NaN;
        minY = float.MaxValue;
        maxY = float.MinValue;
        foreach (Vector3 p in v) { minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); }
        for (int k = 0; k < t.Length; k += 3)
        {
            Vector2 a = uv[t[k]] * grid, b = uv[t[k + 1]] * grid, c = uv[t[k + 2]] * grid;
            float ya = v[t[k]].y, yb = v[t[k + 1]].y, yc = v[t[k + 2]].y;
            int x0 = Mathf.Max(0, (int)Mathf.Floor(Mathf.Min(a.x, Mathf.Min(b.x, c.x)))), x1 = Mathf.Min(grid - 1, (int)Mathf.Ceil(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int y0 = Mathf.Max(0, (int)Mathf.Floor(Mathf.Min(a.y, Mathf.Min(b.y, c.y)))), y1 = Mathf.Min(grid - 1, (int)Mathf.Ceil(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
            float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
            if (Mathf.Abs(area) < 1e-6f) continue;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float w0 = ((b.x - p.x) * (c.y - p.y) - (c.x - p.x) * (b.y - p.y)) / area;
                    float w1 = ((c.x - p.x) * (a.y - p.y) - (a.x - p.x) * (c.y - p.y)) / area;
                    float w2 = 1f - w0 - w1;
                    if (w0 < -0.02f || w1 < -0.02f || w2 < -0.02f) continue;
                    float y3 = w0 * ya + w1 * yb + w2 * yc;
                    int i = y * grid + x;
                    if (float.IsNaN(h[i]) || y3 > h[i]) h[i] = y3;
                }
        }
        for (int i = 0; i < h.Length; i++) if (float.IsNaN(h[i])) h[i] = minY;
        return h;
    }

    static float Sample(float[] h, int grid, float u, float v)
    {
        float x = Mathf.Clamp(u * grid - 0.5f, 0f, grid - 1.001f), y = Mathf.Clamp(v * grid - 0.5f, 0f, grid - 1.001f);
        int x0 = (int)x, y0 = (int)y;
        float fx = x - x0, fy = y - y0;
        float a = Mathf.Lerp(h[y0 * grid + x0], h[y0 * grid + x0 + 1], fx), b = Mathf.Lerp(h[(y0 + 1) * grid + x0], h[(y0 + 1) * grid + x0 + 1], fx);
        return Mathf.Lerp(a, b, fy);
    }
}
