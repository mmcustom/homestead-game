using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;

// The birds' own animator controllers and the rigged turkey (Mike, 2026-12-07: "the deer and turkey keep moving even after they stop walking",
// and the chickens should move, peck the ground and so forth).
//   * Controllers: the Animal pack's demo controllers moved on by themselves (idle hens broke into a run on the spot, chicks keeled over into
//     die and popped back up). CoopFlock and Animal pick the state themselves, so these hold just idle, walk, run and eat, built from the pack's
//     own clips, with no transitions but one: eat back into itself, so a bird pecks over and over while it stands at a spot instead of
//     pecking once and freezing (the pack's peck clip doesn't loop).
//   * Turkey: Mike's tom and hen (animal_turkey_tom, animal_turkey_hen, still models) skinned onto the red hen's skeleton (RoosterArtBuilder.Skin)
//     and set into animal_turkey's Pose_Alive Male and Female groups in place of the still ones, scaled up to turkey size. Animal.Animate plays
//     them. The carcass (Pose_Dead) stays the still models.
public static class LivestockAnimatorBuilder
{
    const string ArtDir = "Assets/Resources/Art/";
    const string ChickenPack = "Assets/ThirdParty/Animal pack deluxe/Animation_controllers/chicken_anim_controller.controller";
    const string ChickPack = "Assets/ThirdParty/Animal pack deluxe v2/Animation controllers/Chick_anim_controller.controller";

    static readonly string[] Hens = { "livestock_hen_0", "livestock_hen_1", "livestock_hen_2", "livestock_rooster" };
    static readonly string[] Chicks = { "livestock_chick_0", "livestock_chick_1", "livestock_chick_mike" };

    [MenuItem("Homestead/Art/Build Bird Animators")]
    public static void BuildMenu() => Debug.Log(Build());

    public static string Build()
    {
        AnimatorController chicken = Controller("livestock_chicken", ChickenPack, "idle", "walk", "run", "eat");
        AnimatorController chick = Controller("livestock_chick", ChickPack, "idle", "walk", "eat");
        if (chicken == null || chick == null)
            return "[LivestockAnimatorBuilder] needs the Animal pack deluxe chicken and the v2 chick controllers (their clips)";
        int birds = 0;
        foreach (string id in Hens)
            birds += Assign(id, chicken) ? 1 : 0;
        foreach (string id in Chicks)
            birds += Assign(id, chick) ? 1 : 0;
        AnimatorController turkey = Controller("animal_turkey", ChickenPack, "idle", "walk", "run", "eat");
        string turkeyReport = Turkey(turkey);
        AssetDatabase.SaveAssets();
        return $"[LivestockAnimatorBuilder] {birds} bird prefab(s) on their own controllers; {turkeyReport}";
    }

    // A controller at Resources/Art/<id>.controller with the named states of a pack controller (its clips), idle first and the default.
    static AnimatorController Controller(string id, string packPath, params string[] states)
    {
        var pack = AssetDatabase.LoadAssetAtPath<AnimatorController>(packPath);
        if (pack == null)
            return null;
        string path = ArtDir + id + ".controller";
        AssetDatabase.DeleteAsset(path);
        AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        AnimatorStateMachine sm = ac.layers[0].stateMachine;
        foreach (string n in states)
        {
            Motion motion = null;
            foreach (ChildAnimatorState child in pack.layers[0].stateMachine.states)
                if (child.state.name == n)
                    motion = child.state.motion;
            AnimatorState s = sm.AddState(n);
            s.motion = motion;
            if (n == "idle")
                sm.defaultState = s;
            if (n == "eat")
            {
                AnimatorStateTransition again = s.AddTransition(s); // peck, peck, peck
                again.hasExitTime = true;
                again.exitTime = 1f;
                again.duration = 0.05f;
            }
        }
        EditorUtility.SetDirty(ac);
        return ac;
    }

    static bool Assign(string id, AnimatorController controller)
    {
        string path = ArtDir + id + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            return false;
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach (Animator a in root.GetComponentsInChildren<Animator>(true))
            {
                a.runtimeAnimatorController = controller;
                a.applyRootMotion = false;
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        return true;
    }

    // Mike's turkeys on the hen's skeleton, set into animal_turkey's standing pose.
    static string Turkey(AnimatorController controller)
    {
        string prefabPath = ArtDir + "animal_turkey.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            return "no animal_turkey";
        string report = "";
        foreach (var (model, rig, group, still) in new[] {
                     ("animal_turkey_tom", "animal_turkey_tom_rig", "Male", "Tom_Mike"),
                     ("animal_turkey_hen", "animal_turkey_hen_rig", "Female", "Hen_Mike") })
        {
            string skinned = RoosterArtBuilder.Skin(model, "livestock_hen_2", rig);
            var rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArtDir + rig + ".prefab");
            if (rigPrefab == null)
            {
                report += $"{group}: {skinned}; ";
                continue;
            }
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Transform parent = root.transform.Find("Pose_Alive/" + group);
                Transform stillOne = parent.Find(still);
                Transform old = parent.Find(group + "_Rig");
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = group + "_Rig";
                instance.transform.SetParent(parent, false);
                foreach (Collider c in instance.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                // Turkey size: the rig is fitted to the hen's size; scale it to the still model's standing height.
                float want = stillOne != null ? Height(stillOne) : 0.75f;
                float have = Height(instance.transform);
                float k = have > 1e-3f ? want / have : 1f;
                instance.transform.localScale = Vector3.one * k;
                Animator animator = instance.GetComponentInChildren<Animator>(true);
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                if (stillOne != null)
                    stillOne.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                report += $"{group} rigged x{k:F2}; ";
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        return report.Trim();
    }

    // Standing height in world units: every vertex as drawn (a skinned mesh baked in its pose, with its scale).
    static float Height(Transform t)
    {
        float lo = float.MaxValue, hi = float.MinValue;
        foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
        {
            Vector3[] verts;
            Matrix4x4 m;
            if (r is SkinnedMeshRenderer skin)
            {
                var baked = new Mesh();
                skin.BakeMesh(baked, true);
                verts = baked.vertices;
                m = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one);
            }
            else
            {
                Mesh mesh = r.GetComponent<MeshFilter>() != null ? r.GetComponent<MeshFilter>().sharedMesh : null;
                if (mesh == null)
                    continue;
                verts = mesh.vertices;
                m = r.transform.localToWorldMatrix;
            }
            foreach (Vector3 v in verts)
            {
                float y = m.MultiplyPoint3x4(v).y;
                lo = Mathf.Min(lo, y);
                hi = Mathf.Max(hi, y);
            }
        }
        return hi > lo ? hi - lo : 0f;
    }
}
