using System;

// Slice L2c (Mike, 2026-11-29: soft cheese only; the cream rises, then a churn; made in the Kitchen; rennet bought, or later from a butchered kid): goat cheese
// and goat butter, made at a Countertop in the Covered Outdoor Kitchen. Every number and word here; Dairy (World) does the work.
//   E at a Countertop starts a batch from what is carried:
//     Soft Goat Cheese: 4 Goat Milk, 1 Salt and 1 Rennet set on the counter for 12 hours, then E takes the cheese (it keeps two weeks, longer in the Root Cellar).
//     Cream: without Rennet, 4 Goat Milk left on the counter for a day; the cream rises and E skims it: 1 Goat Cream, and the 3 Goat Milk back, skimmed.
//   A Butter Churn (Trading Post) fitted to a Countertop with R churns Goat Cream: bare hands, held click, 15 strokes for every 2 Cream, gives 1 Goat Butter and
//   1 Buttermilk.
// The numbers are Claude's first pass (not confirmed).
public static class DairyRules
{
    public const string MilkId = "goat_milk";
    public const string SaltId = SaltRules.SaltId;
    public const string RennetId = "rennet";
    public const string CheeseId = "goat_cheese";
    public const string CreamId = "goat_cream";
    public const string ButterId = "goat_butter";
    public const string ButtermilkId = "buttermilk";
    public const string ChurnId = "butter_churn";

    public const int CheeseMilk = 4, CheeseSalt = 1, CheeseRennet = 1;
    public const float CheeseHours = 12f;
    public const int CreamMilk = 4, CreamGiven = 1, SkimmedBack = 3;
    public const float CreamHours = 24f;
    public const int ChurnCream = 2, ChurnStrokes = 15;
    public const float ChurnStrokeSeconds = 0.4f;
    public const int ChurnFlag = 1;
    public const float ReachMetres = 2.2f;

    public const long RennetCents = 200;      // $2 a packet, one batch
    public const long ChurnCents = 4500;      // $45, a wooden dash churn
    public const long CheeseCents = 800;      // the Trading Post buys a soft goat cheese
    public const long ButterCents = 500;      // and a pat of goat butter

    // Markers on the Countertop's jobItem.
    public const string CheeseJob = "dairy_cheese";
    public const string CreamJob = "dairy_cream";

    public static bool CanCheese(int milk, int salt, int rennet) => milk >= CheeseMilk && salt >= CheeseSalt && rennet >= CheeseRennet;
    public static bool CanCream(int milk) => milk >= CreamMilk;
    public static float HoursFor(string job) => job == CheeseJob ? CheeseHours : job == CreamJob ? CreamHours : 0f;
    public static bool IsDairyJob(string job) => job == CheeseJob || job == CreamJob;

    public static float HoursLeft(string job, double startHours, double nowHours) => (float)Math.Max(0.0, HoursFor(job) - (nowHours - startHours));
    public static bool Ready(string job, double startHours, double nowHours) => IsDairyJob(job) && HoursLeft(job, startHours, nowHours) <= 0f;

    // --- Words ---

    public static string Prompt(string job, float hoursLeft, int milk, int salt, int rennet)
    {
        if (job == CheeseJob)
            return hoursLeft > 0f ? $"The cheese is setting  ({Math.Ceiling(hoursLeft)} h)" : "Take the Goat Cheese";
        if (job == CreamJob)
            return hoursLeft > 0f ? $"The cream is rising  ({Math.Ceiling(hoursLeft)} h)" : "Skim the cream";
        if (CanCheese(milk, salt, rennet))
            return $"Make soft goat cheese  ({CheeseMilk} Goat Milk, {CheeseSalt} Salt, {CheeseRennet} Rennet)";
        if (CanCream(milk))
            return $"Set milk for the cream to rise  ({CreamMilk} Goat Milk)";
        return "A work surface: carry Goat Milk to make cheese or cream";
    }

    public static string ChurnAim(float strokes) => $"Churn the cream  (hold click)   {Math.Min(100, (int)Math.Round(strokes / ChurnStrokes * 100f))}%";
    public static string Churned => "Churned: 1 Goat Butter and 1 Buttermilk.";
    public const string ChurnFitted = "Fitted the Butter Churn on the counter: churn Goat Cream into butter here (bare hands, hold click).";
    public static string CheeseMade => "Took the soft Goat Cheese off the counter. It keeps two weeks, longer in the Root Cellar.";
    public static string CreamSkimmed => $"Skimmed {CreamGiven} Goat Cream, and the {SkimmedBack} Goat Milk back.";
    public static string Started(string job) => job == CheeseJob
        ? $"The milk is warmed, salted and set with rennet. The cheese is ready in {CheeseHours:0} hours."
        : $"The milk is left to settle. The cream rises in {CreamHours:0} hours.";
}
