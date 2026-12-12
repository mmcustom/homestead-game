using System.IO;
using NUnit.Framework;
using UnityEngine;

// The modular Small Cabin's footprint, eaves and roof (docs/superpowers/specs/2026-12-11-modular-buildings-design.md), and that the old
// cabin's rain maths is left alone.
public class ModularCabinLayoutTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void TheOldCabinIsUnchanged()
    {
        string rain = SourceText("Scripts/World/RainCatchment.cs");
        Assert.That(rain, Does.Contain("Shelter.RoofEaveX"), "the classic overload still measures from the old cabin's eave");
        Assert.That(rain, Does.Contain("Shelter.RoofSlopePlanArea"), "the classic overload still uses the old roof's area");
        Assert.That(rain, Does.Contain("CabinLayout layout"), "the modular cabin goes through its own layout");
    }

    [Test]
    public void TheModularRoofCatchesTwentyOneSquareMetresASide()
    {
        Assert.That(CabinLayout.Modular.SlopePlanArea, Is.EqualTo(20.88f).Within(0.01f));
        Assert.That(CabinLayout.Modular.LitresPerHour(2f, 0.5f), Is.EqualTo(20.88f).Within(0.01f));
    }

    [Test]
    public void ARainBarrelFitsUnderTheNewEaves()
    {
        CabinLayout m = CabinLayout.Modular;
        Assert.That(m.IsAtEave(Vector3.zero, 0f, new Vector3(0f, 0f, -3.2f), 0.1f, 0.6f, out int front), Is.True);
        Assert.That(front, Is.EqualTo(-1));
        Assert.That(m.IsAtEave(Vector3.zero, 0f, new Vector3(0f, 0f, 3.2f), 0.1f, 0.6f, out int back), Is.True);
        Assert.That(back, Is.EqualTo(1));
        Assert.That(m.IsAtEave(Vector3.zero, 0f, new Vector3(3.9f, 0f, -3.2f), 0.1f, 0.6f, out _), Is.False, "past the roof's end");
        Assert.That(m.IsAtEave(Vector3.zero, 0f, new Vector3(0f, 0f, -2.5f), 0.1f, 0.6f, out _), Is.False, "under the roof, not at its edge");
    }

    [Test]
    public void RingCoordinatesMapIntoCabinSpace()
    {
        Assert.That(Vector3.Distance(CabinLayout.RingToLocal(new Vector3(3.15f, 2.4f, 0f)), Vector3.zero), Is.LessThan(0.001f));
        Assert.That(Vector3.Distance(CabinLayout.RingToLocal(new Vector3(2.4f, 0f, 0f)), new Vector3(-0.75f, 0f, -2.4f)), Is.LessThan(0.001f));
        Assert.That(Vector3.Distance(CabinLayout.RingToLocal(new Vector3(0f, 0f, 0.37f)), new Vector3(-3.15f, 0.37f, -2.4f)), Is.LessThan(0.001f), "ring Z is up");
        Assert.That(CabinLayout.RingRotToYaw(90f), Is.EqualTo(-90f));
    }

    [Test]
    public void TheNewCabinNeedsMoreRoom()
    {
        Vector2 half = CabinLayout.Modular.FootprintHalf;
        Assert.That(half.x, Is.EqualTo(3.6f).Within(0.001f));
        Assert.That(half.y, Is.EqualTo(2.9f).Within(0.001f));
        Assert.That(half.x, Is.GreaterThan(2.5f), "bigger than the old 4 x 5 m cabin both ways");
        Assert.That(half.y, Is.GreaterThan(2.0f));
    }

    // Playtest 2026-12-12: the footing (0.9 m deep below the floor line) was buried. The site stands on the highest ground under its footing
    // with 0.4 m of stone showing, and ground falling more than 0.5 m across it is too uneven (the footing would hang in the air).
    [Test]
    public void TheCabinStandsOnItsHighestGround()
    {
        float y = CabinLayout.SiteHeight(new[] { 10f, 10.2f, 10.5f, 10.1f }, out float fall);
        Assert.That(y, Is.EqualTo(10.5f + CabinLayout.FootingShowing).Within(0.001f));
        Assert.That(fall, Is.EqualTo(0.5f).Within(0.001f));
        Assert.That(CabinLayout.FootingShowing, Is.EqualTo(0.4f));
        Assert.That(CabinLayout.MaxGroundFall, Is.EqualTo(0.5f));
    }
}
