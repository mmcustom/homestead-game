using System.IO;
using NUnit.Framework;
using UnityEngine;

// The Leach Hopper's art is a round barrel on a stand (Mike's ComfyUI leaching barrel, 2026-12-24). Its changing contents (the water and the Ash or Lye)
// are drawn round so they sit inside the barrel's mouth under Anchor_Fill; the primitive box version shows the same round fill in its trough.
public class LeachBarrelArtTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));

    static string HopperBuilder()
    {
        string src = SourceText("Scripts/World/PlacedStructure.cs");
        int start = src.IndexOf("static void BuildLeachHopper(");
        Assert.That(start, Is.GreaterThanOrEqualTo(0), "BuildLeachHopper is in PlacedStructure");
        int end = src.IndexOf("boxCenter = ", start);
        return src.Substring(start, end - start);
    }

    [Test]
    public void TheWaterIsARoundDisc()
    {
        string body = HopperBuilder();
        int water = body.IndexOf("if (state.hopperWater > 0)");
        string part = body.Substring(water, body.IndexOf("int held", water) - water);
        Assert.That(part, Does.Contain("PrimitiveType.Cylinder"), "the water is a Cylinder");
        Assert.That(part, Does.Not.Contain("PrimitiveType.Cube"));
    }

    [Test]
    public void TheAshOrLyeIsARoundFill()
    {
        string body = HopperBuilder();
        int held = body.IndexOf("if (held > 0)");
        string part = body.Substring(held, body.IndexOf("if (state.leachHours > 0f)", held) - held);
        Assert.That(part, Does.Contain("PrimitiveType.Cylinder"), "the fill is a Cylinder");
        Assert.That(part, Does.Not.Contain("PrimitiveType.Cube"));
        Assert.That(part, Does.Contain("level / 2f, 0.95f"), "a Cylinder is 2 high, so its y scale is half the level");
    }
}
