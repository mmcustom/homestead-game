using System.Collections.Generic;
using NUnit.Framework;

// Electrical realism (2026-12-28; Mike: "i do want to be true as possible to the actual systems equipment and hardware"): the hybrid inverter's MPPT,
// the 51.2 V bank, breaker ratings, tripping lighting circuits and feeder voltage drop. Pure rules.
public class CircuitRulesTests
{
    [Test]
    public void TheHybridInverterAndItsLosses()
    {
        Assert.That(PowerRules.ArrayEfficiency, Is.EqualTo(0.85f));
        Assert.That(PowerRules.MpptEfficiency, Is.EqualTo(0.98f));
        Assert.That(PowerRules.PvInputWatts, Is.EqualTo(8000));
        Assert.That(PowerRules.InverterEfficiency, Is.EqualTo(0.94f));
        Assert.That(PowerRules.InverterIdleWatts, Is.EqualTo(50f));
        Assert.That(PowerRules.ChargerEfficiency, Is.EqualTo(0.92f));
        Assert.That(PowerRules.ClipToMppt(5000f), Is.EqualTo(5000f), "under the input limit");
        Assert.That(PowerRules.ClipToMppt(12000f), Is.EqualTo(8000f * 0.98f).Within(0.01f), "clipped at the MPPT's 8,000 W input");
        // Review (2026-12-28): at the floor with a 5,500 W load the generator can't carry it all; the loads go dark and the generator charges instead of
        // burning fuel on loads that are off.
        float cap = PowerRules.CapacityWh(2);
        var stall = PowerRules.Hour(cap * 0.1f, 2, true, 0f, 5500f, true, true);
        Assert.That(stall.powered, Is.False);
        Assert.That(stall.generatorWh, Is.EqualTo(3000f).Within(0.01f), "only the charger runs");
        Assert.That(stall.chargeWh, Is.EqualTo(cap * 0.1f + 3000f * 0.92f).Within(0.01f));
        Assert.That(stall.gallons, Is.EqualTo(PowerRules.GallonsPerHour(0.6f)).Within(0.0001f));
        var off = PowerRules.Hour(5000f, 2, false, 0f, 0f, false, false);
        Assert.That(off.dcWh, Is.EqualTo(0f), "no inverter, no idle draw");
    }

    [Test]
    public void TheBatteryBank()
    {
        Assert.That(CircuitRules.BusVoltsNominal, Is.EqualTo(51.2f));
        Assert.That(CircuitRules.ModuleAh, Is.EqualTo(100));
        Assert.That(CircuitRules.BankAh(2), Is.EqualTo(200));
        Assert.That(CircuitRules.BatteryVolts(1f), Is.EqualTo(54.4f).Within(0.001f));
        Assert.That(CircuitRules.BatteryVolts(0.2f), Is.EqualTo(51.2f).Within(0.001f));
        Assert.That(CircuitRules.BatteryVolts(0.35f), Is.EqualTo(51.6f).Within(0.001f), "between the curve's points");
        Assert.That(CircuitRules.BatteryVolts(0f), Is.EqualTo(48.0f).Within(0.001f));
        Assert.That(CircuitRules.DcAmps(512f, 51.2f), Is.EqualTo(10f).Within(0.001f));
    }

    [Test]
    public void BreakersAndVoltageDrop()
    {
        Assert.That(CircuitRules.BranchAmps, Is.EqualTo(15));
        Assert.That(CircuitRules.BranchTripWatts, Is.EqualTo(1800f));
        Assert.That(CircuitRules.BranchContinuousWatts, Is.EqualTo(1440f));
        Assert.That(CircuitRules.FeederAmps, Is.EqualTo(60));
        Assert.That(CircuitRules.FeederAmpsDrawn(2400f), Is.EqualTo(10f).Within(0.001f), "120/240 V split phase: watts over 240 V");
        // 100 m = 328.08 ft; 2400 W = 10 A; 2 x 328.08 x 0.491 x 10 / 1000 = 3.222 V = 1.34% of 240 V
        Assert.That(CircuitRules.DropVolts(100f, 2400f), Is.EqualTo(3.222f).Within(0.01f));
        Assert.That(CircuitRules.DropPercent(100f, 2400f), Is.EqualTo(1.342f).Within(0.01f));
        Assert.That(CircuitRules.DropPercent(0f, 2400f), Is.EqualTo(0f));
        Assert.That(CircuitRules.DropPercent(100f, 0f), Is.EqualTo(0f));
        Assert.That(CircuitRules.DropWarnPercent, Is.EqualTo(3f));
        Assert.That(CircuitRules.PumpVolts, Is.EqualTo(240));
    }

    static LightFit Add(PowerState s, LightRules.Kind kind)
    {
        var f = new LightFit { buildingId = 10, kind = (int)kind };
        s.fixtures.Add(f);
        LightWiring.EnsureIds(s);
        return f;
    }

    [Test]
    public void AnOverloadedLightingCircuitTripsAndResetsAtThePanel()
    {
        var s = new PowerState { fixtures = new List<LightFit>() };
        LightFit a = Add(s, LightRules.Kind.ThreeWay), b = Add(s, LightRules.Kind.ThreeWay);
        LightWiring.Connect(s, a, b, 10);
        LightWiring.ConnectPanel(a, 5);
        var lights = new List<LightFit>();
        for (int i = 0; i < 45; i++)
        {
            LightFit l = Add(s, LightRules.Kind.Shop);
            LightWiring.Connect(s, l, i % 2 == 0 ? a : b, 4);
            lights.Add(l);
        }
        Assert.That(LightWiring.CircuitWatts(s, a), Is.EqualTo(1800f), "45 shop lights at 40 W, either end of the pair");
        Assert.That(LightWiring.TripOverloaded(s, id => true).Count, Is.EqualTo(0), "1,800 W is the most a 15 A breaker holds");
        Assert.That(LightWiring.OverContinuous(s, 10), Is.True, "over 80% (1,440 W) of a 15 A circuit");
        LightFit extra = Add(s, LightRules.Kind.Ceiling);
        LightWiring.Connect(s, extra, b, 4);
        Assert.That(LightWiring.TripOverloaded(s, id => false).Count, Is.EqualTo(0), "no current flows to a building without power: nothing trips (review)");
        List<LightFit> tripped = LightWiring.TripOverloaded(s, id => true);
        Assert.That(tripped.Count, Is.EqualTo(1));
        Assert.That(tripped[0], Is.SameAs(a), "the breaker belongs to the switch fed from the panel");
        Assert.That(LightWiring.Live(s, lights[1]), Is.False, "the whole circuit is dark, both ends");
        Assert.That(LightWiring.CircuitWatts(s, a), Is.EqualTo(0f), "a tripped circuit draws nothing");
        Assert.That(LightWiring.ResetBreakers(s, 11), Is.EqualTo(0), "another building's panel");
        Assert.That(LightWiring.ResetBreakers(s, 10), Is.EqualTo(1));
        Assert.That(LightWiring.Live(s, lights[1]), Is.True);
        Assert.That(LightWiring.Circuits(s, 10), Is.EqualTo(1), "one lighting circuit in the building");
        b.panelFeet = 5;   // both ends fed (possible before the one-feed rule)
        Assert.That(LightWiring.Circuits(s, 10), Is.EqualTo(1), "still one circuit (review)");
    }
}
