using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

// A fence run up to a structure's walls closes a ring with them (Mike, 2026-12-23): a garden fenced on three sides against a barn is protected, the wall
// standing in for the fourth side. A wall keeps deer out as well as rabbits.
public class FenceWallRingTests
{
    static FenceRules.Point P(float x, float z) => new FenceRules.Point(x, z);

    static FenceRules.Segment S(float ax, float az, float bx, float bz, FenceRules.Type type) =>
        new FenceRules.Segment { a = P(ax, az), b = P(bx, bz), type = type };

    static FenceRules.Wall Box(float x0, float z0, float x1, float z1) =>
        new FenceRules.Wall { a = P(x0, z0), b = P(x1, z0), c = P(x1, z1), d = P(x0, z1) };

    // Three sides of a garden east of a building that stands on x 0..4, z 0..4.
    static List<FenceRules.Segment> EastGarden(FenceRules.Type type) => new List<FenceRules.Segment>
    {
        S(4f, 1f, 7f, 1f, type),
        S(7f, 1f, 7f, 3f, type),
        S(7f, 3f, 4f, 3f, type),
    };

    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void AFenceClosedOnAWallKeepsRabbitsOut()
    {
        var walls = new List<FenceRules.Wall> { Box(0f, 0f, 4f, 4f) };
        Assert.That(FenceRules.ProtectionAt(EastGarden(FenceRules.Type.Wattle), P(5.5f, 2f)).rabbits, Is.False, "no wall, no ring");
        FenceRules.Protection p = FenceRules.ProtectionAt(EastGarden(FenceRules.Type.Wattle), P(5.5f, 2f), walls);
        Assert.That(p.rabbits, Is.True);
        Assert.That(p.deer, Is.False, "deer still jump the wattle");
    }

    [Test]
    public void DeerFenceAndAWallKeepDeerOut()
    {
        var walls = new List<FenceRules.Wall> { Box(0f, 0f, 4f, 4f) };
        FenceRules.Protection p = FenceRules.ProtectionAt(EastGarden(FenceRules.Type.Deer), P(5.5f, 2f), walls);
        Assert.That(p.rabbits, Is.True);
        Assert.That(p.deer, Is.True);
        Assert.That(FenceRules.ProtectionAt(EastGarden(FenceRules.Type.Deer), P(9f, 2f), walls).rabbits, Is.False, "outside the garden");
    }

    [Test]
    public void OneEndOnTheWallIsNotARing()
    {
        var walls = new List<FenceRules.Wall> { Box(0f, 0f, 4f, 4f) };
        var fences = new List<FenceRules.Segment> { S(4f, 1f, 7f, 1f, FenceRules.Type.Deer), S(7f, 1f, 7f, 3f, FenceRules.Type.Deer), S(7f, 3f, 5f, 3f, FenceRules.Type.Deer) };
        Assert.That(FenceRules.ProtectionAt(fences, P(5.5f, 2f), walls).rabbits, Is.False);
    }

    [Test]
    public void TwoFencesBetweenTwoBuildingsCloseARing()
    {
        var walls = new List<FenceRules.Wall> { Box(0f, 0f, 4f, 4f), Box(10f, 0f, 14f, 4f) };
        var fences = new List<FenceRules.Segment> { S(4f, 0.5f, 10f, 0.5f, FenceRules.Type.Deer), S(4f, 3.5f, 10f, 3.5f, FenceRules.Type.Deer) };
        Assert.That(FenceRules.ProtectionAt(fences, P(7f, 2f), walls).deer, Is.True);
        Assert.That(FenceRules.ProtectionAt(fences, P(7f, 6f), walls).rabbits, Is.False);
    }

    [Test]
    public void GardensOnTwoSidesOfOneBuildingAreEachClosed()
    {
        var walls = new List<FenceRules.Wall> { Box(0f, 0f, 4f, 4f) };
        var fences = EastGarden(FenceRules.Type.Wattle);
        fences.Add(S(0f, 1f, -3f, 1f, FenceRules.Type.Wattle));
        fences.Add(S(-3f, 1f, -3f, 3f, FenceRules.Type.Wattle));
        fences.Add(S(-3f, 3f, 0f, 3f, FenceRules.Type.Wattle));
        Assert.That(FenceRules.ProtectionAt(fences, P(5.5f, 2f), walls).rabbits, Is.True, "east");
        Assert.That(FenceRules.ProtectionAt(fences, P(-1.5f, 2f), walls).rabbits, Is.True, "west");
        Assert.That(FenceRules.ProtectionAt(fences, P(2f, 6f), walls).rabbits, Is.False, "north of the building");
    }

    [Test]
    public void SplitRailAgainstAWallKeepsNothingOut()
    {
        var walls = new List<FenceRules.Wall> { Box(0f, 0f, 4f, 4f) };
        FenceRules.Protection p = FenceRules.ProtectionAt(EastGarden(FenceRules.Type.SplitRail), P(5.5f, 2f), walls);
        Assert.That(p.rabbits, Is.False);
        Assert.That(p.deer, Is.False);
    }

    [Test]
    public void APenAgainstAShedWallIsARing()
    {
        var walls = new List<FenceRules.Wall> { Box(0f, 0f, 4f, 4f) };
        List<FenceRules.Segment> rings = FenceRules.Rings(FenceRules.WithWalls(EastGarden(FenceRules.Type.Deer), walls));
        Assert.That(rings.Count, Is.EqualTo(4), "three sections and the join across the wall");
        Assert.That(FenceRules.Inside(rings, P(5.5f, 2f)), Is.True);
        Assert.That(FenceRules.Rings(EastGarden(FenceRules.Type.Deer)).Count, Is.EqualTo(0), "without the wall it dangles");
    }

    [Test]
    public void ThePensAskAboutWalls()
    {
        string roam = SourceText("Scripts/World/FreeRangeRoam.cs");
        Assert.That(roam, Does.Contain("allRings = FenceRules.Rings(FenceRules.WithWalls(all, walls));"));
        Assert.That(roam, Does.Contain("deerRings = FenceRules.Rings(FenceRules.WithWalls(tall, walls));"));
        string shed = SourceText("Scripts/World/GoatShed.cs");
        Assert.That(shed, Does.Contain("FenceRules.Rings(FenceRules.WithWalls(WoodManager.Instance.FenceSegments(), WoodManager.Instance.StructureWalls()))"));
        Assert.That(shed, Does.Contain("FenceRules.Rings(FenceRules.WithWalls(tall, WoodManager.Instance.StructureWalls()))"));
    }

    [Test]
    public void TheGardenAsksAboutWalls()
    {
        Assert.That(SourceText("Scripts/Managers/WoodManager.cs"),
            Does.Contain("FenceRules.ProtectionAt(FenceSegments(), new FenceRules.Point(point.x, point.z), StructureWalls())"));
        string beds = SourceText("Scripts/World/GardenBeds.cs");
        Assert.That(beds, Does.Contain("FenceRules.ProtectionAt(fences, new FenceRules.Point(bed.position.x, bed.position.z), walls)"));
    }
}
