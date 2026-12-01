using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;

// New hands H1 (Mike, 2026-11-30; Hands_and_Held_Tools.md "New hands"): builds the hands_player and hands_player_grip prefabs (ArtSwap's swap point) from NatureManufacture's
// VR Hands and FP Arms Pack. The pack's arm is a single right arm with a full finger skeleton; the left hand is the same arm mirrored. Everything the prefabs use is copied into
// Resources/Art (the skinned mesh, the textures at 2048 and an HDRP mask), so the game does not need the pack, which is gitignored; only rebuilding does.
//   * Each prefab keeps the names PlayerHands expects: Hand_R and Hand_L at the wrist (fingers along +z, thumb up, palm inward), Anchor_Hand_R and Anchor_Hand_L at the palm.
//   * The fingers are posed from the pack's clips: neutral_pose for the empty hands, sword_holding_pose (fingers wrapped round a handle) for the grip.
//   * Materials are copies of hands_skin (HDRP/Lit, the settings the viewmodel pass already draws well) with the arm's maps.
public static class HandsArmsBuilder
{
    const string PackDir = "Assets/NatureManufacture Assets/VR Hands FP Arms/";
    const string ArtDir = "Assets/Resources/Art/";

    public const string IdleClip = "neutral_pose";
    public const string GripClip = "sword_holding_pose";

    // Where the palm anchor sits from the wrist, in the hand's space (fingers +z, thumb +y, palm toward -x on the right hand).
    public static readonly Vector3 PalmR = new Vector3(-0.025f, 0.005f, 0.075f);

    [MenuItem("Homestead/Art/Build Hands From Arms Pack")]
    public static void BuildMenu() => Debug.Log(Build("male", 1) + "\n" + Build("female", 1));

    public static string Build(string sex, int tone)
    {
        string fbx = PackDir + "Meshes/fp_" + sex + "_hand.fbx";
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        if (source == null)
            return "[HandsArmsBuilder] Needs the VR Hands and FP Arms Pack (" + fbx + ").";

        string id = "hands_arm_" + sex;
        HandsClothesBuilder.BeginBuild();
        // New hands H2a: all three skin tones' materials (PlayerHands puts the chosen one on); the prefab carries the given tone.
        Material skin = null;
        for (int t = 1; t <= HandsLookRules.Tones; t++)
        {
            Material m = BuildMaterial(sex, t, id);
            if (t == tone)
                skin = m;
        }
        Mesh mesh = CopyMesh(source, id);

        ArmsKind kind = sex == "female" ? ArmsKind.Female : ArmsKind.Male;
        string idle = BuildPrefab(source, mesh, skin, IdleClip, HandsLookRules.IdlePrefab(kind), sex);
        string grip = BuildPrefab(source, mesh, skin, GripClip, HandsLookRules.GripPrefab(kind), sex);
        AssetDatabase.SaveAssets();
        return "[HandsArmsBuilder] " + idle + "; " + grip;
    }

    // --- The prefabs ---

    static string BuildPrefab(GameObject source, Mesh mesh, Material skin, string clipName, string prefabId, string sex)
    {
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(prefabId);
            SceneManager_Move(root, scene);
            Transform handR = Child(root.transform, ArtSwap.HandRName);
            Transform handL = Child(root.transform, ArtSwap.HandLName);

            AddArm(source, mesh, skin, clipName, handR, "Arm_R", false, sex);
            Transform mirror = Child(handL, "Mirror_L");
            mirror.localScale = new Vector3(-1f, 1f, 1f);
            AddArm(source, mesh, skin, clipName, mirror, "Arm_L", true, sex);

            Child(handR, ArtSwap.AnchorHandR).localPosition = PalmR;
            Child(handL, ArtSwap.AnchorHandL).localPosition = new Vector3(-PalmR.x, PalmR.y, PalmR.z);

            string path = ArtDir + prefabId + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return path + " (" + clipName + ")";
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    static void SceneManager_Move(GameObject go, Scene scene) => UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);

    // One arm under parent: posed by the clip, then turned and moved so its wrist is at the parent's origin with the fingers along +z and the thumb up.
    static void AddArm(GameObject source, Mesh mesh, Material skin, string clipName, Transform parent, string name, bool left, string sex)
    {
        var arm = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(arm, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        arm.name = name;
        foreach (Animator a in arm.GetComponentsInChildren<Animator>(true))
            Object.DestroyImmediate(a);

        AnimationClip clip = Clip(source, clipName);
        if (clip != null)
            clip.SampleAnimation(arm, 0f);

        SceneManager_Move(arm, parent.gameObject.scene);
        var smr = arm.GetComponentInChildren<SkinnedMeshRenderer>(true);
        smr.sharedMesh = mesh;
        smr.sharedMaterial = skin;
        smr.updateWhenOffscreen = false; // playtest: keep the huge bounds ArtSwap.SetViewLayer gives viewmodel renderers (live bounds got the hand culled by the main camera's near plane)
        HandsClothesBuilder.Add(smr, sex); // new hands H2b: the sleeves and mittens on the same bones

        // Aligned at the scene's origin first, then parented without moving, so the same local pose works under the mirrored left hand.
        Transform wrist = Find(arm.transform, "hand_joint");
        Vector3 fingers = (Find(arm.transform, "middle_prox").position - wrist.position).normalized;
        Vector3 thumbSide = (Find(arm.transform, "index_prox").position - Find(arm.transform, "little_prox").position).normalized;
        Quaternion handFrame = Quaternion.LookRotation(fingers, Vector3.ProjectOnPlane(thumbSide, fingers));
        arm.transform.rotation = Quaternion.Inverse(handFrame) * arm.transform.rotation;
        arm.transform.position -= wrist.position;
        DropUpperArm(arm.transform);
        arm.transform.SetParent(parent, false);
    }

    // Playtest 1 (Mike, 2026-11-30): with the pack's pose the upper arm runs from the elbow up to a shoulder level with the eye, so it filled the side of the view.
    // The elbow and everything below it stay put; the shoulder is moved down below the elbow and the upper arm turned to reach it, so it hangs out of the bottom of the view.
    // Works in the hand's space (the arm is aligned at the origin when this runs).
    public static readonly Vector3 ShoulderFromElbow = new Vector3(0.06f, -0.32f, -0.10f);

    static void DropUpperArm(Transform arm)
    {
        Transform shoulder = Find(arm, "shoulder"), upper = Find(arm, "arm_up_deform"), elbow = Find(arm, "forearm_up_deform");
        if (shoulder == null || upper == null || elbow == null)
            return;
        Vector3 elbowAt = elbow.position;
        Quaternion forearmTurn = elbow.rotation;
        Vector3 shoulderAt = elbowAt + ShoulderFromElbow.normalized * Vector3.Distance(upper.position, elbowAt);
        upper.rotation = Quaternion.FromToRotation(elbowAt - upper.position, elbowAt - shoulderAt) * upper.rotation;
        shoulder.position += shoulderAt - upper.position;
        elbow.SetPositionAndRotation(elbowAt, forearmTurn);
    }

    static AnimationClip Clip(GameObject source, string clipName)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(source)))
        {
            var c = o as AnimationClip;
            if (c != null && (c.name == clipName || c.name.EndsWith("|" + clipName)))
                return c;
        }
        return null;
    }

    // --- The mesh and the material, copied into Resources/Art ---

    static Mesh CopyMesh(GameObject source, string id)
    {
        Mesh original = source.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh;
        string path = ArtDir + id + "_mesh.asset";
        Mesh copy = Object.Instantiate(original);
        copy.name = id + "_mesh";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
        {
            EditorUtility.CopySerialized(copy, existing);
            Object.DestroyImmediate(copy);
            return existing;
        }
        AssetDatabase.CreateAsset(copy, path);
        return copy;
    }

    static Material BuildMaterial(string sex, int tone, string id)
    {
        string tex = PackDir + "Textures/T_fp_" + sex + "_hand_";
        string baseColor = CopyTexture(tex + "color_var_0" + tone + "_D.tga", id + "_basecolor_0" + tone + ".tga", false);
        string normal = CopyTexture(tex + "N.tga", id + "_normal.tga", true);
        string mask = BuildMask(tex + "G.tga", ArtDir + id + "_mask.png");

        string path = ArtDir + id + "_skin_0" + tone + ".mat";
        var template = AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "hands_skin.mat");
        var mat = new Material(template);
        mat.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(baseColor));
        mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(baseColor));
        mat.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
        mat.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(mask));
        mat.SetColor("_BaseColor", Color.white);
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            existing.CopyPropertiesFromMaterial(mat);
            EditorUtility.SetDirty(existing);
            return existing;
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static string CopyTexture(string from, string toName, bool normal)
    {
        string to = ArtDir + toName;
        File.Copy(from, to, true);
        AssetDatabase.ImportAsset(to);
        var imp = (TextureImporter)AssetImporter.GetAtPath(to);
        imp.maxTextureSize = 2048;
        imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        imp.sRGBTexture = !normal;
        imp.SaveAndReimport();
        return to;
    }

    // HDRP mask: R metallic 0, G occlusion 1, B detail 0, A smoothness from the pack's gloss map. Written at 2048.
    static string BuildMask(string glossPath, string to)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(glossPath);
        bool wasReadable = imp.isReadable;
        if (!wasReadable) { imp.isReadable = true; imp.SaveAndReimport(); }
        var gloss = AssetDatabase.LoadAssetAtPath<Texture2D>(glossPath);
        const int size = 2048;
        var mask = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Color g = gloss.GetPixelBilinear((x + 0.5f) / size, (y + 0.5f) / size);
                pixels[y * size + x] = new Color32(0, 255, 0, (byte)(Mathf.Clamp01(g.r) * 255f));
            }
        mask.SetPixels32(pixels);
        File.WriteAllBytes(to, mask.EncodeToPNG());
        Object.DestroyImmediate(mask);
        if (!wasReadable) { imp.isReadable = false; imp.SaveAndReimport(); }

        AssetDatabase.ImportAsset(to);
        var mi = (TextureImporter)AssetImporter.GetAtPath(to);
        mi.sRGBTexture = false;
        mi.alphaSource = TextureImporterAlphaSource.FromInput;
        mi.alphaIsTransparency = false;
        mi.SaveAndReimport();
        return to;
    }

    // --- Helpers ---

    static Transform Child(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t != null)
            return t;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static Transform Find(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name)
                return t;
        return null;
    }
}
