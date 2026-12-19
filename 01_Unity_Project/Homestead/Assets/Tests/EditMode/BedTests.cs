using System.IO;
using NUnit.Framework;
using UnityEngine;

// Beds (docs/superpowers/specs/2026-12-18-furniture-design.md): aim at the bed and E to sleep in it. The shelter it stands in (the cabin) still
// counts and the bed's rest adds on top, in place of the Sleeping Bag's; a bed outdoors works with no shelter. After a collapse you wake by your
// nearest bed. The numbers are FurnitureRules' (pure); the wiring is checked by its source text.
public class BedTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static string Body(string source, string signature)
    {
        int at = source.IndexOf(signature);
        Assert.That(at, Is.GreaterThanOrEqualTo(0), signature + ": found");
        int end = source.IndexOf("\n    }\n", at);
        return source.Substring(at, (end < 0 ? source.Length : end) - at);
    }

    static string Sleep => SourceText("Scripts/Managers/SleepManager.cs");

    [Test]
    public void ABedSleepsYouWithItsRest()
    {
        // Outdoors (no shelter): the bed's own share of the cold, and better rest than the bag's 1.5.
        Assert.That(FurnitureRules.SleepInsulation(0f, FurnitureRules.BedRoughId), Is.EqualTo(0.25f).Within(1e-4f));
        Assert.That(FurnitureRules.SleepRecovery(1f, FurnitureRules.BedRoughId), Is.EqualTo(1.75f).Within(1e-4f));
        Assert.That(FurnitureRules.SleepRecovery(1f, FurnitureRules.BedRoughId), Is.GreaterThan(FurnitureRules.BagRecovery), "never worse than the bag");
        foreach (string bed in new[] { FurnitureRules.BedRoughId, FurnitureRules.BedMattressId, FurnitureRules.BedStoreId })
            Assert.That(FurnitureRules.SleepInsulation(0f, bed), Is.GreaterThanOrEqualTo(0.25f), bed + ": at least the bag's quarter");
        string pass = Body(Sleep, "float PassNight(WoodPileState shelter, WoodPileState bed, out string wokeEarly)");
        int bedAt = pass.IndexOf("if (bed != null)");
        int bagAt = pass.IndexOf("else if (CarryingBag)");
        Assert.That(bedAt, Is.GreaterThanOrEqualTo(0), "a bed branch");
        Assert.That(bagAt, Is.GreaterThan(bedAt), "the bag only when there is no bed");
        StringAssert.Contains("FurnitureRules.SleepInsulation(insulation, bedId)", pass);
        StringAssert.Contains("FurnitureRules.SleepRecovery(recovery, bedId)", pass);
        StringAssert.Contains("if (shelter == null && bed == null && !CarryingBag)", Body(Sleep, "public string CantSleepReason(WoodPileState shelter, WoodPileState bed)"), "a bed needs no bag");
    }

    [Test]
    public void ABedInTheCabinCountsBoth()
    {
        // The cabin's three quarters, then the Store-bought Bed's 0.45 of what is left; its 2.5 recovery plus the bed's 0.75.
        Assert.That(FurnitureRules.SleepInsulation(0.75f, FurnitureRules.BedStoreId), Is.EqualTo(1f - 0.25f * 0.55f).Within(1e-4f));
        Assert.That(FurnitureRules.SleepRecovery(2.5f, FurnitureRules.BedStoreId), Is.EqualTo(3.25f).Within(1e-4f));
        string of = Body(Sleep, "public static WoodPileState ShelterOfBed(WoodPileState bed)");
        StringAssert.Contains("WoodManager.IsFinishedCabin(pile.kind)", of);
        StringAssert.Contains("CabinHeat.Inside(pile, bed.position", of);
        StringAssert.Contains("SleepManager.Instance.Sleep(SleepManager.ShelterOfBed(state), state)", SourceText("Scripts/World/FurnitureView.cs"));
    }

    [Test]
    public void YouWakeByYourBed()
    {
        string nearest = Body(Sleep, "static WoodPileState NearestWakeShelter(Vector3 from)");
        StringAssert.Contains("WoodManager.IsSetUpKind(pile.kind) && WoodManager.SetUpUseOf(pile.kind) == SetUpUse.Bed", nearest);
        StringAssert.Contains("if (bestBed != null)\n            return bestBed;", nearest, "a bed first, at any distance");
        StringAssert.Contains("BedWakeSpot(", Body(Sleep, "static void FindWakeSpot(WoodPileState shelter, out Vector3 spot, out float yaw)"));
    }

    [Test]
    public void BedPrompts()
    {
        string view = SourceText("Scripts/World/FurnitureView.cs");
        StringAssert.Contains("$\"Sleep in the {Name}  (until morning)\"", view);
        StringAssert.Contains("$\"Rest in the {Name}  (3 hours)\"", view);
        StringAssert.Contains("$\"Pick up the {Name}\"", view);
        StringAssert.Contains("Occupied", view, "a bed being slept in can't be picked up");
    }
}
