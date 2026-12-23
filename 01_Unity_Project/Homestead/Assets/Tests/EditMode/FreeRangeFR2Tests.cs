using System.IO;
using NUnit.Framework;
using UnityEngine;

// Slice FR2: free-ranging goats (docs/superpowers/specs/2026-12-22-free-range-livestock-design.md). Pure rules are tested directly; the
// game-side wiring (LivestockManager, GoatShed, GoatScreen, GoatHerd) by its source text, as the FR1 tests do.
public class FreeRangeFR2Tests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    // --- Task 7: the shed switch and the goat hour ---

    [Test]
    public void OutGoatsBrowseFirstThenEatHayAndLeaveThePenGrass()
    {
        float hay = 10f;
        Assert.That(GoatRules.EatFreeRange(2f / 24f, 1.6f / 24f, ref hay), Is.True);
        Assert.That(hay, Is.EqualTo(10f - 0.4f / 24f).Within(1e-5f));
        float none = 0f;
        Assert.That(GoatRules.EatFreeRange(2f / 24f, 0.2f / 24f, ref none), Is.False, "winter browse and an empty rack: hungry");
        float plenty = 3f;
        Assert.That(GoatRules.EatFreeRange(2f / 24f, 3f / 24f, ref plenty), Is.True);
        Assert.That(plenty, Is.EqualTo(3f), "browse covered it all: no hay taken");
    }

    [Test]
    public void FreeRangeGoatsDontHopTheFenceAndCoyotesReachOnlyThoseShutOut()
    {
        string src = SourceText("Scripts/Managers/LivestockManager.cs");
        Assert.That(src, Does.Contain("GoatRules.EatFreeRange"));
        Assert.That(src, Does.Contain("goat.outside"));
        Assert.That(src, Does.Contain("if (goat.outside || !GoatRules.MayEscape("), "an out goat is already out: no fence hop");
        Assert.That(FreeRangeRules.FoxCanReach(true, true), Is.True);
    }

    [Test]
    public void KidsFollowTheirMotherAndTheAwayOrAilingStayHome()
    {
        string src = SourceText("Scripts/Managers/LivestockManager.cs");
        Assert.That(src, Does.Contain("void UpdateGoatsOutside(WoodPileState shed, List<GoatState> goats, int hourOfDay)"));
        Assert.That(src, Does.Contain("FreeRangeRules.StaysHome(goat.ailment != VetRules.None, false, goat.Away || goat.escaped)"));
        Assert.That(FreeRangeRules.KidFollowsDays, Is.EqualTo(60f));
    }

    [Test]
    public void TheShedScreenHasAFreeRangeButton()
    {
        Assert.That(SourceText("Scripts/UI/GoatScreen.cs"), Does.Contain("GoatShed.SetFreeRange"));
        Assert.That(GoatRules.FreeRangeWords(false), Is.EqualTo("In the pen"));
        Assert.That(GoatRules.FreeRangeWords(true), Is.EqualTo("Free range"));
        Assert.That(SourceText("Scripts/World/GoatShed.cs"), Does.Contain("FreeRangeRules.ShedFreeRangeFlag"));
    }

    // --- Task 8: goats browse saplings ---

    [Test]
    public void ASmallSaplingIsEatenBackAndABiggerOneLosesTwoWeeks()
    {
        int today = 200;
        Assert.That(RegrowRules.BrowsedStamp(today - 20 + 1, today), Is.EqualTo(RegrowRules.HeldStamp(today)));
        Assert.That(RegrowRules.BrowsedStamp(today - 50 + 1, today), Is.EqualTo(today - 50 + 1 + 14));
        Assert.That(RegrowRules.Browsable(0.3f), Is.True);
        Assert.That(RegrowRules.Browsable(0.5f), Is.False, "past half grown: too tall");
        Assert.That(RegrowRules.Browsable(0f), Is.False, "a bare cut spot has nothing to eat");
    }

    [Test]
    public void FreeRangeGoatsBrowseOnceADay()
    {
        string src = SourceText("Scripts/Managers/LivestockManager.cs");
        Assert.That(src, Does.Contain("BrowseSapling("));
        Assert.That(src, Does.Contain("hourOfDay == FreeRangeRules.BrowseHour"));
        Assert.That(FreeRangeRules.SaplingBrowseChance, Is.EqualTo(0.5f));
        Assert.That(FreeRangeRules.BrowseHour, Is.EqualTo(12));
        string wood = SourceText("Scripts/Managers/WoodManager.cs");
        Assert.That(wood, Does.Contain("public bool BrowseSapling(Vector3 near, float range)"));
        Assert.That(wood, Does.Contain("RegrowRules.BrowsedStamp("));
        Assert.That(wood, Does.Contain(".deer"), "a sapling inside deer fence is safe");
    }

    // --- Task 9: drawing the herd out and home ---

    [Test]
    public void TheHerdUsesTheSharedRoam()
    {
        string src = SourceText("Scripts/World/GoatHerd.cs");
        Assert.That(src, Does.Contain("FreeRangeRoam.Spot"));
        Assert.That(src, Does.Contain("Mode.Range"));
        Assert.That(src, Does.Contain("FreeRangeRules.AddToTrail(g.trail"), "home the way they came, never through a fence");
    }

    // Ruling (FR2): goats leave and come home through a gate in their pen (you open it by turning free range on), as the hens use the run's gate.
    [Test]
    public void APensGateIsTheOneWithThePenOnOneSideAndTheYardOnTheOther()
    {
        System.Func<FenceRules.Point, bool> inPen = p => p.x > -2f && p.x < 2f && p.z > -2f && p.z < 2f;
        var fences = new System.Collections.Generic.List<FenceRules.Segment>
        {
            new FenceRules.Segment { a = new FenceRules.Point(-2f, -2f), b = new FenceRules.Point(2f, -2f), type = FenceRules.Type.Deer },
            new FenceRules.Segment { a = new FenceRules.Point(9f, 9f), b = new FenceRules.Point(10f, 9f), type = FenceRules.Type.Gate },  // a garden's gate
            new FenceRules.Segment { a = new FenceRules.Point(2f, -0.5f), b = new FenceRules.Point(2f, 0.5f), type = FenceRules.Type.Gate },
        };
        Assert.That(FenceRules.PenGate(fences, inPen, out FenceRules.Point inside, out FenceRules.Point outside), Is.True);
        Assert.That(inside.x, Is.LessThan(2f));
        Assert.That(outside.x, Is.GreaterThan(2f));
        Assert.That(System.Math.Abs(inside.z), Is.LessThan(0.01f));
        fences.RemoveAt(2);
        Assert.That(FenceRules.PenGate(fences, inPen, out _, out _), Is.False, "no gate on the pen");
    }

    [Test]
    public void ADeerFencePenWithNoGateKeepsThemIn()
    {
        Assert.That(GoatShed_CanFreeRangeRule(true, true, false), Is.False);
        Assert.That(GoatShed_CanFreeRangeRule(true, true, true), Is.True, "a gate lets them out");
        Assert.That(GoatShed_CanFreeRangeRule(true, false, false), Is.True, "wattle: they hop it");
        Assert.That(GoatShed_CanFreeRangeRule(false, false, false), Is.True, "no pen at all");
        string mgr = SourceText("Scripts/Managers/LivestockManager.cs");
        StringAssert.Contains("GoatShed.CanFreeRange(shed)", mgr);
    }

    static bool GoatShed_CanFreeRangeRule(bool pen, bool goatProof, bool gate) => FreeRangeRules.GoatsCanLeave(pen, goatProof, gate);

    [Test]
    public void AnOldSaveLoadsWithEveryGoatIn()
    {
        // GoatState is game-side (not in the test assembly): a plain bool field, appended, loads false from an old save.
        StringAssert.Contains("public bool outside;", SourceText("Scripts/Managers/LivestockManager.cs"));
    }
}
