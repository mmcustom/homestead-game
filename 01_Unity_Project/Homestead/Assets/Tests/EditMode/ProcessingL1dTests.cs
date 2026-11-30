using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Slice L1d: processing a bird by hand, and nothing wasted (Mike, 2026-11-28 and 2026-11-29: a station then the kitchen; hold the right tool for each step;
// every by-product does something; a Drum Plucker to buy).
public class ProcessingL1dTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void EachStepIsHeldWorkAndThePluckerSpeedsPlucking()
    {
        Assert.That(ProcessingRules.PluckStrokesFor(true), Is.LessThan(ProcessingRules.PluckStrokesFor(false)));
        Assert.That(ProcessingRules.Percent(1f, ProcessingRules.DispatchStrokes), Is.EqualTo(50));
        Assert.That(ProcessingRules.Percent(99f, 6), Is.EqualTo(100));
        Assert.That(ProcessingRules.DispatchAim(1f), Does.Contain("hold click"));
        Assert.That(ProcessingRules.PluckAim(0f, false), Does.Contain("hold click"));
        Assert.That(ProcessingRules.DressAim(0f), Does.Contain("hold click"));
        Assert.That(ProcessingRules.Thanks(false), Is.EqualTo("You thank the hen for her life."));
        Assert.That(ProcessingRules.Thanks(true), Is.EqualTo("You thank the rooster for his life."));
    }

    [Test]
    public void TheScaldNeedsWaterAndFirewood()
    {
        Assert.That(ProcessingRules.ScaldRefusal(7, 1), Does.Contain("water"));
        Assert.That(ProcessingRules.ScaldRefusal(8, 0), Does.Contain("Firewood"));
        Assert.That(ProcessingRules.ScaldRefusal(8, 1), Is.Null);
        Assert.That(ProcessingRules.Prompt(ProcessingRules.DispatchedMarker, 20, 3), Does.StartWith("Scald"));
        Assert.That(ProcessingRules.SecondaryPrompt(false, false, true, false, 0, 0, 0, 0), Does.Contain("Drum Plucker"));
        Assert.That(ProcessingRules.SecondaryPrompt(false, false, false, false, 2, 0, 5, 0), Does.StartWith("Fill the scald pot"));
        Assert.That(ProcessingRules.SecondaryPrompt(false, false, false, false, 2, 0, 0, 20), Does.StartWith("Lay Firewood"));
    }

    [Test]
    public void NothingIsWasted()
    {
        Assert.That(SourceText("Scripts/Survival/Cooking.cs"), Does.Contain("{ \"whole_chicken\", \"roast_chicken\" },"));
        Assert.That(SourceText("Scripts/Survival/Cooking.cs"), Does.Contain("{ \"soup_bones\", \"chicken_broth\" },"));
        Assert.That(SourceText("Scripts/Survival/Cooking.cs"), Does.Contain("inventory.AddToPlayer(ProcessingRules.CookedBonesId, done);"));
        Assert.That(CompostRules.Accepts(ProcessingRules.OffalId), Is.True);
        Assert.That(SourceText("Scripts/Managers/SpoilageManager.cs"), Does.Contain("offal * ProcessingRules.OffalAsRot"));
        string crafting = SourceText("Scripts/Inventory/Crafting.cs");
        Assert.That(crafting, Does.Contain("Make(ProcessingRules.PillowId, (ProcessingRules.FeathersId, ProcessingRules.FeathersPerPillow), (\"cordage\", 1)),"));
        Assert.That(crafting, Does.Contain("Make(ProcessingRules.FertilizerId, (ProcessingRules.CookedBonesId, ProcessingRules.BonesPerFertilizer)),"));
        Assert.That(SourceText("Scripts/Managers/SleepManager.cs"), Does.Contain("ProcessingRules.PillowSleepBonus"));
        foreach (string id in new[] { ProcessingRules.PluckedId, ProcessingRules.WholeId, ProcessingRules.RoastId, ProcessingRules.GibletsId, ProcessingRules.SoupBonesId,
                                      ProcessingRules.BrothId, ProcessingRules.CookedBonesId, ProcessingRules.OffalId, ProcessingRules.PillowId, ProcessingRules.PluckerId })
        {
            Assert.That(KnowHowRules.ItemTip(id), Is.Not.Null.And.Length.LessThanOrEqualTo(80), id + "'s tip");
            Assert.That(Resources.LoadAll<ScriptableObject>("Items").Any(o => o.name == id), Is.True, id + " item asset");
        }
    }

    [Test]
    public void ThePluckerIsSoldAndAChickenSells()
    {
        Assert.That(MarketCatalog.Rows.Any(r => r.itemId == ProcessingRules.PluckerId && r.kind == MarketKind.Stocked), Is.True);
        Assert.That(LedgerCategories.PurchaseIsListed(ProcessingRules.PluckerId), Is.True);
        Assert.That(MarketCatalog.Rows.Any(r => r.itemId == ProcessingRules.WholeId && r.kind == MarketKind.Bought), Is.True);
    }

    [Test]
    public void KnowHow46AndTheWiring()
    {
        Assert.That(KnowHowRules.ForHappening(KnowHowRules.Happening.BirdProcessed), Is.EqualTo(new[] { KnowHowRules.Processing }));
        Assert.That(KnowHowRules.TryGet(KnowHowRules.Processing, out var entry), Is.True);
        Assert.That(entry.title, Is.EqualTo("Processing a Bird"));
        string doc = File.ReadAllText(Path.Combine(Application.dataPath, "../../../05_Documentation/Game_Systems/Journal_KnowHow_Text.md")).Replace("\r\n", "\n");
        Assert.That(doc, Does.Contain("## 46. Processing a Bird"));
        foreach (string para in entry.body.Split(new[] { "\n\n" }, StringSplitOptions.None))
            Assert.That(doc, Does.Contain(para), "word for word in the journal doc");
        string melee = SourceText("Scripts/Player/MeleeAttack.cs");
        Assert.That(melee, Does.Contain("ProcessingStation.KnifeStroke(player)"));
        Assert.That(melee, Does.Contain("ProcessingStation.PluckStroke(player)"));
        Assert.That(SourceText("Scripts/Managers/WoodManager.cs"), Does.Contain("ChickenCoopKitSite, ChickenCoop, ProcessingStation,"), "appended (the Goat Shed kinds follow, L2a)");
        Assert.That(SourceText("Scripts/UI/CoopScreen.cs"), Does.Contain("LivestockManager.Instance.TakeForProcessing(bird, out string message)"));
        Assert.That(SourceText("Scripts/Managers/LivestockManager.cs"), Does.Contain("public int taken;"));
    }
}
