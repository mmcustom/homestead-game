using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Slice L3: rabbits (Mike, 2026-12-01: a Rabbitry shed of cages; Hay, Rabbit Pellets, garden greens and a fenced run; breeding all year, slower in deep winter;
// foxes and raccoons at night, summer heat and the Vet; butchering like the chicken, the pelt as Small Furs; a starter trio; the manure straight to the garden;
// live rabbits sold as breeding stock).
public class RabbitsL3Tests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");
    static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);
    static string JournalDoc() => File.ReadAllText(Path.Combine(Application.dataPath, "../../../05_Documentation/Game_Systems/Journal_KnowHow_Text.md")).Replace("\r\n", "\n");

    [Test]
    public void TheyEatGrassOnlyWhenOutThenGreensPelletsAndHay()
    {
        float grass = 1f, greens = 0.1f, pellets = 1f, hay = 1f;
        Assert.That(RabbitRules.Eat(0.3f, false, ref grass, ref greens, ref pellets, ref hay), Is.True);
        Assert.That(grass, Is.EqualTo(1f), "shut in, they don't graze");
        Assert.That(greens, Is.EqualTo(0f).Within(0.0001f));
        Assert.That(pellets, Is.EqualTo(0.8f).Within(0.0001f));
        Assert.That(RabbitRules.Eat(0.5f, true, ref grass, ref greens, ref pellets, ref hay), Is.True);
        Assert.That(grass, Is.EqualTo(0.5f).Within(0.0001f), "out in the run, grass first");
        grass = 0f; pellets = 0f; hay = 0.05f;
        Assert.That(RabbitRules.Eat(0.2f, true, ref grass, ref greens, ref pellets, ref hay), Is.False, "short of food");
    }

    [Test]
    public void TheyGrazeByDayWithTheDoorOpenAndARun()
    {
        Assert.That(RabbitRules.Grazing(12, false, 30f), Is.True);
        Assert.That(RabbitRules.Grazing(12, true, 30f), Is.False, "the door shut");
        Assert.That(RabbitRules.Grazing(22, false, 30f), Is.False, "night");
        Assert.That(RabbitRules.Grazing(12, false, 2f), Is.False, "no run");
        Assert.That(RabbitRules.GrassAfter(0f, 30f, 3, 24f), Is.EqualTo(0f), "no grass grows in winter");
        Assert.That(RabbitRules.RabbitsARunFeeds(4.8f * 4.8f * 4f, 0), Is.GreaterThanOrEqualTo(8), "a wattle ring of 8 sections keeps a rabbitry in spring");
    }

    // Playtest 2026-12-23: the feeder held exactly one bag, so a bag would only go in when it was empty (13/25 kg: "won't let me put more pellets in").
    [Test]
    public void ABagTopsUpAHalfFullFeederAndABaleAHalfFullRack()
    {
        Assert.That(RabbitRules.SecondaryPrompt(0, 0f, 1, 13f, 0f, 0f, 0, 0), Is.EqualTo("Pour a bag of Rabbit Pellets in the feeder"));
        Assert.That(RabbitRules.SecondaryPrompt(1, 10f, 0, 0f, 0f, 0f, 0, 0), Is.EqualTo("Put a bale of Hay in the rack"));
        Assert.That(RabbitRules.FeederCapKg, Is.EqualTo(2 * RabbitRules.BagKg), "two bags, like the chicken feeder");
        Assert.That(RabbitRules.RackCapKg, Is.EqualTo(2 * RabbitRules.BaleKg));
    }

    [Test]
    public void ABagAndABaleLastTheTrioWeeksAndTheCrocksDays()
    {
        float trio = 3 * RabbitRules.FeedGrownKg;
        Assert.That(RabbitRules.BagKg / trio, Is.InRange(30f, 60f));
        Assert.That(RabbitRules.BagKg / (RabbitRules.Capacity * RabbitRules.FeedGrownKg), Is.InRange(14f, 17f), "the Pellets tip: a bag feeds 8 rabbits two weeks");
        Assert.That(RabbitRules.WaterCapL / (3 * RabbitRules.WaterGrownL), Is.InRange(10f, 15f));
        Assert.That(RabbitRules.StarterTrioCents, Is.LessThan(2 * RabbitRules.DoeCents + RabbitRules.BuckCents));
        Assert.That(RabbitRules.Fits(0, 0, 3), Is.True);
        Assert.That(RabbitRules.Fits(6, 0, 3), Is.False, "8 cages");
    }

    [Test]
    public void KitsNurseSixWeeksAndAreGrownAtFiveMonths()
    {
        Assert.That(RabbitRules.IsKit(10f), Is.True);
        Assert.That(RabbitRules.FeedKgPerDay(10f, false), Is.EqualTo(0f), "kits take nothing of their own");
        Assert.That(RabbitRules.FeedKgPerDay(200f, true), Is.GreaterThan(RabbitRules.FeedKgPerDay(200f, false)), "a nursing doe eats more");
        Assert.That(RabbitRules.RabbitName(false, 10f), Is.EqualTo("Kit"));
        Assert.That(RabbitRules.RabbitName(true, 80f), Is.EqualTo("Young buck"));
        Assert.That(RabbitRules.RabbitName(false, 200f), Is.EqualTo("Doe"));
        Assert.That(RabbitRules.SellCents(false, 10f), Is.EqualTo(0L), "never an unweaned kit");
        Assert.That(RabbitRules.SellCents(false, 80f), Is.EqualTo(RabbitRules.YoungCents));
        Assert.That(RabbitRules.SellCents(true, 200f), Is.EqualTo(RabbitRules.BuckCents / 2));
    }

    [Test]
    public void BreedingIsTheirChoiceAllYearSlowerInDeepWinter()
    {
        Assert.That(RabbitRules.BreedRefusal(false, 200f, 1f, 0f, 0f, -1f, true, -1, 5), Is.Null);
        Assert.That(RabbitRules.BreedRefusal(true, 200f, 1f, 0f, 0f, -1f, true, -1, 5), Is.Not.Null, "a buck");
        Assert.That(RabbitRules.BreedRefusal(false, 100f, 1f, 0f, 0f, -1f, true, -1, 5), Is.Not.Null, "too young");
        Assert.That(RabbitRules.BreedRefusal(false, 200f, 1f, 0f, 10f, -1f, true, -1, 5), Is.Not.Null, "carrying");
        Assert.That(RabbitRules.BreedRefusal(false, 200f, 1f, 0f, 0f, 20f, true, -1, 5), Is.Not.Null, "kits under 4 weeks");
        Assert.That(RabbitRules.BreedRefusal(false, 200f, 1f, 0f, 0f, 30f, true, -1, 5), Is.Null, "kits past 4 weeks");
        Assert.That(RabbitRules.BreedRefusal(false, 200f, 1f, 0f, 0f, -1f, false, -1, 5), Is.Not.Null, "no buck");
        Assert.That(RabbitRules.BreedRefusal(false, 200f, 1f, 0f, 0f, -1f, true, 5, 5), Is.Not.Null, "once a day");
        Assert.That(RabbitRules.DeepWinter(10), Is.True, "January");
        Assert.That(RabbitRules.DeepWinter(3), Is.False, "June");
        Assert.That(RabbitRules.TakeChanceIn(10), Is.LessThan(RabbitRules.TakeChanceIn(3)));
        for (float r = 0f; r < 1f; r += 0.05f)
        {
            Assert.That(RabbitRules.LitterSize(r, false), Is.InRange(4, 8));
            Assert.That(RabbitRules.LitterSize(r, true), Is.InRange(2, 5));
        }
        Assert.That(RabbitRules.GestationDays, Is.EqualTo(31f));
    }

    [Test]
    public void DroppingsGatherAndShovelOutAsManure()
    {
        float tray = RabbitRules.ManureAfter(0f, 8, 24f * 10f);
        Assert.That(tray, Is.EqualTo(12f).Within(0.01f), "8 rabbits, 10 days");
        Assert.That(RabbitRules.Loads(tray), Is.EqualTo(2));
        Assert.That(RabbitRules.ManureAfter(39f, 8, 240f), Is.EqualTo(RabbitRules.TrayCapKg), "the tray holds 40 kg");
        Assert.That(RabbitRules.TrayFull(RabbitRules.TrayCapKg), Is.True);
        Assert.That(RabbitRules.SickChance(0f, true), Is.EqualTo(2f * RabbitRules.SickChance(0f, false)).Within(1e-7f), "a full tray sickens them");
        string beds = SourceText("Scripts/World/GardenBeds.cs");
        Assert.That(beds, Does.Contain("Carried(RabbitRules.ManureId)"), "spread like Fertilizer");
    }

    [Test]
    public void HeatAndRaiders()
    {
        Assert.That(RabbitRules.HeatChance(25f, true, true), Is.EqualTo(0f));
        Assert.That(RabbitRules.HeatChance(33f, true, true), Is.EqualTo(RabbitRules.HeatChanceExposed), "out in the sunny run");
        Assert.That(RabbitRules.HeatChance(33f, false, false), Is.EqualTo(RabbitRules.HeatChanceExposed), "no water");
        Assert.That(RabbitRules.HeatChance(33f, false, true), Is.EqualTo(RabbitRules.HeatChanceSheltered), "shut in the shade with water");
        Assert.That(RabbitRules.Raider(0.1f), Is.EqualTo("fox"));
        Assert.That(RabbitRules.Raider(0.9f), Is.EqualTo("raccoon"));
    }

    [Test]
    public void ARabbitGivesMeatAPeltAndNothingWasted()
    {
        var grown = RabbitButcherRules.Yield(200f);
        Assert.That(grown.Select(y => y.item), Is.EqualTo(new[] { "whole_rabbit", "small_furs", "giblets", "soup_bones", "chicken_offal" }));
        var young = RabbitButcherRules.Yield(80f);
        Assert.That(young.Select(y => y.item), Does.Not.Contain("giblets"));
        Assert.That(young.Select(y => y.item), Does.Contain("small_furs"), "the pelt is Small Furs");
        Assert.That(RabbitButcherRules.DressStrokesFor(200f), Is.GreaterThan(RabbitButcherRules.DressStrokesFor(80f)));
        Assert.That(SourceText("Scripts/Survival/Cooking.cs"), Does.Contain("{ \"whole_rabbit\", \"roast_rabbit\" },"));
        foreach (string id in new[] { RabbitButcherRules.WholeId, RabbitButcherRules.RoastId, RabbitRules.PelletsId, RabbitRules.ManureId })
            Assert.That(Resources.LoadAll<ScriptableObject>("Items").Any(o => o.name == id), Is.True, id + " has an item");
        Assert.That(MarketCatalog.Rows.Any(r => r.itemId == RabbitButcherRules.WholeId && r.kind == MarketKind.Bought), Is.True);
        Assert.That(MarketCatalog.Rows.Any(r => r.itemId == RabbitRules.PelletsId && r.kind == MarketKind.Stocked), Is.True);
    }

    [Test]
    public void TheRabbitryIsAStagedSiteInFarmingAndLivestock()
    {
        foreach (string t in new[] { "Rabbitry", "RabbitHerd", "RabbitScreen", "RabbitState", "RabbitOrder" })
            Assert.That(Find(t), Is.Not.Null, t);
        string wood = SourceText("Scripts/Managers/WoodManager.cs");
        Assert.That(wood, Does.Contain("GoatShed, MilkStand, RabbitrySite, Rabbitry, SplitRailFence"), "appended, and later kinds follow it"); // 2026-12-12: more kinds were added after the Rabbitry
        Assert.That(wood, Does.Contain("PileKind.MilkStand, PileKind.RabbitrySite"), "buildable");
        string sites = SourceText("Scripts/Managers/WellsAndOuthouses.cs");
        Assert.That(sites, Does.Contain("case PileKind.RabbitrySite: return PileKind.Rabbitry;"));
        Assert.That(sites, Does.Contain("case PileKind.RabbitrySite: return RabbitRules.BuildBlows;"));
        Assert.That(SourceText("Scripts/UI/CraftingScreen.cs"), Does.Contain("case PileKind.Rabbitry:\n            case PileKind.GoatShed: return BuildCategories[8];"));
        Assert.That(SourceText("Scripts/UI/PhoneView.cs"), Does.Contain("Section(\"Rabbits\");"));
        string stock = SourceText("Scripts/Managers/LivestockManager.cs");
        Assert.That(stock, Does.Contain("public List<RabbitState> rabbits = new List<RabbitState>();"), "saved with the birds and goats");
        Assert.That(stock, Does.Contain("state.rabbits = new List<RabbitState>();"), "a save from before L3 loads");
        Assert.That(stock, Does.Contain("RabbitHour(wood, day, hourOfDay, season);"));
        Assert.That(SourceText("Scripts/World/ProcessingStation.cs"), Does.Contain("RabbitStroke(s);"));
    }

    [Test]
    public void TheWordsFitTheirPlaces()
    {
        foreach (string id in new[] { RabbitRules.PelletsId, RabbitRules.ManureId, RabbitButcherRules.WholeId, RabbitButcherRules.RoastId, VetRules.WoundKitId, VetRules.MedicineId })
        {
            string tip = KnowHowRules.ItemTip(id);
            Assert.That(tip, Is.Not.Null.And.Not.Empty, id);
            Assert.That(tip.Length, Is.LessThanOrEqualTo(80), id);
        }
        Type screen = Find("RabbitScreen");
        foreach (string size in new[] { "TitleSize", "StatusSize", "RowSize", "ButtonSize", "BodySize", "CloseSize" })
            Assert.That((int)screen.GetField(size).GetValue(null), Is.GreaterThanOrEqualTo(26), size + ": Mike can't read small text");
    }

    [Test]
    public void KnowHowEntriesAreWordForWordInTheJournalDoc()
    {
        string doc = JournalDoc();
        Assert.That(KnowHowRules.ForHappening(KnowHowRules.Happening.RabbitsKept), Does.Contain(KnowHowRules.Rabbits));
        Assert.That(KnowHowRules.ForHappening(KnowHowRules.Happening.RabbitButchered), Does.Contain(KnowHowRules.RabbitButcher));
        Assert.That(KnowHowRules.ForItem(RabbitRules.PelletsId), Does.Contain(KnowHowRules.Rabbits));
        Assert.That(KnowHowRules.ForItem(RabbitButcherRules.WholeId), Does.Contain(KnowHowRules.RabbitButcher));
        foreach (var (id, heading) in new[] { (KnowHowRules.Rabbits, "## 55. Keeping Rabbits"), (KnowHowRules.RabbitButcher, "## 56. Butchering a Rabbit") })
        {
            Assert.That(KnowHowRules.TryGet(id, out KnowHowRules.Entry entry), Is.True);
            Assert.That(doc, Does.Contain(heading));
            foreach (string para in entry.body.Split(new[] { "\n\n" }, StringSplitOptions.None))
                Assert.That(doc, Does.Contain(para), "word for word in the journal doc");
        }
    }
}
