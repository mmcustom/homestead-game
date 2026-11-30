using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Slice L1a: chickens (Mike, 2026-11-28: a coop from materials or a kit, bought birds delivered to it, a feeder and waterer to fill, eggs by the season, neglect that
// stops the laying and then sickens the flock, and a screen of its own for every livestock shelter).
public class ChickensL1aTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");
    static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);

    [Test]
    public void HensLayMostInSpringAndStopWhenNeglected()
    {
        Assert.That(ChickenRules.EggsPerHenDay(0), Is.GreaterThan(ChickenRules.EggsPerHenDay(2)));
        Assert.That(ChickenRules.EggsPerHenDay(2), Is.GreaterThan(ChickenRules.EggsPerHenDay(3)));
        Assert.That(ChickenRules.Lays(0f, false, ChickenRules.StartAgeDays, 1f), Is.True, "a bought pullet lays");
        Assert.That(ChickenRules.Lays(0f, true, ChickenRules.StartAgeDays, 1f), Is.False, "a rooster never does");
        Assert.That(ChickenRules.Lays(ChickenRules.StopLayingHours, false, ChickenRules.StartAgeDays, 1f), Is.False, "a day without feed or water");
        Assert.That(ChickenRules.Lays(0f, false, ChickenRules.StartAgeDays, 0.9f), Is.False, "a sick hen");
    }

    [Test]
    public void NeglectSickensThenKillsAndFeedingMends()
    {
        Assert.That(ChickenRules.NeglectAfter(10f, true, true, 1f), Is.EqualTo(0f));
        Assert.That(ChickenRules.NeglectAfter(10f, false, true, 1f), Is.EqualTo(11f));
        Assert.That(ChickenRules.NeglectAfter(10f, true, false, 1f), Is.EqualTo(11f));
        Assert.That(ChickenRules.HealthAfter(1f, ChickenRules.SickenHours - 1f, 1f), Is.EqualTo(1f), "not sick before three days");
        float health = 1f;
        int hours = 0;
        while (health > 0f && hours < 1000)
        {
            health = ChickenRules.HealthAfter(health, ChickenRules.SickenHours, 1f);
            hours++;
        }
        Assert.That(hours, Is.InRange(90, 100), "about four more days");
        Assert.That(ChickenRules.HealthAfter(0.5f, 0f, 24f), Is.EqualTo(1f), "fed again, they mend");
        Assert.That(ChickenRules.Condition(0.5f, 0f), Is.EqualTo("sick"));
        Assert.That(ChickenRules.Condition(1f, 30f), Is.EqualTo("hungry"));
    }

    [Test]
    public void AStarterFlockEatsABagInAboutFourWeeks()
    {
        int birds = ChickenRules.StarterHens + ChickenRules.StarterRoosters;
        float days = ChickenRules.FeedBagKg / (ChickenRules.FeedKgPerBirdDay * birds);
        Assert.That(days, Is.InRange(24f, 32f));
        float water = ChickenRules.WatererCapL / (ChickenRules.WaterLPerBirdDay * birds);
        Assert.That(water, Is.InRange(9f, 12f));
        Assert.That(ChickenRules.Fits(0, 0, birds), Is.True);
        Assert.That(ChickenRules.Fits(6, 0, birds), Is.False, "12 birds at most");
        Assert.That(ChickenRules.Fits(5, 6, 1), Is.True);
        Assert.That(ChickenRules.SellBackCents(false), Is.EqualTo(ChickenRules.HenCents / 2));
    }

    [Test]
    public void TheFeedAndKitAreSoldAndTheEggsCook()
    {
        foreach (string id in new[] { ChickenRules.FeedId, ChickenRules.KitId })
        {
            Assert.That(MarketCatalog.Rows.Any(r => r.itemId == id && r.kind == MarketKind.Stocked), Is.True, id + " at the Trading Post");
            Assert.That(LedgerCategories.PurchaseIsListed(id), Is.True, id + " in the ledger");
        }
        foreach (string id in new[] { ChickenRules.FeedId, ChickenRules.KitId, ChickenRules.EggsId, ChickenRules.CookedEggsId })
            Assert.That(KnowHowRules.ItemTip(id), Is.Not.Null.And.Length.LessThanOrEqualTo(80), id + "'s tip");
        Assert.That(SourceText("Scripts/Survival/Cooking.cs"), Does.Contain("{ \"chicken_eggs\", \"cooked_eggs\" },"));
        foreach (string id in new[] { ChickenRules.FeedId, ChickenRules.KitId, ChickenRules.CookedEggsId })
            Assert.That(Resources.LoadAll<ScriptableObject>("Items").Any(o => o.name == id), Is.True, id + " item asset");
    }

    [Test]
    public void KnowHow43UnlocksWithTheChickens()
    {
        Assert.That(KnowHowRules.ForHappening(KnowHowRules.Happening.ChickensKept), Is.EqualTo(new[] { KnowHowRules.Chickens }));
        Assert.That(KnowHowRules.ForItem(ChickenRules.FeedId), Does.Contain(KnowHowRules.Chickens));
        Assert.That(KnowHowRules.TryGet(KnowHowRules.Chickens, out var entry), Is.True);
        Assert.That(entry.title, Is.EqualTo("Keeping Chickens"));
        string doc = File.ReadAllText(Path.Combine(Application.dataPath, "../../../05_Documentation/Game_Systems/Journal_KnowHow_Text.md")).Replace("\r\n", "\n");
        Assert.That(doc, Does.Contain("## 43. Keeping Chickens"));
        foreach (string para in entry.body.Split(new[] { "\n\n" }, StringSplitOptions.None))
            Assert.That(doc, Does.Contain(para), "word for word in the journal doc");
    }

    [Test]
    public void TheCoopIsAStagedSiteInFarmingAndLivestock()
    {
        Assert.That(Find("ChickenCoop"), Is.Not.Null);
        Assert.That(Find("LivestockManager"), Is.Not.Null);
        Assert.That(Find("CoopScreen"), Is.Not.Null);
        string wood = SourceText("Scripts/Managers/WoodManager.cs");
        Assert.That(wood, Does.Contain("CabinElectricHeater, ChickenCoopSite, ChickenCoopKitSite, ChickenCoop,"), "appended");
        Assert.That(wood, Does.Contain("PileKind.TanningVatSite, PileKind.ChickenCoopSite, PileKind.ChickenCoopKitSite,"), "buildable");
        string sites = SourceText("Scripts/Managers/WellsAndOuthouses.cs");
        Assert.That(sites, Does.Contain("case PileKind.ChickenCoopKitSite: return PileKind.ChickenCoop;"));
        Assert.That(sites, Does.Contain("case PileKind.ChickenCoopKitSite: return ChickenRules.KitBlows;"));
        Assert.That(SourceText("Scripts/UI/CraftingScreen.cs"), Does.Contain("case PileKind.ChickenCoop:").And.Contain("case PileKind.GoatShed: return BuildCategories[8];"), "L1d and L2a share the line: the Processing Station and the Goat Shed");
        Assert.That(SourceText("Scripts/Managers/LivestockManager.cs"), Does.Contain("string ISaveable.SaveFile => \"livestock\";"));
        Assert.That(SourceText("Scripts/UI/PhoneView.cs"), Does.Contain("Section(\"Chickens\");"));
        Assert.That(ChickenRules.KitBlows, Is.LessThan(ChickenRules.BuildBlows), "the kit goes up faster");
    }

    [Test]
    public void TheCoopScreenTextIsLarge()
    {
        foreach (int size in new[] { CoopScreenSize("TitleSize"), CoopScreenSize("StatusSize"), CoopScreenSize("RowSize"), CoopScreenSize("ButtonSize"), CoopScreenSize("BodySize"), CoopScreenSize("CloseSize") })
            Assert.That(size, Is.GreaterThanOrEqualTo(26));
        Assert.That(CoopScreenSize("Columns") * CoopScreenSize("RowsPerColumn"), Is.EqualTo(ChickenRules.Capacity), "a row for every bird");
    }

    static int CoopScreenSize(string name) => (int)Find("CoopScreen").GetField(name).GetValue(null);
}
