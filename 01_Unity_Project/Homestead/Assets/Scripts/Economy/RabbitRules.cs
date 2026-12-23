using System;
using System.Collections.Generic;

// Slice L3 (Mike, 2026-12-01; Farming_and_Livestock.md "Rabbits (L3)"): keeping rabbits. Every number and every word the Rabbitry, the rabbits and the rabbitry
// screen use, with no Unity in it so the tests can read it directly. Rabbitry (World) and LivestockManager (Managers) do the work.
//   The Rabbitry is a small shed with a wall of 8 wire cages, a hay rack, a pellet feeder, a box for greens and water crocks. A staged site from materials
//   (Lumber, Logs, Wire Mesh and a Box of Nails), finished with the Hammer.
//   Feeding: Hay (the goats' bale), Rabbit Pellets (a bag from the Trading Post), garden greens and Tall Grass put in by hand, and grass in a fenced run: the
//   closed ring of fence the rabbitry's door opens into, as the goats' pen. They graze it by day with the door open.
//   Breeding is the player's: choose a grown doe on the screen and put her in with the buck. All year round, slower in deep winter (smaller litters, fewer take).
//   A doe kindles 31 days later, 4 to 8 kits (2 to 5 in winter), which nurse in her cage for 6 weeks. Kits grow to fryers, grown at 5 months.
//   Troubles: foxes and raccoons at night at an open door; summer heat on rabbits out in the run, or with no water; sickness and injury through the Vet.
//   Droppings gather in the tray under the cages: the Shovel takes them out as Rabbit Manure, straight onto a garden bed as Fertilizer. A full tray sickens them.
//   Butchering (L3c): at the Processing Station with the Knife, like a bird but hung and skinned: a Whole Rabbit, Small Furs, Giblets, Soup Bones and Blood and Offal.
// The numbers are Claude's first pass (not confirmed), from real rabbit keeping scaled a little for play (Rabbits.md: rabbits are the fast-breeding volume animal).
public static class RabbitRules
{
    public const string HayId = GoatRules.HayId;
    public const string PelletsId = "rabbit_pellets";
    public const string ManureId = "rabbit_manure";
    public const string LumberId = "lumber";
    public const string LogsId = "logs";
    public const string MeshId = "wire_mesh";
    public const string NailsId = "nails_box";
    public const string TallGrassId = "tall_grass";

    // --- The rabbitry ---

    public const int Capacity = 8;                     // cages; a doe's unweaned kits share hers
    public const float BaleKg = GoatRules.BaleKg;
    public const float RackCapKg = 2 * BaleKg;         // two bales, so a bale tops up a half-empty rack
    public const float BagKg = 25f;
    public const float FeederCapKg = 2 * BagKg;        // two bags, like the chicken feeder
    public const long PelletsCents = 1400;             // $14 a 25 kg bag
    public const float GreensCapKg = 10f;
    public const int WaterCapL = 20;

    public const int SiteLumber = 8;
    public const int SiteLogs = 2;
    public const int SiteMesh = 2;
    public const int SiteNails = 1;
    public const int BuildBlows = 30;

    // The footprint: a 2.4 m wide, 1.6 m deep shed, its door to the front (local +Z).
    public const float ShedWidth = 2.4f, ShedDepth = 1.6f, ShedHeight = 2.5f; // 2.5 m: walk-in, the front beam clears 2.05 m (Mike, 2026-12-02)
    public const float ReachMetres = 1.5f;

    // The greens they take from the pack, by the item's weight in kg.
    public static readonly string[] GreensIds = { TallGrassId, "lettuce", "kale", "carrot" };
    public static bool IsGreens(string itemId) => Array.IndexOf(GreensIds, itemId) >= 0;

    public static float GreensKg(string itemId)
    {
        switch (itemId)
        {
            case "lettuce": return 0.25f;
            case "kale": return 0.3f;
            case "carrot": return 0.1f;
            case TallGrassId: return 0.1f;
            default: return 0f;
        }
    }

    // --- The rabbits ---

    public const int StarterDoes = 2;
    public const int StarterBucks = 1;
    public const long DoeCents = 3500;                 // $35
    public const long BuckCents = 3000;                // $30
    public const long StarterTrioCents = 9000;         // $90, a little under the three bought one by one
    public const int ArriveHour = 9;

    public const float StartAgeDays = 180f;            // a bought rabbit is a grown six-month-old
    public const float WeanDays = 42f;                 // kits nurse in their mother's cage for 6 weeks
    public const float GrownAgeDays = 150f;            // grown (and ready to breed) at 5 months
    public const float FreeDoeDays = 28f;              // she can be bred again once her youngest kits are 4 weeks old

    public static bool IsKit(float ageDays) => ageDays < WeanDays;
    public static bool IsGrown(float ageDays) => ageDays >= GrownAgeDays;

    public static string RabbitName(bool buck, float ageDays) => IsKit(ageDays) ? "Kit" : IsGrown(ageDays) ? (buck ? "Buck" : "Doe") : (buck ? "Young buck" : "Young doe");

    public static string AgeWords(float ageDays) => ChickenRules.AgeWords(ageDays);

    // Whether an order fits: weaned rabbits in the rabbitry and on their way, plus this order, within its cages.
    public static bool Fits(int weaned, int onTheWay, int ordering) => weaned + onTheWay + ordering <= Capacity;

    // What the Trading Post pays for one sold from the screen (pure): grown, half what one costs; a young rabbit as breeding stock; never an unweaned kit.
    public const long YoungCents = 1000;               // $10
    public static long SellCents(bool buck, float ageDays) => IsKit(ageDays) ? 0 : IsGrown(ageDays) ? (buck ? BuckCents : DoeCents) / 2 : YoungCents;

    // --- Food and water ---
    //   Forage a day (kg, as fresh as hay; grass, greens, pellets and hay all count alike): a grown rabbit 0.2, a young one 0.12, a doe nursing a litter 0.45.
    //   Water a day (L): 0.5, 0.3, and 1 for a nursing doe. Kits on their mother take nothing of their own.

    public const float FeedGrownKg = 0.2f, FeedYoungKg = 0.12f, FeedNursingKg = 0.45f;
    public const float WaterGrownL = 0.5f, WaterYoungL = 0.3f, WaterNursingL = 1f;

    public static float FeedKgPerDay(float ageDays, bool nursing) => IsKit(ageDays) ? 0f : nursing ? FeedNursingKg : IsGrown(ageDays) ? FeedGrownKg : FeedYoungKg;
    public static float WaterLPerDay(float ageDays, bool nursing) => IsKit(ageDays) ? 0f : nursing ? WaterNursingL : IsGrown(ageDays) ? WaterGrownL : WaterYoungL;

    // The run: the goats' pen rules (GoatRules), for small animals: a ring of at least 4 m² counts.
    public const float MinRunM2 = 4f;
    public const int GrazeFromHour = 7, GrazeToHour = 19;
    public static bool IsRun(float areaM2) => areaM2 >= MinRunM2;
    public static bool Grazing(int hourOfDay, bool doorShut, float runM2) => !doorShut && IsRun(runM2) && hourOfDay >= GrazeFromHour && hourOfDay < GrazeToHour;

    public static float GrassAfter(float grassKg, float areaM2, int season, float hours) =>
        !IsRun(areaM2) ? 0f : Math.Min(areaM2 * GoatRules.GrassCapKgPerM2, grassKg + areaM2 * GoatRules.GrowKgPerM2Day(season) * hours / 24f);

    // The rabbits a run keeps in grass through a season (pure): each grown rabbit eating half its day there (the other half in the cage at night).
    public static int RabbitsARunFeeds(float areaM2, int season) =>
        !IsRun(areaM2) ? 0 : (int)Math.Floor(areaM2 * GoatRules.GrowKgPerM2Day(season) / (FeedGrownKg / 2f));

    // An hour's eating (pure): grass first when they are out, then greens, pellets and hay. Returns whether they got all they needed.
    public static bool Eat(float needKg, bool grazing, ref float grassKg, ref float greensKg, ref float pelletsKg, ref float hayKg)
    {
        float rest = needKg;
        if (grazing)
            rest = Take(rest, ref grassKg);
        rest = Take(rest, ref greensKg);
        rest = Take(rest, ref pelletsKg);
        rest = Take(rest, ref hayKg);
        return rest <= 0.0001f;
    }

    static float Take(float need, ref float store)
    {
        float took = Math.Min(need, Math.Max(0f, store));
        store -= took;
        return need - took;
    }

    // --- Neglect (as the goats', faster: a small animal goes down quicker) ---

    public const float HungryHours = 24f;
    public const float SickenHours = 48f;
    public const float SickPerHour = 1f / 72f;
    public const float MendPerHour = 1f / 48f;
    public const float SickBelow = 0.999f;

    public static float NeglectAfter(float hours, bool fed, bool watered, float step) => fed && watered ? 0f : hours + step;

    public static float HealthAfter(float health, float neglectHours, float step) =>
        neglectHours >= SickenHours ? Math.Max(0f, health - SickPerHour * step) : Math.Min(1f, health + MendPerHour * step);

    public static string Condition(float health, float neglectHours) => GoatRules.Condition(health, neglectHours);

    // --- Breeding (the player's choice) ---
    //   Choose a grown, healthy doe that is not carrying and whose youngest kits are at least 4 weeks old, and put her in with a grown, healthy buck. Most of the
    //   time she takes; in deep winter (December to February) only half the time, and once a day at most. 31 days later she kindles in a nest box in her cage.

    public const float GestationDays = 31f;
    public const float TakeChance = 0.85f, WinterTakeChance = 0.5f;

    // Deep winter (MonthOfYear: 0 March .. 11 February): December, January and February.
    public static bool DeepWinter(int monthOfYear) => monthOfYear >= 9;

    public static float TakeChanceIn(int monthOfYear) => DeepWinter(monthOfYear) ? WinterTakeChance : TakeChance;

    // Why she can't be bred now, or null when she can (pure).
    public static string BreedRefusal(bool buck, float ageDays, float health, float neglectHours, float pregnantDays, float youngestKitDays, bool grownBuckHere, int lastTriedDay, int today)
    {
        if (buck) return "Choose a doe to breed.";
        if (!IsGrown(ageDays)) return "She's too young: does are bred from 5 months.";
        if (pregnantDays > 0f) return "She's already carrying a litter.";
        if (youngestKitDays >= 0f && youngestKitDays < FreeDoeDays) return "Her kits are too young: wait until they are 4 weeks old.";
        if (health < SickBelow || neglectHours >= HungryHours) return "She isn't well enough: feed, water and mend her first.";
        if (!grownBuckHere) return "There's no grown, healthy buck in the rabbitry.";
        if (lastTriedDay == today) return "She was put with the buck today already: try again tomorrow.";
        return null;
    }

    // The kits from a roll in 0..1: 4 to 8, or 2 to 5 in deep winter.
    public static int LitterSize(float roll, bool deepWinter)
    {
        roll = Math.Max(0f, Math.Min(0.9999f, roll));
        return deepWinter ? 2 + (int)(roll * 4f) : 4 + (int)(roll * 5f);
    }

    public static string Bred(bool took) => took ? $"She took: kits are due in about {(int)GestationDays} days." : "She wouldn't stand for the buck. Try again tomorrow.";
    public static string Kindled(int kits) => $"A doe has kindled: {kits} kits in her nest box. They nurse with her for 6 weeks.";
    public static string DueWords(float pregnantDays) => $"kits due in {Math.Max(1, (int)Math.Ceiling(GestationDays - pregnantDays))} d";
    public static string NursingWords(int kits) => kits == 1 ? "nursing 1 kit" : $"nursing {kits} kits";

    // --- Droppings ---
    //   Every weaned rabbit drops about 0.15 kg a day into the tray under its cage. The tray holds 40 kg; the Shovel takes it out 5 kg at a time as Rabbit
    //   Manure, cold manure that goes straight onto a garden bed as Fertilizer. A full tray makes sickness twice as likely.

    public const float ManureKgPerRabbitDay = 0.15f;
    public const float TrayCapKg = 40f;
    public const float ManureLoadKg = 5f;
    public const float FullTraySickFactor = 2f;
    public const long ManureCents = 50;                 // as Fertilizer

    public static float ManureAfter(float trayKg, int weaned, float hours) => Math.Min(TrayCapKg, Math.Max(0f, trayKg) + weaned * ManureKgPerRabbitDay * hours / 24f);
    public static int Loads(float trayKg) => (int)Math.Floor((trayKg + 0.0001f) / ManureLoadKg);
    public static bool TrayFull(float trayKg) => trayKg >= TrayCapKg - 0.01f;

    // --- Night raiders (foxes and raccoons) ---
    //   Rolled at 9 p.m.: 1 night in 6 something comes, at some hour from 10 p.m. to 4 a.m. A shut door keeps it out; otherwise it takes a kit if there are any,
    //   else a young rabbit, else 1 time in 3 a grown one; and a third of the time it only hurts one (the Vet's injury).

    public const int RaiderRollHour = 21, RaiderEarliest = 22, RaiderLatest = 28;
    public const float RaiderChancePerNight = 1f / 6f;
    public const float RaiderTakesGrown = 1f / 3f;
    public const int DoorShutFlag = 1;

    public static string Raider(float roll) => roll < 0.5f ? "fox" : "raccoon";
    public static string RaiderTook(string by, string rabbit) => $"A {by} got into the rabbitry in the night and took a {rabbit.ToLowerInvariant()}. Shut the rabbitry door at dusk (R).";

    // --- Heat ---
    //   Rabbits suffer in heat. From 30 °C, each hour a rabbit out in the sunny run, or in a rabbitry with no water, may be struck down (sick): 1 in 30 an hour.
    //   Shut in the shade of the rabbitry with water, only 1 in 400.

    public const float HeatC = 30f;
    public const float HeatChanceExposed = 1f / 30f;
    public const float HeatChanceSheltered = 1f / 400f;

    public static float HeatChance(float tempC, bool outInRun, bool water) =>
        tempC < HeatC ? 0f : outInRun || !water ? HeatChanceExposed : HeatChanceSheltered;

    public const string HotWarning = "It's hot: rabbits out in the run or without water may suffer heatstroke. Shut them in the shade of the rabbitry with water.";
    public static string Heatstroke(string rabbit) => $"A {rabbit.ToLowerInvariant()} is down with heatstroke! Treat it (Livestock Medicine) or call the Vet.";

    // --- Health and the Vet (as a bird's: VetRules) ---

    public const float SickChancePerDay = 1f / 700f;
    public const float CheckOverdueFactor = 2f;

    public static float SickChance(float checkDays, bool trayFull) =>
        SickChancePerDay * (VetRules.Overdue(checkDays, VetRules.CheckDays) ? CheckOverdueFactor : 1f) * (trayFull ? FullTraySickFactor : 1f);

    public static string FellIll(string rabbit) => $"A {rabbit.ToLowerInvariant()} is sick. Treat it from the rabbitry screen (Livestock Medicine) or call the Vet.";
    public static string Died(bool buck) => (buck ? "A buck rabbit" : "A doe rabbit") + " has died of neglect. Keep food and water in the rabbitry.";
    public static string Orphaned(int kits) => kits == 1 ? "A kit too young to wean died without its mother." : $"{kits} kits too young to wean died without their mother.";
    public const float OrphanDays = 21f;               // kits younger than this die without their mother; older ones wean early

    // --- Words ---

    public const string ShedName = "Rabbitry";
    public const string SiteName = "Rabbitry Site";
    public const string BuiltMessage = "Rabbitry built. Put Hay, Rabbit Pellets or greens in it and water in the crocks (R), fence a run at its door if you like, then order rabbits on the phone or from the rabbitry (E).";
    public const string NoShed = "Build a Rabbitry first (Build tab, Farming and Livestock).";
    public const string RabbitsFirst = "Sell the rabbits first: the rabbitry isn't empty.";
    public const string Prompt = "Open the rabbitry  (rabbits, feed, water, run)";

    public static string RunWords(float areaM2, float grassKg) => !IsRun(areaM2) ? "No run" : $"Run {areaM2:0} m², grass {grassKg:0.0} kg";
    public static string DoorWords(bool shut) => shut ? "Door shut" : "Door open";

    public static string Header(int rabbits, int kits, float hayKg, float pelletsKg, float greensKg, int waterL, float areaM2, float grassKg, float neglectHours, bool doorShut) =>
        $"{ShedName}: {rabbits}/{Capacity} rabbits" + (kits > 0 ? $" and {kits} kits" : "") + $"  Hay {hayKg:0} kg  Pellets {pelletsKg:0} kg  Greens {greensKg:0.0} kg  Water {waterL}/{WaterCapL} L  {RunWords(areaM2, grassKg)}  {DoorWords(doorShut)}" +
        (neglectHours >= HungryHours ? "  - the rabbits are hungry or thirsty" : "");

    // What R does, in order: Hay, a bag of Pellets, greens, water; else null (the door).
    public static string SecondaryPrompt(int balesCarried, float hayKg, int bagsCarried, float pelletsKg, float greensCarriedKg, float greensKg, int litresCarried, int waterL)
    {
        if (balesCarried > 0 && hayKg + BaleKg <= RackCapKg + 0.01f)
            return "Put a bale of Hay in the rack";
        if (bagsCarried > 0 && pelletsKg + BagKg <= FeederCapKg + 0.01f)
            return "Pour a bag of Rabbit Pellets in the feeder";
        if (greensCarriedKg > 0.01f && greensKg < GreensCapKg - 0.05f)
            return "Put greens in the box";
        if (litresCarried > 0 && waterL < WaterCapL)
            return $"Fill the water crocks  ({Math.Min(litresCarried, WaterCapL - waterL)} L)";
        return null;
    }

    public static string DoorPrompt(bool shut) => shut ? "Open the rabbitry door" : "Shut the rabbitry door  (keeps foxes and raccoons out at night)";
    public static string ShovelPrompt(float trayKg) => Loads(trayKg) > 0 ? $"Muck out the droppings  ({Loads(trayKg)} Rabbit Manure)" : "The droppings tray is nearly empty";

    public static string OrderWords(int does, int bucks)
    {
        var parts = new List<string>();
        if (does > 0) parts.Add(does == 1 ? "1 doe" : $"{does} does");
        if (bucks > 0) parts.Add(bucks == 1 ? "1 buck" : $"{bucks} bucks");
        return string.Join(" and ", parts);
    }

    public static string Ordered(int does, int bucks) => $"Ordered {OrderWords(does, bucks)} - delivered to the rabbitry tomorrow at {ArriveHour} a.m.";
    public static string Arrived(int does, int bucks) => $"Your rabbits have arrived: {OrderWords(does, bucks)} at the rabbitry.";
    public const string Refunded = "The rabbits you ordered had no rabbitry to go to; the seller refunded you.";

    public static string Crowded(int rabbits) => $"{rabbits} rabbits in {Capacity} cages: crowded. Sell or butcher some.";

    public static string SiteHelp() =>
        $"a small shed with a wall of {Capacity} wire cages, a hay rack, a pellet feeder, a box for greens and water crocks. Mark the site out (free; turn it with the wheel so the door faces where you like), deliver {SiteLumber} Lumber, {SiteLogs} Logs, {SiteMesh} Wire Mesh and {SiteNails} Box of Nails in any order with R, then equip the Hammer and hold click until it is built. Fence a ring at its door for a run: the rabbits graze it by day.";

    public static readonly string ShedHelp = $"holds {Capacity} rabbits in cages; a doe's kits share hers until they are weaned. E opens the rabbitry screen: every rabbit, the food and water, breeding, selling and butchering. R puts in Hay, a bag of Rabbit Pellets, greens (Tall Grass, Lettuce, Kale, Carrots) or water, else shuts or opens the door. With the Shovel, R mucks out the droppings as Rabbit Manure. R with the Hammer takes it down for half its materials, once it is empty.";
}

// Slice L3c: butchering a rabbit at the Processing Station (Mike, 2026-12-01: "like the chicken"; the pelt is Small Furs). Every number and word; ProcessingStation
// does the work. The rabbitry screen sends a weaned rabbit to a free station; there the Knife dispatches it (2 strokes), and it is hung by a hind leg to be
// skinned and dressed (6 strokes, 8 for a grown rabbit). It gives a Whole Rabbit, Small Furs (the pelt, for salting, the Hide Frame and on to Tanned Furs for
// a Fur Hat or Fur Mittens), Giblets (from a grown rabbit), Soup Bones and Blood and Offal. A Whole Rabbit roasts at a fire into a Roast Rabbit.
public static class RabbitButcherRules
{
    public const string WholeId = "whole_rabbit";
    public const string RoastId = "roast_rabbit";
    public const string FursId = "small_furs";
    public const string GibletsId = ProcessingRules.GibletsId;
    public const string BonesId = ProcessingRules.SoupBonesId;
    public const string OffalId = ProcessingRules.OffalId;

    public const string LiveMarker = "rabbit_live";
    public const string HungMarker = "rabbit_hung";
    public static bool IsRabbitMarker(string marker) => marker == LiveMarker || marker == HungMarker;

    public const int DispatchStrokes = 2;
    public const int DressStrokes = 6;
    public const int GrownDressStrokes = 8;
    public static int DressStrokesFor(float ageDays) => RabbitRules.IsGrown(ageDays) ? GrownDressStrokes : DressStrokes;

    public const long WholeCents = 600;     // what the Trading Post pays for a dressed rabbit
    public const long RoastCents = 900;

    public static List<(string item, int count)> Yield(float ageDays)
    {
        var list = new List<(string, int)> { (WholeId, 1), (FursId, 1) };
        if (RabbitRules.IsGrown(ageDays))
            list.Add((GibletsId, 1));
        list.Add((BonesId, 1));
        list.Add((OffalId, 1));
        return list;
    }

    public static string Thanks(bool buck) => buck ? "You thank the buck for his life." : "You thank the rabbit for her life.";

    public static string Header(string marker, float ageDays, float strokes) =>
        marker == LiveMarker ? $"{ProcessingRules.StationName}: a rabbit to dispatch"
                             : $"{ProcessingRules.StationName}: a rabbit hung to skin, dressed {ProcessingRules.Percent(strokes, DressStrokesFor(ageDays))}%";

    public static string Prompt(string marker) => marker == LiveMarker ? "Equip the Knife and hold click to dispatch the rabbit" : "Equip the Knife and hold click to skin and dress it";
    public static string DispatchAim(float strokes) => $"Dispatch the rabbit (hold click): {ProcessingRules.Percent(strokes, DispatchStrokes)}%";
    public static string DressAim(float strokes, float ageDays) => $"Skin and dress the rabbit (hold click): {ProcessingRules.Percent(strokes, DressStrokesFor(ageDays))}%";
    public const string Hung = "It's hung by a hind leg. Keep the Knife in hand and hold click to skin and dress it.";

    public static string Dressed(float ageDays) =>
        "Dressed: a Whole Rabbit, its pelt (Small Furs), " + (RabbitRules.IsGrown(ageDays) ? "Giblets, " : "") + "Soup Bones, and Blood and Offal for the compost. Nothing wasted.";

    public const string NotAKit = "Kits stay with their mother until they are weaned at 6 weeks.";
    public const string NursingDoe = "She's nursing young kits: wait until they are 4 weeks old.";
    public static string Sent(bool buck, float ageDays) => $"The {RabbitRules.RabbitName(buck, ageDays).ToLowerInvariant()} is at the Processing Station.";
}
