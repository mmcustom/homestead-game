using System;

// The Bass Hole rises and falls (2026-12-29, docs/superpowers/specs/2026-12-29-dug-ponds-design.md; Mike: "ok, sounds good" to doing it with dug ponds).
// Its water surface follows its PondManager level: full is today's height, each step down lowers it against a 1.5 m usable depth (its 0.35 floor sits
// about a metre down), and an overflow stands it 0.25 m up (first-pass numbers). Where it meets the creek it never moves (the creek stays put this
// round), tapering over 6 m; a rise never lifts the shore edge off the bank.
public static class BassHoleRules
{
    public const float UsableDepth = 1.5f;
    public const float OverflowRise = 0.25f;
    public const float Taper = 6f;

    public static float Offset(float level, bool overflowing) =>
        overflowing ? OverflowRise : -(1f - Math.Max(0f, Math.Min(1f, level))) * UsableDepth;

    // How much of the offset a vertex takes: none at the creek join, all of it 6 m in; when rising, also none at the shore edge.
    public static float Weight(float toJoin, float toShore, bool rising)
    {
        float w = Clamp01(toJoin / Taper);
        return rising ? w * Clamp01(toShore / Taper) : w;
    }

    static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
}
