using System;
using System.Collections.Generic;

// Auto-routed conduit trenches (2026-12-28, docs/superpowers/specs/2026-12-28-auto-routed-conduit-trench-design.md; Mike: "the trench gets laid out
// automatically once we mount the panels, from panel A to panel B"). A line between two trench ends (world x, z) around whatever `blocked` says is in the
// way: a search over a half-metre grid that prefers straight legs, pulled tight into as few legs as are clear, then held to TrenchRules (bends, leg
// length, length). The world (buildings, trees, water, other trenches) is the caller's; this is pure and engine-free.
public static class TrenchRouter
{
    public const float Cell = 0.5f;
    public const float Margin = 20f;      // how far round the ends' box the search may wander
    public const int MaxNodes = 200000;   // and how much searching it does before giving up
    const float TurnCost = 0.5f;          // a change of direction costs this much extra, so straight legs win
    const float Sample = 0.25f;           // a leg is checked this often along it
    const float EndFree = 0.5f;           // the ends themselves are never counted as blocked

    public const string NoWay = "no way through - something is in the way";

    static readonly int[] DX = { 1, 1, 0, -1, -1, -1, 0, 1 };
    static readonly int[] DZ = { 0, 1, 1, 1, 0, -1, -1, -1 };

    // The staked points, start and end included, or null with why not.
    public static List<(float x, float z)> Route((float x, float z) start, (float x, float z) end, Func<float, float, bool> blocked, out string problem)
    {
        problem = null;
        // The world's check is costly (physics in the game; review I1, 2026-12-28): it is asked once per quarter-metre spot and remembered, and a point
        // counts as in the way when any of the four spots round it is, so nothing slips between them.
        var known = new Dictionary<long, bool>();
        bool Spot(long kx, long kz)
        {
            long key = (kx << 32) ^ (kz & 0xffffffffL);
            if (!known.TryGetValue(key, out bool b))
            {
                b = blocked(kx / 4f, kz / 4f);
                known[key] = b;
            }
            return b;
        }
        Func<float, float, bool> inWay = (x, z) =>
        {
            if (Near(x, z, start) || Near(x, z, end) || blocked == null)
                return false;
            long x0 = (long)Math.Floor(x * 4f), z0 = (long)Math.Floor(z * 4f);
            return Spot(x0, z0) || Spot(x0 + 1, z0) || Spot(x0, z0 + 1) || Spot(x0 + 1, z0 + 1);
        };
        if (Dist(start, end) > TrenchRules.MaxLength)
            return Fail(TrenchRules.TooLong, out problem);

        List<(float x, float z)> points;
        if (LegClear(start, end, inWay))
            points = new List<(float x, float z)> { start, end };
        else
        {
            List<(float x, float z)> path = Search(start, end, inWay);
            if (path == null)
                return Fail(NoWay, out problem);
            points = Pull(path, inWay);
        }
        JoinShortLegs(points, inWay);
        problem = TrenchRules.LayoutProblem(points);
        return problem == null ? points : null;
    }

    static List<(float x, float z)> Fail(string why, out string problem)
    {
        problem = why;
        return null;
    }

    static bool Near(float x, float z, (float x, float z) p) => (x - p.x) * (x - p.x) + (z - p.z) * (z - p.z) < EndFree * EndFree;

    static float Dist((float x, float z) a, (float x, float z) b) => (float)Math.Sqrt((b.x - a.x) * (b.x - a.x) + (b.z - a.z) * (b.z - a.z));

    static bool LegClear((float x, float z) a, (float x, float z) b, Func<float, float, bool> inWay)
    {
        int steps = Math.Max(1, (int)Math.Ceiling(Dist(a, b) / Sample));
        for (int k = 0; k <= steps; k++)
        {
            float f = (float)k / steps;
            if (inWay(a.x + (b.x - a.x) * f, a.z + (b.z - a.z) * f))
                return false;
        }
        return true;
    }

    // A* over grid cells, each state a cell and the direction it was entered by (8 ways, 8 = the start).
    static List<(float x, float z)> Search((float x, float z) start, (float x, float z) end, Func<float, float, bool> inWay)
    {
        float minX = Math.Min(start.x, end.x) - Margin, minZ = Math.Min(start.z, end.z) - Margin;
        int nx = (int)Math.Ceiling((Math.Abs(end.x - start.x) + 2f * Margin) / Cell) + 1;
        int nz = (int)Math.Ceiling((Math.Abs(end.z - start.z) + 2f * Margin) / Cell) + 1;
        int Ix(float x) => Math.Max(0, Math.Min(nx - 1, (int)Math.Round((x - minX) / Cell)));
        int Iz(float z) => Math.Max(0, Math.Min(nz - 1, (int)Math.Round((z - minZ) / Cell)));
        int sx = Ix(start.x), sz = Iz(start.z), ex = Ix(end.x), ez = Iz(end.z);

        var blockedCell = new sbyte[nx * nz];   // 0 unknown, 1 clear, 2 blocked
        bool Blocked(int x, int z)
        {
            int i = z * nx + x;
            if (blockedCell[i] == 0)
                blockedCell[i] = (sbyte)((x == sx && z == sz) || (x == ex && z == ez) || !inWay(minX + x * Cell, minZ + z * Cell) ? 1 : 2);
            return blockedCell[i] == 2;
        }

        int states = nx * nz * 9;
        var cost = new float[states];
        var from = new int[states];
        for (int i = 0; i < states; i++)
        {
            cost[i] = float.MaxValue;
            from[i] = -1;
        }
        float H(int x, int z) => (float)Math.Sqrt((x - ex) * (x - ex) + (z - ez) * (z - ez)) * Cell;
        var open = new Heap();
        int first = (sz * nx + sx) * 9 + 8;
        cost[first] = 0f;
        open.Push(first, H(sx, sz));
        int expanded = 0, goal = -1;
        while (open.Count > 0 && expanded < MaxNodes)
        {
            (int state, float pri) = open.Pop();
            int cellIndex = state / 9, dir = state % 9;
            int cx = cellIndex % nx, cz = cellIndex / nx;
            if (pri - H(cx, cz) > cost[state] + 1e-3f)
                continue;   // a stale entry
            expanded++;
            if (cx == ex && cz == ez)
            {
                goal = state;
                break;
            }
            for (int d = 0; d < 8; d++)
            {
                int x = cx + DX[d], z = cz + DZ[d];
                if (x < 0 || z < 0 || x >= nx || z >= nz || Blocked(x, z))
                    continue;
                if (DX[d] != 0 && DZ[d] != 0 && (Blocked(cx + DX[d], cz) || Blocked(cx, cz + DZ[d])))
                    continue;   // no cutting a corner
                float step = (DX[d] != 0 && DZ[d] != 0 ? 1.41421356f : 1f) * Cell + (dir != 8 && dir != d ? TurnCost : 0f);
                int next = (z * nx + x) * 9 + d;
                float c = cost[state] + step;
                if (c < cost[next])
                {
                    cost[next] = c;
                    from[next] = state;
                    open.Push(next, c + H(x, z));
                }
            }
        }
        if (goal < 0)
            return null;
        var path = new List<(float x, float z)>();
        for (int s = goal; s >= 0; s = from[s])
        {
            int ci = s / 9;
            path.Add((minX + (ci % nx) * Cell, minZ + (ci / nx) * Cell));
        }
        path.Reverse();
        path[0] = start;
        path[path.Count - 1] = end;
        return path;
    }

    // From each kept point, straight to the farthest later point it can see.
    static List<(float x, float z)> Pull(List<(float x, float z)> path, Func<float, float, bool> inWay)
    {
        var kept = new List<(float x, float z)> { path[0] };
        int i = 0;
        while (i < path.Count - 1)
        {
            int j = path.Count - 1;
            while (j > i + 1 && !LegClear(path[i], path[j], inWay))
                j--;
            kept.Add(path[j]);
            i = j;
        }
        return kept;
    }

    // A bend that leaves a leg under a metre goes, when the leg past it is clear.
    static void JoinShortLegs(List<(float x, float z)> points, Func<float, float, bool> inWay)
    {
        bool changed = true;
        while (changed)
        {
            changed = false;
            for (int i = 1; i < points.Count - 1; i++)
            {
                bool shortLeg = Dist(points[i - 1], points[i]) < TrenchRules.MinLeg || Dist(points[i], points[i + 1]) < TrenchRules.MinLeg;
                if (shortLeg && LegClear(points[i - 1], points[i + 1], inWay))
                {
                    points.RemoveAt(i);
                    changed = true;
                    break;
                }
            }
        }
    }

    // A small binary min-heap of (state, priority).
    class Heap
    {
        readonly List<(int state, float pri)> items = new List<(int state, float pri)>();
        public int Count => items.Count;

        public void Push(int state, float pri)
        {
            items.Add((state, pri));
            int i = items.Count - 1;
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (items[parent].pri <= items[i].pri)
                    break;
                (items[parent], items[i]) = (items[i], items[parent]);
                i = parent;
            }
        }

        public (int state, float pri) Pop()
        {
            (int state, float pri) top = items[0];
            int last = items.Count - 1;
            items[0] = items[last];
            items.RemoveAt(last);
            int i = 0;
            while (true)
            {
                int l = 2 * i + 1, r = l + 1, m = i;
                if (l < items.Count && items[l].pri < items[m].pri)
                    m = l;
                if (r < items.Count && items[r].pri < items[m].pri)
                    m = r;
                if (m == i)
                    break;
                (items[m], items[i]) = (items[i], items[m]);
                i = m;
            }
            return top;
        }
    }
}
