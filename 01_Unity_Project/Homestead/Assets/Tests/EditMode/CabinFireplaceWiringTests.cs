using System.IO;
using NUnit.Framework;
using UnityEngine;

// Laying out the stone Fireplace & Chimney on a modular cabin (docs/superpowers/specs/2026-12-19-stone-fireplace-design.md): a Build-tab
// entry that snaps outside the right gable end, makes no pile of its own and lays out the cabin's add-on pieces, which the cabin then shows
// as ghosts to stock, hammer or cancel. Engine code is checked by its source text.
public class CabinFireplaceWiringTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static string Wood => SourceText("Scripts/Managers/WoodManager.cs");

    static string Body(string source, string signature)
    {
        int at = source.IndexOf(signature);
        Assert.That(at, Is.GreaterThanOrEqualTo(0), signature + ": found");
        int end = source.IndexOf("\n    }\n", at);
        return source.Substring(at, (end < 0 ? source.Length : end) - at);
    }

    [Test]
    public void ItIsAHouseFittingOfTheModularCabin()
    {
        StringAssert.Contains("|| kind == PileKind.CabinFireplace", Body(Wood, "public static bool IsHouseFitting(PileKind kind)"));
        StringAssert.Contains("kind == PileKind.CabinFireplace ? 7", Wood, "its own spot group");
        StringAssert.Contains("fitting == PileKind.CabinFireplace ? host == PileKind.ModularCabin", Wood, "only the modular cabin");
        string slot = Body(Wood, "public static bool HeatSlotOf(WoodPileState house, PileKind heatKind, out Vector3 world, out float yaw)");
        StringAssert.Contains("world = FireplaceSpotOf(house);", slot);
        StringAssert.Contains("PileKind.CabinFireplace", Body(Wood, "public static readonly PileKind[] Buildable"));
        StringAssert.Contains("case PileKind.CabinFireplace: return FireplaceRules.Name;", Wood);
    }

    [Test]
    public void LayingItOutMakesNoPile()
    {
        string build = Body(Wood, "public bool BuildPile(PileKind kind, PlayerController player, BuildSpot spot, float yaw, float fenceLength)");
        int start = build.IndexOf("StartFireplace(");
        Assert.That(start, Is.GreaterThan(0), "lays out the add-on");
        Assert.That(start, Is.LessThan(build.IndexOf("var pile = new WoodPileState")), "before any pile is made");
        string startBody = Body(Wood, "public string StartFireplace(WoodPileState cabin)");
        StringAssert.Contains("cabin.addOns.Add(FireplaceRules.AddOn);", startBody);
        StringAssert.Contains("NotifyChanged(cabin);", startBody);
        StringAssert.Contains("FireplaceRules.LaidOut", startBody);
    }

    [Test]
    public void ItIsRefusedWithReasons()
    {
        string heat = Body(Wood, "bool CanBuildHeatAt(PileKind kind, BuildSpot spot, out string reason)");
        StringAssert.Contains("FireplaceRules.NotFinished", heat);
        StringAssert.Contains("FireplaceRules.Taken", heat);
        StringAssert.Contains("FireplaceRules.Blocked", heat);
        int fp = heat.IndexOf("FireplaceRules.Blocked");
        Assert.That(fp, Is.LessThan(heat.IndexOf("if (!HammerEquipped")), "no Hammer needed to lay it out");
        string blocked = Body(Wood, "public bool IsFireplaceBlocked(WoodPileState cabin)");
        StringAssert.Contains("FireplaceRules.FootprintMinX", blocked);
    }

    [Test]
    public void AnOldSaveHasNoFireplace()
    {
        StringAssert.Contains("public List<string> addOns", Wood);
        StringAssert.Contains("cabin.addOns != null && cabin.addOns.Contains(", Body(Wood, "public static bool HasAddOn(WoodPileState cabin, string addOn)"));
        StringAssert.Contains("if (cabin.addOns == null)", Body(Wood, "public string StartFireplace(WoodPileState cabin)"));
    }

    [Test]
    public void AFinishedCabinShowsItsAddOnGhosts()
    {
        string view = SourceText("Scripts/World/BlueprintSiteView.cs");
        StringAssert.Contains("BlueprintRules.ShownOnFinished(bp, state.blueprintPieces, piece,", view);
        StringAssert.Contains("if (site || (!built && piece.optional) || TakenDownByItsPieces(piece, built))", view, "the add-on's ghosts can be aimed at, and a built window add-on or porch taken down from its pieces (2026-12-26)");
        string piece = SourceText("Scripts/World/BlueprintPieceView.cs");
        StringAssert.Contains("CabinAddOns.NameOf(p.addOn)", piece, "its header names the add-on (the fireplace's name comes from CabinAddOns, 2026-12-26)");
        StringAssert.Contains("WoodManager.Instance.CancelFireplace(Site)", piece);
    }

    [Test]
    public void CancellingConfirmsAndRefunds()
    {
        string cancel = Body(Wood, "public string CancelFireplace(WoodPileState cabin)");
        StringAssert.Contains("BlueprintRules.AddOnRefund(", cancel);
        StringAssert.Contains("BlueprintRules.ResetAddOn(", cancel);
        StringAssert.Contains("cabin.addOns.Remove(FireplaceRules.AddOn);", cancel);
        StringAssert.Contains("FireplaceRules.Cancelled", cancel);
        StringAssert.Contains("GiveBack(cabin, back, FireplaceDropOf(cabin))", Body(Wood, "void GiveBack(WoodPileState cabin, List<BlueprintCost> back)"), "clear of the chimney's footprint");
        StringAssert.Contains("FireplaceRules.FootprintMaxX + 0.8f", Body(Wood, "public static Vector3 FireplaceDropOf(WoodPileState cabin)"));
        StringAssert.Contains("Confirm: cancel the {AddOnWords}", SourceText("Scripts/World/BlueprintPieceView.cs"));
        StringAssert.Contains("Piece.addOn == FireplaceRules.AddOn ? \"fireplace\"", SourceText("Scripts/World/BlueprintPieceView.cs"), "it still reads \"cancel the fireplace\"");
    }

    [Test]
    public void TheBuildTabOffersIt()
    {
        string screen = SourceText("Scripts/UI/CraftingScreen.cs");
        StringAssert.Contains("case PileKind.CabinFireplace:", screen);
        StringAssert.Contains("\"Lay Out\"", screen);
        StringAssert.Contains("Outside a finished cabin's right gable end. Built from Stone and Clay with the Hammer.", screen);
    }
}
