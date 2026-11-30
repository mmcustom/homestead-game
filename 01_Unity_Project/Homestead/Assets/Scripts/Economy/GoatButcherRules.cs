using System;
using System.Collections.Generic;

// Slice L2e (Mike, 2026-11-29: any goat; like a deer, smaller; its own Goat Hide for the Hide Frame that tans into Goat Leather; keep all kids): butchering a goat at
// a Gambrel on the Processing Station. Every number and word here; ProcessingStation (World) does the work.
//   The Gambrel: a steel spreader bar on a tall post, bought at the Trading Post ($25) and fitted to the Processing Station with R.
//   1. The shed screen's "To the Gambrel" sends the chosen goat to the station. She waits there, tied; E leads her back to the shed.
//   2. Dispatch: the Knife, held click (2 strokes). One quiet line marks it, and she is hung on the gambrel.
//   3. Skin and dress: the Knife, held click (16 strokes for a grown goat, 8 for a kid). It gives, like a deer's field dressing but smaller:
//        grown doe 5 Goat Meat, grown buck 6, young goat 3, kid 2; a Goat Hide; Sinew (not from a kid); Soup Bones (2, a kid 1);
//        Blood and Offal (2, a kid 1); and a kid's stomach gives 2 Rennet for cheese.
//   Then: Goat Meat cooks, salts, dries and smokes like venison. A Goat Hide salts with 1 Salt; on the Hide Frame it scrapes (14 strokes) and dries into Goat
//   Rawhide, which the Tanning Vat tans into Goat Leather (the same bark and water as a deer's).
//   Kids are all kept now (no more selling the ones with no room): the shed can be crowded past its 8, and you sell or butcher to bring it down.
public static class GoatButcherRules
{
    public const string GambrelId = "gambrel";
    public const string MeatId = "goat_meat";
    public const string CookedId = "cooked_goat";
    public const string HideId = "goat_hide";
    public const string SinewId = "sinew";
    public const string BonesId = ProcessingRules.SoupBonesId;
    public const string OffalId = ProcessingRules.OffalId;
    public const string RennetId = DairyRules.RennetId;

    public const int GambrelFlag = 2;            // the station's cropFlags bit (the Drum Plucker is 1)
    public const long GambrelCents = 2500;       // $25
    public const float GambrelKg = 3f;

    // Markers on the station's jobItem: the goat tied at the station (jobCount her id), then hung (jobCount her kind, digProgress her age in days).
    public const string WaitingMarker = "goat_waiting";
    public const string HungMarker = "goat_hung";

    public static bool IsGoatMarker(string marker) => marker == WaitingMarker || marker == HungMarker;

    public const int DispatchStrokes = 2;
    public const int DressStrokes = 16;
    public const int KidDressStrokes = 8;

    public static int DressStrokesFor(float ageDays) => GoatRules.IsKid(ageDays) ? KidDressStrokes : DressStrokes;

    // Her kind, kept on the station once she is hung: 1 a buck, 0 a doe.
    public static int KindCode(bool buck) => buck ? 1 : 0;
    public static bool BuckOf(int code) => code == 1;

    public static int MeatFor(bool buck, float ageDays) =>
        GoatRules.IsKid(ageDays) ? 2 : !GoatRules.IsGrown(ageDays) ? 3 : buck ? 6 : 5;

    // Everything one goat gives, in the order it goes into the pack.
    public static List<(string item, int count)> Yield(bool buck, float ageDays)
    {
        bool kid = GoatRules.IsKid(ageDays);
        var list = new List<(string, int)> { (MeatId, MeatFor(buck, ageDays)), (HideId, 1) };
        if (!kid)
            list.Add((SinewId, 1));
        list.Add((BonesId, kid ? 1 : 2));
        list.Add((OffalId, kid ? 1 : 2));
        if (kid)
            list.Add((RennetId, 2));
        return list;
    }

    // --- Prices (cents) ---

    public const long MeatCents = 300;         // what the Trading Post pays for Goat Meat, as venison
    public const long CookedCents = 400;       // and cooked, as cooked venison (DryingRules counts strips and salt pieces from this)

    // --- Words ---

    public const string GambrelName = "Gambrel";

    static string Name(bool buck, float ageDays) => GoatRules.GoatName(buck, ageDays).ToLowerInvariant();

    public static string Thanks(bool buck) => buck ? "You thank the buck for his life." : "You thank the goat for her life.";

    public static string Header(string marker, bool buck, float ageDays, float strokes)
    {
        if (marker == WaitingMarker)
            return $"{ProcessingRules.StationName}: a {Name(buck, ageDays)} tied by the gambrel";
        return $"{ProcessingRules.StationName}: a {Name(buck, ageDays)} on the gambrel, dressed {Percent(strokes, DressStrokesFor(ageDays))}%";
    }

    public static string Prompt(string marker) =>
        marker == WaitingMarker ? "Lead the goat back to the shed" : "Equip the Knife and hold click to skin and dress it";

    public static string WaitingAimHint => "Equip the Knife and hold click to dispatch the goat; E leads her back";

    public static int Percent(float strokes, int needed) => ProcessingRules.Percent(strokes, needed);

    public static string DispatchAim(float strokes) => $"Dispatch the goat (hold click): {Percent(strokes, DispatchStrokes)}%";
    public static string DressAim(float strokes, float ageDays) => $"Skin and dress the goat (hold click): {Percent(strokes, DressStrokesFor(ageDays))}%";

    public static string Dressed(bool buck, float ageDays)
    {
        bool kid = GoatRules.IsKid(ageDays);
        int meat = MeatFor(buck, ageDays);
        return $"Dressed: {meat} Goat Meat, a Goat Hide, " + (kid ? "Soup Bones, Blood and Offal, and 2 Rennet from the kid's stomach." : "Sinew, Soup Bones, and Blood and Offal for the compost.") + " Nothing wasted.";
    }

    public const string Hung = "She is hung on the gambrel. Keep the Knife in hand and hold click to skin and dress her.";
    public const string NoGambrel = "The Processing Station needs a Gambrel to hang a goat: buy one at the Trading Post and fit it with R.";
    public const string NoStation = "Build a Processing Station and fit a Gambrel first (Build tab, Farming and Livestock).";
    public const string StationBusy = "The Processing Station is busy: finish what is on it first.";
    public const string GambrelFitted = "Fitted the Gambrel: the station can take a goat now.";
    public const string LedBack = "You lead the goat back to the shed.";
    public const string NotWhileLoose = "That goat is loose: lead it home first.";
    public const string NotWhileOnStand = "That goat is on the Milk Stand: send her back first.";
    public static string Sent(bool buck, float ageDays) => $"The {Name(buck, ageDays)} is tied by the gambrel at the Processing Station.";

    // The shed screen's line when the shed holds more than its 8.
    public static string Crowded(int goats) => $"{goats} goats in a shed for {GoatRules.Capacity}: crowded. Sell or butcher some.";

    public const string Help = " Fit a Gambrel (Trading Post) with R and a goat sent from the shed screen can be dispatched, hung, skinned and dressed here with the Knife.";
}
