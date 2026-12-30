using NUnit.Framework;

// Playtest, 2026-12-29 (Mike: "i can't dig any deeper?"): Dirt that won't fit in the pack was dropped at the homesteader's feet, down in the hole,
// and the pile then counted as "something built" and stopped the Shovel. It now goes on a heap beside the hole, on ground that hasn't been dug.
// DirtRules (Homestead.Economy).
public class SpillHeapTests
{
    // A 7 m square hole round the origin.
    static bool Dug(float x, float z) => x > -3.5f && x < 3.5f && z > -3.5f && z < 3.5f;

    [Test]
    public void FromTheMiddleOfAHoleTheHeapGoesOnTheRim()
    {
        var spot = DirtRules.SpillSpot(0f, 0f, 0f, Dug);
        Assert.That(spot.HasValue, Is.True);
        Assert.That(Dug(spot.Value.x, spot.Value.z), Is.False, "outside the hole");
        Assert.That(System.Math.Sqrt(spot.Value.x * spot.Value.x + spot.Value.z * spot.Value.z), Is.LessThanOrEqualTo(DirtRules.SpillReach), "and not far off");
    }

    [Test]
    public void OnUndugGroundItGoesJustInFront()
    {
        var spot = DirtRules.SpillSpot(20f, 0f, 0f, Dug);
        Assert.That(spot.Value.x, Is.EqualTo(20f).Within(0.001f));
        Assert.That(spot.Value.z, Is.EqualTo(0.8f).Within(0.001f)); // facing +z (yaw 0), 0.8 m ahead as before
    }

    [Test]
    public void NowhereUndugWithinReachGivesNothing()
    {
        Assert.That(DirtRules.SpillSpot(0f, 0f, 0f, (x, z) => true), Is.Null);
    }
}
