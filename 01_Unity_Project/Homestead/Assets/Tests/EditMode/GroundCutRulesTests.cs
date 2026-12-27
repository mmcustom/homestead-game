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

    // --- The sunken Saw Pit and Tanning Vat (2026-12-26, docs/superpowers/specs/2026-12-26-sunken-saw-pit-and-vat-design.md) ---

    static readonly string[] Pits = { GroundCutRules.SawPitShape, GroundCutRules.TanningVatShape, GroundCutRules.WellShape };   // the well since 2026-12-26 (the well shaft)

    [Test]
    public void TheSawPitAndVatShapes()
    {
        CutRect pit = GroundCutRules.DugRects(GroundCutRules.SawPitShape)[0];
        Assert.That(new[] { pit.minX, pit.maxX, pit.minZ, pit.maxZ }, Is.EqualTo(new[] { -1.5f, 1.5f, -0.55f, 0.55f }));
        CutRect vat = GroundCutRules.DugRects(GroundCutRules.TanningVatShape)[0];
        Assert.That(new[] { vat.minX, vat.maxX, vat.minZ, vat.maxZ }, Is.EqualTo(new[] { -0.8f, 0.8f, -0.45f, 0.45f }));
        Assert.That(GroundCutRules.FullDepth(GroundCutRules.SawPitShape), Is.EqualTo(1.8f));
        Assert.That(GroundCutRules.FullDepth(GroundCutRules.TanningVatShape), Is.EqualTo(0.8f));
        Assert.That(GroundCutRules.FullDepth(GroundCutRules.RootCellarShape), Is.EqualTo(RootCellarRules.FloorDepth));
        Assert.That(SawPitRules.PitDepth, Is.EqualTo(1.8f));
        Assert.That(TanningVatRules.PitDepth, Is.EqualTo(0.8f));
    }

    [Test]
    public void TheHoleEdgeIsAlwaysUnderTheRim()
    {
        foreach (string shape in Pits)
        {
            CutRect[] rects = GroundCutRules.HoleRects(shape);
            CutRect apron = GroundCutRules.ApronRect(shape);
            foreach (float yaw in new[] { 0f, 17f, 30f, 45f, 90f, 133f })
                foreach (float shift in new[] { 0f, 0.31f, 0.47f, 0.8f })
                {
                    float ox = 10f + shift, oz = -20f + shift * 0.6f;
                    List<(int x, int z)> cells = GroundCutRules.Cells(rects, ox, oz, yaw, -240f, -240f, Cell, 512);
                    Assert.That(cells.Count, Is.GreaterThan(0), shape);
                    Assert.That(GroundCutRules.CellsInsideApron(cells, apron, ox, oz, yaw, -240f, -240f, Cell), Is.True, $"{shape} yaw {yaw}, shift {shift}");
                }
            // Each placed piece's own reach (what placement keeps trees and buildings off) covers its rim.
            float reach = shape == GroundCutRules.SawPitShape ? SawPitRules.ReachMetres : shape == GroundCutRules.TanningVatShape ? TanningVatRules.ReachMetres : GroundCutRules.ReachOf(shape);
            Assert.That(reach, Is.GreaterThanOrEqualTo(Mathf.Sqrt(apron.maxX * apron.maxX + apron.maxZ * apron.maxZ) - 0.01f), shape);
        }
    }

    [Test]
    public void RingStripsLeaveTheHoleOpen()
    {
        foreach (string shape in Pits)
        {
            CutRect dug = GroundCutRules.DugRects(shape)[0];
            CutRect apron = GroundCutRules.ApronRect(shape);
            CutRect[] strips = GroundCutRules.RingStrips(shape);
            Assert.That(strips.Length, Is.EqualTo(4), shape);
            for (float x = apron.minX + 0.05f; x < apron.maxX; x += 0.1f)
                for (float z = apron.minZ + 0.05f; z < apron.maxZ; z += 0.1f)
                {
                    bool inDug = dug.Contains(x, z), inRing = InAny(strips, x, z);
                    Assert.That(inDug ^ inRing, Is.True, $"{shape} ({x:F2}, {z:F2}): in the hole or on the ring, never both or neither");
                }
        }
    }

    [Test]
    public void GuardsRingTheHole()
    {
        foreach (string shape in Pits)
        {
            CutRect dug = GroundCutRules.DugRects(shape)[0];
            CutRect[] guards = GroundCutRules.GuardRects(shape);
            Assert.That(guards.Length, Is.EqualTo(4), shape);
            foreach (CutRect g in guards)
            {
                Assert.That(Mathf.Min(g.maxX - g.minX, g.maxZ - g.minZ), Is.EqualTo(0.2f).Within(0.001f), shape + ": 0.2 m wide");
                bool outside = g.maxX <= dug.minX + 0.001f || g.minX >= dug.maxX - 0.001f || g.maxZ <= dug.minZ + 0.001f || g.minZ >= dug.maxZ - 0.001f;
                Assert.That(outside, Is.True, shape + ": outside the hole");
            }
            // Walking at the hole from any side meets a guard first: the points just outside each edge's middle lie on one.
            Assert.That(InAny(guards, dug.minX - 0.1f, 0f) && InAny(guards, dug.maxX + 0.1f, 0f) && InAny(guards, 0f, dug.minZ - 0.1f) && InAny(guards, 0f, dug.maxZ + 0.1f), Is.True, shape);
            Assert.That(InAny(guards, dug.minX - 0.1f, dug.minZ - 0.1f) && InAny(guards, dug.maxX + 0.1f, dug.maxZ + 0.1f), Is.True, shape + ": the corners closed too");
        }
    }

    // --- The well's shaft (2026-12-26, docs/superpowers/specs/2026-12-26-well-shaft-design.md) ---

    [Test]
    public void TheWellShape()
    {
        CutRect well = GroundCutRules.DugRects(GroundCutRules.WellShape)[0];
        Assert.That(new[] { well.minX, well.maxX, well.minZ, well.maxZ }, Is.EqualTo(new[] { -0.55f, 0.55f, -0.55f, 0.55f }));
        Assert.That(GroundCutRules.FullDepth(GroundCutRules.WellShape, 6.2f), Is.EqualTo(6.2f), "the well's own depth to water");
        Assert.That(GroundCutRules.FullDepth(GroundCutRules.WellShape, 0f), Is.EqualTo(4.5f), "a well from before depth existed");
        Assert.That(GroundCutRules.WellLegacyDepth, Is.EqualTo(4.5f));
        Assert.That(GroundCutRules.FullDepth(GroundCutRules.SawPitShape, 6.2f), Is.EqualTo(1.8f), "the pits keep their own depths");
    }

    [Test]
    public void WellsKeepOffOtherRims()
    {
        float well = GroundCutRules.ReachOf(GroundCutRules.WellShape);
        Assert.That(GroundCutRules.Spacing(GroundCutRules.WellShape, GroundCutRules.SawPitShape, 1.5f), Is.EqualTo(well + GroundCutRules.ReachOf(GroundCutRules.SawPitShape)).Within(1e-4f));
        Assert.That(GroundCutRules.Spacing(GroundCutRules.WellShape, null, 1.5f), Is.EqualTo(well + 1.5f).Within(1e-4f));
        Assert.That(GroundCutRules.Spacing(null, GroundCutRules.WellShape, 1.5f), Is.EqualTo(well + 1.5f).Within(1e-4f));
    }
}
