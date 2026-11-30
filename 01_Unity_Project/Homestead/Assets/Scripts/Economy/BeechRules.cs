using System;

// Forest Environment F2 (Forest_Environment.md, Mike 2026-11-30): beech trees mixed through the woods, and beechnuts under them in Fall.
// Pure and engine-free so edit-mode tests cover it. Which trees are beech is a pure function of a tree's place in the terrain's tree list,
// its prototype and its full-grown size, like the Maples (MapleRules), so nothing about it is saved and old saves pick it up unchanged.
//
// A beech is still a Hardwood underneath: WoodManager keeps prototype 0 for felling (the same Logs, Branches and Sticks, the same blows),
// regrowth and every other rule. Only the look changes: the terrain draws it with the beech prototype, or the young beech one while it is
// small. Young beech keep their dead leaves, pale tan, through the Winter (SeasonalFoliage.winterKeep).
public static class BeechRules
{
    public const string NutsId = "beechnuts";
    public const string RoastedId = "roasted_beechnuts";

    // What the Trading Post pays (cents): Bought only, in the Forage group like the other nuts.
    public const long NutsCents = 100;
    public const long RoastedCents = 150;

    // About 1 in this many Hardwoods that aren't Maples is a beech (Mike: "mixed in", about 1 in 5).
    public const int OneBeechIn = 5;

    // A beech standing shorter than this height scale (the terrain's trees run 0.8 to 1.35, and a regrowing one starts far smaller) is drawn
    // as a young beech, which keeps its leaves through the Winter.
    public const float YoungBelow = 0.95f;

    // The terrain prototypes the art is added as, after the three the terrain asset has (0 Hardwood Broad, 1 Hardwood Tall, 2 Understory Shrub).
    public const int BeechPrototype = 3, YoungBeechPrototype = 4;

    // Its own hash, so beech don't line up with the Maples' pick (MapleRules.Mix) or in stripes across the tree list.
    public static int Mix(int index) => (int)(((uint)index * 2246822519u) >> 15);

    // Whether the tree at this index is a beech. fullHeightScale is the terrain's own height scale for it (not shrunk by regrowth), so a
    // felled beech grows back a beech.
    public static bool IsBeech(int index, int prototype, float fullHeightScale) =>
        index >= 0 && prototype == MapleRules.BroadHardwood && !MapleRules.IsMaple(index, prototype, fullHeightScale) && Mix(index) % OneBeechIn == 0;

    public static bool IsYoung(float heightScaleNow) => heightScaleNow < YoungBelow;

    // The terrain prototype a tree is drawn with: the beech ones when the art is there (more than three prototypes), else its own.
    public static int DrawnPrototype(int index, int prototype, float fullHeightScale, float heightScaleNow, int prototypeCount)
    {
        if (prototypeCount <= YoungBeechPrototype || !IsBeech(index, prototype, fullHeightScale))
            return prototype;
        return IsYoung(heightScaleNow) ? YoungBeechPrototype : BeechPrototype;
    }

    public static string Name(bool young) => young ? "Young Beech" : "Beech";
}
