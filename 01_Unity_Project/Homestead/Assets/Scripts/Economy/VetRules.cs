using System;
using System.Collections.Generic;

// Slice L2f (Mike, 2026-11-29: "a Vet on our phone that keeps details about the livestock and also handles emergencies and routine checkups, for a cost, but
// also be able to do everything ourself if we have the tools or equipment"; then: goats and chickens; for goats hoof trims, a yearly vaccination, deworming and a
// yearly checkup; emergencies are an injury or a sick animal; a call-out fee plus a fee per animal). Every number and word here; LivestockManager does the work
// and PhoneView's Vet app shows it.
//   Records: every goat's and bird's health, and when each piece of routine care is next due.
//   Routine care for goats: a CDT vaccination once a year (kids need their first), deworming every 3 months, hoof trims every 2 months (L2d), and a yearly checkup.
//     Skipped care makes sickness likelier: an overdue vaccination four times as likely, overdue worming twice (and a wormy doe gives a fifth less milk),
//     an overdue checkup half as likely again. Chickens get a yearly flock checkup; overdue, a bird is twice as likely to sicken.
//   Emergencies: an animal that is sick or injured loses health every hour until it is treated (a sick goat lasts about 3 days, an injured one 4; a bird less).
//     A coyote, fox or hawk sometimes injures instead of taking; a loose goat sometimes comes home hurt.
//   The Vet (the phone's Vet app, with service): a routine visit comes the next morning at 9 and does everything due within 30 days for every goat in that shed,
//     $40 plus $10 a goat; a flock checkup is $40 plus $2 a bird. An emergency call-out comes within the hour and treats every sick or injured animal, $120 plus $25
//     each. Paid when booked (the Ledger's Contractors line).
//   Doing it yourself, with the supplies from the Trading Post: put the goat on the Milk Stand and hold click on her with bare hands. A Wound Kit treats an injury,
//     Livestock Medicine a sickness, a CDT Vaccine and a Dewormer give those doses, Hoof Trimmers trim. A bird is treated from the coop screen with the same
//     Wound Kit or Medicine. Only the Vet does a checkup.
public static class VetRules
{
    public const string VaccineId = "cdt_vaccine";
    public const string DewormerId = "dewormer";
    public const string WoundKitId = "wound_kit";
    public const string MedicineId = "livestock_medicine";

    public const long VaccineCents = 600;
    public const long DewormerCents = 500;
    public const long WoundKitCents = 800;
    public const long MedicineCents = 1000;

    // --- Ailments ---

    public const int None = 0, Sick = 1, Injured = 2;

    public static string AilmentWord(int ailment) => ailment == Sick ? "sick" : ailment == Injured ? "injured" : null;

    public const float GoatSickPerHour = 1f / 72f;     // untreated, a sick goat lasts about 3 days
    public const float GoatInjuredPerHour = 1f / 96f;  // an injured one about 4
    public const float BirdSickPerHour = 1f / 48f;
    public const float BirdInjuredPerHour = 1f / 60f;

    public static float DrainPerHour(int ailment, bool bird) =>
        ailment == Sick ? (bird ? BirdSickPerHour : GoatSickPerHour) : ailment == Injured ? (bird ? BirdInjuredPerHour : GoatInjuredPerHour) : 0f;

    // One hour of health: an ailing animal loses health whatever else; otherwise the usual neglect rule (the caller's).
    public static float HealthAfter(float health, int ailment, bool bird, float usual) =>
        ailment == None ? usual : Math.Max(0f, health - DrainPerHour(ailment, bird));

    // --- Routine care (days since it was last done) ---

    public const float VaccineDays = 365f;
    public const float WormDays = 90f;
    public const float CheckDays = 365f;
    public const float DueSoonDays = 30f;   // a routine visit does anything due within this many days
    public const float KidVaccineDays = VaccineDays; // a kid is born needing its first shot

    public static bool Overdue(float since, float every) => since >= every;
    public static bool DueSoon(float since, float every) => since >= every - DueSoonDays;
    public static int DaysUntil(float since, float every) => (int)Math.Ceiling(Math.Max(0f, every - since));

    public const int SickRollHour = 7;
    public const float GoatSickChancePerDay = 1f / 600f;
    public const float BirdSickChancePerDay = 1f / 900f;
    public const float VaccineOverdueFactor = 4f, WormOverdueFactor = 2f, CheckOverdueFactor = 1.5f, BirdCheckOverdueFactor = 2f;
    public const float WormyMilk = 0.8f;
    public const float InjureInsteadChance = 1f / 3f;  // a coyote, fox or hawk that gets in hurts an animal instead of taking it
    public const float LooseInjuryChance = 1f / 8f;    // a loose goat comes home hurt

    public static float GoatSickChance(float vaxDays, float wormDays, float checkDays) =>
        GoatSickChancePerDay * (Overdue(vaxDays, VaccineDays) ? VaccineOverdueFactor : 1f) * (Overdue(wormDays, WormDays) ? WormOverdueFactor : 1f)
        * (Overdue(checkDays, CheckDays) ? CheckOverdueFactor : 1f);

    public static float BirdSickChance(float checkDays) => BirdSickChancePerDay * (Overdue(checkDays, CheckDays) ? BirdCheckOverdueFactor : 1f);

    public static float MilkScale(float wormDays) => Overdue(wormDays, WormDays) ? WormyMilk : 1f;

    // --- The Vet ---

    public const long RoutineCallCents = 4000;
    public const long RoutinePerGoatCents = 1000;
    public const long FlockPerBirdCents = 200;
    public const long EmergencyCallCents = 12000;
    public const long EmergencyPerAnimalCents = 2500;
    public const int RoutineArriveHour = 9;
    public const int EmergencyArriveHours = 1;

    public const int RoutineVisit = 0, FlockVisit = 1, EmergencyVisit = 2, RabbitVisit = 3; // a rabbitry checkup (L3), priced as a flock's

    public static long RoutineCents(int goats) => goats <= 0 ? 0 : RoutineCallCents + goats * RoutinePerGoatCents;
    public static long FlockCents(int birds) => birds <= 0 ? 0 : RoutineCallCents + birds * FlockPerBirdCents;
    public static long EmergencyCents(int animals) => animals <= 0 ? 0 : EmergencyCallCents + animals * EmergencyPerAnimalCents;

    // Does a routine visit have anything to do for this goat (anything due within 30 days, hooves ready to trim, or the yearly checkup)?
    public static bool GoatNeedsVisit(float vaxDays, float wormDays, float checkDays, float hoofDays) =>
        DueSoon(vaxDays, VaccineDays) || DueSoon(wormDays, WormDays) || DueSoon(checkDays, CheckDays) || GoatRules.MayTrim(hoofDays);

    // --- Doing it yourself on the Milk Stand ---

    public enum Care { None, Wound, Medicine, Vaccine, Dewormer, Trim }

    // What a held click with bare hands does to a goat on the stand, given what is carried: an emergency first, then the routine care that is due.
    public static Care NextCare(int ailment, float vaxDays, float wormDays, float hoofDays, bool woundKit, bool medicine, bool vaccine, bool dewormer, bool trimmers)
    {
        if (ailment == Injured && woundKit) return Care.Wound;
        if (ailment == Sick && medicine) return Care.Medicine;
        if (DueSoon(vaxDays, VaccineDays) && vaccine) return Care.Vaccine;
        if (DueSoon(wormDays, WormDays) && dewormer) return Care.Dewormer;
        if (GoatRules.MayTrim(hoofDays) && trimmers) return Care.Trim;
        return Care.None;
    }

    public static int StrokesFor(Care care) => care == Care.Trim ? GoatRules.TrimStrokes : care == Care.Wound ? 8 : care == Care.None ? 0 : 3;

    public static string ItemFor(Care care) =>
        care == Care.Wound ? WoundKitId : care == Care.Medicine ? MedicineId : care == Care.Vaccine ? VaccineId : care == Care.Dewormer ? DewormerId : null; // trimmers are kept

    public static string CareAim(Care care, int percent)
    {
        switch (care)
        {
            case Care.Wound: return $"Clean and stitch the wound (hold click): {percent}%";
            case Care.Medicine: return $"Give her the medicine (hold click): {percent}%";
            case Care.Vaccine: return $"Give the CDT vaccine (hold click): {percent}%";
            case Care.Dewormer: return $"Give the dewormer (hold click): {percent}%";
            default: return GoatRules.TrimAim(percent * GoatRules.TrimStrokes / 100f);
        }
    }

    public static string CareDone(Care care)
    {
        switch (care)
        {
            case Care.Wound: return "Wound cleaned and stitched: she'll mend now.";
            case Care.Medicine: return "Medicine given: she'll mend now.";
            case Care.Vaccine: return "Vaccinated: good for a year.";
            case Care.Dewormer: return "Dewormed: good for three months.";
            default: return GoatRules.Trimmed;
        }
    }

    // Does this goat need anything that could be done on the stand (to send her there)?
    public static bool GoatNeedsCare(int ailment, float vaxDays, float wormDays, float hoofDays) =>
        ailment != None || DueSoon(vaxDays, VaccineDays) || DueSoon(wormDays, WormDays) || GoatRules.MayTrim(hoofDays);

    // A bird treated from the coop screen: the kit it takes, or null when it is well.
    public static string BirdKit(int ailment) => ailment == Injured ? WoundKitId : ailment == Sick ? MedicineId : null;

    // --- Words ---

    static string When(float since, float every)
    {
        if (Overdue(since, every)) return "overdue";
        int d = DaysUntil(since, every);
        return d == 1 ? "in 1 day" : $"in {d} days";
    }

    // A goat's record line: its trouble, what is due, and what is next.
    public static string GoatRecord(int ailment, float health, float vaxDays, float wormDays, float checkDays, float hoofDays)
    {
        var parts = new List<string>();
        if (ailment != None) parts.Add(AilmentWord(ailment).ToUpperInvariant());
        else if (health < GoatRules.SickBelow) parts.Add("unwell");
        parts.Add("Vaccine " + When(vaxDays, VaccineDays));
        parts.Add("Worming " + When(wormDays, WormDays));
        parts.Add("Hooves " + (GoatRules.HoovesDue(hoofDays) ? "due" : When(hoofDays, GoatRules.HoofDueDays)));
        parts.Add("Checkup " + When(checkDays, CheckDays));
        return string.Join(", ", parts);
    }

    public static string BirdRecord(int ailment, float health) =>
        ailment != None ? AilmentWord(ailment).ToUpperInvariant() : health < ChickenRules.SickBelow ? "unwell" : "healthy";

    public static string FlockCheck(float checkDays) => "Flock checkup " + When(checkDays, CheckDays);

    public static string FellIll(string name) => $"Your {name.ToLowerInvariant()} is sick. Treat her (Livestock Medicine on the Milk Stand) or call the Vet on your phone.";
    public static string BirdFellIll(string name) => $"A {name.ToLowerInvariant()} is sick. Treat it from the coop screen (Livestock Medicine) or call the Vet.";
    public static string Hurt(string name, string by) => $"A {by} hurt your {name.ToLowerInvariant()}. Treat the wound (a Wound Kit) or call the Vet on your phone.";
    public const string CameHomeHurt = "A goat came home hurt. Treat the wound (a Wound Kit on the Milk Stand) or call the Vet on your phone.";
    public static string Died(string name, int ailment) => $"Your {name.ToLowerInvariant()} died: it was {AilmentWord(ailment)} and never treated.";

    public static string Booked(int kind, long cents) =>
        kind == EmergencyVisit ? $"The Vet is on the way, within the hour. Paid {Money.Format(cents)}."
        : $"The Vet will come tomorrow at {RoutineArriveHour} a.m. Paid {Money.Format(cents)}.";

    public static string RoutineDone(int goats) => goats == 1 ? "The Vet has been: 1 goat seen and its routine care done." : $"The Vet has been: {goats} goats seen and their routine care done.";
    public static string RabbitsDone(int rabbits, int treated) => $"The Vet checked the rabbits: {rabbits} seen" + (treated > 0 ? $", {treated} treated." : ", all well.");
    public static string RabbitCheck(float checkDays) => "Rabbitry checkup " + When(checkDays, CheckDays);
    public static string FlockDone(int birds, int treated) => $"The Vet checked the flock: {birds} birds" + (treated > 0 ? $", {treated} treated." : ", all well.");
    public static string EmergencyDone(int treated) => treated == 1 ? "The Vet came and treated 1 animal: it will mend now." : $"The Vet came and treated {treated} animals: they will mend now.";
    public const string NothingDue = "Nothing is due in the next 30 days.";
    public const string NoneAiling = "No animal is sick or hurt.";
    public const string NoMoney = "Not enough money for the Vet.";
    public const string AlreadyBooked = "The Vet is already booked for that.";
    public const string Footer = "Do it yourself: Wound Kits, Livestock Medicine, CDT Vaccine and Dewormer are at the Trading Post. Put a goat on the Milk Stand and hold click on her with bare hands; treat a bird or a rabbit from its own screen.";
}
