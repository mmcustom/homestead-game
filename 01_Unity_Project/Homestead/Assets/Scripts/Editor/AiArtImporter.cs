using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;

// Brings a model made from Mike's ComfyUI image-to-3D pictures into Resources/Art (Mike, 2026-12-04: "bring in everything").
// Blender (Art/Blender_Work/_tools/ai_import.py) has already rebuilt the model as one clean low mesh, baked its colour, normal, roughness and metal
// from the original, placed its anchors and exported Art/Blender_Work/<id>/export/<id>_model.fbx with <id>_basecolor.png, <id>_normal.png and
// <id>_mask.png beside it. Import copies those in, sets the importers, makes one HDRP/Lit material <id>.mat from the axe's, and saves
// Resources/Art/<id>.prefab: a root named <id> with every child of the FBX (the meshes and the empties, which are the anchors) under it.
// An existing prefab of that id is kept as <id>_previous.prefab the first time.
public static partial class AiArtImporter
{
    const string ArtDir = "Assets/Resources/Art/";
    const string Work = "../../Art/Blender_Work/";   // from the Unity project folder

    public static string Import(string id, float smoothnessMax = 1f, float metallicMax = 1f)
    {
        string src = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), Work + id + "/export/"));
        string fbxName = id + "_model.fbx";
        if (!File.Exists(src + fbxName))
            return "[AiArtImporter] No export at " + src + fbxName;
        foreach (string f in new[] { fbxName, id + "_basecolor.png", id + "_normal.png", id + "_mask.png" })
            if (File.Exists(src + f))
                File.Copy(src + f, ArtDir + f, true);
        AssetDatabase.Refresh();

        var bc = Texture(id + "_basecolor.png", t => { t.sRGBTexture = true; });
        var nm = Texture(id + "_normal.png", t => { t.textureType = TextureImporterType.NormalMap; });
        var mk = Texture(id + "_mask.png", t => { t.sRGBTexture = false; t.alphaSource = TextureImporterAlphaSource.FromInput; });
        var mi = (ModelImporter)AssetImporter.GetAtPath(ArtDir + fbxName);
        mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None; mi.importCameras = false; mi.importLights = false;
        mi.materialImportMode = ModelImporterMaterialImportMode.None;
        mi.SaveAndReimport();

        string matPath = ArtDir + id + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "tool_axe_wood.mat"));
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_BaseColorMap", bc);
        mat.SetTexture("_NormalMap", nm);
        mat.SetTexture("_MaskMap", mk);
        mat.SetFloat("_NormalScale", 1f);
        mat.SetFloat("_MetallicRemapMin", 0f); mat.SetFloat("_MetallicRemapMax", metallicMax);
        mat.SetFloat("_SmoothnessRemapMin", 0f); mat.SetFloat("_SmoothnessRemapMax", smoothnessMax);
        mat.SetFloat("_AORemapMin", 0f); mat.SetFloat("_AORemapMax", 1f);
        ResetKeywords(mat);
        EditorUtility.SetDirty(mat);

        string prefabPath = ArtDir + id + ".prefab";
        string previous = ArtDir + id + "_previous.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null && AssetDatabase.LoadAssetAtPath<GameObject>(previous) == null)
            AssetDatabase.CopyAsset(prefabPath, previous);

        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ArtDir + fbxName);
        Scene scene = EditorSceneManager.NewPreviewScene();
        int meshes = 0, anchors = 0;
        try
        {
            var inst = (GameObject)Object.Instantiate(fbx);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(inst, scene);
            var root = new GameObject(id);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
            var kids = new System.Collections.Generic.List<Transform>();
            foreach (Transform t in inst.transform)
                kids.Add(t);
            if (kids.Count == 0) // a lone mesh imports as the root itself
            {
                inst.name = id + "_mesh";
                kids.Add(inst.transform);
                inst = null;
            }
            foreach (Transform t in kids)
            {
                t.SetParent(root.transform, false);
                var r = t.GetComponent<MeshRenderer>();
                if (r != null) { r.sharedMaterial = mat; meshes++; }
                else anchors++;
            }
            if (inst != null)
                Object.DestroyImmediate(inst);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
        AssetDatabase.SaveAssets();
        return "[AiArtImporter] " + prefabPath + " (" + meshes + " meshes, " + anchors + " anchors)";
    }

    static Texture2D Texture(string file, System.Action<TextureImporter> set)
    {
        var ti = AssetImporter.GetAtPath(ArtDir + file) as TextureImporter;
        if (ti == null)
            return null;
        set(ti);
        ti.maxTextureSize = 2048;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + file);
    }

    static void ResetKeywords(Material m)
    {
        var hd = System.Type.GetType("UnityEditor.Rendering.HighDefinition.HDShaderUtils, Unity.RenderPipelines.HighDefinition.Editor");
        if (hd == null)
            return;
        foreach (var mi in hd.GetMethods())
            if (mi.Name == "ResetMaterialKeywords" && mi.GetParameters().Length == 1)
            {
                mi.Invoke(null, new object[] { m });
                return;
            }
    }
}
