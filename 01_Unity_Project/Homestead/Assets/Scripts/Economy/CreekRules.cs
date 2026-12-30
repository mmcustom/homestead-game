using System;

// The creek rises and falls (2026-12-29, docs/superpowers/specs/2026-12-29-creek-rising-design.md; Mike: "run with it"). From StreamManager's stage:
// nothing below High water, up to 0.3 m by a flash flood, up to 1 m at 45 mm (first-pass numbers). The creek's water is drawn as flat cross-sections
// that widen with the rise (0.6 m past the channel when calm, as today, to 6 m at a 1 m rise), so the ground hides it wherever it stands higher and
// a flood spreads over low banks. It eases to nothing at the spring and to the Bass Hole's own offset at the pond. Pure and engine-free.
public static class CreekRules
{
    public const float HighWaterRise = 0.3f, FloodRise = 1.0f, FullFloodAtMm = 45f;
    public const float CalmPast = 0.6f, FloodPast = 6f;
    public const float SpringTaper = 10f, PondTaper = 15f, RebuildStep = 0.02f;

    public static float Rise(float stageMm, float highWaterAtMm, float flashFloodAtMm)
    {
        if (stageMm <= highWaterAtMm)
            return 0f;
        if (stageMm <= flashFloodAtMm)
            return HighWaterRise * (stageMm - highWaterAtMm) / Math.Max(0.001f, flashFloodAtMm - highWaterAtMm);
        float t = (stageMm - flashFloodAtMm) / Math.Max(0.001f, FullFloodAtMm - flashFloodAtMm);
        return Math.Min(FloodRise, HighWaterRise + (FloodRise - HighWaterRise) * t);
    }

    // How far each side of the creek's line its water reaches.
    public static float HalfWidth(float channelHalf, float rise) =>
        channelHalf + CalmPast + (FloodPast - CalmPast) * Math.Max(0f, Math.Min(1f, rise / FloodRise));

    // The rise at a point fromSpring metres down the creek and toPond metres from its end at the Bass Hole.
    public static float RiseAt(float fromSpring, float toPond, float creekRise, float pondOffset)
    {
        float r = creekRise * Clamp01(fromSpring / SpringTaper);
        if (toPond < PondTaper)
        {
            float t = Clamp01(toPond / PondTaper);
            r = pondOffset + (r - pondOffset) * t;
        }
        return r;
    }

    // How far past the channel still counts as being in the creek for crossing: today's margin, plus how much wider the water is than when calm.
    public static float CrossingMargin(float baseMargin, float rise) => baseMargin + (HalfWidth(0f, rise) - CalmPast);

    // The wake-up summary's addition: how high the creek got.
    public static string RiseText(float peakRise) =>
        peakRise < 0.05f ? "" : $" It rose about {Math.Round(peakRise, 1).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} m.";

    // The creek's water: one flat cross-section per path point (across vertices from one side to the other, at heights[i] + rises[i], reaching
    // HalfWidth(halfs[i], rises[i]) each side of the line), joined by quads to the next, facing up.
    public static (System.Collections.Generic.List<(float x, float y, float z)> vertices, System.Collections.Generic.List<int> triangles) Sheet(
        System.Collections.Generic.IList<(float x, float z)> path, System.Collections.Generic.IList<float> halfs,
        System.Collections.Generic.IList<float> heights, System.Collections.Generic.IList<float> rises, int across)
    {
        var vertices = new System.Collections.Generic.List<(float x, float y, float z)>();
        var triangles = new System.Collections.Generic.List<int>();
        int n = path.Count;
        across = Math.Max(2, across);
        for (int i = 0; i < n; i++)
        {
            var ahead = path[Math.Min(i + 1, n - 1)];
            var behind = path[Math.Max(i - 1, 0)];
            float fx = ahead.x - behind.x, fz = ahead.z - behind.z;
            float len = (float)Math.Sqrt(fx * fx + fz * fz);
            if (len < 1e-6f) { fx = 0f; fz = 1f; len = 1f; }
            fx /= len; fz /= len;
            float sx = -fz, sz = fx; // to the side
            float w = HalfWidth(halfs[i], rises[i]), y = heights[i] + rises[i];
            for (int j = 0; j < across; j++)
            {
                float t = -1f + 2f * j / (across - 1);
                vertices.Add((path[i].x - sx * t * w, y, path[i].z - sz * t * w));
            }
            if (i == 0)
                continue;
            int prev = (i - 1) * across, cur = i * across;
            for (int j = 0; j + 1 < across; j++)
            {
                int a = prev + j, b = prev + j + 1, c = cur + j + 1, d = cur + j;
                triangles.Add(a); triangles.Add(c); triangles.Add(b);
                triangles.Add(a); triangles.Add(d); triangles.Add(c);
            }
        }
        return (vertices, triangles);
    }

    static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
}
