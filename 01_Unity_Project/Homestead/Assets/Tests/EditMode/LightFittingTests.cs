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
}
