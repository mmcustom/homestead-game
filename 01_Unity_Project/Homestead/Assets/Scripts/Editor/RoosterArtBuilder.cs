using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;

// Rooster art (Mike, 2026-12-05): his "Rooster.glb" (ComfyUI Assets\Animals\Chickens) as the rooster CoopFlock draws, at Resources/Art/livestock_rooster.
//   * Blender side (Art/Blender_Work/livestock_rooster/livestock_rooster_ai.blend, ai_import.item): the image-to-3D mesh turned to face Blender -Y,
//     rebuilt to 12k triangles with baked textures; AiArtImporter brought it in as a static prefab with its material.
//   * Here: the static mesh is skinned onto the Animal pack deluxe hen's own skeleton (livestock_hen_2), so the hens' Animator and clips
//     (idle, walk, eat, run, die) drive it unchanged. The rooster is fitted over the hen's bind shape (feet on her feet, the same length nose to tail) and
//     each of its vertices takes the bone weights of the nearest hen vertices (the four nearest, by inverse distance). The prefab is the hen's, with the
//     rooster mesh and material in place of hers.
public static class RoosterArtBuilder
{
    const string ArtDir = "Assets/Resources/Art/";

    [MenuItem("Homestead/Art/Build Rooster")]
    public static void BuildMenu() => Debug.Log(Build());

    [MenuItem("Homestead/Art/Build Mike's Chick")]
    public static void BuildChickMenu() => Debug.Log(Skin("livestock_chick_mike", "livestock_chick_0"));

    public static string Build() => Skin("livestock_rooster", "livestock_hen_2");

    // Any static AiArtImporter animal (id: its _model.fbx and .mat in Resources/Art) skinned onto a rigged template prefab's skeleton, saved as Resources/Art/<id>.prefab.
    // The chick (Mike's Chick.glb as livestock_chick_mike, 2026-12-05) uses the Animal pack deluxe v2 chick (livestock_chick_0).
    public static string Skin(string Id, string HenId) => Skin(Id, HenId, Id);

    // The same, saved under another name (the turkey's rigs, 2026-12-07: animal_turkey_tom_rig, whose still animal_turkey_tom stays for the carcass).
    public static string Skin(string ModelId, string HenId, string Id)
    {
        string modelId = ModelId;
        var henPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArtDir + HenId + ".prefab");
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ArtDir + modelId + "_model.fbx");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + modelId + ".mat");
        if (henPrefab == null || model == null || mat == null)
            return "[RoosterArtBuilder] needs " + HenId + ".prefab, " + modelId + "_model.fbx and " + modelId + ".mat (AiArtImporter.Import first)";

        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var hen = (GameObject)PrefabUtility.InstantiatePrefab(henPrefab, scene);
            PrefabUtility.UnpackPrefabInstance(hen, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            hen.name = Id;
            SkinnedMeshRenderer smr = hen.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Mesh henMesh = smr.sharedMesh;
            BoneWeight[] henWeights = henMesh.boneWeights;
            // Everything is fitted in world space as the template stands (its mesh space can be turned: the pack chick's is), each hen vertex where its
            // bones put it.
            Transform[] bones = smr.bones;
            Matrix4x4[] skin = new Matrix4x4[bones.Length];
            for (int b = 0; b < bones.Length; b++)
                skin[b] = bones[b].localToWorldMatrix * henMesh.bindposes[b];
            Vector3[] henMeshVerts = henMesh.vertices;
            var henVerts = new Vector3[henMeshVerts.Length];
            for (int j = 0; j < henVerts.Length; j++)
                henVerts[j] = Blend(skin, henWeights[j]).MultiplyPoint3x4(henMeshVerts[j]);

            // The rooster's vertices in the hen mesh's space: its FBX node transforms applied, then fitted to the hen's bounds.
            var roosterGo = (GameObject)Object.Instantiate(model);
            SceneManagerMove(roosterGo, scene);
            MeshFilter mf = roosterGo.GetComponentInChildren<MeshFilter>();
            Mesh src = mf.sharedMesh;
            Vector3[] rv = src.vertices;
            Matrix4x4 toWorld = mf.transform.localToWorldMatrix;
            for (int i = 0; i < rv.Length; i++)
                rv[i] = toWorld.MultiplyPoint3x4(rv[i]);
            Vector3[] rn = src.normals;
            Vector4[] rt = src.tangents;
            for (int i = 0; i < rn.Length; i++)
                rn[i] = toWorld.MultiplyVector(rn[i]).normalized;
            for (int i = 0; i < rt.Length; i++)
            {
                Vector3 t = toWorld.MultiplyVector(rt[i]).normalized;
                rt[i] = new Vector4(t.x, t.y, t.z, rt[i].w);
            }

            // The hen faces the way her head bone lies from her hips; turn the rooster (made facing +Z) the same way.
            Transform head = Find(hen.transform, "head") ?? Find(hen.transform, "neck");
            Bounds hb = Bounds(henVerts);
            Vector3 henFwd = head != null ? head.position - hb.center : Vector3.forward;
            henFwd.y = 0f;
            Quaternion turn = Quaternion.FromToRotation(Vector3.forward, henFwd.sqrMagnitude > 1e-6f ? henFwd.normalized : Vector3.forward);
            for (int i = 0; i < rv.Length; i++) rv[i] = turn * rv[i];
            for (int i = 0; i < rn.Length; i++) rn[i] = turn * rn[i];
            for (int i = 0; i < rt.Length; i++) { Vector3 t = turn * (Vector3)rt[i]; rt[i] = new Vector4(t.x, t.y, t.z, rt[i].w); }

            Bounds rb = Bounds(rv);
            Vector3 hAxis = new Vector3(Mathf.Abs(henFwd.x), 0f, Mathf.Abs(henFwd.z));
            float henLen = hAxis.x > hAxis.z ? hb.size.x : hb.size.z, roosterLen = hAxis.x > hAxis.z ? rb.size.x : rb.size.z;
            float s = henLen / Mathf.Max(1e-4f, roosterLen);
            for (int i = 0; i < rv.Length; i++)
            {
                Vector3 p = (rv[i] - new Vector3(rb.center.x, rb.min.y, rb.center.z)) * s;
                rv[i] = p + new Vector3(hb.center.x, hb.min.y, hb.center.z);
            }

            // Weights: the four nearest hen vertices, by inverse distance, merged per bone and cut back to the four strongest.
            var weights = new BoneWeight[rv.Length];
            var near = new int[4];
            var dist = new float[4];
            for (int i = 0; i < rv.Length; i++)
            {
                for (int k = 0; k < 4; k++) { near[k] = -1; dist[k] = float.MaxValue; }
                for (int j = 0; j < henVerts.Length; j++)
                {
                    float d = (henVerts[j] - rv[i]).sqrMagnitude;
                    if (d >= dist[3]) continue;
                    int k = 3;
                    while (k > 0 && d < dist[k - 1]) { dist[k] = dist[k - 1]; near[k] = near[k - 1]; k--; }
                    dist[k] = d; near[k] = j;
                }
                var sum = new Dictionary<int, float>();
                for (int k = 0; k < 4; k++)
                {
                    if (near[k] < 0) continue;
                    float w = 1f / (Mathf.Sqrt(dist[k]) + 1e-4f);
                    BoneWeight b = henWeights[near[k]];
                    Add(sum, b.boneIndex0, b.weight0 * w); Add(sum, b.boneIndex1, b.weight1 * w);
                    Add(sum, b.boneIndex2, b.weight2 * w); Add(sum, b.boneIndex3, b.weight3 * w);
                }
                weights[i] = Top4(sum);
            }

            // Back into mesh space: undo the vertex's own blend of bone matrices, so at this pose it lands where it was fitted.
            for (int i = 0; i < rv.Length; i++)
            {
                Matrix4x4 inv = Blend(skin, weights[i]).inverse;
                rv[i] = inv.MultiplyPoint3x4(rv[i]);
                if (i < rn.Length) rn[i] = inv.MultiplyVector(rn[i]).normalized;
                if (i < rt.Length) { Vector3 t = inv.MultiplyVector(rt[i]).normalized; rt[i] = new Vector4(t.x, t.y, t.z, rt[i].w); }
            }

            var mesh = new Mesh { name = Id + "_skinned" };
            mesh.indexFormat = rv.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = rv;
            mesh.normals = rn;
            if (rt.Length == rv.Length) mesh.tangents = rt;
            mesh.uv = src.uv;
            mesh.triangles = src.triangles;
            mesh.boneWeights = weights;
            mesh.bindposes = henMesh.bindposes;
            mesh.RecalculateBounds();
            string meshPath = ArtDir + Id + "_skinned.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);

            smr.sharedMesh = mesh;
            smr.sharedMaterials = new[] { mat };
            smr.localBounds = mesh.bounds;
            Object.DestroyImmediate(roosterGo);
            PrefabUtility.SaveAsPrefabAsset(hen, ArtDir + Id + ".prefab");
            AssetDatabase.SaveAssets();
            return "[RoosterArtBuilder] " + ArtDir + Id + ".prefab: " + rv.Length + " vertices on the hen's " + smr.bones.Length + " bones, fitted x" + s.ToString("F3");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    static void SceneManagerMove(GameObject go, Scene scene) => UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);

    static Transform Find(Transform t, string part)
    {
        if (t.name.ToLowerInvariant().Contains(part)) return t;
        foreach (Transform c in t)
        {
            Transform f = Find(c, part);
            if (f != null) return f;
        }
        return null;
    }

    static Matrix4x4 Blend(Matrix4x4[] skin, BoneWeight w)
    {
        var m = new Matrix4x4();
        void Add4(int i, float f) { if (f <= 0f) return; Matrix4x4 s = skin[i]; for (int k = 0; k < 16; k++) m[k] += s[k] * f; }
        Add4(w.boneIndex0, w.weight0); Add4(w.boneIndex1, w.weight1); Add4(w.boneIndex2, w.weight2); Add4(w.boneIndex3, w.weight3);
        return m;
    }

    static Bounds Bounds(Vector3[] v)
    {
        var b = new Bounds(v[0], Vector3.zero);
        foreach (Vector3 p in v) b.Encapsulate(p);
        return b;
    }

    static void Add(Dictionary<int, float> sum, int bone, float w)
    {
        if (w <= 0f) return;
        sum.TryGetValue(bone, out float had);
        sum[bone] = had + w;
    }

    static BoneWeight Top4(Dictionary<int, float> sum)
    {
        var list = new List<KeyValuePair<int, float>>(sum);
        list.Sort((a, b) => b.Value.CompareTo(a.Value));
        float total = 0f;
        for (int i = 0; i < list.Count && i < 4; i++) total += list[i].Value;
        var bw = new BoneWeight();
        if (total <= 0f) { bw.boneIndex0 = 0; bw.weight0 = 1f; return bw; }
        if (list.Count > 0) { bw.boneIndex0 = list[0].Key; bw.weight0 = list[0].Value / total; }
        if (list.Count > 1) { bw.boneIndex1 = list[1].Key; bw.weight1 = list[1].Value / total; }
        if (list.Count > 2) { bw.boneIndex2 = list[2].Key; bw.weight2 = list[2].Value / total; }
        if (list.Count > 3) { bw.boneIndex3 = list[3].Key; bw.weight3 = list[3].Value / total; }
        return bw;
    }
}
