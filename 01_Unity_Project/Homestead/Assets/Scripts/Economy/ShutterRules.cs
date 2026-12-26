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

    // Closed, they keep the cabin a little warmer in cold weather (Claude's number, tuned in play).
    public const float ClosedLiftC = 1f, WarmBelowC = 15f;

    // Each leaf swings outward on its hinge to lie back against the logs.
    public const float SwingSeconds = 0.5f, OpenAngle = 170f;

    public const string PromptClose = "Close the shutters";
    public const string PromptOpen = "Open the shutters";
    public const string RightWindowTaken = "Take down the shutters and flower box on that window first.";

    // The cabin's inside air with its shutters: a degree warmer while every built pair is closed and it is cold out.
    public static float AirWithShutters(float outsideC, bool allClosed) => allClosed && outsideC < WarmBelowC ? outsideC + ClosedLiftC : outsideC;

    // What E says at a built pair: with the Hammer in hand nothing here (the piece offers to take them down), otherwise open or close.
    public static string PromptFor(bool hammer, bool closed) => hammer ? "" : closed ? PromptOpen : PromptClose;
}
