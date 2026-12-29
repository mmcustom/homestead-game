using System.IO;
using NUnit.Framework;
using UnityEngine;

// Light fixtures (2026-12-28): mounted from the Build tab (Power) with a green/red ghost, like the panels. Overhead lights go where the aim meets the
// building's light height; wall ones where the aim hits a wall.
public class LightFittingTests
{
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));

    [Test]
    public void OverheadSpotIsWhereTheAimMeetsTheLightHeight()
    {
        var up = LightRules.OverheadSpot(5f, 1.6f, 5f, 0f, 1f, 0f, 2.2f);
        Assert.That(up.ok, Is.True);
        Assert.That(up.x, Is.EqualTo(5f).Within(1e-4f));
        Assert.That(up.z, Is.EqualTo(5f).Within(1e-4f));
        Vector3 d = new Vector3(0f, 1f, 1f).normalized;
        var ahead = LightRules.OverheadSpot(0f, 1.6f, 0f, d.x, d.y, d.z, 2.6f);
        Assert.That(ahead.ok, Is.True);
        Assert.That(ahead.z, Is.EqualTo(1f).Within(1e-3f), "a metre up, a metre ahead at 45 degrees");
        Assert.That(LightRules.OverheadSpot(0f, 1.6f, 0f, 0f, -1f, 0f, 2.2f).ok, Is.False, "aiming down never reaches the ceiling");
        Assert.That(LightRules.OverheadSpot(0f, 1.6f, 0f, 1f, 0.001f, 0f, 2.2f).ok, Is.False, "nearly level runs out of reach");
    }

    [Test]
    public void FourBuildEntriesAndTheirOwnKeys()
    {
        string screen = Source("Scripts/UI/CraftingScreen.cs");
        StringAssert.Contains("LightFitting.Begin(", screen);
        StringAssert.Contains("\"light_\" + ", screen, "one entry per part");
        StringAssert.Contains("LightFitting.Active", Source("Scripts/Player/PlacementMode.cs"), "Esc cancels instead of pausing");
        string fitting = Source("Scripts/Player/LightFitting.cs");
        StringAssert.Contains("PowerManager.LightHeight(", fitting, "overhead lights at the building's light height");
        StringAssert.Contains("UtilityRules.WallSpot(", fitting, "wall ones on the face the aim hits");
        StringAssert.Contains("WoodManager.Spend(", fitting, "the part from the pack, then the barns");
        StringAssert.Contains(".Mount(", fitting);
    }

    // Mike's first playtest (2026-12-28): "the light is too low, i can't walk under it ... lights are very bright".
    [Test]
    public void AnOverheadLightGoesOnTheCeilingAboveHeadHeight()
    {
        Assert.That(LightRules.Headroom, Is.EqualTo(2.4f));
        var onCeiling = LightRules.CeilingSpot(true, 3.1f, -1f, 0f, 2.5f);
        Assert.That(onCeiling.ok && onCeiling.y == 3.1f, Is.True, "the aim hits the underside of the roof: hang it there");
        Assert.That(LightRules.CeilingSpot(true, 3.1f, 0f, 0f, 2.5f).y, Is.EqualTo(2.5f), "a wall, not a ceiling: the building's light height");
        Assert.That(LightRules.CeilingSpot(false, 0f, 0f, 0f, 2.5f).y, Is.EqualTo(2.5f), "nothing hit: the light height");
        var low = LightRules.CeilingSpot(true, 2.2f, -1f, 0f, 2.5f);
        Assert.That(low.ok, Is.False, "below head height");
        Assert.That(LightRules.TooLow, Is.EqualTo("too low to walk under - aim higher"));
        Assert.That(LightRules.CeilingSpot(true, 2.2f, -1f, -1f, 2.5f).ok, Is.True, "headroom is measured from the floor: 3.2 m clear");
        StringAssert.Contains("LightRules.CeilingSpot(", Source("Scripts/Player/LightFitting.cs"));
    }

    [Test]
    public void LightsAreSofter()
    {
        Assert.That(LightRules.Intensity(LightRules.Kind.Ceiling), Is.EqualTo(150f));
        Assert.That(LightRules.Intensity(LightRules.Kind.Shop), Is.EqualTo(300f));
        Assert.That(LightRules.Intensity(LightRules.Kind.Outdoor), Is.EqualTo(90f));
        Assert.That(LightRules.Range(LightRules.Kind.Ceiling), Is.EqualTo(7f));
        Assert.That(LightRules.Range(LightRules.Kind.Shop), Is.EqualTo(12f));
        Assert.That(LightRules.Range(LightRules.Kind.Outdoor), Is.EqualTo(7f));
        StringAssert.Contains("LightRules.Intensity(", Source("Scripts/Managers/PowerManager.cs"));
    }

    // The cable shows only while wiring, and nothing mounted gets in the homesteader's way.
    [Test]
    public void CableOnlyWhileWiringAndNothingBlocksWalking()
    {
        string views = Source("Scripts/World/LightViews.cs");
        StringAssert.Contains("WireLinking.Active", views, "the cable is drawn only while wiring");
        StringAssert.Contains("Physics.IgnoreCollision(", views, "the homesteader walks through fixtures and switches");
    }
}
