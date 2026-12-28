using System;
using NUnit.Framework;

// Free Shovel digging (docs/superpowers/specs/2026-12-27-free-digging-and-trenches-design.md): the pure rules for lowering and raising the ground's
// height points, the 2 m limits, loose earth slumping, a restored point, and the dug soil fading back to grass.
public class EarthworksRulesTests
{
    // EarthworksRules is in Homestead.Economy, which this test assembly references.
    static bool Dig(float[,] h, float[,] o, int x, int z) => EarthworksRules.Dig(h, o, x, z);
    static bool Build(float[,] h, float[,] o, int x, int z) => EarthworksRules.Build(h, o, x, z);

    static float[,] Flat(int n, float height)
    {
        var g = new float[n, n];
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
                g[z, x] = height;
        return g;
    }

    static void AssertNoStepTooSteep(float[,] h, float[,] o)
    {
        int n = h.GetLength(0);
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int qx = x + dx, qz = z + dz;
                        if ((dx == 0 && dz == 0) || qx < 0 || qz < 0 || qx >= n || qz >= n)
                            continue;
                        float limit = (dx != 0 && dz != 0 ? 0.75f * 1.41421f : 0.75f);
                        limit = Math.Max(limit, Math.Abs(o[z, x] - o[qz, qx]));
                        Assert.That(Math.Abs(h[z, x] - h[qz, qx]), Is.LessThanOrEqualTo(limit + 1e-4f), $"({x},{z})-({qx},{qz})");
                    }
    }

    [Test]
    public void DigLowersCentreTenCmAndNeighboursFive()
    {
        float[,] h = Flat(5, 10f), o = Flat(5, 10f);
        Assert.That(Dig(h, o, 2, 2), Is.True);
        Assert.That(h[2, 2], Is.EqualTo(9.9f).Within(1e-4f));
        Assert.That(h[1, 1], Is.EqualTo(9.95f).Within(1e-4f));
        Assert.That(h[2, 3], Is.EqualTo(9.95f).Within(1e-4f));
        Assert.That(h[0, 0], Is.EqualTo(10f).Within(1e-4f));
    }

    [Test]
    public void DigStopsTwoMetresDown()
    {
        float[,] h = Flat(9, 10f), o = Flat(9, 10f);
        for (int i = 0; i < 20; i++)
            Assert.That(Dig(h, o, 4, 4), Is.True, "dig " + (i + 1));
        Assert.That(h[4, 4], Is.EqualTo(8f).Within(1e-3f));
        Assert.That(Dig(h, o, 4, 4), Is.False, "the 21st: as deep as you can dig here");
        Assert.That(h[4, 4], Is.EqualTo(8f).Within(1e-3f));
    }

    [Test]
    public void BuildRaisesAndStopsTwoMetresUp()
    {
        float[,] h = Flat(9, 10f), o = Flat(9, 10f);
        Assert.That(Build(h, o, 4, 4), Is.True);
        Assert.That(h[4, 4], Is.EqualTo(10.1f).Within(1e-4f));
        Assert.That(h[3, 4], Is.EqualTo(10.05f).Within(1e-4f));
        for (int i = 1; i < 20; i++)
            Build(h, o, 4, 4);
        Assert.That(h[4, 4], Is.EqualTo(12f).Within(1e-3f));
        Assert.That(Build(h, o, 4, 4), Is.False);
    }

    [Test]
    public void DeepHoleBecomesABowlNotAShaft()
    {
        float[,] h = Flat(9, 10f), o = Flat(9, 10f);
        for (int i = 0; i < 20; i++)
            Dig(h, o, 4, 4);
        AssertNoStepTooSteep(h, o);
        Assert.That(h[4, 4], Is.EqualTo(8f).Within(1e-3f));
    }

    [Test]
    public void SlumpRespectsEachPointsOwnLimit()
    {
        float[,] h = Flat(5, 10f), o = Flat(5, 10f);
        h[2, 3] = 13f; o[2, 3] = 13f;   // a point 3 m higher beside the hole
        for (int i = 0; i < 20; i++)
            Dig(h, o, 2, 2);
        Assert.That(h[2, 3], Is.GreaterThanOrEqualTo(11f - 1e-4f), "never below its own original less 2 m");
    }

    [Test]
    public void NaturalSteepGroundIsLeftAlone()
    {
        float[,] h = Flat(7, 10f), o = Flat(7, 10f);
        for (int x = 0; x < 7; x++)
        {
            h[0, x] = 12f; o[0, x] = 12f;   // a natural 2 m step along the far edge, steeper than loose earth
        }
        Dig(h, o, 3, 5);
        Assert.That(h[0, 3], Is.EqualTo(12f).Within(1e-4f), "digging far off does not wear the ridge down");
    }

    [Test]
    public void RestoredWithinFiveCm()
    {
        Assert.That(EarthworksRules.IsRestored(10.04f, 10f), Is.True);
        Assert.That(EarthworksRules.IsRestored(9.96f, 10f), Is.True);
        Assert.That(EarthworksRules.IsRestored(10.06f, 10f), Is.False);
    }

    [Test]
    public void SoilFadesAfterThirtyDaysOverTen()
    {
        Assert.That(EarthworksRules.SoilWeight(0f), Is.EqualTo(1f));
        Assert.That(EarthworksRules.SoilWeight(30f), Is.EqualTo(1f));
        Assert.That(EarthworksRules.SoilWeight(35f), Is.EqualTo(0.5f).Within(1e-4f));
        Assert.That(EarthworksRules.SoilWeight(40f), Is.EqualTo(0f));
        Assert.That(EarthworksRules.SoilWeight(99f), Is.EqualTo(0f));
    }
}
