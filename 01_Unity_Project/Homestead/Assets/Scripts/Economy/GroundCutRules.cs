using System;
using System.Collections.Generic;

// A rectangle in a building's local space (metres; +Z is its front, as everywhere in PlacedStructure and WoodPile).
public struct CutRect
{
    public float minX, maxX, minZ, maxZ;

    public CutRect(float minX, float maxX, float minZ, float maxZ)
    {
        this.minX = minX;
        this.maxX = maxX;
        this.minZ = minZ;
        this.maxZ = maxZ;
    }

    public bool Contains(float x, float z) => x >= minX && x <= maxX && z >= minZ && z <= maxZ;
}

// Terrain digging (2026-12-24, docs/superpowers/specs/2026-12-24-terrain-digging-design.md; Mike: "recess into the ground"). A dug building cuts a hole in
// the terrain (Unity terrain holes, on the play-time copy) and fills it with its own dug-out: earth walls, a floor, steps. The hole is made of the terrain's
// hole cells (0.94 m on the property), so its edge is jagged; the building's apron (the dirt ring round the cellar) always covers it. Pure and engine-free:
// which kinds dig, and the terrain itself, are GroundCuts' (World).
public static class GroundCutRules
{
    public const string RootCellarShape = "root_cellar";
    // The sunken Saw Pit's trench and the Tanning Vat's pit (2026-12-26, docs/superpowers/specs/2026-12-26-sunken-saw-pit-and-vat-design.md).
    public const string SawPitShape = "saw_pit";
    public const string TanningVatShape = "tanning_vat";
    // The hand-dug Well's shaft (2026-12-26, docs/superpowers/specs/2026-12-26-well-shaft-design.md): dug down to the well's own depth to water
    // (WoodPileState.depthToWater), or this for a well from before depth existed.
    public const string WellShape = "well";
    public const float WellLegacyDepth = 4.5f;
    // How wide a guard rail round an open pit is (GuardRects): a low bank of the dug earth, so nobody walks in.
    public const float GuardWidth = 0.2f;
    // Past the hole rects, how far a hole cell's corner can reach at any turn: half a 0.94 m cell's diagonal, and a hair.
    const float CellReach = 0.67f;
    // How far past the dug-out a hole cell's centre may lie and still be opened: half a cell's diagonal on the property (0.94 m cells, 0.66 m), and a
    // little over. So every cell that reaches over the dug-out at all is opened and no sliver of grass lies over the steps (play check, 2026-12-24).
    public const float Margin = 0.7f;

    // The dug-out itself: the passage, from the door face down to the room, then the room. What is inside a cut (GroundCuts.IsInsideCut, GroundY).
    public static CutRect[] DugRects(string shape)
    {
        if (shape == RootCellarShape)
            return new[]
            {
                new CutRect(-RootCellarRules.PassageHalfWidth, RootCellarRules.PassageHalfWidth, RootCellarRules.PassageBackZ, RootCellarRules.DoorFaceZ),
                new CutRect(-RootCellarRules.InnerHalfWidth, RootCellarRules.InnerHalfWidth, RootCellarRules.RoomBackZ, RootCellarRules.PassageBackZ),
            };
        if (shape == SawPitShape)
            return new[] { new CutRect(-1.5f, 1.5f, -0.55f, 0.55f) };
        if (shape == TanningVatShape)
            return new[] { new CutRect(-0.8f, 0.8f, -0.45f, 0.45f) };
        if (shape == WellShape)
            return new[] { new CutRect(-0.55f, 0.55f, -0.55f, 0.55f) };   // the built well's stone ring (radius 0.62 m) covers its corners
        return new CutRect[0];
    }

    // The Root Cellar's landing (play check, 2026-12-25): the strip in front of its door where the homesteader stands to walk in under the lintel. Not
    // dug (nothing is inside it), but opened like the dug-out, so no 0.94 m terrain cell stands up there above the threshold; the ring, drawn down to
    // the threshold (RootCellarRules.LandingPull), is the ground on it.
    public static readonly CutRect LandingRect = new CutRect(-0.9f, 0.9f, RootCellarRules.DoorFaceZ, RootCellarRules.DoorFaceZ + RootCellarRules.LandingFront);

    // The dug-out grown by the margin on every side: each hole cell whose centre lies in one is opened.
    public static CutRect[] HoleRects(string shape)
    {
        var opened = new List<CutRect>(DugRects(shape));
        if (shape == RootCellarShape)
            opened.Add(LandingRect);
        var grown = new CutRect[opened.Count];
        for (int i = 0; i < opened.Count; i++)
            grown[i] = new CutRect(opened[i].minX - Margin, opened[i].maxX + Margin, opened[i].minZ - Margin, opened[i].maxZ + Margin);
        return grown;
    }

    // The outer edge of what the building covers on the ground (its apron): every opened cell lies inside it, corners and all.
    // A pit's is its one dug rect grown by the margin and by a cell's reach.
    public static CutRect ApronRect(string shape)
    {
        if (shape == RootCellarShape)
            return new CutRect(-RootCellarRules.ApronHalfWidth, RootCellarRules.ApronHalfWidth, RootCellarRules.ApronBackZ, RootCellarRules.ApronFrontZ);
        CutRect[] dug = DugRects(shape);
        if (dug.Length != 1)
            return new CutRect(0f, 0f, 0f, 0f);
        float grow = Margin + CellReach;
        return new CutRect(dug[0].minX - grow, dug[0].maxX + grow, dug[0].minZ - grow, dug[0].maxZ + grow);
    }

    // The ground ring round a pit (for GroundSkirt.Ring): the apron less the dug rect, as four strips, the long sides running over the corners.
    public static CutRect[] RingStrips(string shape)
    {
        CutRect[] dug = DugRects(shape);
        if (shape == RootCellarShape || dug.Length != 1)
            return new CutRect[0];
        CutRect d = dug[0], a = ApronRect(shape);
        return new[]
        {
            new CutRect(a.minX, a.maxX, a.minZ, d.minZ),
            new CutRect(a.minX, a.maxX, d.maxZ, a.maxZ),
            new CutRect(a.minX, d.minX, d.minZ, d.maxZ),
            new CutRect(d.maxX, a.maxX, d.minZ, d.maxZ),
        };
    }

    // How far a dug shape reaches from its origin: the cellar's own reach, a pit's dirt rim's farthest corner; nothing for a pile that digs nothing.
    public static float ReachOf(string shape)
    {
        if (shape == null)
            return 0f;
        if (shape == RootCellarShape)
            return RootCellarRules.ReachMetres;
        CutRect a = ApronRect(shape);
        float x = Math.Max(-a.minX, a.maxX), z = Math.Max(-a.minZ, a.maxZ);
        return (float)Math.Sqrt(x * x + z * z) + 0.001f;
    }

    // How far apart two piles must stand when either is a sunken pit (final review, 2026-12-26): their two reaches, a pile that digs nothing counting
    // plainHalf (half the ordinary spacing), so a pit's dirt rim never runs under or over its neighbour. 0 when neither is a pit: the ordinary rules hold.
    public static float Spacing(string shapeA, string shapeB, float plainHalf)
    {
        bool pitA = shapeA == SawPitShape || shapeA == TanningVatShape || shapeA == WellShape, pitB = shapeB == SawPitShape || shapeB == TanningVatShape || shapeB == WellShape;
        if (!pitA && !pitB)
            return 0f;
        return (shapeA != null ? ReachOf(shapeA) : plainHalf) + (shapeB != null ? ReachOf(shapeB) : plainHalf);
    }

    // How deep a shape is dug when its site is done.
    public static float FullDepth(string shape) =>
        shape == SawPitShape ? SawPitRules.PitDepth : shape == TanningVatShape ? TanningVatRules.PitDepth : shape == WellShape ? WellLegacyDepth : RootCellarRules.FloorDepth;

    // The same for one pile: a well goes down to its own depth to water (0, an old well: WellLegacyDepth); every other shape has one depth.
    public static float FullDepth(string shape, float depthToWater) =>
        shape == WellShape ? (depthToWater > 0f ? depthToWater : WellLegacyDepth) : FullDepth(shape);

    // The guard rails round an open pit: GuardWidth strips hard against each edge outside the hole, the long sides running over the corners.
    public static CutRect[] GuardRects(string shape)
    {
        CutRect[] dug = DugRects(shape);
        if (shape == RootCellarShape || dug.Length != 1)
            return new CutRect[0];
        CutRect d = dug[0];
        float w = GuardWidth;
        return new[]
        {
            new CutRect(d.minX - w, d.maxX + w, d.minZ - w, d.minZ),
            new CutRect(d.minX - w, d.maxX + w, d.maxZ, d.maxZ + w),
            new CutRect(d.minX - w, d.minX, d.minZ, d.maxZ),
            new CutRect(d.maxX, d.maxX + w, d.minZ, d.maxZ),
        };
    }

    // How deep a site is dug at its dig progress (0 to 1).
    public static float DepthAt(float digProgress, float fullDepth) => fullDepth * Math.Max(0f, Math.Min(1f, digProgress));

    // Local to world, turned about the vertical by yaw degrees the way Unity turns a transform.
    public static void ToWorld(float localX, float localZ, float originX, float originZ, float yawDeg, out float x, out float z)
    {
        double a = yawDeg * Math.PI / 180.0;
        float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
        x = originX + localX * c + localZ * s;
        z = originZ - localX * s + localZ * c;
    }

    public static void ToLocal(float x, float z, float originX, float originZ, float yawDeg, out float localX, out float localZ)
    {
        double a = yawDeg * Math.PI / 180.0;
        float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
        float dx = x - originX, dz = z - originZ;
        localX = dx * c - dz * s;
        localZ = dx * s + dz * c;
    }

    // Every hole cell (x along the terrain's X, z along its Z, from its corner at terrainX, terrainZ) whose centre lies in one of the rects, the building
    // standing at origin turned by yaw. Cells off the terrain are left out.
    public static List<(int x, int z)> Cells(CutRect[] rects, float originX, float originZ, float yawDeg, float terrainX, float terrainZ, float cellMetres, int cellsPerSide)
    {
        var cells = new List<(int x, int z)>();
        if (rects == null || rects.Length == 0 || cellMetres <= 0f)
            return cells;
        // The cells under the turned rects' corners bound the search.
        float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
        foreach (CutRect r in rects)
            foreach (float lx in new[] { r.minX, r.maxX })
                foreach (float lz in new[] { r.minZ, r.maxZ })
                {
                    ToWorld(lx, lz, originX, originZ, yawDeg, out float wx, out float wz);
                    minX = Math.Min(minX, wx); maxX = Math.Max(maxX, wx);
                    minZ = Math.Min(minZ, wz); maxZ = Math.Max(maxZ, wz);
                }
        int x0 = Math.Max(0, (int)Math.Floor((minX - terrainX) / cellMetres)), x1 = Math.Min(cellsPerSide - 1, (int)Math.Floor((maxX - terrainX) / cellMetres));
        int z0 = Math.Max(0, (int)Math.Floor((minZ - terrainZ) / cellMetres)), z1 = Math.Min(cellsPerSide - 1, (int)Math.Floor((maxZ - terrainZ) / cellMetres));
        for (int cx = x0; cx <= x1; cx++)
            for (int cz = z0; cz <= z1; cz++)
            {
                float wx = terrainX + (cx + 0.5f) * cellMetres, wz = terrainZ + (cz + 0.5f) * cellMetres;
                ToLocal(wx, wz, originX, originZ, yawDeg, out float lx, out float lz);
                foreach (CutRect r in rects)
                    if (r.Contains(lx, lz))
                    {
                        cells.Add((cx, cz));
                        break;
                    }
            }
        return cells;
    }

    // Whether every corner of every cell lies inside the apron: the hole's jagged edge is always under it.
    public static bool CellsInsideApron(List<(int x, int z)> cells, CutRect apron, float originX, float originZ, float yawDeg, float terrainX, float terrainZ, float cellMetres)
    {
        foreach ((int x, int z) c in cells)
            for (int corner = 0; corner < 4; corner++)
            {
                float wx = terrainX + (c.x + (corner & 1)) * cellMetres, wz = terrainZ + (c.z + (corner >> 1)) * cellMetres;
                ToLocal(wx, wz, originX, originZ, yawDeg, out float lx, out float lz);
                if (!apron.Contains(lx, lz))
                    return false;
            }
        return true;
    }
}
