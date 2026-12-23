using System.IO;
using NUnit.Framework;
using UnityEngine;

// The stone fireplace's fire, taking it down and dismantling its cabin (docs/superpowers/specs/2026-12-19-stone-fireplace-design.md).
// Engine code is checked by its source text.
public class CabinFireplaceTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static string Wood => SourceText("Scripts/Managers/WoodManager.cs");
    static string Fires => SourceText("Scripts/Managers/FireManager.cs");

    static string Body(string source, string signature)
    {
        int at = source.IndexOf(signature);
        Assert.That(at, Is.GreaterThanOrEqualTo(0), signature + ": found");
        int end = source.IndexOf("\n    }\n", at);
        return source.Substring(at, (end < 0 ? source.Length : end) - at);
    }

    // Playtest 2026-12-23: the Hearth said "Stocked - hold click with the Hammer" but the Hammer did nothing, inside or out. The fireplace is
    // an add-on to a FINISHED cabin (ModularCabin), and the Hammer only took pieces on a cabin still a site (CabinBlueprintSite).
    [Test]
    public void TheHammerBuildsAddOnPiecesOnAFinishedCabin()
    {
        string hammering = Body(SourceText("Scripts/Player/AxeTool.cs"), "void UpdateHammering()");
        StringAssert.Contains("pieceView != null && pieceView.Site != null && WoodManager.IsModularCabin(pieceView.Site.kind)", hammering);
        StringAssert.DoesNotContain("pieceView.Site.kind == PileKind.CabinBlueprintSite", hammering);
    }

    [Test]
    public void TheLastBlowLightsUpTheFireplace()
    {
        string hammer = Body(SourceText("Scripts/Player/AxeTool.cs"), "void HammerBlueprintPiece(WoodManager wood, BlueprintPieceView view, Vector3 point)");
        StringAssert.Contains("wood.CompleteFireplace(site)", hammer);
        StringAssert.Contains("FireplaceRules.Built", hammer);
        string done = Body(Wood, "public bool CompleteFireplace(WoodPileState cabin)");
        StringAssert.Contains("BlueprintRules.AddOnComplete(", done);
        StringAssert.Contains("BuildFurnished(FireplaceFireSpot(cabin), cabin.yaw + FireplaceRules.FireYaw)", done, "no pieces: an open hearth");
        StringAssert.Contains("if (FireplaceFire(cabin) != null)", done, "never two fires");
    }

    [Test]
    public void ItsFireIsAFireplace()
    {
        StringAssert.Contains("new Vector3(FireplaceRules.FireX, 0f, FireplaceRules.FireZ)", Body(Wood, "public static Vector3 FireplaceFireSpot(WoodPileState cabin)"));
        StringAssert.Contains("return HearthRules.Host.Fireplace;", Body(Fires, "public HearthRules.Host HostOf(CampfireState fire)"));
        StringAssert.Contains("CabinOfFireplace(fire) != null", Body(Wood, "public bool IsStructureFire(CampfireState fire)"));
    }

    [Test]
    public void TheHammerTakesItDownOnceItsPiecesAreOut()
    {
        string prompt = Body(Fires, "public string PieceSecondaryPrompt(CampfireState fire)");
        StringAssert.Contains("FireplaceRules.TakeDownLit", prompt);
        StringAssert.Contains("FireplaceRules.TakeDownOut", prompt);
        Assert.That(prompt.IndexOf("FireplaceRules.TakeDownOut"), Is.GreaterThan(prompt.IndexOf("HearthRules.Last(fire.upgrades)")), "a fitted piece comes out first");
        StringAssert.Contains("WoodManager.Instance.TakeDownFireplace(", Body(Fires, "public bool PieceSecondary(CampfireState fire)"));
    }

    [Test]
    public void TakingItDownGivesItAllBack()
    {
        string down = Body(Wood, "public string TakeDownFireplace(WoodPileState cabin, Transform view)");
        StringAssert.Contains("return FireplaceRules.StillLit;", down);
        StringAssert.Contains("fires.RemoveFire(fire);", down, "the fire's pieces and a pot come back");
        StringAssert.Contains("BlueprintRules.AddOnRefund(", down);
        StringAssert.Contains("BlueprintRules.ResetAddOn(", down);
        StringAssert.Contains("cabin.addOns.Remove(FireplaceRules.AddOn);", down);
        StringAssert.Contains("NotifyChanged(cabin);", down, "the window wall comes back");
        StringAssert.Contains("new StructureRefund(FireplaceDropOf(cabin), view)", down, "what doesn't fit is dropped clear of the chimney, so it can be laid out again");
    }

    [Test]
    public void DismantlingTheCabinTakesItDownFirst()
    {
        string dismantle = Body(Wood, "public string DismantleCabin(WoodPileState cabin, Transform view)");
        StringAssert.Contains("return FireplaceRules.DismantleLit;", dismantle);
        StringAssert.Contains("TakeDownFireplace(cabin, view);", dismantle);
        Assert.That(dismantle.IndexOf("TakeDownFireplace(cabin, view);"), Is.LessThan(dismantle.IndexOf("RemovePile(cabin);")));
        StringAssert.Contains("CancelFireplace(cabin);", dismantle, "a fireplace still going up gives its stone back too");
    }

    [Test]
    public void SmokeRisesWhileItBurns()
    {
        string smoke = SourceText("Scripts/World/FireplaceSmoke.cs");
        StringAssert.Contains("KilnSmoke.Create(", smoke);
        StringAssert.Contains("FireplaceFire(", smoke);
        StringAssert.Contains("FireplaceSmoke", Wood, "the cabin's view gets it");
    }
}
