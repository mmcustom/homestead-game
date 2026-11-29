using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Slice L1c: the coop door, foxes and hawks (Mike, 2026-11-29: a manual door plus an automatic one to buy; a fox at night, a hawk by day, a rooster halving
// the hawk; the fox sometimes seen, chased off by coming near, and huntable; "now and then").
public class PredatorsL1cTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void TheAutomaticDoorShutsAtDuskAndOpensAtDawn()
    {
        Assert.That(ChickenRules.AutoShut(20), Is.True);
        Assert.That(ChickenRules.AutoShut(23), Is.True);
        Assert.That(ChickenRules.AutoShut(5), Is.True);
        Assert.That(ChickenRules.AutoShut(6), Is.False);
        Assert.That(ChickenRules.AutoShut(12), Is.False);
        int flags = ChickenRules.With(0, ChickenRules.DoorShutFlag, true);
        Assert.That(ChickenRules.Flag(flags, ChickenRules.DoorShutFlag), Is.True);
        Assert.That(ChickenRules.Flag(ChickenRules.With(flags, ChickenRules.DoorShutFlag, false), ChickenRules.DoorShutFlag), Is.False);
    }

    [Test]
    public void TheHawkIsStoppedByNettingOrAShutDoorAndHalvedByARooster()
    {
        Assert.That(ChickenRules.HawkChance(true, false, false), Is.EqualTo(0f));
        Assert.That(ChickenRules.HawkChance(false, true, false), Is.EqualTo(0f));
        Assert.That(ChickenRules.HawkChance(false, false, false), Is.EqualTo(1f / 7f).Within(1e-6f), "about once a week");
        Assert.That(ChickenRules.HawkChance(false, false, true), Is.EqualTo(0.5f / 7f).Within(1e-6f), "the rooster halves it");
        Assert.That(ChickenRules.FoxChancePerNight, Is.EqualTo(0.25f), "about one night in four");
    }

    [Test]
    public void RFitsThenPoursThenWorksTheDoor()
    {
        Assert.That(ChickenRules.SecondaryPrompt(1, 0f, 5, 0, true, false, false, false, false), Does.Contain("Automatic Coop Door"));
        Assert.That(ChickenRules.SecondaryPrompt(1, 0f, 5, 0, false, false, true, false, false), Does.Contain("Run Netting"));
        Assert.That(ChickenRules.SecondaryPrompt(1, 0f, 0, 0, false, false, false, false, false), Does.Contain("feeder"));
        Assert.That(ChickenRules.SecondaryPrompt(0, 0f, 0, 0, false, false, false, false, false), Does.StartWith("Shut the pop door"));
        Assert.That(ChickenRules.SecondaryPrompt(0, 0f, 0, 0, false, false, false, false, true), Is.EqualTo("Open the pop door"));
    }

    [Test]
    public void TheFittingsAreSoldAndTheFoxIsAnAnimal()
    {
        foreach (string id in new[] { ChickenRules.AutoDoorId, ChickenRules.NettingId })
        {
            Assert.That(MarketCatalog.Rows.Any(r => r.itemId == id && r.kind == MarketKind.Stocked), Is.True, id);
            Assert.That(LedgerCategories.PurchaseIsListed(id), Is.True, id);
            Assert.That(KnowHowRules.ItemTip(id), Is.Not.Null.And.Length.LessThanOrEqualTo(80), id);
            Assert.That(KnowHowRules.ForItem(id), Does.Contain(KnowHowRules.Predators), id);
            Assert.That(Resources.LoadAll<ScriptableObject>("Items").Any(o => o.name == id), Is.True, id + " item asset");
        }
        GameObject fox = Resources.Load<GameObject>("Wildlife/Fox");
        Assert.That(fox, Is.Not.Null, "Resources/Wildlife/Fox");
        Component animal = fox.GetComponent("Animal");
        Assert.That(animal, Is.Not.Null);
        Assert.That(animal.GetType().GetProperty("SpeciesId").GetValue(animal), Is.EqualTo("fox"));
        Assert.That(FenceRules.EatReach("fox"), Is.GreaterThan(1f), "it stops at the run's side");
    }

    [Test]
    public void KnowHow45AndTheWiring()
    {
        Assert.That(KnowHowRules.ForHappening(KnowHowRules.Happening.FlockGuarded), Is.EqualTo(new[] { KnowHowRules.Predators }));
        Assert.That(KnowHowRules.TryGet(KnowHowRules.Predators, out var entry), Is.True);
        Assert.That(entry.title, Is.EqualTo("Guarding the Flock"));
        string doc = File.ReadAllText(Path.Combine(Application.dataPath, "../../../05_Documentation/Game_Systems/Journal_KnowHow_Text.md")).Replace("\r\n", "\n");
        Assert.That(doc, Does.Contain("## 45. Guarding the Flock"));
        foreach (string para in entry.body.Split(new[] { "\n\n" }, StringSplitOptions.None))
            Assert.That(doc, Does.Contain(para), "word for word in the journal doc");
        Assert.That(SourceText("Scripts/Wildlife/Animal.cs"), Does.Contain("ChickenCoop.FoxAte(raidBed);"));
        Assert.That(SourceText("Scripts/Managers/LivestockManager.cs"), Does.Contain("WildlifeManager.Instance.SendRaider(\"fox\", coop)"));
        Assert.That(SourceText("Scripts/Managers/WildlifeManager.cs"), Does.Contain("AddFox();"));
    }
}
