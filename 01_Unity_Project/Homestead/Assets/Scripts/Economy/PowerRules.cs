using System;
using System.Collections.Generic;

// Slice E1, the power system (Power_System.md; Mike's answers 2026-11-28). Pure and engine-free so edit-mode tests cover it.
//
// A real energy budget, worked out every game hour. Solar Panel Racks make watt-hours by the sun's height and the sky (and less in the shade of trees);
// the Power Shed's battery modules store them; every wired thing draws its real watts; a Generator starts by itself when the batteries run low (burning
// Gasoline) and stops when they are charged again. Everything is bought in pieces at real 2026 prices and installed by the player; things are wired to
// the Power Shed with buried cable, bought by the foot.
public static class PowerRules
{
    // --- The pieces (real 2026 prices; Power_System.md has the sources) ---

    public const string PanelId = "solar_panel", BatteryId = "battery_module", InverterId = "power_inverter", GeneratorId = "generator", CableId = "buried_cable";
    public const int PanelWatts = 400;
    public const long PanelCents = 26000;
    public const float PanelKg = 22f;
    public const int BatteryWh = 5120;
    public const long BatteryCents = 120000;
    public const float BatteryKg = 45f;
    public const int InverterWatts = 6000;
    public const long InverterCents = 155000;
    public const float InverterKg = 20f;
    public const int GeneratorWatts = 5000;
    public const long GeneratorCents = 120000;
    public const float GeneratorKg = 75f;
    public const long CableCentsPerFoot = 150;
    public const float CableKgPerFoot = 0.07f;

    public const int PanelsPerRack = 4;
    public const int BatteriesPerShed = 8;
    public const int GasolineCapacity = 5;     // cans a Generator holds
    public const float GallonsPerCan = 1f;     // WateringRules' Gasoline is a one-gallon can

    // --- The sun ---

    // Electrical realism (2026-12-28; Mike: "i do want to be true as possible to the actual systems equipment and hardware"). The Inverter is an all-in-one
    // hybrid inverter/charger (like an EG4 6000XP): a built-in MPPT charge controller (8,000 W of PV input), a 6,000 W split-phase 120/240 V output and a
    // 3,000 W charger for the Generator, whose power passes straight through to the loads.
    public const float ArrayEfficiency = 0.85f;      // heat, dust, wiring and an imperfect angle
    public const float MpptEfficiency = 0.98f;       // the charge controller
    public const int PvInputWatts = 8000;            // the most the MPPT takes from the panels
    public const float InverterEfficiency = 0.94f;   // DC to AC
    public const float InverterIdleWatts = 50f;      // drawn whenever it is on, loads or not
    public const float ChargerEfficiency = 0.92f;    // the Generator's AC into the batteries

    // What one rack's panels make in an hour (watt-hours): sunHeight is ColdFrameRules.Sun with a clear sky (0..1, the sun's height through the day at the
    // season's midday height), skyClear the weather (DayNightCycle.SunlightFor), shade 0 (none) to 1 (fully shaded). The height counts twice, for the light's
    // angle on the panel and its path through the air, which brings Ohio's year to about 4 peak sun hours (5.5 in summer, 2 in winter).
    public static float SolarWh(int panels, float sunHeight, float skyClear, float shade) =>
        Math.Max(0, panels) * PanelWatts * ArrayEfficiency * MpptEfficiency * Clamp01(sunHeight) * Clamp01(sunHeight) * Clamp01(skyClear) * (1f - Clamp01(shade));

    // All the racks together are clipped at the MPPT's input.
    public static float ClipToMppt(float wh) => Math.Min(Math.Max(0f, wh), PvInputWatts * MpptEfficiency);

    // Trees within ShadeReach of a rack shade it, ShadePerTree each, up to MaxShade.
    public const float ShadeReachMetres = 12f, ShadePerTree = 0.15f, MaxShade = 0.9f;
    public static float Shade(int treesNear) => Math.Min(MaxShade, Math.Max(0, treesNear) * ShadePerTree);

    // --- The batteries ---

    public const float MinCharge = 0.1f;   // LiFePO4 is kept above 10% (a 90% depth of discharge)
    public const float GeneratorOnBelow = 0.2f, GeneratorOffAbove = 0.8f;
    public const float ChargerWatts = 3000f;   // the inverter's charger: the most the Generator can put into the batteries in an hour, beyond the loads

    public static float CapacityWh(int batteries) => Math.Max(0, batteries) * (float)BatteryWh;

    // --- The generator ---

    // Gallons an hour at a share of its rating (0..1): about 0.25 idling, 0.55 at half load, 0.85 at full (a real 5,000 W portable).
    public static float GallonsPerHour(float loadShare) => 0.25f + 0.6f * Clamp01(loadShare);

    // --- Lights: the first load ---

    // Lights are on from dusk until LightsOffHour, and again from LightsOnMorningHour until sunrise.
    public const float LightsOffHour = 22.5f, LightsOnMorningHour = 5.5f;
    public static bool LightsOn(float hour, float sunrise, float sunset) =>
        (hour >= sunset && hour < LightsOffHour) || (hour >= LightsOnMorningHour && hour < sunrise);

    // --- The hour ---

    // One game hour of the whole system. Returns what happened; charge is updated in place, and generator fuel is reported for the caller to burn.
    public static PowerHour Hour(float chargeWh, int batteries, bool hasInverter, float solarWh, float loadWatts, bool generatorWasOn, bool generatorHasFuel)
    {
        var h = new PowerHour { solarWh = solarWh, loadWh = loadWatts };
        float cap = CapacityWh(batteries);
        float floor = cap * MinCharge;
        if (!hasInverter)
        {
            h.chargeWh = Math.Min(chargeWh, cap);
            h.powered = false;
            h.problem = NoInverter;
            return h;
        }
        if (loadWatts > InverterWatts)
        {
            h.chargeWh = Math.Min(chargeWh, cap);
            h.powered = false;
            h.problem = Overload(loadWatts);
            return h;
        }
        // The generator's own switch: on below 20%, off above 80%, and only with fuel.
        bool genOn = generatorHasFuel && (generatorWasOn ? chargeWh < cap * GeneratorOffAbove : chargeWh < cap * GeneratorOnBelow || cap <= 0f);
        // Electrical realism (2026-12-28): the loads come off the batteries through the inverter at 94%, plus its 50 W idle. A running generator passes
        // straight through to the loads and charges the batteries through the inverter's charger (at most 3,000 W, 92% of it goes in).
        float passthrough = 0f, chargeAc = 0f;
        if (genOn)
        {
            passthrough = Math.Min(GeneratorWatts, loadWatts);
            float fromBatteries = (loadWatts - passthrough) / InverterEfficiency + InverterIdleWatts;
            float room = Math.Max(0f, cap - chargeWh - solarWh + fromBatteries);
            chargeAc = Math.Min(Math.Min(ChargerWatts, GeneratorWatts - passthrough), room / ChargerEfficiency);
        }
        float genWh = passthrough + chargeAc;
        h.generatorOn = genOn;
        h.generatorWh = genWh;
        h.gallons = genOn ? GallonsPerHour(genWh / GeneratorWatts) : 0f;
        h.dcWh = (loadWatts - passthrough) / InverterEfficiency + InverterIdleWatts;

        float net = solarWh + chargeAc * ChargerEfficiency - h.dcWh;
        float next = chargeWh + net;
        if (next >= floor || net >= 0f)
        {
            h.powered = true;
            h.chargeWh = Math.Min(cap, Math.Max(next, Math.Min(chargeWh, floor)));
            h.spillWh = Math.Max(0f, next - cap);
        }
        else
        {
            // Not enough: the loads go off; what came in still charges the batteries.
            h.powered = false;
            if (genOn)
            {
                // The loads are dark, so nothing passes through: the generator only charges (review, 2026-12-28).
                chargeAc = Math.Min(Math.Min(ChargerWatts, GeneratorWatts), Math.Max(0f, cap - chargeWh - solarWh) / ChargerEfficiency);
                h.generatorWh = chargeAc;
                h.gallons = GallonsPerHour(chargeAc / GeneratorWatts);
            }
            h.chargeWh = Math.Min(cap, chargeWh + solarWh + chargeAc * ChargerEfficiency);
            h.dcWh = 0f;   // the inverter shuts down at the floor
            h.problem = BatteriesLow;
        }
        return h;
    }

    // --- Cable ---

    public static int CableFeet(float metres) => (int)Math.Ceiling(Math.Max(0f, metres) * 3.28084f);
    public const float MaxRunMetres = 150f;

    // --- Words ---

    public const string NoInverter = "No inverter - put one in the Power Shed";
    public const string BatteriesLow = "Batteries empty - the lights are out until the sun or the generator charges them";
    public static string Overload(float watts) => $"Overloaded ({watts:0} W, the inverter gives {InverterWatts} W) - unplug something";
    public static string Percent(float chargeWh, int batteries) => batteries <= 0 ? "no batteries" : $"{100f * chargeWh / CapacityWh(batteries):0}%";
    public static string Kwh(float wh) => $"{wh / 1000f:0.0} kWh";
    public const string DigToWire = "To wire a building: fit its panel (Build tab, Power), then R here or E on its panel lays out a trench to it. Dig it, " +
                                    "lay the conduit, pull the wire, fill it and turn on both breakers";
    public static string CableNeeded(int feet) => $"{feet} ft of Building Wire";   // the Buried Cable item, renamed for conduit (2026-12-27)

    static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
}

public struct PowerHour
{
    public float solarWh, generatorWh, loadWh, chargeWh, spillWh, gallons;
    public float dcWh;   // what came out of the batteries: the loads through the inverter and its idle (electrical realism, 2026-12-28)
    public bool powered, generatorOn;
    public string problem;
}

// A buried cable from the Power Shed to something it powers (saved).
[Serializable]
public class WireRun
{
    public int shedId, targetId;
    public float metres;
    // Buried utilities (2026-12-27, appended): the trench carrying the run's conduit. 0 is a run from before trenches, buried along a straight line and
    // always live; any other run is live only once its trench is filled (Earthworks.RunLive).
    public int trenchId;
    // Its breaker in the Power Shed's main panel (a switch for now; Mike, 2026-12-27). Stored as "off" so a run from an older save loads on; a new trench
    // run starts off.
    public bool feederOff;
}

// A building's electrical panel (2026-12-27): where it is fitted (world position and turn) and how (UtilityRules.Mount: indoor, outdoor or, for the
// Drilled Well, a fused disconnect on a post). Saved with the power state.
[Serializable]
public class PanelFit
{
    public int buildingId;
    public int mount;
    public float x, y, z, yaw;
    // The panel's main breaker (a switch for now; Mike, 2026-12-27): stored as "off" so a panel from an older save loads on; one fitted now starts off.
    public bool breakerOff;
}

// What the power system keeps between hours (saved with the world).
[Serializable]
public class PowerState
{
    public float chargeWh;
    public bool generatorOn, powered;
    public float lastSolarWh, lastLoadWh, lastGeneratorWh;
    public float fuelLeft;   // gallons left in the can the Generator is burning (it opens a new can when this runs out)
    public List<WireRun> wires = new List<WireRun>();
    // Slice E2 (appended, so older saves load them empty): water lines from a Drilled Well (shedId is the well) to a fitting or sink, and the watt-hours
    // drawn since the last hour by things that only run some of the time (the well pump, the Electric Heater, the controller and its fan).
    public List<WireRun> pipes = new List<WireRun>();
    public float pendingWh;
    public List<PanelFit> panels = new List<PanelFit>();   // buried utilities (2026-12-27, appended): one per building fed
    // Light fixtures (2026-12-28, appended): every fixture and switch mounted, and the next id to give one (light switch wiring, 2026-12-28).
    public List<LightFit> fixtures = new List<LightFit>();
    public int nextFixtureId = 1;
    // Electrical realism (2026-12-28, appended): what came out of the batteries last hour, and what each building drew last hour and so far this hour
    // (watt-hours), for the feeders' amps and voltage drop.
    public float lastDcWh, lastNetWh;   // and how the charge moved (+ charging, - discharging)
    public List<BuildingLoad> lastLoads = new List<BuildingLoad>();
    public List<BuildingLoad> pendingLoads = new List<BuildingLoad>();
}

// A light fixture or switch mounted in a building (light fixtures, 2026-12-28): which building, what kind (LightRules.Kind), where and which way it faces.
[Serializable]
public class LightFit
{
    public int buildingId;
    public int kind;
    public float x, y, z, yaw;
    // Light switch wiring (2026-12-28, appended): its id (0 in old saves until LightWiring.EnsureIds); for a light, the switch it is wired to, and for a
    // 3-way switch, its partner (0 = none), with the feet of cable that link took; for a switch, the feet of 14/2 to the panel (0 = not fed); and whether
    // a switch is off (switches start on).
    public int id, link, linkFeet, panelFeet;
    public bool off;
    // Electrical realism (2026-12-28, appended): a switch fed from the panel is a 15 A lighting circuit; its breaker has tripped.
    public bool tripped;

    public LightRules.Kind Kind => (LightRules.Kind)kind;
}

// A building's draw over an hour, in watt-hours (electrical realism, 2026-12-28).
[Serializable]
public class BuildingLoad
{
    public int buildingId;
    public float wh;
}
