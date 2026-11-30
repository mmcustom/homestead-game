// Forest Environment F3 (Forest_Environment.md, Mike 2026-11-30): four more wild mushrooms from the NatureManufacture pack, found two
// ways: in mapped forage patches like the Morel and Oyster Mushroom, and as single mushrooms scattered through the woods (WildMushroom),
// picked anywhere and not on the map. All four are risky raw and safe cooked: eaten raw there's a chance of falling sick (the item's
// illness chance, shown as "raw" in the Inventory); cooked at a fire they all become Cooked Mushrooms. Dried on the rack they become
// Dried Mushrooms, like the others. Pure and engine-free (seasons are 0 Spring, 1 Summer, 2 Fall, 3 Winter) so edit-mode tests cover it.
public static class MushroomRules
{
    public enum Kind { Honey, Beech, Russula, MilkCap }

    public const string HoneyId = "honey_mushroom";
    public const string BeechId = "beech_mushroom";
    public const string RussulaId = "russula";
    public const string MilkCapId = "milk_cap";
    public const string CookedId = "cooked_mushrooms";

    public static readonly string[] RawIds = { HoneyId, BeechId, RussulaId, MilkCapId };

    // What the Trading Post pays (cents): Bought only, in the Forage group.
    public const long HoneyCents = 100, BeechCents = 200, RussulaCents = 100, MilkCapCents = 100, CookedCents = 200;

    // In-game days before a picked wild (scattered) mushroom can be there again, if it's still in season.
    public const int WildRegrowDays = 6;

    public static string ItemFor(Kind kind)
    {
        switch (kind)
        {
            case Kind.Honey: return HoneyId;
            case Kind.Beech: return BeechId;
            case Kind.Russula: return RussulaId;
            default: return MilkCapId;
        }
    }

    public static string Name(Kind kind)
    {
        switch (kind)
        {
            case Kind.Honey: return "Honey Mushrooms";
            case Kind.Beech: return "Beech Mushrooms";
            case Kind.Russula: return "Russula";
            default: return "Milk Cap";
        }
    }

    // How many a single wild find gives: the clustering ones grow in clumps.
    public static int WildYield(Kind kind) => kind == Kind.Honey || kind == Kind.Beech ? 2 : 1;

    // When a wild one can be up, by season and how far through it (0 to 1):
    //   Honey Mushrooms: all Fall.          Beech Mushrooms: all Fall and the first part of Winter.
    //   Russula: all Summer and early Fall. Milk Cap: late Summer and all Fall.
    public static bool InSeason(Kind kind, int season, float progress)
    {
        switch (kind)
        {
            case Kind.Honey: return season == 2;
            case Kind.Beech: return season == 2 || (season == 3 && progress < 0.4f);
            case Kind.Russula: return season == 1 || (season == 2 && progress < 0.5f);
            default: return (season == 1 && progress >= 0.4f) || season == 2;
        }
    }

    public static bool IsNewMushroom(string itemId) => System.Array.IndexOf(RawIds, itemId) >= 0;
}
