using System;
using System.Collections.Generic;

// Slice L1a (Mike, 2026-11-28; Farming_and_Livestock.md "Chickens (L1)"): keeping chickens. Every number and every word the coop, the flock and the coop screen use,
// with no Unity in it so the tests can read it directly. ChickenCoop (World) and LivestockManager (Managers) do the work.
//   The Chicken Coop is a staged site: from materials (Lumber, Logs, Wire Mesh and a Box of Nails), or from two Coop Kit boxes bought at the Trading Post, which
//   go up in far fewer Hammer blows. It holds 12 birds, a feeder and a waterer. The birds come on the phone or from the coop screen, delivered next morning.
//   Each bird eats and drinks every hour; the hens lay by the season into the nest; E opens the coop screen; R fills the feeder from a carried bag of Chicken Feed
//   or the waterer from carried water.
//   Neglect: a day with the feeder or the waterer empty and the hens stop laying; three days and the flock sickens; a sick bird left unfed dies. Fed again, they mend.
// The numbers are Claude's first pass (not confirmed): about 0.12 kg of feed and 0.25 L of water a bird a day, as a real laying hen.
public static class ChickenRules
{
    public const string FeedId = "chicken_feed";       // a 50 lb bag (22.7 kg)
    public const string KitId = "chicken_coop_kit";    // one of the two boxes of a coop kit
    public const string EggsId = "chicken_eggs";       // already on the market (Farm produce)
    public const string CookedEggsId = "cooked_eggs";
    public const string LumberId = "lumber";
    public const string LogsId = "logs";
    public const string MeshId = "wire_mesh";
    public const string NailsId = "nails_box";

    // --- The coop ---

    public const int Capacity = 12;
    public const float FeederCapKg = 45.4f;     // two bags
    public const float FeedBagKg = 22.7f;       // one bag of feed, as its item weight
    public const int WatererCapL = 19;          // a 5-gallon waterer

    // From materials (about 110 kg: 10 Lumber, 4 Logs, 2 Wire Mesh, 1 Box of Nails), all in one delivery group.
    public const int SiteLumber = 10;
    public const int SiteLogs = 4;
    public const int SiteMesh = 2;
    public const int SiteNails = 1;
    public const int BuildBlows = 36;

    // From the kit: two boxes, each 18 kg, carried one at a time; the panels screw together.
    public const int KitBoxes = 2;
    public const int KitBlows = 12;
    public const long KitBoxCents = 17500;      // $350 the pair

    public const long FeedCents = 2000;         // $20 a bag

    // The footprint: a 1.8 m by 1.2 m house with a 2.4 m square run in front of it (local +Z).
    public const float HouseWidth = 1.8f, HouseDepth = 1.2f, RunWidth = 2.4f, RunDepth = 2.4f;

    // --- The birds ---

    public const long StarterFlockCents = 20000; // 6 hens and a rooster
    public const int StarterHens = 6;
    public const int StarterRoosters = 1;
    public const long HenCents = 3000;
    public const long RoosterCents = 2000;
    public const int ArriveHour = 8;            // the next morning
    public const int Variants = 3;              // the three hen looks (white, barred, red)

    public const float StartAgeDays = 150f;     // a bought bird is a point-of-lay pullet, about 5 months old
    public const float LayingAgeDays = 140f;

    public const float FeedKgPerBirdDay = 0.12f;
    public const float WaterLPerBirdDay = 0.25f;

    public static long SellBackCents(bool rooster) => (rooster ? RoosterCents : HenCents) / 2;

    // Eggs a laying hen gives a day, by the season (0 Spring, 1 Summer, 2 Fall, 3 Winter): short days slow her down.
    public static float EggsPerHenDay(int season)
    {
        switch (season)
        {
            case 0: return 0.8f;
            case 1: return 0.75f;
            case 2: return 0.5f;
            default: return 0.25f;
        }
    }

    public const int NestCap = 36;              // eggs left past this are trampled and lost

    // --- Neglect ---

    public const float StopLayingHours = 24f;
    public const float SickenHours = 72f;
    public const float SickPerHour = 1f / 96f;  // a sick bird left unfed lasts about four days
    public const float MendPerHour = 1f / 48f;  // fed again, two days to mend
    public const float SickBelow = 0.999f;

    // The hours a coop has gone without feed or water, after one hour (pure): reset as soon as both are there.
    public static float NeglectAfter(float hours, bool hasFeed, bool hasWater, float step) => hasFeed && hasWater ? 0f : hours + step;

    public static bool Lays(float neglectHours, bool rooster, float ageDays, float health) =>
        !rooster && ageDays >= LayingAgeDays && neglectHours < StopLayingHours && health >= SickBelow;

    // A bird's health after an hour (pure).
    public static float HealthAfter(float health, float neglectHours, float step) =>
        neglectHours >= SickenHours ? Math.Max(0f, health - SickPerHour * step) : Math.Min(1f, health + MendPerHour * step);

    // The words for a bird's condition.
    public static string Condition(float health, float neglectHours)
    {
        if (health <= 0f) return "dead";
        if (health < 0.35f) return "very sick";
        if (health < SickBelow) return "sick";
        if (neglectHours >= StopLayingHours) return "hungry";
        return "healthy";
    }

    public static string AgeWords(float ageDays)
    {
        if (ageDays < 56f)
            return ageDays < 14f ? (ageDays < 2f ? "newly hatched" : $"{(int)Math.Floor(ageDays)} days") : $"{(int)Math.Floor(ageDays / 7f)} weeks";
        int months = (int)Math.Floor(ageDays / 30f);
        if (months >= 24) return $"{months / 12} years";
        if (months >= 12) return "1 year";
        return months <= 1 ? "1 month" : $"{months} months";
    }

    // --- Broody hens and chicks (slice L1b, Mike 2026-11-29: natural broodiness you can stop, 21 days to hatch, chicks grow fast, chicks count toward the 12) ---
    //   At dawn each day of spring and summer, in a coop with a grown rooster, no hen already sitting, room for chicks and at least 6 eggs left in the nest, each
    //   laying hen has a 1 in 12 chance to go broody: she takes up to 10 of the nest's eggs (no more than the coop has room for) and sits on them for 21 days,
    //   laying nothing. Then about 85% hatch: half pullets, half cockerels. The coop screen can take her eggs back (they go to the nest), which breaks her.
    //   A hatched bird grows 2.5 times as fast as a real one until it is grown (about 2 months to laying, its age counted in real-bird days), and a chick
    //   (under 6 weeks old) eats and drinks nothing: its mother keeps it.

    public const int BroodyMinNestEggs = 6;
    public const int ClutchMax = 10;
    public const float BroodyChancePerDay = 1f / 12f;
    public const int BroodyHour = 6;
    public const float SitDays = 21f;
    public const float HatchFraction = 0.85f;
    public const float GrowthFactor = 2.5f;     // a hatched bird ages this fast (in real-bird days) until grown
    public const float GrownAgeDays = LayingAgeDays;
    public const float ChickAgeDays = 42f;      // drawn as a chick, and fed by its mother, until 6 weeks
    public const float BroodySeasonMax = 1;     // seasons 0 (Spring) and 1 (Summer)

    public static bool BroodySeason(int season) => season >= 0 && season <= BroodySeasonMax;
    public static bool IsGrown(float ageDays) => ageDays >= GrownAgeDays;
    public static bool IsChick(float ageDays) => ageDays < ChickAgeDays;

    // Whether a hen may go broody this morning (pure): the season, a grown rooster, nobody else sitting, enough eggs, and room for chicks.
    public static bool MayGoBroody(int season, bool grownRooster, bool someoneSitting, int nestEggs, int birds) =>
        BroodySeason(season) && grownRooster && !someoneSitting && nestEggs >= BroodyMinNestEggs && birds < Capacity;

    // The eggs she takes to sit on: what the nest has, up to 10, and no more than the coop has room for.
    public static int ClutchSize(int nestEggs, int birds) => Math.Max(0, Math.Min(Math.Min(nestEggs, ClutchMax), Capacity - birds));

    // The chicks from a clutch (about 85%, at least 1 when she sat on any).
    public static int Hatched(int clutch) => clutch <= 0 ? 0 : Math.Max(1, (int)Math.Round(clutch * HatchFraction));

    // A bird's age after some hours: a hatched bird grows faster until grown.
    public static float AgeAfter(float ageDays, bool hatched, float hours)
    {
        float days = hours / 24f;
        if (!hatched || ageDays >= GrownAgeDays)
            return ageDays + days;
        float fast = ageDays + days * GrowthFactor;
        if (fast <= GrownAgeDays)
            return fast;
        float overDays = (fast - GrownAgeDays) / GrowthFactor; // the part of the step after it was grown runs at the real rate
        return GrownAgeDays + overDays;
    }

    // Whether the bird counts at the feeder and waterer (a chick is kept by its mother).
    public static bool Eats(float ageDays) => !IsChick(ageDays);

    public static string BirdName(bool rooster, float ageDays) =>
        IsChick(ageDays) ? "Chick" : IsGrown(ageDays) ? (rooster ? "Rooster" : "Hen") : (rooster ? "Cockerel" : "Pullet");

    public static string Sitting(int clutch, float sitDays) => $"sitting on {clutch} eggs, day {Math.Min((int)SitDays, (int)Math.Floor(sitDays) + 1)} of {(int)SitDays}";
    public static string WentBroody(int clutch) => $"A hen has gone broody and is sitting on {clutch} eggs. They hatch in {(int)SitDays} days unless you take them (coop screen).";
    public static string Hatch(int chicks) => chicks == 1 ? "A chick has hatched in the coop!" : $"{chicks} chicks have hatched in the coop!";
    public static string BrokeBrood(int eggs) => $"You took her {eggs} eggs back to the nest; she's off the nest.";

    // --- The door, foxes and hawks (slice L1c, Mike 2026-11-29: a manual pop door plus an Automatic Coop Door to buy; a fox at night through an open door,
    //     a hawk by day over an open run unless Run Netting is fitted, a grown rooster halving the hawk's chances; the fox is sometimes seen at the coop,
    //     runs when you come near, and can be shot for its fur; "now and then": a fox about 1 night in 4, a hawk about once a week) ---
    //   Saved on the coop's pile as cropFlags bits: DoorShut, AutoDoor, Netting; picksTaken holds the hour a fox will come tonight, plus 1 (0: none).

    public const string AutoDoorId = "coop_auto_door";
    public const string NettingId = "run_netting";
    public const long AutoDoorCents = 9000;     // $90, a battery and solar unit that shuts at dusk and opens at dawn
    public const long NettingCents = 3500;      // $35, a roll of netting to roof the run

    public const int DoorShutFlag = 1, AutoDoorFlag = 2, NettingFlag = 4;
    public const int AutoShutHour = 20, AutoOpenHour = 6;

    public const float FoxChancePerNight = 0.25f;
    public const int FoxRollHour = 21;          // tonight's fox is decided at 9 p.m.: it comes between 10 p.m. and 4 a.m.
    public const int FoxEarliest = 22, FoxLatest = 28;
    public const float HawkChancePerDay = 1f / 7f;
    public const int HawkRollHour = 7;          // today's hawk is decided at 7 a.m.: it comes between 9 a.m. and 4 p.m.
    public const int HawkEarliest = 9, HawkLatest = 16;
    public const float HenTakenByHawk = 0.5f;   // with no chick or young bird out, the hawk takes a grown hen half the time and misses otherwise

    public static bool Flag(int flags, int flag) => (flags & flag) != 0;
    public static int With(int flags, int flag, bool on) => on ? flags | flag : flags & ~flag;

    // Whether the automatic door has the door shut at this hour (pure).
    public static bool AutoShut(int hourOfDay) => hourOfDay >= AutoShutHour || hourOfDay < AutoOpenHour;

    // The hawk's chance today: none over netting or with the birds shut in; a grown rooster calls the alarm and halves it.
    public static float HawkChance(bool netting, bool doorShut, bool grownRooster) => HawkChance(netting, doorShut, grownRooster, false);

    // Free range (FR1): birds out in the yard draw the hawk oftener, and the netting over the run doesn't cover them.
    public static float HawkChance(bool netting, bool doorShut, bool grownRooster, bool freeRange) =>
        doorShut || (netting && !freeRange) ? 0f : (freeRange ? FreeRangeRules.FreeRangeHawkChance : HawkChancePerDay) * (grownRooster ? 0.5f : 1f);

    public static string FreeRangeWords(bool on) => on ? "Free range" : "In the run";

    public static string DoorWords(bool shut, bool auto) => (shut ? "Door shut" : "Door open") + (auto ? " (auto)" : "");
    public const string FoxAtCoop = "A fox is at the chicken coop! Go and chase it off.";
    public static string FoxTook(string bird) => $"A fox got into the coop in the night and took a {bird}. Shut the pop door at dusk.";
    public static string HawkTook(string bird) => $"A hawk took a {bird} from the run. Run Netting keeps hawks out.";
    public static string HawkTook(string bird, bool yard) => yard ? $"A hawk took a {bird} from the yard." : HawkTook(bird);
    public const string FoxGaveUp = "The fox found the coop door shut and gave up.";
    public const string AutoDoorFitted = "Fitted the Automatic Coop Door: it shuts at 8 p.m. and opens at 6 a.m.";
    public const string NettingFitted = "Fitted the Run Netting over the run: hawks can't reach the birds now.";

    // --- Words ---

    public const string CoopName = "Chicken Coop";
    public const string SiteName = "Chicken Coop Site";
    public const string KitSiteName = "Chicken Coop (Kit) Site";
    public const string BuiltMessage = "Chicken Coop built. Fill the feeder and waterer (R), then order birds on the phone or from the coop (E).";
    public const string NoCoop = "Build a Chicken Coop first (Build tab, Farming and Livestock).";
    public const string BirdsFirst = "Sell the birds first: the coop isn't empty.";
    public const string Thanks = "You thank the bird for its life.";   // the quiet line kept for the processing chain (L1d)

    public static string Header(int birds, int hens, float feedKg, int waterL, int eggs, float neglectHours, int sitting = 0, string door = null) =>
        $"{CoopName}: {birds}/{Capacity} birds ({hens} hens)  Feed {feedKg:0.0} kg  Water {waterL}/{WatererCapL} L  Eggs {eggs}" +
        (door != null ? "  " + door : "") +
        (sitting > 0 ? "  A hen is sitting" : "") +
        (neglectHours >= StopLayingHours ? "  - the birds are hungry or thirsty" : "");

    public const string Prompt = "Open the coop  (birds, feed, water, eggs)";

    // R at the coop with L1c's fittings and the door: fit a carried Automatic Coop Door or Run Netting first, then feed and water as before, and with nothing
    // to pour, shut or open the pop door.
    public static string SecondaryPrompt(int bagsCarried, float feedKg, int litresCarried, int waterL, bool autoCarried, bool hasAuto, bool nettingCarried, bool hasNetting, bool doorShut)
    {
        if (autoCarried && !hasAuto)
            return "Fit the Automatic Coop Door";
        if (nettingCarried && !hasNetting)
            return "Fit the Run Netting over the run";
        string pour = SecondaryPrompt(bagsCarried, feedKg, litresCarried, waterL);
        if (bagsCarried > 0 && feedKg + FeedBagKg <= FeederCapKg + 0.01f || litresCarried > 0 && waterL < WatererCapL)
            return pour;
        return doorShut ? "Open the pop door" : "Shut the pop door  (keeps foxes out at night)";
    }

    public static string SecondaryPrompt(int bagsCarried, float feedKg, int litresCarried, int waterL)
    {
        if (bagsCarried > 0 && feedKg + FeedBagKg <= FeederCapKg + 0.01f)
            return "Fill the feeder  (a bag of Chicken Feed)";
        if (litresCarried > 0 && waterL < WatererCapL)
            return $"Fill the waterer  ({Math.Min(litresCarried, WatererCapL - waterL)} L)";
        if (bagsCarried > 0)
            return "The feeder is full";
        if (litresCarried > 0)
            return "The waterer is full";
        return "Carry Chicken Feed or water to fill the feeder and waterer";
    }

    public static string OrderWords(int hens, int roosters)
    {
        var parts = new List<string>();
        if (hens > 0) parts.Add(hens == 1 ? "1 hen" : $"{hens} hens");
        if (roosters > 0) parts.Add(roosters == 1 ? "1 rooster" : $"{roosters} roosters");
        return string.Join(" and ", parts);
    }

    public static string Ordered(int hens, int roosters) => $"Ordered {OrderWords(hens, roosters)} - delivered to the coop tomorrow at {ArriveHour} a.m.";
    public static string Arrived(int hens, int roosters) => $"Your chickens have arrived: {OrderWords(hens, roosters)} in the coop.";
    public static string Died(bool rooster) => rooster ? "A rooster has died of neglect. Keep the feeder and waterer filled." : "A hen has died of neglect. Keep the feeder and waterer filled.";

    // Whether an order fits: what is in the coop and on its way, plus this order, within the coop's room.
    public static bool Fits(int inCoop, int onTheWay, int ordering) => inCoop + onTheWay + ordering <= Capacity;

    public static string SiteHelp(bool kit) => kit
        ? $"a henhouse with nest boxes and roosts, and a fenced run in front. From the kit: buy {KitBoxes} Chicken Coop Kit boxes at the Trading Post, mark the site out (free; turn it with the wheel so the run faces where you like), carry the boxes to it (R), then equip the Hammer and hold click until it is built - quick work. It holds {Capacity} birds."
        : $"a henhouse with nest boxes and roosts, and a fenced run in front. Mark the site out (free; turn it with the wheel so the run faces where you like), deliver {SiteLumber} Lumber, {SiteLogs} Logs, {SiteMesh} Wire Mesh and {SiteNails} Box of Nails in any order with R over as many trips as it takes, then equip the Hammer and hold click until it is built. It holds {Capacity} birds.";

    public const string CoopHelp = "holds up to 12 chickens. E opens the coop screen: the birds, the feeder, the waterer and the eggs, and buttons to collect eggs, order birds and sell one. R fills the feeder from a carried bag of Chicken Feed, or the waterer from carried water. Hens lay most in spring and summer. R with the Hammer takes it down for half its materials, once it is empty of birds.";
}
