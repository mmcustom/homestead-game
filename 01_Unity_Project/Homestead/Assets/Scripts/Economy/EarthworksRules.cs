using System;
using System.Collections.Generic;

// Free Shovel digging (2026-12-27, docs/superpowers/specs/2026-12-27-free-digging-and-trenches-design.md; Mike: holes, ponds and mounds). The ground's
// height points (0.94 m apart on the property) are lowered by digging and raised by heaping Dirt, held within 2 m of where they started, and loose earth
// slumps so a deep hole becomes a bowl. Heights are metres in a grid [z, x]; `original` is the untouched ground. Pure and engine-free: the terrain is
// Earthworks' (World).
public static class EarthworksRules
{
    public const float DigCentre = 0.1f;        // one Dirt's worth at the height point under the aim
    public const float DigNeighbour = 0.05f;    // and at its eight neighbours, so a dig is soft, not a spike
    public const float MaxDown = 2f;            // no point more than 2 m below where it started
    public const float MaxUp = 2f;              // nor heaped more than 2 m above it
    public const float MaxStep = 0.75f;         // loose earth's slope between neighbouring points 0.94 m apart: about 39 degrees
    public const float RestoredWithin = 0.05f;  // ground filled back to within this of where it started is as it was
    public const float TreeClear = 2f;          // no digging within this of a tree's trunk
    public const float WaterClear = 1f;         // nor within this of water
    public const float FreshDays = 30f;         // dug soil stays bare this many game days outside Winter
    public const float FadeDays = 10f;          // then grasses back over these

    const float Diagonal = 1.41421356f;
    const float Hair = 1e-5f;

    // One Dirt dug at point (x, z): false, and nothing changed, when that point is already as deep as it may go.
    public static bool Dig(float[,] heights, float[,] original, int x, int z) => Change(heights, original, x, z, true);

    // One Dirt heaped at point (x, z): false, and nothing changed, when that point is already as high as it may go.
    public static bool Build(float[,] heights, float[,] original, int x, int z) => Change(heights, original, x, z, false);

    static bool Change(float[,] h, float[,] o, int x, int z, bool digging)
    {
        int nz = h.GetLength(0), nx = h.GetLength(1);
        if (x < 0 || z < 0 || x >= nx || z >= nz)
            return false;
        if (digging ? h[z, x] <= o[z, x] - MaxDown + Hair : h[z, x] >= o[z, x] + MaxUp - Hair)
            return false;
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int px = x + dx, pz = z + dz;
                if (px < 0 || pz < 0 || px >= nx || pz >= nz)
                    continue;
                float step = dx == 0 && dz == 0 ? DigCentre : DigNeighbour;
                h[pz, px] = digging ? Math.Max(h[pz, px] - step, o[pz, px] - MaxDown) : Math.Min(h[pz, px] + step, o[pz, px] + MaxUp);
            }
        Slump(h, o, x, z, digging);
        return true;
    }

    // Loose earth slumps: from (x, z) outward, any neighbouring pair left steeper than loose earth lies (MaxStep, or MaxStep * sqrt 2 diagonally) is
    // eased: digging brings the higher point down, building brings the lower point up, each held within its own limits. A pair that was already that
    // steep in the untouched ground (a ridge, the rock ledge) is held only to how steep it was, so digging nearby never wears natural ground away.
    public static void Slump(float[,] heights, float[,] original, int x, int z, bool digging)
    {
        int nz = heights.GetLength(0), nx = heights.GetLength(1);
        var queue = new Queue<(int x, int z)>();
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int px = x + dx, pz = z + dz;
                if (px >= 0 && pz >= 0 && px < nx && pz < nz)
                    queue.Enqueue((px, pz));
            }
        int guard = nx * nz * 16; // a bound, never reached on real ground
        while (queue.Count > 0 && guard-- > 0)
        {
            (int px, int pz) = queue.Dequeue();
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0)
                        continue;
                    int qx = px + dx, qz = pz + dz;
                    if (qx < 0 || qz < 0 || qx >= nx || qz >= nz)
                        continue;
                    float limit = Math.Max(dx != 0 && dz != 0 ? MaxStep * Diagonal : MaxStep, Math.Abs(original[pz, px] - original[qz, qx]));
                    float p = heights[pz, px], q = heights[qz, qx];
                    if (digging && q - p > limit + Hair)
                    {
                        float lowered = Math.Max(p + limit, original[qz, qx] - MaxDown);
                        if (lowered < q - Hair)
                        {
                            heights[qz, qx] = lowered;
                            queue.Enqueue((qx, qz));
                        }
                    }
                    else if (!digging && p - q > limit + Hair)
                    {
                        float raised = Math.Min(p - limit, original[qz, qx] + MaxUp);
                        if (raised > q + Hair)
                        {
                            heights[qz, qx] = raised;
                            queue.Enqueue((qx, qz));
                        }
                    }
                }
        }
    }

    // Ground back within RestoredWithin of where it started: as it was, so its change is not kept.
    public static bool IsRestored(float height, float original) => Math.Abs(height - original) <= RestoredWithin + Hair;

    // --- The look: one dug-soil terrain layer, painted over the field's own painting ---

    // Whether the dug-soil layer can join a terrain that already has terrainLayers (its own and the creek banks'), leaving room for the seasons' two
    // (snow and leaf litter) within the terrain's limit. The property: 3 of its own and 2 bank layers, so the soil fits exactly.
    public static bool CanAddSoilLayer(int terrainLayers) =>
        terrainLayers + 1 + GroundCoverRules.SeasonalLayers <= GroundCoverRules.MaxTerrainLayers;

    // A painting texel's layer weights with the dug soil laid over them: the field's own weights scaled by (1 - soil), and the soil layer given the
    // rest; the weights still sum to 1. soil 0 gives the field's own painting back.
    public static float[] BlendSoil(float[] field, int soilLayer, float soil)
    {
        soil = Math.Max(0f, Math.Min(1f, soil));
        var blended = new float[field.Length];
        for (int i = 0; i < field.Length; i++)
            blended[i] = field[i] * (1f - soil);
        if (soilLayer >= 0 && soilLayer < blended.Length)
            blended[soilLayer] += soil;
        return blended;
    }

    // How bare a changed point's soil is (1 bare, 0 grassed over) after freshDays of game time outside Winter since it was last changed.
    public static float SoilWeight(float freshDays)
    {
        if (freshDays <= FreshDays)
            return 1f;
        return Math.Max(0f, 1f - (freshDays - FreshDays) / FadeDays);
    }
}
