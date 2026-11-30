using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Slice L2a: goats (Mike, 2026-11-29: a Goat Shed ringed with the game's own fences; they graze the pen from spring to fall and eat Hay from a rack in winter;
// a starter herd of 2 does and a buck, not in milk; the same neglect rules as the chickens; a screen of its own).
public class GoatsL2aTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");
    static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);

    [Test]
    public void GrassGrowsBySeasonUpToWhatThePenHolds()
    {
        Assert.That(GoatRules.GrowKgPerM2Day(0), Is.GreaterThan(GoatRules.GrowKgPerM2Day(1)));
        Assert.That(GoatRules.GrowKgPerM2Day(1), Is.GreaterThan(GoatRules.GrowKgPerM2Day(2)));
        Assert.That(GoatRules.GrowKgPerM2Day(3), Is.EqualTo(0f), "no grass grows in winter");
        Assert.That(GoatRules.GrassAfter(0f, 200f, 0, 24f), Is.EqualTo(200f * GoatRules.GrowKgPerM2Day(0)).Within(0.001f));
        Assert.That(GoatRules.GrassAfter(79.9f, 200f, 0, 240f), Is.EqualTo(200f * GoatRules.GrassCapKgPerM2).Within(0.001f), "up to 0.4 kg a square metre");
        Assert.That(GoatRules.GrassAfter(10f, 10f, 0, 24f), Is.EqualTo(0f), "a ring under 20 m² is no pen");
        Assert.That(GoatRules.GrassAfter(30f, 200f, 3, 24f), Is.EqualTo(30f), "winter: what stands, stays");
    }

    [Test]
    public void AWattleRingSixSectionsASideKeepsAGoatInGrass()
    {
        float side = 6 * FenceRules.PanelLength, area = side * side;
        Assert.That(area, Is.InRange(200f, 210f));
        Assert.That(GoatRules.GoatsAPenFeeds(area, 0), Is.EqualTo(1));
        Assert.That(GoatRules.GoatsAPenFeeds(area, 3), Is.EqualTo(0), "not in winter");
        Assert.That(GoatRules.GoatsAPenFeeds(1000f, 0), Is.EqualTo(6), "a big pen keeps a herd in spring");
    }

    [Test]
    public void TheyEatGrassFirstThenHay()
    {
        float grass = 1f, hay = 10f;
        Assert.That(GoatRules.Eat(0.5f, ref grass, ref hay), Is.True);
        Assert.That(grass, Is.EqualTo(0.5f).Within(0.0001f));
        Assert.That(hay, Is.EqualTo(10f));
        Assert.That(GoatRules.Eat(1f, ref grass, ref hay), Is.True);
        Assert.That(grass, Is.EqualTo(0f));
        Assert.That(hay, Is.EqualTo(9.5f).Within(0.0001f));
        hay = 0.2f;
        Assert.That(GoatRules.Eat(1f, ref grass, ref hay), Is.False, "short of food");
        Assert.That(hay, Is.EqualTo(0f));
    }

    [Test]
    public void ARackOfHayAndATroughLastTheStarterHerdAboutTwoWeeksAndFiveDays()
    {
        int goats = GoatRules.StarterDoes + GoatRules.StarterBucks;
        Assert.That(GoatRules.RackCapKg / (GoatRules.FeedKgPerGoatDay * goats), Is.InRange(12f, 15f));
        Assert.That(GoatRules.TroughCapL / (GoatRules.WaterLPerGoatDay * goats), Is.InRange(4.5f, 6f));
        Assert.That(GoatRules.Fits(0, 0, goats), Is.True);
        Assert.That(GoatRules.Fits(6, 0, goats), Is.False, "8 goats at most");
        Assert.That(GoatRules.StarterHerdCents, Is.LessThan(GoatRules.StarterDoes * GoatRules.DoeCents + GoatRules.StarterBucks * GoatRules.BuckCents));
        Assert.That(GoatRules.SellBackCents(true), Is.EqualTo(GoatRules.BuckCents / 2));
    }

    [Test]
    public void NeglectSickensThenKillsAndFeedingMends()
    {
        Assert.That(GoatRules.NeglectAfter(10f, true, true, 1f), Is.EqualTo(0f));
        Assert.That(GoatRules.NeglectAfter(10f, false, true, 1f), Is.EqualTo(11f));
        Assert.That(GoatRules.HealthAfter(1f, GoatRules.SickenHours - 1f, 1f), Is.EqualTo(1f));
        float health = 1f;
        int hours = 0;
        while (health > 0f && hours < 1000)
        {
            health = GoatRules.HealthAfter(health, GoatRules.SickenHours, 1f);
            hours++;
        }
        Assert.That(hours, Is.InRange(115, 125), "about five more days");
        Assert.That(GoatRules.Condition(1f, 30f), Is.EqualTo("hungry"));
        Assert.That(GoatRules.Eats(GoatRules.StartAgeDays), Is.True);
        Assert.That(GoatRules.Eats(10f), Is.False, "a young kid is on its mother");
        Assert.That(GoatRules.GoatName(false, GoatRules.StartAgeDays), Is.EqualTo("Doe"));
        Assert.That(GoatRules.GoatName(true, 20f), Is.EqualTo("Buckling"));
    }

    [Test]
    public void HayIsSoldAndListed()
    {
        Assert.That(MarketCatalog.Rows.Any(r => r.itemId == GoatRules.HayId && r.kind == MarketKind.Stocked), Is.True);
        Assert.That(LedgerCategories.PurchaseIsListed(GoatRules.HayId), Is.True);
        Assert.That(KnowHowRules.ItemTip(GoatRules.HayId), Is.Not.Null.And.Length.LessThanOrEqualTo(80));
        Assert.That(KnowHowRules.ForItem(GoatRules.HayId), Does.Contain(KnowHowRules.Goats));
        Assert.That(Resources.LoadAll<ScriptableObject>("Items").Any(o => o.name == GoatRules.HayId), Is.True, "hay_bale item asset");
    }

    [Test]
    public void KnowHow47UnlocksWithTheGoats()
    {
        Assert.That(KnowHowRules.ForHappening(KnowHowRules.Happening.GoatsKept), Is.EqualTo(new[] { KnowHowRules.Goats }));
        Assert.That(KnowHowRules.TryGet(KnowHowRules.Goats, out var entry), Is.True);
        Assert.That(entry.title, Is.EqualTo("Keeping Goats"));
        string doc = File.ReadAllText(Path.Combine(Application.dataPath, "../../../05_Documentation/Game_Systems/Journal_KnowHow_Text.md")).Replace("\r\n", "\n");
        Assert.That(doc, Does.Contain("## 47. Keeping Goats"));
        foreach (string para in entry.body.Split(new[] { "\n\n" }, StringSplitOptions.None))
            Assert.That(doc, Does.Contain(para), "word for word in the journal doc");
    }

    [Test]
    public void TheShedIsAStagedSiteInFarmingAndLivestock()
    {
        Assert.That(Find("GoatShed"), Is.Not.Null);
        Assert.That(Find("GoatHerd"), Is.Not.Null);
        Assert.That(Find("GoatScreen"), Is.Not.Null);
        string wood = SourceText("Scripts/Managers/WoodManager.cs");
        Assert.That(wood, Does.Contain("ProcessingStation, GoatShedSite, GoatShed,"), "appended (the Milk Stand follows, L2b)");
        Assert.That(wood, Does.Contain("PileKind.ProcessingStation, PileKind.GoatShedSite,"), "buildable");
        string sites = SourceText("Scripts/Managers/WellsAndOuthouses.cs");
        Assert.That(sites, Does.Contain("case PileKind.GoatShedSite: return PileKind.GoatShed;"));
        Assert.That(sites, Does.Contain("case PileKind.GoatShedSite: return GoatRules.BuildBlows;"));
        Assert.That(SourceText("Scripts/UI/CraftingScreen.cs"), Does.Contain("case PileKind.GoatShed: return BuildCategories[8];"));
        Assert.That(SourceText("Scripts/UI/PhoneView.cs"), Does.Contain("Section(\"Goats\");"));
        string stock = SourceText("Scripts/Managers/LivestockManager.cs");
        Assert.That(stock, Does.Contain("public List<GoatState> goats = new List<GoatState>();"), "saved with the birds");
        Assert.That(stock, Does.Contain("state.goats = new List<GoatState>();"), "a save from before L2a loads");
    }

    [Test]
    public void APenIsTheRingAroundTheShed()
    {
        // A square ring of eight sections, 4.8 m a side, around a point: inside it, a point outside it is not.
        var ring = new List<FenceRules.Segment>();
        float h = 4.8f;
        var corners = new[] { new FenceRules.Point(-h, -h), new FenceRules.Point(h, -h), new FenceRules.Point(h, h), new FenceRules.Point(-h, h) };
        for (int i = 0; i < 4; i++)
            ring.Add(new FenceRules.Segment { a = corners[i], b = corners[(i + 1) % 4], type = FenceRules.Type.Wattle });
        List<FenceRules.Segment> rings = FenceRules.Rings(ring);
        Assert.That(FenceRules.Inside(rings, new FenceRules.Point(0f, 1.5f)), Is.True);
        Assert.That(FenceRules.Inside(rings, new FenceRules.Point(0f, 6f)), Is.False);
        Assert.That(GoatRules.IsPen(4 * h * h), Is.True);
    }

    [Test]
    public void TheShedScreenTextIsLarge()
    {
        Type screen = Find("GoatScreen");
        foreach (string name in new[] { "TitleSize", "StatusSize", "RowSize", "ButtonSize", "BodySize", "CloseSize" })
            Assert.That((int)screen.GetField(name).GetValue(null), Is.GreaterThanOrEqualTo(26), name);
        Assert.That((int)screen.GetField("Columns").GetValue(null) * (int)screen.GetField("RowsPerColumn").GetValue(null), Is.EqualTo(GoatRules.Capacity), "a row for every goat");
    }
}
