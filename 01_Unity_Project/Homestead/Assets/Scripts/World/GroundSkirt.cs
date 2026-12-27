using System.Collections.Generic;
using UnityEngine;

// Terrain digging (2026-12-24): the earth a dug building lays over the ground, shaped to the terrain under it so it sits on a slope as it does on the flat.
// The dirt ring (the apron round the dug-out, which covers the terrain hole's ragged edge) and the Root Cellar's mound are meshes made here, each vertex at
// the terrain's own height (a terrain hole doesn't change its heights, so the ground is still known where it has been opened). With no terrain (edit-mode
// tests) the ground is the building's own level. This component keeps the mesh it made and frees it with its piece.
public class GroundSkirt : MonoBehaviour
{
    // Fresh-dug earth, as the ring and the pit show it (lighter than the old site patch, which read as black in daylight).
    public static readonly Color DugEarth = new Color(0.4f, 0.31f, 0.21f);

    Mesh mesh;

    // Sod (Mike, 2026-12-25: no rectangle of dirt round a finished cellar, and no green patch in the snow): a dressed piece wears whichever terrain
    // layer is heaviest on the field just round it - grass, leaf litter, snow - looked at every couple of seconds, so it follows the seasons as
    // SeasonalGround repaints the field. Its mesh carries metres from the terrain's corner; the layer's tiling goes on as the texture's scale and offset.
    bool dressed;
    int shownLayer = -1;
    float nextLook;
    const float LookEverySeconds = 2f;

    void OnDestroy()
    {
        if (mesh != null)
            Destroy(mesh);
    }

    void Update()
    {
        if (!dressed || Time.time < nextLook)
            return;
        nextLook = Time.time + LookEverySeconds;
        Dress();
    }

    // The layer with the most weight, or -1 with none.
    public static int HeaviestLayer(float[] weights)
    {
        int best = -1;
        for (int i = 0; i < weights.Length; i++)
            if (best < 0 || weights[i] > weights[best])
                best = i;
        return best;
    }

    // The texture scale and offset that turn metres from the terrain's corner into a layer's own texture coordinate (TerrainUV).
    public static Vector4 LayerST(Vector2 tileSize, Vector2 tileOffset) => new Vector4(1f / tileSize.x, 1f / tileSize.y, tileOffset.x, tileOffset.y);

    // The texture coordinate a terrain layer gives a world point (as the terrain's own shader lays it).
    public static Vector2 TerrainUV(Vector3 world, Vector3 terrainCorner, Vector2 tileSize, Vector2 tileOffset) =>
        new Vector2((world.x - terrainCorner.x) / tileSize.x + tileOffset.x, (world.z - terrainCorner.z) / tileSize.y + tileOffset.y);

    // Puts on the layer heaviest on the ground just outside this piece's bounds (its corners and edge middles, half a metre out).
    void Dress()
    {
        Terrain t = Terrain.activeTerrain;
        var renderer = GetComponent<MeshRenderer>();
        if (t == null || t.terrainData == null || renderer == null)
            return;
        TerrainData data = t.terrainData;
        TerrainLayer[] layers = data.terrainLayers;
        if (layers == null || layers.Length == 0)
            return;
        var weights = new float[data.alphamapLayers];
        Bounds b = renderer.bounds;
        int res = data.alphamapResolution;
        for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
            {
                if (i == 0 && j == 0)
                    continue;
                Vector3 p = b.center + new Vector3(i * (b.extents.x + 0.5f), 0f, j * (b.extents.z + 0.5f)) - t.transform.position;
                int ax = Mathf.Clamp(Mathf.FloorToInt(p.x / data.size.x * res), 0, res - 1), az = Mathf.Clamp(Mathf.FloorToInt(p.z / data.size.z * res), 0, res - 1);
                float[,,] a = data.GetAlphamaps(ax, az, 1, 1);
                for (int k = 0; k < weights.Length && k < a.GetLength(2); k++)
                    weights[k] += a[0, 0, k];
            }
        int heaviest = HeaviestLayer(weights);
        if (heaviest < 0 || heaviest >= layers.Length || layers[heaviest] == null || layers[heaviest].diffuseTexture == null || heaviest == shownLayer)
            return;
        TerrainLayer layer = layers[heaviest];
        if (layer.tileSize.x <= 0f || layer.tileSize.y <= 0f)
            return;
        shownLayer = heaviest;
        var block = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(block);
        block.SetColor("_BaseColor", (Color)layer.diffuseRemapMax);
        block.SetTexture("_BaseColorMap", layer.diffuseTexture);
        block.SetVector("_BaseColorMap_ST", LayerST(layer.tileSize, layer.tileOffset));
        // A layer's smoothness is the terrain's scale (its mask can bring it down); on a plain lit surface the grass's 1 read as a grey sheen.
        block.SetFloat("_Smoothness", Mathf.Min(layer.smoothness, 0.35f));
        renderer.SetPropertyBlock(block);
    }

    // The ground's height at a point in a building's local space, in that space (0 where it is level with the building's origin).
    public static float LocalGround(Transform building, float x, float z)
    {
        Terrain t = Terrain.activeTerrain;
        if (t == null)
            return 0f;
        Vector3 world = building.TransformPoint(new Vector3(x, 0f, z));
        world.y = t.SampleHeight(world) + t.transform.position.y;
        return building.InverseTransformPoint(world).y;
    }

    // The highest ground along a rectangle's edge and middle (local space): how far up a wall at it must reach to meet the ring.
    public static float HighestGround(Transform building, CutRect r)
    {
        float high = float.MinValue;
        for (int i = 0; i <= 4; i++)
            for (int j = 0; j <= 4; j++)
                high = Mathf.Max(high, LocalGround(building, Mathf.Lerp(r.minX, r.maxX, i / 4f), Mathf.Lerp(r.minZ, r.maxZ, j / 4f)));
        return high;
    }

    // The dirt ring: every strip as a grid a hand's breadth above the ground, solid (a mesh collider: the terrain's own collider has its hole there).
    // landing: a Root Cellar's ring, drawn down to the threshold at its door (RootCellarRules.LandingPull) so a homesteader walks in standing.
    // grassed: a finished building's ring, sodded like the field round it (dressed: see Dress), so no rectangle of dirt is left round it (Mike,
    // 2026-12-25). Without a terrain (edit-mode tests) it keeps its colour.
    public static GameObject Ring(Transform building, List<GameObject> pieces, CutRect[] strips, Color color, bool landing = false, bool grassed = false)
    {
        const float cell = 0.3f, lift = 0.03f;
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        foreach (CutRect r in strips)
        {
            int nx = Mathf.Max(1, Mathf.CeilToInt((r.maxX - r.minX) / cell)), nz = Mathf.Max(1, Mathf.CeilToInt((r.maxZ - r.minZ) / cell));
            int first = vertices.Count;
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = Mathf.Lerp(r.minX, r.maxX, (float)i / nx), z = Mathf.Lerp(r.minZ, r.maxZ, (float)j / nz);
                    float ground = LocalGround(building, x, z);
                    var at = new Vector3(x, (landing ? RootCellarRules.RingYAt(ground, x, z) : ground) + lift, z);
                    vertices.Add(at);
                    uv.Add(grassed ? FieldMetres(building, at) : new Vector2(x, z) * 0.5f);
                }
            AddGrid(triangles, first, nx, nz);
        }
        return MeshPiece(building, pieces, "Apron", vertices, uv, triangles, color, true, grassed);
    }

    // A point's metres from the terrain's corner (from the building's origin with no terrain): a dressed piece's texture coordinate (LayerST).
    static Vector2 FieldMetres(Transform building, Vector3 local)
    {
        Terrain t = Terrain.activeTerrain;
        if (t == null)
            return new Vector2(local.x, local.z);
        Vector3 world = building.TransformPoint(local) - t.transform.position;
        return new Vector2(world.x, world.z);
    }

    // The Root Cellar's earth mound: a low barrow over the dug-out (RootCellarRules.EarthYAt), sinking just under the ring at its edge, sodded like the
    // field round it (dressed). Only its top is drawn, so from down in the passage or the room it never shows.
    public static GameObject Mound(Transform building, List<GameObject> pieces, Color color)
    {
        const int nx = 40, nz = 56;
        const float halfWidth = RootCellarRules.ApronHalfWidth, backZ = RootCellarRules.ApronBackZ + 0.05f, frontZ = RootCellarRules.BermFrontZ;
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
            {
                float x = -halfWidth + 2f * halfWidth * i / nx, z = backZ + (frontZ - backZ) * j / nz;
                // The earth over the dug-out, up over the passage's sod and the room's roof, so neither the passage nor the room shows from outside, nor
                // the mound's slope from the steps, with the mound heaped on it (play checks, 2026-12-24 and 2026-12-25).
                var at = new Vector3(x, RootCellarRules.EarthYAt(LocalGround(building, x, z) - 0.02f, x, z), z);
                vertices.Add(at);
                uv.Add(FieldMetres(building, at));
            }
        var triangles = new List<int>();
        AddGrid(triangles, 0, nx, nz);
        // Solid, so a homesteader walks up the bank and over the mound instead of through them (the surface is above every roof, so never in the way below).
        return MeshPiece(building, pieces, "Mound", vertices, uv, triangles, color, true, true);
    }

    // Two triangles a cell, clockwise seen from above (the top is the front).
    static void AddGrid(List<int> triangles, int first, int nx, int nz)
    {
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int a = first + j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                triangles.Add(a); triangles.Add(c); triangles.Add(d);
                triangles.Add(a); triangles.Add(d); triangles.Add(b);
            }
    }

    static GameObject MeshPiece(Transform building, List<GameObject> pieces, string name, List<Vector3> vertices, List<Vector2> uv, List<int> triangles, Color color, bool solid, bool dress)
    {
        GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube); // for its renderer and the default material, as every primitive piece has
        Object.DestroyImmediate(piece.GetComponent<Collider>());
        piece.name = name;
        piece.transform.SetParent(building, false);
        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        piece.GetComponent<MeshFilter>().sharedMesh = mesh;
        var skirt = piece.AddComponent<GroundSkirt>();
        skirt.mesh = mesh;
        if (solid)
            piece.AddComponent<MeshCollider>().sharedMesh = mesh;
        // Bare earth wears the real soil (DugEarthLook, 2026-12-27); a sodded piece is dressed from the field below, so it keeps the plain material.
        if (dress || !DugEarthLook.Apply(piece, color))
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetFloat("_Smoothness", 0.08f); // earth is dull: no sun glare off the ring
            piece.GetComponent<MeshRenderer>().SetPropertyBlock(block);
        }
        if (dress)
        {
            skirt.dressed = true;
            skirt.Dress(); // at once, so it never shows bare for a moment
        }
        pieces?.Add(piece);
        return piece;
    }
}
