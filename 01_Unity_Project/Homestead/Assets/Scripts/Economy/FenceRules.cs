using System;
using System.Collections.Generic;

// Garden fences and the deer and rabbits they keep out (Gardening_Basics.md section 6; slice GB4a, Mike's answers 2026-11-25 in 9d). Pure and engine-free so edit-mode
// tests cover it: positions come in as plain x and z (metres, on the ground plane) and yaw in degrees, as Unity's.
//
// A fence is built panel by panel, each a placed structure: a Wattle Fence panel (Sticks and Branches woven between stakes, waist high: keeps rabbits out, deer jump
// it), a Deer Fence panel (a Log for posts and a roll of Wire Mesh from the Trading Post, about 7 ft: keeps both out) and a Gate (a Lumber frame as tall as the deer
// fence, swinging open as the player walks into it). A new panel snaps to the free end of a panel already standing, and the panel that closes a ring is cut to fit
// the gap. A bed is protected only once a ring round it is closed: its fence is the panels left once every dangling one is pruned away, and the bed is inside if a
// line from it crosses them an odd number of times. A ring of deer fence and gates keeps deer and rabbits out; any wattle panel in it lets deer jump in.
//
// Raids (light nibbling, Mike): at dawn and at dusk each open bed with a crop a rabbit or a deer eats may be visited, and a visit nibbles a share of the crop
// (cropDamage). Worked out by the hour while the player is away or asleep; GB4b will show the raiders when the player is near.
public static class FenceRules
{
    // SplitRail (Fence_Layout_and_Supply.md, Mike 2026-12-07): Logs split into rails, about waist high; it marks a boundary and keeps nothing out. Appended.
    public enum Type { Wattle, Deer, Gate, SplitRail }

    // --- Sizes (metres) ---

    public const float PanelLength = 2.4f;   // 8 ft between posts
    public const float GateLength = 2.4f;    // as wide as a section (Mike, 2026-11-26), so it fits any gap a section would
    public const float MinLength = 0.3f;     // the shortest a panel may be cut to close a ring
    public const float JoinMetres = 0.25f;   // panel ends this close are joined
    public const float SnapMetres = 1.6f;    // a new panel snaps to a free end this close to where the player aims
    public const float CloseMetres = 0.8f;   // and its far end snaps onto another free end this close, cut to fit
    public const float WattleHeight = 1.0f;
    public const float DeerHeight = 2.1f;
    public const float SplitRailHeight = 1.2f;

    public static float FullLength(Type type) => type == Type.Gate ? GateLength : PanelLength;
    public static float Height(Type type) => type == Type.Wattle ? WattleHeight : type == Type.SplitRail ? SplitRailHeight : DeerHeight;

    // A Gate is as tall as the fence it stands in (Mike, 2026-11-26): deer fence beside it makes it deer-fence height, so a deer-fence ring stays deer-proof;
    // wattle only, wattle height (that ring lets deer in anyway, by its wattle); split rail only, split rail height; on its own, deer-fence height.
    public static float GateHeight(bool besideDeer, bool besideWattle) => GateHeight(besideDeer, besideWattle, false);
    public static float GateHeight(bool besideDeer, bool besideWattle, bool besideSplit) =>
        besideDeer || (!besideWattle && !besideSplit) ? DeerHeight : besideWattle ? WattleHeight : SplitRailHeight;
    public static bool DeerProof(Type type) => type == Type.Deer || type == Type.Gate;

    // Hammer blows to build a laid-out section or gate (Fence_Layout_and_Supply.md).
    public const int SectionBlows = 6, GateBlows = 8;

    // A pile's length: saved in its jobHours, which a fence has no other use for; 0 (a panel from before it was cut) is the full length.
    public static float LengthOf(Type type, float saved) => saved > 0f ? saved : FullLength(type);

    // --- Costs ---

    public const string SticksId = "sticks";
    public const string BranchesId = "branches";
    public const string LogsId = "logs";
    public const string LumberId = "lumber";
    public const string CordageId = "cordage";
    public const string WireMeshId = "wire_mesh";
    public const long WireMeshStoreCents = 1500;   // a 7 ft by 8 ft roll of welded wire fencing, one panel's worth

    public const int WattleSticks = 4, WattleBranches = 6;
    public const int DeerLogs = 1, DeerWire = 1;
    public const int GateLumber = 2, GateCordage = 1;
    public const int SplitRailLogs = 2;                      // Logs split into rails (Mike may change it)
    public const int SplitGateLogs = 2, SplitGateCordage = 1;

    public struct Cost
    {
        public string itemId;
        public int count;
        public Cost(string itemId, int count) { this.itemId = itemId; this.count = count; }
    }

    // What a section or gate costs; a Gate is made of what its line is (split rail: Logs; otherwise Lumber).
    public static Cost[] CostOf(Type type, Type line)
    {
        switch (type)
        {
            case Type.Wattle: return new[] { new Cost(SticksId, WattleSticks), new Cost(BranchesId, WattleBranches) };
            case Type.Deer: return new[] { new Cost(LogsId, DeerLogs), new Cost(WireMeshId, DeerWire) };
            case Type.SplitRail: return new[] { new Cost(LogsId, SplitRailLogs) };
            default:
                return line == Type.SplitRail ? new[] { new Cost(LogsId, SplitGateLogs), new Cost(CordageId, SplitGateCordage) }
                                              : new[] { new Cost(LumberId, GateLumber), new Cost(CordageId, GateCordage) };
        }
    }

    // --- Supply (Fence_Layout_and_Supply.md): a section draws from the pack, then Fence Supply piles, then Pole Barns within BarnRules.FeedRadius ---

    public static readonly string[] SupplyItems = { SticksId, BranchesId, LogsId, LumberId, CordageId, WireMeshId };

    // How many to take from each source, in order [pack, supplies..., barns...]; they add up to less than want when there isn't enough.
    public static int[] SupplyTake(int want, int pack, IList<int> supplies, IList<int> barns)
    {
        var have = new List<int> { pack };
        have.AddRange(supplies);
        have.AddRange(barns);
        return BarnRules.Allocate(want, have);
    }

    // --- Geometry ---

    public struct Point
    {
        public float x, z;
        public Point(float x, float z) { this.x = x; this.z = z; }
        public static float Distance(Point a, Point b) => (float)Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z));
    }

    public struct Segment
    {
        public Point a, b;
        public Type type;
    }

    // The direction a panel runs for a yaw (its local +X): yaw 0 runs along +X, yaw 90 along -Z, as Unity's rotation does.
    public static Point Direction(float yaw)
    {
        double r = yaw * Math.PI / 180.0;
        return new Point((float)Math.Cos(r), (float)-Math.Sin(r));
    }

    // The yaw for a panel running from a to b.
    public static float YawOf(Point a, Point b) => (float)(Math.Atan2(-(b.z - a.z), b.x - a.x) * 180.0 / Math.PI);

    public static Segment SegmentOf(float x, float z, float yaw, float length, Type type)
    {
        Point d = Direction(yaw);
        float h = length / 2f;
        return new Segment { a = new Point(x - d.x * h, z - d.z * h), b = new Point(x + d.x * h, z + d.z * h), type = type };
    }

    public static float DistanceToSegment(Point p, Segment s)
    {
        float dx = s.b.x - s.a.x, dz = s.b.z - s.a.z;
        float len2 = dx * dx + dz * dz;
        float t = len2 <= 0f ? 0f : Math.Max(0f, Math.Min(1f, ((p.x - s.a.x) * dx + (p.z - s.a.z) * dz) / len2));
        return Point.Distance(p, new Point(s.a.x + t * dx, s.a.z + t * dz));
    }

    // Ends of the standing panels with no other panel end joined to them: where a new panel can start.
    public static List<Point> FreeEnds(IList<Segment> segments)
    {
        var ends = new List<Point>();
        for (int i = 0; i < segments.Count; i++)
            foreach (Point end in new[] { segments[i].a, segments[i].b })
                if (Joins(segments, i, end) == 0)
                    ends.Add(end);
        return ends;
    }

    // How many other panels have an end at this one's end.
    static int Joins(IList<Segment> segments, int self, Point end)
    {
        int n = 0;
        for (int j = 0; j < segments.Count; j++)
            if (j != self && (Point.Distance(segments[j].a, end) <= JoinMetres || Point.Distance(segments[j].b, end) <= JoinMetres))
                n++;
        return n;
    }

    // Where a new panel goes for an aim point: from the free end nearest the aim (within SnapMetres) toward the aim, its full length, unless another free end lies within
    // CloseMetres of that line, when it runs to that end instead, cut to fit (MinLength up to a little over full). With no free end near, it stands on its own,
    // centred on the aim and turned by freeYaw (the mouse wheel). Returns whether it snapped.
    public struct Placement
    {
        public float x, z, yaw, length;
        public bool snapped, closes;
    }

    // --- Structure walls (Mike, 2026-12-23) ---

    // A spot on a structure's wall near the aim, found by the placement code: the point on the wall (at a corner when one is near) and the way out
    // from the wall, flat on the ground.
    public struct WallSnap
    {
        public Point point, outward;
    }

    public const float CornerSnapMetres = 0.5f; // a wall spot this close to a corner of the structure moves onto the corner

    // The corner nearest a spot on a wall, when one is within CornerSnapMetres; otherwise the spot itself.
    public static Point SnapToCorner(Point onWall, IList<Point> corners)
    {
        Point best = onWall;
        float bestDistance = CornerSnapMetres;
        foreach (Point c in corners)
        {
            float d = Point.Distance(c, onWall);
            if (d <= bestDistance)
            {
                bestDistance = d;
                best = c;
            }
        }
        return best;
    }

    public static Placement Place(IList<Segment> standing, Point aim, Type type, float freeYaw) => Place(standing, aim, type, freeYaw, null);

    // As above, and with a structure's wall near the aim (and no fence end nearer) the panel starts on the wall and runs out from it: toward the aim
    // when the aim is off to the side (at a corner), straight out otherwise.
    public static Placement Place(IList<Segment> standing, Point aim, Type type, float freeYaw, WallSnap? wall)
    {
        float full = FullLength(type);
        List<Point> free = FreeEnds(standing);
        int start = -1;
        float best = SnapMetres;
        for (int i = 0; i < free.Count; i++)
        {
            float d = Point.Distance(free[i], aim);
            if (d <= best)
            {
                best = d;
                start = i;
            }
        }
        bool fromWall = wall.HasValue && Point.Distance(wall.Value.point, aim) <= best;
        if (start < 0 && !fromWall)
            return new Placement { x = aim.x, z = aim.z, yaw = freeYaw, length = full };

        Point a = fromWall ? wall.Value.point : free[start];
        float dx = aim.x - a.x, dz = aim.z - a.z;
        float len = (float)Math.Sqrt(dx * dx + dz * dz);
        Point dir;
        if (fromWall)
        {
            Point o = wall.Value.outward;
            bool aside = len > 0.3f && (dx * o.x + dz * o.z) / len < 0.95f && (dx * o.x + dz * o.z) > 0f;
            dir = aside ? new Point(dx / len, dz / len) : o;
            start = -1; // every fence end may be the one it closes on
        }
        else
            // Aiming right at the end: carry on the way its own panel runs.
            dir = len > 0.05f ? new Point(dx / len, dz / len) : AwayFrom(standing, a);
        var b = new Point(a.x + dir.x * full, a.z + dir.z * full);
        // Another free end lying along the way (within CloseMetres of the full panel's line) is where it stops: the panel is cut to reach it and closes the gap.
        var line = new Segment { a = a, b = b };
        bool closes = false;
        float bestClose = CloseMetres;
        Point end = b;
        for (int i = 0; i < free.Count; i++)
        {
            if (i == start)
                continue;
            float gap = Point.Distance(a, free[i]);
            float d = DistanceToSegment(free[i], line);
            if (d <= bestClose && gap >= MinLength && gap <= full + CloseMetres)
            {
                bestClose = d;
                end = free[i];
                closes = true;
            }
        }
        b = end;
        float length = Point.Distance(a, b);
        return new Placement { x = (a.x + b.x) / 2f, z = (a.z + b.z) / 2f, yaw = YawOf(a, b), length = length, snapped = true, closes = closes };
    }

    // The way the panel ending at this free end runs, carried on past it.
    static Point AwayFrom(IList<Segment> standing, Point end)
    {
        foreach (Segment s in standing)
        {
            Point other = Point.Distance(s.a, end) <= JoinMetres ? s.b : Point.Distance(s.b, end) <= JoinMetres ? s.a : new Point(float.NaN, 0f);
            if (float.IsNaN(other.x))
                continue;
            float dx = end.x - other.x, dz = end.z - other.z, len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len > 0.01f)
                return new Point(dx / len, dz / len);
        }
        return new Point(1f, 0f);
    }

    // --- Laying out a line (Fence_Layout_and_Supply.md) ---

    // The sections one click adds to a line being laid out, from its last end toward the aim. With a free end of the fence standing (or the line's own
    // start) within SnapMetres of the aim, the run goes to it and closes: one section stretched or shrunk to fit when the gap is at most a section plus
    // CloseMetres, otherwise full sections first and the last one fitted. Gaps under MinLength are not closed. With nothing to close on, one full section
    // toward the aim (or on the way the line runs, with the aim on its end).
    public static List<Placement> Run(Point from, Point aim, IList<Segment> standing, Point? lineStart, Type type) =>
        Run(from, aim, standing, lineStart, type, null);

    // As above, with a structure's wall near the aim as one more place to close on: the line ends on the wall.
    public static List<Placement> Run(Point from, Point aim, IList<Segment> standing, Point? lineStart, Type type, WallSnap? wall)
    {
        float full = FullLength(type);
        var targets = new List<Point>(FreeEnds(standing));
        if (lineStart.HasValue)
            targets.Add(lineStart.Value);
        if (wall.HasValue)
            targets.Add(wall.Value.point);
        bool haveTarget = false;
        Point target = default;
        float best = SnapMetres;
        foreach (Point t in targets)
        {
            if (Point.Distance(t, from) <= JoinMetres)
                continue;
            float d = Point.Distance(t, aim);
            if (d <= best)
            {
                best = d;
                target = t;
                haveTarget = true;
            }
        }
        if (haveTarget && Point.Distance(from, target) < MinLength)
            haveTarget = false;

        var run = new List<Placement>();
        if (!haveTarget)
        {
            float dx = aim.x - from.x, dz = aim.z - from.z, len = (float)Math.Sqrt(dx * dx + dz * dz);
            Point dir = len > 0.05f ? new Point(dx / len, dz / len) : AwayFrom(standing, from);
            run.Add(Between(from, new Point(from.x + dir.x * full, from.z + dir.z * full), false));
            return run;
        }

        float gap = Point.Distance(from, target);
        var along = new Point((target.x - from.x) / gap, (target.z - from.z) / gap);
        int fulls = gap <= full + CloseMetres ? 0 : (int)Math.Ceiling((gap - full - CloseMetres) / full);
        Point a = from;
        for (int i = 0; i < fulls; i++)
        {
            var b = new Point(a.x + along.x * full, a.z + along.z * full);
            run.Add(Between(a, b, false));
            a = b;
        }
        run.Add(Between(a, target, true));
        return run;
    }

    static Placement Between(Point a, Point b, bool closes) =>
        new Placement { x = (a.x + b.x) / 2f, z = (a.z + b.z) / 2f, yaw = YawOf(a, b), length = Point.Distance(a, b), snapped = true, closes = closes };

    // --- Closed rings ---

    // The panels left once every dangling one (with an end joined to nothing) is taken away, again and again until none is: the rings and what joins them.
    public static List<Segment> Rings(IList<Segment> segments)
    {
        var left = new List<Segment>(segments);
        bool pruned = true;
        while (pruned)
        {
            pruned = false;
            for (int i = left.Count - 1; i >= 0; i--)
            {
                if (Joins(left, i, left[i].a) == 0 || Joins(left, i, left[i].b) == 0)
                {
                    left.RemoveAt(i);
                    pruned = true;
                }
            }
        }
        return left;
    }

    // Whether a point is inside the rings: a line from it (slightly skewed, so it never runs along a panel or through a post) crosses them an odd number of times.
    public static bool Inside(IList<Segment> rings, Point p)
    {
        const float dirX = 1f, dirZ = 0.01371f;
        int crossings = 0;
        foreach (Segment s in rings)
        {
            // Solve p + t*dir = a + u*(b - a), t > 0, 0 <= u < 1.
            float ex = s.b.x - s.a.x, ez = s.b.z - s.a.z;
            float det = dirX * (-ez) - dirZ * (-ex);
            if (Math.Abs(det) < 1e-9f)
                continue;
            float rx = s.a.x - p.x, rz = s.a.z - p.z;
            float t = (rx * (-ez) - rz * (-ex)) / det;
            float u = (dirX * rz - dirZ * rx) / det;
            if (t > 0f && u >= 0f && u < 1f)
                crossings++;
        }
        return crossings % 2 == 1;
    }

    public struct Protection
    {
        public bool rabbits, deer;   // kept out
    }

    // What the fences standing keep out at a bed: rabbits inside any closed ring; deer only inside a ring of deer fence and gates.
    // A split rail section is a gap to both (Fence_Layout_and_Supply.md), so it is left out of both rings.
    public static Protection ProtectionAt(IList<Segment> fences, Point bed)
    {
        var deerOnly = new List<Segment>();
        var tight = new List<Segment>();
        foreach (Segment s in fences)
        {
            if (DeerProof(s.type))
                deerOnly.Add(s);
            if (s.type != Type.SplitRail)
                tight.Add(s);
        }
        return new Protection { rabbits = Inside(Rings(tight), bed), deer = Inside(Rings(deerOnly), bed) };
    }

    // --- Walking past fences (free range, playtest 2026-12-23) ---

    // Whether a straight walk from one point to another goes through any of these fence segments (touching an end doesn't count).
    public static bool PathCrosses(List<Segment> fences, Point from, Point to)
    {
        if (fences == null)
            return false;
        foreach (Segment s in fences)
            if (Cross(from, to, s.a, s.b))
                return true;
        return false;
    }

    // A pen's gate (free-range goats, FR2): a Gate segment with the pen on one side and the yard on the other. inside and outside are points
    // a step either side of its middle. When a pen has more than one, the first found is used.
    public const float GateStepMetres = 0.8f;
    public static bool PenGate(List<Segment> fences, Func<Point, bool> inPen, out Point inside, out Point outside)
    {
        inside = outside = default;
        if (fences == null || inPen == null)
            return false;
        foreach (Segment s in fences)
        {
            if (s.type != Type.Gate)
                continue;
            float dx = s.b.x - s.a.x, dz = s.b.z - s.a.z, len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len < 0.01f)
                continue;
            var mid = new Point((s.a.x + s.b.x) / 2f, (s.a.z + s.b.z) / 2f);
            float nx = -dz / len * GateStepMetres, nz = dx / len * GateStepMetres;
            var one = new Point(mid.x + nx, mid.z + nz);
            var two = new Point(mid.x - nx, mid.z - nz);
            bool oneIn = inPen(one), twoIn = inPen(two);
            if (oneIn == twoIn)
                continue;
            inside = oneIn ? one : two;
            outside = oneIn ? two : one;
            return true;
        }
        return false;
    }

    // Two segments cross when each one's ends lie on opposite sides of the other (strictly: touching or running alongside doesn't count).
    static bool Cross(Point p1, Point p2, Point q1, Point q2)
    {
        double d1 = Side(q1, q2, p1), d2 = Side(q1, q2, p2), d3 = Side(p1, p2, q1), d4 = Side(p1, p2, q2);
        return (d1 > 0 && d2 < 0 || d1 < 0 && d2 > 0) && (d3 > 0 && d4 < 0 || d3 < 0 && d4 > 0);
    }

    static double Side(Point a, Point b, Point p) => (double)(b.x - a.x) * (p.z - a.z) - (double)(b.z - a.z) * (p.x - a.x);

    // --- Rings closed on structure walls (Mike, 2026-12-23) ---

    // A structure's footprint on the ground: its four corners in order round it.
    public struct Wall
    {
        public Point a, b, c, d;
    }

    public const float WallTouchMetres = 0.3f; // a fence end this close to a footprint (or inside it) is up against that structure

    // As above, with structures' walls standing in for fence: the free fence ends up against the same structure are joined across it, in pairs, nearest
    // first, so a fence run from a wall round to the same wall (or between two buildings) closes a ring. A wall keeps deer out too, so the joins count in
    // both rings; each ring is joined from its own fence, so a wattle end is never joined into the deer ring.
    public static Protection ProtectionAt(IList<Segment> fences, Point bed, IList<Wall> walls)
    {
        if (walls == null || walls.Count == 0)
            return ProtectionAt(fences, bed);
        var deerOnly = new List<Segment>();
        var tight = new List<Segment>();
        foreach (Segment s in fences)
        {
            if (DeerProof(s.type))
                deerOnly.Add(s);
            if (s.type != Type.SplitRail)
                tight.Add(s);
        }
        return new Protection { rabbits = Inside(Rings(WithWalls(tight, walls)), bed), deer = Inside(Rings(WithWalls(deerOnly, walls)), bed) };
    }

    // The fence with a join added across each structure between pairs of its free ends that are up against it.
    public static List<Segment> WithWalls(IList<Segment> fences, IList<Wall> walls)
    {
        var all = new List<Segment>(fences);
        List<Point> free = FreeEnds(fences);
        foreach (Wall wall in walls)
        {
            var touching = new List<Point>();
            foreach (Point end in free)
                if (Touches(wall, end))
                    touching.Add(end);
            // Nearest pairs first: two gardens on two sides of a barn each join their own ends.
            while (touching.Count >= 2)
            {
                int bi = 0, bj = 1;
                float best = float.MaxValue;
                for (int i = 0; i < touching.Count; i++)
                    for (int j = i + 1; j < touching.Count; j++)
                    {
                        float d = Point.Distance(touching[i], touching[j]);
                        if (d < best)
                        {
                            best = d;
                            bi = i;
                            bj = j;
                        }
                    }
                all.Add(new Segment { a = touching[bi], b = touching[bj], type = Type.Deer });
                touching.RemoveAt(bj);
                touching.RemoveAt(bi);
            }
        }
        return all;
    }

    // Whether a point is inside a footprint or within WallTouchMetres of its edge.
    public static bool Touches(Wall wall, Point p)
    {
        Point[] c = { wall.a, wall.b, wall.c, wall.d };
        var edges = new List<Segment>();
        for (int i = 0; i < 4; i++)
        {
            var edge = new Segment { a = c[i], b = c[(i + 1) % 4] };
            if (DistanceToSegment(p, edge) <= WallTouchMetres)
                return true;
            edges.Add(edge);
        }
        return Inside(edges, p);
    }

    // --- Raids (light nibbling) ---

    public const int DawnHour = 6, DuskHour = 19;
    public const float RabbitChance = 0.02f;   // each open bed with a crop a rabbit eats, at dawn and at dusk
    public const float DeerChance = 0.008f;    // the same for a deer
    public const float RabbitBite = 0.05f;     // a twentieth of the square
    public const float DeerBite = 0.10f;       // a tenth

    // What they eat (Gardening_Basics.md 6): rabbits the greens and young plants, deer almost everything but potatoes and squash.
    public static bool RabbitEats(string cropId, bool young) =>
        young || cropId == "lettuce" || cropId == "kale" || cropId == "beans" || cropId == "carrots";

    public static bool DeerEats(string cropId) =>
        cropId == "beans" || cropId == "field_corn" || cropId == "sweet_corn" || cropId == "tomatoes" || cropId == "kale" || cropId == "lettuce" || cropId == "carrots";

    public static bool IsRaidHour(int hour) => hour == DawnHour || hour == DuskHour;

    // The banner after a raid hour: "Rabbits nibbled 2 garden beds at dawn - a fence keeps them out".
    public static string RaidBanner(int rabbitBeds, int deerBeds, bool dawn)
    {
        string when = dawn ? "at dawn" : "at dusk";
        if (rabbitBeds > 0 && deerBeds > 0)
            return $"Deer and rabbits got into the garden {when}: {deerBeds + rabbitBeds} beds nibbled - a deer fence keeps both out";
        if (deerBeds > 0)
            return deerBeds == 1 ? $"A deer browsed a garden bed {when} - a deer fence (7 ft) keeps them out" : $"Deer browsed {deerBeds} garden beds {when} - a deer fence (7 ft) keeps them out";
        return rabbitBeds == 1 ? $"A rabbit nibbled a garden bed {when} - a fence keeps them out" : $"Rabbits nibbled {rabbitBeds} garden beds {when} - a fence keeps them out";
    }

    // --- Raiders you can see (slice GB4b) ---
    // When a raid comes to a bed within VisibleRange of the player, awake, a real deer or rabbit is sent instead: it appears out of sight RaiderSpawnMin to
    // RaiderSpawnMax from the bed, walks to it, and eats for its EatSeconds before its bite is taken. Startled on the way or while eating (the animal's own
    // senses: come close, or shoot), it bolts and the crop is spared. It can be hunted like any other. Too far, asleep, or no spot to come from: the raid is
    // worked out by the hour as before.

    public const float VisibleRange = 90f;
    public const float RaiderSpawnMin = 35f, RaiderSpawnMax = 60f;
    public const float RaiderMinFromPlayer = 25f;
    public const float RaiderTimeoutSeconds = 180f;   // a raider that cannot reach the bed in this long gives up

    public static float EatSeconds(string speciesId) => speciesId == "deer" ? 20f : 15f;

    // How close to the bed's middle it stands to eat: a deer reaches in from the edge, a rabbit sits on the bed.
    public static float EatReach(string speciesId) => speciesId == "deer" ? 1.0f : speciesId == "fox" ? 1.6f : 0.4f; // a fox at a chicken coop digs in at the run's side (L1c)

    public static float Bite(string speciesId) => speciesId == "deer" ? DeerBite : RabbitBite;

    public static bool Eats(string speciesId, string cropId, bool young) => speciesId == "deer" ? DeerEats(cropId) : RabbitEats(cropId, young);

    // Whether a bed's raider can be one you see: you are near and awake.
    public static bool Visible(float metresToPlayer, bool asleep) => !asleep && metresToPlayer <= VisibleRange;

    public static string EatingBanner(string animal, string crop) => $"A {animal.ToLowerInvariant()} is eating your {crop} - chase it off!";

    public static string AteBanner(string animal, string crop) => $"The {animal.ToLowerInvariant()} ate some of your {crop} - a fence keeps them out";

    // The bed's fence, for its second line.
    public static string ProtectionText(Protection p) =>
        p.deer ? "fenced against deer and rabbits" : p.rabbits ? "fenced against rabbits (deer jump wattle)" : "not fenced - deer and rabbits can get at it";

    // --- Words ---

    public static string Name(Type type) => type == Type.Wattle ? "Wattle Fence" : type == Type.Deer ? "Deer Fence" : type == Type.SplitRail ? "Split Rail Fence" : "Gate";

    public static string Header(Type type, float length) =>
        type == Type.Gate ? "Gate - walk into it to open it; it shuts behind you"
        : type == Type.Wattle ? $"Wattle Fence ({length:0.0} m) - keeps rabbits out; deer jump it"
        : type == Type.SplitRail ? $"Split Rail Fence ({length:0.0} m) - marks a boundary; keeps nothing out"
        : $"Deer Fence ({length:0.0} m) - keeps deer and rabbits out";

    public static string DismantlePrompt(Type type) => $"Take the {Name(type)} down  (half the materials back, rounded down)";

    public const string SnapNote = "joined to the fence";
    public const string CloseNote = "closes the ring - cut to fit";

    // How a fence goes up (Fence_Layout_and_Supply.md, Mike 2026-12-07): the whole line is laid out first, free, then each section is built with the Hammer.
    public const string LayoutHelp =
        "Lay out the whole line: each click adds a section, and near the start or another fence end the last one stretches or shrinks to close it (G makes the next one a gate, " +
        "right click takes the last one back, Enter stops the line). Then bring the materials to a Fence Supply (or a Pole Barn) within 50 m and hold click on each section with the Hammer. " +
        "E on a laid-out section swaps it for a gate.";

    public static readonly string WattleHelp =
        $"8 ft sections of woven fence, waist high: {WattleSticks} Sticks for stakes and {WattleBranches} Branches woven between them each. It keeps rabbits out of a garden, but deer jump it. " + LayoutHelp;

    public static readonly string DeerHelp =
        $"8 ft sections of 7 ft deer fence: {DeerLogs} Log for the posts and {DeerWire} roll of Wire Mesh (Trading Post) each. It keeps deer and rabbits out; a ring with any wattle or split rail in it lets them in. " + LayoutHelp;

    public static readonly string SplitRailHelp =
        $"8 ft sections of split rail fence, about 4 ft high: {SplitRailLogs} Logs split into rails each. It marks a boundary - a yard, a path, the property line - and keeps nothing out. " + LayoutHelp;

    public static readonly string GateHelp =
        $"an 8 ft gate, as wide as a section and as tall as the fence beside it, from {GateLumber} Lumber and {GateCordage} Cordage for the hinges ({SplitGateLogs} Logs and {SplitGateCordage} Cordage in split rail). " +
        "It swings open as you walk into it and shuts behind you. Lay one out on its own, or press G while laying out a fence (or E on a laid-out section) to put one in the line.";

    public const string SupplyHelp =
        "a stack for fence materials - Sticks, Branches, Logs, Lumber, Cordage and Wire Mesh. Put it near where a fence is going: every laid-out section within 50 m builds from it " +
        "(your pack is used first, then Fence Supplies, then a Pole Barn). Free to put down; take it up again once it is empty.";
}
