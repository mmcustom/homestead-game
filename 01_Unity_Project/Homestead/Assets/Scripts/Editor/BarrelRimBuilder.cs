using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Barrel rims (Mike, 2026-12-01: the new rain barrel "looks good except the rim"). The open barrels' art (structure_barrel_hd, its lid cut away) has a torn top
// edge: the cut left ragged, missing faces along the staves' tops, so the sky showed through as white teeth. This puts a clean chime over it: a ring with an
// outer face just outside the staves, a flat top, and an inner face just inside the liner, so the ragged edge is hidden from every side. It is added as a
// "Rim" child of structure_rainbarrel and structure_waterbarrel, with the barrel's inside wood (its plain stave quarter). Menu: Homestead > Art > Add Barrel Rims. Run it again after
// those prefabs are re-imported (it replaces its own Rim).
public static class BarrelRimBuilder
{
    const string ArtDir = "Assets/Resources/Art/";

    // A barrel's rim: the top height, the top's inner and outer radius, and where the outer and inner faces end below it.
    public struct Rim
    {
        public float top, innerTop, outerTop, outerBottomY, outerBottomR;
        public Vector2[] inner; // the inner face from the top down: (radius, height)
    }

    // Measured from the art (the staves' outside and the liner, every centimetre near the top).
    // The inner face reaches down past the liner's ragged lip but always stays just outside the water's edge (WoodPile.BarrelArtInsideWidth) at every level.
    // It also stays just inside the staves' own inner surface, so their ragged top edge can't show in front of it.
    public static readonly Rim RainBarrel = new Rim
    {
        top = 1.104f, innerTop = 0.325f, outerTop = 0.402f, outerBottomY = 1.04f, outerBottomR = 0.418f,
        inner = new[] { new Vector2(0.340f, 1.08f), new Vector2(0.352f, 1.06f), new Vector2(0.357f, 0.985f), new Vector2(0.378f, 0.955f) },
    };
    public static readonly Rim WaterBarrel = new Rim
    {
        top = 0.955f, innerTop = 0.255f, outerTop = 0.318f, outerBottomY = 0.895f, outerBottomR = 0.330f,
        inner = new[] { new Vector2(0.272f, 0.93f), new Vector2(0.279f, 0.89f), new Vector2(0.281f, 0.87f), new Vector2(0.297f, 0.845f) },
    };

    [MenuItem("Homestead/Art/Add Barrel Rims")]
    public static void BuildMenu() => Debug.Log(Build());

    public static string Build()
    {
        var done = new List<string>();
        foreach (var (id, rim) in new[] { ("structure_rainbarrel", RainBarrel), ("structure_waterbarrel", WaterBarrel) })
        {
            string path = ArtDir + id + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                continue;
            Mesh mesh = MakeMesh(rim, id + "_rim");
            string meshPath = ArtDir + id + "_rim.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform old = root.transform.Find("Rim");
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);
                Material wood = null;
                Transform inside = root.transform.Find("Inside");
                if (inside != null && inside.TryGetComponent(out MeshRenderer ir))
                    wood = RimMaterial(ir.sharedMaterial);
                var go = new GameObject("Rim");
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = wood;
                PrefabUtility.SaveAsPrefabAsset(root, path);
                done.Add(id);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        AssetDatabase.SaveAssets();
        return "[BarrelRimBuilder] rims on " + string.Join(", ", done);
    }

    // The inside wood, darkened to the weathered staves outside (structure_barrel_hd_rim.mat).
    static Material RimMaterial(Material inside)
    {
        if (inside == null)
            return null;
        string path = ArtDir + "structure_barrel_hd_rim.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(inside) { name = "structure_barrel_hd_rim" };
            AssetDatabase.CreateAsset(m, path);
        }
        else
            m.CopyPropertiesFromMaterial(inside);
        m.SetColor("_BaseColor", new Color(0.55f, 0.5f, 0.47f));
        EditorUtility.SetDirty(m);
        return m;
    }

    // A ring of 64 sides: the outer face (rounded over at the top), the flat top, and the inner face, each its own strip with its own normals.
    public static Mesh MakeMesh(Rim r, string name)
    {
        const int Sides = 64;
        var innerFace = new List<Vector2> { new Vector2(r.innerTop, r.top) };
        innerFace.AddRange(r.inner);
        var profile = new List<Vector2[]>
        {
            new[] { new Vector2(r.outerBottomR, r.outerBottomY), new Vector2(r.outerBottomR + 0.002f, (r.outerBottomY + r.top) / 2f), new Vector2(r.outerTop + 0.006f, r.top - 0.008f) },
            new[] { new Vector2(r.outerTop + 0.006f, r.top - 0.008f), new Vector2(r.outerTop, r.top), new Vector2(r.innerTop, r.top) },
            innerFace.ToArray(),
        };
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        foreach (Vector2[] strip in profile)
        {
            int start = verts.Count;
            float along = 0f;
            for (int p = 0; p < strip.Length; p++)
            {
                if (p > 0)
                    along += Vector2.Distance(strip[p], strip[p - 1]);
                for (int s = 0; s <= Sides; s++)
                {
                    float a = s / (float)Sides * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * strip[p].x, strip[p].y, Mathf.Sin(a) * strip[p].x));
                    // The inside texture's plain stave quarter (u 0.52 to 0.98, v below 0.48), back and forth around the ring so there is no seam;
                    // its grain runs up the faces as a stave's does.
                    uvs.Add(new Vector2(0.52f + 0.46f * Mathf.PingPong(s / 8f, 1f), 0.06f + along * 2.5f));
                }
            }
            for (int p = 0; p < strip.Length - 1; p++)
                for (int s = 0; s < Sides; s++)
                {
                    int a = start + p * (Sides + 1) + s, b = a + Sides + 1;
                    tris.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
                }
        }
        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        // Faces outward on the outside, up on the top and inward on the inside: flip any strip whose normals came out the wrong way.
        Vector3[] n = mesh.normals;
        bool flip = Vector3.Dot(n[0], new Vector3(1f, 0f, 0f)) < 0f; // the first vertex is on the outer face at angle 0
        if (flip)
        {
            for (int i = 0; i < tris.Count; i += 3)
            {
                int t = tris[i + 1];
                tris[i + 1] = tris[i + 2];
                tris[i + 2] = t;
            }
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
        }
        return mesh;
    }
}
