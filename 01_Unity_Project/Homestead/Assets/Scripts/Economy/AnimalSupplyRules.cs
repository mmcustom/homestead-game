using System.Collections.Generic;

// Mike, 2026-12-23: the animals are fed and watered from the homestead's stores, the way building and crafting already draw on the barn (BarnRules,
// slice B1b). Feed and Hay come from the pack, then a Pole Barn within ReachMetres of the coop, shed or rabbitry; water from what is carried, then a
// Water Barrel (or Rain Barrel) or the well within the same reach. R at the building, and the screens' buttons, fill everything that has room at once.
// The words for it live here; LivestockSupply (World) does the taking. Pure and engine-free so edit-mode tests cover it.
public static class AnimalSupplyRules
{
    public const float ReachMetres = BarnRules.FeedRadius;
    public static bool InReach(float dx, float dz) => BarnRules.Feeds(dx, dz);

    public const string Prompt = "Feed and water";
    public const string FromBarn = "the barn", FromBarrel = "the barrel", FromWell = "the well";

    // "a", "a and b", "a, b and c".
    public static string Words(IList<string> items)
    {
        if (items == null || items.Count == 0)
            return "";
        if (items.Count == 1)
            return items[0];
        var head = new List<string>();
        for (int i = 0; i < items.Count - 1; i++)
            head.Add(items[i]);
        return string.Join(", ", head) + " and " + items[items.Count - 1];
    }

    // "Filled the feeder and the waterer  (from the barn and the well)"; nothing in brackets when all of it came from the pack.
    public static string Filled(IList<string> what, IList<string> from) =>
        "Filled " + Words(what) + (from != null && from.Count > 0 ? "  (from " + Words(from) + ")" : "");

    public static string Missing(string feed) => $"No {feed} or water in your pack, or in a barn, barrel or well within {ReachMetres:0} m";
}
