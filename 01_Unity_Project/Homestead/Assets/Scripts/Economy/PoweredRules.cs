using System;

// Slice E2 (Mike, 2026-11-28; Power_System.md "slice E2, powered upgrades"): what the power system runs first. Pure and engine-free so edit-mode tests cover it.
//
//   Thermostat Controller: fitted inside a greenhouse (on the back wall, at chest height; one per house, a one-step build with the Hammer). Wired to the
//     Power Shed through its greenhouse, it runs the house: it opens and shuts the vents (or a Hoop House's sides) above and below its vent setting, and it
//     sets the target of the stove, Propane Heater or Electric Heater to its heat setting. E opens its panel: heat-below and vent-above with +/-, and on/off.
//     R with a Circulation Fan fits the fan, which runs whenever the house is above the vent setting and cools it a little more.
//   Electric Heater: 1,500 W for the heater spot (where the stove or Propane Heater would go). No fuel: it heats while its greenhouse is wired and powered,
//     to its own built-in 5 C, or to the controller's setting.
//   Well Pump: a submersible pump and pressure tank fitted to a Drilled Well with R. Wire the well to the Power Shed, then lay PEX Pipe (sold by the foot)
//     from the well (R there) to Hose Bibs, Hose Reels and Sinks (E on each). They then run from the well with no hand pumping, drawing PumpWatts while
//     they run. The well's own buffer and recovery still limit how much there is.
//   Sink & Faucet: an outdoor utility sink on open ground (an indoor sink waits for larger cabins and modern homes). E fills the Bucket or Canteen (or a
//     drink) with the well's Excellent water. The Kitchen's Slop Sink can be plumbed the same way.
//   With no power, everything falls back to hand: the pitcher pump on the well still works, and the greenhouse gear is the player's again.
public static class PoweredRules
{
    // --- The items (real 2026 prices) ---

    public const string ControllerId = "thermostat_controller", HeaterId = "electric_heater", FanId = "circulation_fan";
    public const string PumpId = "well_pump", PipeId = "pex_pipe", SinkId = "sink_faucet";
    public const long ControllerCents = 18000;   // a greenhouse controller with sensor and relays, about $180
    public const long HeaterCents = 9000;        // a 1,500 W greenhouse heater, about $90
    public const long FanCents = 6000;           // a circulation fan, about $60
    public const long PumpCents = 95000;         // a 1/2 hp submersible pump, control box and 20-gallon pressure tank, about $950
    public const long PipeCentsPerFoot = 60;     // 1 in PEX, about $0.60 a foot
    public const long SinkCents = 18000;         // a utility sink, faucet and fittings, about $180
    public const float ControllerKg = 1.5f, HeaterKg = 6f, FanKg = 4f, PumpKg = 35f, PipeKgPerFoot = 0.05f, SinkKg = 15f;

    // --- Watts ---

    public const int ControllerWatts = 5;
    public const int FanWatts = 50;
    public const int HeaterWatts = 1500;
    public const int PumpWatts = 1000;
    public const float PumpLitresPerMinute = 40f;

    // The watt-hours the pump takes to deliver these litres.
    public static float PumpWh(int litres) => Math.Max(0, litres) * PumpWatts / (PumpLitresPerMinute * 60f);

    // --- The controller's settings ---

    public const int DefaultHeatBelowC = 10, DefaultVentAboveC = 27;
    public const int MinHeatC = 0, MaxHeatC = 20, MinVentC = 15, MaxVentC = 35;
    public const int MinGapC = 4;      // the vent setting stays at least this far above the heat setting
    public const int VentShutGapC = 4; // the vents shut again this far below the vent setting (so they don't flap every hour)

    public static int ClampHeat(int heat, int vent) => Math.Max(MinHeatC, Math.Min(Math.Min(MaxHeatC, vent - MinGapC), heat));
    public static int ClampVent(int vent, int heat) => Math.Min(MaxVentC, Math.Max(Math.Max(MinVentC, heat + MinGapC), vent));

    // Settings are saved on the controller's pile with an offset, so a 0 there (an older save, or never set) means the default.
    public const int SavedOffset = 50;
    public static int Encode(int c) => c + SavedOffset;
    public static int Decode(int saved, int fallback) => saved == 0 ? fallback : saved - SavedOffset;

    // The vents after this hour, from whether they are open and the inside temperature with them shut.
    public static bool VentsOpenAfter(bool openNow, float shutInsideC, int ventAboveC) =>
        shutInsideC >= ventAboveC ? true : shutInsideC <= ventAboveC - VentShutGapC ? false : openNow;

    // The fan runs while the house is at or above the vent setting, and takes a little more heat out.
    public const float FanCoolingC = 3f;
    public static bool FanRuns(float insideC, int ventAboveC) => insideC >= ventAboveC;

    // --- The Electric Heater ---

    public const float ElectricHoldC = 5f;   // its own thermostat, with no controller
    public static float ElectricMaxGainC(int size) => size == 0 ? 8f : size == 1 ? 5f : 3f;
    public static float ElectricGainC(float insideC, int size, float targetC) => Math.Max(0f, Math.Min(targetC - insideC, ElectricMaxGainC(size)));
    public static float ElectricWh(float gainC, int size) => HeaterWatts * Math.Max(0f, Math.Min(1f, gainC / ElectricMaxGainC(size)));

    // --- Pipe ---

    public const float MaxPipeMetres = 150f;
    public static int PipeFeet(float metres) => (int)Math.Ceiling(Math.Max(0f, metres) * 3.28084f);

    // --- Words ---

    public const string ControllerName = "Thermostat Controller", HeaterName = "Electric Heater", SinkName = "Outdoor Sink";

    public static string ControllerHeader(bool on, bool powered, int heat, int vent, bool fan, bool fanRunning) =>
        $"{ControllerName} - {(!on ? "off" : powered ? "running" : "no power (the gear is yours to work by hand)")}: heat below {heat} C, vent above {vent} C" +
        (fan ? $"; fan {(fanRunning ? "running" : "idle")}" : "");

    public const string ControllerPrompt = "Open its panel";
    public static string FanPrompt(int carried) => carried > 0 ? "Fit the Circulation Fan" : "";

    public static string HeaterHeader(bool on, bool powered, bool heating, float targetC) =>
        $"{HeaterName} - {(!on ? "off" : !powered ? "no power" : heating ? "heating" : "on, idle (warm enough)")}; holds {targetC:0} C";
    public static string HeaterPrompt(bool on) => on ? "Turn it off" : $"Turn it on  (1,500 W while it heats)";

    public static string WellPumpLine(bool fitted, bool wired, bool powered) =>
        !fitted ? "" : !wired ? "pump fitted - wire the well to the Power Shed" : powered ? "pump on: running water to its pipes" : "pump has no power - pump by hand";
    public static string FitPumpPrompt(int carried) => carried > 0 ? "Fit the Well Pump and pressure tank" : "";
    public const string PipePrompt = "Lay out a water run to a fitting";   // in a pipe trench since 2026-12-29
    public const string TeePrompt = "Run water from here to another fitting";

    public static string SinkHeader(bool piped, bool flowing, int litres) =>
        $"{SinkName} - {(!piped ? "no pipe yet - lay PEX Pipe from a Drilled Well with a pump" : flowing ? $"running water ({litres} L in the well)" : "no water: the well pump has no power")}";
    public const string SinkPrompt = "Fill up, or drink";

    public const string NoPump = "Fit a Well Pump to the Drilled Well first (R with one in your pack)";
    public const string NotPipeable = "A pipe goes to a Hose Bib, a Hose Reel, an Outdoor Sink or a Kitchen Slop Sink";
    public const string ControllerSpot = "Aim at the back wall inside a greenhouse.";

    public static string Help(string kind)
    {
        switch (kind)
        {
            case "ThermostatController":
                return $"a greenhouse controller on the back wall inside a Hoop House or Glass Greenhouse: 1 Thermostat Controller (Trading Post), built with the Hammer. " +
                       $"With the greenhouse wired to the Power Shed it opens and shuts the vents above and below its setting and sets the heater's target; E sets them. R fits a Circulation Fan.";
            case "ElectricHeater":
                return $"a 1,500 W electric heater for the heater spot inside a greenhouse: 1 Electric Heater (Trading Post), built with the Hammer. " +
                       $"No fuel: with the greenhouse wired to the Power Shed, E turns it on and it holds {ElectricHoldC:0} C (or the controller's setting).";
            default:
                return "an outdoor utility sink on open ground: 1 Sink & Faucet (Trading Post), built with the Hammer. " +
                       "Lay PEX Pipe to it from a Drilled Well with a powered Well Pump, and E gives clean running water. The Kitchen's Slop Sink can be plumbed the same way.";
        }
    }
}
