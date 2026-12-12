using System;

// Mike's tree species (2026-12-06): his generated Maple, Oak, Birch, Sycamore and Walnut trees mixed through the woods, like the beech
// (BeechRules). Pure and engine-free so edit-mode tests cover it. A tree's species is a pure function of its place in the terrain's tree
// list, its prototype and its full-grown size, so nothing is saved and old saves pick it up unchanged.
//
// Only the look and the stump change. Every species is still a Hardwood underneath: WoodManager keeps the terrain prototype for felling,
// yields, regrowth and tapping (a Maple is still MapleRules' Maple, tall or broad).
//
// Who is what:
//   Tall Hardwood (prototype 1): tulip poplar, unless it is a Maple.
//   Broad Hardwood (prototype 0): Maple (MapleRules), else Beech (BeechRules), else of the rest about 35% Oak, 20% Walnut, 15% Sycamore,
//   10% Birch, and 20% stay the plain Hardwood (the generic broad-leaf art).
public enum TreeSpecies { Hardwood, Maple, Beech, Oak, Birch, Sycamore, Walnut, Poplar, Shrub }

public static class TreeSpeciesRules
{
    // The terrain prototypes the art is added as, after the beech's 3 and 4 (SpeciesPrototypes).
    public const int MaplePrototype = 5, OakPrototype = 6, BirchPrototype = 7, SycamorePrototype = 8, WalnutPrototype = 9;
    public const int PrototypeCount = 10;

    // The Resources/Art ids, in prototype order from MaplePrototype.
    // ("sugarmaple", not "maple": world_tree_maple is the generated broad-leaf art every plain Hardwood is drawn with.)
    public static readonly string[] ArtIds = { "sugarmaple", "oak", "birch", "sycamore", "walnut" };

    // Out of every 20 broad hardwoods that are neither Maple nor Beech: 7 Oak, 4 Walnut, 3 Sycamore, 2 Birch, 4 plain Hardwood.
    public const int OakBelow = 7, WalnutBelow = 11, SycamoreBelow = 14, BirchBelow = 16, OutOf = 20;

    // Its own hash, so the species don't line up with the Maples' or the beech's picks.
    public static int Mix(int index) => (int)(((uint)index * 3266489917u + 374761393u) >> 13);

    public static TreeSpecies SpeciesOf(int index, int prototype, float fullHeightScale)
    {
        if (prototype == 2)
            return TreeSpecies.Shrub;
        if (MapleRules.IsMaple(index, prototype, fullHeightScale))
            return TreeSpecies.Maple;
        if (prototype == MapleRules.TallHardwood)
            return TreeSpecies.Poplar;
        if (prototype != MapleRules.BroadHardwood || index < 0)
            return TreeSpecies.Hardwood;
        if (BeechRules.IsBeech(index, prototype, fullHeightScale))
            return TreeSpecies.Beech;
        int r = Mix(index) % OutOf;
        if (r < OakBelow) return TreeSpecies.Oak;
        if (r < WalnutBelow) return TreeSpecies.Walnut;
        if (r < SycamoreBelow) return TreeSpecies.Sycamore;
        if (r < BirchBelow) return TreeSpecies.Birch;
        return TreeSpecies.Hardwood;
    }

    // The terrain prototype a tree is drawn with: the beech's (BeechRules), or its species' art when that has been added (all ten
    // prototypes there), else its own.
    public static int DrawnPrototype(int index, int prototype, float fullHeightScale, float heightScaleNow, int prototypeCount)
    {
        int beech = BeechRules.DrawnPrototype(index, prototype, fullHeightScale, heightScaleNow, prototypeCount);
        if (beech != prototype || prototypeCount < PrototypeCount)
            return beech;
        switch (SpeciesOf(index, prototype, fullHeightScale))
        {
            case TreeSpecies.Maple: return MaplePrototype;
            case TreeSpecies.Oak: return OakPrototype;
            case TreeSpecies.Birch: return BirchPrototype;
            case TreeSpecies.Sycamore: return SycamorePrototype;
            case TreeSpecies.Walnut: return WalnutPrototype;
            default: return prototype;
        }
    }

    public static string Name(TreeSpecies species)
    {
        switch (species)
        {
            case TreeSpecies.Maple: return "Sugar Maple";
            case TreeSpecies.Oak: return "Oak";
            case TreeSpecies.Birch: return "Birch";
            case TreeSpecies.Sycamore: return "Sycamore";
            case TreeSpecies.Walnut: return "Black Walnut";
            case TreeSpecies.Poplar: return "Tulip Poplar";
            case TreeSpecies.Beech: return "Beech";
            case TreeSpecies.Shrub: return "Shrub";
            default: return "Hardwood";
        }
    }
}
