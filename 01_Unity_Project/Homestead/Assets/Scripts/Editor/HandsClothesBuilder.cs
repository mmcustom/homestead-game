using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// New hands H2b (Mike, 2026-11-30): the sleeves and mittens on the new arms, made from the arm mesh itself so they bend with the same bones (no Blender round trip):
// the arm's triangles over the right stretch of the arm are copied, pushed out along the surface and given their own wrap-around UVs and material.
//   * Sleeve_Flannel: the everyday plaid work shirt, rolled to mid-forearm with a thicker rolled cuff (shown when nothing is worn on the Upper Body).
//   * Sleeve_Buckskin: the Buckskin Coat's sleeve, down to the wrist (shown while the coat is worn).
//   * Mittens: the Fur Mittens over the hand and fingers, swollen and smoothed into a mitten (shown while they are worn).
// HandsArmsBuilder calls Add for each arm it builds; PlayerHands shows the right ones for what is worn. The textures are generated here (plaid, leather, fur)
// and saved in Resources/Art with their materials.
public static class HandsClothesBuilder
{
    const string ArtDir = "Assets/Resources/Art/";
    public const string Flannel = "Sleeve_Flannel", Buckskin = "Sleeve_Buckskin", Mittens = "Mittens";

    // Sizes in metres on the real arm; the pack's mesh is in hundredths (MeshScale).
    const float MeshScale = 0.01f;
    const float FlannelThick = 0.006f, CuffThick = 0.014f, CuffLength = 0.035f, BuckskinThick = 0.009f, MittenThick = 0.016f;

    struct Region
    {
        public float from, to;   // along the arm's length (mesh y), from the shoulder end
    }

    // Adds the three garments under the arm's skinned mesh renderer, sharing its bones. sex picks the mesh assets' names.
    public static void Add(SkinnedMeshRenderer arm, string sex)
    {
        Mesh source = arm.sharedMesh;
        float elbow = BindY(arm, "forearm_up_deform"), wrist = BindY(arm, "hand_joint");
        float end = source.bounds.max.y + 1f;
        float start = source.bounds.min.y - 1f;

        Material flannel = GarmentMaterial("hands_sleeve_flannel", Plaid, 0.22f);
        Material buckskin = GarmentMaterial("hands_sleeve_buckskin", Leather, 0.30f);
        Material fur = GarmentMaterial("hands_mittens_fur", Fur, 0.10f);

        float rolledTo = elbow + 0.5f * (wrist - elbow);
        Make(arm, Flannel, MeshFor(source, "hands_sleeve_flannel_" + sex, new Region { from = start, to = rolledTo }, FlannelThick, rolledTo, CuffThick, 0), flannel);
        Make(arm, Buckskin, MeshFor(source, "hands_sleeve_buckskin_" + sex, new Region { from = start, to = wrist + 0.004f * MeshScale }, BuckskinThick, 0f, 0f, 0), buckskin);
        Make(arm, Mittens, MeshFor(source, "hands_mittens_" + sex, new Region { from = wrist - 0.012f * MeshScale, to = end }, MittenThick, 0f, 0f, 12), fur);
    }

    static float BindY(SkinnedMeshRenderer arm, string bone)
    {
        for (int i = 0; i < arm.bones.Length; i++)
            if (arm.bones[i] != null && arm.bones[i].name == bone)
                return arm.sharedMesh.bindposes[i].inverse.MultiplyPoint3x4(Vector3.zero).y;
        return 0f;
    }

    static void Make(SkinnedMeshRenderer arm, string name, Mesh mesh, Material material)
    {
        Transform old = arm.transform.Find(name);
        if (old != null)
            Object.DestroyImmediate(old.gameObject);
        var go = new GameObject(name);
        go.transform.SetParent(arm.transform, false);
        var smr = go.AddComponent<SkinnedMeshRenderer>();
        smr.sharedMesh = mesh;
        smr.bones = arm.bones;
        smr.rootBone = arm.rootBone;
        smr.sharedMaterial = material;
        smr.updateWhenOffscreen = false; // keep ArtSwap.SetViewLayer's huge bounds (see HandsArmsBuilder)
        smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.SetActive(name == Flannel); // the everyday shirt by default; PlayerHands decides in play
    }

    // --- The mesh ---

    // The arm's triangles whose three corners lie in the region, pushed out along the (welded) surface normal by thick, plus cuffThick over the last CuffLength
    // before cuffAt (a rolled cuff), smoothed smoothSteps times first (a mitten), with wrap-around UVs: u around the arm, v along it (one plaid repeat per 10 cm).
    static readonly Dictionary<string, Mesh> built = new Dictionary<string, Mesh>();

    // HandsArmsBuilder calls this once at the start of a build: the garment meshes are made again.
    public static void BeginBuild() => built.Clear();

    static Mesh MeshFor(Mesh source, string assetName, Region region, float thick, float cuffAt, float cuffThick, int smoothSteps)
    {
        if (built.TryGetValue(assetName, out Mesh done) && done != null)
            return done;
        Vector3[] pos = source.vertices;
        Vector3[] nrm = source.normals;
        BoneWeight[] weights = source.boneWeights;
        int[] tris = source.triangles;

        // Weld the copies the UV seams make, so a pushed-out surface doesn't open up at them.
        var group = new int[pos.Length];
        var key = new Dictionary<Vector3Int, int>();
        for (int i = 0; i < pos.Length; i++)
        {
            var k = Vector3Int.RoundToInt(pos[i] / (MeshScale * 0.0005f));
            if (!key.TryGetValue(k, out int g))
                key[k] = g = key.Count;
            group[i] = g;
        }
        int groups = key.Count;

        var keep = new List<int>();
        var used = new bool[pos.Length];
        for (int t = 0; t < tris.Length; t += 3)
        {
            bool inside = true;
            for (int c = 0; c < 3; c++)
            {
                float y = pos[tris[t + c]].y;
                if (y < region.from || y > region.to)
                    inside = false;
            }
            if (!inside)
                continue;
            for (int c = 0; c < 3; c++)
            {
                keep.Add(tris[t + c]);
                used[tris[t + c]] = true;
            }
        }

        // Positions and normals per welded group.
        var gPos = new Vector3[groups];
        var gNrm = new Vector3[groups];
        var gCount = new int[groups];
        for (int i = 0; i < pos.Length; i++)
        {
            if (!used[i])
                continue;
            gPos[group[i]] += pos[i];
            gNrm[group[i]] += nrm[i];
            gCount[group[i]]++;
        }
        for (int g = 0; g < groups; g++)
            if (gCount[g] > 0)
            {
                gPos[g] /= gCount[g];
                gNrm[g] = gNrm[g].normalized;
            }

        // A mitten: swell first (along the normal) and then smooth, so the fingers merge into one rounded shape.
        if (smoothSteps > 0)
        {
            for (int g = 0; g < groups; g++)
                gPos[g] += gNrm[g] * thick * MeshScale;
            var neighbours = new List<int>[groups];
            var edgeUse = new Dictionary<long, int>();
            for (int t = 0; t < keep.Count; t += 3)
                for (int c = 0; c < 3; c++)
                {
                    int a = group[keep[t + c]], b = group[keep[t + (c + 1) % 3]];
                    (neighbours[a] ?? (neighbours[a] = new List<int>())).Add(b);
                    (neighbours[b] ?? (neighbours[b] = new List<int>())).Add(a);
                    long e = a < b ? (long)a * groups + b : (long)b * groups + a;
                    edgeUse[e] = edgeUse.TryGetValue(e, out int u) ? u + 1 : 1;
                }
            // The open edge at the wrist stays where it is (smoothing it frays it into points).
            var pinned = new bool[groups];
            foreach (var pair in edgeUse)
                if (pair.Value == 1)
                {
                    pinned[(int)(pair.Key / groups)] = true;
                    pinned[(int)(pair.Key % groups)] = true;
                }
            for (int step = 0; step < smoothSteps; step++)
            {
                var next = (Vector3[])gPos.Clone();
                for (int g = 0; g < groups; g++)
                {
                    if (neighbours[g] == null || pinned[g])
                        continue;
                    Vector3 sum = Vector3.zero;
                    foreach (int n in neighbours[g])
                        sum += gPos[n];
                    next[g] = Vector3.Lerp(gPos[g], sum / neighbours[g].Count, 0.6f);
                }
                gPos = next;
            }
            // Smoothing shrinks a shape: push back out a little.
            for (int g = 0; g < groups; g++)
                gPos[g] += gNrm[g] * thick * 0.5f * MeshScale;
        }

        // The new vertices: one per arm vertex used.
        var map = new int[pos.Length];
        var vPos = new List<Vector3>();
        var vNrm = new List<Vector3>();
        var vUv = new List<Vector2>();
        var vWeights = new List<BoneWeight>();
        float centreX = source.bounds.center.x, centreZ = source.bounds.center.z;
        for (int i = 0; i < pos.Length; i++)
        {
            if (!used[i])
                continue;
            int g = group[i];
            Vector3 p = gPos[g];
            if (smoothSteps == 0)
            {
                float extra = cuffThick > 0f && p.y > cuffAt - CuffLength * MeshScale ? cuffThick : thick;
                p += gNrm[g] * extra * MeshScale;
            }
            map[i] = vPos.Count;
            vPos.Add(p);
            vNrm.Add(gNrm[g]);
            float around = Mathf.Atan2(p.z - centreZ, p.x - centreX) / (2f * Mathf.PI) + 0.5f;
            vUv.Add(new Vector2(around * 2f, p.y / (0.10f * MeshScale)));
            vWeights.Add(weights[i]);
        }
        var outTris = new int[keep.Count];
        for (int i = 0; i < keep.Count; i++)
            outTris[i] = map[keep[i]];

        var mesh = new Mesh { name = assetName };
        mesh.SetVertices(vPos);
        mesh.SetNormals(vNrm);
        mesh.SetUVs(0, vUv);
        mesh.boneWeights = vWeights.ToArray();
        mesh.bindposes = source.bindposes;
        mesh.SetTriangles(outTris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();

        // Made fresh once per build (BeginBuild), then shared by every arm of every prefab of that build (each arm asks again).
        string path = ArtDir + assetName + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        built[assetName] = mesh;
        return mesh;
    }

    // --- Textures and materials ---

    delegate Color Painter(int x, int y, int size, System.Random random);

    static Material GarmentMaterial(string id, Painter paint, float smoothness)
    {
        string texPath = ArtDir + id + "_basecolor.png";
        if (!File.Exists(texPath))
        {
            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            var random = new System.Random(id.GetHashCode());
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = paint(x, y, size, random);
            tex.SetPixels(pixels);
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath);
        }

        string matPath = ArtDir + id + ".mat";
        var template = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "hands_skin.mat");
        var mat = new Material(template);
        mat.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
        mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
        mat.SetTexture("_NormalMap", null);
        mat.SetTexture("_MaskMap", null);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_DoubleSidedEnable", 1f);   // the open end of a sleeve shows its inside
        mat.SetFloat("_CullMode", 0f);
        mat.SetFloat("_CullModeForward", 0f);
        ResetKeywords(mat);
        var existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (existing != null)
        {
            existing.CopyPropertiesFromMaterial(mat);
            ResetKeywords(existing);
            EditorUtility.SetDirty(existing);
            return existing;
        }
        AssetDatabase.CreateAsset(mat, matPath);
        return mat;
    }

    static void ResetKeywords(Material mat)
    {
        System.Type util = System.Type.GetType("UnityEditor.Rendering.HighDefinition.HDShaderUtils, Unity.RenderPipelines.HighDefinition.Editor");
        if (util == null)
            return;
        foreach (var m in util.GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public))
            if (m.Name == "ResetMaterialKeywords" && m.GetParameters().Length == 1)
            {
                m.Invoke(null, new object[] { mat });
                return;
            }
    }

    // A red and black buffalo-check flannel with a thin yellow line, and a little weave noise.
    static Color Plaid(int x, int y, int size, System.Random r)
    {
        int period = size / 2;
        bool bandX = (x % period) < period / 2, bandY = (y % period) < period / 2;
        Color red = new Color(0.50f, 0.07f, 0.05f), dark = new Color(0.07f, 0.04f, 0.04f);
        Color c = bandX && bandY ? dark * 0.8f : bandX || bandY ? Color.Lerp(red, dark, 0.55f) : red;
        if (Mathf.Abs((x % period) - period * 0.75f) < 2f || Mathf.Abs((y % period) - period * 0.75f) < 2f)
            c = Color.Lerp(c, new Color(0.75f, 0.62f, 0.25f), 0.6f);
        float weave = ((x + y) % 4 < 2 ? 0.06f : -0.04f) + (float)r.NextDouble() * 0.06f;
        return c * (1f + weave);
    }

    // Smoked buckskin: a warm tan with soft blotches.
    static Color Leather(int x, int y, int size, System.Random r)
    {
        float n = Mathf.PerlinNoise(x * 0.02f, y * 0.02f) * 0.6f + Mathf.PerlinNoise(x * 0.11f, y * 0.11f) * 0.4f;
        return Color.Lerp(new Color(0.42f, 0.30f, 0.18f), new Color(0.64f, 0.49f, 0.32f), n) * (0.97f + (float)r.NextDouble() * 0.06f);
    }

    // Brown fur with fine streaks along the length.
    static Color Fur(int x, int y, int size, System.Random r)
    {
        float streak = Mathf.PerlinNoise(x * 0.35f, y * 0.04f);
        float fleck = (float)r.NextDouble();
        return Color.Lerp(new Color(0.22f, 0.15f, 0.10f), new Color(0.52f, 0.40f, 0.28f), streak * 0.8f + fleck * 0.2f);
    }
}
