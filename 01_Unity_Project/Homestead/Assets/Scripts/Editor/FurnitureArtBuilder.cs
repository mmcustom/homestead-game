using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;

// The beds' art (Art/Blender_Work/furniture_beds, docs/superpowers/plans/2026-12-18-furniture.md Task 4), the LadderArtBuilder way:
//   * Resources/Art/structure_bed_{rough,mattress,store}.prefab: a root with the FBX (Resources/Art/Source/<id>_model.fbx) under "Model",
//     turned 180 degrees about Y so Blender's -Y (the foot of the bed) faces -Z, and one box collider over the whole bed.
//   * Resources/Art/item_straw_mattress.prefab: the loose straw tick, the same way.
//   * Materials (Resources/Art/Materials/bed_*.mat) from the axe's HDRP Lit, each with its texture from Resources/Art/Furniture:
//     the Rough Log Bed keeps Mike's own texture (mod_interior_furniture1); the ticking, quilt, cloth and turned wood are Claude's.
//   * Then the four item icons, through ItemIconRenderer (which finds a bed's art as structure_<id>).
public static class FurnitureArtBuilder
{
    const string Dir = "Assets/Resources/Art/";
    const string Src = Dir + "Source/";
    const string Tex = Dir + "Furniture/";
    const string Mats = Dir + "Materials/";
    const string Template = "Assets/Resources/Art/tool_axe_wood.mat";

    static readonly (string name, float smoothness)[] Materials =
    {
        ("bed_rough_wood", 0.15f), ("bed_ticking", 0.05f), ("bed_turned_wood", 0.35f), ("bed_cloth", 0.05f), ("bed_quilt", 0.05f),
    };

    public static readonly string[] Prefabs = { "structure_bed_rough", "structure_bed_mattress", "structure_bed_store", "item_straw_mattress" };

    [MenuItem("Homestead/Art/Build Furniture Prefabs")]
    public static void BuildMenu() => Debug.Log(BuildAll());

    public static string BuildAll()
    {
        var materials = new Dictionary<string, Material>();
        foreach (var (name, smoothness) in Materials)
            materials[name] = Material(name, smoothness);
        var done = new List<string>();
        foreach (string artId in Prefabs)
            done.Add(Build(artId, materials));
        AssetDatabase.SaveAssets();
        var ids = new List<string> { FurnitureRules.BedRoughId, FurnitureRules.BedMattressId, FurnitureRules.BedStoreId, FurnitureRules.StrawMattressId };
        int icons = ItemIconRenderer.Render(ids, out string report);
        return "Furniture: " + string.Join(", ", done) + $"; {icons} icons.\n" + report;
    }

    static Material Material(string name, float smoothness)
    {
        if (!AssetDatabase.IsValidFolder(Dir + "Materials"))
            AssetDatabase.CreateFolder(Dir.TrimEnd('/'), "Materials");
        string path = Mats + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(AssetDatabase.LoadAssetAtPath<Material>(Template));
            AssetDatabase.CreateAsset(mat, path);
        }
        foreach (string t in new[] { "_NormalMap", "_MaskMap" })
            mat.SetTexture(t, null);
        string texture = name == "bed_rough_wood" ? "bed_rough" : name;   // Mike's bed keeps its texture's own name
        mat.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + texture + "_basecolor.png"));
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", smoothness);
        UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(mat);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static string Build(string artId, Dictionary<string, Material> materials)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Src + artId + "_model.fbx");
        if (source == null)
            return artId + " (missing FBX)";
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(artId);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(source);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.name = "Model";
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * source.transform.localRotation;   // keep the importer's own turn (Blender Z up)
            Bounds b = default;
            bool any = false;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && materials.TryGetValue(mats[i].name, out Material m) && m != null)
                        mats[i] = m;
                r.sharedMaterials = mats;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            var box = root.AddComponent<BoxCollider>();
            box.center = b.center;
            box.size = b.size;
            PrefabUtility.SaveAsPrefabAsset(root, Dir + artId + ".prefab");
            return artId;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
