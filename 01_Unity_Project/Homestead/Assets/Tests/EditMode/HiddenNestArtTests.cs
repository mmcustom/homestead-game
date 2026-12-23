using System.IO;
using NUnit.Framework;
using UnityEngine;

// The hidden-nest model (Mike's straw nest, 2026-12-23): about 30 cm across with a bowl whose floor is about 7.5 cm up.
// The game draws the eggs, so they have to sit in that bowl, all twelve of them, not on the ground or off the rim.
public class HiddenNestArtTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    const float EggWidth = 0.045f;

    [Test]
    public void EveryEggOfAFullNestSitsInsideTheBowl()
    {
        for (int i = 0; i < FreeRangeRules.HiddenNestCap; i++)
        {
            FreeRangeRules.NestEggSpot(i, FreeRangeRules.HiddenNestFloor, out float x, out float y, out float z);
            Assert.That(Mathf.Sqrt(x * x + z * z), Is.LessThanOrEqualTo(0.06f), "egg " + i + " is off the rim");
            Assert.That(y, Is.GreaterThanOrEqualTo(FreeRangeRules.HiddenNestFloor + 0.015f), "egg " + i + " is under the floor");
            Assert.That(y, Is.LessThanOrEqualTo(FreeRangeRules.HiddenNestFloor + 0.07f), "egg " + i + " floats");
        }
    }

    [Test]
    public void EggsOnTheSameLayerDoNotRunIntoEachOther()
    {
        int n = FreeRangeRules.HiddenNestCap;
        var xs = new float[n]; var ys = new float[n]; var zs = new float[n];
        for (int i = 0; i < n; i++)
            FreeRangeRules.NestEggSpot(i, 0f, out xs[i], out ys[i], out zs[i]);
        for (int a = 0; a < n; a++)
            for (int b = a + 1; b < n; b++)
                if (Mathf.Abs(ys[a] - ys[b]) < 0.02f)
                    Assert.That(Mathf.Sqrt((xs[a] - xs[b]) * (xs[a] - xs[b]) + (zs[a] - zs[b]) * (zs[a] - zs[b])),
                        Is.GreaterThanOrEqualTo(EggWidth), "eggs " + a + " and " + b + " overlap");
    }

    [Test]
    public void TheFirstEggSitsInTheMiddleAndALaterOneOnTop()
    {
        FreeRangeRules.NestEggSpot(0, 0f, out float x0, out float y0, out float z0);
        Assert.That(x0, Is.EqualTo(0f).Within(1e-5f));
        Assert.That(z0, Is.EqualTo(0f).Within(1e-5f));
        FreeRangeRules.NestEggSpot(FreeRangeRules.HiddenNestCap - 1, 0f, out _, out float yTop, out _);
        Assert.That(yTop, Is.GreaterThan(y0 + 0.025f), "the last eggs rest on top of the first ones");
    }

    [Test]
    public void TheViewPlacesEggsByTheRuleAndKeepsTheModelOutOfTheWay()
    {
        string view = SourceText("Scripts/World/HiddenNestView.cs");
        Assert.That(view, Does.Contain("FreeRangeRules.NestEggSpot(i, floor, out float x, out float y, out float z)"));
        Assert.That(view, Does.Contain("FreeRangeRules.HiddenNestFloor"));
        Assert.That(view, Does.Contain("foreach (Collider c in model.GetComponentsInChildren<Collider>())"),
            "the model's own colliders go: E is aimed at the nest's box");
    }
}
