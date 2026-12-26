using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Terrain digging T1 (2026-12-24, docs/superpowers/specs/2026-12-24-terrain-digging-design.md): the sunken Root Cellar's shape (RootCellarRules) and the
// rules for the hole it cuts in the terrain (GroundCutRules). Both are pure (Homestead.Economy).
public class GroundCutRulesTests
{
    const float Cell = 480f / 512f;

    static bool InAny(CutRect[] rects, float x, float z)
    {
        foreach (CutRect r in rects)
            if (x >= r.minX && x <= r.maxX && z >= r.minZ && z <= r.maxZ)
                return true;
        return false;
    }

    [Test]
    public void DepthGrowsWithProgress()
    {
        Assert.That(GroundCutRules.DepthAt(0f, 1.8f), Is.EqualTo(0f));
        Assert.That(GroundCutRules.DepthAt(0.5f, 1.8f), Is.EqualTo(0.9f).Within(1e-5f));
        Assert.That(GroundCutRules.DepthAt(1.2f, 1.8f), Is.EqualTo(1.8f).Within(1e-5f));
    }

    [Test]
    public void TheCellarCutCoversPassageAndRoom()
    {
        CutRect[] rects = GroundCutRules.HoleRects(GroundCutRules.RootCellarShape);
        Assert.That(InAny(rects, 0f, 0.9f), Is.True, "the passage");
        Assert.That(InAny(rects, 0f, -2f), Is.True, "the room");
        Assert.That(InAny(rects, 2.5f, 0f), Is.False);
    }

    [Test]
    public void CellsTurnWithTheBuilding()
    {
        CutRect[] rects = GroundCutRules.HoleRects(GroundCutRules.RootCellarShape);
        List<(int x, int z)> straight = GroundCutRules.Cells(rects, 0f, 0f, 0f, -240f, -240f, Cell, 512);
        List<(int x, int z)> turned = GroundCutRules.Cells(rects, 0f, 0f, 90f, -240f, -240f, Cell, 512);
        Assert.That(turned.Count, Is.EqualTo(straight.Count).Within(straight.Count / 10 + 2));
        // Local (0, -2) at yaw 90 is world (-2, 0): its cell is cut.
        int cx = Mathf.FloorToInt((-2f + 240f) / Cell), cz = Mathf.FloorToInt((0f + 240f) / Cell);
        bool near = false;
        foreach ((int x, int z) c in turned)
            if (Mathf.Abs(c.x - cx) <= 1 && Mathf.Abs(c.z - cz) <= 1)
                near = true;
        Assert.That(near, Is.True);
    }

    [Test]
    public void TheHoleEdgeIsAlwaysUnderTheApron()
    {
        CutRect[] rects = GroundCutRules.HoleRects(GroundCutRules.RootCellarShape);
        CutRect apron = GroundCutRules.ApronRect(GroundCutRules.RootCellarShape);
        foreach (float yaw in new[] { 0f, 17f, 45f, 90f, 133f, 270f })
            foreach (float shift in new[] { 0f, 0.31f, 0.47f, 0.8f })
            {
                float ox = 10f + shift, oz = -20f + shift * 0.6f;
                List<(int x, int z)> cells = GroundCutRules.Cells(rects, ox, oz, yaw, -240f, -240f, Cell, 512);
                Assert.That(cells.Count, Is.GreaterThanOrEqualTo(8), "about 11 square metres of passage and room, 0.88 square metres a cell");
                Assert.That(GroundCutRules.CellsInsideApron(cells, apron, ox, oz, yaw, -240f, -240f, Cell), Is.True, $"yaw {yaw}, shift {shift}");
            }
    }

    // Play check (2026-12-24): a cell only partly over the dug-out was left closed, so a sliver of grass lay over the passage's first steps. Every cell that
    // reaches over the dug-out (the passage and the room, without the margin) is opened, at any turn and any offset on the cell grid.
    [Test]
    public void NoGroundIsLeftOverTheDugOut()
    {
        CutRect[] dug = GroundCutRules.DugRects(GroundCutRules.RootCellarShape);
        CutRect[] rects = GroundCutRules.HoleRects(GroundCutRules.RootCellarShape);
        foreach (float yaw in new[] { 0f, 17f, 45f, 90f, 133f, 270f })
            foreach (float shift in new[] { 0f, 0.31f, 0.47f, 0.8f })
            {
                float ox = 10f + shift, oz = -20f + shift * 0.6f;
                var open = new HashSet<(int x, int z)>(GroundCutRules.Cells(rects, ox, oz, yaw, -240f, -240f, Cell, 512));
                foreach (CutRect r in dug)
                    for (float lx = r.minX + 0.01f; lx < r.maxX; lx += 0.1f)
                        for (float lz = r.minZ + 0.01f; lz < r.maxZ; lz += 0.1f)
                        {
                            GroundCutRules.ToWorld(lx, lz, ox, oz, yaw, out float wx, out float wz);
                            var cell = (Mathf.FloorToInt((wx + 240f) / Cell), Mathf.FloorToInt((wz + 240f) / Cell));
                            Assert.That(open.Contains(cell), Is.True, $"yaw {yaw}, shift {shift}: ground left over the dug-out at ({lx:0.00}, {lz:0.00})");
                        }
            }
    }

    [Test]
    public void CellsOutsideTheTerrainAreLeftOut()
    {
        CutRect[] rects = GroundCutRules.HoleRects(GroundCutRules.RootCellarShape);
        List<(int x, int z)> cells = GroundCutRules.Cells(rects, -239.5f, -239.5f, 0f, -240f, -240f, Cell, 512);
        foreach ((int x, int z) c in cells)
            Assert.That(c.x >= 0 && c.z >= 0 && c.x < 512 && c.z < 512, Is.True);
    }

    [Test]
    public void NineStepsDownToTheFloor()
    {
        Assert.That(RootCellarRules.FloorYAt(RootCellarRules.DoorFaceZ), Is.EqualTo(0f));
        Assert.That(RootCellarRules.FloorYAt(-2f), Is.EqualTo(-1.8f).Within(1e-5f));
        Assert.That(RootCellarRules.Steps * RootCellarRules.StepRise, Is.EqualTo(RootCellarRules.FloorDepth).Within(1e-5f));
        float last = 0f;
        for (float z = RootCellarRules.DoorFaceZ; z > RootCellarRules.PassageBackZ - 0.5f; z -= 0.05f)
        {
            float y = RootCellarRules.FloorYAt(z);
            Assert.That(y, Is.LessThanOrEqualTo(last + 1e-5f), "only ever down, going in");
            Assert.That(last - y, Is.LessThanOrEqualTo(RootCellarRules.StepRise + 1e-4f), "never more than one step at a time");
            last = y;
        }
    }

    [Test]
    public void OldCellarKeepsItsDoorway()
    {
        Assert.That(RootCellarRules.DoorFaceZ, Is.EqualTo(1.4f), "where the old stone front was, so a saved cellar's door does not move");
    }

    [Test]
    public void TheShelvesAnswerFromInside()
    {
        Assert.That(RootCellarRules.IsInside(0f, -3f), Is.True, "the room");
        Assert.That(RootCellarRules.IsInside(0f, 0f), Is.True, "on the steps");
        Assert.That(RootCellarRules.IsInside(0f, 2.5f), Is.False);
        Assert.That(RootCellarRules.IsInside(1.5f, -3f), Is.False);
    }
}
