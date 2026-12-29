using System;
using System.Collections.Generic;

// Buried utilities, part 1 (2026-12-27, docs/superpowers/specs/2026-12-27-buried-utilities-design.md; Mike): a building's power comes through one run of
// grey PVC conduit, laid in a dug trench from the Power Shed's main panel to a panel in that building (inside on a wall where there is room, a weatherproof
// one outside where there isn't; a Drilled Well's pump gets a fused disconnect on a post), live once the trench is filled. Pure and engine-free.
public static class UtilityRules
{
    public const string ConduitId = "pvc_conduit", SweepId = "conduit_sweep", PanelId = "load_center", OutdoorPanelId = "load_center_outdoor",
                        DisconnectId = "fused_disconnect";
    public static string WireId => PowerRules.CableId;   // the old Buried Cable, now Building Wire pulled through the conduit

    // Real 2026 prices (Home Depot, Walmart, Zoro, Elliott Electric, 2026): a 1 in x 10 ft gray Sch 40 PVC conduit stick about $12 (the 1-1/4 in is
    // $17.57); a 1 in Sch 40 90 about $3, a long sweep a little more; a 100 A 6-space main-lug load center $50 (flush) to $96 (surface, indoor),
    // $91 to $138 outdoor (NEMA 3R); a 30 A fused pullout disconnect, NEMA 3R, $29 to $45.
    public const long ConduitCents = 1200, SweepCents = 400, PanelCents = 9500, OutdoorPanelCents = 11000, DisconnectCents = 3500;
    public const float ConduitKg = 1.4f, SweepKg = 0.2f, PanelKg = 5f, OutdoorPanelKg = 6.5f, DisconnectKg = 1.3f;

    public const float EndReach = 3f;      // a trench's end within this of a building's walls joins it
    public const float RiseMetres = 1.6f;  // from the trench floor's level up the wall to the panel, at each end
    public const int StickFeet = 10;       // PVC conduit comes in 10 ft sticks
    const float FeetPerMetre = 3.28084f;
    const float PanelHeight = 1.5f, InsideBy = 0.15f, DisconnectOut = 0.8f, EdgeMargin = 0.3f;

    public struct RunParts
    {
        public int sticks, sweeps, wireFeet;
    }

    // The parts for a run along a trench this long and deep: conduit along the trench and down into it at each end (the sweeps carry it up), two sweeps,
    // and wire for the whole way from panel to panel.
    public static RunParts PartsFor(float trenchMetres, float depth)
    {
        float conduitFeet = (Math.Max(0f, trenchMetres) + 2f * depth) * FeetPerMetre;
        return new RunParts
        {
            sticks = (int)Math.Ceiling(conduitFeet / StickFeet - 1e-4),
            sweeps = 2,
            wireFeet = PowerRules.CableFeet(trenchMetres + 2f * (depth + RiseMetres)),
        };
    }

    // What the pack and the barns are short of for a run (null when there is enough).
    public static string Missing(RunParts need, int sticks, int sweeps, int wireFeet)
    {
        var parts = new List<string>();
        if (sticks < need.sticks)
            parts.Add($"{need.sticks - sticks} more PVC Conduit");
        if (sweeps < need.sweeps)
            parts.Add($"{need.sweeps - sweeps} more Conduit Sweep{(need.sweeps - sweeps == 1 ? "" : "s")}");
        if (wireFeet < need.wireFeet)
            parts.Add($"{need.wireFeet - wireFeet} ft more Building Wire");
        return parts.Count == 0 ? null : "needs " + string.Join(", ", parts);
    }

    public enum Mount { Indoor, Outdoor, Disconnect }

    // Where a panel may go: a well takes only the disconnect; a building with room inside takes either panel; any other only the outdoor one.
    public static Mount[] MountsFor(bool roomInside, bool isWell) =>
        isWell ? new[] { Mount.Disconnect } : roomInside ? new[] { Mount.Indoor, Mount.Outdoor } : new[] { Mount.Outdoor };

    public static string MountItem(Mount m) => m == Mount.Indoor ? PanelId : m == Mount.Outdoor ? OutdoorPanelId : DisconnectId;

    public static string MountName(Mount m) => m == Mount.Indoor ? "Electrical Panel (indoor)" : m == Mount.Outdoor ? "Electrical Panel (outdoor)" : "Fused Disconnect";

    // Where a panel sits on a building given as a box (centre, half sizes along its own x and z, yaw): on the face nearest the aim, at chest height, facing
    // out (outdoor) or in (indoor, just inside the face); a disconnect stands on its post a little out from the box toward the aim, facing it.
    public static (float x, float z, float height, float yaw) Spot(float cx, float cz, float halfX, float halfZ, float yaw, float aimX, float aimZ, Mount m)
    {
        (float lx, float lz) = ToLocal(cx, cz, yaw, aimX, aimZ);
        bool alongX = Math.Abs(lx) - halfX > Math.Abs(lz) - halfZ;
        float nx = 0f, nz = 0f, px, pz;
        if (alongX)
        {
            nx = lx >= 0f ? 1f : -1f;
            px = nx * halfX;
            pz = Clamp(lz, -Math.Max(0f, halfZ - EdgeMargin), Math.Max(0f, halfZ - EdgeMargin));
        }
        else
        {
            nz = lz >= 0f ? 1f : -1f;
            pz = nz * halfZ;
            px = Clamp(lx, -Math.Max(0f, halfX - EdgeMargin), Math.Max(0f, halfX - EdgeMargin));
        }
        float offset = m == Mount.Indoor ? -InsideBy : m == Mount.Disconnect ? DisconnectOut : 0f;
        px += nx * offset;
        pz += nz * offset;
        float faceYaw = (float)(Math.Atan2(nx, nz) * 180.0 / Math.PI);
        float localYaw = m == Mount.Indoor ? faceYaw + 180f : faceYaw;
        (float wx, float wz) = ToWorld(cx, cz, yaw, px, pz);
        return (wx, wz, m == Mount.Disconnect ? 1.2f : PanelHeight, Normalize(localYaw + yaw));
    }

    // Where a panel goes when the aim hits a building's wall (Playtest A, Mike 2026-12-27): right there, at chest height above the ground under it, facing
    // the way the wall faces (its normal, flattened). A face that looks away from the building's centre is outside (the outdoor panel); one that looks back
    // toward it is inside (the indoor panel).
    public static (float x, float y, float z, float yaw, Mount mount) WallSpot(float hitX, float hitZ, float groundY, float normalX, float normalZ,
                                                                             float centreX, float centreZ)
    {
        float yaw = Normalize((float)(Math.Atan2(normalX, normalZ) * 180.0 / Math.PI));
        bool outward = normalX * (hitX - centreX) + normalZ * (hitZ - centreZ) >= 0f;
        return (hitX, groundY + PanelHeight, hitZ, yaw, outward ? Mount.Outdoor : Mount.Indoor);
    }

    // How far a point is from a building's walls (0 inside), horizontally.
    public static float WallDistance(float cx, float cz, float halfX, float halfZ, float yaw, float x, float z)
    {
        (float lx, float lz) = ToLocal(cx, cz, yaw, x, z);
        float dx = Math.Max(0f, Math.Abs(lx) - halfX), dz = Math.Max(0f, Math.Abs(lz) - halfZ);
        return (float)Math.Sqrt(dx * dx + dz * dz);
    }

    // Auto-routed conduit trenches (2026-12-28, Claude's call): a routed trench ends this far out from the wall nearest its panel, inside EndReach and
    // clear of the 0.6 m a trench keeps from anything built.
    public const float TrenchEndOut = 1.2f;

    // Where a routed trench ends at a building: TrenchEndOut outside the wall nearest (towardX, towardZ), level with that point along the wall (kept
    // within the wall's length). For a building that is its panel; for the Power Shed, the other building.
    // slide moves it along that wall (review I2: a second trench beside the first), still kept within the wall's length.
    public static (float x, float z) TrenchEnd(float cx, float cz, float halfX, float halfZ, float yaw, float towardX, float towardZ, float slide = 0f)
    {
        (float lx, float lz) = ToLocal(cx, cz, yaw, towardX, towardZ);
        float px, pz;
        if (Math.Abs(lx) - halfX > Math.Abs(lz) - halfZ)
        {
            px = (lx >= 0f ? 1f : -1f) * (halfX + TrenchEndOut);
            pz = Clamp(Clamp(lz, -halfZ, halfZ) + slide, -halfZ, halfZ);
        }
        else
        {
            px = Clamp(Clamp(lx, -halfX, halfX) + slide, -halfX, halfX);
            pz = (lz >= 0f ? 1f : -1f) * (halfZ + TrenchEndOut);
        }
        return ToWorld(cx, cz, yaw, px, pz);
    }

    // --- Words ---

    public const string TrenchNotDug = "dig the whole trench first";
    public const string NoEnds = "this trench doesn't join the Power Shed or a building with power to another building";
    // Mike: power comes "from the Power Shed or from a building that already has power" (one that has its own run).
    public const string NoSource = "neither building has power yet - run power to one of them from the Power Shed first";
    public static string NoPanel(string name) => $"fit a panel at the {name} first";
    public static string AlreadyFed(string name) => $"the {name} has its run already";
    // Mike, after Playtest A: the conduit, both sweeps and the panels are in and connected before the wire is pulled.
    public const string Laid = "conduit and sweeps laid and connected - now pull the wire at either panel (E)";
    public const string ConduitFirst = "lay the conduit first";
    public const string AlreadyWired = "the wire is pulled already";
    public const string Wired = "wire pulled - fill the trench, then turn on the breaker at both panels";
    public static string Live(string name) => $"the {name} is powered";

    // --- The building's own frame (Unity's: yaw turns +z toward +x) ---

    static (float x, float z) ToLocal(float cx, float cz, float yaw, float x, float z)
    {
        double r = yaw * Math.PI / 180.0, c = Math.Cos(r), s = Math.Sin(r);
        float dx = x - cx, dz = z - cz;
        return ((float)(dx * c - dz * s), (float)(dx * s + dz * c));
    }

    static (float x, float z) ToWorld(float cx, float cz, float yaw, float lx, float lz)
    {
        double r = yaw * Math.PI / 180.0, c = Math.Cos(r), s = Math.Sin(r);
        return (cx + (float)(lx * c + lz * s), cz + (float)(-lx * s + lz * c));
    }

    static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

    static float Normalize(float deg)
    {
        deg %= 360f;
        if (deg < 0f)
            deg += 360f;
        return deg;
    }
}
