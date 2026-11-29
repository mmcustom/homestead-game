using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Slice L1b: broody hens and chicks (Mike, 2026-11-29: a hen goes broody on her own and you can stop her; 21 days to hatch; chicks grow fast; chicks count toward the 12).
public class ChicksL1bTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void AHenGoesBroodyOnlyInSpringOrSummerWithARoosterEggsAndRoom()
    {
        Assert.That(ChickenRules.MayGoBroody(0, true, false, 6, 7), Is.True);
        Assert.That(ChickenRules.MayGoBroody(1, true, false, 6, 7), Is.True);
        Assert.That(ChickenRules.MayGoBroody(2, true, false, 6, 7), Is.False, "not in fall");
        Assert.That(ChickenRules.MayGoBroody(0, false, false, 6, 7), Is.False, "no grown rooster");
        Assert.That(ChickenRules.MayGoBroody(0, true, true, 6, 7), Is.False, "one at a time");
        Assert.That(ChickenRules.MayGoBroody(0, true, false, 5, 7), Is.False, "too few eggs");
        Assert.That(ChickenRules.MayGoBroody(0, true, false, 6, ChickenRules.Capacity), Is.False, "a full coop");
    }

    [Test]
    public void TheClutchFitsTheRoomAndMostHatch()
    {
        Assert.That(ChickenRules.ClutchSize(20, 2), Is.EqualTo(10), "ten at most");
        Assert.That(ChickenRules.ClutchSize(20, 9), Is.EqualTo(3), "no more than the room");
        Assert.That(ChickenRules.ClutchSize(7, 2), Is.EqualTo(7));
        Assert.That(ChickenRules.Hatched(10), Is.EqualTo(9), "most of ten");
        Assert.That(ChickenRules.Hatched(1), Is.EqualTo(1));
        Assert.That(ChickenRules.Hatched(0), Is.EqualTo(0));
        Assert.That(ChickenRules.SitDays, Is.EqualTo(21f), "Mike: 21 days");
    }

    [Test]
    public void AHatchedBirdIsGrownInAboutTwoMonths()
    {
        float age = 0f;
        int hours = 0;
        while (!ChickenRules.IsGrown(age) && hours < 24 * 400)
        {
            age = ChickenRules.AgeAfter(age, true, 1f);
            hours++;
        }
        Assert.That(hours / 24f, Is.InRange(50f, 65f));
        Assert.That(ChickenRules.AgeAfter(ChickenRules.GrownAgeDays, true, 24f), Is.EqualTo(ChickenRules.GrownAgeDays + 1f).Within(0.001f), "grown, at the real rate");
        Assert.That(ChickenRules.AgeAfter(10f, false, 24f), Is.EqualTo(11f).Within(0.001f), "a bought bird ages at the real rate");
        Assert.That(ChickenRules.Eats(10f), Is.False, "a chick is kept by its mother");
        Assert.That(ChickenRules.BirdName(false, 10f), Is.EqualTo("Chick"));
        Assert.That(ChickenRules.BirdName(true, 80f), Is.EqualTo("Cockerel"));
        Assert.That(ChickenRules.BirdName(false, 80f), Is.EqualTo("Pullet"));
        Assert.That(ChickenRules.BirdName(true, 200f), Is.EqualTo("Rooster"));
        Assert.That(ChickenRules.AgeWords(21f), Is.EqualTo("3 weeks"));
    }

    [Test]
    public void KnowHow44AndTheCodeAreWiredIn()
    {
        Assert.That(KnowHowRules.ForHappening(KnowHowRules.Happening.ChicksHatched), Is.EqualTo(new[] { KnowHowRules.Chicks }));
        Assert.That(KnowHowRules.TryGet(KnowHowRules.Chicks, out var entry), Is.True);
        Assert.That(entry.title, Is.EqualTo("Broody Hens and Chicks"));
        string doc = File.ReadAllText(Path.Combine(Application.dataPath, "../../../05_Documentation/Game_Systems/Journal_KnowHow_Text.md")).Replace("\r\n", "\n");
        Assert.That(doc, Does.Contain("## 44. Broody Hens and Chicks"));
        foreach (string para in entry.body.Split(new[] { "\n\n" }, StringSplitOptions.None))
            Assert.That(doc, Does.Contain(para), "word for word in the journal doc");
        string manager = SourceText("Scripts/Managers/LivestockManager.cs");
        Assert.That(manager, Does.Contain("public int clutch;"));
        Assert.That(manager, Does.Contain("Brood(coop, birds, season, hourOfDay);"));
        Assert.That(SourceText("Scripts/UI/CoopScreen.cs"), Does.Contain("LivestockManager.Instance.BreakBrood(bird, out message)"));
        Assert.That(SourceText("Scripts/World/CoopFlock.cs"), Does.Contain("\"Art/livestock_chick_\""));
    }
}
