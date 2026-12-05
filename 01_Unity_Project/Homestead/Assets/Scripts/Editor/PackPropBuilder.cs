using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;

// Props made from the Asset Store packs Mike imported (2026-12-04), saved as Resources/Art/<id>.prefab for the code's swap points.
// Each prop is one or more pack prefabs, placed, turned and scaled to the size the code's primitive had, sitting on the ground (y = 0 at its lowest point).
// The packs' own HDRP materials are used (their HDRP support packages were imported), so nothing here touches materials.
//   * prop_cable_reel: the Wood Box Pack's cable coil (Abandoned World), 0.5 m across, axis upright, as ElectricianSite's reel.
//   * prop_cable_reel also gets black cable wound on (WindCable): the pack's spool is empty.
//   * prop_parts_boxes: two of its wooden crates stacked, about 0.6 x 0.5 x 0.4 m, as ElectricianSite's boxes of parts.
public static class PackPropBuilder
{
    const string ArtDir = "Assets/Resources/Art/";
    const string Boxes = "Assets/Abandoned World/Wood Box Free/Prefabs/";

    public struct Part
    {
        public string prefab;
        public Vector3 position;
        public Vector3 euler;
        public float scale;
        public Part(string prefab, Vector3 position, Vector3 euler, float scale) { this.prefab = prefab; this.position = position; this.euler = euler; this.scale = scale; }
    }

    [MenuItem("Homestead/Art/Build Pack Props")]
    public static void BuildMenu() => Debug.Log(BuildAll());

    public static string BuildAll()
    {
        var done = new List<string>
        {
            Build("prop_cable_reel", new[] { new Part(Boxes + "SM_Coil.prefab", Vector3.zero, Vector3.zero, 0.5f / 1.75f) }),
            // Wooden crates, not the pack's cardboard boxes: their printing (hazard symbols and the publisher's name) does not belong on a homestead.
            Build("prop_parts_boxes", new[]
            {
                new Part(Boxes + "SM_WoodBox_5.prefab", Vector3.zero, Vector3.zero, 0.62f),
                new Part(Boxes + "SM_WoodBox_8.prefab", new Vector3(0.02f, 0.28f, 0f), new Vector3(0f, 8f, 0f), 0.6f),
            }),
        };
        WindCable("prop_cable_reel");
        AssetDatabase.SaveAssets();
        return "[PackPropBuilder] " + string.Join(", ", done);
    }

    // The pack's spool is empty: wind black cable round its core, between the flanges (a cylinder of dark rubber, 85% of the flange's width, 70% of the core's height).
    static void WindCable(string id)
    {
        string path = ArtDir + id + ".prefab";
        string matPath = ArtDir + id + "_cable.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "tool_axe_wood.mat"));
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.SetColor("_BaseColor", new Color(0.035f, 0.035f, 0.04f));
        foreach (string t in new[] { "_BaseColorMap", "_NormalMap", "_MaskMap" })
            mat.SetTexture(t, null);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", 0.45f);
        EditorUtility.SetDirty(mat);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        Bounds b = default;
        bool any = false;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (!any) { b = r.bounds; any = true; }
            else b.Encapsulate(r.bounds);
        }
        Transform old = root.transform.Find("Cable");
        if (old != null)
            Object.DestroyImmediate(old.gameObject);
        var cable = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(cable.GetComponent<Collider>());
        cable.name = "Cable";
        cable.transform.SetParent(root.transform, false);
        cable.transform.localPosition = new Vector3(0f, b.center.y, 0f);
        cable.transform.localScale = new Vector3(b.size.x * 0.85f, b.size.y * 0.35f, b.size.z * 0.85f);
        cable.GetComponent<MeshRenderer>().sharedMaterial = mat;
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    // Builds one prop: the parts are placed as given, then the whole is lifted so its lowest point is on the ground and centred over the origin in x and z.
    public static string Build(string id, Part[] parts)
    {
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(id);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
            var body = new GameObject("Body");
            body.transform.SetParent(root.transform, false);
            foreach (Part p in parts)
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(p.prefab);
                if (source == null)
                    return id + " (missing " + p.prefab + ")";
                var go = (GameObject)PrefabUtility.InstantiatePrefab(source);
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
                go.transform.SetParent(body.transform, false);
                go.transform.localPosition = p.position;
                go.transform.localRotation = Quaternion.Euler(p.euler);
                go.transform.localScale = Vector3.one * p.scale;
                foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                foreach (LODGroup lod in go.GetComponentsInChildren<LODGroup>(true))
                    Object.DestroyImmediate(lod);
            }
            // Stack parts that sit on others: each part's given y is its height above the one below, so settle each onto the ground first.
            Bounds all = default;
            bool any = false;
            foreach (Renderer r in body.GetComponentsInChildren<Renderer>(true))
            {
                if (!any) { all = r.bounds; any = true; }
                else all.Encapsulate(r.bounds);
            }
            body.transform.localPosition = new Vector3(-all.center.x, -all.min.y, -all.center.z);
            PrefabUtility.SaveAsPrefabAsset(root, ArtDir + id + ".prefab");
            return id + " " + all.size.ToString("F2");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
