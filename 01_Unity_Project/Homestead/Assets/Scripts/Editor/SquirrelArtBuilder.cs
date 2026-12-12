using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;

// Squirrel art (Mike, 2026-11-30): replaces the Blender squirrel at Resources/Art/animal_squirrel (Animal.UseArt's swap point) with the animated, furred squirrel from
// Rip Vertices Studio's free "Furry Squirrel - FurBrush Showcase" pack (Assets/Furry Squirrel, gitignored like the other packs, so like the beech the art needs the pack).
//   * Pose_Alive: the pack's HDRP prefab with its LODs (fur close up, plain at a distance) and an Animator on our own controller, whose states are the names
//     Animal.Animate plays: idle (Idle), walk (Running, slowed), run (Running), eat (Idle2).
//   * Pose_Dead: the same squirrel posed at the end of its Dying clip, with no Animator.
//   * The red squirrel's ear tufts are taken out of the fur cards (Ohio's fox and grey squirrels have none): a copy of the cards mesh without the cards on the ear bones.
//   * Vitals at the chest, and a still Body mesh in each pose for Animal.FitBody's capsule.
// The Blender squirrel is kept as animal_squirrel_blender.prefab.
public static class SquirrelArtBuilder
{
    const string Pack = "Assets/Furry Squirrel/";
    const string ArtDir = "Assets/Resources/Art/";
    const string PrefabPath = ArtDir + "animal_squirrel.prefab";

    public const float WalkSpeed = 0.45f;   // the Running clip slowed for a wander

    [MenuItem("Homestead/Art/Build Squirrel From Fur Pack")]
    public static void BuildMenu() => Debug.Log(Build());

    public static string Build()
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + "Prefab/Squirrel_HDRP.prefab");
        if (source == null)
            return "[SquirrelArtBuilder] Needs the Furry Squirrel pack (" + Pack + ").";

        string backup = ArtDir + "animal_squirrel_blender.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(backup) == null && AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
            AssetDatabase.CopyAsset(PrefabPath, backup);

        AnimatorController controller = BuildController();
        Mesh cards = CardsWithoutEarTufts(source, out int removed);

        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("animal_squirrel");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);

            GameObject alive = Squirrel(source, cards, root.transform, "Pose_Alive");
            Animator animator = alive.GetComponentInChildren<Animator>(true);
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            AddBody(alive, "animal_squirrel_body_alive");

            GameObject dead = Squirrel(source, cards, root.transform, "Pose_Dead");
            AnimationClip dying = Clip("Dying");
            if (dying != null)
                dying.SampleAnimation(dead, dying.length);
            foreach (Animator a in dead.GetComponentsInChildren<Animator>(true))
                Object.DestroyImmediate(a);
            AddBody(dead, "animal_squirrel_body_dead");

            var vitals = new GameObject("Vitals");
            vitals.transform.SetParent(root.transform, false);
            vitals.transform.localPosition = new Vector3(0f, 0.09f, 0.05f);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
        AssetDatabase.SaveAssets();
        return "[SquirrelArtBuilder] " + PrefabPath + " (ear tuft cards removed: " + removed + ")";
    }

    static GameObject Squirrel(GameObject source, Mesh cards, Transform parent, string name)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, parent.gameObject.scene);
        go.name = name;
        go.transform.SetParent(parent, false);
        foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (smr.name.Contains("FurCards") && cards != null)
                smr.sharedMesh = cards;
        return go;
    }

    // Animal.FitBody fits the body capsule to a pose's "Body" mesh (a MeshFilter). The squirrel is skinned, so each pose gets a Body with a still copy of its
    // plain (unfurred) mesh as it stands in that pose: a mesh to measure, never drawn.
    static void AddBody(GameObject pose, string assetName)
    {
        SkinnedMeshRenderer plain = null;
        foreach (SkinnedMeshRenderer smr in pose.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (smr.name.EndsWith("LOD1"))
                plain = smr;
        if (plain == null)
            return;
        var mesh = new Mesh { name = assetName };
        plain.BakeMesh(mesh, true);
        mesh.RecalculateBounds();
        string path = ArtDir + assetName + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        var body = new GameObject("Body");
        body.transform.SetParent(plain.transform, false);
        body.AddComponent<MeshFilter>().sharedMesh = mesh;
    }

    // --- The controller: the state names Animal.Animate asks for ---

    // The pack imports its clips play-once, so a squirrel ran one 1 s cycle and then slid along frozen (Mike, 2026-12-07). Every clip the controller plays
    // loops; Dying (Pose_Dead's last frame) stays one-shot.
    static bool Looped(string clipName) => !clipName.EndsWith("Dying");

    [MenuItem("Homestead/Art/Loop Squirrel Clips")]
    public static void LoopClips()
    {
        var importer = AssetImporter.GetAtPath(Pack + "Meshes/Squirrel.fbx") as ModelImporter;
        if (importer == null)
            return;
        ModelImporterClipAnimation[] clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
        bool changed = false;
        foreach (ModelImporterClipAnimation clip in clips)
        {
            bool want = Looped(clip.name);
            if (clip.loopTime == want)
                continue;
            clip.loopTime = Looped(clip.name);
            changed = true;
        }
        if (!changed)
            return;
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    static AnimatorController BuildController()
    {
        LoopClips();
        string path = ArtDir + "animal_squirrel_controller.controller";
        AssetDatabase.DeleteAsset(path);
        AnimatorController c = AnimatorController.CreateAnimatorControllerAtPath(path);
        AnimatorStateMachine sm = c.layers[0].stateMachine;
        AnimatorState idle = State(sm, "idle", Clip("Idle"), 1f);
        State(sm, "walk", Clip("Running"), WalkSpeed);
        State(sm, "run", Clip("Running"), 1f);
        State(sm, "eat", Clip("Idle2"), 1f);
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

    static AnimationClip Clip(string name)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(Pack + "Meshes/Squirrel.fbx"))
        {
            var c = o as AnimationClip;
            if (c != null && c.name.EndsWith("|" + name))
                return c;
        }
        return null;
    }

    // --- No ear tufts ---

    static Mesh CardsWithoutEarTufts(GameObject source, out int removed)
    {
        removed = 0;
        SkinnedMeshRenderer cardsRenderer = null;
        foreach (SkinnedMeshRenderer smr in source.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (smr.name.Contains("FurCards"))
                cardsRenderer = smr;
        if (cardsRenderer == null)
            return null;
        var earBones = new HashSet<int>();
        for (int i = 0; i < cardsRenderer.bones.Length; i++)
            if (cardsRenderer.bones[i] != null && cardsRenderer.bones[i].name.StartsWith("Ear_"))
                earBones.Add(i);

        Mesh mesh = Object.Instantiate(cardsRenderer.sharedMesh);
        mesh.name = "animal_squirrel_furcards";
        BoneWeight[] weights = mesh.boneWeights;
        for (int sub = 0; sub < mesh.subMeshCount; sub++)
        {
            int[] tris = mesh.GetTriangles(sub);
            var kept = new List<int>(tris.Length);
            for (int t = 0; t < tris.Length; t += 3)
            {
                bool ear = false;
                for (int k = 0; k < 3 && !ear; k++)
                {
                    BoneWeight w = weights[tris[t + k]];
                    float onEar = (earBones.Contains(w.boneIndex0) ? w.weight0 : 0f) + (earBones.Contains(w.boneIndex1) ? w.weight1 : 0f)
                                + (earBones.Contains(w.boneIndex2) ? w.weight2 : 0f) + (earBones.Contains(w.boneIndex3) ? w.weight3 : 0f);
                    ear = onEar > 0.5f;
                }
                if (ear)
                    removed++;
                else
                    kept.AddRange(new[] { tris[t], tris[t + 1], tris[t + 2] });
            }
            mesh.SetTriangles(kept, sub);
        }
        string path = ArtDir + "animal_squirrel_furcards.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }
}
