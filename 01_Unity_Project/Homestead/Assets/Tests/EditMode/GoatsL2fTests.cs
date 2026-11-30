using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Slice L2f: the Vet (Mike, 2026-11-29: a Vet on the phone that keeps details about the livestock, handles emergencies and routine checkups for a cost, and
// everything can be done yourself with the tools; goats and chickens; hoof trims, a yearly vaccination, deworming and a yearly checkup; an injury or a sick animal;
// a call-out fee plus a fee per animal).
public class GoatsL2fTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void SkippedCareMakesSicknessLikelier()
    {
        float current = VetRules.GoatSickChance(10f, 10f, 10f);
        Assert.That(current, Is.EqualTo(VetRules.GoatSickChancePerDay));
        Assert.That(VetRules.GoatSickChance(400f, 10f, 10f), Is.EqualTo(current * 4f).Within(1e-6f), "an overdue vaccination");
        Assert.That(VetRules.GoatSickChance(10f, 100f, 10f), Is.EqualTo(current * 2f).Within(1e-6f), "overdue worming");
        Assert.That(VetRules.GoatSickChance(400f, 100f, 400f), Is.EqualTo(current * 12f).Within(1e-6f), "all of it");
        Assert.That(VetRules.BirdSickChance(400f), Is.EqualTo(VetRules.BirdSickChancePerDay * 2f).Within(1e-6f));
        Assert.That(VetRules.MilkScale(100f), Is.EqualTo(VetRules.WormyMilk));
        Assert.That(VetRules.MilkScale(10f), Is.EqualTo(1f));
    }

    [Test]
    public void AnAilingAnimalWeakensUntilTreated()
    {
        float h = 1f;
        int hours = 0;
        while (h > 0f && hours < 500) { h = VetRules.HealthAfter(h, VetRules.Sick, false, 1f); hours++; }
        Assert.That(hours, Is.InRange(70, 74), "a sick goat lasts about 3 days");
        Assert.That(VetRules.HealthAfter(0.5f, VetRules.None, false, 0.6f), Is.EqualTo(0.6f), "well, the usual rule");
        Assert.That(VetRules.DrainPerHour(VetRules.Injured, true), Is.GreaterThan(VetRules.DrainPerHour(VetRules.Injured, false)), "a bird goes faster");
    }

    [Test]
    public void TheStandDoesTheEmergencyFirstThenWhatIsDue()
    {
        Assert.That(VetRules.NextCare(VetRules.Injured, 400f, 100f, 70f, true, true, true, true, true), Is.EqualTo(VetRules.Care.Wound));
        Assert.That(VetRules.NextCare(VetRules.Sick, 400f, 100f, 70f, true, true, true, true, true), Is.EqualTo(VetRules.Care.Medicine));
        Assert.That(VetRules.NextCare(VetRules.Sick, 400f, 100f, 70f, true, false, true, true, true), Is.EqualTo(VetRules.Care.Vaccine), "no medicine carried");
        Assert.That(VetRules.NextCare(VetRules.None, 10f, 100f, 70f, true, true, true, true, true), Is.EqualTo(VetRules.Care.Dewormer));
        Assert.That(VetRules.NextCare(VetRules.None, 10f, 10f, 70f, true, true, true, true, true), Is.EqualTo(VetRules.Care.Trim));
        Assert.That(VetRules.NextCare(VetRules.None, 10f, 10f, 10f, true, true, true, true, true), Is.EqualTo(VetRules.Care.None));
        Assert.That(VetRules.ItemFor(VetRules.Care.Trim), Is.Null, "the trimmers are kept");
        Assert.That(VetRules.ItemFor(VetRules.Care.Vaccine), Is.EqualTo(VetRules.VaccineId), "a dose is used");
        Assert.That(VetRules.BirdKit(VetRules.Injured), Is.EqualTo(VetRules.WoundKitId));
    }

    [Test]
    public void TheVetChargesACallOutPlusEachAnimal()
    {
        Assert.That(VetRules.RoutineCents(3), Is.EqualTo(4000 + 3 * 1000));
        Assert.That(VetRules.FlockCents(7), Is.EqualTo(4000 + 7 * 200));
        Assert.That(VetRules.EmergencyCents(2), Is.EqualTo(12000 + 2 * 2500));
        Assert.That(VetRules.RoutineCents(0), Is.EqualTo(0), "nothing due, no visit");
        Assert.That(VetRules.GoatNeedsVisit(10f, 10f, 10f, 10f), Is.False);
        Assert.That(VetRules.GoatNeedsVisit(10f, 65f, 10f, 10f), Is.True, "worming due within 30 days");
        Assert.That(VetRules.GoatRecord(VetRules.Sick, 0.5f, 400f, 10f, 10f, 10f), Does.StartWith("SICK").And.Contain("Vaccine overdue"));
    }

    [Test]
    public void TheSuppliesAreSoldWithTipsItemsAndKnowHow52()
    {
        foreach (string id in new[] { VetRules.VaccineId, VetRules.DewormerId, VetRules.WoundKitId, VetRules.MedicineId })
        {
            Assert.That(MarketCatalog.Rows.Any(r => r.itemId == id && r.kind == MarketKind.Stocked), Is.True, id);
            Assert.That(LedgerCategories.PurchaseIsListed(id), Is.True, id);
            Assert.That(KnowHowRules.ItemTip(id), Is.Not.Null.And.Length.LessThanOrEqualTo(80), id);
            Assert.That(KnowHowRules.ForItem(id), Is.EqualTo(new[] { KnowHowRules.VetCare }), id);
            Assert.That(Resources.LoadAll<ScriptableObject>("Items").Any(o => o.name == id), Is.True, "item asset " + id);
        }
        Assert.That(KnowHowRules.ForHappening(KnowHowRules.Happening.AnimalAiling), Is.EqualTo(new[] { KnowHowRules.VetCare }));
        Assert.That(KnowHowRules.TryGet(KnowHowRules.VetCare, out var entry), Is.True);
        Assert.That(entry.title, Is.EqualTo("Animal Health and the Vet"));
        string doc = File.ReadAllText(Path.Combine(Application.dataPath, "../../../05_Documentation/Game_Systems/Journal_KnowHow_Text.md")).Replace("\r\n", "\n");
        Assert.That(doc, Does.Contain("## 52. Animal Health and the Vet"));
        foreach (string para in entry.body.Split(new[] { "\n\n" }, StringSplitOptions.None))
            Assert.That(doc, Does.Contain(para), "word for word in the journal doc");
    }

    [Test]
    public void TheVetIsOnThePhoneAndTheHooksAreInPlace()
    {
        Assert.That(PhoneRules.Apps.Any(a => a.id == "vet" && a.needsService), Is.True);
        Assert.That(Resources.Load<Sprite>("Phone/app_vet"), Is.Not.Null, "its icon");
        Assert.That(SourceText("Scripts/UI/PhoneView.cs"), Does.Contain("void BuildVet()"));
        string stock = SourceText("Scripts/Managers/LivestockManager.cs");
        Assert.That(stock, Does.Contain("public bool BookVet("));
        Assert.That(stock, Does.Contain("VetHour(hour);"));
        Assert.That(stock, Does.Contain("public float vaxDays;"));
        Assert.That(stock, Does.Contain("VetRules.InjureInsteadChance"));
        Assert.That(SourceText("Scripts/World/MilkStand.cs"), Does.Contain("VetRules.NextCare("));
        Assert.That(SourceText("Scripts/UI/CoopScreen.cs"), Does.Contain("TreatBird(bird, out string message)"));
    }
}
