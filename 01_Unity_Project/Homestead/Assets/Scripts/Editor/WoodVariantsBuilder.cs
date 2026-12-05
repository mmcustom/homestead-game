using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;

// The wood set ContentDressing draws logs, firewood and branches from (Mike, 2026-12-04: "realistic looking logs and firewood as well as sticks and branches, no 2 are alike").
// Resources/Art/wood_variants.prefab holds one child per variant, each a MeshFilter and MeshRenderer, named by kind:
//   * Log_00..Log_11: logs made in Blender (Art/Blender_Work/wood_variants/wood_variants.blend), 0.8 to 3.2 m long and 0.3 m across, each with its own bend, taper,
//     bumps and knots; the bark is NatureManufacture's photo beech bark (two kinds, alternating) repeating along the length, the cut ends a ring texture.
//   * Branch_00..Branch_09: crooked, forked branches made the same way, 0.5 to 2 m long.
//   * Firewood_00..: the Awesome Free Scans scanned wood pieces (29) and the game's own item_firewood.
// All lie along their longest side; ContentDressing turns, flips and sizes each one where it is used.
public static class WoodVariantsBuilder
{
    const string Work = "../../Art/Blender_Work/wood_variants/";
    const string ArtDir = "Assets/Resources/Art/";
    const string ModelPath = ArtDir + "wood_variants_model.fbx";
    const string Bark = "Assets/NatureManufacture Assets/Forest Environment Dynamic Nature/Beech Trees/Models/Textures/T_beech_bark_0";
    const string Scans = "Assets/AwesomeFreeScans/WoodLogs/Prefabs/HighEndPC/";

    [MenuItem("Homestead/Art/Build Wood Variants")]
    public static void BuildMenu() => Debug.Log(Build());

    public static string Build()
    {
        string work = Path.GetFullPath(Path.Combine(Application.dataPath, "..", Work));
        File.Copy(work + "export/wood_variants_model.fbx", Full(ModelPath), true);
        File.Copy(work + "textures/wood_endgrain_basecolor.png", Full(ArtDir + "wood_endgrain_basecolor.png"), true);
        AssetDatabase.Refresh();
        var mi = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        mi.materialImportMode = ModelImporterMaterialImportMode.None;
        mi.importAnimation = false;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importCameras = false;
        mi.importLights = false;
        mi.SaveAndReimport();

        // NatureManufacture's mask maps are packed for their own bark shader (read by HDRP/Lit they darken the bark), so not used.
        Material barkA = Mat("wood_bark_a", Bark + "1_BC.tga", Bark + "1_N.tga", null);
        Material barkB = Mat("wood_bark_b", Bark + "2_BC.tga", Bark + "2_N.tga", null);
        Material end = Mat("wood_endgrain", ArtDir + "wood_endgrain_basecolor.png", null, null);
        end.SetFloat("_Smoothness", 0.15f);

        Scene scene = EditorSceneManager.NewPreviewScene();
        int logs = 0, branches = 0, firewood = 0;
        try
        {
            var root = new GameObject("wood_variants");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(ModelPath))
            {
                var mesh = o as Mesh;
                if (mesh == null || !(mesh.name.StartsWith("Log_") || mesh.name.StartsWith("Branch_")))
                    continue;
                int k = int.Parse(mesh.name.Substring(mesh.name.Length - 2));
                Add(root, mesh.name, mesh, new[] { k % 2 == 0 ? barkA : barkB, end });
                if (mesh.name.StartsWith("Log_")) logs++; else branches++;
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { Scans }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                MeshFilter mf = prefab.GetComponentInChildren<MeshFilter>(true);
                MeshRenderer mr = mf != null ? mf.GetComponent<MeshRenderer>() : null;
                if (mf == null || mr == null)
                    continue;
                Add(root, "Firewood_" + firewood.ToString("00"), mf.sharedMesh, mr.sharedMaterials);
                firewood++;
            }
            var own = Resources.Load<GameObject>("Art/item_firewood");
            MeshFilter ownMf = own != null ? own.GetComponentInChildren<MeshFilter>(true) : null;
            if (ownMf != null)
            {
                Add(root, "Firewood_" + firewood.ToString("00"), ownMf.sharedMesh, ownMf.GetComponent<MeshRenderer>().sharedMaterials);
                firewood++;
            }
            // Mike's own wood (2026-12-05): any Resources/Art/wood_extra_log_* and wood_extra_firewood_* prefab (AiArtImporter, lying along X) joins the set.
            foreach (string guid in AssetDatabase.FindAssets("wood_extra_ t:Prefab", new[] { "Assets/Resources/Art" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid), n = Path.GetFileNameWithoutExtension(p);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                MeshFilter mf = prefab.GetComponentInChildren<MeshFilter>(true);
                if (mf == null) continue;
                Material[] mats = mf.GetComponent<MeshRenderer>().sharedMaterials;
                if (n.StartsWith("wood_extra_log_")) { Add(root, "Log_" + (12 + logs).ToString("00") + "_" + n.Substring(15), mf.sharedMesh, mats); logs++; }
                else if (n.StartsWith("wood_extra_firewood_")) { Add(root, "Firewood_" + firewood.ToString("00") + "_" + n.Substring(20), mf.sharedMesh, mats); firewood++; }
            }
            PrefabUtility.SaveAsPrefabAsset(root, ArtDir + "wood_variants.prefab");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
        AssetDatabase.SaveAssets();
        return $"[WoodVariantsBuilder] {logs} logs, {branches} branches, {firewood} firewood";
    }

    static string Full(string assetPath) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));

    static void Add(GameObject root, string name, Mesh mesh, Material[] materials)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = materials;
    }

    static Material Mat(string id, string baseMap, string normalMap, string maskMap)
    {
        string path = ArtDir + id + ".mat";
        var template = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "tool_axe_wood.mat");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(template);
            AssetDatabase.CreateAsset(m, path);
        }
        m.CopyPropertiesFromMaterial(template);
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(baseMap));
        m.SetTexture("_NormalMap", normalMap != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(normalMap) : null);
        m.SetTexture("_MaskMap", maskMap != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(maskMap) : null);
        m.SetFloat("_NormalScale", 1f);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_MetallicRemapMax", 0f);
        m.SetFloat("_Smoothness", 0.2f);
        m.SetFloat("_SmoothnessRemapMax", 0.4f);
        var reset = System.Type.GetType("UnityEditor.Rendering.HighDefinition.HDShaderUtils, Unity.RenderPipelines.HighDefinition.Editor");
        if (reset != null)
            foreach (var mt in reset.GetMethods())
                if (mt.Name == "ResetMaterialKeywords" && mt.GetParameters().Length == 1)
                {
                    mt.Invoke(null, new object[] { m });
                    break;
                }
        EditorUtility.SetDirty(m);
        return m;
    }
}
