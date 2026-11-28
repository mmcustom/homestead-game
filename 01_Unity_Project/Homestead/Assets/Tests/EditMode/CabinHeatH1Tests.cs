using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Slice H1: cabin heat (Mike, 2026-11-28: a Wood Stove that replaces the hearth, propane and electric heaters that hold a set warmth, the fire back, crane,
// damper and screen, and the stone ring and grate; stoves and heaters bought, the iron pieces bought or forged).
public class CabinHeatH1Tests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");
    static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);

    const int Stove = (int)HearthRules.Piece.Stove, FireBack = (int)HearthRules.Piece.FireBack, Crane = (int)HearthRules.Piece.Crane,
              Screen = (int)HearthRules.Piece.Screen, Ring = (int)HearthRules.Piece.Ring;

    [Test]
    public void TheStoveBurnsHalfTheWoodAndTheScreenSlowsTheNight()
    {
        Assert.That(HearthRules.BurnFactor(0, 12f), Is.EqualTo(1f));
        Assert.That(HearthRules.BurnFactor(Stove, 12f), Is.EqualTo(0.5f), "half the wood for the same warmth");
        Assert.That(HearthRules.BurnFactor(Screen, 12f), Is.EqualTo(1f), "the damper only slows the night");
        Assert.That(HearthRules.BurnFactor(Screen, 22f), Is.EqualTo(0.6f).Within(1e-5));
        Assert.That(HearthRules.BurnFactor(Screen, 3f), Is.EqualTo(0.6f).Within(1e-5));
        Assert.That(HearthRules.BurnFactor(Ring, 12f), Is.EqualTo(0.8f).Within(1e-5));
        Assert.That(12f / HearthRules.BurnFactor(Stove, 22f), Is.GreaterThanOrEqualTo(10f), "a full stove holds the night");
        Assert.That(HearthRules.HeatFactor(FireBack), Is.GreaterThan(1f));
        Assert.That(HearthRules.HeatFactor(Stove), Is.EqualTo(1f), "the same warmth");
    }

    [Test]
    public void EachPieceGoesOnItsOwnKindOfFire()
    {
        var hearth = HearthRules.Host.Hearth;
        var camp = HearthRules.Host.Campfire;
        Assert.That(HearthRules.CanFit(HearthRules.Piece.Stove, 0, hearth, false, false, 0), Is.EqualTo(HearthRules.Fit.Ok));
        Assert.That(HearthRules.CanFit(HearthRules.Piece.Stove, 0, camp, false, false, 0), Is.EqualTo(HearthRules.Fit.WrongFire));
        Assert.That(HearthRules.CanFit(HearthRules.Piece.Stove, 0, hearth, true, false, 0), Is.EqualTo(HearthRules.Fit.Lit), "the fire out first");
        Assert.That(HearthRules.CanFit(HearthRules.Piece.Stove, FireBack, hearth, false, false, 0), Is.EqualTo(HearthRules.Fit.OpenHearthFirst));
        Assert.That(HearthRules.CanFit(HearthRules.Piece.FireBack, Stove, hearth, false, false, 0), Is.EqualTo(HearthRules.Fit.StoveFirst));
        Assert.That(HearthRules.CanFit(HearthRules.Piece.Crane, 0, camp, false, false, 0), Is.EqualTo(HearthRules.Fit.Ok), "the crane fits a Campfire too");
        Assert.That(HearthRules.CanFit(HearthRules.Piece.Crane, 0, camp, false, true, 0), Is.EqualTo(HearthRules.Fit.TripodFirst));
        Assert.That(HearthRules.CanFit(HearthRules.Piece.Ring, 0, hearth, false, false, 6), Is.EqualTo(HearthRules.Fit.WrongFire));
        Assert.That(HearthRules.CanFit(HearthRules.Piece.Ring, 0, camp, false, false, 5), Is.EqualTo(HearthRules.Fit.NeedStone));
        Assert.That(HearthRules.CanFit(HearthRules.Piece.Ring, 0, camp, false, false, 6), Is.EqualTo(HearthRules.Fit.Ok));
        Assert.That(HearthRules.CanFit(HearthRules.Piece.Crane, 0, HearthRules.Host.Grill, false, false, 0), Is.EqualTo(HearthRules.Fit.WrongFire));
        Assert.That(HearthRules.CanFit(HearthRules.Piece.Screen, Screen, hearth, false, false, 0), Is.EqualTo(HearthRules.Fit.Already));
    }

    [Test]
    public void TheStoveAndCraneHoldAPotAndTheHammerTakesTheLastOut()
    {
        Assert.That(HearthRules.Hangs(Stove), Is.True);
        Assert.That(HearthRules.Hangs(Crane), Is.True);
        Assert.That(HearthRules.Hangs(FireBack | Screen), Is.False);
        Assert.That(HearthRules.Last(FireBack | Crane | Screen), Is.EqualTo(HearthRules.Piece.Screen));
        Assert.That(HearthRules.Last(0), Is.EqualTo(HearthRules.Piece.None));
        Func<string, int> carried = id => id == HearthRules.GrateId || id == HearthRules.StoveId ? 1 : id == HearthRules.StoneId ? 6 : 0;
        Assert.That(HearthRules.Offered(0, HearthRules.Host.Campfire, carried), Is.EqualTo(HearthRules.Piece.Ring), "the stove is not offered at a Campfire");
        Assert.That(HearthRules.Offered(0, HearthRules.Host.Hearth, carried), Is.EqualTo(HearthRules.Piece.Stove));
    }

    [Test]
    public void TheHeatersHoldTheirSettingAsFarAsTheyCanLift()
    {
        Assert.That(HearthRules.Targets, Is.EqualTo(new[] { 16, 19, 22 }));
        Assert.That(HearthRules.TargetOf(0), Is.EqualTo(19), "a new heater is set to 19 C");
        Assert.That(HearthRules.NextTarget(22), Is.EqualTo(16));
        Assert.That(HearthRules.HeldAirC(0f, 19f, HearthRules.PropaneLiftC), Is.EqualTo(19f));
        Assert.That(HearthRules.HeldAirC(-20f, 19f, HearthRules.ElectricLiftC), Is.EqualTo(-2f).Within(1e-4), "1,500 W can only lift so far");
        Assert.That(HearthRules.HeldAirC(25f, 19f, HearthRules.PropaneLiftC), Is.EqualTo(25f), "never cooler than the weather");
        Assert.That(HearthRules.TankBurnPerHour(19f, 19f), Is.EqualTo(0f), "idle when it is warm enough");
        Assert.That(HearthRules.TankBurnPerHour(-20f, 19f), Is.EqualTo(1f), "flat out");
        Assert.That(HearthRules.ElectricWh(10f, 19f, 1f), Is.EqualTo(1500f * 9f / 18f).Within(0.01f));
    }

    [Test]
    public void ThePiecesAreSoldAndTheIronOnesForged()
    {
        foreach (string id in new[] { HearthRules.StoveId, HearthRules.FireBackId, HearthRules.CraneId, HearthRules.ScreenId, HearthRules.GrateId, HearthRules.PropaneHeaterId, HearthRules.ElectricHeaterId })
        {
            Assert.That(MarketCatalog.Rows.Any(r => r.itemId == id), Is.True, id + " at the Trading Post");
            Assert.That(KnowHowRules.ItemTip(id), Is.Not.Null.And.Length.LessThanOrEqualTo(80), id + "'s tip");
            Assert.That(KnowHowRules.ForItem(id), Does.Contain(KnowHowRules.Hearth));
        }
        foreach (string id in new[] { HearthRules.FireBackId, HearthRules.CraneId, HearthRules.GrateId })
            Assert.That(SmithyRules.IsProduct(id), Is.True, id + " at the Smithy");
        Assert.That(SmithyRules.IsProduct(HearthRules.StoveId), Is.False, "the stove is bought");
    }

    [Test]
    public void KnowHow42UnlocksWhenAHearthIsUpgraded()
    {
        Assert.That(KnowHowRules.ForHappening(KnowHowRules.Happening.HearthUpgraded), Is.EqualTo(new[] { KnowHowRules.Hearth }));
        Assert.That(KnowHowRules.TryGet(KnowHowRules.Hearth, out var entry), Is.True);
        Assert.That(entry.title, Is.EqualTo("Keeping the Cabin Warm"));
        string doc = File.ReadAllText(Path.Combine(Application.dataPath, "../../../05_Documentation/Game_Systems/Journal_KnowHow_Text.md")).Replace("\r\n", "\n");
        foreach (string para in entry.body.Split(new[] { "\n\n" }, StringSplitOptions.None))
            Assert.That(doc, Does.Contain(para), "word for word in the journal doc");
    }

    [Test]
    public void TheHeatersAreCabinFittingsAndTheFireUsesThePieces()
    {
        Type cabinHeat = Find("CabinHeat");
        Assert.That(cabinHeat, Is.Not.Null);
        string wood = SourceText("Scripts/Managers/WoodManager.cs");
        Assert.That(wood, Does.Contain("PowerShedSite, CabinPropaneHeater, CabinElectricHeater }"), "appended");
        Assert.That(wood, Does.Contain("CabinHeat.IsKind(fitting) ? host == PileKind.Cabin"));
        Assert.That(wood, Does.Contain("reason = \"take the heater out first\""));
        string fire = SourceText("Scripts/Managers/FireManager.cs");
        Assert.That(fire, Does.Contain("hours * HearthRules.BurnFactor(fire.upgrades, hourNow)"));
        Assert.That(fire, Does.Contain("CabinHeat.PassHours(hours);"));
        Assert.That(fire, Does.Contain("ReturnPieces(fire, refund);"));
        string survival = SourceText("Scripts/Managers/SurvivalManager.cs");
        Assert.That(survival, Does.Contain("tempC = CabinHeat.AirC(player.transform.position, tempC);"));
        Assert.That(survival, Does.Contain("* HearthRules.HeatFactor(fire.upgrades)"));
    }
}
