using System;

// Light fixtures (2026-12-28, docs/superpowers/specs/2026-12-28-light-fixtures-design.md; Mike: "just because a building has electric to it, doesn't mean
// there are lights in the building"). A powered building is dark until fixtures are mounted in it; each one lights and draws power only if it is there.
// Ceiling and shop lights inside follow the building's light switch (any hour); an outdoor light comes on at dusk and goes off at dawn by itself. Joined to
// the building's panel by themselves this round (no branch wiring). Pure and engine-free.
public static class LightRules
{
    public enum Kind { Ceiling, Shop, Outdoor, Switch, ThreeWay }   // Switch is the single pole (light switch wiring, 2026-12-28)

    public const string CeilingId = "light_ceiling", ShopId = "light_shop", OutdoorId = "light_outdoor", SwitchId = "light_switch", ThreeWayId = "light_switch3";

    // Working prices (Claude's, checked against 2026 home-centre ranges: an LED flush-mount $15-35, a 4 ft LED shop light $25-50, a dusk-to-dawn wall
    // light $20-40, a single-pole switch with its box and plate about $3).
    public const long CeilingCents = 2500, ShopCents = 4000, OutdoorCents = 3000, SwitchCents = 300, ThreeWayCents = 500;   // a 3-way switch, box and plate about $5
    public const float CeilingKg = 0.8f, ShopKg = 2.5f, OutdoorKg = 1.2f, SwitchKg = 0.1f, ThreeWayKg = 0.1f;

    public static string ItemOf(Kind k) => k == Kind.Ceiling ? CeilingId : k == Kind.Shop ? ShopId : k == Kind.Outdoor ? OutdoorId : k == Kind.ThreeWay ? ThreeWayId : SwitchId;

    public static string NameOf(Kind k) => k == Kind.Ceiling ? "Ceiling Light" : k == Kind.Shop ? "LED Shop Light" : k == Kind.Outdoor ? "Outdoor Light" : k == Kind.ThreeWay ? "3-Way Switch" : "Single Pole Switch";

    public static int Watts(Kind k) => k == Kind.Ceiling ? 15 : k == Kind.Shop ? 40 : k == Kind.Outdoor ? 15 : 0;

    // Hung overhead inside a building, at its light height.
    public static bool Overhead(Kind k) => k == Kind.Ceiling || k == Kind.Shop;

    // A switch (single pole or 3-way), mounted on an inside wall.
    public static bool IsSwitch(Kind k) => k == Kind.Switch || k == Kind.ThreeWay;

    // Whether a fixture is giving light: an overhead one while its building's switch is on and it has power, day or night; an outdoor one from dusk to
    // dawn with power; a switch never.
    public static bool Lit(Kind k, bool switchOn, bool powered, bool dark)
    {
        if (!powered)
            return false;
        if (Overhead(k))
            return switchOn;
        return k == Kind.Outdoor && switchOn && dark;
    }

    // Where the aim meets the overhead plane at this height, ahead of the camera (false when the aim doesn't rise to it).
    public static (bool ok, float x, float z) OverheadSpot(float camX, float camY, float camZ, float dirX, float dirY, float dirZ, float height)
    {
        if (dirY <= 1e-3f || height <= camY)
            return (false, 0f, 0f);
        float t = (height - camY) / dirY;
        if (t > 12f)
            return (false, 0f, 0f);   // too far along the aim to mean it
        return (true, camX + dirX * t, camZ + dirZ * t);
    }

    // --- Hanging height (Mike's first playtest, 2026-12-28: "the light is too low, i can't walk under it") ---

    // Clear space a hanging light leaves above the floor.
    public const float Headroom = 2.4f;
    public const string TooLow = "too low to walk under - aim higher";

    // Where an overhead light hangs: on the ceiling or the underside of the roof the aim hits (a face looking down), else at the building's light
    // height; ok when that leaves Headroom above the floor. All heights are world heights.
    public static (bool ok, float y) CeilingSpot(bool hit, float hitY, float hitNormalY, float floorY, float lightHeightY)
    {
        float y = hit && hitNormalY < -0.5f ? hitY : lightHeightY;
        // a low building (a walk-in) takes a light at its own light height
        return (y - floorY >= Math.Min(Headroom, lightHeightY - floorY) - 1e-4f, y);
    }

    // --- Glow (Mike: "lights are very bright"; the held Torch is 70 and the Lantern 120 in the same units) ---
    public static float Intensity(Kind k) => k == Kind.Shop ? 300f : k == Kind.Ceiling ? 150f : k == Kind.Outdoor ? 90f : 0f;
    public static float Range(Kind k) => k == Kind.Shop ? 12f : k == Kind.Ceiling || k == Kind.Outdoor ? 7f : 0f;

    // --- Words ---
    public const string StandInside = "stand inside a building that can be powered";
    public const string AimUp = "aim up at the ceiling";
    public const string AimAtWall = "aim at a wall";
    public const string AimOutside = "aim at an outside wall";
    public const string AimInside = "aim at an inside wall";
    public const string NeedsHammer = "needs the Hammer";
    public static string Needs(Kind k) => $"needs a {NameOf(k)}";
}
