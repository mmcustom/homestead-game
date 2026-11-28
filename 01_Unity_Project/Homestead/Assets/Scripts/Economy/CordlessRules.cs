using System;

// Slice E3 (Mike, 2026-11-28; Power_System.md "slice E3, cordless tools"): an 18 V cordless platform. Pure and engine-free so edit-mode tests cover it.
//   Faster versions of the hand tools:
//     Chainsaw: fells in ChainsawFellFactor of the Axe's blows and bucks a wood pile in ChainsawSplitFactor (AxeRules).
//     Impact Driver: builds like the Hammer (it counts as one everywhere), each blow worth DriverBuildFactor of a Hammer blow.
//     Circular Saw: at a wood pile, cuts LogsPerCut Logs into LumberPerCut Lumber in CutBlows blows, by hand (the Saw Pit takes 20 strokes for the same).
//     Work Light: a bright light with no fuel, from the pack.
//   One shared pack: any Battery Pack fits any tool. The pack in the tool is drawn down as it works; when it is empty it comes back as an empty pack and the
//     next charged one carried goes in by itself. Empty packs are recharged at the Charger, one an hour, on a wired building's power.
//   Workshop power tools wait for a later slice (Mike's answer 4).
public static class CordlessRules
{
    // --- The items (real 2026 prices, tool only) ---

    public const string ChainsawId = "chainsaw", DriverId = "impact_driver", CircularSawId = "circular_saw", WorkLightId = "work_light";
    public const string PackId = "battery_pack", EmptyPackId = "battery_pack_empty", ChargerId = "battery_charger";
    public const long ChainsawCents = 25000;     // a 16 in brushless chainsaw, bare tool
    public const long DriverCents = 13000;       // a brushless impact driver, bare tool
    public const long CircularSawCents = 20000;  // a 7-1/4 in circular saw, bare tool
    public const long WorkLightCents = 9000;     // an LED work light, bare tool
    public const long PackCents = 13000;         // an 18 V 5.0 Ah pack
    public const long ChargerCents = 9000;       // a rapid charger
    public const float ChainsawKg = 5f, DriverKg = 1.2f, CircularSawKg = 3.5f, WorkLightKg = 1f, PackKg = 0.7f, ChargerKg = 1f;

    public static readonly string[] ToolIds = { ChainsawId, DriverId, CircularSawId, WorkLightId };
    public static bool IsCordless(string itemId) => itemId != null && Array.IndexOf(ToolIds, itemId) >= 0;

    // --- The pack ---

    public const float PackWh = 90f;   // 18 V x 5 Ah

    // What one blow (or an hour of light) takes from the pack.
    public const float ChainsawWhPerBlow = 4f;
    public const float DriverWhPerBlow = 1f;
    public const float CircularSawWhPerBlow = 3f;
    public const float WorkLightWatts = 15f;

    public static float WhPerBlow(string toolId) =>
        toolId == ChainsawId ? ChainsawWhPerBlow : toolId == DriverId ? DriverWhPerBlow : toolId == CircularSawId ? CircularSawWhPerBlow : 0f;

    // A cordless tool does the work: half the stamina of a swung hand tool.
    public const float StaminaFactor = 0.5f;
    public static float SwingStamina(string toolId, float staminaPerSwing) => IsCordless(toolId) ? staminaPerSwing * StaminaFactor : staminaPerSwing;

    public static float Percent(float packWh) => 100f * Math.Max(0f, Math.Min(PackWh, packWh)) / PackWh;
    public static float LightHours(float packWh) => Math.Max(0f, packWh) / WorkLightWatts;

    // --- The tools ---

    public const float ChainsawFellFactor = 0.25f;   // a broad hardwood about 3 blows instead of 10
    public const float ChainsawSplitFactor = 0.5f;   // bucking a pile's Logs
    public const float DriverBuildFactor = 2f;       // each blow counts twice: half the Hammer's blows

    public const int LogsPerCut = 2, LumberPerCut = 3, CutBlows = 6;   // the Saw Pit's pair, in 6 cuts instead of 20 strokes

    // --- The Charger ---

    public const int ChargerBays = 4;
    public const float ChargerEfficiency = 0.85f;
    public static float ChargeWhFromWall => PackWh / ChargerEfficiency;   // what charging one pack draws (about 106 Wh)
    public const float ChargerReachMetres = 6f;                          // it is plugged into a building this close

    // --- Words ---

    public const string ChargerName = "Battery Charger";
    public static string PackLine(float packWh, int charged) =>
        packWh > 0f ? $"pack {Percent(packWh):0}%{(charged > 0 ? $", {charged} spare" : "")}" : charged > 0 ? $"{charged} charged pack{(charged == 1 ? "" : "s")}" : "no charged pack";
    public const string Flat = "Battery flat - carry a charged Battery Pack (recharge empties at a Battery Charger)";
    public static string ChargerHeader(bool powered, int empty, int charged, string building) =>
        $"{ChargerName} - {(building == null ? "no building to plug into within 6 m" : !powered ? $"plugged into the {building}, which has no power" : empty > 0 ? "charging" : "idle")}; {charged} charged, {empty} to charge";
    public static string ChargerPrompt(int charged) => charged > 0 ? $"Take {charged} charged pack{(charged == 1 ? "" : "s")}" : "Nothing charged yet";
    public static string ChargerLoadPrompt(int carried, int room) => carried > 0 && room > 0 ? $"Put {Math.Min(carried, room)} empty pack{(Math.Min(carried, room) == 1 ? "" : "s")} on charge" : "";
    public const string ChargerSpot = "A Battery Charger plugs into a building within 6 m (a Cabin, a Workshop, a barn or another building you can wire).";

    public static string Help() =>
        $"an 18 V rapid charger with {ChargerBays} bays, plugged into a building within {ChargerReachMetres:0} m: 1 Battery Charger (Trading Post), built with the Hammer. R puts empty Battery Packs on it; " +
        "with that building wired to the Power Shed it charges one an hour (about 106 Wh), and E takes the charged ones.";
}
