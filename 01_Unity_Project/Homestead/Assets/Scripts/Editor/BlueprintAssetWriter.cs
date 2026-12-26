using UnityEditor;
using UnityEngine;

// Writes the Small Cabin's blueprint from code (SmallCabinBlueprint.Default) to Resources/Blueprints/SmallCabin.asset, where Mike can tune
// costs and hammer weights in the Inspector. Running it again overwrites the asset with the code's values.
public static class BlueprintAssetWriter
{
    const string Path = "Assets/Resources/Blueprints/SmallCabin.asset";

    [MenuItem("Homestead/Blueprints/Write Small Cabin Blueprint")]
    public static void WriteMenu() => Debug.Log(Write());

    public static string Write()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Blueprints"))
            AssetDatabase.CreateFolder("Assets/Resources", "Blueprints");
        BuildingBlueprint bp = SmallCabinBlueprint.Default();
        if (AssetDatabase.LoadAssetAtPath<BuildingBlueprint>(Path) != null)
            AssetDatabase.DeleteAsset(Path);
        AssetDatabase.CreateAsset(bp, Path);
        AssetDatabase.SaveAssets();
        return $"[BlueprintAssetWriter] {bp.pieces.Count} pieces written to {Path}";
    }

    // Adds to the saved asset any add-on piece it predates (the shutters, flower boxes and porch, 2026-12-26), by id, keeping every value
    // Mike has tuned in it. Write() would overwrite those.
    [MenuItem("Homestead/Blueprints/Add Missing Small Cabin Add-On Pieces")]
    public static void AppendMenu() => Debug.Log(AppendAddOns());

    public static string AppendAddOns()
    {
        BuildingBlueprint bp = AssetDatabase.LoadAssetAtPath<BuildingBlueprint>(Path);
        if (bp == null)
            return Write();
        int before = bp.pieces.Count;
        SmallCabinBlueprint.WithAddOns(bp);
        EditorUtility.SetDirty(bp);
        AssetDatabase.SaveAssets();
        return $"[BlueprintAssetWriter] {bp.pieces.Count - before} add-on pieces added to {Path} ({bp.pieces.Count} in all)";
    }
}
