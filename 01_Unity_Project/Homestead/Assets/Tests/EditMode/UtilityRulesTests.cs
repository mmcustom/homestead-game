using NUnit.Framework;

// Buried utilities part 1 (2026-12-27): a conduit run's parts, where a panel may go, and where on a building's wall it sits.
public class UtilityRulesTests
{
    [Test]
    public void PartsForTwentyMetresOfCableTrench()
    {
        UtilityRules.RunParts p = UtilityRules.PartsFor(20f, 0.6f);
        Assert.That(p.wireFeet, Is.EqualTo(PowerRules.CableFeet(20f + 2f * (0.6f + UtilityRules.RiseMetres))));
        Assert.That(p.wireFeet, Is.EqualTo(81));
        Assert.That(p.sticks, Is.EqualTo(7));   // 21.2 m of conduit is 69.6 ft: 7 ten-foot sticks
        Assert.That(p.sweeps, Is.EqualTo(2));
    }

    [Test]
    public void MissingListsWhatIsShort()
    {
        UtilityRules.RunParts need = UtilityRules.PartsFor(20f, 0.6f);
        Assert.That(UtilityRules.Missing(need, 7, 2, 81), Is.Null);
        string why = UtilityRules.Missing(need, 4, 2, 41);
        StringAssert.Contains("3 more PVC Conduit", why);
        StringAssert.Contains("40 ft more Building Wire", why);
        StringAssert.DoesNotContain("Sweep", why);
    }

    [Test]
    public void MountsByRoom()
    {
        Assert.That(UtilityRules.MountsFor(true, true), Is.EqualTo(new[] { UtilityRules.Mount.Disconnect }));
        Assert.That(UtilityRules.MountsFor(true, false), Is.EqualTo(new[] { UtilityRules.Mount.Indoor, UtilityRules.Mount.Outdoor }));
        Assert.That(UtilityRules.MountsFor(false, false), Is.EqualTo(new[] { UtilityRules.Mount.Outdoor }));
        Assert.That(UtilityRules.MountItem(UtilityRules.Mount.Outdoor), Is.EqualTo(UtilityRules.OutdoorPanelId));
        Assert.That(UtilityRules.MountItem(UtilityRules.Mount.Disconnect), Is.EqualTo(UtilityRules.DisconnectId));
    }

    [Test]
    public void SpotSitsOnTheNearestFaceAtChestHeight()
    {
        var outside = UtilityRules.Spot(0f, 0f, 3f, 2f, 0f, 0f, 5f, UtilityRules.Mount.Outdoor);
        Assert.That(outside.x, Is.EqualTo(0f).Within(0.01f));
        Assert.That(outside.z, Is.EqualTo(2f).Within(0.01f));
        Assert.That(outside.height, Is.EqualTo(1.5f).Within(0.01f));
        Assert.That(outside.yaw, Is.EqualTo(0f).Within(0.01f));

        var inside = UtilityRules.Spot(0f, 0f, 3f, 2f, 0f, 0f, 5f, UtilityRules.Mount.Indoor);
        Assert.That(inside.z, Is.EqualTo(1.85f).Within(0.01f));
        Assert.That(inside.yaw, Is.EqualTo(180f).Within(0.01f));

        var side = UtilityRules.Spot(0f, 0f, 3f, 2f, 0f, 9f, 0.5f, UtilityRules.Mount.Outdoor);
        Assert.That(side.x, Is.EqualTo(3f).Within(0.01f));
        Assert.That(side.yaw, Is.EqualTo(90f).Within(0.01f));

        var post = UtilityRules.Spot(0f, 0f, 1f, 1f, 0f, 0f, 5f, UtilityRules.Mount.Disconnect);
        Assert.That(post.z, Is.EqualTo(1.8f).Within(0.01f));
    }

    // Playtest A (Mike, 2026-12-27): the barn's panel landed "too far" off its box; a panel now goes where the aim hits the wall.
    [Test]
    public void WallSpotIsWhereTheAimHitsTheWall()
    {
        // The barn's south wall at z = -4, seen from outside: the wall's normal points away from the centre.
        var outside = UtilityRules.WallSpot(2f, -4f, 0.3f, 0f, -1f, 0f, 0f);
        Assert.That(outside.x, Is.EqualTo(2f).Within(0.001f));
        Assert.That(outside.z, Is.EqualTo(-4f).Within(0.001f));
        Assert.That(outside.y, Is.EqualTo(1.8f).Within(0.001f), "1.5 m up from the ground there");
        Assert.That(outside.yaw, Is.EqualTo(180f).Within(0.01f), "facing out, the way the wall faces");
        Assert.That(outside.mount, Is.EqualTo(UtilityRules.Mount.Outdoor));
        // The same wall from inside: the face seen points back toward the centre.
        var inside = UtilityRules.WallSpot(2f, -4f, 0.3f, 0f, 1f, 0f, 0f);
        Assert.That(inside.yaw, Is.EqualTo(0f).Within(0.01f));
        Assert.That(inside.mount, Is.EqualTo(UtilityRules.Mount.Indoor));
    }

    [Test]
    public void WallDistanceIsFromTheWalls()
    {
        Assert.That(UtilityRules.WallDistance(0f, 0f, 3f, 2f, 0f, 0f, 5f), Is.EqualTo(3f).Within(0.001f));
        Assert.That(UtilityRules.WallDistance(0f, 0f, 3f, 2f, 0f, 1f, 1f), Is.EqualTo(0f));
        Assert.That(UtilityRules.WallDistance(0f, 0f, 3f, 2f, 90f, 0f, 5f), Is.EqualTo(2f).Within(0.001f));
    }

    // Auto-routed conduit trenches (2026-12-28): a routed trench ends 1.2 m out from the wall nearest the panel (inside the 3 m a trench end joins a
    // building by, clear of the 0.6 m kept from anything built), level with the panel along that wall.
    [Test]
    public void ARoutedTrenchEndsOutsideTheWallNearestThePanel()
    {
        Assert.That(UtilityRules.TrenchEndOut, Is.EqualTo(1.2f));
        (float x, float z) outside = UtilityRules.TrenchEnd(0f, 0f, 2f, 3f, 0f, 1f, 10f);
        Assert.That(outside.x, Is.EqualTo(1f).Within(0.001f));
        Assert.That(outside.z, Is.EqualTo(4.2f).Within(0.001f));
        (float x, float z) indoor = UtilityRules.TrenchEnd(0f, 0f, 2f, 3f, 0f, 1f, 2.5f);   // an indoor panel just inside the +Z wall
        Assert.That(indoor.x, Is.EqualTo(1f).Within(0.001f));
        Assert.That(indoor.z, Is.EqualTo(4.2f).Within(0.001f));
        (float x, float z) far = UtilityRules.TrenchEnd(0f, 0f, 2f, 3f, 0f, 9f, 10f);       // toward a point past the corner: kept along the wall
        Assert.That(far.x, Is.LessThanOrEqualTo(2f + 1e-3f));
        foreach (float yaw in new[] { 0f, 37f, 90f, 200f })
        {
            (float x, float z) e = UtilityRules.TrenchEnd(5f, -3f, 2f, 3f, yaw, 5f + 7f, -3f + 1f);
            Assert.That(UtilityRules.WallDistance(5f, -3f, 2f, 3f, yaw, e.x, e.z), Is.EqualTo(1.2f).Within(0.01f), $"at yaw {yaw}");
            Assert.That(UtilityRules.WallDistance(5f, -3f, 2f, 3f, yaw, e.x, e.z), Is.LessThan(UtilityRules.EndReach));
        }
    }
}
