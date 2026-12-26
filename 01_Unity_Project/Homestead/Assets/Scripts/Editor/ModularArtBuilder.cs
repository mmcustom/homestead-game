using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;

// The modular Small Cabin's art (Art/Blender_Work/mod_log_wall, docs/superpowers/plans/2026-12-11-modular-small-cabin.md Task 4), made into
// Resources/Art/Modular/<artId>.prefab for BlueprintArt. The FBX files and texture PNGs are in Resources/Art/Modular/Source.
//   * Each prefab is a root with the FBX under "Model", turned 180 degrees about Y: the importer brings Blender's (x, y, z) in as (-x, z, -y), so
//     turned it reads (x, z, y), the frame CabinLayout.RingToLocal places pieces in (along the wall +X, up +Y, toward the back +Z).
//   * HDRP Lit materials are made from the PNGs, copied from an existing project material (as PackPropBuilder does) so the keywords are right.
//   * Colliders: a box for footing and floor tiles, a mesh collider per mesh for everything else.
//   * The window walls get the six-pane sash as a child "Sash" (the side walls' half a log higher); the gable's window has its sash in its model.
//   * The fireplace's Hearth & Firebox gets its inside stone surround, raised hearth and mantel as a child "Surround".
public static class ModularArtBuilder
{
    const string Dir = "Assets/Resources/Art/Modular/";
    const string Src = Dir + "Source/";
    const string MatDir = Dir + "Materials/";
    const string Template = "Assets/Resources/Art/tool_axe_wood.mat";

    public static readonly string[] ArtIds =
    {
        "mod_footing", "mod_footing_side", "mod_footing_corner", "mod_floor",
        "mod_log_wall", "mod_log_wall_side", "mod_log_wall_corner", "mod_log_wall_corner_mirror", "mod_door_wall", "mod_window_wall", "mod_window_wall_side",
        "mod_gable_wall", "mod_gable_window_wall", "mod_roof_frame", "mod_roof", "mod_gable_trim", "mod_front_steps", "mod_cabin_door",
        "mod_fireplace_hearth", "mod_fireplace_chimney",   // the stone Fireplace & Chimney add-on (2026-12-19, Art/Blender_Work/fireplace)
        "mod_window_shutters", "mod_window_shutters_side", "mod_window_flowerbox", "mod_window_flowerbox_side",   // the cabin add-ons (2026-12-26, Art/Blender_Work/cabin_addons, from Mike's models)
    };

    // Material name in the FBX -> the texture set it uses (null: a plain colour).
    static readonly Dictionary<string, string> TextureSets = new Dictionary<string, string>
    {
        { "mod_log_wall_log", "mod_log_wall_log" }, { "mod_log_wall_end", "mod_log_wall_end" }, { "mod_log_wall_chink", "mod_log_wall_chink" },
        { "mod_footing_stone", "mod_footing_stone" }, { "mod_floor_plank", "mod_floor_plank" }, { "mod_roof_shake", "mod_roof_shake" },
        { "Material_0", "mod_cabin_door" }, { "mod_window_glass", null }, { "mod_fireplace_stone", "mod_fireplace_stone" },
        { "mod_hearth_stone", "mod_hearth_stone" }, { "mod_mantel_wood", "mod_mantel_wood" },   // the fireplace's inside surround (2026-12-23)
        { "mod_shutter_wood", "mod_shutter_wood" },   // the shutters (2026-12-26)
        { "mod_flowerbox_wood", "mod_flowerbox_wood" }, { "mod_flowerbox_soil", "mod_flowerbox_soil" },   // the flower boxes (2026-12-26)
        { "mod_violet", "mod_violet" }, { "mod_violet_faded", "mod_violet_faded" },   // their violets, cut-out cards
    };

    // A side wall's window sits half a log higher than a front or back one, and its wall frame faces the other way: its add-ons are the same
    // model, lifted and turned round (2026-12-26).
    static readonly Dictionary<string, string> LiftedFrom = new Dictionary<string, string>
    {
        { "mod_window_shutters_side", "mod_window_shutters" }, { "mod_window_flowerbox_side", "mod_window_flowerbox" },
    };
    const float SideWindowLift = 0.15f;

    // Builds only these prefabs, so the others aren't re-saved.
    public static string BuildIds(params string[] ids)
    {
        SetUpTextures();
        var materials = new Dictionary<string, Material>();
        foreach (var kv in TextureSets)
            materials[kv.Key] = MakeMaterial(kv.Key == "Material_0" ? "mod_cabin_door" : kv.Key, kv.Value);
        var done = new List<string>();
        foreach (string id in ids)
            done.Add(Build(id, materials));
        AssetDatabase.SaveAssets();
        return "[ModularArtBuilder] " + string.Join(", ", done);
    }

    [MenuItem("Homestead/Art/Build Modular Cabin Prefabs")]
    public static void BuildMenu() => Debug.Log(BuildAll());

    public static string BuildAll()
    {
        SetUpTextures();
        var materials = new Dictionary<string, Material>();
        foreach (var kv in TextureSets)
            materials[kv.Key] = MakeMaterial(kv.Key == "Material_0" ? "mod_cabin_door" : kv.Key, kv.Value);
        var done = new List<string>();
        foreach (string id in ArtIds)
            done.Add(Build(id, materials));
        AssetDatabase.SaveAssets();
        return "[ModularArtBuilder] " + string.Join(", ", done);
    }

    static void SetUpTextures()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Src.TrimEnd('/') }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                continue;
            bool normal = path.EndsWith("_normal.png"), mask = path.EndsWith("_mask.png");
            TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            bool srgb = !normal && !mask;
            if (importer.textureType != type || importer.sRGBTexture != srgb)
            {
                importer.textureType = type;
                importer.sRGBTexture = srgb;
                importer.SaveAndReimport();
            }
        }
    }

    static Material MakeMaterial(string name, string set)
    {
        if (!AssetDatabase.IsValidFolder(MatDir.TrimEnd('/')))
            AssetDatabase.CreateFolder(Dir.TrimEnd('/'), "Materials");
        string path = MatDir + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(AssetDatabase.LoadAssetAtPath<Material>(Template));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Metallic", 0f);
        if (set == null)
        {
            // Window glass: see-through with a faint green-grey tint and a sharp shine (playtest 2026-12-12: you could not see in or out).
            foreach (string t in new[] { "_BaseColorMap", "_NormalMap", "_MaskMap" })
                mat.SetTexture(t, null);
            mat.SetFloat("_SurfaceType", 1f);         // transparent
            mat.SetFloat("_BlendMode", 0f);           // alpha
            mat.SetFloat("_AlphaCutoffEnable", 0f);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_TransparentZWrite", 0f);
            mat.SetFloat("_DoubleSidedEnable", 1f);   // seen from inside the cabin too
            mat.SetColor("_BaseColor", new Color(0.62f, 0.7f, 0.7f, 0.18f));
            mat.SetFloat("_Smoothness", 0.95f);
            UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(mat);
        }
        else
        {
            mat.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Src + set + "_basecolor.png"));
            mat.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Src + set + "_normal.png"));
            mat.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Src + set + "_mask.png"));
            mat.SetFloat("_Smoothness", 0.25f);
            // The flower boxes' violets are cut-out cards (2026-12-26): clipped at their edges and seen from both sides.
            bool card = set.StartsWith("mod_violet");
            mat.SetFloat("_AlphaCutoffEnable", card ? 1f : 0f);
            mat.SetFloat("_AlphaCutoff", 0.5f);
            mat.SetFloat("_DoubleSidedEnable", card ? 1f : 0f);
            if (card)
                UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(mat);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static GameObject Model(string id, Transform parent, Scene scene, Dictionary<string, Material> materials, string name)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Src + id + "_model.fbx");
        if (source == null)
            return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * source.transform.localRotation;   // keep the importer's own turn (Blender Z up)
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null && materials.TryGetValue(mats[i].name, out Material m))
                    mats[i] = m;
            r.sharedMaterials = mats;
        }
        return go;
    }

    static string Build(string id, Dictionary<string, Material> materials)
    {
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(id);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
            string modelId = LiftedFrom.TryGetValue(id, out string lifted) ? lifted : id;
            GameObject model = Model(modelId, root.transform, scene, materials, "Model");
            if (model == null)
                return id + " (missing FBX)";
            if (lifted != null)
            {
                // The side walls' frame has the outside toward +Z (the front and back walls' toward -Z): turned round, the model faces out.
                model.transform.localPosition = new Vector3(0f, SideWindowLift, 0f);
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation;
            }
            // Inside the room, the fireplace's stone surround, raised hearth and log mantel (Mike, 2026-12-23; Art/Blender_Work/fireplace_surround),
            // in the same wall frame as the hearth piece.
            if (id == "mod_fireplace_hearth")
                Model("mod_fireplace_surround", root.transform, scene, materials, "Surround");
            if (id == "mod_window_wall" || id == "mod_window_wall_side")   // the gable's small window has its own sash in its model
            {
                GameObject sash = Model("mod_window_sash", root.transform, scene, materials, "Sash");
                // The sash was made for the front wall's window (0.9 to 1.8 m); the side walls' sit half a log higher, the gable's above the side wall.
                float lift = id == "mod_window_wall" ? 0f : 0.15f;
                if (sash != null)
                    sash.transform.localPosition = new Vector3(0f, lift, 0f);
            }
            Bounds b = default;
            bool any = false;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            if (id.StartsWith("mod_footing") || id == "mod_floor")
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }
            else
            {
                foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
            PrefabUtility.SaveAsPrefabAsset(root, Dir + id + ".prefab");
            return id + " " + b.size.ToString("F2");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
