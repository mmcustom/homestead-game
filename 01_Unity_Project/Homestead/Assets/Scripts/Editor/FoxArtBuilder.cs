using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;

// Fox art (Mike, 2026-12-04: the downloaded red fox "looks better" than the game's): replaces the wolf-based fox at Resources/Art/animal_fox
// (Animal.UseArt's swap point) with Mike's "Red Fox with fur and Rig" from Blender.
//   * Blender side (Art/Blender_Work/animal_fox/animal_fox_ai.blend): the Rigify rig's deform bones are rebuilt as a 34-bone game skeleton (FoxSkel),
//     the particle fur is replaced by a bushy tail mesh (FoxTail) with its own fur texture, and the Animal pack deluxe wolf's clips (idle, walk, run,
//     eat, die) are moved onto the fox bone for bone, with the paws kept on the ground. Exported as animal_fox_model.fbx with those five takes.
//   * Pose_Alive: the model with an Animator on animal_fox.controller, whose states are the names Animal.Animate plays (idle, walk, run, eat).
//   * Pose_Dead: the same fox posed at the end of its die clip, with no Animator.
//   * HDRP/Lit materials made from the axe's (as AiArtImporter does); the body's bump map becomes its normal map.
//   * Vitals at the chest as before, and a still Body mesh in each pose for Animal.FitBody's capsule.
// The wolf-based fox is kept as animal_fox_wolf.prefab.
public static class FoxArtBuilder
{
    const string Work = "../../Art/Blender_Work/animal_fox/";
    const string ArtDir = "Assets/Resources/Art/";
    const string PrefabPath = ArtDir + "animal_fox.prefab";
    const string ModelPath = ArtDir + "animal_fox_model.fbx";

    [MenuItem("Homestead/Art/Build Fox From Blender")]
    public static void BuildMenu() => Debug.Log(Build());

    public static string Build()
    {
        string work = Path.GetFullPath(Path.Combine(Application.dataPath, "..", Work));
        if (!File.Exists(work + "export/animal_fox_model.fbx"))
            return "[FoxArtBuilder] Needs " + work + "export/animal_fox_model.fbx";

        string backup = ArtDir + "animal_fox_wolf.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(backup) == null && AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
            AssetDatabase.CopyAsset(PrefabPath, backup);

        Copy(work + "export/animal_fox_model.fbx", ModelPath);
        Copy(work + "textures/src_red_fox_diffuse.png", ArtDir + "animal_fox_body_basecolor.png");
        Copy(work + "textures/src_red_fox_skin_bump.png", ArtDir + "animal_fox_body_bump.png");
        Copy(work + "textures/src_red_fox_pupil.png", ArtDir + "animal_fox_eye_basecolor.png");
        Copy(work + "textures/animal_fox_tail_basecolor.png", ArtDir + "animal_fox_tail_basecolor.png");
        Copy(work + "textures/animal_fox_tail_normal.png", ArtDir + "animal_fox_tail_normal.png");
        AssetDatabase.Refresh();

        Texture(ArtDir + "animal_fox_body_basecolor.png", false, false, 2048);
        Texture(ArtDir + "animal_fox_body_bump.png", true, true, 2048);
        Texture(ArtDir + "animal_fox_eye_basecolor.png", false, false, 512);
        Texture(ArtDir + "animal_fox_tail_basecolor.png", false, false, 1024);
        Texture(ArtDir + "animal_fox_tail_normal.png", true, false, 1024);
        Model();

        Material body = Mat("animal_fox_body", "animal_fox_body_basecolor", "animal_fox_body_bump", 0.22f, 0.6f);
        Material eye = Mat("animal_fox_eye", "animal_fox_eye_basecolor", null, 0.85f, 1f);
        Material tail = Mat("animal_fox_tail", "animal_fox_tail_basecolor", "animal_fox_tail_normal", 0.18f, 0.7f);
        AnimatorController controller = Controller();

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("animal_fox");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);

            GameObject alive = Fox(model, root.transform, "Pose_Alive", body, eye, tail);
            Animator animator = alive.GetComponent<Animator>();
            if (animator == null)
                animator = alive.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            AddBody(alive, "animal_fox_body_alive", "Body");

            GameObject dead = Fox(model, root.transform, "Pose_Dead", body, eye, tail);
            AnimationClip dying = Clip("die");
            if (dying != null)
                dying.SampleAnimation(dead, dying.length);
            foreach (Animator a in dead.GetComponentsInChildren<Animator>(true))
                Object.DestroyImmediate(a);
            AddBody(dead, "animal_fox_body_dead", "Dead_Body");

            var vitals = new GameObject("Vitals");
            vitals.transform.SetParent(root.transform, false);
            vitals.transform.localPosition = new Vector3(0f, 0.3f, 0.12f); // the chest, behind the shoulder

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
        AssetDatabase.SaveAssets();
        return "[FoxArtBuilder] " + PrefabPath;
    }

    static void Copy(string from, string to)
    {
        string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", to));
        File.Copy(from, full, true);
    }

    static void Texture(string path, bool normal, bool fromGrey, int size)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.convertToNormalmap = fromGrey;
        if (fromGrey)
            ti.heightmapScale = 0.06f;
        ti.sRGBTexture = !normal;
        ti.maxTextureSize = size;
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
            name = name.Replace("Fox_", "");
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
        string path = ArtDir + "animal_fox.controller";
        AssetDatabase.DeleteAsset(path);
        AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        AnimatorStateMachine sm = ac.layers[0].stateMachine;
        foreach (string n in new[] { "idle", "walk", "run", "eat" })
        {
            AnimatorState s = sm.AddState(n);
            s.motion = Clip(n);
            if (n == "idle")
                sm.defaultState = s;
        }
        EditorUtility.SetDirty(ac);
        return ac;
    }

    static Material Mat(string id, string baseMap, string normalMap, float smoothness, float normalScale)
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
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + baseMap + ".png"));
        m.SetTexture("_NormalMap", normalMap == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + normalMap + ".png"));
        m.SetFloat("_NormalScale", normalScale);
        m.SetTexture("_MaskMap", null);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", smoothness);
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

    static GameObject Fox(GameObject model, Transform parent, string name, Material body, Material eye, Material tail)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, parent.gameObject.scene);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // the export faces -Z; the game's animals face +Z
        foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            smr.updateWhenOffscreen = false;
            if (smr.name.Contains("Tail"))
                smr.sharedMaterials = new[] { tail };
            else
            {
                var mats = smr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = i == 0 ? body : eye;
                smr.sharedMaterials = mats;
            }
        }
        return go;
    }

    // Animal.FitBody fits the body capsule to a pose's "Body" mesh (a MeshFilter): a still copy of the skinned body as it stands in that pose, never drawn.
    static void AddBody(GameObject pose, string assetName, string name)
    {
        SkinnedMeshRenderer skin = null;
        foreach (SkinnedMeshRenderer smr in pose.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (smr.name.Contains("Body"))
                skin = smr;
        if (skin == null)
            return;
        var mesh = new Mesh { name = assetName };
        skin.BakeMesh(mesh, true);
        mesh.RecalculateBounds();
        string path = ArtDir + assetName + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        var b = new GameObject(name);
        b.transform.SetParent(skin.transform, false);
        b.AddComponent<MeshFilter>().sharedMesh = mesh;
    }
}
