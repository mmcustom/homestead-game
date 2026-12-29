using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Auto-routed conduit trenches (2026-12-28, docs/superpowers/specs/2026-12-28-auto-routed-conduit-trench-design.md; Mike: "the trench gets laid out
// automatically once we mount the panels, from panel A to panel B"). TrenchRouter finds a line between two trench ends around whatever is blocked, within
// the trench rules. TrenchRouter is in Homestead.Economy.
public class TrenchRouterTests
{
    static bool Clear(List<(float x, float z)> p, Func<float, float, bool> blocked)
    {
        for (int i = 1; i < p.Count; i++)
            for (float f = 0f; f <= 1f; f += 0.01f)
                if (blocked(Mathf.Lerp(p[i - 1].x, p[i].x, f), Mathf.Lerp(p[i - 1].z, p[i].z, f)))
                    return false;
        return true;
    }

    [Test]
    public void OpenGroundIsOneStraightLeg()
    {
        var p = TrenchRouter.Route((0f, 0f), (20f, 0f), (x, z) => false, out string why);
        Assert.That(why, Is.Null);
        Assert.That(p.Count, Is.EqualTo(2));
        Assert.That(p[0], Is.EqualTo((0f, 0f)));
        Assert.That(p[1], Is.EqualTo((20f, 0f)));
    }

    [Test]
    public void GoesAroundABlockAndNeverThroughIt()
    {
        Func<float, float, bool> wall = (x, z) => x > 8f && x < 12f && z > -5f && z < 5f;
        var p = TrenchRouter.Route((0f, 0f), (20f, 0f), wall, out string why);
        Assert.That(why, Is.Null);
        Assert.That(p.Count, Is.InRange(3, 10));
        Assert.That(Clear(p, wall), Is.True, "no leg runs through the block");
        Assert.That(TrenchRules.LayoutProblem(p), Is.Null, "it may be staked");
        Assert.That(TrenchRules.Length(p), Is.LessThan(35f), "and it goes round close, not the long way");
    }

    [Test]
    public void WalledInSaysNoWay()
    {
        Func<float, float, bool> ring = (x, z) => { float r = Mathf.Sqrt((x - 20f) * (x - 20f) + z * z); return r > 3f && r < 4f; };
        Assert.That(TrenchRouter.Route((0f, 0f), (20f, 0f), ring, out string why), Is.Null);
        Assert.That(why, Is.EqualTo(TrenchRouter.NoWay));
    }

    [Test]
    public void TooFarSaysTooLong()
    {
        Assert.That(TrenchRouter.Route((0f, 0f), (160f, 0f), (x, z) => false, out string why), Is.Null);
        Assert.That(why, Is.EqualTo(TrenchRules.TooLong));
    }

    [Test]
    public void EndsCloseTogetherStillMakeAValidTrenchOrAReason()
    {
        var p = TrenchRouter.Route((0f, 0f), (1.5f, 0f), (x, z) => false, out string why);
        if (p != null)
            Assert.That(TrenchRules.LayoutProblem(p), Is.Null);
        else
            Assert.That(why, Is.Not.Null.And.Not.Empty);
    }

    // Review I1 (2026-12-28): the world's check is costly (physics), so the router asks it once per spot, not once per look.
    [Test]
    public void EachSpotIsAskedOnce()
    {
        var asked = new Dictionary<(int, int), int>();
        Func<float, float, bool> wall = (x, z) =>
        {
            var key = ((int)Math.Round(x * 4f), (int)Math.Round(z * 4f));
            asked[key] = asked.TryGetValue(key, out int n) ? n + 1 : 1;
            return x > 8f && x < 12f && z > -15f && z < 15f;
        };
        TrenchRouter.Route((0f, 0f), (40f, 0f), wall, out _);
        foreach (var kv in asked)
            Assert.That(kv.Value, Is.EqualTo(1), $"asked about {kv.Key} {kv.Value} times");
    }

    [Test]
    public void AZigZagCourseKeepsWithinTheBends()
    {
        // Three staggered walls force the line to weave; it must still have legs of a metre or more and at most 8 bends, or say why.
        Func<float, float, bool> walls = (x, z) =>
            (x > 5f && x < 6f && z > -10f && z < 4f) || (x > 12f && x < 13f && z > -4f && z < 10f) || (x > 19f && x < 20f && z > -10f && z < 4f);
        var p = TrenchRouter.Route((0f, 0f), (26f, 0f), walls, out string why);
        Assert.That(p, Is.Not.Null, why);
        Assert.That(Clear(p, walls), Is.True);
        Assert.That(TrenchRules.LayoutProblem(p), Is.Null);
    }
}
