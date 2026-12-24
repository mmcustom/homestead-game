using System.IO;
using NUnit.Framework;
using UnityEngine;

// The Tanning Vat's bark water (Mike, 2026-12-24: "the flat brown rectangle"): it reads as liquid, not a board. It is a dark, glossy surface sitting inside the
// trough, and it rises with the litres poured in (full is HidesCap x WaterPerHide = 80 litres). The pieces are primitives, so these check the builder's source.
public class VatLiquorTests
{
    static string VatBuilder()
    {
        string src = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts/World/PlacedStructure.cs"));
        int start = src.IndexOf("static void BuildTanningVat(");
        Assert.That(start, Is.GreaterThanOrEqualTo(0));
        int end = src.IndexOf("boxCenter = ", start);
        return src.Substring(start, end - start);
    }

    static string WaterPart()
    {
        string body = VatBuilder();
        int at = body.IndexOf("if (water > 0 || soaking)");
        Assert.That(at, Is.GreaterThanOrEqualTo(0));
        return body.Substring(at, body.IndexOf("for (int i = 0", at) - at);
    }

    [Test]
    public void TheBarkWaterRisesWithTheLitres()
    {
        string part = VatBuilder();
        Assert.That(part, Does.Contain("TanningVatRules.HidesCap * TanningVatRules.WaterPerHide"), "full is 80 litres");
        Assert.That(WaterPart(), Does.Contain("liquorY"), "its height comes from how full it is");
    }

    [Test]
    public void TheBarkWaterIsAGlossyLiquid()
    {
        Assert.That(WaterPart(), Does.Contain("Liquid("), "drawn with the glossy liquid tint, not the matte one");
        string src = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts/World/PlacedStructure.cs"));
        Assert.That(src, Does.Contain("block.SetFloat(\"_Smoothness\""));
    }
}
