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
}
