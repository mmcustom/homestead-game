using System;
using System.Collections.Generic;

// Trenches (2026-12-27, docs/superpowers/specs/2026-12-27-free-digging-and-trenches-design.md; Mike: they will carry the electric wire and the water and
// sewer pipes of later rounds). A trench is staked out as a line with bends, then dug a metre at a time with the Shovel, each stretch a crisp narrow cut
// in the ground (GroundCuts), its earth on the trench's spoil bank. Cable trenches are 0.6 m deep (buried cable), pipe trenches 1.0 m (below Southwest
// Ohio's frost line, about 0.8 m). Points are world (x, z); a stretch's local +Z runs along its leg from the trench's start toward its end, turned the way
// GroundCutRules turns a building. Pure and engine-free: the world is Earthworks'.
public static class TrenchRules
{
    public enum Kind { Cable, Pipe }

    public const float Width = 0.45f;
    public const int MaxBends = 8;
    public const float MinLeg = 1f;
    public const float MaxLength = 150f;   // 80 m until the auto-routed conduit trenches (2026-12-28), now the buried-utilities limit
    public const float MaxSlopeDegrees = 25f;
    public const float RampDegrees = 40f;       // the earth ramps at both ends, to walk in and out
    public const float RidgeHeight = 0.1f;      // the low ridge a filled stretch leaves
    public const float RidgeSettleDays = 20f;   // and how long it takes to settle flat
    public const float TreeClear = 1f;          // no leg within this of a trunk
    const float ApronReach = 0.67f;             // past the hole rects, a hole cell's farthest corner at any turn (as GroundCutRules' cell reach)
    const float MinLast = 0.5f;                 // a leg's last stretch is at least this; shorter is joined to the one before

    public const string NeedsEnds = "a trench needs a start and an end";
    public const string TooManyBends = "too many bends";
    public const string LegTooShort = "each stretch must be at least 1 m";
    public const string TooLong = "a trench can be at most 150 m";
    public const string CrossesItself = "the trench can't cross itself";
    // Where the staked line meets the world (Earthworks.TrenchLayoutProblem).
    public const string SomethingBuilt = "something built is in the way";
    public const string NearWater = "too near the water";
    public const string TooCloseToTree = "too close to a tree";
    public const string TooSteep = "too steep for a trench";
    public const string CrossesATrench = "it would cross another trench";
    public const string OnACut = "the ground there is already dug";
    public const float LineClear = 1.6f;        // free digging and other trenches keep this far from a trench's line (its dirt apron's reach)

    public static float Depth(Kind kind) => kind == Kind.Pipe ? 1.0f : 0.6f;
    public static int Blows(Kind kind) => kind == Kind.Pipe ? 10 : 6;
    public static int DirtPerMetre(Kind kind) => kind == Kind.Pipe ? 5 : 3;

    public static float Length(IReadOnlyList<(float x, float z)> points)
    {
        float total = 0f;
        for (int i = 1; i < points.Count; i++)
            total += Distance(points[i - 1], points[i]);
        return total;
    }

    static float Distance((float x, float z) a, (float x, float z) b)
    {
        float dx = b.x - a.x, dz = b.z - a.z;
        return (float)Math.Sqrt(dx * dx + dz * dz);
    }

    // What is wrong with a staked line (null when it may be laid out): ends, bends, each leg's length, the whole length, crossing itself.
    public static string LayoutProblem(IReadOnlyList<(float x, float z)> points)
    {
        if (points == null || points.Count < 2)
            return NeedsEnds;
        if (points.Count - 2 > MaxBends)
            return TooManyBends;
        for (int i = 1; i < points.Count; i++)
            if (Distance(points[i - 1], points[i]) < MinLeg - 1e-4f)
                return LegTooShort;
        if (Length(points) > MaxLength + 1e-4f)
            return TooLong;
        for (int i = 1; i < points.Count; i++)
            for (int j = i + 2; j < points.Count; j++)
                if (Cross(points[i - 1], points[i], points[j - 1], points[j]))
                    return CrossesItself;
        return null;
    }

    static bool Cross((float x, float z) a, (float x, float z) b, (float x, float z) c, (float x, float z) d)
    {
        float d1 = Side(c, d, a), d2 = Side(c, d, b), d3 = Side(a, b, c), d4 = Side(a, b, d);
        return ((d1 > 0f && d2 < 0f) || (d1 < 0f && d2 > 0f)) && ((d3 > 0f && d4 < 0f) || (d3 < 0f && d4 > 0f));
    }

    static float Side((float x, float z) p, (float x, float z) q, (float x, float z) r) => (q.x - p.x) * (r.z - p.z) - (q.z - p.z) * (r.x - p.x);

    // One stretch of a trench: its leg, its middle (world x, z), its turn (degrees, local +Z along the leg toward the end), its length, and whether it is
    // the trench's first (its -Z end is the trench's start) or last (its +Z end is the trench's end).
    public struct Stretch
    {
        public int leg;
        public float cx, cz, yaw, length;
        public bool startEnd, finishEnd;
    }

    // The trench cut into stretches: every leg into whole metres, its last stretch keeping the remainder (or taking it on when under half a metre).
    public static List<Stretch> Stretches(IReadOnlyList<(float x, float z)> points)
    {
        var list = new List<Stretch>();
        if (points == null || points.Count < 2)
            return list;
        for (int leg = 1; leg < points.Count; leg++)
        {
            (float x, float z) a = points[leg - 1], b = points[leg];
            float length = Distance(a, b);
            if (length <= 1e-4f)
                continue;
            float ux = (b.x - a.x) / length, uz = (b.z - a.z) / length;
            float yaw = (float)(Math.Atan2(ux, uz) * 180.0 / Math.PI);
            if (yaw < 0f)
                yaw += 360f;
            int whole = (int)Math.Floor(length + 1e-4f);
            float rest = length - whole;
            var sizes = new List<float>();
            for (int i = 0; i < whole; i++)
                sizes.Add(1f);
            if (rest >= MinLast - 1e-4f || sizes.Count == 0)
                sizes.Add(rest);
            else if (rest > 1e-4f)
                sizes[sizes.Count - 1] += rest;
            float along = 0f;
            foreach (float size in sizes)
            {
                float mid = along + size / 2f;
                list.Add(new Stretch { leg = leg - 1, cx = a.x + ux * mid, cz = a.z + uz * mid, yaw = yaw, length = size });
                along += size;
            }
        }
        if (list.Count > 0)
        {
            Stretch first = list[0];
            first.startEnd = true;
            list[0] = first;
            Stretch last = list[list.Count - 1];
            last.finishEnd = true;
            list[list.Count - 1] = last;
        }
        return list;
    }

    // The trench itself, in the stretch's own space.
    public static CutRect Dug(Stretch s) => new CutRect(-Width / 2f, Width / 2f, -s.length / 2f, s.length / 2f);

    // The dug rect grown by the margin: each hole cell whose centre lies in it is opened.
    public static CutRect[] HoleRects(Stretch s)
    {
        CutRect d = Dug(s);
        float m = GroundCutRules.Margin;
        return new[] { new CutRect(d.minX - m, d.maxX + m, d.minZ - m, d.maxZ + m) };
    }

    // The dirt apron: the holes grown by a cell's reach, so the hole's jagged edge is always under it.
    public static CutRect Apron(Stretch s)
    {
        CutRect h = HoleRects(s)[0];
        return new CutRect(h.minX - ApronReach, h.maxX + ApronReach, h.minZ - ApronReach, h.maxZ + ApronReach);
    }

    // The apron less the trench, as strips (for GroundSkirt.Ring). Between open neighbours on the same leg only the two sides, each the stretch's own
    // length, so neighbours' aprons meet without overlapping; an end with no open neighbour (or at a bend) gets the apron's full reach and an end strip.
    public static CutRect[] RingStrips(Stretch s, bool openBefore, bool openAfter)
    {
        CutRect d = Dug(s), a = Apron(s);
        float zLo = openBefore ? d.minZ : a.minZ, zHi = openAfter ? d.maxZ : a.maxZ;
        var strips = new List<CutRect>
        {
            new CutRect(a.minX, d.minX, zLo, zHi),
            new CutRect(d.maxX, a.maxX, zLo, zHi),
        };
        if (!openBefore)
            strips.Add(new CutRect(d.minX, d.maxX, a.minZ, d.minZ));
        if (!openAfter)
            strips.Add(new CutRect(d.minX, d.maxX, d.maxZ, a.maxZ));
        return strips.ToArray();
    }

    // The floor's height (metres below the ground, so 0 or less) at localZ along a stretch: the trench's depth, rising at RampDegrees to the ground at
    // the trench's start and end.
    public static float FloorY(Stretch s, Kind kind, float localZ)
    {
        float depth = Depth(kind);
        float slope = (float)Math.Tan(RampDegrees * Math.PI / 180.0);
        if (s.finishEnd)
            depth = Math.Min(depth, Math.Max(0f, s.length / 2f - localZ) * slope);
        if (s.startEnd)
            depth = Math.Min(depth, Math.Max(0f, localZ + s.length / 2f) * slope);
        return -depth;
    }

    // The Dirt a dug stretch gives: its kind's Dirt a metre, for its length, rounded.
    public static int DirtFor(Stretch s, Kind kind) => (int)Math.Round(DirtPerMetre(kind) * s.length, MidpointRounding.AwayFromZero);

    // Whether the dirtSoFar-th Dirt out of a trench comes with a Stone (one in about eight, as open ground).
    public static bool StoneFor(int dirtSoFar, int seed) => DirtRules.StoneWith(dirtSoFar, seed);
}
