using System.IO;
using NUnit.Framework;
using UnityEngine;

// The Wood Stove in the modular Small Cabin (docs/superpowers/specs/2026-12-18-wood-stove-design.md): its spot and words (StoveRules, pure).
public class StoveRulesTests
{
    [Test]
    public void TheSpotIsOnTheBackWallFacingIn()
    {
        // The modular cabin is 6 x 4.5 m inside: the back wall's inner face is at +2.25, the door at the front (-Z).
        Assert.That(StoveRules.SpotZ, Is.InRange(1.6f, 2.1f), "against the back wall");
        Assert.That(StoveRules.SpotX, Is.InRange(0.5f, 1.5f), "right of centre");
        Assert.That(StoveRules.SpotYaw, Is.EqualTo(180f), "its door (the fire's +Z) faces into the room");
        var heater = new Vector2(-2.6f, 0.4f);   // CabinHeat.ModularSpotLocal
        Assert.That(Vector2.Distance(new Vector2(StoveRules.SpotX, StoveRules.SpotZ), heater), Is.GreaterThan(1f), "clear of the heater spot");
        Assert.That(StoveRules.PipeTopAbove(3.2f), Is.EqualTo(3.8f).Within(1e-4f), "0.6 m above the roof");
    }

    [Test]
    public void TheWordsAreSet()
    {
        Assert.That(StoveRules.Name, Is.EqualTo("Wood Stove"));
        Assert.That(StoveRules.NotInCabin, Is.EqualTo("Set it up inside a finished cabin, at its stove spot."));
        Assert.That(StoveRules.Taken, Is.EqualTo("The cabin already has a stove."));
        Assert.That(StoveRules.StillLit, Is.EqualTo("Let the fire burn out first."));
    }

    [Test]
    public void TheTipSaysWhereItGoes()
    {
        Assert.That(KnowHowRules.ItemTip(HearthRules.StoveId),
            Is.EqualTo("Set up in a modular cabin from Build, or fit an old hearth (R). Half the wood."));   // tips are at most 80 characters (CabinHeatH1Tests)
    }

    [Test]
    public void TheKindGoesOnTheEnd()
    {
        string wood = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts/Managers/WoodManager.cs"));
        StringAssert.Contains("RoughStool, Chair, Table, EndTable, BedRough, BedMattress, BedStore, CabinWoodStove, CabinFireplace, WallToolRack, DirtHeap,", wood);
        StringAssert.Contains("CabinShutters, CabinFlowerBoxes, CabinPorch,", wood);   // the cabin add-ons (2026-12-26)
        StringAssert.Contains("TrenchSpoil }", wood);   // a trench's Spoil Bank came last (2026-12-27)
    }
}
