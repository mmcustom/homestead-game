using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;

// The step ladders' art (Art/Blender_Work/step_ladder, docs/superpowers/plans/2026-12-12-step-ladders.md Task 3), the ModularArtBuilder way:
//   * Resources/Art/structure_step_ladder_<n>ft.prefab: a root with the FBX (Resources/Art/Source/structure_step_ladder_<n>ft_model.fbx) under
//     "Model", turned 180 degrees about Y so Blender's -Y (the treads) faces -Z, and one box collider over the whole ladder.
//   * The wood is the cabin's sawn plank material (Art/Modular/Materials/mod_floor_plank), so the ladders match the cabin floor; the
//     spreaders get a dark steel material, Art/Materials/step_ladder_metal.
//   * Then the three item icons, through ItemIconRenderer (which finds the art as structure_<id>).
public static class LadderArtBuilder
{
    const string Dir = "Assets/Resources/Art/";
    const string Src = Dir + "Source/";
    const string Wood = "Assets/Resources/Art/Modular/Materials/mod_floor_plank.mat";
    const string MetalPath = Dir + "Materials/step_ladder_metal.mat";
    const string Template = "Assets/Resources/Art/tool_axe_wood.mat";

    [MenuItem("Homestead/Art/Build Step Ladder Prefabs")]
    public static void BuildMenu() => Debug.Log(BuildAll());

    public static string BuildAll()
    {
        var materials = new Dictionary<string, Material>
        {
            { "step_ladder_wood", AssetDatabase.LoadAssetAtPath<Material>(Wood) },
            { "step_ladder_metal", MetalMaterial() },
        };
        var done = new List<string>();
        var ids = new List<string>();
        foreach (int feet in LadderRules.SizesFt)
        {
            string id = LadderRules.IdFor(feet);
            done.Add(Build("structure_" + id, materials));
            ids.Add(id);
        }
        AssetDatabase.SaveAssets();
        int icons = ItemIconRenderer.Render(ids, out string report);
        return "Step ladders: " + string.Join(", ", done) + $"; {icons} icons.\n" + report;
    }

    static Material MetalMaterial()
    {
        if (!AssetDatabase.IsValidFolder(Dir + "Materials"))
            AssetDatabase.CreateFolder(Dir.TrimEnd('/'), "Materials");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MetalPath);
        if (mat == null)
        {
            mat = new Material(AssetDatabase.LoadAssetAtPath<Material>(Template));
            AssetDatabase.CreateAsset(mat, MetalPath);
        }
        foreach (string t in new[] { "_BaseColorMap", "_NormalMap", "_MaskMap" })
            mat.SetTexture(t, null);
        mat.SetColor("_BaseColor", new Color(0.16f, 0.16f, 0.17f, 1f));
        mat.SetFloat("_Metallic", 0.8f);
        mat.SetFloat("_Smoothness", 0.45f);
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
