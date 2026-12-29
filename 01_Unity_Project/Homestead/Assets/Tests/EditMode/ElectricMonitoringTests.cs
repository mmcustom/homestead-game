using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Electrical realism (2026-12-28): what the Power Shed, the phone's Power app and a building's panel show - volts, amps, breakers and voltage drop.
public class ElectricMonitoringTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    static Type Panel => Type.GetType("PanelSwitch, Assembly-CSharp");
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));
    static string Info(int circuits, int tripped, float watts, float drop, bool overContinuous = false) =>
        (string)Panel.GetMethod("InfoLine", Any).Invoke(null, new object[] { circuits, tripped, watts, drop, overContinuous });

    [Test]
    public void ABuildingsPanelShowsItsBreakersLoadAndDrop()
    {
        Assert.That(Info(1, 0, 30f, 0.01f), Is.EqualTo("60 A main, 120/240 V - 1 lighting circuit (15 A) - 30 W (0.1 A) - 0.0% voltage drop"));
        Assert.That(Info(2, 0, 2400f, 3.5f), Is.EqualTo("60 A main, 120/240 V - 2 lighting circuits (15 A) - 2400 W (10.0 A) - 3.5% voltage drop (over 3%: a long run for this load)"));
        Assert.That(Info(1, 0, 1500f, 0f, true), Does.EndWith("- a lighting circuit is over 80% of its 15 A (1440 W continuous)"), "lighting is a continuous load (review)");
        Assert.That(Info(0, 1, 0f, 0f), Does.EndWith("- a 15 A lighting breaker has tripped - E on the panel resets it"));
    }

    [Test]
    public void TheShedShowsTheBankTheInverterAndTheFeeders()
    {
        string shed = Source("Scripts/World/PowerStructures.cs");
        StringAssert.Contains("CircuitRules.BatteryVolts(", shed, "the bank's volts now");
        StringAssert.Contains("CircuitRules.BankAh(", shed);
        StringAssert.Contains("\"DC bus\"", shed, "charging or discharging amps");
        StringAssert.Contains("\"Inverter\"", shed);
        StringAssert.Contains("PowerRules.PvInputWatts", shed, "the MPPT's input limit");
        StringAssert.Contains("DropPercent(", shed, "each feeder's voltage drop");
        string panel = Source("Scripts/World/PanelSwitch.cs");
        StringAssert.Contains("ResetBreakers(", panel, "E on a panel resets a tripped breaker first");
        StringAssert.Contains("InfoLine(", panel);
        Assert.That(Source("Scripts/Managers/PowerManager.cs"), Does.Contain("LightWiring.TripOverloaded(state, "), "circuits are checked every hour, only where current flows");
    }
}
