using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Slice L2b: breeding, kids and milk (Mike, 2026-11-29: the fall season with a buck in the herd; 1 to 3 kids, twins most often; milked twice a day at a
// Milk Stand or she dries up; the kids share her milk until they are weaned).
public class GoatsL2bTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");
    static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);

    [Test]
    public void GoatsBreedFromSeptemberToJanuaryWithAGrownBuck()
    {
        Assert.That(GoatRules.BreedingMonth(6), Is.True, "September");
        Assert.That(GoatRules.BreedingMonth(10), Is.True, "January");
        Assert.That(GoatRules.BreedingMonth(11), Is.False, "February");
        Assert.That(GoatRules.BreedingMonth(3), Is.False, "June");
        float grown = GoatRules.StartAgeDays;
        Assert.That(GoatRules.MayBreed(7, true, grown, 1f, 0f, 0f, 0f, false), Is.True);
        Assert.That(GoatRules.MayBreed(7, false, grown, 1f, 0f, 0f, 0f, false), Is.False, "no buck");
        Assert.That(GoatRules.MayBreed(7, true, 100f, 1f, 0f, 0f, 0f, false), Is.False, "too young");
        Assert.That(GoatRules.MayBreed(7, true, grown, 1f, 0f, 10f, 0f, false), Is.False, "already carrying");
        Assert.That(GoatRules.MayBreed(7, true, grown, 1f, 30f, 0f, 0f, false), Is.False, "hungry");
        Assert.That(GoatRules.MayBreed(7, true, grown, 1f, 0f, 0f, 20f, true), Is.False, "just kidded");
        Assert.That(GoatRules.GestationDays, Is.EqualTo(150f));
    }

    [Test]
    public void TwinsAreMostCommon()
    {
        Assert.That(GoatRules.LitterSize(0.1f), Is.EqualTo(1));
        Assert.That(GoatRules.LitterSize(0.5f), Is.EqualTo(2));
        Assert.That(GoatRules.LitterSize(0.9f), Is.EqualTo(3));
    }

    [Test]
    public void HerMilkPeaksAndThenFallsOverTenMonths()
    {
        Assert.That(GoatRules.DailyYield(0f), Is.EqualTo(GoatRules.StartYieldL));
        Assert.That(GoatRules.DailyYield(GoatRules.PeakDay), Is.EqualTo(GoatRules.PeakYieldL).Within(0.001f));
        Assert.That(GoatRules.DailyYield(299f), Is.EqualTo(1f).Within(0.02f));
        Assert.That(GoatRules.DailyYield(300f), Is.EqualTo(0f), "dried off at the end");
        Assert.That(GoatRules.DriesOff(300f, 1f), Is.True);
        Assert.That(GoatRules.DriesOff(10f, 0.2f), Is.True);
    }

    static float Run(int milkEveryHours, int days, int kids, out float factor)
    {
        float udder = 0f, f = 1f, full = 0f, total = 0f;
        for (int h = 0; h < days * 24; h++)
        {
            GoatRules.MilkHour(h / 24f, kids, true, ref udder, ref f, ref full);
            if (milkEveryHours > 0 && h % milkEveryHours == milkEveryHours - 1)
            {
                total += udder;
                udder = 0f;
            }
            if (GoatRules.DriesOff(h / 24f, f))
                break;
        }
        factor = f;
        return total;
    }

    [Test]
    public void TwiceADayKeepsHerInMilkOnceADayGivesLessAndLeftAloneSheDriesOff()
    {
        float twice = Run(12, 100, 0, out float f2);
        float once = Run(24, 100, 0, out float f1);
        Run(0, 20, 0, out float f0);
        Assert.That(f2, Is.EqualTo(1f).Within(0.01f));
        Assert.That(twice, Is.InRange(250f, 290f), "about 2.7 L a day over her first 100 days");
        Assert.That(once / twice, Is.InRange(0.65f, 0.85f), "about three quarters");
        Assert.That(f0, Is.LessThan(GoatRules.DryBelow), "never milked, she dries off");
    }

    [Test]
    public void NursingKidsTakeTheirShare()
    {
        float alone = Run(12, 30, 0, out _);
        float twins = Run(12, 30, 2, out _);
        Assert.That(twins, Is.LessThan(alone * 0.6f));
        Assert.That(twins, Is.GreaterThan(alone * 0.2f), "never all of it");
        float udder = 0f, f = 1f, full = 0f;
        GoatRules.MilkHour(10f, 0, false, ref udder, ref f, ref full);
        Assert.That(udder, Is.EqualTo(0f), "a hungry or sick doe makes no milk");
    }

    [Test]
    public void KnowHow48AndTheMilkTip()
    {
        Assert.That(KnowHowRules.ForHappening(KnowHowRules.Happening.GoatsMilked), Is.EqualTo(new[] { KnowHowRules.Milking }));
        Assert.That(KnowHowRules.ForItem(GoatRules.MilkId), Does.Contain(KnowHowRules.Milking));
        Assert.That(KnowHowRules.ItemTip(GoatRules.MilkId), Is.Not.Null.And.Length.LessThanOrEqualTo(80));
        Assert.That(KnowHowRules.TryGet(KnowHowRules.Milking, out var entry), Is.True);
        Assert.That(entry.title, Is.EqualTo("Breeding and Milking Goats"));
        string doc = File.ReadAllText(Path.Combine(Application.dataPath, "../../../05_Documentation/Game_Systems/Journal_KnowHow_Text.md")).Replace("\r\n", "\n");
        Assert.That(doc, Does.Contain("## 48. Breeding and Milking Goats"));
        foreach (string para in entry.body.Split(new[] { "\n\n" }, StringSplitOptions.None))
            Assert.That(doc, Does.Contain(para), "word for word in the journal doc");
    }

    [Test]
    public void TheMilkStandIsBuiltWithTheHammerAndTheBucketMilks()
    {
        Assert.That(Find("MilkStand"), Is.Not.Null);
        string wood = SourceText("Scripts/Managers/WoodManager.cs");
        Assert.That(wood, Does.Contain("GoatShedSite, GoatShed, MilkStand }"), "appended");
        Assert.That(wood, Does.Contain("case PileKind.MilkStand:           // slice L2b"), "hammer-built");
        Assert.That(SourceText("Scripts/Player/MeleeAttack.cs"), Does.Contain("MilkStand.MilkStroke(player);"));
        Assert.That(SourceText("Scripts/UI/GoatScreen.cs"), Does.Contain("TakeToStand"));
        string stock = SourceText("Scripts/Managers/LivestockManager.cs");
        Assert.That(stock, Does.Contain("public float pregnantDays;"));
        Assert.That(stock, Does.Contain("public int goatsBorn;"));
        Assert.That(GoatRules.MilkId, Is.EqualTo("goat_milk"), "the Goat Milk already sold at the Trading Post");
    }
}
