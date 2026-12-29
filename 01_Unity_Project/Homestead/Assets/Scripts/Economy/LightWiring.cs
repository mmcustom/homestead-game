using System;
using System.Collections.Generic;

// Light switch wiring (2026-12-28, docs/superpowers/specs/2026-12-28-light-switch-wiring-design.md; Mike: "lights should come from either a single pole
// or 3-way switch, which should get wired to the panel"). A light is live only when it is wired to a switch that is fed from the building's panel
// (directly, or through its 3-way partner) and closed. Two 3-way switches wired together with 14/3 are closed when both sit the same way, so either one
// flips the lights; a lone 3-way works as a single pole. The cable runs up to the light height, across in two legs and down. Pure and engine-free.
public static class LightWiring
{
    public const string Cable2Id = "cable_14_2", Cable3Id = "cable_14_3";
    public const string Cable2Name = "14/2 Cable", Cable3Name = "14/3 Cable";
    // Working prices (Claude's, 2026 home-centre ranges: 14/2 NM about $0.40-0.55 a foot, 14/3 about $0.60-0.80), by the foot like Building Wire.
    public const long Cable2CentsPerFoot = 45, Cable3CentsPerFoot = 70;
    public const float Cable2KgPerFoot = 0.03f, Cable3KgPerFoot = 0.045f;

    // --- Words ---
    public const string NoPanel = "mount a panel in this building first";
    public const string AlreadyOnPanel = "that switch is wired to the panel already";
    public const string FedByPartner = "its 3-way partner is fed from the panel already";
    public const string AlreadyWired = "that light is wired to a switch already";
    public const string AlreadyPaired = "that 3-way switch is paired already";
    public const string OtherBuilding = "they're in different buildings";
    public const string LightToLight = "wire a light to a switch, not to another light";
    public const string SwitchToSwitch = "only two 3-way switches wire to each other";
    public const string LightToPanel = "a light wires to a switch, and the switch to the panel";
    public const string Same = "pick something else to wire it to";

    public static string CableName(string id) => id == Cable3Id ? Cable3Name : Cable2Name;

    // --- The cable's way ---

    // From a, straight up (or down) to the ceiling height, across in x, then in z, then down to b.
    public static List<(float x, float y, float z)> Path(float ax, float ay, float az, float bx, float by, float bz, float ceilingY) =>
        new List<(float, float, float)> { (ax, ay, az), (ax, ceilingY, az), (bx, ceilingY, az), (bx, ceilingY, bz), (bx, by, bz) };

    // The feet of cable a path takes, rounded up, never less than one.
    public static int Feet(List<(float x, float y, float z)> path)
    {
        double metres = 0;
        for (int i = 1; i < path.Count; i++)
        {
            double dx = path[i].x - path[i - 1].x, dy = path[i].y - path[i - 1].y, dz = path[i].z - path[i - 1].z;
            metres += Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }
        return Math.Max(1, PowerRules.CableFeet((float)metres));
    }

    // --- Ids ---

    public static void EnsureIds(PowerState s)
    {
        if (s?.fixtures == null)
            return;
        int next = Math.Max(1, s.nextFixtureId);
        foreach (LightFit f in s.fixtures)
            if (f != null && f.id >= next)
                next = f.id + 1;
        foreach (LightFit f in s.fixtures)
            if (f != null && f.id == 0)
                f.id = next++;
        s.nextFixtureId = next;
    }

    public static LightFit Find(PowerState s, int id) => id == 0 || s?.fixtures == null ? null : s.fixtures.Find(f => f != null && f.id == id);

    static bool IsSwitch(LightFit f) => f != null && LightRules.IsSwitch(f.Kind);

    static LightFit PartnerOf(PowerState s, LightFit sw)
    {
        if (sw == null || sw.Kind != LightRules.Kind.ThreeWay)
            return null;
        LightFit p = Find(s, sw.link);
        return p != null && p.Kind == LightRules.Kind.ThreeWay ? p : null;
    }

    // --- Whether it lights ---

    // A switch is fed when it, or its 3-way partner, is wired to the panel.
    public static bool Fed(PowerState s, LightFit sw)
    {
        if (!IsSwitch(sw))
            return false;
        LightFit p = PartnerOf(s, sw);
        return sw.panelFeet > 0 || (p != null && p.panelFeet > 0);
    }

    // A single pole is closed when on; a 3-way pair when both sit the same way; a lone 3-way when on.
    public static bool Closed(PowerState s, LightFit sw)
    {
        if (!IsSwitch(sw))
            return false;
        LightFit p = PartnerOf(s, sw);
        return p != null ? sw.off == p.off : !sw.off;
    }

    // Whether a light has a closed switch fed from the panel (the building's run and the batteries are PowerManager's).
    public static bool Live(PowerState s, LightFit light)
    {
        if (light == null || IsSwitch(light))
            return false;
        LightFit sw = Find(s, light.link);
        return IsSwitch(sw) && Fed(s, sw) && Closed(s, sw) && !Tripped(s, sw);
    }

    // --- The 15 A lighting circuit (electrical realism, 2026-12-28) ---

    // The switch whose run to the panel is the circuit's (itself, or its 3-way partner), or null when not fed.
    public static LightFit CircuitOf(PowerState s, LightFit sw)
    {
        if (!IsSwitch(sw))
            return null;
        LightFit p = PartnerOf(s, sw);
        // a pair fed at both ends (before the one-feed rule) is still one circuit: the lower id's (review, 2026-12-28)
        if (sw.panelFeet > 0 && (p == null || p.panelFeet <= 0 || sw.id < p.id))
            return sw;
        return p != null && p.panelFeet > 0 ? p : null;
    }

    public static bool Tripped(PowerState s, LightFit sw)
    {
        LightFit c = CircuitOf(s, sw);
        return c != null && c.tripped;
    }

    // What a circuit's lights draw while it is closed (each of them, day or night: the worst case its breaker sees); nothing once it has tripped.
    public static float CircuitWatts(PowerState s, LightFit sw)
    {
        LightFit c = CircuitOf(s, sw);
        if (c == null || c.tripped || !Closed(s, c))
            return 0f;
        LightFit p = PartnerOf(s, c);
        float watts = 0f;
        foreach (LightFit f in s.fixtures)
            if (f != null && !IsSwitch(f) && f.link != 0 && (f.link == c.id || (p != null && f.link == p.id)))
                watts += LightRules.Watts(f.Kind);
        return watts;
    }

    // Trips every circuit carrying more than its breaker holds, in buildings where current flows (live: the building has power; review, 2026-12-28);
    // returns the circuits that tripped.
    public static List<LightFit> TripOverloaded(PowerState s, Func<int, bool> live)
    {
        var tripped = new List<LightFit>();
        if (s?.fixtures == null)
            return tripped;
        foreach (LightFit f in s.fixtures)
            if (IsSwitch(f) && CircuitOf(s, f) == f && !f.tripped && live(f.buildingId) && CircuitWatts(s, f) > CircuitRules.BranchTripWatts)
            {
                f.tripped = true;
                tripped.Add(f);
            }
        return tripped;
    }

    // Resets a building's tripped lighting breakers; returns how many.
    public static int ResetBreakers(PowerState s, int buildingId)
    {
        int n = 0;
        if (s?.fixtures != null)
            foreach (LightFit f in s.fixtures)
                if (f != null && f.buildingId == buildingId && f.tripped)
                {
                    f.tripped = false;
                    n++;
                }
        return n;
    }

    // A building's lighting circuits (switches wired to its panel), and how many have tripped.
    public static int Circuits(PowerState s, int buildingId) => s?.fixtures == null ? 0 : s.fixtures.FindAll(f => IsSwitch(f) && f.buildingId == buildingId && CircuitOf(s, f) == f).Count;

    // Whether any of a building's circuits carries more than 80% of its breaker (lighting is a continuous load).
    public static bool OverContinuous(PowerState s, int buildingId) =>
        s?.fixtures != null && s.fixtures.Exists(f => IsSwitch(f) && f.buildingId == buildingId && CircuitOf(s, f) == f && CircuitWatts(s, f) > CircuitRules.BranchContinuousWatts);
    public static int TrippedIn(PowerState s, int buildingId) => s?.fixtures == null ? 0 : s.fixtures.FindAll(f => f != null && f.buildingId == buildingId && f.tripped).Count;

    // Flips a switch; returns whether its lights' circuit is now closed.
    public static bool Flip(PowerState s, LightFit sw)
    {
        sw.off = !sw.off;
        return Closed(s, sw);
    }

    // --- Wiring ---

    // Why two parts can't be wired together (null when they can).
    public static string Problem(PowerState s, LightFit a, LightFit b)
    {
        if (a == null || b == null || a == b)
            return Same;
        if (a.buildingId != b.buildingId)
            return OtherBuilding;
        bool sa = IsSwitch(a), sb = IsSwitch(b);
        if (!sa && !sb)
            return LightToLight;
        if (sa && sb)
        {
            if (a.Kind != LightRules.Kind.ThreeWay || b.Kind != LightRules.Kind.ThreeWay)
                return SwitchToSwitch;
            return a.link != 0 || b.link != 0 ? AlreadyPaired : null;
        }
        LightFit light = sa ? b : a;
        return light.link != 0 ? AlreadyWired : null;
    }

    // The cable two parts take: 14/3 between a 3-way pair, 14/2 otherwise.
    public static string CableFor(LightFit a, LightFit b) => IsSwitch(a) && IsSwitch(b) ? Cable3Id : Cable2Id;

    public static void Connect(PowerState s, LightFit a, LightFit b, int feet)
    {
        if (IsSwitch(a) && IsSwitch(b))
        {
            a.link = b.id;
            b.link = a.id;
            a.linkFeet = b.linkFeet = feet;
            return;
        }
        LightFit light = IsSwitch(a) ? b : a, sw = IsSwitch(a) ? a : b;
        light.link = sw.id;
        light.linkFeet = feet;
    }

    // Why a part can't be wired to its building's panel (null when it can).
    public static string PanelProblem(PowerState s, LightFit f, bool buildingHasPanel)
    {
        if (!IsSwitch(f))
            return LightToPanel;
        if (f.panelFeet > 0)
            return AlreadyOnPanel;
        if (Fed(s, f))
            return FedByPartner;   // one feed for a 3-way pair (review, 2026-12-28)
        return buildingHasPanel ? null : NoPanel;
    }

    public static void ConnectPanel(LightFit sw, int feet) => sw.panelFeet = Math.Max(1, feet);

    // Takes a part out and unhooks everything joined to it; returns the feet of 14/2 and 14/3 that come back (the removed part's own runs and, for a
    // switch, the runs of the lights wired to it; a 3-way pair's 14/3 once).
    public static (int feet2, int feet3) Remove(PowerState s, LightFit f)
    {
        if (s?.fixtures == null || f == null || !s.fixtures.Remove(f))
            return (0, 0);
        int feet2 = 0, feet3 = 0;
        if (!IsSwitch(f))
            return (f.link != 0 && IsSwitch(Find(s, f.link)) ? f.linkFeet : 0, 0);
        feet2 += f.panelFeet;
        LightFit partner = f.Kind == LightRules.Kind.ThreeWay ? Find(s, f.link) : null;
        if (partner != null && partner.Kind == LightRules.Kind.ThreeWay && partner.link == f.id)
        {
            feet3 += f.linkFeet;
            partner.link = 0;
            partner.linkFeet = 0;
        }
        foreach (LightFit light in s.fixtures)
            if (light != null && !IsSwitch(light) && light.link == f.id)
            {
                feet2 += light.linkFeet;
                light.link = 0;
                light.linkFeet = 0;
            }
        return (feet2, feet3);
    }
}
