using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;

// Rabbit art (slice L3, Mike 2026-12-01: "lets move on to the rabbit"): the Forest Animals Pack's rigged rabbit (Assets/ANIMALS FULL PACK, gitignored like the
// other packs, so the art needs the pack) made ready for HDRP and the game.
//   * HDRP materials (the pack's own are a shader HDRP lacks): the body, and the fur shell cut out by its alpha, from the pack's textures.
//   * Resources/Art/livestock_rabbit: the rabbitry's rabbit (RabbitHerd, the Processing Station), with its LODs and our own controller whose states are the names
//     RabbitHerd plays: idle (IdleAlertBreathe), walk (1Hop), run (Gallop), eat (IdleSniffleAround), sit (IdleSatBreathe), lie (IdleLieDown), look (IdleAlertLookAround).
//   * Resources/Art/animal_rabbit (Animal.UseArt's swap point, the wild cottontail): Pose_Alive with the same controller, Pose_Dead posed at the end of the Death
//     clip, Vitals at the chest, and a still Body mesh in each pose for Animal.FitBody. Drawn a little smaller than the tame rabbit. The old Blender rabbit is
//     kept as animal_rabbit_blender.prefab.
public static class RabbitArtBuilder
{
    const string Pack = "Assets/ANIMALS FULL PACK/Forest Animals Pack/Rabbit/";
    const string ArtDir = "Assets/Resources/Art/";
    public const float WildScale = 0.8f;
    public const float WalkSpeed = 1f;

    [MenuItem("Homestead/Art/Build Rabbit From Animals Pack")]
    public static void BuildMenu() => Debug.Log(Build());

    public static string Build()
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + "Prefabs/Rabbit.prefab");
        if (source == null)
            return "[RabbitArtBuilder] Needs the Forest Animals Pack rabbit (" + Pack + ").";
        Material body = BodyMaterial(), fur = FurMaterial();
        AnimatorController controller = BuildController();

        string backup = ArtDir + "animal_rabbit_blender.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(backup) == null && AssetDatabase.LoadAssetAtPath<GameObject>(ArtDir + "animal_rabbit.prefab") != null)
            AssetDatabase.CopyAsset(ArtDir + "animal_rabbit.prefab", backup);

        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            // The rabbitry's rabbit.
            GameObject tame = Rabbit(source, body, fur, null, "livestock_rabbit", scene);
            Animate(tame, controller);
            PrefabUtility.SaveAsPrefabAsset(tame, ArtDir + "livestock_rabbit.prefab");

            // The wild rabbit.
            var root = new GameObject("animal_rabbit");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
            GameObject alive = Rabbit(source, body, fur, root.transform, "Pose_Alive", scene);
            alive.transform.localScale = Vector3.one * WildScale;
            Animate(alive, controller);
            AddBody(alive, "animal_rabbit_body_alive");
            GameObject dead = Rabbit(source, body, fur, root.transform, "Pose_Dead", scene);
            dead.transform.localScale = Vector3.one * WildScale;
            AnimationClip death = Clip("Death");
            if (death != null)
                death.SampleAnimation(dead, death.length);
            foreach (Animator a in dead.GetComponentsInChildren<Animator>(true))
                Object.DestroyImmediate(a);
            AddBody(dead, "animal_rabbit_body_dead");
            var vitals = new GameObject("Vitals");
            vitals.transform.SetParent(root.transform, false);
            vitals.transform.localPosition = new Vector3(0f, 0.12f * WildScale, 0.08f * WildScale);
            PrefabUtility.SaveAsPrefabAsset(root, ArtDir + "animal_rabbit.prefab");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
        AssetDatabase.SaveAssets();
        return "[RabbitArtBuilder] " + ArtDir + "livestock_rabbit.prefab and animal_rabbit.prefab";
    }

    static GameObject Rabbit(GameObject source, Material body, Material fur, Transform parent, string name, Scene scene)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
        go.name = name;
        if (parent != null)
            go.transform.SetParent(parent, false);
        foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Material[] mats = smr.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = mats[i] != null && mats[i].name.Contains("Fur") ? fur : body;
            smr.sharedMaterials = mats;
            smr.updateWhenOffscreen = false;
        }
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(c);
        return go;
    }

    static void Animate(GameObject go, RuntimeAnimatorController controller)
    {
        Animator animator = go.GetComponentInChildren<Animator>(true);
        if (animator == null)
            return;
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
    }

    static void AddBody(GameObject pose, string assetName)
    {
        SkinnedMeshRenderer plain = null;
        foreach (SkinnedMeshRenderer smr in pose.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (smr.name.EndsWith("LOD2"))
                plain = smr;
        if (plain == null)
            return;
        var mesh = new Mesh { name = assetName };
        plain.BakeMesh(mesh, true);
        mesh.RecalculateBounds();
        string path = ArtDir + assetName + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        var bodyGo = new GameObject("Body");
        bodyGo.transform.SetParent(plain.transform, false);
        bodyGo.AddComponent<MeshFilter>().sharedMesh = mesh;
    }

    // --- Materials ---

    static Texture2D Tex(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(Pack + "Textures/" + file);

    static Material NewLit(string name)
    {
        string path = ArtDir + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("HDRP/Lit")) { name = name };
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BaseColorMap", Tex("T_Rabbit_BaseColor.tga"));
        m.SetTexture("_NormalMap", Tex("T_Rabbit_Normal.png"));
        m.SetFloat("_NormalScale", 1f);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", 0.25f);
        return m;
    }

    static Material BodyMaterial()
    {
        Material m = NewLit("livestock_rabbit_body");
        Reset(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    // The fur shell: cut out where the base colour's alpha is low, both sides drawn.
    static Material FurMaterial()
    {
        Material m = NewLit("livestock_rabbit_fur");
        m.SetFloat("_AlphaCutoffEnable", 1f);
        m.SetFloat("_AlphaCutoff", 0.35f);
        m.SetFloat("_DoubleSidedEnable", 1f);
        m.SetFloat("_DoubleSidedNormalMode", 1f);
        m.SetFloat("_Smoothness", 0.1f);
        Reset(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Reset(Material m)
    {
        var util = System.Type.GetType("UnityEditor.Rendering.HighDefinition.HDShaderUtils, Unity.RenderPipelines.HighDefinition.Editor");
        if (util == null)
            return;
        foreach (var method in util.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            if (method.Name == "ResetMaterialKeywords" && method.GetParameters().Length == 1)
            {
                method.Invoke(null, new object[] { m });
                return;
            }
    }

    // --- The controller ---

    static AnimatorController BuildController()
    {
        string path = ArtDir + "livestock_rabbit_controller.controller";
        AssetDatabase.DeleteAsset(path);
        AnimatorController c = AnimatorController.CreateAnimatorControllerAtPath(path);
        AnimatorStateMachine sm = c.layers[0].stateMachine;
        AnimatorState idle = State(sm, "idle", Clip("IdleAlertBreathe"), 1f);
        State(sm, "walk", Clip("1Hop"), WalkSpeed);
        State(sm, "run", Clip("Gallop"), 1f);
        State(sm, "eat", Clip("IdleSniffleAround"), 1f);
        State(sm, "sit", Clip("IdleSatBreathe"), 1f);
        State(sm, "lie", Clip("IdleLieDown"), 1f);
        State(sm, "look", Clip("IdleAlertLookAround"), 1f);
        sm.defaultState = idle;
        return c;
    }

    static AnimatorState State(AnimatorStateMachine sm, string name, Motion motion, float speed)
    {
        AnimatorState s = sm.AddState(name);
        s.motion = motion;
        s.speed = speed;
        return s;
    }

    // The clip named in the pack's Rabbit@<name>.FBX.
    static AnimationClip Clip(string name)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(Pack + "FBX Files/Rabbit@" + name + ".FBX"))
        {
            var c = o as AnimationClip;
            if (c != null && !c.name.StartsWith("__preview__"))
                return c;
        }
        return null;
    }
}
