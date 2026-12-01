using System;

// Slice F1 (Mike, 2026-11-29: use the NatureManufacture Forest Environment pack, starting with "dress the woods"): the forest floor's ground cover and clutter.
// Every number here; ForestFloor (World) paints the ground cover at load and ForestFloorPlacer (Editor) places the clutter.
//   Ground cover: ferns, grasses, ivy, lily of the valley and small plants from the pack, drawn as terrain details on RuntimeTerrain's copy, so the
//   TerrainData asset in Git never changes. Where it grows follows the woods: "how wooded" is the number of trees within reach (TreesForFull is full forest).
//   It is never on a path, in water or on steep ground, and it is cleared under anything built (ForestFloor). It dies back in late Fall, is thin
//   through Winter, comes back over Spring, and is buried by snow.
//   Clutter: logs, branches, stumps, old roots, fallen boughs, leafy rocks, leaf and moss patches and black cherry bushes, placed once in the World scene.
//   Presentation only: nothing here changes gameplay.
public static class ForestFloorRules
{
    // --- How wooded a spot is ---

    public const float TreeReachMetres = 8f;
    public const int TreesForFull = 7;

    public static float Woodedness(int treesNear) => Math.Max(0f, Math.Min(1f, treesNear / (float)TreesForFull));

    public const float MaxSlopeDegrees = 36f;
    public const float PathWeight = 0.35f;     // a cell whose dirt or gravel painting is above this is a path or yard
    public const int DetailResolution = 384;   // 1.25 m cells over the 480 m property
    public const int DetailPatch = 16;
    public const float DetailDistance = 80f;

    // --- The ground cover's kinds (the order of the detail layers) ---

    // Heather and DryGrass added with the ground-cover mix (Mike, 2026-11-30). DryGrass is not placed on its own: it is the Fall and Winter look of the
    // Grass cells (ForestFloor swaps them over, GrassIsDry).
    public enum Cover { Fern, Grass, Ivy, Lily, Plant, Heather, DryGrass }

    // How many of a cover kind grow in one cell (0 for none), from how wooded it is and that kind's noise there (0 to 1).
    public static int CoverCount(Cover cover, float wooded, float noise)
    {
        switch (cover)
        {
            case Cover.Fern: return wooded < 0.3f || noise < 0.42f ? 0 : noise > 0.68f ? 3 : noise > 0.55f ? 2 : 1;
            case Cover.Grass: return wooded < 0.05f || wooded > 0.9f || noise < 0.4f ? 0 : noise > 0.7f ? 3 : noise > 0.55f ? 2 : 1;
            case Cover.Ivy: return wooded < 0.5f || noise < 0.74f ? 0 : 1;
            case Cover.Lily: return wooded < 0.4f || noise < 0.8f ? 0 : 1;
            case Cover.Heather: return wooded < 0.1f || wooded > 0.6f || noise < 0.76f ? 0 : noise > 0.86f ? 2 : 1;   // patches at the edges and in clearings
            case Cover.DryGrass: return CoverCount(Cover.Grass, wooded, noise);
            default: return wooded < 0.2f || noise < 0.76f ? 0 : 1;
        }
    }

    // The same, with a little randomness in the noise so patch edges are ragged.
    public static int CountWithJitter(Cover cover, float wooded, float noise, Random random) =>
        CoverCount(cover, wooded, noise + ((float)random.NextDouble() - 0.5f) * 0.08f);

    // How thick the ground cover is drawn for the season (0 Spring .. 3 Winter, progress 0..1 through it) and the snow lying (0..1).
    public static float SeasonDensity(int season, float progress, float snow)
    {
        float d;
        switch (season)
        {
            case 0: d = 0.35f + 0.65f * Clamp01(progress / 0.6f); break;            // Spring: coming back
            case 1: d = 1f; break;                                                    // Summer: full
            case 2: d = 1f - 0.7f * Clamp01((progress - 0.4f) / 0.6f); break;        // Fall: dying back after the first frosts
            default: d = 0.3f; break;                                                 // Winter: thin
        }
        return d * (1f - Clamp01(snow / 0.6f));                                       // buried by snow
    }

    // The grass at the woods' edge turns straw-coloured from a third of the way into Fall, stays dry through Winter, and is green again in Spring.
    public static bool GrassIsDry(int season, float progress) => (season == 2 && progress >= 0.3f) || season == 3;

    static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

    // --- Clutter ---

    public const float ClearOfTreesMetres = 1.6f;
    public const float ClearOfThingsMetres = 2.5f;   // from anything the player uses (forage, deadfall, stones, sites)
    public const float ClearUnderBuildMetres = 0.6f; // ground cover and clutter cleared this far around anything built
    public const float MaxClutterSlope = 26f;
    public const float SmallClutterMetres = 1.2f;   // clutter smaller than this has no collider: nothing to trip on
}
