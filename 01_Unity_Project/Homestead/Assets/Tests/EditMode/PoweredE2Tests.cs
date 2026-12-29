using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Slice E2: powered upgrades (Mike, 2026-11-28: a Thermostat Controller that runs the greenhouse's vents and heaters plus an Electric Heater and a
// Circulation Fan; a Well Pump giving running water to the hose fittings and a Sink & Faucet through PEX Pipe laid by hand; real watts; manual without power).
public class PoweredE2Tests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");
    static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);

    [Test]
    public void ThePartsAreAtRealPrices()
    {
        Assert.That(PoweredRules.ControllerCents, Is.EqualTo(18000L));
        Assert.That(PoweredRules.HeaterCents, Is.EqualTo(9000L));
        Assert.That(PoweredRules.FanCents, Is.EqualTo(6000L));
        Assert.That(PoweredRules.PumpCents, Is.EqualTo(95000L), "a 1/2 hp submersible and its pressure tank");
        Assert.That(PoweredRules.PipeCentsPerFoot, Is.EqualTo(60L));
        Assert.That(PoweredRules.SinkCents, Is.EqualTo(18000L));
        foreach (string id in new[] { PoweredRules.ControllerId, PoweredRules.HeaterId, PoweredRules.FanId, PoweredRules.PumpId, PoweredRules.PipeId, PoweredRules.SinkId })
        {
            Assert.That(MarketCatalog.Table.Stock.Any(r => r.itemId == id), Is.True, id + " is stocked");
            Assert.That(LedgerCategories.PurchaseIsListed(id), Is.True, id + " has a ledger line");
            Assert.That(KnowHowRules.ItemTip(id), Is.Not.Null.And.Not.Empty, id + " has a tip");
            Assert.That(KnowHowRules.ItemTip(id).Length, Is.LessThanOrEqualTo(80), id + "'s tip fits");
        }
    }

    [Test]
    public void TheWattsAreRealAndThePumpRunsOnlyWhileWaterFlows()
    {
        Assert.That(PoweredRules.HeaterWatts, Is.EqualTo(1500));
        Assert.That(PoweredRules.PumpWatts, Is.EqualTo(1000));
        Assert.That(PoweredRules.PumpWh(2400), Is.EqualTo(1000f).Within(0.01f), "40 L a minute: an hour of pumping is 2,400 L");
        Assert.That(PoweredRules.PumpWh(12), Is.EqualTo(5f).Within(0.01f), "a bucket is a few watt-hours");
        Assert.That(PoweredRules.PumpWh(0), Is.EqualTo(0f));
    }

    [Test]
    public void TheControllerSettingsStayApartAndSaveWithAnOffset()
    {
        Assert.That(PoweredRules.ClampHeat(30, 27), Is.EqualTo(20), "never above the top of the range");
        Assert.That(PoweredRules.ClampHeat(19, 20), Is.EqualTo(16), "at least 4 C under the vent setting");
        Assert.That(PoweredRules.ClampHeat(-5, 27), Is.EqualTo(0));
        Assert.That(PoweredRules.ClampVent(12, 10), Is.EqualTo(15));
        Assert.That(PoweredRules.ClampVent(16, 14), Is.EqualTo(18), "at least 4 C over the heat setting");
        Assert.That(PoweredRules.ClampVent(40, 10), Is.EqualTo(35));
        Assert.That(PoweredRules.Decode(0, PoweredRules.DefaultHeatBelowC), Is.EqualTo(10), "an old save gets the default");
        Assert.That(PoweredRules.Decode(PoweredRules.Encode(0), 10), Is.EqualTo(0), "0 C is a real setting");
    }

    [Test]
    public void TheVentsOpenAboveTheSettingAndShutWellBelowIt()
    {
        Assert.That(PoweredRules.VentsOpenAfter(false, 27f, 27), Is.True);
        Assert.That(PoweredRules.VentsOpenAfter(true, 25f, 27), Is.True, "still open between");
        Assert.That(PoweredRules.VentsOpenAfter(false, 25f, 27), Is.False, "still shut between");
        Assert.That(PoweredRules.VentsOpenAfter(true, 23f, 27), Is.False, "shut 4 C below");
        Assert.That(PoweredRules.FanRuns(28f, 27), Is.True);
        Assert.That(PoweredRules.FanRuns(20f, 27), Is.False);
    }

    [Test]
    public void TheElectricHeaterIsWeakerThanPropaneAndDrawsOnlyWhatItGives()
    {
        Assert.That(PoweredRules.ElectricGainC(0f, 0, 5f), Is.EqualTo(5f), "a small house to its own 5 C");
        Assert.That(PoweredRules.ElectricGainC(-10f, 2, 5f), Is.EqualTo(3f), "a large house only 3 C warmer");
        Assert.That(PoweredRules.ElectricGainC(8f, 1, 5f), Is.EqualTo(0f), "warm enough: off");
        Assert.That(PoweredRules.ElectricGainC(0f, 1, 10f), Is.EqualTo(5f), "the controller's setting");
        Assert.That(PoweredRules.ElectricWh(PoweredRules.ElectricMaxGainC(1), 1), Is.EqualTo(1500f).Within(0.01f));
        Assert.That(PoweredRules.ElectricWh(2.5f, 1), Is.EqualTo(750f).Within(0.01f));
        Assert.That(PoweredRules.ElectricMaxGainC(1), Is.LessThan(GreenhouseHeatRules.PropaneMaxGainC(1)));
        Assert.That(GreenhouseHeatRules.Fits(true, 0, GreenhouseHeatRules.Heat.Electric), Is.True, "the heater spot");
        Assert.That(GreenhouseHeatRules.Fits(false, 0, GreenhouseHeatRules.Heat.Electric), Is.False, "a Small Hoop House has no heater spot");
    }

    [Test]
    public void TheHeatersTakeTheControllersTarget()
    {
        Assert.That(GreenhouseHeatRules.StoveBurns(true, 3, 9f), Is.False, "on its own the stove holds 8 C");
        Assert.That(GreenhouseHeatRules.StoveBurns(true, 3, 9f, 12f), Is.True, "the controller asks for 12 C");
        Assert.That(GreenhouseHeatRules.PropaneGainC(3f, 1, 10f), Is.EqualTo(7f));
        Assert.That(GreenhouseHeatRules.PropaneGainC(3f, 1), Is.EqualTo(2f), "its own 5 C");
        string heat = SourceText("Scripts/World/GreenhouseHeat.cs");
        Assert.That(heat, Does.Contain("PoweredUpgrades.HeatTarget(house, GreenhouseHeatRules.StoveTargetC)"));
        Assert.That(heat, Does.Contain("PoweredUpgrades.HeatTarget(house, GreenhouseHeatRules.PropaneHoldC)"));
    }

    [Test]
    public void TheThreeKindsAreAppendedAndBuildable()
    {
        string[] names = Enum.GetNames(Find("PileKind"));
        Assert.That(names.Skip(100).Take(3).ToArray(), Is.EqualTo(new[] { "ThermostatController", "ElectricHeater", "SinkFaucet" }));
        string wood = SourceText("Scripts/Managers/WoodManager.cs");
        Assert.That(wood, Does.Contain("PileKind.Generator, PileKind.ThermostatController, PileKind.ElectricHeater, PileKind.SinkFaucet,"), "on the Build tab");
        Assert.That(wood, Does.Contain("kind == PileKind.ThermostatController ? 4"), "the controller has its own spot");
        Assert.That(wood, Does.Not.Contain("CanBuildSinkAt"), "the Outdoor Sink takes the open-ground rules (Mike: an indoor sink waits for larger cabins)");
        Assert.That(PowerManager_Pipeable("SlopSink"), Is.True, "the Kitchen's Slop Sink can be plumbed");
        Assert.That(PowerManager_Pipeable("SinkFaucet"), Is.True);
    }

    static bool PowerManager_Pipeable(string kind) =>
        (bool)Find("PowerManager").GetMethod("Pipeable").Invoke(null, new object[] { Enum.Parse(Find("PileKind"), kind) });

    [Test]
    public void ItRunsInTheGardenHourAndPipesLikeCable()
    {
        string beds = SourceText("Scripts/World/GardenBeds.cs");
        int vents = beds.IndexOf("VentOpeners.Hour(wood, airC);"), controller = beds.IndexOf("PoweredUpgrades.Hour(wood, airC);"), heat = beds.IndexOf("GreenhouseHeat.Hour(wood, airC);");
        Assert.That(vents, Is.LessThan(controller), "after the wax openers");
        Assert.That(controller, Is.LessThan(heat), "before the heat it sets");
        string power = SourceText("Scripts/Managers/PowerManager.cs");
        Assert.That(power, Does.Contain("public void AddTrenchPipe("), "pipe goes in trenches now (water pipe in trenches, 2026-12-29)");
        Assert.That(power, Does.Contain("float load = LoadWattsNow() + state.pendingWh;"), "the pump and heaters count in the hour");
        string water = SourceText("Scripts/World/WateringFittings.cs");
        Assert.That(water, Does.Contain("PoweredUpgrades.PumpedSource(fitting)"), "a plumbed fitting draws from the pumped well first");
        string player = SourceText("Scripts/Player/PlayerController.cs");
        Assert.That(player, Does.Contain("!ThermostatPanel.IsOpen"), "the panel frees the mouse");
    }

    [Test]
    public void ThePowerStateSavesThePipes()
    {
        var state = new PowerState();
        state.pipes.Add(new WireRun { shedId = 3, targetId = 9, metres = 20f });
        state.pendingWh = 12f;
        var back = JsonUtility.FromJson<PowerState>(JsonUtility.ToJson(state));
        Assert.That(back.pipes.Count, Is.EqualTo(1));
        Assert.That(back.pipes[0].targetId, Is.EqualTo(9));
        var old = JsonUtility.FromJson<PowerState>("{\"chargeWh\":100,\"wires\":[]}");
        Assert.That(old.pipes, Is.Not.Null, "an E1 save loads with no pipes");
        Assert.That(PoweredRules.PipeFeet(10f), Is.EqualTo(33));
    }

    [Test]
    public void TheKnowHowAndTheArt()
    {
        Assert.That(KnowHowRules.Entries.Any(e => e.title == "Powered Upgrades: Thermostat, Heater and Running Water"), Is.True);
        foreach (string id in new[] { "structure_thermostatcontroller", "structure_electricheater", "structure_sinkfaucet", "item_thermostat_controller",
                                      "item_electric_heater", "item_circulation_fan", "item_well_pump", "item_pex_pipe", "item_sink_faucet" })
            Assert.That(Resources.Load<GameObject>("Art/" + id), Is.Not.Null, id);
        var controller = Resources.Load<GameObject>("Art/structure_thermostatcontroller");
        Assert.That(controller.transform.Find("Fan"), Is.Not.Null, "the fan shows when one is fitted");
        Assert.That(Resources.Load<GameObject>("Art/structure_electricheater").transform.Find("State_Burning"), Is.Not.Null);
    }
}
