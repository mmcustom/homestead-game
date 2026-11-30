using System.IO;
using NUnit.Framework;
using UnityEngine;

// Forest Environment F4: the mountains on the horizon and the wooded foothills (Mike, 2026-11-30).
public class HorizonF4Tests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void TheSnowLineFollowsTheSeasons()
    {
        Assert.That(HorizonRules.SnowLook(3, 0.5f, 0f), Is.EqualTo(HorizonRules.FullSnow), "Winter");
        Assert.That(HorizonRules.SnowLook(1, 0.5f, 0f), Is.EqualTo(HorizonRules.PeaksOnly), "Summer");
        Assert.That(HorizonRules.SnowLook(0, 0.2f, 0f), Is.EqualTo(HorizonRules.MidSnow), "early Spring");
        Assert.That(HorizonRules.SnowLook(0, 0.8f, 0f), Is.EqualTo(HorizonRules.PeaksOnly), "late Spring");
        Assert.That(HorizonRules.SnowLook(2, 0.3f, 0f), Is.EqualTo(HorizonRules.PeaksOnly), "early Fall");
        Assert.That(HorizonRules.SnowLook(2, 0.8f, 0f), Is.EqualTo(HorizonRules.MidSnow), "late Fall");
        Assert.That(HorizonRules.SnowLook(2, 0.3f, 0.5f), Is.EqualTo(HorizonRules.FullSnow), "snow on the ground");
        Assert.That(HorizonRules.MidSnowLine, Is.LessThan(HorizonRules.PeaksSnowLine));
    }

    [Test]
    public void TheFoothillsTurnWithTheYear()
    {
        var summer = HorizonRules.FoothillTint(1, 0.6f, 0f);
        var fall = HorizonRules.FoothillTint(2, 0.5f, 0f);
        var winter = HorizonRules.FoothillTint(3, 0.5f, 0f);
        var snowy = HorizonRules.FoothillTint(3, 0.5f, 1f);
        Assert.That(summer.g, Is.GreaterThan(summer.r), "green in Summer");
        Assert.That(fall.r, Is.GreaterThan(fall.g), "rust and gold in Fall");
        Assert.That(snowy.r + snowy.g + snowy.b, Is.GreaterThan(winter.r + winter.g + winter.b), "paler under snow");
    }

    [Test]
    public void TheHorizonIsBuiltAndSeesFarEnough()
    {
        string seasons = SourceText("Scripts/World/HorizonSeasons.cs");
        Assert.That(seasons, Does.Contain("main.farClipPlane = HorizonRules.FarClip;"));
        Assert.That(HorizonRules.FarClip, Is.GreaterThanOrEqualTo(4000f));
        string builder = SourceText("Scripts/Editor/HorizonBuilder.cs");
        Assert.That(builder, Does.Contain("[MenuItem(\"Homestead/Build the Horizon\")]"));
        Assert.That(builder, Does.Contain("root.AddComponent<HorizonSeasons>().Configure("));
    }
}
