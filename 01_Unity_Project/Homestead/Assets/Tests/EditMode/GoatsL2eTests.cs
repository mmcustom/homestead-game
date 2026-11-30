using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Slice L2e: butchering a goat at the Gambrel on the Processing Station (Mike, 2026-11-29: any goat; like a deer, smaller; its own Goat Hide for the Hide Frame
// that tans into Goat Leather; keep all kids).
public class GoatsL2eTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static int CountOf(System.Collections.Generic.List<(string item, int count)> yield, string id) => yield.Where(y => y.item == id).Sum(y => y.count);

    [Test]
    public void AGoatGivesLikeADeerButSmaller()
    {
        var doe = GoatButcherRules.Yield(false, 400f);
        var buck = GoatButcherRules.Yield(true, 400f);
        var young = GoatButcherRules.Yield(false, 200f);
        var kid = GoatButcherRules.Yield(true, 60f);
        Assert.That(CountOf(doe, GoatButcherRules.MeatId), Is.EqualTo(5));
        Assert.That(CountOf(buck, GoatButcherRules.MeatId), Is.EqualTo(6));
        Assert.That(CountOf(young, GoatButcherRules.MeatId), Is.EqualTo(3));
        Assert.That(CountOf(kid, GoatButcherRules.MeatId), Is.EqualTo(2));
        Assert.That(CountOf(buck, GoatButcherRules.MeatId), Is.LessThan(8), "smaller than a deer's 8");
        foreach (var y in new[] { doe, buck, young, kid })
        {
            Assert.That(CountOf(y, HideRules.GoatHideId), Is.EqualTo(1), "every goat gives a hide");
            Assert.That(CountOf(y, ProcessingRules.SoupBonesId), Is.GreaterThan(0));
            Assert.That(CountOf(y, ProcessingRules.OffalId), Is.GreaterThan(0));
        }
        Assert.That(CountOf(kid, DairyRules.RennetId), Is.EqualTo(2), "a kid's stomach gives rennet");
        Assert.That(CountOf(doe, DairyRules.RennetId), Is.EqualTo(0));
        Assert.That(CountOf(kid, GoatButcherRules.SinewId), Is.EqualTo(0));
        Assert.That(CountOf(doe, GoatButcherRules.SinewId), Is.EqualTo(1));
        Assert.That(GoatButcherRules.DressStrokesFor(60f), Is.LessThan(GoatButcherRules.DressStrokesFor(400f)), "a kid is quicker work");
        Assert.That(GoatButcherRules.Dressed(true, 60f), Does.Contain("Rennet"));
    }

    [Test]
    public void TheGambrelFitsWithItsOwnFlagAndMarkers()
    {
        Assert.That(GoatButcherRules.GambrelFlag & ProcessingRules.PluckerFlag, Is.EqualTo(0), "its own bit beside the Drum Plucker's");
        Assert.That(GoatButcherRules.IsGoatMarker(GoatButcherRules.WaitingMarker) && GoatButcherRules.IsGoatMarker(GoatButcherRules.HungMarker), Is.True);
        Assert.That(GoatButcherRules.IsGoatMarker(ProcessingRules.LiveMarker), Is.False, "a bird is not a goat");
        Assert.That(GoatButcherRules.BuckOf(GoatButcherRules.KindCode(true)) && !GoatButcherRules.BuckOf(GoatButcherRules.KindCode(false)), Is.True);
        Assert.That(GoatButcherRules.Prompt(GoatButcherRules.WaitingMarker), Does.Contain("back to the shed"), "E undoes the choice");
    }

    [Test]
    public void AGoatHideSaltsScrapesAndTansIntoGoatLeather()
    {
        Assert.That(HideRules.IsRawHide(HideRules.GoatHideId), Is.True, "it spoils");
        Assert.That(HideRules.TryFind(HideRules.GoatHideId, out string salted, out int salt) && salted == HideRules.SaltedGoatHideId && salt == 1, Is.True);
        Assert.That(HideFrameRules.KindOf(HideRules.GoatHideId), Is.EqualTo(HideFrameRules.Kind.Goat));
        Assert.That(HideFrameRules.KindOf(HideRules.SaltedGoatHideId), Is.EqualTo(HideFrameRules.Kind.Goat));
        Assert.That(HideFrameRules.MaxOn(HideFrameRules.Kind.Goat), Is.EqualTo(1));
        Assert.That(HideFrameRules.StrokesFor(HideFrameRules.Kind.Goat), Is.InRange(HideFrameRules.FursStrokes + 1, HideFrameRules.DeerStrokes - 1));
        Assert.That(HideFrameRules.OutputFor(HideFrameRules.Kind.Goat), Is.EqualTo(HideFrameRules.GoatRawhideId));
        Assert.That(HideFrameRules.IsOutput(HideFrameRules.GoatRawhideId), Is.True);
        Assert.That(HideFrameRules.Softens(HideFrameRules.GoatRawhideId), Is.False, "it goes to the vat");
        Assert.That(HideFrameRules.Header(HideFrameRules.Phase.Done, HideFrameRules.Kind.Goat, 0, 0f, true, true, "Goat Rawhide", 1), Does.Contain("Tanning Vat"));
        Assert.That(TanningVatRules.LeatherFor(HideFrameRules.GoatRawhideId), Is.EqualTo(TanningVatRules.GoatLeatherId));
        Assert.That(TanningVatRules.LeatherFor(TanningVatRules.RawhideId), Is.EqualTo(TanningVatRules.LeatherId));
        Assert.That(TanningVatRules.Tanned(1, 2), Does.Contain("Goat Leather"));
        Assert.That(TanningVatRules.GoatLeatherCents, Is.LessThan(TanningVatRules.LeatherCents));
    }

    [Test]
    public void GoatMeatIsFoodLikeVenison()
    {
        Assert.That(SourceText("Scripts/Survival/Cooking.cs"), Does.Contain("{ \"goat_meat\", \"cooked_goat\" }"), "it cooks at a fire");
        Assert.That(SaltRules.TryFind(GoatButcherRules.MeatId, out string s) && s == SaltRules.SaltMeatId, Is.True);
        Assert.That(DryingRules.TryFind(GoatButcherRules.MeatId, out string d, out _) && d == DryingRules.DriedMeatId, Is.True);
        Assert.That(SmokeRules.RawIds, Does.Contain(GoatButcherRules.MeatId));
        Assert.That(DryingRules.CookedCents(GoatButcherRules.MeatId), Is.EqualTo(GoatButcherRules.CookedCents), "the cooked row's price");
    }

    [Test]
    public void TheNewGoodsAreBoughtSoldAndHaveItems()
    {
        Assert.That(MarketCatalog.Rows.Any(r => r.itemId == GoatButcherRules.GambrelId && r.kind == MarketKind.Stocked), Is.True);
        Assert.That(LedgerCategories.PurchaseIsListed(GoatButcherRules.GambrelId), Is.True);
        foreach (string id in new[] { GoatButcherRules.MeatId, GoatButcherRules.CookedId, HideRules.GoatHideId, HideRules.SaltedGoatHideId, HideFrameRules.GoatRawhideId, TanningVatRules.GoatLeatherId })
            Assert.That(MarketCatalog.Rows.Any(r => r.itemId == id && r.kind == MarketKind.Bought), Is.True, id);
        foreach (string id in new[] { GoatButcherRules.GambrelId, GoatButcherRules.MeatId, GoatButcherRules.CookedId, HideRules.GoatHideId, HideRules.SaltedGoatHideId, HideFrameRules.GoatRawhideId, TanningVatRules.GoatLeatherId })
        {
            Assert.That(Resources.LoadAll<ScriptableObject>("Items").Any(o => o.name == id), Is.True, "item asset " + id);
            Assert.That(KnowHowRules.ItemTip(id), Is.Not.Null.And.Length.LessThanOrEqualTo(80), id);
            Assert.That(KnowHowRules.ForItem(id), Is.EqualTo(new[] { KnowHowRules.Butchering }), id);
        }
    }

    [Test]
    public void KnowHow51IsWordForWordInTheJournal()
    {
        Assert.That(KnowHowRules.ForHappening(KnowHowRules.Happening.GoatButchered), Is.EqualTo(new[] { KnowHowRules.Butchering }));
        Assert.That(KnowHowRules.TryGet(KnowHowRules.Butchering, out var entry), Is.True);
        Assert.That(entry.title, Is.EqualTo("Butchering a Goat"));
        string doc = File.ReadAllText(Path.Combine(Application.dataPath, "../../../05_Documentation/Game_Systems/Journal_KnowHow_Text.md")).Replace("\r\n", "\n");
        Assert.That(doc, Does.Contain("## 51. Butchering a Goat"));
        foreach (string para in entry.body.Split(new[] { "\n\n" }, StringSplitOptions.None))
            Assert.That(doc, Does.Contain(para), "word for word in the journal doc");
    }

    [Test]
    public void EveryKidIsKeptAndTheHooksAreInPlace()
    {
        string stock = SourceText("Scripts/Managers/LivestockManager.cs");
        Assert.That(stock, Does.Contain("const int sold = 0;"), "no more selling kids with no room");
        Assert.That(stock, Does.Contain("public int atGambrel;"));
        Assert.That(stock, Does.Contain("public bool TakeToGambrel("));
        Assert.That(stock, Does.Contain("ProcessingStation.ReleaseGoat(goat);"), "a sold or dead goat is untied");
        string station = SourceText("Scripts/World/ProcessingStation.cs");
        Assert.That(station, Does.Contain("GoatStroke(s);"));
        Assert.That(station, Does.Contain("ReleaseGoat(goat);"));
        string screen = SourceText("Scripts/UI/GoatScreen.cs");
        Assert.That(screen, Does.Contain("GambrelClicked"));
        Assert.That(screen, Does.Contain("page"), "more than eight goats page through the rows");
        Assert.That(SourceText("Scripts/Managers/SpoilageManager.cs"), Does.Contain("TanningVatRules.GoatLeatherId"));
        Assert.That(GoatButcherRules.Crowded(10), Does.Contain("crowded"));
    }
}
