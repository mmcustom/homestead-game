using System;
using System.Collections.Generic;

// Slice L2a (Mike, 2026-11-29; Farming_and_Livestock.md "Goats (L2)"): keeping goats. Every number and every word the Goat Shed, the herd and the shed screen use,
// with no Unity in it so the tests can read it directly. GoatShed (World) and LivestockManager (Managers) do the work.
//   The Goat Shed is a staged site from materials (Lumber, Logs and a Box of Nails), finished with the Hammer: a three-sided shed with a hay rack and a water
//   trough. It holds 8 goats. The goats come on the phone or from the shed screen, delivered next morning: a starter herd of 2 does and a buck, not in milk.
//   Their pen is the closed ring of fence (any fence the game builds, with gates) the shed stands in. In spring, summer and fall the grass in the pen grows and
//   the goats graze it; in winter, or once they have grazed it bare, they eat Hay from the rack. With no pen they stay at the shed and eat Hay all year.
//   R at the shed puts a carried bale of Hay in the rack, or carried water in the trough; E opens the shed screen.
//   Neglect, as the chickens: a day without food or water and the goats are hungry; three days and they sicken; a sick goat left unfed dies. Fed again, they mend.
// The numbers are Claude's first pass (not confirmed): about 2 kg of forage and 4 L of water a goat a day, as a real dairy goat; a pen of about 170 to 330 m² a
// goat keeps it in grass from spring to fall (a ring of wattle 6 sections a side is about 200 m²).
public static class GoatRules
{
    public const string HayId = "hay_bale";           // a small square bale
    public const string LumberId = "lumber";
    public const string LogsId = "logs";
    public const string NailsId = "nails_box";

    // --- The shed ---

    public const int Capacity = 8;
    public const float RackCapKg = 80f;               // four bales
    public const float BaleKg = 20f;                  // one bale, as its item weight
    public const int TroughCapL = 60;
    public const long HayCents = 900;                 // $9 a bale

    // From materials (about 170 kg: 12 Lumber, 6 Logs, 1 Box of Nails), all in one delivery group.
    public const int SiteLumber = 12;
    public const int SiteLogs = 6;
    public const int SiteNails = 1;
    public const int BuildBlows = 40;

    // The footprint: a 3 m wide, 2.4 m deep shed, open to the front (local +Z).
    public const float ShedWidth = 3.0f, ShedDepth = 2.4f, ShedHeight = 2.1f;
    public const float ReachMetres = 2.0f;           // the shed's half-diagonal

    // --- The goats ---

    public const int StarterDoes = 2;
    public const int StarterBucks = 1;
    public const long DoeCents = 25000;               // $250
    public const long BuckCents = 30000;              // $300
    public const long StarterHerdCents = 70000;       // $700, a little under the three bought one by one
    public const int ArriveHour = 9;

    public const float StartAgeDays = 400f;           // a bought goat is a yearling
    public const float GrownAgeDays = 300f;           // grown at about 10 months
    public const float KidAgeDays = 120f;             // drawn as a kid until 4 months
    public const float NursingDays = 60f;             // a kid on its mother eats and drinks nothing of its own (L2b)

    public const float FeedKgPerGoatDay = 2.0f;
    public const float WaterLPerGoatDay = 4.0f;

    public static long SellBackCents(bool buck) => (buck ? BuckCents : DoeCents) / 2;
    public static bool IsGrown(float ageDays) => ageDays >= GrownAgeDays;
    public static bool IsKid(float ageDays) => ageDays < KidAgeDays;
    public static bool Eats(float ageDays) => ageDays >= NursingDays;

    public static string GoatName(bool buck, float ageDays) => IsKid(ageDays) ? (buck ? "Buckling" : "Doeling") : IsGrown(ageDays) ? (buck ? "Buck" : "Doe") : (buck ? "Young buck" : "Young doe");

    // Whether an order fits: what is in the shed and on its way, plus this order, within the shed's room.
    public static bool Fits(int inShed, int onTheWay, int ordering) => inShed + onTheWay + ordering <= Capacity;

    // --- The pen and its grass ---
    //   The pen is measured on a 1 m grid from the shed's front, out to 40 m: every square inside the fence ring the shed stands in. A pen under 20 m² is no pen.
    //   Grass grows a little each hour by the season (0 Spring, 1 Summer, 2 Fall, 3 Winter), up to 0.4 kg a square metre, and the goats eat it before Hay.

    public const float PenGridMetres = 1f;
    public const float PenMaxMetres = 40f;
    public const float MinPenM2 = 20f;
    public const float GrassCapKgPerM2 = 0.4f;

    public static float GrowKgPerM2Day(int season)
    {
        switch (season)
        {
            case 0: return 0.012f;
            case 1: return 0.009f;
            case 2: return 0.005f;
            default: return 0f;
        }
    }

    public static bool IsPen(float areaM2) => areaM2 >= MinPenM2;

    // The grass standing in a pen after some hours of growth (pure), up to what the pen can hold.
    public static float GrassAfter(float grassKg, float areaM2, int season, float hours) =>
        !IsPen(areaM2) ? 0f : Math.Min(areaM2 * GrassCapKgPerM2, grassKg + areaM2 * GrowKgPerM2Day(season) * hours / 24f);

    // The goats a pen keeps in grass all through a season (pure).
    public static int GoatsAPenFeeds(float areaM2, int season) =>
        !IsPen(areaM2) ? 0 : (int)Math.Floor(areaM2 * GrowKgPerM2Day(season) / FeedKgPerGoatDay);

    // An hour's eating (pure): grass first, then Hay. Returns whether they got all they needed.
    public static bool Eat(float needKg, ref float grassKg, ref float hayKg)
    {
        float fromGrass = Math.Min(needKg, Math.Max(0f, grassKg));
        grassKg -= fromGrass;
        float rest = needKg - fromGrass;
        float fromHay = Math.Min(rest, Math.Max(0f, hayKg));
        hayKg -= fromHay;
        return rest - fromHay <= 0.0001f;
    }

    // Free range (FR2): goats out in their range browse first, then eat Hay from the rack; the pen grass isn't touched that hour.
    public static bool EatFreeRange(float needKg, float browseKg, ref float hayKg)
    {
        float rest = Math.Max(0f, needKg - Math.Max(0f, browseKg));
        float fromHay = Math.Min(rest, Math.Max(0f, hayKg));
        hayKg -= fromHay;
        return rest - fromHay <= 0.0001f;
    }

    public static string FreeRangeWords(bool on) => on ? "Free range" : "In the pen";

    // --- Neglect (as the chickens', a little slower to kill a bigger animal) ---

    public const float HungryHours = 24f;
    public const float SickenHours = 72f;
    public const float SickPerHour = 1f / 120f;  // a sick goat left unfed lasts about five days
    public const float MendPerHour = 1f / 48f;
    public const float SickBelow = 0.999f;

    public static float NeglectAfter(float hours, bool fed, bool watered, float step) => fed && watered ? 0f : hours + step;

    public static float HealthAfter(float health, float neglectHours, float step) =>
        neglectHours >= SickenHours ? Math.Max(0f, health - SickPerHour * step) : Math.Min(1f, health + MendPerHour * step);

    public static string Condition(float health, float neglectHours)
    {
        if (health <= 0f) return "dead";
        if (health < 0.35f) return "very sick";
        if (health < SickBelow) return "sick";
        if (neglectHours >= HungryHours) return "hungry";
        return "healthy";
    }

    public static string AgeWords(float ageDays) => ChickenRules.AgeWords(ageDays);

    // --- Breeding, kids and milk (slice L2b, Mike 2026-11-29: the fall season with a buck in the herd; 1 to 3 kids, twins most often; milked twice a day or
    //     she dries up; the kids share her milk until they are weaned) ---
    //   Each morning from September to January, a grown, healthy, fed doe that is neither carrying nor lately kidded has about a 1 in 30 chance to be bred, if a
    //   grown, healthy buck shares her shed (a heat every 21 days, and most take). 150 days later she kids: 1 kid a quarter of the time, twins half, triplets a
    //   quarter, half bucklings. Since L2e every kid is kept, even past the shed's 8 (GoatButcherRules).
    //   Kidding brings her into milk for about 10 months: 2 L a day at first, 3 L at her peak about 40 days in, falling to 1 L by the end. The milk gathers in her
    //   udder hour by hour; each kid still on her (its first 60 days) drinks 0.75 L a day of it. Her udder holds about 0.75 of a day's milk, so she needs milking
    //   morning and evening: milked once a day she gives about three quarters as much, and left unmilked for about five days she dries off. A hungry or sick doe makes no milk.
    //   Milking: on the shed screen send her to a Milk Stand (3 Lumber and a Box of Nails, one go with the Hammer); there, hold click with the Bucket in hand.
    //   Each stroke draws 0.1 L; every whole litre is a Goat Milk in the pack. She goes back to the herd when she is milked out, or with E at the stand.

    public const int BreedHour = 6;
    public const float BreedChancePerDay = 1f / 30f;
    public const float GestationDays = 150f;
    public const float NoBreedAfterKiddingDays = 60f;
    public const long KidCents = 7500;                 // what a neighbour paid for a kid with no room (until L2e, when every kid is kept)

    // The months goats come into season (MonthOfYear: 0 March .. 11 February): September to January.
    public static bool BreedingMonth(int monthOfYear) => monthOfYear >= 6 && monthOfYear <= 10;

    public static bool MayBreed(int monthOfYear, bool grownBuck, float doeAgeDays, float health, float neglectHours, float pregnantDays, float daysInMilk, bool lactating) =>
        BreedingMonth(monthOfYear) && grownBuck && IsGrown(doeAgeDays) && health >= SickBelow && neglectHours < HungryHours && pregnantDays <= 0f &&
        !(lactating && daysInMilk < NoBreedAfterKiddingDays);

    // The kids from a roll in 0..1: a quarter singles, half twins, a quarter triplets.
    public static int LitterSize(float roll) => roll < 0.25f ? 1 : roll < 0.75f ? 2 : 3;

    public const float LactationDays = 300f;
    public const float StartYieldL = 2f, PeakYieldL = 3f, EndYieldL = 1f, PeakDay = 40f;
    public const float KidDrinksLPerDay = 0.75f;
    public const float KidShareMax = 0.8f;             // the kids never take more than this of her milk
    public const float UdderDays = 0.75f;              // her udder holds this much of a day's milk
    public const float FullDropPerHourSquared = 0.0001f; // while it stays full she makes less, faster the longer it stays full (about 5 days to dry her)
    public const float RecoverPerHour = 0.0005f;       // and once milked she slowly makes up what she lost
    public const float DryBelow = 0.25f;               // and below this she dries off
    public const float StrokeL = 0.1f;
    public const float StrokeSeconds = 0.45f;

    // Litres a day at a point in her lactation (pure): 0 once it is over.
    public static float DailyYield(float daysInMilk)
    {
        if (daysInMilk < 0f || daysInMilk >= LactationDays)
            return 0f;
        if (daysInMilk < PeakDay)
            return StartYieldL + (PeakYieldL - StartYieldL) * daysInMilk / PeakDay;
        return PeakYieldL + (EndYieldL - PeakYieldL) * (daysInMilk - PeakDay) / (LactationDays - PeakDay);
    }

    public static float UdderCap(float daysInMilk, float factor) => Math.Max(0.2f, DailyYield(daysInMilk) * Math.Max(factor, DryBelow) * UdderDays);

    // An hour of her milk (pure): what she makes, less what her nursing kids drink, into her udder up to what it holds. A full udder lowers her factor.
    public static void MilkHour(float daysInMilk, int nursingKids, bool fedAndWell, ref float udderL, ref float factor, ref float fullHours) =>
        MilkHour(daysInMilk, nursingKids, fedAndWell, 1f, ref udderL, ref factor, ref fullHours);

    // ... with her yield scaled (a lame goat, L2d, gives two thirds).
    public static void MilkHour(float daysInMilk, int nursingKids, bool fedAndWell, float scale, ref float udderL, ref float factor, ref float fullHours)
    {
        float made = fedAndWell ? DailyYield(daysInMilk) * factor * scale / 24f : 0f;
        float kids = Math.Min(nursingKids * KidDrinksLPerDay / 24f, made * KidShareMax);
        float cap = UdderCap(daysInMilk, factor);
        if (made > 0f && udderL + made - kids >= cap)
        {
            fullHours += 1f;
            factor = Math.Max(0f, factor - FullDropPerHourSquared * fullHours);
        }
        else
        {
            fullHours = 0f;
            factor = Math.Min(1f, factor + RecoverPerHour);
        }
        udderL = Math.Max(0f, Math.Min(cap, udderL + made - kids));
    }

    public static bool DriesOff(float daysInMilk, float factor) => daysInMilk >= LactationDays || factor < DryBelow;

    public static string MilkWords(bool lactating, float udderL, float pregnantDays)
    {
        int due = Math.Max(1, (int)Math.Ceiling(GestationDays - pregnantDays));
        if (lactating && pregnantDays > 0f) return $"{udderL:0.0} L to milk, due in {due} d";
        if (lactating) return $"in milk, {udderL:0.0} L to milk";
        if (pregnantDays > 0f) return $"kids due in {due} days";
        return null;
    }

    public const string StandName = "Milk Stand";
    public const int StandLumber = 3;
    public const int StandNails = 1;
    public const float StandReachMetres = 2.2f;
    public const string MilkId = "goat_milk";
    public const string BucketId = "bucket";
    public const string NoStand = "Build a Milk Stand first (Build tab, Farming and Livestock).";
    public const string StandBusy = "The Milk Stand has a doe on it already.";
    public const string NotInMilk = "She isn't in milk: a doe gives milk after she kids.";
    public const string StandHelp = "a raised platform with a head stanchion and a feed box, where a doe stands to be milked. Built in one go with the Hammer: 3 Lumber and a Box of Nails. Send a doe in milk to it from the goat shed screen, then hold click on her with the Bucket in hand: every litre is a Goat Milk. E sends her back to the herd. A goat needing care goes here too: hold click on it with bare hands, with a Wound Kit, Livestock Medicine, CDT Vaccine, Dewormer or Hoof Trimmers in your pack.";
    public static string Bred(string doe) => $"Your {doe.ToLowerInvariant()} has been bred. Kids are due in about {(int)GestationDays} days.";
    public static string Kidded(int kids, int sold) =>
        (kids == 1 ? "A doe has kidded: 1 kid" : $"A doe has kidded: {kids} kids") + (sold > 0 ? $". No room in the shed: {sold} sold to a neighbour for {Money.Format(sold * KidCents)}." : "! She's in milk now.");
    public static string DriedOff(string doe) => $"Your {doe.ToLowerInvariant()} has dried off: no more milk until she kids again.";
    public static string StandAim(float udderL, float drawnL) => udderL < StrokeL ? "She's milked out  (E to send her back)" : $"Milk her  (hold click)   {udderL:0.0} L left, {drawnL:0.0} L in the pail";
    public static string Milked(int litres) => litres == 1 ? "1 Goat Milk" : $"{litres} Goat Milk";

    // --- Escapes, coyotes and hooves (slice L2d, Mike 2026-11-29: deer fence holds goats and wattle doesn't; walk up and press E to lead one home; a shed door
    //     you shut at night; hoof trimming you can do yourself with the right tools, or the Vet (its own slice) does it) ---
    //   Escapes: at 10 a.m. each goat in a pen that isn't all deer fence and gates (and isn't shut in) has a 1 in 15 chance to hop out. It wanders just outside the
    //   pen, nibbling the nearest garden crop within 25 m each hour (half a deer's bite), until you walk up and press E to lead it home, or it comes home itself at 7 p.m.
    //   Coyotes: at 9 p.m. each shed with goats has a 1 in 6 chance of a coyote that night, coming at some hour from 10 p.m. to 4 a.m. A shut shed door or a pen of
    //   deer fence keeps it out; otherwise it takes a kid if there is one, else 1 time in 3 a young goat or a doe. R at the shed shuts or opens the door.
    //   Hooves: they need trimming every 60 days; past 90 days a goat goes lame and gives a third less milk. Put her on the Milk Stand and, with Hoof Trimmers in the
    //   pack, hold click with bare hands (8 strokes). A trim is possible from 30 days.

    public const int EscapeHour = 10;
    public const float EscapeChancePerDay = 1f / 15f;
    public const int ComeHomeHour = 19;
    public const float EscapeReachMetres = 25f;
    public const float EscapeBitePerHour = FenceRules.DeerBite / 2f;
    public const int CoyoteRollHour = 21, CoyoteEarliest = 22, CoyoteLatest = 28;
    public const float CoyoteChancePerNight = 1f / 6f;
    public const float CoyoteTakesGrown = 1f / 3f;
    public const int DoorShutFlag = 1, GoatProofFlag = 2;

    public const float HoofDueDays = 60f, HoofLameDays = 90f, HoofTrimFromDays = 30f;
    public const float LameMilk = 2f / 3f;
    public const int TrimStrokes = 8;
    public const float TrimStrokeSeconds = 0.5f;
    public const string TrimmersId = "hoof_trimmers";
    public const long TrimmersCents = 1800;    // $18

    // Whether a goat may hop out this morning (pure): a pen there, not goat-proof, the door open, and the goat not on the stand or already out.
    public static bool MayEscape(bool pen, bool goatProof, bool doorShut, bool onStand, bool escaped) => pen && !goatProof && !doorShut && !onStand && !escaped;

    // Whether tonight's coyote gets in (pure).
    public static bool CoyoteGetsIn(bool doorShut, bool goatProof) => !doorShut && !goatProof;

    public static bool HoovesDue(float hoofDays) => hoofDays >= HoofDueDays;
    public static bool Lame(float hoofDays) => hoofDays >= HoofLameDays;
    public static bool MayTrim(float hoofDays) => hoofDays >= HoofTrimFromDays;

    public static string HoofWords(float hoofDays) => Lame(hoofDays) ? "lame: hooves overgrown" : HoovesDue(hoofDays) ? "hooves need trimming" : null;
    public static string Escaped(string goat) => $"A {goat.ToLowerInvariant()} has hopped the fence and is loose! Walk up and press E to lead it home. Deer fence keeps goats in.";
    public const string CameHome = "Your loose goat wandered home at dusk.";
    public const string LedHome = "You lead the goat back to the shed.";
    public static string CoyoteTook(string goat) => $"A coyote took a {goat.ToLowerInvariant()} in the night. Shut the shed door at dusk, or fence the pen with deer fence.";
    public static string NibblingBanner(string crop) => $"A loose goat is eating your {crop}!";
    public static string FreeRangeNibbling(string crop) => $"The goats are eating your {crop}!";
    public const string BrowsingBanner = "The goats are browsing your young trees. Deer fence keeps them out.";
    public static string TrimAim(float strokes) => $"Trim her hooves  (hold click)   {Math.Min(100, (int)Math.Round(strokes / TrimStrokes * 100f))}%";
    public const string Trimmed = "Hooves trimmed: she's sound again for about two months.";
    public static string DoorWords(bool shut) => shut ? "Door shut" : "Door open";

    // --- Words ---

    public const string ShedName = "Goat Shed";
    public const string SiteName = "Goat Shed Site";
    public const string BuiltMessage = "Goat Shed built. Fence a pen around it, put Hay in the rack and water in the trough (R), then order goats on the phone or from the shed (E).";
    public const string NoShed = "Build a Goat Shed first (Build tab, Farming and Livestock).";
    public const string GoatsFirst = "Sell the goats first: the shed isn't empty.";
    public const string Prompt = "Open the goat shed  (goats, hay, water, pen)";

    public static string PenWords(float areaM2, float grassKg) =>
        !IsPen(areaM2) ? "No pen: fence a ring around the shed" : $"Pen {areaM2:0} m², grass {grassKg:0} kg";

    public static string Header(int goats, float hayKg, int waterL, float areaM2, float grassKg, float neglectHours, bool doorShut = false, int loose = 0) =>
        $"{ShedName}: {goats}/{Capacity} goats  Hay {hayKg:0} kg  Water {waterL}/{TroughCapL} L  {PenWords(areaM2, grassKg)}  {DoorWords(doorShut)}" +
        (loose > 0 ? $"  - {loose} loose!" : "") +
        (neglectHours >= HungryHours ? "  - the goats are hungry or thirsty" : "");

    public static string SecondaryPrompt(int balesCarried, float hayKg, int litresCarried, int waterL)
    {
        if (balesCarried > 0 && hayKg + BaleKg <= RackCapKg + 0.01f)
            return "Put a bale of Hay in the rack";
        if (litresCarried > 0 && waterL < TroughCapL)
            return $"Fill the trough  ({Math.Min(litresCarried, TroughCapL - waterL)} L)";
        return null; // nothing to pour: R shuts or opens the door (L2d)
    }

    public static string DoorPrompt(bool shut) => shut ? "Open the shed door" : "Shut the shed door  (keeps coyotes out at night)";

    public static string OrderWords(int does, int bucks)
    {
        var parts = new List<string>();
        if (does > 0) parts.Add(does == 1 ? "1 doe" : $"{does} does");
        if (bucks > 0) parts.Add(bucks == 1 ? "1 buck" : $"{bucks} bucks");
        return string.Join(" and ", parts);
    }

    public static string Ordered(int does, int bucks) => $"Ordered {OrderWords(does, bucks)} - delivered to the goat shed tomorrow at {ArriveHour} a.m.";
    public static string Arrived(int does, int bucks) => $"Your goats have arrived: {OrderWords(does, bucks)} at the goat shed.";
    public static string Died(bool buck) => (buck ? "A buck" : "A doe") + " has died of neglect. Keep Hay in the rack and water in the trough.";
    public const string Refunded = "The goats you ordered had no shed to go to; the seller refunded you.";

    public static string SiteHelp() =>
        $"a three-sided shed with a hay rack and a water trough, for up to {Capacity} goats. Mark the site out (free; turn it with the wheel so the open side faces where you like), deliver {SiteLumber} Lumber, {SiteLogs} Logs and {SiteNails} Box of Nails in any order with R over as many trips as it takes, then equip the Hammer and hold click until it is built. Ring it with fence for a pen: the goats graze the grass inside.";

    public static readonly string ShedHelp = $"holds up to {Capacity} goats. Ring it with a fence for their pen: they graze its grass from spring to fall and eat Hay from the rack in winter or when the pen is bare. E opens the shed screen: the goats, the hay, the water and the pen, and buttons to order goats and sell one. R puts a carried bale of Hay in the rack, or water in the trough. R with the Hammer takes it down for half its materials, once it is empty of goats.";
}
