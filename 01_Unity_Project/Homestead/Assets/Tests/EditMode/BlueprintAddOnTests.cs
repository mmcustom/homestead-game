using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Add-on pieces of a blueprint (docs/superpowers/specs/2026-12-19-stone-fireplace-design.md): optional pieces laid out on a finished
// building, opened in order, one of them replacing a required piece, with their own refund. Pure (BlueprintRules).
public class BlueprintAddOnTests
{
    BuildingBlueprint bp;
    List<BlueprintPieceState> states;

    static BlueprintCost C(string id, int n) => new BlueprintCost { itemId = id, count = n };

    [SetUp]
    public void Make()
    {
        bp = ScriptableObject.CreateInstance<BuildingBlueprint>();
        bp.displayName = "Test";
        bp.stepNames = new[] { "Walls" };
        bp.pieces.Add(new BlueprintPiece { id = "w", name = "Wall", step = 0, cost = new List<BlueprintCost> { C("logs", 1) } });
        bp.pieces.Add(new BlueprintPiece { id = "h", name = "Hearth & Firebox", step = 0, optional = true, addOn = "fp", replaces = "w",
            cost = new List<BlueprintCost> { C("stone", 8), C("clay", 3) } });
        bp.pieces.Add(new BlueprintPiece { id = "c", name = "Chimney", step = 1, optional = true, addOn = "fp",
            cost = new List<BlueprintCost> { C("stone", 8), C("clay", 2) } });
        states = BlueprintRules.NewStates(bp);
    }

    [TearDown]
    public void Drop() => Object.DestroyImmediate(bp);

    BlueprintPiece P(string id) => bp.pieces.Find(p => p.id == id);
    BlueprintPieceState S(string id) => BlueprintRules.StateFor(states, id);

    [Test]
    public void AnAddOnPieceOpensOnlyOnceTheBuildingIsDone()
    {
        Assert.That(BlueprintRules.StepOpen(bp, states, P("h")), Is.False, "the wall isn't built");
        S("w").built = true;
        Assert.That(BlueprintRules.Complete(bp, states), Is.True, "add-ons never hold the building back");
        Assert.That(BlueprintRules.StepOpen(bp, states, P("h")), Is.True);
    }

    [Test]
    public void TheChimneyWaitsForTheHearth()
    {
        S("w").built = true;
        Assert.That(BlueprintRules.AddOnOpen(bp, states, P("c")), Is.False);
        Assert.That(BlueprintRules.StepOpen(bp, states, P("c")), Is.False);
        Assert.That(BlueprintRules.NotYet(bp, P("c"), states), Is.EqualTo("Build the Hearth & Firebox first"));
        S("h").built = true;
        Assert.That(BlueprintRules.StepOpen(bp, states, P("c")), Is.True);
    }

    [Test]
    public void AddOnPiecesShowOnceLaidOutOrBuilt()
    {
        S("w").built = true;
        Assert.That(BlueprintRules.ShownOnFinished(bp, states, P("h"), a => false), Is.False);
        Assert.That(BlueprintRules.ShownOnFinished(bp, states, P("h"), a => a == "fp"), Is.True);
        Assert.That(BlueprintRules.ShownOnFinished(bp, states, P("w"), a => false), Is.True, "a built wall shows");
        S("h").built = true;
        Assert.That(BlueprintRules.ShownOnFinished(bp, states, P("h"), a => false), Is.True, "built shows either way");
    }

    [Test]
    public void ABuiltPieceHidesTheOneItReplaces()
    {
        S("w").built = true;
        Assert.That(BlueprintRules.IsReplaced(bp, states, "w"), Is.False);
        Assert.That(BlueprintRules.ShownOnFinished(bp, states, P("w"), a => true), Is.True);
        S("h").built = true;
        Assert.That(BlueprintRules.IsReplaced(bp, states, "w"), Is.True);
        Assert.That(BlueprintRules.ShownOnFinished(bp, states, P("w"), a => true), Is.False);
    }

    [Test]
    public void AddOnCompleteNeedsEveryPiece()
    {
        S("w").built = true;
        S("h").built = true;
        Assert.That(BlueprintRules.AddOnComplete(bp, states, "fp"), Is.False);
        S("c").built = true;
        Assert.That(BlueprintRules.AddOnComplete(bp, states, "fp"), Is.True);
    }

    [Test]
    public void TheAddOnRefundIsStockedWholeAndHalfOfBuilt()
    {
        S("w").built = true;
        S("h").built = true;
        S("c").stocked.Add(C("stone", 5));
        List<BlueprintCost> back = BlueprintRules.AddOnRefund(bp, states, "fp");
        Assert.That(back.Find(c => c.itemId == "stone").count, Is.EqualTo(9));
        Assert.That(back.Find(c => c.itemId == "clay").count, Is.EqualTo(1));
        Assert.That(back.Find(c => c.itemId == "logs"), Is.Null, "the cabin's own pieces aren't in it");
    }

    [Test]
    public void ResettingAnAddOnClearsItsPiecesOnly()
    {
        S("w").built = true;
        S("h").built = true;
        S("c").stocked.Add(C("stone", 5));
        S("c").progress = 0f;
        BlueprintRules.ResetAddOn(bp, states, "fp");
        Assert.That(S("w").built, Is.True);
        Assert.That(S("h").built, Is.False);
        Assert.That(S("c").stocked, Is.Empty);
        Assert.That(BlueprintRules.IsReplaced(bp, states, "w"), Is.False, "the window wall comes back");
    }

    [Test]
    public void TheHeaderOfAnAddOnPieceNamesTheAddOn()
    {
        S("w").built = true;
        string head = BlueprintRules.PieceHeader(bp, states, P("h"), id => 0, id => id, "Fireplace & Chimney");
        StringAssert.StartsWith("Hearth & Firebox (Fireplace & Chimney: 0 of 2 built)", head);
        StringAssert.DoesNotContain("Step", head);
        string wall = BlueprintRules.PieceHeader(bp, states, P("w"), id => 0, id => id);
        StringAssert.StartsWith("Wall (Step 1 of 1: Walls", wall, "required pieces as before");
    }
}
