using System;

// Electrical realism (2026-12-28, docs/superpowers/specs/2026-12-28-electrical-realism-design.md; Mike: "i do want to be true as possible to the actual
// systems equipment and hardware"). The numbers of the real hardware: the 51.2 V LiFePO4 bank, split-phase 120/240 V, the breakers and their amps, and
// the voltage drop on a feeder. Pure and engine-free.
public static class CircuitRules
{
    // --- The battery bank: 51.2 V nominal, 100 Ah rack modules (16 LiFePO4 cells in series) ---
    public const float BusVoltsNominal = 51.2f;
    public const int ModuleAh = 100;
    public static int BankAh(int modules) => Math.Max(0, modules) * ModuleAh;

    // The bank's voltage by its charge (0..1), along a LiFePO4 curve: flat through the middle, steep at the ends.
    static readonly float[] CurveCharge = { 0f, 0.1f, 0.2f, 0.5f, 0.9f, 1f };
    static readonly float[] CurveVolts = { 48.0f, 50.4f, 51.2f, 52.0f, 53.2f, 54.4f };

    public static float BatteryVolts(float charge)
    {
        float c = charge < 0f ? 0f : charge > 1f ? 1f : charge;
        for (int i = 1; i < CurveCharge.Length; i++)
            if (c <= CurveCharge[i])
            {
                float t = (c - CurveCharge[i - 1]) / (CurveCharge[i] - CurveCharge[i - 1]);
                return CurveVolts[i - 1] + t * (CurveVolts[i] - CurveVolts[i - 1]);
            }
        return CurveVolts[CurveVolts.Length - 1];
    }

    public static float DcAmps(float watts, float volts) => volts <= 0f ? 0f : watts / volts;

    // --- Split phase: two 120 V legs, 240 V across them ---
    public const int Volts120 = 120, Volts240 = 240;
    public const int PumpVolts = Volts240;   // the well pump, on a double-pole breaker; the rest of the loads are 120 V

    // --- Breakers ---
    // A lighting circuit: 14/2 on a 15 A single-pole breaker. It trips above 15 A x 120 V; 80% of that is the most it should carry all evening.
    public const int BranchAmps = 15;
    public const float BranchTripWatts = BranchAmps * Volts120;
    public const float BranchContinuousWatts = BranchTripWatts * 0.8f;
    // A feeder: 6 AWG copper (two hots, a neutral, a ground) on a 60 A double-pole breaker in the shed, to the building's 60 A main.
    public const int FeederAmps = 60;
    public const string FeederWire = "6 AWG copper";
    public const float OhmsPer1000Ft = 0.491f;   // 6 AWG copper (NEC Chapter 9, Table 8)

    // The amps a building's load puts on its feeder, the 120 V loads taken as balanced across the two legs.
    public static float FeederAmpsDrawn(float watts) => Math.Max(0f, watts) / Volts240;

    // --- Voltage drop on a feeder: 2 x length x resistance x current ---
    public const float DropWarnPercent = 3f;   // the NEC's recommendation for a feeder

    public static float DropVolts(float metres, float watts) =>
        2f * Math.Max(0f, metres) * 3.28084f * OhmsPer1000Ft * FeederAmpsDrawn(watts) / 1000f;

    public static float DropPercent(float metres, float watts) => 100f * DropVolts(metres, watts) / Volts240;

    // --- Words ---
    public static string Tripped(int count) => count == 1 ? "a 15 A lighting breaker has tripped - E on the panel resets it" : $"{count} lighting breakers have tripped - E on the panel resets them";
    public const string TripBanner = "A lighting circuit was overloaded and its 15 A breaker tripped - E on that building's panel resets it.";
}
