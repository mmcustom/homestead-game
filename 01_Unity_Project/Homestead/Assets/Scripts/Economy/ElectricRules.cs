using System;

// Slice E4 (Mike, 2026-11-28; Power_System.md "slice E4"): hiring an electrician by phone. Pure and engine-free so edit-mode tests cover it.
//   Mark a Power Shed Site (Build tab, Other; free) where the shed should stand, with room in front of it for the panel racks. Then, in the phone's
//   Contractors app, book either:
//     a package (Small, Medium or Large): the crew brings every part (the inverter, the batteries, the panels and racks, a generator on Medium and
//       Large) and installs it - one price, parts included at the Trading Post's prices plus the labour; or
//     labour only: the crew installs the power parts the player left at the site (R stores them there; an Inverter at least).
//   Like the driller: half now, the crew comes LeadDays later and works WorkDays; when it is done the balance is taken, with the Buried Cable for the
//   runs at its price by the foot, and the crew wires every building that can be wired within PowerRules.MaxRunMetres of the shed.
//   The racks stand in front of the shed (its +Z), RackSpacing apart; the generator beside it.
public static class ElectricRules
{
    public enum Package { LaborOnly = 0, Small = 1, Medium = 2, Large = 3 }

    public static int Panels(Package p) => p == Package.Small ? 4 : p == Package.Medium ? 8 : p == Package.Large ? 12 : 0;
    public static int Batteries(Package p) => p == Package.Small ? 2 : p == Package.Medium ? 4 : p == Package.Large ? 8 : 0;
    public static bool Generator(Package p) => p == Package.Medium || p == Package.Large;
    public static int Racks(int panels) => (panels + PowerRules.PanelsPerRack - 1) / PowerRules.PanelsPerRack;

    // The labour: an electrician and a helper, about two days on site, more for the bigger systems.
    public static long LaborCents(Package p) => p == Package.Small ? 350000 : p == Package.Medium ? 500000 : p == Package.Large ? 700000 : 0;
    public const long LaborOnlyBaseCents = 150000, LaborOnlyPerRackCents = 30000, LaborOnlyBatteryCents = 5000;

    public static long PartsCents(Package p) =>
        Panels(p) * PowerRules.PanelCents + Batteries(p) * PowerRules.BatteryCents + (p == Package.LaborOnly ? 0 : PowerRules.InverterCents) + (Generator(p) ? PowerRules.GeneratorCents : 0);

    // The quote for a package, before the cable.
    public static long PackageCents(Package p) => PartsCents(p) + LaborCents(p);

    // The quote for labour only, for the parts left at the site.
    public static long LaborOnlyCents(int panels, int batteries) => LaborOnlyBaseCents + Racks(panels) * LaborOnlyPerRackCents + batteries * LaborOnlyBatteryCents;

    public static long Deposit(long cents) => cents / 2;
    public static long Balance(long cents) => cents - Deposit(cents);
    public static long CableCents(int feet) => Math.Max(0, feet) * PowerRules.CableCentsPerFoot;

    public const int LeadDays = 3, WorkDays = 2;

    // How far along the crew is: 0 before it comes, 1 when done.
    public static float Progress(int bookedDay, double nowHours)
    {
        double start = (bookedDay + LeadDays) * 24.0;
        return (float)Math.Max(0.0, Math.Min(1.0, (nowHours - start) / (WorkDays * 24.0)));
    }

    // Where the crew stands the racks and the generator, in the site's own space (x right, z forward).
    public const float RackFirstZ = 4f, RackSpacing = 3f, GeneratorX = 2.6f;
    public static float RackZ(int i) => RackFirstZ + RackSpacing * i;

    // --- Words ---

    public const string SiteName = "Power Shed Site";
    public const string CrewMarker = "electric_crew";
    public static string Name(Package p) => p == Package.Small ? "Small system" : p == Package.Medium ? "Medium system" : p == Package.Large ? "Large system" : "Labour only";
    public static string Contents(Package p) =>
        $"{Panels(p)} panels ({Panels(p) * PowerRules.PanelWatts / 1000f:0.#} kW), {Batteries(p)} batteries ({Batteries(p) * PowerRules.BatteryWh / 1000f:0.#} kWh){(Generator(p) ? ", a generator" : "")}";
    public static string Quote(long cents) => $"{Money.Format(cents)}, half now, plus the cable";
    public static string Booked(Package p, long cents) =>
        $"Booked the electrician: {Name(p).ToLower()} for {Money.Format(cents)} - {Money.Format(Deposit(cents))} now, the rest and the cable when it is done. They come in {LeadDays} days.";
    public static string Waiting(int days) => days <= 1 ? "The electrician comes tomorrow" : $"The electrician comes in {days} days";
    public static string Done(long balance, int wired) => $"The electrician has finished: the power system is in and {wired} building{(wired == 1 ? "" : "s")} wired. Paid {Money.Format(balance)}.";
    public static string Owed(long balance) => $"The electrician has finished - {Money.Format(balance)} is owed. It is taken as soon as you have it.";
    public const string NoSite = "Mark a Power Shed Site first (Build tab, Other), with room in front of it for the panel racks.";
    public const string HaveShed = "There is a Power Shed already - the crew installs one system.";
    public const string NeedsInverter = "Labour only: leave at least an Inverter at the site (R stores power parts there).";
    public const string CrewHasIt = "The electrician has this site booked.";

    public static string SiteHelp() =>
        "where the electrician puts the Power Shed: free to mark. Leave about 12 m clear in front of it for the panel racks. Book the crew in the phone's Contractors app: " +
        "a Small, Medium or Large system with every part included, or labour only for the power parts you store at the site (R). They come in 3 days, work 2, and wire every building they can reach.";
}
