using UnityEngine;

// Paints the minimap's base image from the terrain data rather than a camera render, so it reads as a hand-drawn
// field map and doesn't depend on time of day, weather or lighting: ground colour by terrain layer, hill shading and
// faint contour lines from the heightmap, tree canopy from the tree instances, and water from any WaterSource mesh.
// Built once when the World loads; the fog of war on top decides how much of it the player actually sees.
public static class MinimapTerrain
{
    // Terrain layer order from PropertyTerrainBuilder (matches SurfaceType): Grass, Dirt, Gravel.
    static readonly Color[] LayerColors =
    {
        new Color(0.42f, 0.51f, 0.28f),
        new Color(0.53f, 0.44f, 0.31f),
        new Color(0.64f, 0.61f, 0.55f),
    };
    // The creek banks' two layers are made at play time (CreekBanks), so they are found by name.
    static readonly Color ClayColor = new Color(0.5f, 0.31f, 0.2f);
    static readonly Color SandColor = new Color(0.78f, 0.7f, 0.5f);
    static readonly Color Canopy = new Color(0.19f, 0.29f, 0.15f);
    static readonly Color Water = new Color(0.2f, 0.37f, 0.47f);
    static readonly Color OffTerrain = new Color(0.12f, 0.14f, 0.11f);

    const float ContourInterval = 4f;
    const float CanopyOpacity = 0.75f;

    static Texture2D cached;
    static Terrain cachedTerrain;
    static int cachedSize;

    // Bumped whenever the image must be built again (a dug pond appears, changes or goes; 2026-12-29), so a holder of the old image fetches a new one.
    public static int Version { get; private set; }

    public static void Invalidate()
    {
        if (cached != null)
            Object.Destroy(cached);
        cached = null;
        Version++;
    }

    // The image for this terrain, built on first use and shared by the minimap and World Map. A newly loaded World
    // has a new Terrain instance, so its image is rebuilt then.
    public static Texture2D Get(Terrain terrain, Vector2 worldMin, float worldSize, int size)
    {
        if (cached != null && cachedTerrain == terrain && cachedSize == size)
            return cached;

        if (cached != null)
            Object.Destroy(cached);
        cached = Build(terrain, worldMin, worldSize, size);
        cachedTerrain = terrain;
        cachedSize = size;
        return cached;
    }

    public static Texture2D Build(Terrain terrain, Vector2 worldMin, float worldSize, int size)
    {
        var pixels = new Color[size * size];
        float metresPerPixel = worldSize / size;

        // While playing, the terrain's play-time copy: it holds the creek banks. (Asking for it here also fixes the order: the map and SeasonalGround both start in the
        // same frame, and the map used to see the bare asset or the copy with snow in it depending on which came first.)
        TerrainData data = terrain == null ? null : Application.isPlaying ? RuntimeTerrain.Data(terrain) : terrain.terrainData;
        if (data == null)
        {
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = OffTerrain;
            return ToTexture(pixels, size);
        }

        Vector3 origin = terrain.transform.position;
        Vector3 terrainSize = data.size;
        float[,,] alpha = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
        int layers = alpha.GetLength(2);
        TerrainLayer[] terrainLayers = data.terrainLayers;
        var layerColors = new Color[layers];
        var counts = new bool[layers];
        for (int l = 0; l < layers; l++)
            layerColors[l] = LayerColor(l < terrainLayers.Length ? terrainLayers[l] : null, l, out counts[l]);
        Vector3 light = new Vector3(-0.6f, 0.75f, 0.35f).normalized; // from the north-west, the usual map convention

        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                float wx = worldMin.x + (px + 0.5f) * metresPerPixel;
                float wz = worldMin.y + (py + 0.5f) * metresPerPixel;
                float u = (wx - origin.x) / terrainSize.x, v = (wz - origin.z) / terrainSize.z;
                if (u < 0f || u > 1f || v < 0f || v > 1f)
                {
                    pixels[py * size + px] = OffTerrain;
                    continue;
                }

                int ax = Mathf.Clamp((int)(u * data.alphamapWidth), 0, data.alphamapWidth - 1);
                int ay = Mathf.Clamp((int)(v * data.alphamapHeight), 0, data.alphamapHeight - 1);
                // Only the ground layers count, scaled back up to full (the map does not show snow or leaf litter, as its header says).
                Color ground = Color.black;
                float shown = 0f;
                for (int l = 0; l < layers; l++)
                {
                    if (!counts[l])
                        continue;
                    ground += layerColors[l] * alpha[ay, ax, l];
                    shown += alpha[ay, ax, l];
                }
                ground = shown > 0.001f ? ground / shown : LayerColors[LayerColors.Length - 1];

                float shade = 0.72f + 0.4f * Mathf.Max(0f, Vector3.Dot(data.GetInterpolatedNormal(u, v), light));
                Color c = ground * shade;

                // Contour where this pixel and its neighbour sit in different height bands.
                float h = data.GetInterpolatedHeight(u, v);
                float hx = data.GetInterpolatedHeight(Mathf.Min(1f, u + metresPerPixel / terrainSize.x), v);
                float hy = data.GetInterpolatedHeight(u, Mathf.Min(1f, v + metresPerPixel / terrainSize.z));
                int band = Mathf.FloorToInt(h / ContourInterval);
                if (band != Mathf.FloorToInt(hx / ContourInterval) || band != Mathf.FloorToInt(hy / ContourInterval))
                    c *= 0.86f;

                c.a = 1f;
                pixels[py * size + px] = c;
            }
        }

        StampTrees(pixels, size, data, origin, worldMin, metresPerPixel);
        foreach (WaterSource water in Object.FindObjectsByType<WaterSource>(FindObjectsSortMode.None))
            StampWater(pixels, size, water, worldMin, metresPerPixel);

        return ToTexture(pixels, size);
    }

    // The map colour of a terrain layer, and whether it counts as ground: the three painted layers by their order, the creek banks by name, and nothing else
    // (SeasonalGround's snow and leaf litter are weather, not ground).
    public static Color LayerColor(TerrainLayer layer, int index, out bool counts)
    {
        counts = true;
        if (layer != null && layer.name == CreekBankRules.ClayLayerName)
            return ClayColor;
        if (layer != null && layer.name == CreekBankRules.SandLayerName)
            return SandColor;
        if (index >= LayerColors.Length)
        {
            counts = false;
            return LayerColors[LayerColors.Length - 1];
        }
        return LayerColors[index];
    }

    static void StampTrees(Color[] pixels, int size, TerrainData data, Vector3 origin, Vector2 worldMin, float metresPerPixel)
    {
        TreePrototype[] prototypes = data.treePrototypes;
        var radii = new float[prototypes.Length];
        for (int i = 0; i < prototypes.Length; i++)
        {
            // Canopy radius from the prefab's renderer bounds; small plants (shrubs) read smaller.
            float radius = 2.5f;
            if (prototypes[i].prefab != null)
            {
                Renderer r = prototypes[i].prefab.GetComponentInChildren<Renderer>();
                if (r != null)
                    radius = Mathf.Clamp(Mathf.Max(r.bounds.extents.x, r.bounds.extents.z), 0.6f, 5f);
            }
            radii[i] = radius;
        }

        foreach (TreeInstance tree in data.treeInstances)
        {
            float wx = origin.x + tree.position.x * data.size.x;
            float wz = origin.z + tree.position.z * data.size.z;
            float radius = radii[Mathf.Clamp(tree.prototypeIndex, 0, radii.Length - 1)] * tree.widthScale;
            float cx = (wx - worldMin.x) / metresPerPixel, cy = (wz - worldMin.y) / metresPerPixel;
            float rp = radius / metresPerPixel;

            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - rp)), x1 = Mathf.Min(size - 1, Mathf.CeilToInt(cx + rp));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - rp)), y1 = Mathf.Min(size - 1, Mathf.CeilToInt(cy + rp));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    if (d > rp)
                        continue;

                    int i = y * size + x;
                    // Darker toward the crown's centre, so overlapping trees read as depth rather than a flat blob.
                    float k = CanopyOpacity * (1f - 0.35f * d / Mathf.Max(rp, 0.001f));
                    Color c = Color.Lerp(pixels[i], Canopy * (0.85f + 0.3f * (1f - d / Mathf.Max(rp, 0.001f))), k);
                    c.a = 1f;
                    pixels[i] = c;
                }
            }
        }
    }

    // Rasterises the water mesh's triangles, seen from above. The MeshFilter's mesh can't be used: the water is static,
    // so at play time it is part of a batched 'Combined Mesh' that isn't readable. Its MeshCollider still holds the
    // original mesh (the collider is only for looking at the water, so it's the same shape), so that is read instead;
    // failing that, the water's bounding rectangle is painted so the minimap still shows where it is.
    static void StampWater(Color[] pixels, int size, WaterSource water, Vector2 worldMin, float metresPerPixel)
    {
        // The Bass Hole is split off the property's water into a child at play time (2026-12-29): every child's water is painted too.
        // The creek's flood sheet is painted at its calm width, so a map drawn mid-flood doesn't keep the flood (loose ends, 2027-01-01).
        foreach (MeshCollider part in water.GetComponentsInChildren<MeshCollider>())
        {
            if (part.gameObject == water.gameObject)
                continue;
            Mesh calm = CreekSurface.MapMeshFor(part);
            Mesh shape = calm != null ? calm : part.sharedMesh;
            if (shape != null && shape.isReadable)
                StampMesh(pixels, size, shape, part.transform, worldMin, metresPerPixel);
        }

        Mesh mesh = null;
        var collider = water.GetComponent<MeshCollider>();
        if (collider != null && collider.sharedMesh != null && collider.sharedMesh.isReadable)
            mesh = collider.sharedMesh;
        else
        {
            var filter = water.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null && filter.sharedMesh.isReadable)
                mesh = filter.sharedMesh;
        }

        if (mesh == null)
        {
            Renderer renderer = water.GetComponent<Renderer>();
            if (renderer != null)
                StampRectangle(pixels, size, renderer.bounds, worldMin, metresPerPixel);
            return;
        }

        StampMesh(pixels, size, mesh, water.transform, worldMin, metresPerPixel);
    }

    static void StampMesh(Color[] pixels, int size, Mesh mesh, Transform transform, Vector2 worldMin, float metresPerPixel)
    {
        Vector3[] vertices = mesh.vertices;
        int[] triangles = mesh.triangles;
        var points = new Vector2[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 w = transform.TransformPoint(vertices[i]);
            points[i] = new Vector2((w.x - worldMin.x) / metresPerPixel, (w.z - worldMin.y) / metresPerPixel);
        }

        for (int t = 0; t < triangles.Length; t += 3)
        {
            Vector2 a = points[triangles[t]], b = points[triangles[t + 1]], c = points[triangles[t + 2]];
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
            int x1 = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
            int y1 = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
            float area = Edge(a, b, c);
            if (Mathf.Abs(area) < 1e-6f)
                continue;

            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float w0 = Edge(b, c, p) / area, w1 = Edge(c, a, p) / area, w2 = Edge(a, b, p) / area;
                    if (w0 >= 0f && w1 >= 0f && w2 >= 0f)
                        pixels[y * size + x] = Water;
                }
            }
        }
    }

    static void StampRectangle(Color[] pixels, int size, Bounds bounds, Vector2 worldMin, float metresPerPixel)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt((bounds.min.x - worldMin.x) / metresPerPixel));
        int x1 = Mathf.Min(size - 1, Mathf.CeilToInt((bounds.max.x - worldMin.x) / metresPerPixel));
        int y0 = Mathf.Max(0, Mathf.FloorToInt((bounds.min.z - worldMin.y) / metresPerPixel));
        int y1 = Mathf.Min(size - 1, Mathf.CeilToInt((bounds.max.z - worldMin.y) / metresPerPixel));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                pixels[y * size + x] = Water;
    }

    static float Edge(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);

    static Texture2D ToTexture(Color[] pixels, int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Minimap Terrain",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave,
        };
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }
}
