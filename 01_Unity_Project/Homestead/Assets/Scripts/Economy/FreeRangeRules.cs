// Free-range livestock (FR1/FR2, Mike 2026-12-22): animals let out by day into a range around home, coming home by themselves at dusk.
// One row of numbers per kind of animal, so later animals (peafowl, sheep, cows) add a row rather than new code.
// Pure: no UnityEngine calls. Seasons are 0 Spring, 1 Summer, 2 Fall, 3 Winter.
public enum FreeRangeKind { Chicken, Goat }

public static class FreeRangeRules
{
    // --- The range and the day ---
    public static float RangeMetres(FreeRangeKind kind) => kind == FreeRangeKind.Goat ? 40f : 30f;
    public const float OutFromHour = 6.5f;
    public const int HeadHomeHour = 19;      // they head home from 7 p.m.
    public const float HomeByHour = 19.5f;   // and are home by 7:30, or placed home
    public static bool IsOutHour(float hourOfDay) => hourOfDay >= OutFromHour && hourOfDay < HeadHomeHour;

    // --- The run gate (chickens; Mike 2026-12-22: it opens by itself) ---
    public const float GateWidth = 0.6f;
    // Open from when the birds come out until they are in at 7:30, while free range is on and the pop door is open.
    public static bool GateOpen(bool freeRange, bool doorShut, float hourOfDay) =>
        freeRange && !doorShut && hourOfDay >= OutFromHour && hourOfDay < HomeByHour;

    // --- Who goes out ---
    public const float KidFollowsDays = 60f;  // goat kids under this age go where their mother goes (chicks follow the hens)
    // Free-range goats (FR2) leave their pen through its gate, hop a wattle one, or walk straight out with no pen. A deer-fence pen with no gate keeps them in.
    public static bool GoatsCanLeave(bool pen, bool goatProof, bool gate) => !pen || !goatProof || gate;
    public static bool StaysHome(bool ailing, bool sittingInBox, bool away) => ailing || sittingInBox || away;
    public static bool GoesOut(bool freeRange, bool doorShut, float hourOfDay, bool staysHome) =>
        freeRange && !doorShut && !staysHome && IsOutHour(hourOfDay);
    // An animal that was out is shut out when the door is shut on it, by day or at dusk.
    public static bool ShutOut(bool wasOut, bool doorShut, float hourOfDay) => wasOut && doorShut;

    // --- Food found outside ---
    public static float ChickenFoundShare(int season) => season == 3 ? 0.1f : 1f / 3f;
    public static float GoatBrowseKg(int season)
    {
        switch (season)
        {
            case 0: return 1.6f;
            case 1: return 1.8f;
            case 2: return 1.2f;
            default: return 0.2f;
        }
    }

    // A bird out in the yard takes only part of its feed from the feeder.
    public static float FeedNeedKg(float baseNeed, bool outside, int season) => outside ? baseNeed * (1f - ChickenFoundShare(season)) : baseNeed;

    // --- The trade-off ---
    // The night predator reaches the flock through an open door, or any animal left outside.
    public static bool FoxCanReach(bool doorShut, bool anyOutside) => !doorShut || anyOutside;
    public const float ScratchChancePerHour = 0.25f;  // a flock out by a planted bed scratches it about one hour in four
    public const int ScratchBannerEveryHours = 3;
    public const float FreeRangeHawkChance = 0.25f;
    public const float ChickenScratchBite = FenceRules.DeerBite / 4f;
    public const float HiddenNestChance = 0.1f;
    public const int HiddenNestCap = 12;
    public const int HiddenNestSpoilDays = 14;
    public const float SaplingBrowseChance = 0.5f;
    public const int SaplingSmallDays = 35;
    public const int SaplingSetbackDays = 14;
    public const int BrowseHour = 12;             // goats out roll for a sapling once a day, at noon

    // --- Hidden nests (chickens) ---
    public const int HiddenNestHour = 8;          // a hen starts laying out at 8 a.m., and stale nests are swept then
    public const int BroodyOutMinEggs = 6;
    public static int NestRoom(int eggs) => eggs >= HiddenNestCap ? 0 : HiddenNestCap - eggs;
    public static bool NestSpoiled(int firstEggDay, int today) => today - firstEggDay >= HiddenNestSpoilDays;

    // The straw nest model's bowl floor, above the ground (livestock_hidden_nest, 2026-12-23).
    public const float HiddenNestFloor = 0.075f;

    // Where egg i of a clutch lies in the nest (centre at 0, 0): one in the middle, a ring of six round it,
    // then the rest (up to the cap of 12) resting on top of those in a smaller ring. floor is the bowl's floor height.
    public static void NestEggSpot(int i, float floor, out float x, out float y, out float z)
    {
        float r, a, up;
        if (i <= 0) { r = 0f; a = 0f; up = 0.02f; }
        else if (i <= 6) { r = 0.05f; a = (i - 1) * 60f; up = 0.025f; }
        else { r = 0.04f; a = (i - 7) * 72f + 36f; up = 0.055f; }
        double rad = a * System.Math.PI / 180.0;
        x = (float)(r * System.Math.Cos(rad));
        z = (float)(r * System.Math.Sin(rad));
        y = floor + up;
    }

    // An animal's way home in the yard (playtest 2026-12-23): the spots it walked from, oldest first. Each new spot cuts the trail back to the
    // earliest spot it can walk straight to (clear(from, to)), so the trail stays short and walking it backwards never crosses a fence.
    public static void AddToTrail<T>(System.Collections.Generic.List<T> trail, T spot, System.Func<T, T, bool> clear)
    {
        for (int i = 0; i < trail.Count; i++)
            if (clear(trail[i], spot))
            {
                trail.RemoveRange(i + 1, trail.Count - i - 1);
                break;
            }
        trail.Add(spot);
    }

    // A spot within range of home from two numbers in [0, 1): an angle and a distance, spread evenly over the disc.
    public static void SpotAround(float homeX, float homeZ, float range, float u, float v, out float x, out float z)
    {
        double angle = u * 2.0 * System.Math.PI;
        double r = range * System.Math.Sqrt(System.Math.Max(0f, System.Math.Min(1f, v)));
        x = homeX + (float)(r * System.Math.Cos(angle));
        z = homeZ + (float)(r * System.Math.Sin(angle));
    }

    // --- Saved switches (on the building's cropFlags) ---
    public const int CoopFreeRangeFlag = 8, ShedFreeRangeFlag = 4;
}
