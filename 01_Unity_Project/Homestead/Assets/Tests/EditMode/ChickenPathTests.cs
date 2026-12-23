using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

// Playtest 2026-12-23: free-range hens slid along still pecking, and walked straight through a wattle garden fence.
// A hen only walks a leg whose straight line crosses no fence, and goes home by the legs she came, so she never cuts through one.
public class ChickenPathTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static FenceRules.Segment Seg(float ax, float az, float bx, float bz, FenceRules.Type type = FenceRules.Type.Wattle) =>
        new FenceRules.Segment { a = new FenceRules.Point(ax, az), b = new FenceRules.Point(bx, bz), type = type };

    static FenceRules.Point P(float x, float z) => new FenceRules.Point(x, z);

    [Test]
    public void AWalkAcrossAFenceLineCrossesItAndOneBesideItDoesNot()
    {
        var fences = new List<FenceRules.Segment> { Seg(0f, -2f, 0f, 2f) };
        Assert.That(FenceRules.PathCrosses(fences, P(-1f, 0f), P(1f, 0f)), Is.True, "straight through the panel");
        Assert.That(FenceRules.PathCrosses(fences, P(-1f, 3f), P(1f, 3f)), Is.False, "past its end");
        Assert.That(FenceRules.PathCrosses(fences, P(-1f, -1f), P(-1f, 1f)), Is.False, "alongside it");
        Assert.That(FenceRules.PathCrosses(new List<FenceRules.Segment>(), P(-1f, 0f), P(1f, 0f)), Is.False);
    }

    [Test]
    public void ACrossingFenceCatchesAWalkThroughAClosedGarden()
    {
        // A 4 m garden ring: both ends of the walk are outside it, so the old inside/outside check let the hen cut straight through.
        var ring = new List<FenceRules.Segment> { Seg(-2f, -2f, 2f, -2f), Seg(2f, -2f, 2f, 2f), Seg(2f, 2f, -2f, 2f), Seg(-2f, 2f, -2f, -2f) };
        Assert.That(FenceRules.PathCrosses(ring, P(-5f, 0f), P(5f, 0f)), Is.True);
        Assert.That(FenceRules.PathCrosses(ring, P(-5f, 3f), P(5f, 3f)), Is.False, "round the top of it");
    }

    [Test]
    public void TheTrailKeepsOnlyTheLegsHomeNeeds()
    {
        System.Func<string, string, bool> clear = (from, to) => from == "A";   // from A every spot is in sight; from nowhere else
        var trail = new List<string>();
        FreeRangeRules.AddToTrail(trail, "A", clear);
        Assert.That(trail, Is.EqualTo(new[] { "A" }));
        FreeRangeRules.AddToTrail(trail, "B", clear);
        FreeRangeRules.AddToTrail(trail, "C", clear);
        Assert.That(trail, Is.EqualTo(new[] { "A", "C" }), "C is in sight of A: the hen can walk straight back to A, so B goes");

        System.Func<string, string, bool> never = (from, to) => false;
        var winding = new List<string> { "A", "B" };
        FreeRangeRules.AddToTrail(winding, "C", never);
        Assert.That(winding, Is.EqualTo(new[] { "A", "B", "C" }), "nothing in sight: every leg is kept");
    }

    // Goats only walk within their pen, but an L-shaped pen (or a fence run into it) let them cut across a fence the same way.
    [Test]
    public void PennedGoatsDoNotWalkThroughAFenceEither()
    {
        string herd = SourceText("Scripts/World/GoatHerd.cs");
        StringAssert.Contains("!CrossesShed(from, p) && FreeRangeRoam.ClearPath(from, p, false)", herd);
    }

    [Test]
    public void TheFlockChecksItsLegsWalksHomeByItsTrailAndKeepsWalking()
    {
        string flock = SourceText("Scripts/World/CoopFlock.cs");
        StringAssert.Contains("FreeRangeRoam.ClearPath(", flock);
        StringAssert.Contains("FreeRangeRules.AddToTrail(b.trail", flock);
        StringAssert.Contains("KeepPlaying(b, \"walk\")", flock, "a dropped cross-fade to walk is retried while she walks");
        string roam = SourceText("Scripts/World/FreeRangeRoam.cs");
        StringAssert.Contains("public static bool ClearPath(Vector3 from, Vector3 to, bool hopsWattle)", roam);
        StringAssert.Contains("FenceRules.PathCrosses(", roam);
    }
}
