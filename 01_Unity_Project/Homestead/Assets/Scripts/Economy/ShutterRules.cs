
// Window shutters for the modular Small Cabin (docs/superpowers/specs/2026-12-26-cabin-addons-design.md): an add-on of a pair per main
// window, built from Lumber, opened and closed with E. With every built pair closed the cabin keeps its heat a little better. Pure.
public static class ShutterRules
{
    public const string AddOn = "shutters";
    public const string Name = "Shutters";
    public const string PieceName = "Shutters";
    public const string PieceIdPrefix = "shutters_";
    public const float SpotRingX = 0.9f, SpotRingY = -0.6f;   // in front of the front-left window

    public const int LumberPerPair = 2;   // starting value, tuned by Mike in the blueprint asset
}
