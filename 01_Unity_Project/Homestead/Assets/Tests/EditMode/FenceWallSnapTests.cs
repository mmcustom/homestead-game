using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

// Fences snap to structure walls as well as to other fences (Mike, 2026-12-23): a line can start out from a wall or a corner, and a line run up to a
// wall closes on it, the last section fitted, like closing on a fence end.
public class FenceWallSnapTests
{
    static FenceRules.Point P(float x, float z) => new FenceRules.Point(x, z);

    static FenceRules.Segment S(float ax, float az, float bx, float bz) =>
        new FenceRules.Segment { a = P(ax, az), b = P(bx, bz), type = FenceRules.Type.Wattle };

    // A wall face along x = 0, its outside toward +x.
    static FenceRules.WallSnap Wall(float z) => new FenceRules.WallSnap { point = P(0f, z), outward = P(1f, 0f) };

    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void TheFirstSectionStartsAtTheWallAndRunsOutFromIt()
    {
        FenceRules.Placement p = FenceRules.Place(new List<FenceRules.Segment>(), P(1f, 3f), FenceRules.Type.Wattle, 0f, Wall(3f));
        Assert.That(p.snapped, Is.True);
        Assert.That(p.length, Is.EqualTo(2.4f).Within(0.01f));
        Assert.That(p.x, Is.EqualTo(1.2f).Within(0.01f), "starts on the wall, runs straight out");
        Assert.That(p.z, Is.EqualTo(3f).Within(0.01f));
    }

    [Test]
    public void AFenceEndNearerThanTheWallStillWins()
    {
        var standing = new List<FenceRules.Segment> { S(5f, 3f, 7.4f, 3f) };
        FenceRules.Placement p = FenceRules.Place(standing, P(4.6f, 3f), FenceRules.Type.Wattle, 0f, new FenceRules.WallSnap { point = P(3.5f, 3f), outward = P(-1f, 0f) });
        FenceRules.Point d = FenceRules.Direction(p.yaw);
        Assert.That(p.x - d.x * p.length / 2f, Is.EqualTo(5f).Within(0.01f), "starts from the fence end, the nearer");
    }

    [Test]
    public void WithNoWallItBehavesAsBefore()
    {
        FenceRules.Placement p = FenceRules.Place(new List<FenceRules.Segment>(), P(1f, 3f), FenceRules.Type.Wattle, 0f, null);
        Assert.That(p.snapped, Is.False);
        Assert.That(p.x, Is.EqualTo(1f).Within(0.01f));
    }

    [Test]
    public void ALineRunUpToAWallClosesOnIt()
    {
        // From (8, 0) toward a wall point at (0, 0): 8 m, so full sections and the last one fitted to end on the wall.
        List<FenceRules.Placement> run = FenceRules.Run(P(8f, 0f), P(0.5f, 0f), new List<FenceRules.Segment>(), null, FenceRules.Type.Wattle, Wall(0f));
        Assert.That(run.Count, Is.GreaterThan(1));
        FenceRules.Placement last = run[run.Count - 1];
        Assert.That(last.closes, Is.True);
        FenceRules.Point d = FenceRules.Direction(last.yaw);
        float endX = last.x + d.x * last.length / 2f, endZ = last.z + d.z * last.length / 2f;
        Assert.That(endX, Is.EqualTo(0f).Within(0.01f));
        Assert.That(endZ, Is.EqualTo(0f).Within(0.01f));
    }

    [Test]
    public void TheLineStartNearerThanTheWallWins()
    {
        List<FenceRules.Placement> run = FenceRules.Run(P(4f, 4f), P(4f, 0.2f), new List<FenceRules.Segment>(), P(4f, 0f), FenceRules.Type.Wattle,
            new FenceRules.WallSnap { point = P(4f, 1.5f), outward = P(0f, 1f) });
        FenceRules.Placement last = run[run.Count - 1];
        FenceRules.Point d = FenceRules.Direction(last.yaw);
        Assert.That(last.z + d.z * last.length / 2f, Is.EqualTo(0f).Within(0.01f), "closes on the line's own start");
    }

    [Test]
    public void AWallPointNearACornerSnapsToTheCorner()
    {
        var corners = new List<FenceRules.Point> { P(0f, 0f), P(0f, 4f) };
        FenceRules.Point near = FenceRules.SnapToCorner(P(0f, 0.4f), corners);
        Assert.That(near.z, Is.EqualTo(0f).Within(0.001f));
        FenceRules.Point mid = FenceRules.SnapToCorner(P(0f, 2f), corners);
        Assert.That(mid.z, Is.EqualTo(2f).Within(0.001f), "the middle of a wall stays where it is");
    }

    [Test]
    public void TheLayoutLooksForAWallAndPassesItOn()
    {
        string placement = SourceText("Scripts/Player/PlacementMode.cs");
        Assert.That(placement, Does.Contain("FenceRules.WallSnap? wall = WallSnapAt(ray);"));
        Assert.That(placement, Does.Contain("FenceRules.Place(standing, aim, LineType, yaw, wall)"));
        Assert.That(placement, Does.Contain("FenceRules.Run(end, aim, standing, lineStart, LineType, wall)"));
        Assert.That(placement, Does.Contain("collider.ClosestPoint("));
    }
}
