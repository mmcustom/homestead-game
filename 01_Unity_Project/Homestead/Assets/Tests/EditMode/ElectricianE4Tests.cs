using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Slice E4: hiring an electrician (Mike, 2026-11-28: a package with every part, or labour only for parts you have; booked like the driller - 3 days, 2 days'
// work, half now; the crew wires every building it can reach).
public class ElectricianE4Tests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");
    static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);

    [Test]
    public void ThePackagesAreTheStoresPartsPlusLabour()
    {
        var small = ElectricRules.Package.Small;
        Assert.That(ElectricRules.Panels(small), Is.EqualTo(4));
        Assert.That(ElectricRules.Batteries(small), Is.EqualTo(2));
        Assert.That(ElectricRules.Generator(small), Is.False);
        Assert.That(ElectricRules.PackageCents(small), Is.EqualTo(4 * 26000L + 2 * 120000L + 155000L + 350000L), "about $8,490 for 1.6 kW and 10 kWh");
        Assert.That(ElectricRules.PackageCents(ElectricRules.Package.Medium), Is.EqualTo(8 * 26000L + 4 * 120000L + 155000L + 120000L + 500000L));
        Assert.That(ElectricRules.PackageCents(ElectricRules.Package.Large), Is.EqualTo(12 * 26000L + 8 * 120000L + 155000L + 120000L + 700000L));
        Assert.That(ElectricRules.Batteries(ElectricRules.Package.Large), Is.LessThanOrEqualTo(PowerRules.BatteriesPerShed), "the shed holds them");
        Assert.That(ElectricRules.Racks(12), Is.EqualTo(3));
        Assert.That(ElectricRules.Racks(5), Is.EqualTo(2));
        Assert.That(ElectricRules.Racks(0), Is.EqualTo(0));
    }

    [Test]
    public void LabourOnlyIsCheaperAndTheCableIsByTheFoot()
    {
        Assert.That(ElectricRules.LaborOnlyCents(8, 4), Is.EqualTo(150000L + 2 * 30000L + 4 * 5000L));
        Assert.That(ElectricRules.LaborOnlyCents(8, 4), Is.LessThan(ElectricRules.LaborCents(ElectricRules.Package.Medium)));
        Assert.That(ElectricRules.CableCents(100), Is.EqualTo(100 * PowerRules.CableCentsPerFoot));
        Assert.That(ElectricRules.Deposit(849000L) + ElectricRules.Balance(849000L), Is.EqualTo(849000L), "half and half");
    }

    [Test]
    public void TheCrewComesInThreeDaysAndWorksTwo()
    {
        Assert.That(ElectricRules.Progress(10, 13 * 24.0), Is.EqualTo(0f));
        Assert.That(ElectricRules.Progress(10, 14 * 24.0), Is.EqualTo(0.5f).Within(0.001f));
        Assert.That(ElectricRules.Progress(10, 15 * 24.0), Is.EqualTo(1f));
        Assert.That(ElectricRules.Waiting(1), Is.EqualTo("The electrician comes tomorrow"));
        Assert.That(ElectricRules.RackZ(0), Is.EqualTo(4f));
        Assert.That(ElectricRules.RackZ(2), Is.EqualTo(10f), "the third rack 10 m in front: leave about 12 m clear");
    }

    [Test]
    public void ItIsWiredInLikeTheDriller()
    {
        Assert.That(Enum.GetNames(Find("PileKind")).Last(), Is.EqualTo("PowerShedSite"));
        string post = SourceText("Scripts/Managers/TradingPost.cs");
        Assert.That(post, Does.Contain("public bool HireElectrician(WoodPileState site, ElectricRules.Package package, out string message)"));
        Assert.That(post, Does.Contain("if (job.job == CrewJob.JobElectric)"));
        Assert.That(post, Does.Contain("long balance = ElectricRules.Balance(job.cents) + ElectricRules.CableCents(feet);"));
        Assert.That(post, Does.Contain("PowerManager.Instance.WireByCrew(site, target);"), "every building in reach");
        Assert.That(SourceText("Scripts/UI/PhoneView.cs"), Does.Contain("Section(\"Electrician\");"));
        Assert.That(SourceText("Scripts/Managers/WoodManager.cs"), Does.Contain("PileKind.BatteryCharger, PileKind.PowerShedSite,"), "on the Build tab");
        Assert.That(CrewJob.JobElectric, Is.EqualTo(2));
    }

    [Test]
    public void TheKnowHow()
    {
        Assert.That(KnowHowRules.Entries.Last().title, Is.EqualTo("Hiring an Electrician"));
        Assert.That(KnowHowRules.ForHappening(KnowHowRules.Happening.ElectricianHired), Does.Contain(KnowHowRules.Electrician));
    }
}
