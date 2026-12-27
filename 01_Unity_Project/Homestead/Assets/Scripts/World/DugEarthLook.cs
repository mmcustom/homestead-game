using System.Collections.Generic;
using UnityEngine;

// Fresh-dug earth as real soil (Mike, 2026-12-27: "the dirt and dirt pile need better art"). Resources/Art/mat_dug_earth is NatureManufacture's forest
// soil (M_ground_beech_forest_soil_01, HDRP Lit) set to triplanar mapping in world space, so a dig site's apron, a pit's walls and floor, a Dirt Heap and
// a cart load all wear it at the same scale with nothing stretched. A piece keeps its old flat colour when the material is missing (a deleted file).
// The Dirt Heap's mound is a lumpy heap mesh made here (HeapMesh), not a sphere.
public static class DugEarthLook
{
    public const string MaterialPath = "Art/mat_dug_earth";
    public static System.Func<string, Material> LoadMaterial = Resources.Load<Material>;
    static Material cached;

    public static Material Material
    {
        get
        {
            if (cached == null)
                cached = LoadMaterial(MaterialPath);
            return cached;
        }
    }

    // The forest soil reads grey-brown; fresh-dug earth is browner, so the texture is warmed (multiplied) by this.
    public static readonly Color Warm = new Color(1f, 0.86f, 0.68f);

    // How much darker than fresh earth a colour is (a pit's walls and floor sit in shadow): its brightness over DugEarth's, held to 0.5 to 1.2.
    public static float ShadeOf(Color color)
    {
        float fresh = GroundSkirt.DugEarth.grayscale;
        return Mathf.Clamp(color.grayscale / fresh, 0.5f, 1.2f);
    }

    // Puts the soil on a piece, darkened as the colour it was given was. False (nothing changed) without the material or a renderer, so the caller
    // tints it as before.
    public static bool Apply(GameObject piece, Color color)
    {
        Material m = Material;
        Renderer r = piece != null ? piece.GetComponent<Renderer>() : null;
        if (m == null || r == null)
            return false;
        r.sharedMaterial = m;
        float s = ShadeOf(color);
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", new Color(s * Warm.r, s * Warm.g, s * Warm.b, 1f));
        r.SetPropertyBlock(block);
        return true;
    }

    // A heap of loose earth 1 across (radius 0.5) and 1 high at its crown, its base at 0: a rounded, slumped profile with lumps and a ragged foot that
    // sinks a little under the ground. Four shapes, picked by the variant, made once and kept.
    public const int HeapVariants = 4;
    static readonly Mesh[] heaps = new Mesh[HeapVariants];

    public static Mesh HeapMesh(int variant)
    {
        variant = ((variant % HeapVariants) + HeapVariants) % HeapVariants;
        if (heaps[variant] != null)
            return heaps[variant];
        const int rings = 14, spokes = 40;
        float seed = 17.3f + variant * 41.7f;
        var vertices = new List<Vector3> { new Vector3(0f, HeapHeight(0f, 0f, seed), 0f) };
        var uv = new List<Vector2> { new Vector2(0.5f, 0.5f) };
        for (int ring = 1; ring <= rings; ring++)
        {
            float t = ring / (float)rings;
            for (int s = 0; s < spokes; s++)
            {
                float a = s / (float)spokes * Mathf.PI * 2f;
                // A ragged foot: the edge wanders in and out, so the heap is not a perfect circle.
                float edge = 0.5f * (0.88f + 0.12f * Mathf.PerlinNoise(seed + Mathf.Cos(a) * 1.7f, seed + Mathf.Sin(a) * 1.7f));
                float r = t * edge;
                var p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                p.y = ring == rings ? -0.04f : HeapHeight(r / 0.5f, a, seed);
                vertices.Add(p);
                uv.Add(new Vector2(0.5f + p.x, 0.5f + p.z));
            }
        }
        var triangles = new List<int>();
        for (int s = 0; s < spokes; s++)
        {
            int n = (s + 1) % spokes;
            triangles.Add(0); triangles.Add(1 + n); triangles.Add(1 + s);
        }
        for (int ring = 1; ring < rings; ring++)
        {
            int inner = 1 + (ring - 1) * spokes, outer = 1 + ring * spokes;
            for (int s = 0; s < spokes; s++)
            {
                int n = (s + 1) % spokes;
                triangles.Add(inner + s); triangles.Add(inner + n); triangles.Add(outer + n);
                triangles.Add(inner + s); triangles.Add(outer + n); triangles.Add(outer + s);
            }
        }
        var mesh = new Mesh { name = "DirtHeap" + variant };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        heaps[variant] = mesh;
        return mesh;
    }

    // The heap's height at a fraction of its radius (0 crown, 1 foot): a slumped dome (loose earth lies at about its angle of repose) with lumps
    // that grow toward the crown's shoulders and fade at the foot.
    static float HeapHeight(float frac, float angle, float seed)
    {
        float dome = Mathf.Pow(Mathf.Max(0f, 1f - frac * frac), 1.25f);
        float x = Mathf.Cos(angle) * frac * 3.1f, z = Mathf.Sin(angle) * frac * 3.1f;
        float lumps = (Mathf.PerlinNoise(seed + x, seed - z) - 0.5f) * 0.28f + (Mathf.PerlinNoise(seed * 2f + x * 2.6f, z * 2.6f - seed) - 0.5f) * 0.12f;
        return Mathf.Max(0f, dome * (1f + lumps));
    }
}
