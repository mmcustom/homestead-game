using System;

// Slice H1, cabin heat (Mike, 2026-11-28; Cabin_Heat.md). Pure and engine-free so edit-mode tests cover it.
//
//   Hearth pieces: upgrades fitted to a fire (saved as bits on CampfireState.upgrades). R with the piece in the pack, fire out, fits it; R with the Hammer,
//   fire out, takes the last one out again (whole). A plain Campfire gives its pieces back when it is dismantled, a cabin's hearth when the cabin is.
//     Wood Stove: replaces the Small Cabin's open hearth. Burns half the wood for the same warmth, so a full load holds through the night. Still fed and
//       relit by hand. A pot or kettle sits on its top (no tripod).
//     Fire Back: an iron plate behind the cabin's open hearth. More warmth from the same wood.
//     Cooking Crane: an iron arm that swings a pot over the cabin's open hearth, a Kitchen's hearth or a Campfire. Hangs a pot with no tripod.
//     Damper & Fire Screen: for the cabin's open hearth. Slows the burn at night (8 pm to 6 am) so the fire lasts till morning.
//     Stone Fire Ring & Grate: for a plain Campfire. The Fire Grate and 6 Stone. Burns a little longer; the grate cooks over it.
//   Cabin heaters: a Propane Heater or an Electric Heater in the Small Cabin's heater spot (on the left wall). Switched on (E), they hold the cabin at a set
//   warmth (R changes it: 16, 19 or 22 C) whatever the hearth is doing, up to what they can lift above the weather. The propane one burns 20 lb tanks
//   (R loads them; the more it has to lift, the faster); the electric one needs the cabin wired, and draws up to 1,500 W.
//   The stove and heaters are bought at the Trading Post; the iron pieces (fire back, crane, grate) are bought there or forged at a Smithy.
public static class HearthRules
{
    // --- The pieces (bits on CampfireState.upgrades) ---

    [Flags]
    public enum Piece { None = 0, Stove = 1, FireBack = 2, Crane = 4, Screen = 8, Ring = 16 }

    public static readonly Piece[] Pieces = { Piece.Stove, Piece.FireBack, Piece.Crane, Piece.Screen, Piece.Ring };

    public const string StoveId = "cabin_stove";
    public const string FireBackId = "fire_back";
    public const string CraneId = "cooking_crane";
    public const string ScreenId = "fire_screen";
    public const string GrateId = "fire_grate";
    public const string StoneId = "stone";
    public const int RingStone = 6;   // the stones of the ring, on top of the grate

    public const string PropaneHeaterId = "cabin_propane_heater";
    public const string ElectricHeaterId = "cabin_electric_heater";
    public const string TankId = "propane_tank"; // GreenhouseHeatRules.TankId: the same 20 lb tank

    // Real 2026 prices.
    public const long StoveCents = 78000;          // a small cast-iron wood stove, about $650, and its pipe kit
    public const long FireBackCents = 12000;       // a cast-iron fire back, about $120
    public const long CraneCents = 8500;           // a wrought-iron fireplace crane, about $85
    public const long ScreenCents = 7000;          // a chimney damper and a fire screen, about $70
    public const long GrateCents = 4500;           // a heavy campfire grate, about $45
    public const long PropaneHeaterCents = 14000;  // an indoor-safe propane heater, about $140
    public const long ElectricHeaterCents = 8000;  // a 1,500 W oil-filled radiator, about $80
    public const float StoveKg = 55f, FireBackKg = 18f, CraneKg = 6f, ScreenKg = 5f, GrateKg = 4f, PropaneHeaterKg = 8f, ElectricHeaterKg = 11f;

    // The Smithy's jobs for the iron pieces (own use: the Trading Post stocks them too).
    public const int FireBackBars = 3, FireBackCharcoal = 2, FireBackHours = 4;
    public const int CraneBars = 2, CraneCharcoal = 1, CraneHours = 3;
    public const int GrateBars = 1, GrateCharcoal = 1, GrateHours = 2;

    public static string ItemOf(Piece piece)
    {
        switch (piece)
        {
            case Piece.Stove: return StoveId;
            case Piece.FireBack: return FireBackId;
            case Piece.Crane: return CraneId;
            case Piece.Screen: return ScreenId;
            case Piece.Ring: return GrateId;
            default: return null;
        }
    }

    public static string NameOf(Piece piece)
    {
        switch (piece)
        {
            case Piece.Stove: return "Wood Stove";
            case Piece.FireBack: return "Fire Back";
            case Piece.Crane: return "Cooking Crane";
            case Piece.Screen: return "Damper & Fire Screen";
            case Piece.Ring: return "Stone Fire Ring & Grate";
            default: return "";
        }
    }

    public static bool Has(int flags, Piece piece) => (flags & (int)piece) != 0;

    // Whether a pot or kettle can go on this fire without a tripod: on the stove's top, or on the crane's hook.
    public static bool Hangs(int flags) => Has(flags, Piece.Stove) || Has(flags, Piece.Crane);

    // --- Which fire takes which piece ---

    public enum Host { Hearth, Kitchen, Campfire, Grill, Fireplace }   // Fireplace: the modular cabin's stone fireplace (2026-12-19), an open hearth

    public enum Fit { Ok, Lit, WrongFire, Already, StoveFirst, OpenHearthFirst, TripodFirst, NeedStone }

    // Whether this piece can be fitted now. stone is the Stone carried (the ring needs RingStone of it).
    public static Fit CanFit(Piece piece, int flags, Host host, bool lit, bool tripod, int stone)
    {
        if (host == Host.Grill)
            return Fit.WrongFire;
        if (Has(flags, piece))
            return Fit.Already;
        bool open = Has(flags, Piece.FireBack) || Has(flags, Piece.Crane) || Has(flags, Piece.Screen);
        switch (piece)
        {
            case Piece.Stove:
                if (host != Host.Hearth) return Fit.WrongFire;
                if (open) return Fit.OpenHearthFirst;
                if (tripod) return Fit.TripodFirst;
                break;
            case Piece.FireBack:
            case Piece.Screen:
                if (host != Host.Hearth && host != Host.Fireplace) return Fit.WrongFire;
                if (Has(flags, Piece.Stove)) return Fit.StoveFirst;
                break;
            case Piece.Crane:
                if (Has(flags, Piece.Stove)) return Fit.StoveFirst;
                if (tripod) return Fit.TripodFirst;
                break;
            case Piece.Ring:
                if (host != Host.Campfire) return Fit.WrongFire;
                if (stone < RingStone) return Fit.NeedStone;
                break;
            default:
                return Fit.WrongFire;
        }
        return lit ? Fit.Lit : Fit.Ok;
    }

    public static string FitMessage(Fit fit, Piece piece)
    {
        string name = NameOf(piece);
        switch (fit)
        {
            case Fit.Ok: return $"Fitted the {name}";
            case Fit.Lit: return $"Put the fire out to fit the {name}";
            case Fit.Already: return $"This fire already has the {name}";
            case Fit.StoveFirst: return $"The Wood Stove stands here: take it out to fit the {name}";
            case Fit.OpenHearthFirst: return "Take the fire back, crane and screen out first";
            case Fit.TripodFirst: return $"Take the tripod down to fit the {name}";
            case Fit.NeedStone: return $"The ring needs {RingStone} Stone as well as the Fire Grate";
            default: return piece == Piece.Ring ? "The ring and grate go on a Campfire" : piece == Piece.Crane ? "The crane goes on a hearth or a Campfire" : $"The {name} goes in a Small Cabin's hearth";
        }
    }

    // The piece the pack offers to fit here first, or None: the first piece in Pieces carried that fits, else the first carried that would go on this kind of fire.
    public static Piece Offered(int flags, Host host, Func<string, int> carried)
    {
        Piece fallback = Piece.None;
        foreach (Piece p in Pieces)
        {
            if (carried(ItemOf(p)) <= 0 || Has(flags, p))
                continue;
            Fit fit = CanFit(p, flags, host, false, false, carried(StoneId));
            if (fit == Fit.Ok)
                return p;
            if (fallback == Piece.None && fit != Fit.WrongFire)
                fallback = p;
        }
        return fallback;
    }

    // The piece the Hammer takes out next: the last fitted, in reverse order of Pieces.
    public static Piece Last(int flags)
    {
        for (int i = Pieces.Length - 1; i >= 0; i--)
            if (Has(flags, Pieces[i]))
                return Pieces[i];
        return Piece.None;
    }

    // --- Burning and warmth ---

    public const float StoveBurn = 0.5f;     // half the wood for the same warmth
    public const float ScreenNightBurn = 0.6f;
    public const float RingBurn = 0.8f;
    public const float FireBackHeat = 1.3f;
    public const float NightFromHour = 20f, NightToHour = 6f;

    public static bool IsNight(float hourOfDay) => hourOfDay >= NightFromHour || hourOfDay < NightToHour;

    // How fast the fire's fuel goes, against a bare fire's 1: game hours of fuel burnt per game hour.
    public static float BurnFactor(int flags, float hourOfDay)
    {
        float f = 1f;
        if (Has(flags, Piece.Stove)) f *= StoveBurn;
        if (Has(flags, Piece.Screen) && IsNight(hourOfDay)) f *= ScreenNightBurn;
        if (Has(flags, Piece.Ring)) f *= RingBurn;
        return f;
    }

    // The fire's warmth against a bare fire's 1 (the stove gives the same warmth on half the wood).
    public static float HeatFactor(int flags) => Has(flags, Piece.FireBack) ? FireBackHeat : 1f;

    // --- The cabin heaters ---

    public static readonly int[] Targets = { 16, 19, 22 };
    public const int DefaultTarget = 19;
    public const float PropaneLiftC = 30f;     // about 18,000 BTU in a 4 x 5 m log cabin
    public const float ElectricLiftC = 18f;    // 1,500 W in the same cabin
    public const float TankHoursAtFull = 24f;  // a 20 lb tank on high
    public const int TankCap = 2;
    public const int ElectricWatts = 1500;

    // The setting a saved value stands for (0, from a heater just built, is the default).
    public static int TargetOf(int saved) => Array.IndexOf(Targets, saved) >= 0 ? saved : DefaultTarget;

    public static int NextTarget(int saved)
    {
        int i = Array.IndexOf(Targets, TargetOf(saved));
        return Targets[(i + 1) % Targets.Length];
    }

    // The cabin air with the heater running: the setting, or as near as the heater can lift it; never cooler than the weather.
    public static float HeldAirC(float outsideC, float targetC, float liftC) => outsideC >= targetC ? outsideC : Math.Min(targetC, outsideC + liftC);

    // How hard it works (0 idle to 1 flat out).
    public static float Duty(float outsideC, float targetC, float liftC) => liftC <= 0f ? 0f : Math.Max(0f, Math.Min(1f, (targetC - outsideC) / liftC));

    // Tank hours burnt in one game hour, and the electric one's watt-hours.
    public static float TankBurnPerHour(float outsideC, float targetC) => Duty(outsideC, targetC, PropaneLiftC);
    public static float ElectricWh(float outsideC, float targetC, float hours) => ElectricWatts * Duty(outsideC, targetC, ElectricLiftC) * hours;

    // --- Words (the Inventory tips are in KnowHowRules) ---

    public static string HeaterName(bool propane) => propane ? "Cabin Propane Heater" : "Cabin Electric Heater";

    // The Build tab's line for each heater.
    public static string Help(bool propane) => propane
        ? "an indoor-safe propane heater for the heater spot inside a Small Cabin (the left wall): 1 Cabin Propane Heater (Trading Post), built with the Hammer. " +
          "E switches it on; it holds the cabin at its setting (R: 16, 19 or 22 C) and burns 20 lb Propane Tanks (R loads them, 2 at a time)."
        : "a 1,500 W oil-filled radiator for the heater spot inside a Small Cabin (the left wall): 1 Cabin Electric Heater (Trading Post), built with the Hammer. " +
          "With the cabin wired to the Power Shed, E switches it on and it holds the cabin at its setting (R: 16, 19 or 22 C).";

    public static string HeaterHeader(bool propane, bool on, bool running, int target, int tanks, float hoursLeft, bool wired, bool powered)
    {
        string name = HeaterName(propane);
        if (!on)
            return $"{name} - off  (set to {target} C)";
        if (propane)
            return running ? $"{name} - holding the cabin at {target} C  ({tanks} spare tank{(tanks == 1 ? "" : "s")}, {hoursLeft:0} h left in this one)"
                           : $"{name} - on, set to {target} C, but out of propane";
        if (!wired)
            return $"{name} - on, set to {target} C, but the cabin isn't wired";
        return powered ? $"{name} - holding the cabin at {target} C" : $"{name} - on, set to {target} C, but there's no power";
    }

    public static string HeaterPrompt(bool on) => on ? "Switch the heater off" : "Switch the heater on";

    public static string HeaterSecondary(bool propane, int carriedTanks, int heldTanks, int target)
    {
        if (propane && carriedTanks > 0 && heldTanks < TankCap)
            return $"Load a Propane Tank  ({heldTanks}/{TankCap} in it)";
        return $"Set the warmth  (now {target} C, next {NextTarget(target)} C)";
    }

    public const string HeaterSpot = "Aim at the heater spot inside a Small Cabin, on the left wall.";
    public const string PropaneOutBanner = "The cabin's propane heater has run out of propane";
}
