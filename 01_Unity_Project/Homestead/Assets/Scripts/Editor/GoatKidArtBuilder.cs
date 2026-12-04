using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;

// Goat kid art (Mike, 2026-12-04): his "Goat kid.glb" (Assets\Animals\Goats) as the kids GoatHerd draws, at Resources/Art/livestock_goat_kid.
//   * Blender side (Art/Blender_Work/livestock_goat_kid/livestock_goat_kid_ai.blend): the image-to-3D mesh straightened, sized to half a grown goat
//     (GoatHerd.KidScale), rebuilt to 12k triangles with baked textures, given a skeleton with the Animal pack deluxe goat's bone names fitted to the
//     kid's own legs, spine and neck (bone-heat weights, the turned head straightened), and the pack goat's clips (idle, walk, run, eat, die) moved onto it
//     bone for bone with the hooves kept on the ground. Exported as livestock_goat_kid_model.fbx with those five takes.
//   * The prefab: the model, turned to face +Z, with an Animator on livestock_goat_kid.controller, whose states match the grown goat's
//     (idle, walk, eat, run, die; eat goes back to idle when it ends).
//   * One HDRP/Lit material made from the axe's (as AiArtImporter does).
public static class GoatKidArtBuilder
{
    const string Work = "../../Art/Blender_Work/livestock_goat_kid/";
    const string ArtDir = "Assets/Resources/Art/";
    const string Id = "livestock_goat_kid";
    const string PrefabPath = ArtDir + Id + ".prefab";
    const string ModelPath = ArtDir + Id + "_model.fbx";

    [MenuItem("Homestead/Art/Build Goat Kid From Blender")]
    public static void BuildMenu() => Debug.Log(Build());

    public static string Build()
    {
        string work = Path.GetFullPath(Path.Combine(Application.dataPath, "..", Work));
        if (!File.Exists(work + "export/" + Id + "_model.fbx"))
            return "[GoatKidArtBuilder] Needs " + work + "export/" + Id + "_model.fbx";

        foreach (string f in new[] { "_model.fbx", "_basecolor.png", "_normal.png", "_mask.png" })
            File.Copy(work + "export/" + Id + f, Path.GetFullPath(Path.Combine(Application.dataPath, "..", ArtDir + Id + f)), true);
        AssetDatabase.Refresh();

        Texture(ArtDir + Id + "_basecolor.png", TextureImporterType.Default, true);
        Texture(ArtDir + Id + "_normal.png", TextureImporterType.NormalMap, false);
        Texture(ArtDir + Id + "_mask.png", TextureImporterType.Default, false);
        Model();
        Material mat = Mat();
        AnimatorController controller = Controller();

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(Id);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.name = "Kid";
            go.transform.SetParent(root.transform, false);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // the export faces -Z; the game's animals face +Z
            foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.sharedMaterial = mat;
                smr.updateWhenOffscreen = false;
            }
            Animator animator = go.GetComponent<Animator>();
            if (animator == null)
                animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
        AssetDatabase.SaveAssets();
        return "[GoatKidArtBuilder] " + PrefabPath;
    }

    static void Texture(string path, TextureImporterType type, bool srgb)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = type;
        ti.sRGBTexture = srgb;
        if (path.EndsWith("_mask.png"))
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
        ti.maxTextureSize = 1024;
        ti.SaveAndReimport();
    }

    static void Model()
    {
        var mi = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        mi.importCameras = false;
        mi.importLights = false;
        mi.bakeAxisConversion = true;
        mi.materialImportMode = ModelImporterMaterialImportMode.None;
        mi.animationType = ModelImporterAnimationType.Generic;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.importAnimation = true;
        mi.SaveAndReimport();
        var clips = new List<ModelImporterClipAnimation>();
        foreach (ModelImporterClipAnimation c in mi.defaultClipAnimations)
        {
            string name = c.takeName.Contains("|") ? c.takeName.Substring(c.takeName.LastIndexOf('|') + 1) : c.takeName;
            name = name.Replace("Kid_", "");
            c.name = name;
            c.loopTime = name == "idle" || name == "walk" || name == "run";
            clips.Add(c);
        }
        mi.clipAnimations = clips.ToArray();
        mi.SaveAndReimport();
    }

    static AnimationClip Clip(string name)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(ModelPath))
        {
            var c = o as AnimationClip;
            if (c != null && c.name == name)
                return c;
        }
        return null;
    }

    static AnimatorController Controller()
    {
        string path = ArtDir + Id + ".controller";
        AssetDatabase.DeleteAsset(path);
        AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        AnimatorStateMachine sm = ac.layers[0].stateMachine;
        var states = new Dictionary<string, AnimatorState>();
        foreach (string n in new[] { "idle", "walk", "eat", "run", "die" })
        {
            AnimatorState s = sm.AddState(n);
            s.motion = Clip(n);
            states[n] = s;
        }
        sm.defaultState = states["idle"];
        AnimatorStateTransition back = states["eat"].AddTransition(states["idle"]);
        back.hasExitTime = true;
        back.exitTime = 0.95f;
        back.duration = 0.2f;
        EditorUtility.SetDirty(ac);
        return ac;
    }

    static Material Mat()
    {
        string path = ArtDir + Id + ".mat";
        var template = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "tool_axe_wood.mat");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(template);
            AssetDatabase.CreateAsset(m, path);
        }
        m.CopyPropertiesFromMaterial(template);
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + Id + "_basecolor.png"));
        m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + Id + "_normal.png"));
        m.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + Id + "_mask.png"));
        m.SetFloat("_NormalScale", 0.5f);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_MetallicRemapMax", 0f);
        m.SetFloat("_SmoothnessRemapMax", 0.35f);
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
