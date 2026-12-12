using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;

// Deer art (Mike, 2026-12-04: the game's deer "doesn't look as good"): replaces the Blender deer at Resources/Art/animal_deer (Animal.UseArt's swap point)
// with the animated deer of janpec's Animal pack deluxe (Assets/ThirdParty/Animal pack deluxe, the pack the goat and the hens come from; gitignored like the
// other packs, so the art needs the pack).
//   * Pose_Alive: the pack's buck (Deer_male_prefab) with its Animator on the deer's own controller (Controller below: idle, walk, run, eat, the
//     names Animal.Animate plays, and no transitions). Its antlers are the part named Antlers, shown on a buck only (Animal.Awake decides the sex by them).
//   * Pose_Dead: the same deer posed at the end of its die clip, with no Animator; Dead_Antlers likewise.
//   * Materials: the pack's are Built-in Standard (pink in HDRP), so HDRP/Lit copies are made from the goat's material with the deer's textures.
//   * Vitals at the chest as before, and a still Body mesh in each pose for Animal.FitBody's capsule.
// The Blender deer is kept as animal_deer_blender.prefab.
public static class DeerArtBuilder
{
    const string Pack = "Assets/ThirdParty/Animal pack deluxe/";
    const string ArtDir = "Assets/Resources/Art/";
    const string PrefabPath = ArtDir + "animal_deer.prefab";

    [MenuItem("Homestead/Art/Build Deer From Animal Pack")]
    public static void BuildMenu() => Debug.Log(Build());

    public static string Build()
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + "Prefabs/Deer_male_prefab.prefab");
        var template = AssetDatabase.LoadAssetAtPath<Material>(Pack + "Materials/goat_mat.mat");
        if (source == null || template == null)
            return "[DeerArtBuilder] Needs the Animal pack deluxe deer and goat (" + Pack + ").";

        string backup = ArtDir + "animal_deer_blender.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(backup) == null && AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
            AssetDatabase.CopyAsset(PrefabPath, backup);

        Material body = HdrpCopy(template, Pack + "Materials/Deer_male_mat.mat", ArtDir + "animal_deer_body.mat");
        Material antlers = HdrpCopy(template, Pack + "Materials/deer_mat.mat", ArtDir + "animal_deer_antlers.mat");

        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("animal_deer");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);

            GameObject alive = Deer(source, root.transform, "Pose_Alive", "", body, antlers);
            Animator animator = alive.GetComponentInChildren<Animator>(true);
            animator.runtimeAnimatorController = Controller();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            AddBody(alive, "animal_deer_body_alive", "Body");

            GameObject dead = Deer(source, root.transform, "Pose_Dead", "Dead_", body, antlers);
            AnimationClip dying = Clip("Deer_Die");
            if (dying != null)
                dying.SampleAnimation(dead, dying.length);
            foreach (Animator a in dead.GetComponentsInChildren<Animator>(true))
                Object.DestroyImmediate(a);
            AddBody(dead, "animal_deer_body_dead", "Dead_Body");

            var vitals = new GameObject("Vitals");
            vitals.transform.SetParent(root.transform, false);
            vitals.transform.localPosition = new Vector3(0f, 0.7f, 0.35f); // the chest, behind the shoulder (the body is centred 0.76 m up)

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
        AssetDatabase.SaveAssets();
        return "[DeerArtBuilder] " + PrefabPath;
    }

    static GameObject Deer(GameObject source, Transform parent, string name, string prefix, Material body, Material antlers)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, parent.gameObject.scene);
        go.name = name;
        go.transform.SetParent(parent, false);
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(c);
        foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            bool horns = smr.name.Contains("horns");
            smr.sharedMaterial = horns ? antlers : body;
            smr.updateWhenOffscreen = false;
            if (horns)
                smr.name = prefix + "Antlers";
        }
        return go;
    }

    static Material HdrpCopy(Material template, string sourcePath, string path)
    {
        var src = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(template);
            AssetDatabase.CreateAsset(m, path);
        }
        m.CopyPropertiesFromMaterial(template);
        m.SetColor("_BaseColor", Color.white);
        if (src != null)
        {
            m.SetTexture("_BaseColorMap", src.GetTexture("_MainTex"));
            m.SetTexture("_NormalMap", src.GetTexture("_BumpMap"));
        }
        m.SetTexture("_MaskMap", null);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", 0.25f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Animal.FitBody fits the body capsule to a pose's "Body" mesh (a MeshFilter): a still copy of the skinned body as it stands in that pose, never drawn.
    static void AddBody(GameObject pose, string assetName, string name)
    {
        SkinnedMeshRenderer skin = null;
        foreach (SkinnedMeshRenderer smr in pose.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (!smr.name.EndsWith("Antlers"))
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

    // The deer's own controller (2026-12-07), like the fox's: just the states Animal.Animate plays, with no transitions. The pack's demo
    // controller ran every state on its exit time, idle straight into die, so a deer collapsed every few seconds and slid along dead-posed
    // until the game crossfaded it back up. The carcass is Pose_Dead, never a state.
    static UnityEditor.Animations.AnimatorController Controller()
    {
        string path = ArtDir + "animal_deer.controller";
        AssetDatabase.DeleteAsset(path);
        var ac = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(path);
        UnityEditor.Animations.AnimatorStateMachine sm = ac.layers[0].stateMachine;
        foreach (string n in new[] { "idle", "walk", "run", "eat" })
        {
            UnityEditor.Animations.AnimatorState s = sm.AddState(n);
            s.motion = Clip("Deer_" + n);
            if (n == "idle")
                sm.defaultState = s;
        }
        EditorUtility.SetDirty(ac);
        return ac;
    }

    static AnimationClip Clip(string file)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(Pack + "Animations/" + file + ".fbx"))
        {
            var c = o as AnimationClip;
            if (c != null && !c.name.StartsWith("__preview"))
                return c;
        }
        return null;
    }
}
