using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Laying out, cancelling, taking down and dismantling the cabin add-ons (docs/superpowers/plans/2026-12-26-cabin-addons.md, Task 2). The
// game assembly isn't referenced here, so its code is checked by its source text and its static rules by reflection, as the fireplace's are.
public class CabinAddOnWiringTests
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

    static object Kind(string name) => System.Enum.Parse(RockArtReflect.Find("PileKind"), name);

    static bool FittingHost(string fitting, string host) =>
        (bool)RockArtReflect.Find("WoodManager").GetMethod("IsFittingHost", BindingFlags.Public | BindingFlags.Static).Invoke(null, new[] { Kind(fitting), Kind(host) });

    [Test]
    public void EachAddOnLaysOutOnce()
    {
        string start = Body(Wood, "public string StartAddOn(WoodPileState cabin, string addOn)");
        StringAssert.Contains("if (cabin.addOns.Contains(addOn))", start);
        StringAssert.Contains("return a.Taken;", start);
        StringAssert.Contains("cabin.addOns.Add(addOn);", start);
        StringAssert.Contains("return a.LaidOut;", start);
        string can = Body(Wood, "bool CanBuildHeatAt(PileKind kind, BuildSpot spot, out string reason)");
        StringAssert.Contains("HasAddOn(house, addOn) ? CabinAddOns.ById(addOn).Taken", can);
        StringAssert.Contains("PorchRules.Blocked", can, "nothing may stand where the porch goes");
        StringAssert.Contains("ToolStatus.Flash(StartAddOn(cabin, addOn), 5f);", Body(Wood, "public bool BuildPile(PileKind kind, PlayerController player, BuildSpot spot, float yaw, float fenceLength)"));
    }

    [Test]
    public void CancelGivesBackStockedWhole()
    {
        string cancel = Body(Wood, "public string CancelAddOn(WoodPileState cabin, string addOn)");
        StringAssert.Contains("return CancelFireplace(cabin);", cancel, "the fireplace keeps its own");
        StringAssert.Contains("GiveBack(cabin, BlueprintRules.AddOnRefund(bp, cabin.blueprintPieces, addOn), AddOnDropOf(cabin));", cancel);
        StringAssert.Contains("BlueprintRules.ResetAddOn(bp, cabin.blueprintPieces, addOn);", cancel);
        StringAssert.Contains("cabin.addOns.Remove(addOn);", cancel);
    }

    [Test]
    public void TakeDownBuiltPorchRefundsHalf()
    {
        string down = Body(Wood, "public string TakeDownAddOn(WoodPileState cabin, string addOn, Transform view)");
        StringAssert.Contains("return TakeDownFireplace(cabin, view);", down);
        StringAssert.Contains("BlueprintRules.AddOnRefund(bp, cabin.blueprintPieces, addOn)", down);
        StringAssert.Contains("BlueprintRules.ResetAddOn(bp, cabin.blueprintPieces, addOn);", down);
        StringAssert.Contains("cabin.addOns.Remove(addOn);", down);
        StringAssert.Contains("NotifyChanged(cabin);", down, "the front steps come back once the porch steps are gone");
        StringAssert.Contains("TakeDownAddOn(Site, Piece.addOn, site.transform)", SourceText("Scripts/World/BlueprintPieceView.cs"), "the Hammer on a built piece");
    }

    [Test]
    public void DismantleTakesEveryAddOnDownOnce()
    {
        string dismantle = Body(Wood, "public string DismantleCabin(WoodPileState cabin, Transform view)");
        StringAssert.Contains("foreach (CabinAddOn addOn in CabinAddOns.All)", dismantle);
        StringAssert.Contains("TakeDownAddOn(cabin, addOn.Id, view);", dismantle);
        Assert.That(dismantle.IndexOf("TakeDownAddOn(cabin, addOn.Id, view);"), Is.LessThan(dismantle.IndexOf("RemovePile(cabin);")));

        // Each add-on gives back once: once it is reset, its refund is empty.
        BuildingBlueprint bp = SmallCabinBlueprint.Default();
        var states = BlueprintRules.NewStates(bp);
        foreach (BlueprintPiece p in bp.pieces)
            if (!p.optional || p.addOn == "porch")
                BlueprintRules.StateFor(states, p.id).built = true;
        Assert.That(BlueprintRules.AddOnRefund(bp, states, "porch").Sum(c => c.count), Is.GreaterThan(0));
        BlueprintRules.ResetAddOn(bp, states, "porch");
        Assert.That(BlueprintRules.AddOnRefund(bp, states, "porch"), Is.Empty);
    }

    [Test]
    public void AddOnKindsAreFittingsOnModularCabinOnly()
    {
        foreach (string kind in new[] { "CabinShutters", "CabinFlowerBoxes", "CabinPorch" })
        {
            Assert.That(FittingHost(kind, "ModularCabin"), Is.True, kind);
            Assert.That(FittingHost(kind, "Cabin"), Is.False, kind);
        }
        StringAssert.Contains("PileKind.CabinShutters, PileKind.CabinFlowerBoxes, PileKind.CabinPorch", Body(Wood, "public static readonly PileKind[] Buildable"));
        StringAssert.Contains("else if (WoodManager.IsAddOnKind(kind))", SourceText("Scripts/World/PlacementGhost.cs"), "the ghost is the add-on's own pieces");
        StringAssert.Contains("CabinAddOns.ById(WoodManager.AddOnOfKind(kind)).Info", SourceText("Scripts/UI/CraftingScreen.cs"));
        StringAssert.Contains("if (WoodManager.IsAddOnKind(kind))", SourceText("Scripts/Editor/ItemIconRenderer.cs"));
    }

    [Test]
    public void FireplaceStillLaysOut()
    {
        StringAssert.Contains("cabin.addOns.Add(FireplaceRules.AddOn);", Body(Wood, "public string StartFireplace(WoodPileState cabin)"));
        Assert.That(FittingHost("CabinFireplace", "ModularCabin"), Is.True);
    }
}
