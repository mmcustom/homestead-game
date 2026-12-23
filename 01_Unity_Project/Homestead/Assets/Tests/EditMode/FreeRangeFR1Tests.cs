using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Slice FR1: free-ranging chickens and the shared free-range rules (Mike, 2026-12-22: chickens and goats free-range, rabbits don't; optional day by day;
// they come home at evening to their roost for shelter, food and water; the real trade-off, "as real as we can make it").
public class FreeRangeFR1Tests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void RangesAndHomeHoursMatchTheDesign()
    {
        Assert.That(FreeRangeRules.RangeMetres(FreeRangeKind.Chicken), Is.EqualTo(30f));
        Assert.That(FreeRangeRules.RangeMetres(FreeRangeKind.Goat), Is.EqualTo(40f));
        Assert.That(FreeRangeRules.IsOutHour(6.5f), Is.True);
        Assert.That(FreeRangeRules.IsOutHour(18.9f), Is.True);
        Assert.That(FreeRangeRules.IsOutHour(19f), Is.False);
        Assert.That(FreeRangeRules.IsOutHour(3f), Is.False);
    }

    [Test]
    public void FoodFoundOutsideBySeason()
    {
        Assert.That(FreeRangeRules.ChickenFoundShare(0), Is.EqualTo(1f / 3f).Within(1e-6f));
        Assert.That(FreeRangeRules.ChickenFoundShare(2), Is.EqualTo(1f / 3f).Within(1e-6f));
        Assert.That(FreeRangeRules.ChickenFoundShare(3), Is.EqualTo(0.1f).Within(1e-6f));
        Assert.That(new[] { 0, 1, 2, 3 }.Select(FreeRangeRules.GoatBrowseKg), Is.EqualTo(new[] { 1.6f, 1.8f, 1.2f, 0.2f }));
    }

    [Test]
    public void WhoGoesOut()
    {
        Assert.That(FreeRangeRules.GoesOut(true, false, 10f, false), Is.True);
        Assert.That(FreeRangeRules.GoesOut(false, false, 10f, false), Is.False, "off is today's game");
        Assert.That(FreeRangeRules.GoesOut(true, true, 10f, false), Is.False, "a shut door keeps them in");
        Assert.That(FreeRangeRules.GoesOut(true, false, 20f, false), Is.False);
        Assert.That(FreeRangeRules.GoesOut(true, false, 10f, true), Is.False, "the sick and the sitting stay home");
        Assert.That(FreeRangeRules.StaysHome(true, false, false), Is.True);
        Assert.That(FreeRangeRules.StaysHome(false, true, false), Is.True);
        Assert.That(FreeRangeRules.StaysHome(false, false, true), Is.True);
        Assert.That(FreeRangeRules.StaysHome(false, false, false), Is.False);
    }

    [Test]
    public void ADoorShutOnAnimalsOutsideShutsThemOut()
    {
        Assert.That(FreeRangeRules.ShutOut(true, true, 12f), Is.True);
        Assert.That(FreeRangeRules.ShutOut(true, true, 21f), Is.True);
        Assert.That(FreeRangeRules.ShutOut(false, true, 12f), Is.False);
        Assert.That(FreeRangeRules.ShutOut(true, false, 21f), Is.False);
    }

    [Test]
    public void TradeOffNumbers()
    {
        Assert.That(FreeRangeRules.FreeRangeHawkChance, Is.EqualTo(0.25f));
        Assert.That(FreeRangeRules.ChickenScratchBite, Is.EqualTo(FenceRules.DeerBite / 4f).Within(1e-6f));
        Assert.That(FreeRangeRules.HiddenNestChance, Is.EqualTo(0.1f));
        Assert.That(FreeRangeRules.HiddenNestCap, Is.EqualTo(12));
        Assert.That(FreeRangeRules.HiddenNestSpoilDays, Is.EqualTo(14));
        Assert.That(FreeRangeRules.CoopFreeRangeFlag & (ChickenRules.DoorShutFlag | ChickenRules.AutoDoorFlag | ChickenRules.NettingFlag), Is.EqualTo(0));
        Assert.That(FreeRangeRules.ShedFreeRangeFlag & (GoatRules.DoorShutFlag | GoatRules.GoatProofFlag), Is.EqualTo(0));
    }

    // --- Task 2: the coop switch, the hawk and the screen ---

    [Test]
    public void TheHawkComesOftenerOnAFreeRangeDayAndNettingDoesntHelp()
    {
        Assert.That(ChickenRules.HawkChance(true, false, false, true), Is.EqualTo(0.25f).Within(1e-6f));
        Assert.That(ChickenRules.HawkChance(false, false, true, true), Is.EqualTo(0.125f).Within(1e-6f));
        Assert.That(ChickenRules.HawkChance(false, true, false, true), Is.EqualTo(0f), "door shut: nobody out");
        Assert.That(ChickenRules.HawkChance(false, false, false, false), Is.EqualTo(1f / 7f).Within(1e-6f), "off is unchanged");
        Assert.That(ChickenRules.HawkTook("hen", true), Does.Contain("from the yard"));
    }

    [Test]
    public void TheCoopScreenHasAFreeRangeButton()
    {
        Assert.That(SourceText("Scripts/UI/CoopScreen.cs"), Does.Contain("ChickenCoop.SetFreeRange"));
        Assert.That(ChickenRules.FreeRangeWords(true), Is.EqualTo("Free range"));
        Assert.That(ChickenRules.FreeRangeWords(false), Is.EqualTo("In the run"));
        int flags = ChickenRules.With(ChickenRules.DoorShutFlag, FreeRangeRules.CoopFreeRangeFlag, true);
        Assert.That(ChickenRules.Flag(flags, FreeRangeRules.CoopFreeRangeFlag), Is.True);
        Assert.That(ChickenRules.Flag(flags, ChickenRules.DoorShutFlag), Is.True, "the other flags are kept");
        Assert.That(ChickenRules.Flag(ChickenRules.With(flags, FreeRangeRules.CoopFreeRangeFlag, false), FreeRangeRules.CoopFreeRangeFlag), Is.False);
        string coop = SourceText("Scripts/World/ChickenCoop.cs");
        Assert.That(coop, Does.Contain("public static bool FreeRange(WoodPileState coop)"));
        Assert.That(coop, Does.Contain("FreeRangeRules.CoopFreeRangeFlag"));
    }

    // --- Task 3: the chicken hour ---

    [Test]
    public void OutBirdsEatLessBoughtFeed()
    {
        Assert.That(FreeRangeRules.FeedNeedKg(0.3f, true, 1), Is.EqualTo(0.2f).Within(1e-6f));
        Assert.That(FreeRangeRules.FeedNeedKg(0.3f, true, 3), Is.EqualTo(0.27f).Within(1e-6f));
        Assert.That(FreeRangeRules.FeedNeedKg(0.3f, false, 1), Is.EqualTo(0.3f));
    }

    [Test]
    public void AFoxReachesBirdsShutOutsideEvenWithTheDoorShut() // Review Focus 2
    {
        Assert.That(FreeRangeRules.FoxCanReach(true, true), Is.True);
        Assert.That(FreeRangeRules.FoxCanReach(true, false), Is.False);
        Assert.That(FreeRangeRules.FoxCanReach(false, false), Is.True, "an open door, as now");
    }

    [Test]
    public void ShuttingTheDoorMiddayShutsThemOutAndOffBringsThemHome() // Review Focus 3
    {
        Assert.That(FreeRangeRules.ShutOut(true, true, 13f), Is.True);
        Assert.That(FreeRangeRules.GoesOut(false, false, 13f, false), Is.False);
    }

    [Test]
    public void TheChickenHourUsesTheFreeRangeRules()
    {
        string src = SourceText("Scripts/Managers/LivestockManager.cs");
        Assert.That(src, Does.Contain("FreeRangeRules.FeedNeedKg"));
        Assert.That(src, Does.Contain("FreeRangeRules.FoxCanReach"));
        Assert.That(src, Does.Contain("GardenBeds.ChickenScratch"));
        Assert.That(src, Does.Contain("UpdateOutside("));
    }

    // --- Task 4: hidden nests ---

    [Test]
    public void AHiddenNestHoldsTwelveAndSpoilsAfterFourteenDays()
    {
        Assert.That(FreeRangeRules.NestRoom(10), Is.EqualTo(2));
        Assert.That(FreeRangeRules.NestRoom(14), Is.EqualTo(0));
        Assert.That(FreeRangeRules.NestSpoiled(100, 113), Is.False);
        Assert.That(FreeRangeRules.NestSpoiled(100, 114), Is.True);
    }

    [Test]
    public void ASpotAroundHomeNeverFallsOutsideTheRange()
    {
        for (int i = 0; i < 50; i++)
        {
            FreeRangeRules.SpotAround(10f, 10f, 30f, i / 50f, (i * 7 % 50) / 50f, out float x, out float z);
            Assert.That(Mathf.Sqrt((x - 10f) * (x - 10f) + (z - 10f) * (z - 10f)), Is.LessThanOrEqualTo(30.001f));
        }
    }

    [Test]
    public void AHiddenNestHatchesNoMoreThanTheCoopHasRoomFor() // Review Focus 4
    {
        Assert.That(ChickenRules.ClutchSize(10, 9), Is.EqualTo(3), "the nest-box cap applies outside too");
        string src = SourceText("Scripts/Managers/LivestockManager.cs");
        Assert.That(src, Does.Contain("ChickenRules.ClutchSize(Mathf.FloorToInt(nest.eggs)"));
    }

    [Test]
    public void ANestWhoseCoopIsGoneIsRemoved() // Review Focus 5
    {
        string src = SourceText("Scripts/Managers/LivestockManager.cs");
        Assert.That(src, Does.Contain("public void RemoveNestsOf(int coopId)"));
        Assert.That(src, Does.Contain("if (FindCoop(nest.coopId) == null)"));
        Assert.That(src, Does.Contain("state.hiddenNests = new List<HiddenNest>()"), "an old save loads with no nests");
    }

    [Test]
    public void TheHiddenNestIsPickedWithEAndHasASwapPoint()
    {
        string view = SourceText("Scripts/World/HiddenNestView.cs");
        Assert.That(view, Does.Contain("Art/livestock_hidden_nest"));
        Assert.That(view, Does.Contain("IInteractable"));
        Assert.That(SourceText("Scripts/Managers/LivestockManager.cs"), Does.Contain("public int PickNest(int nestId)"));
    }

    // --- Task 5: drawing the flock out and home ---

    [Test]
    public void TheFlockUsesTheSharedRoamAndIsHomeByHalfPastSeven()
    {
        string flock = SourceText("Scripts/World/CoopFlock.cs");
        Assert.That(flock, Does.Contain("FreeRangeRoam.Spot("));
        Assert.That(flock, Does.Contain("FreeRangeRules.HomeByHour"));
        string roam = SourceText("Scripts/World/FreeRangeRoam.cs");
        Assert.That(roam, Does.Contain("FreeRangeRules.SpotAround("));
        Assert.That(roam, Does.Contain("Animal.IsOverWater("), "keeps off water");
        Assert.That(roam, Does.Contain("FenceRules.Rings("), "fences stop them");
        Assert.That(roam, Does.Contain("return home;"), "never stuck: falls back to home");
    }

    // --- The run gate (Mike, 2026-12-22: "we need to put a gate on"; it opens by itself with Free range) ---

    [Test]
    public void TheRunGateOpensWithFreeRangeByDayAndShutsAtNight()
    {
        Assert.That(FreeRangeRules.GateOpen(true, false, 6.5f), Is.True, "open when the birds come out");
        Assert.That(FreeRangeRules.GateOpen(true, false, 19.4f), Is.True, "still open while they come home");
        Assert.That(FreeRangeRules.GateOpen(true, false, 19.5f), Is.False, "shut once they are in");
        Assert.That(FreeRangeRules.GateOpen(true, false, 3f), Is.False);
        Assert.That(FreeRangeRules.GateOpen(false, false, 12f), Is.False, "free range off: it stays shut");
        Assert.That(FreeRangeRules.GateOpen(true, true, 12f), Is.False, "the pop door shut: nobody is going out");
    }

    [Test]
    public void TheRunGateIsAPieceWithASwapPointAndSwingsByItself()
    {
        string coop = SourceText("Scripts/World/ChickenCoop.cs");
        Assert.That(coop, Does.Contain("RunGateArt = \"prop_coop_run_gate\""), "the swap point, ArtProps' way (Resources/Art/<id>)");
        Assert.That(coop, Does.Contain("ArtProps.Place(gate.transform, null, RunGateArt"));
        Assert.That(coop, Does.Contain("AddComponent<CoopGate>()"));
        Assert.That(SourceText("Scripts/World/CoopGate.cs"), Does.Contain("FreeRangeRules.GateOpen("));
        Assert.That(FreeRangeRules.GateWidth, Is.EqualTo(0.6f));
    }

    // --- Task 6: saving, old saves and know-how ---

    [Test]
    public void AnOldSaveLoadsWithFreeRangeOff() // Review Focus 1
    {
        Assert.That(ChickenRules.Flag(7, FreeRangeRules.CoopFreeRangeFlag), Is.False, "a coop saved with door, auto door and netting");
        Assert.That(ChickenRules.Flag(3, FreeRangeRules.ShedFreeRangeFlag), Is.False, "a shed saved with its door shut and goat-proof");
        string src = SourceText("Scripts/Managers/LivestockManager.cs");
        Assert.That(src, Does.Contain("public bool outside;"), "an appended field: older saves load false");
        Assert.That(src, Does.Contain("public int nestId;"));
    }

    [Test]
    public void TheKnowHowHasAFreeRangeEntryThatTheSwitchOpens()
    {
        Assert.That(KnowHowRules.TryGet(KnowHowRules.FreeRange, out KnowHowRules.Entry e), Is.True);
        Assert.That(e.title, Is.EqualTo("Free-Ranging Your Animals"));
        Assert.That(KnowHowRules.ForHappening(KnowHowRules.Happening.FreeRanged), Is.EqualTo(new[] { KnowHowRules.FreeRange }));
    }
}
