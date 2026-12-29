using System;
using System.Collections.Generic;
using NUnit.Framework;

// Dug ponds (2026-12-29, docs/superpowers/specs/2026-12-29-dug-ponds-design.md; Mike: "lets go with ponds"). PondRules finds the ponds that dug ground
// holds: an 8-connected priority flood from the window's border, kept only where a component holds a dug point. PondRules is in Homestead.Economy.
public class PondRulesTests
{
    const float Ground = 10f;

    sealed class G
    {
        public float[] h; public bool[] dug; public int w, d;
        public float this[int x, int z] { get => h[z * w + x]; set => h[z * w + x] = value; }
    }

    static G Grid(int w, int d, Func<int, int, float> ground, Func<int, int, float> cut = null)
    {
        var g = new G { w = w, d = d, h = new float[w * d], dug = new bool[w * d] };
        for (int z = 0; z < d; z++)
            for (int x = 0; x < w; x++)
            {
                float c = cut != null ? cut(x, z) : 0f;
                g.h[z * w + x] = ground(x, z) - c;
                g.dug[z * w + x] = c > 0f;
            }
        return g;
    }

    static Func<int, int, float> Hole(int x0, int x1, int z0, int z1, float depth) =>
        (x, z) => x >= x0 && x <= x1 && z >= z0 && z <= z1 ? depth : 0f;

    static List<PondRules.Basin> Find(G g) => PondRules.Find(g.h, g.dug, g.w, g.d);

    [Test]
    public void BowlHoldsToItsRim()
    {
        var g = Grid(15, 15, (x, z) => Ground, Hole(4, 10, 4, 10, 1f));
        var ponds = Find(g);
        Assert.That(ponds.Count, Is.EqualTo(1));
        Assert.That(ponds[0].spill, Is.EqualTo(10f).Within(0.001f));
        Assert.That(ponds[0].bottom, Is.EqualTo(9f).Within(0.001f));
        Assert.That(ponds[0].points.Count, Is.EqualTo(49));
    }

    [Test]
    public void SlopeHoldsOnlyItsLowSide()
    {
        var g = Grid(15, 15, (x, z) => Ground + 0.2f * x, (x, z) => x >= 4 && x <= 10 && z >= 4 && z <= 10 ? 1.2f : 0f);
        var ponds = Find(g);
        Assert.That(ponds.Count, Is.EqualTo(1));
        Assert.That(ponds[0].spill, Is.EqualTo(Ground + 0.2f * 3).Within(0.001f));
        Assert.That(ponds[0].points.Count, Is.LessThan(49));
        Assert.That(ponds[0].points.Count, Is.EqualTo(35));
    }

    [Test]
    public void OpenSideHoldsNothing()
    {
        var g = Grid(15, 15, (x, z) => Ground, Hole(4, 10, 0, 10, 1f));
        Assert.That(Find(g), Is.Empty);
    }

    [Test]
    public void TooSmallIsNotAPond()
    {
        var g = Grid(15, 15, (x, z) => Ground, Hole(6, 7, 6, 7, 1f));
        Assert.That(Find(g), Is.Empty);
    }

    [Test]
    public void TooShallowIsNotAPond()
    {
        var g = Grid(15, 15, (x, z) => Ground, Hole(4, 10, 4, 10, 0.4f));
        Assert.That(Find(g), Is.Empty);
    }

    [Test]
    public void NaturalHollowAloneIsNotAPond()
    {
        var g = Grid(15, 15, (x, z) => Ground - Hole(4, 10, 4, 10, 1f)(x, z));
        Assert.That(Find(g), Is.Empty);
    }

    [Test]
    public void TwoHolesJoinedAreOnePond()
    {
        Func<int, int, float> a = Hole(3, 5, 4, 10, 1f), b = Hole(9, 11, 4, 10, 1f), channel = Hole(6, 8, 7, 7, 0.6f);
        var g = Grid(15, 15, (x, z) => Ground, (x, z) => Math.Max(a(x, z), Math.Max(b(x, z), channel(x, z))));
        Assert.That(Find(g).Count, Is.EqualTo(1));
    }

    // --- Water arithmetic (Task 2) ---

    [Test]
    public void CapacityOfABowl()
    {
        var g = Grid(15, 15, (x, z) => Ground, Hole(4, 10, 4, 10, 1f));
        var b = Find(g)[0];
        Assert.That(PondRules.Capacity(b, g.h), Is.EqualTo(49 * PondRules.Cell * PondRules.Cell * 1f).Within(0.01f));
        Assert.That(PondRules.Area(b), Is.EqualTo(49 * PondRules.Cell * PondRules.Cell).Within(0.001f));
    }

    [Test]
    public void HeightForHalfTheVolumeIsHalfway()
    {
        var g = Grid(15, 15, (x, z) => Ground, Hole(4, 10, 4, 10, 1f));
        var b = Find(g)[0];
        float half = PondRules.Capacity(b, g.h) / 2f;
        Assert.That(PondRules.HeightForVolume(b, g.h, half), Is.EqualTo(9.5f).Within(0.01f));
        Assert.That(PondRules.HeightForVolume(b, g.h, 0f), Is.EqualTo(9f).Within(0.01f));
        Assert.That(PondRules.HeightForVolume(b, g.h, 1e6f), Is.EqualTo(10f).Within(0.01f));
    }

    [Test]
    public void RainWithCatchment()
    {
        Assert.That(PondRules.RainVolume(4f, 10f, 2f), Is.EqualTo(0.12f).Within(0.0001f));
    }

    // --- The water's surface (Task 4) ---

    [Test]
    public void BowlSurfaceCoversItsCells()
    {
        var g = Grid(15, 15, (x, z) => Ground, Hole(4, 10, 4, 10, 1f));
        var b = Find(g)[0];
        var (vertices, triangles) = PondRules.SurfaceMesh(b, g.w, 9.6f);
        Assert.That(triangles.Count, Is.EqualTo(64 * 2 * 3));
        foreach (var v in vertices)
            Assert.That(v.y, Is.EqualTo(9.6f));
        Assert.That(vertices.Count, Is.EqualTo(9 * 9)); // shared between quads
    }

    [Test]
    public void NoQuadOverLowerGroundBeyondTheRim()
    {
        var g = Grid(15, 15, (x, z) => Ground + 0.2f * x, (x, z) => x >= 4 && x <= 10 && z >= 4 && z <= 10 ? 1.2f : 0f);
        var b = Find(g)[0];
        var inPond = new HashSet<int>(b.points);
        var (vertices, triangles) = PondRules.SurfaceMesh(b, g.w, b.spill);
        for (int t = 0; t < triangles.Count; t++)
        {
            var v = vertices[triangles[t]];
            int x = (int)Math.Round(v.x / PondRules.Cell), z = (int)Math.Round(v.z / PondRules.Cell);
            Assert.That(inPond.Contains(z * g.w + x) || g[x, z] >= b.spill - 0.0001f, Is.True, $"corner {x},{z} below the water outside the pond");
        }
    }

    // --- Final review fixes ---

    [Test]
    public void OverlappingWindowsMergeSoAPondIsFloodedOnce()
    {
        var merged = PondRules.MergeWindows(new List<(int, int, int, int)> { (0, 0, 20, 20), (15, 0, 40, 20), (100, 100, 110, 110), (35, 18, 50, 30) });
        Assert.That(merged.Count, Is.EqualTo(2));
        Assert.That(merged, Does.Contain((0, 0, 50, 30)));
        Assert.That(merged, Does.Contain((100, 100, 110, 110)));
    }

    [Test]
    public void ShownWaterStaysJustBelowTheRim()
    {
        Assert.That(PondRules.ShownHeight(10f, 10f), Is.EqualTo(10f - PondRules.RimGap).Within(0.0001f));
        Assert.That(PondRules.ShownHeight(9.5f, 10f), Is.EqualTo(9.5f));
        Assert.That(PondRules.RimGap, Is.EqualTo(0.03f));
    }

    [Test]
    public void HeapSplitsOneIntoTwo()
    {
        Func<int, int, float> hole = Hole(4, 10, 4, 18, 1f);
        var g = Grid(15, 23, (x, z) => Ground, (x, z) => z == 11 ? 0f : hole(x, z));
        var ponds = Find(g);
        Assert.That(ponds.Count, Is.EqualTo(2));
        Assert.That(ponds[0].points.Count, Is.EqualTo(49));
        Assert.That(ponds[1].points.Count, Is.EqualTo(49));
    }
}
