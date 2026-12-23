// Mike's fruit tree and berry bush models (Art_Checklist.md 1A, brought in 2026-12-23): which Resources/Art prefab a forage patch shows while there is
// nothing to pick (bare: in leaf, no fruit) and while there is (fruited). One bare bush serves both raspberries and blackberries (Mike, 2026-12-07).
// Null for a patch with no model of its own yet (it keeps the look ForagePlacer gave it). Pure, so edit-mode tests cover it.
public static class ForageArtRules
{
    public static string BareArtId(string itemId)
    {
        switch (itemId)
        {
            case "wild_apples": return "forage_appletree_bare";
            case "raspberries":
            case "blackberries": return "forage_berrybush_bare";
            default: return null;
        }
    }

    public static string RipeArtId(string itemId)
    {
        switch (itemId)
        {
            case "wild_apples": return "forage_appletree_fruit";
            case "raspberries": return "forage_raspberry_fruit";
            case "blackberries": return "forage_blackberry_fruit";
            default: return null;
        }
    }
}
