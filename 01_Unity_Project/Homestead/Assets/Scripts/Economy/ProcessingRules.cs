using System;

// Slice L1d (Mike, 2026-11-28 and 2026-11-29; Farming_and_Livestock.md "Butchering: hands-on, and nothing wasted"): taking a bird from the flock, by hand, step by
// step, and using all of it. "Show respect for the animal giving its life to sustain mine." Every number and word here; ProcessingStation (World) does the work.
//   The Processing Station (Build tab, Farming and Livestock; 4 Lumber and a Box of Nails, with the Hammer): a killing cone, a scald pot over its own little
//   fire, and a plucking table. R loads it with Firewood and water, or fits a Drum Plucker.
//   1. The coop screen sends a chosen bird to the station's cone.
//   2. Dispatch: the Knife, held click (a few strokes). One quiet line marks it, and the Journal counts the bird taken.
//   3. Scald: press E at the station. It takes 1 Firewood and 1 L of the pot's water (the pot needs at least 8 L).
//   4. Pluck: bare hands, held click (12 strokes; 3 with the Drum Plucker fitted). It gives Feathers and a Plucked Chicken.
//   5. Dress: carry the Plucked Chicken to a Countertop or the Slop Sink and work it with the Knife, held click. It gives a Whole Chicken, Giblets,
//      Soup Bones (feet, back and neck) and Blood and Offal.
//   Then: a Whole Chicken roasts at a fire; Giblets cook to Cooked Chicken; Soup Bones simmer with 1 L of water in the Cooking Pot to Chicken Broth, leaving
//   Cooked Bones, three of which grind to Fertilizer; Blood and Offal go in the Compost Bin as three Rot each; twenty Feathers sew into a Feather Pillow.
public static class ProcessingRules
{
    public const string PluckedId = "plucked_chicken";
    public const string WholeId = "whole_chicken";
    public const string RoastId = "roast_chicken";
    public const string GibletsId = "giblets";
    public const string CookedGibletsId = "cooked_chicken";   // giblets cook to the Cooked Chicken already in the game
    public const string SoupBonesId = "soup_bones";
    public const string BrothId = "chicken_broth";
    public const string CookedBonesId = "cooked_bones";
    public const string OffalId = "chicken_offal";
    public const string FeathersId = "feathers";
    public const string PillowId = "feather_pillow";
    public const string PluckerId = "drum_plucker";
    public const string FirewoodId = "firewood";
    public const string FertilizerId = CompostRules.FertilizerId;

    // --- The station ---

    public const int StationLumber = 4;
    public const int StationNails = 1;
    public const int PotCapL = 20;
    public const int ScaldMinL = 8;
    public const int ScaldWaterL = 1;
    public const int ScaldFirewood = 1;
    public const int FirewoodCap = 6;
    public const float ReachMetres = 2.2f;
    public const int PluckerFlag = 1;

    // Markers on the station's jobItem: the bird in the cone, then dispatched, then scalded (jobCount 1 for a rooster).
    public const string LiveMarker = "proc_live";
    public const string DispatchedMarker = "proc_dispatched";
    public const string ScaldedMarker = "proc_scalded";

    public const int DispatchStrokes = 2;
    public const int PluckStrokes = 12;
    public const int PluckerStrokes = 3;
    public const int DressStrokes = 6;
    public const int FeathersPerBird = 8;

    public static int PluckStrokesFor(bool plucker) => plucker ? PluckerStrokes : PluckStrokes;

    public static int Percent(float strokes, int needed) => needed <= 0 ? 100 : (int)Math.Round(Math.Min(1f, strokes / needed) * 100f);

    // --- By-products ---

    public const int OffalAsRot = 3;            // Blood and Offal in the Compost Bin counts as 3 Rot: richer than plant scraps
    public const int BrothWaterL = 1;
    public const int BonesPerFertilizer = 3;
    public const int FeathersPerPillow = 20;
    public const float PillowSleepBonus = 0.25f; // added to sleep's health recovery while you carry a Feather Pillow

    public const long PluckerCents = 15000;     // $150, a hand-crank drum plucker
    public const long WholeChickenCents = 700;  // the Trading Post buys a dressed bird
    public const long PillowCents = 1500;

    // --- Words ---

    public const string StationName = "Processing Station";

    public static string Thanks(bool rooster) => rooster ? "You thank the rooster for his life." : "You thank the hen for her life.";

    public static string Header(string marker, bool rooster, int litres, int firewood, bool plucker)
    {
        string bird = rooster ? "rooster" : "hen";
        string stage = marker == LiveMarker ? $"a {bird} in the cone" : marker == DispatchedMarker ? $"a {bird} to scald" : marker == ScaldedMarker ? $"a {bird} to pluck" : "the cone is empty";
        return $"{StationName}: {stage}  Pot {litres}/{PotCapL} L  Firewood {firewood}" + (plucker ? "  Drum Plucker" : "");
    }

    // What E does at the station.
    public static string Prompt(string marker, int litres, int firewood)
    {
        if (marker == DispatchedMarker)
            return ScaldRefusal(litres, firewood) ?? "Scald the bird  (dunk it in the hot water)";
        if (marker == LiveMarker)
            return "Equip the Knife and hold click to dispatch the bird";
        if (marker == ScaldedMarker)
            return "Pluck with bare hands: hold click";
        return "Choose a bird on the coop screen to bring it here";
    }

    public static string ScaldRefusal(int litres, int firewood)
    {
        if (litres < ScaldMinL)
            return $"The scald pot needs {ScaldMinL} L of water (it has {litres}): carry water and press R";
        if (firewood < ScaldFirewood)
            return "The scald fire needs Firewood: carry some and press R";
        return null;
    }

    // What R does at the station.
    public static string SecondaryPrompt(bool hammer, bool busy, bool pluckerCarried, bool hasPlucker, int firewoodCarried, int firewood, int waterCarried, int litres)
    {
        if (hammer)
            return busy ? "Finish the bird first" : "Dismantle the station  (half its materials back)";
        if (pluckerCarried && !hasPlucker)
            return "Fit the Drum Plucker";
        if (waterCarried > 0 && litres < PotCapL)
            return $"Fill the scald pot  ({Math.Min(waterCarried, PotCapL - litres)} L)";
        if (firewoodCarried > 0 && firewood < FirewoodCap)
            return $"Lay Firewood under the pot  ({Math.Min(firewoodCarried, FirewoodCap - firewood)})";
        return "Carry water or Firewood to load the station";
    }

    public static string DispatchAim(float strokes) => $"Dispatch the bird (hold click): {Percent(strokes, DispatchStrokes)}%";
    public static string PluckAim(float strokes, bool plucker) => (plucker ? "Pluck with the drum (hold click): " : "Pluck the bird (hold click): ") + $"{Percent(strokes, PluckStrokesFor(plucker))}%";
    public static string DressAim(float strokes) => $"Clean and dress the bird (hold click): {Percent(strokes, DressStrokes)}%";
    public const string Scalded = "Scalded: the feathers will come away easily now.";
    public static string Plucked(int feathers) => $"Plucked: {feathers} Feathers and a Plucked Chicken. Clean and dress it at a Countertop or the Slop Sink with the Knife.";
    public const string Dressed = "Dressed: a Whole Chicken, Giblets, Soup Bones, and Blood and Offal for the compost. Nothing wasted.";
    public const string NoStation = "Build a Processing Station first (Build tab, Farming and Livestock).";
    public const string StationBusy = "The Processing Station already has a bird: finish it first.";
    public const string PluckerFitted = "Fitted the Drum Plucker: plucking is quick work now.";

    public const string Help = "a killing cone, a scald pot over its own small fire, and a plucking table. Choose a bird on the coop screen to bring it here. Knife: hold click to dispatch it; press E to scald it (the pot needs water and Firewood: R loads both); bare hands: hold click to pluck it. Then dress the Plucked Chicken at a Countertop or the Slop Sink with the Knife. A Drum Plucker from the Trading Post, fitted with R, makes plucking quick.";
}
