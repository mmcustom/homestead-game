using System.Collections.Generic;
using NUnit.Framework;

// Trenches (docs/superpowers/specs/2026-12-27-free-digging-and-trenches-design.md): cable and pipe depths, blows and Dirt, the layout limits, a
// trench cut into whole-metre stretches, each stretch's cut (its hole cells always under its dirt apron, at any turn and at bends), and the earth ramps
// at both ends. TrenchRules is in Homestead.Economy.
public class TrenchRulesTests
{
    static List<(float x, float z)> Pts(params float[] xz)
    {
        var list = new List<(float x, float z)>();
        for (int i = 0; i < xz.Length; i += 2)
            list.Add((xz[i], xz[i + 1]));
        return list;
    }

    [Test]
    public void DepthsBlowsAndDirtByKind()
    {
        Assert.That(TrenchRules.Depth(TrenchRules.Kind.Cable), Is.EqualTo(0.6f));
        Assert.That(TrenchRules.Depth(TrenchRules.Kind.Pipe), Is.EqualTo(1.0f));
        Assert.That(TrenchRules.Blows(TrenchRules.Kind.Cable), Is.EqualTo(6));
        Assert.That(TrenchRules.Blows(TrenchRules.Kind.Pipe), Is.EqualTo(10));
        Assert.That(TrenchRules.DirtPerMetre(TrenchRules.Kind.Cable), Is.EqualTo(3));
        Assert.That(TrenchRules.DirtPerMetre(TrenchRules.Kind.Pipe), Is.EqualTo(5));
        Assert.That(TrenchRules.Width, Is.EqualTo(0.45f));
    }

    [Test]
    public void LayoutRules()
    {
        var tenPoints = new List<(float x, float z)>();
        for (int i = 0; i < 11; i++)   // 11 points: 9 bends, one more than may be
            tenPoints.Add((i * 3f, (i % 2) * 3f));
        Assert.That(TrenchRules.LayoutProblem(tenPoints), Is.EqualTo("too many bends"));
        Assert.That(TrenchRules.LayoutProblem(Pts(0, 0, 0, 5, 0.8f, 5)), Is.EqualTo("each stretch must be at least 1 m"));
        // Auto-routed trenches (2026-12-28): 150 m, as the buried-utilities design.
        Assert.That(TrenchRules.LayoutProblem(Pts(0, 0, 0, 76, 75, 76)), Is.EqualTo("a trench can be at most 150 m"));
        Assert.That(TrenchRules.LayoutProblem(Pts(0, 0, 0, 74, 74, 74)), Is.Null, "148 m is fine");
        Assert.That(TrenchRules.LayoutProblem(Pts(0, 0, 6, 6, 6, 0, 0, 6)), Is.EqualTo("the trench can't cross itself"));
        Assert.That(TrenchRules.LayoutProblem(Pts(0, 0)), Is.EqualTo("a trench needs a start and an end"));
        Assert.That(TrenchRules.LayoutProblem(Pts(0, 0, 0, 5, 4, 5)), Is.Null, "an L of 5 m and 4 m");
        Assert.That(TrenchRules.Length(Pts(0, 0, 0, 5, 4, 5)), Is.EqualTo(9f).Within(1e-4f));
    }

    [Test]
    public void StretchesAreWholeMetresWithTheRemainderKept()
    {
        List<TrenchRules.Stretch> a = TrenchRules.Stretches(Pts(0, 0, 0, 5.3f));
        Assert.That(a.Count, Is.EqualTo(5));
        Assert.That(a[4].length, Is.EqualTo(1.3f).Within(1e-4f));
        List<TrenchRules.Stretch> b = TrenchRules.Stretches(Pts(0, 0, 0, 5.6f));
        Assert.That(b.Count, Is.EqualTo(6));
        Assert.That(b[5].length, Is.EqualTo(0.6f).Within(1e-4f));
        Assert.That(b[0].startEnd && b[5].finishEnd, Is.True);
        Assert.That(b[1].startEnd || b[1].finishEnd, Is.False);
        Assert.That(b[0].cz, Is.EqualTo(0.5f).Within(1e-4f), "a metre's middle");
        Assert.That(b[0].yaw, Is.EqualTo(0f).Within(1e-3f), "along +Z: local +Z runs from the start toward the end");
        List<TrenchRules.Stretch> l = TrenchRules.Stretches(Pts(0, 0, 0, 5, 4, 5));
        Assert.That(l.Count, Is.EqualTo(9));
        Assert.That(l[5].leg, Is.EqualTo(1));
        Assert.That(l[5].yaw, Is.EqualTo(90f).Within(1e-3f), "the second leg runs along +X");
    }

    static void AssertCovered(TrenchRules.Stretch s, string what)
    {
        const float cell = 480f / 512f;
        List<(int x, int z)> cells = GroundCutRules.Cells(TrenchRules.HoleRects(s), s.cx, s.cz, s.yaw, 0f, 0f, cell, 512);
        Assert.That(cells.Count, Is.GreaterThan(0), what + ": the stretch opens the ground");
        Assert.That(GroundCutRules.CellsInsideApron(cells, TrenchRules.Apron(s), s.cx, s.cz, s.yaw, 0f, 0f, cell), Is.True, what);
    }

    [Test]
    public void EveryHoleCellSitsUnderTheApronAtAnyTurnAndAtBends()
    {
        foreach (float yaw in new[] { 0f, 17f, 45f, 73f })
        {
            float r = yaw * 3.14159265f / 180f;
            var leg = Pts(100.3f, 200.7f, 100.3f + 6f * (float)System.Math.Sin(r), 200.7f + 6f * (float)System.Math.Cos(r));
            foreach (TrenchRules.Stretch s in TrenchRules.Stretches(leg))
                AssertCovered(s, "yaw " + yaw);
        }
        List<TrenchRules.Stretch> l = TrenchRules.Stretches(Pts(100.3f, 200.7f, 104.1f, 205.2f, 110.2f, 203.9f));
        foreach (TrenchRules.Stretch s in l)
            AssertCovered(s, "bent trench, leg " + s.leg);
    }

    [Test]
    public void RingStripsLeaveTheDugRectOpenAndCoverItsSides()
    {
        TrenchRules.Stretch s = TrenchRules.Stretches(Pts(0, 0, 0, 3))[1];
        CutRect dug = TrenchRules.Dug(s);
        foreach (CutRect strip in TrenchRules.RingStrips(s, false, false))
            Assert.That(strip.Contains(0f, 0f), Is.False, "nothing over the trench itself");
        Assert.That(TrenchRules.RingStrips(s, false, false).Length, Is.EqualTo(4), "a lone open stretch: both sides and both ends");
        Assert.That(TrenchRules.RingStrips(s, true, true).Length, Is.EqualTo(2), "between open neighbours: the two sides");
        Assert.That(dug.maxX - dug.minX, Is.EqualTo(0.45f).Within(1e-4f));
    }

    [Test]
    public void RampsRiseToTheGroundAtBothEnds()
    {
        List<TrenchRules.Stretch> s = TrenchRules.Stretches(Pts(0, 0, 0, 4));
        TrenchRules.Stretch last = s[3], first = s[0], middle = s[1];
        Assert.That(TrenchRules.FloorY(last, TrenchRules.Kind.Pipe, 0.5f), Is.EqualTo(0f).Within(1e-4f), "at the trench's end");
        Assert.That(TrenchRules.FloorY(last, TrenchRules.Kind.Pipe, -0.5f), Is.EqualTo(-0.8391f).Within(1e-3f), "a metre in: tan 40 degrees");
        Assert.That(TrenchRules.FloorY(first, TrenchRules.Kind.Pipe, -0.5f), Is.EqualTo(0f).Within(1e-4f), "at its start");
        Assert.That(TrenchRules.FloorY(middle, TrenchRules.Kind.Pipe, 0f), Is.EqualTo(-1f).Within(1e-4f));
        Assert.That(TrenchRules.FloorY(middle, TrenchRules.Kind.Cable, 0f), Is.EqualTo(-0.6f).Within(1e-4f));
        Assert.That(TrenchRules.FloorY(first, TrenchRules.Kind.Cable, 0.5f), Is.EqualTo(-0.6f).Within(1e-4f), "a cable ramp is full depth within the metre");
    }

    [Test]
    public void DirtForAStretchFollowsItsLength()
    {
        List<TrenchRules.Stretch> s = TrenchRules.Stretches(Pts(0, 0, 0, 5.3f));
        Assert.That(TrenchRules.DirtFor(s[0], TrenchRules.Kind.Cable), Is.EqualTo(3));
        Assert.That(TrenchRules.DirtFor(s[4], TrenchRules.Kind.Pipe), Is.EqualTo(7), "1.3 m of pipe trench: 6.5, rounded");
    }
}
