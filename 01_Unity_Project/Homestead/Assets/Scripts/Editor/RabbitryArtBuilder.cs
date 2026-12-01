using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;

// Slice L3 first-pass art (2026-12-01): until there are Blender models, bakes the Rabbitry's code-drawn shell (Rabbitry.BuildShell) into
// Resources/Art/structure_rabbitry, and makes four simple item models for the icons: item_rabbit_pellets (a feed sack), item_rabbit_manure (a sack of
// droppings), item_whole_rabbit (a dressed carcass) and item_roast_rabbit (a browned one on a board). Each colour becomes an HDRP/Lit material
// (Resources/Art/rabbitry_<name>.mat). Menu: Homestead > Art > Build Rabbitry And Rabbit Items. A Blender model at the same path replaces any of them.
public static class RabbitryArtBuilder
{
    const string ArtDir = "Assets/Resources/Art/";

    [MenuItem("Homestead/Art/Build Rabbitry And Rabbit Items")]
    public static void BuildMenu() => Debug.Log(Build());

    public static string Build()
    {
        var made = new List<string>();
        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            made.Add(Save(scene, "structure_rabbitry", root => Rabbitry.BuildShell(root, null)));
            made.Add(Save(scene, "item_rabbit_pellets", root =>
            {
                Box(root, new Vector3(0f, 0.3f, 0f), new Vector3(0.42f, 0.6f, 0.18f), new Color(0.78f, 0.7f, 0.52f));
                Box(root, new Vector3(0f, 0.36f, 0.091f), new Vector3(0.3f, 0.16f, 0.005f), new Color(0.32f, 0.5f, 0.22f));
                Box(root, new Vector3(0f, 0.61f, 0f), new Vector3(0.38f, 0.03f, 0.12f), new Color(0.7f, 0.62f, 0.45f));
            }));
            made.Add(Save(scene, "item_rabbit_manure", root =>
            {
                Box(root, new Vector3(0f, 0.18f, 0f), new Vector3(0.32f, 0.36f, 0.22f), new Color(0.6f, 0.5f, 0.34f));
                Box(root, new Vector3(0f, 0.37f, 0f), new Vector3(0.28f, 0.04f, 0.18f), new Color(0.24f, 0.18f, 0.12f));
            }));
            made.Add(Save(scene, "item_whole_rabbit", root => Carcass(root, new Color(0.86f, 0.62f, 0.56f), false)));
            made.Add(Save(scene, "item_roast_rabbit", root => Carcass(root, new Color(0.55f, 0.32f, 0.16f), true)));
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
        AssetDatabase.SaveAssets();
        return "[RabbitryArtBuilder] " + string.Join(", ", made);
    }

    static void Carcass(Transform root, Color meat, bool board)
    {
        float y = 0f;
        if (board)
        {
            Box(root, new Vector3(0f, 0.015f, 0f), new Vector3(0.22f, 0.03f, 0.46f), new Color(0.6f, 0.45f, 0.28f));
            y = 0.03f;
        }
        Shape(root, PrimitiveType.Capsule, new Vector3(0f, y + 0.06f, 0f), new Vector3(0.12f, 0.17f, 0.1f), new Vector3(90f, 0f, 0f), meat);
        foreach (float x in new[] { -0.04f, 0.04f })
        {
            Shape(root, PrimitiveType.Capsule, new Vector3(x, y + 0.04f, -0.2f), new Vector3(0.04f, 0.08f, 0.04f), new Vector3(90f, 0f, x * 300f), meat);
            Shape(root, PrimitiveType.Capsule, new Vector3(x, y + 0.04f, 0.17f), new Vector3(0.03f, 0.05f, 0.03f), new Vector3(90f, 0f, -x * 300f), meat);
        }
    }

    static void Box(Transform root, Vector3 at, Vector3 size, Color color) => Shape(root, PrimitiveType.Cube, at, size, Vector3.zero, color);

    static void Shape(Transform root, PrimitiveType type, Vector3 at, Vector3 size, Vector3 euler, Color color)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(root, false);
        g.transform.localPosition = at;
        g.transform.localScale = size;
        g.transform.localRotation = Quaternion.Euler(euler);
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", color);
        g.GetComponent<MeshRenderer>().SetPropertyBlock(block);
    }

    // Builds under a root, turns every colour (the pieces' property blocks) into a shared material, and saves the prefab.
    static string Save(Scene scene, string id, System.Action<Transform> build)
    {
        var root = new GameObject(id);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
        build(root.transform);
        foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            Color c = block.GetColor("_BaseColor");
            r.sharedMaterial = MaterialFor(c);
            r.SetPropertyBlock(null);
        }
        PrefabUtility.SaveAsPrefabAsset(root, ArtDir + id + ".prefab");
        Object.DestroyImmediate(root);
        return id;
    }

    static readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();

    static Material MaterialFor(Color c)
    {
        string name = "rabbitry_" + ColorUtility.ToHtmlStringRGB(c).ToLowerInvariant();
        string path = ArtDir + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("HDRP/Lit")) { name = name };
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", 0.2f);
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }
}
