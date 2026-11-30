using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Slice L2c: cheese and butter (Mike, 2026-11-29: soft cheese only; the cream rises, then a churn; made in the Kitchen; rennet bought, or later from a kid).
public class DairyL2cTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");
    static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);

    [Test]
    public void SoftCheeseNeedsMilkSaltAndRennetAndCreamJustMilk()
    {
        Assert.That(DairyRules.CanCheese(4, 1, 1), Is.True);
        Assert.That(DairyRules.CanCheese(4, 1, 0), Is.False, "no rennet");
        Assert.That(DairyRules.CanCheese(3, 1, 1), Is.False);
        Assert.That(DairyRules.CanCream(4), Is.True);
        Assert.That(DairyRules.CanCream(3), Is.False);
        Assert.That(DairyRules.SkimmedBack + DairyRules.CreamGiven, Is.EqualTo(DairyRules.CreamMilk), "nothing lost but the cream itself");
    }

    [Test]
    public void BatchesTakeTheirHours()
    {
        Assert.That(DairyRules.Ready(DairyRules.CheeseJob, 100.0, 111.9), Is.False);
        Assert.That(DairyRules.Ready(DairyRules.CheeseJob, 100.0, 112.0), Is.True);
        Assert.That(DairyRules.Ready(DairyRules.CreamJob, 100.0, 112.0), Is.False, "a day for the cream to rise");
        Assert.That(DairyRules.HoursLeft(DairyRules.CreamJob, 100.0, 112.0), Is.EqualTo(12f).Within(0.001f));
        Assert.That(DairyRules.Ready(null, 0.0, 1000.0), Is.False);
    }

    [Test]
    public void CheeseAndButterAreWorthMoreThanTheMilk()
    {
        long milk = MarketCatalog.Rows.First(r => r.itemId == DairyRules.MilkId).baseCents;
        Assert.That(DairyRules.CheeseCents, Is.GreaterThan(DairyRules.CheeseMilk * milk + DairyRules.RennetCents));
        Assert.That(DairyRules.ButterCents, Is.GreaterThan(DairyRules.ChurnCream * (milk * DairyRules.CreamMilk - milk * DairyRules.SkimmedBack)));
        foreach (string id in new[] { DairyRules.CheeseId, DairyRules.ButterId })
            Assert.That(MarketCatalog.Rows.Any(r => r.itemId == id && r.kind == MarketKind.Bought && r.group == MarketGroup.Farm), Is.True, id);
        foreach (string id in new[] { DairyRules.RennetId, DairyRules.ChurnId })
        {
            Assert.That(MarketCatalog.Rows.Any(r => r.itemId == id && r.kind == MarketKind.Stocked), Is.True, id);
            Assert.That(LedgerCategories.PurchaseIsListed(id), Is.True, id);
        }
    }

    [Test]
    public void EveryDairyItemHasATipAnAssetAndKnowHow49()
    {
        foreach (string id in new[] { DairyRules.RennetId, DairyRules.CheeseId, DairyRules.CreamId, DairyRules.ButterId, DairyRules.ButtermilkId, DairyRules.ChurnId })
        {
            Assert.That(KnowHowRules.ItemTip(id), Is.Not.Null.And.Length.LessThanOrEqualTo(80), id);
            Assert.That(Resources.LoadAll<ScriptableObject>("Items").Any(o => o.name == id), Is.True, id + " item asset");
        }
        Assert.That(KnowHowRules.ForHappening(KnowHowRules.Happening.DairyMade), Is.EqualTo(new[] { KnowHowRules.Dairy }));
        Assert.That(KnowHowRules.TryGet(KnowHowRules.Dairy, out var entry), Is.True);
        Assert.That(entry.title, Is.EqualTo("Cheese and Butter"));
        string doc = File.ReadAllText(Path.Combine(Application.dataPath, "../../../05_Documentation/Game_Systems/Journal_KnowHow_Text.md")).Replace("\r\n", "\n");
        Assert.That(doc, Does.Contain("## 49. Cheese and Butter"));
        foreach (string para in entry.body.Split(new[] { "\n\n" }, StringSplitOptions.None))
            Assert.That(doc, Does.Contain(para), "word for word in the journal doc");
    }

    [Test]
    public void TheCountertopDoesTheDairyWork()
    {
        Assert.That(Find("Dairy"), Is.Not.Null);
        string placed = SourceText("Scripts/World/PlacedStructure.cs");
        Assert.That(placed, Does.Contain("case PileKind.Countertop: return Dairy.Prompt(state, Name);"));
        Assert.That(placed, Does.Contain("case PileKind.Countertop: Dairy.Interact(state); break;"));
        Assert.That(placed, Does.Not.Contain("nothing to do at it yet"));
        Assert.That(SourceText("Scripts/Player/MeleeAttack.cs"), Does.Contain("Dairy.ChurnStroke(player)"));
    }
}
