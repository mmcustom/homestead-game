using System;

// One starter parcel (Money_System.md, Land Price): Bethel, Ohio area numbers, rounded.
public struct Parcel
{
    public string name;
    public int acres;
    public long priceCents;

    public Parcel(int acres, long priceDollars, string name = null)
    {
        this.acres = acres;
        this.name = name ?? LandRules.AcresText(acres);
        priceCents = Money.Dollars(priceDollars);
    }

    public long PricePerAcreCents => acres > 0 ? priceCents / acres : 0;
}

// What the player picked at a new game: the parcel, and how the savings split between the down payment and the cash reserve.
public struct LandChoice
{
    public int parcelIndex;
    public long downCents;
    public long reserveCents;
}

// New Game's land purchase rules, engine-free so tests cover them: the three starter parcels, the savings each difficulty starts
// with, and the down payment and cash reserve split. Savings are a percentage of the land price by tier, capped for every tier.
public static class LandRules
{
    // Mike, 2026-12-23: the whole map is your land, so the starter deal is named "The home place" rather than "5 acres". Only the words
    // changed: its acres (5, kept in the loan record of every save) and its price are as they were.
    public const string HomePlaceName = "The home place";

    public static string AcresText(int acres) => acres + (acres == 1 ? " acre" : " acres");

    // What a loan's land is called on screen: the home place for the starter's acres (old saves included), "N acres" for any other.
    public static string DisplayName(int acres) => acres == Starters[0].acres ? HomePlaceName : AcresText(acres);

    public static readonly Parcel[] Starters =
    {
        new Parcel(5, 60000, HomePlaceName),
        new Parcel(10, 140000),
        new Parcel(40, 450000),
    };

    // The early game offers only the first parcel (5 acres): the bigger ones need more income than the early game gives. This is the ONE
    // place the rule lives (LandPurchasePanel reads it), so unlocking later is a change here. It is an availability rule for the New Game
    // choice only: Choose, NewGameSetup and the loan maths accept any parcel, so saves and restarts of a 10 or 40 acre game are unaffected.
    public static bool IsAvailable(int parcelIndex) => parcelIndex == 0;

    public const string LockedReason = "Needs more income than the early game offers. Unlocks later.";

    public const long SavingsCapCents = 3000000; // $30,000

    // Savings as a percentage of the land price, by tier: Homesteader 40, Settler 20, Pioneer none. Tier numbers follow the
    // Difficulty enum (Homesteader 0, Settler 1, Pioneer 2).
    public static int SavingsPercent(int tier) => tier == 0 ? 40 : tier == 1 ? 20 : 0;

    public static long SavingsCents(long priceCents, int percent)
    {
        if (priceCents <= 0 || percent <= 0)
            return 0;
        return Math.Min(SavingsCapCents, priceCents / 100 * percent);
    }

    // Half and half; any odd cent goes to the reserve.
    public static long DefaultDown(long savingsCents) => savingsCents / 2;

    public static bool ValidDown(long savingsCents, long downCents) => downCents >= 0 && downCents <= savingsCents;

    public static long Reserve(long savingsCents, long downCents) => savingsCents - downCents;

    public static LandChoice Choose(int parcelIndex, long savingsCents, long downCents) => new LandChoice
    {
        parcelIndex = parcelIndex,
        downCents = downCents,
        reserveCents = Reserve(savingsCents, downCents),
    };
}
