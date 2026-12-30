using System;
using System.Collections.Generic;

// Dug ponds (2026-12-29, docs/superpowers/specs/2026-12-29-dug-ponds-design.md; Mike: "lets go with ponds", any dug hole that holds water becomes a
// pond). Pure rules, no engine: finding the ponds a patch of dug ground holds, and the water arithmetic.
//
// Finding: an 8-connected priority flood from the window's border (the border drains away), so every point learns the lowest height water there could
// stand at before it runs out. A point is wet where that is above the ground. Wet points join into 8-connected ponds; only a pond holding a dug point
// counts (a natural hollow alone never fills: Claude's call), and only one at least MinAcross across and MinDepth deep. 8-connected on purpose: no
// point sharing a grid cell with a pond point is lower than its water, so a flat surface over those cells never floats (plan, Review Focus).
public static class PondRules
{
    public const float MinAcross = 3f;          // a pond is at least 3 m across (Mike, approving the design)
    public const float MinDepth = 0.5f;         // and 0.5 m deep from its spill height to its lowest point
    public const float Cell = 480f / 512f;      // the property's height grid: 513 points over 480 m
    const float Wet = 0.001f;

    public sealed class Basin
    {
        public List<int> points = new List<int>(); // window indices, z * width + x
        public float spill;                        // the water height when full: the lowest point of its rim
        public float bottom;                       // its lowest ground
        public int lowest;                         // the window index of that point
    }

    static readonly int[] DX = { -1, 0, 1, -1, 1, -1, 0, 1 };
    static readonly int[] DZ = { -1, -1, -1, 0, 0, 1, 1, 1 };

    // The ponds dug ground holds in a window of heights (metres) whose outer border drains away.
    public static List<Basin> Find(float[] heights, bool[] dug, int width, int depth)
    {
        var result = new List<Basin>();
        if (heights == null || dug == null || width < 3 || depth < 3)
            return result;

        int n = width * depth;
        var filled = new float[n];
        var seen = new bool[n];
        var heap = new MinHeap();
        for (int z = 0; z < depth; z++)
            for (int x = 0; x < width; x++)
            {
                if (x != 0 && z != 0 && x != width - 1 && z != depth - 1)
                    continue;
                int i = z * width + x;
                filled[i] = heights[i];
                seen[i] = true;
                heap.Push(filled[i], i);
            }
        while (heap.Count > 0)
        {
            heap.Pop(out float level, out int i);
            int px = i % width, pz = i / width;
            for (int k = 0; k < 8; k++)
            {
                int x = px + DX[k], z = pz + DZ[k];
                if (x < 0 || z < 0 || x >= width || z >= depth)
                    continue;
                int j = z * width + x;
                if (seen[j])
                    continue;
                seen[j] = true;
                filled[j] = Math.Max(heights[j], level);
                heap.Push(filled[j], j);
            }
        }

        var taken = new bool[n];
        var stack = new Stack<int>();
        for (int start = 0; start < n; start++)
        {
            if (taken[start] || filled[start] - heights[start] <= Wet)
                continue;
            var basin = new Basin { spill = filled[start], bottom = float.MaxValue };
            bool holdsDug = false;
            taken[start] = true;
            stack.Push(start);
            while (stack.Count > 0)
            {
                int i = stack.Pop();
                basin.points.Add(i);
                holdsDug |= dug[i];
                if (heights[i] < basin.bottom)
                {
                    basin.bottom = heights[i];
                    basin.lowest = i;
                }
                int px = i % width, pz = i / width;
                for (int k = 0; k < 8; k++)
                {
                    int x = px + DX[k], z = pz + DZ[k];
                    if (x < 0 || z < 0 || x >= width || z >= depth)
                        continue;
                    int j = z * width + x;
                    if (taken[j] || filled[j] - heights[j] <= Wet)
                        continue;
                    taken[j] = true;
                    stack.Push(j);
                }
            }
            basin.points.Sort();
            if (holdsDug && IsPond(basin))
                result.Add(basin);
        }
        return result;
    }

    public static bool IsPond(Basin b) =>
        b != null && b.spill - b.bottom >= MinDepth && b.points.Count * Cell * Cell >= Math.PI * (MinAcross / 2f) * (MinAcross / 2f);

    // --- Water (volumes in cubic metres, heights in metres) ---

    // The water a pond holds when it stands at waterHeight.
    public static float VolumeBelow(Basin b, float[] heights, float waterHeight)
    {
        float v = 0f;
        foreach (int i in b.points)
            v += Math.Max(0f, waterHeight - heights[i]);
        return v * Cell * Cell;
    }

    public static float Capacity(Basin b, float[] heights) => VolumeBelow(b, heights, b.spill);

    public static float Area(Basin b) => b.points.Count * Cell * Cell;

    // The water height that holds a volume (bottom when empty, spill when full or over).
    public static float HeightForVolume(Basin b, float[] heights, float volume)
    {
        if (volume <= 0f)
            return b.bottom;
        float lo = b.bottom, hi = b.spill;
        if (volume >= VolumeBelow(b, heights, hi))
            return hi;
        for (int step = 0; step < 24; step++)
        {
            float mid = (lo + hi) / 2f;
            if (VolumeBelow(b, heights, mid) < volume) lo = mid; else hi = mid;
        }
        return (lo + hi) / 2f;
    }

    // One hour's rain into a pond: what falls on it and on the ground draining into it (catchmentPerArea times its own area; 2 by the design).
    public static float RainVolume(float mmPerHour, float area, float catchmentPerArea) => mmPerHour / 1000f * area * (1f + catchmentPerArea);

    // --- Keeping the water when the ground changes (cells are world height-point indices) ---

    public const float MatchWithin = 3f; // a saved pond is matched to the pond whose lowest point is within 3 m of its own

    // The ponds after a change, each with its name and water: a new pond takes the water of every old pond sharing cells with it (an old pond split
    // between new ones shares its water by how many cells each takes); the old pond it shares most with gives it its name; a pond sharing nothing is
    // new, empty, and takes the next number. Old ponds sharing nothing are gone with their water.
    public static List<(string name, float volume)> CarryWater(List<(string name, HashSet<int> cells, float volume)> before, List<HashSet<int>> after,
        ref int nextNumber)
    {
        var overlap = new int[before.Count, after.Count];
        var shared = new int[before.Count];
        for (int o = 0; o < before.Count; o++)
            for (int n = 0; n < after.Count; n++)
            {
                int count = 0;
                foreach (int c in after[n])
                    if (before[o].cells.Contains(c))
                        count++;
                overlap[o, n] = count;
                shared[o] += count;
            }

        var result = new (string name, float volume)[after.Count];
        var named = new HashSet<string>();
        var order = new List<int>();
        for (int n = 0; n < after.Count; n++)
            order.Add(n);
        order.Sort((a, b) => after[b].Count.CompareTo(after[a].Count)); // the biggest new pond keeps the old name
        foreach (int n in order)
        {
            float volume = 0f;
            string name = null;
            int best = 0;
            for (int o = 0; o < before.Count; o++)
            {
                if (overlap[o, n] == 0)
                    continue;
                volume += before[o].volume * overlap[o, n] / shared[o];
                if (overlap[o, n] > best && !named.Contains(before[o].name))
                {
                    best = overlap[o, n];
                    name = before[o].name;
                }
            }
            if (name == null)
                name = "Dug pond " + nextNumber++;
            named.Add(name);
            result[n] = (name, volume);
        }
        return new List<(string name, float volume)>(result);
    }

    // The saved pond whose lowest point is nearest this one's and within MatchWithin, or -1.
    public static int MatchSaved(List<(string name, int lowestWorld)> saved, int lowestWorld, int resolution)
    {
        int found = -1;
        double best = double.MaxValue;
        int x = lowestWorld % resolution, z = lowestWorld / resolution;
        for (int i = 0; i < saved.Count; i++)
        {
            int sx = saved[i].lowestWorld % resolution, sz = saved[i].lowestWorld / resolution;
            double d = Math.Sqrt((sx - x) * (sx - x) + (sz - z) * (sz - z)) * Cell;
            if (d <= MatchWithin && d < best)
            {
                best = d;
                found = i;
            }
        }
        return found;
    }

    // --- Windows and the shown water (final review, 2026-12-29) ---

    // Windows (x0, z0, x1, z1) that overlap joined into one, again and again until none overlap: a pond is flooded once, in one window holding all of
    // it, never cut by a neighbour's window edge.
    public static List<(int x0, int z0, int x1, int z1)> MergeWindows(List<(int x0, int z0, int x1, int z1)> windows)
    {
        var list = new List<(int x0, int z0, int x1, int z1)>(windows);
        bool merged = true;
        while (merged)
        {
            merged = false;
            for (int i = 0; i < list.Count && !merged; i++)
                for (int j = i + 1; j < list.Count; j++)
                {
                    var a = list[i];
                    var b = list[j];
                    if (a.x0 > b.x1 || b.x0 > a.x1 || a.z0 > b.z1 || b.z0 > a.z1)
                        continue;
                    list[i] = (Math.Min(a.x0, b.x0), Math.Min(a.z0, b.z0), Math.Max(a.x1, b.x1), Math.Max(a.z1, b.z1));
                    list.RemoveAt(j);
                    merged = true;
                    break;
                }
        }
        return list;
    }

    public const float RimGap = 0.03f; // a full pond's surface is drawn this far under its rim, so water and ground never fight at the shore

    public static float ShownHeight(float height, float spill) => Math.Min(height, spill - RimGap);

    // --- The water's surface ---

    // A flat surface at waterHeight over every grid cell (x..x+1, z..z+1) with a corner in the pond, in window-local metres, vertices shared, faces up.
    // No shoreline cutting: the ground hides the surface wherever it stands above the water, and the 8-connected flood leaves no covered corner below
    // the water outside the pond.
    public static (List<(float x, float y, float z)> vertices, List<int> triangles) SurfaceMesh(Basin b, int width, float waterHeight)
    {
        var cells = new HashSet<int>();
        foreach (int i in b.points)
        {
            int px = i % width, pz = i / width;
            for (int dz = -1; dz <= 0; dz++)
                for (int dx = -1; dx <= 0; dx++)
                {
                    int cx = px + dx, cz = pz + dz;
                    if (cx >= 0 && cz >= 0 && cx < width - 1)
                        cells.Add(cz * width + cx);
                }
        }
        var vertices = new List<(float x, float y, float z)>();
        var triangles = new List<int>();
        var index = new Dictionary<int, int>();
        int Vertex(int x, int z)
        {
            int key = z * width + x;
            if (!index.TryGetValue(key, out int v))
            {
                v = vertices.Count;
                index[key] = v;
                vertices.Add((x * Cell, waterHeight, z * Cell));
            }
            return v;
        }
        var ordered = new List<int>(cells);
        ordered.Sort();
        foreach (int c in ordered)
        {
            int x = c % width, z = c / width;
            int a = Vertex(x, z), bb = Vertex(x + 1, z), cc = Vertex(x + 1, z + 1), d = Vertex(x, z + 1);
            // clockwise seen from above, so the face looks up in Unity
            triangles.Add(a); triangles.Add(d); triangles.Add(cc);
            triangles.Add(a); triangles.Add(cc); triangles.Add(bb);
        }
        return (vertices, triangles);
    }

    // A small binary min-heap of (height, index): the flood's queue.
    sealed class MinHeap
    {
        readonly List<float> keys = new List<float>();
        readonly List<int> values = new List<int>();
        public int Count => keys.Count;

        public void Push(float key, int value)
        {
            keys.Add(key);
            values.Add(value);
            int c = keys.Count - 1;
            while (c > 0)
            {
                int p = (c - 1) / 2;
                if (keys[p] <= keys[c])
                    break;
                Swap(p, c);
                c = p;
            }
        }

        public void Pop(out float key, out int value)
        {
            key = keys[0];
            value = values[0];
            int last = keys.Count - 1;
            keys[0] = keys[last];
            values[0] = values[last];
            keys.RemoveAt(last);
            values.RemoveAt(last);
            int c = 0;
            while (true)
            {
                int l = c * 2 + 1, r = l + 1, m = c;
                if (l < keys.Count && keys[l] < keys[m]) m = l;
                if (r < keys.Count && keys[r] < keys[m]) m = r;
                if (m == c)
                    break;
                Swap(m, c);
                c = m;
            }
        }

        void Swap(int a, int b)
        {
            (keys[a], keys[b]) = (keys[b], keys[a]);
            (values[a], values[b]) = (values[b], values[a]);
        }
    }
}
