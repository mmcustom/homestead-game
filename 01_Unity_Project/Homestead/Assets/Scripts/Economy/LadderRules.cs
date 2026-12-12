using System;

// Step ladders (docs/superpowers/specs/2026-12-12-step-ladders-design.md, Mike 2026-12-12): wooden A-frame step ladders in three sizes,
// made at the Craft tab from Lumber and Boxes of Nails or bought at the Trading Post. A set-up ladder is climbed with E: the player stands on
// the step 2 ft below the top (the highest one you may stand on) and works from there. The art (Art/Blender_Work/step_ladder) uses the
// same front-rail slope, so the standing tread is where StandHeight and TreadZ say. Pure numbers, no engine.
public static class LadderRules
{
    public const string Ladder6Id = "step_ladder_6ft", Ladder8Id = "step_ladder_8ft", Ladder10Id = "step_ladder_10ft";
    public static readonly int[] SizesFt = { 6, 8, 10 };

    const float MetresPerFoot = 0.3048f;
    const float BelowTheTop = 2f * MetresPerFoot;   // you stand 2 ft below the top

    // The front rails lean from here at the feet to here at the top (local Z, the treads' side is -Z), the art's own numbers.
    public const float FrontZAtFoot = -0.45f, FrontZAtTop = -0.05f;
    // What a ladder stands on: its footprint, and how far its feet may differ in height.
    public const float FootprintX = 0.7f, FootprintZ = 0.9f;
    public const float MaxFootFall = 0.3f;

    public static string IdFor(int feet) => feet == 6 ? Ladder6Id : feet == 8 ? Ladder8Id : feet == 10 ? Ladder10Id : null;

    public static int FeetOf(string itemId) => itemId == Ladder6Id ? 6 : itemId == Ladder8Id ? 8 : itemId == Ladder10Id ? 10 : 0;

    public static string NameFor(int feet) => $"Step Ladder ({feet} ft)";

    public static float HeightMetres(int feet) => feet * MetresPerFoot;

    public static float StandHeight(int feet) => HeightMetres(feet) - BelowTheTop;

    // Where the front rails are, in local Z, at a height y.
    public static float TreadZ(int feet, float y)
    {
        float t = Math.Max(0f, Math.Min(1f, y / HeightMetres(feet)));
        return FrontZAtFoot + (FrontZAtTop - FrontZAtFoot) * t;
    }

    public static float WeightKg(int feet) => feet == 6 ? 6f : feet == 8 ? 8f : 11f;

    public static int Lumber(int feet) => feet == 6 ? 3 : feet == 8 ? 4 : 5;

    public static int Nails(int feet) => feet == 10 ? 2 : 1;

    // The Trading Post sells a little above the materials (Lumber $8, a Box of Nails $40) and buys back at 40%.
    public static long StoreCents(int feet) => feet == 6 ? 7000 : feet == 8 ? 8000 : 13000;

    public static long SellCents(int feet) => StoreCents(feet) * 2 / 5;

    public static bool FeetLevelEnough(float highest, float lowest) => highest - lowest <= MaxFootFall + 0.0001f;
}
