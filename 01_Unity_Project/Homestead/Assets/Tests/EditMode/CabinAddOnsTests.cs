using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// The cabin add-ons registry and their blueprint pieces (docs/superpowers/plans/2026-12-26-cabin-addons.md, Task 1): shutters and flower
// boxes on the five main windows, the porch in four steps with its steps replacing the front steps, and the fireplace unchanged.
public class CabinAddOnsTests
{
    static readonly string[] Windows = { "wall_front_0", "wall_front_3", "wall_back_1", "wall_left_1", "wall_right_1" };

    static BuildingBlueprint Bp() => SmallCabinBlueprint.Default();

    static List<BlueprintPiece> Of(BuildingBlueprint bp, string addOn) => bp.pieces.Where(p => p.optional && p.addOn == addOn).ToList();

    static BlueprintPiece Piece(BuildingBlueprint bp, string id) => bp.pieces.First(p => p.id == id);

    static void Build(BuildingBlueprint bp, List<BlueprintPieceState> states, string id) => BlueprintRules.StateFor(states, id).built = true;

    static List<BlueprintPieceState> FinishedStates(BuildingBlueprint bp)
    {
        List<BlueprintPieceState> states = BlueprintRules.NewStates(bp);
        foreach (BlueprintPiece p in bp.pieces)
            if (!p.optional)
                Build(bp, states, p.id);
        return states;
    }

    static string Costs(BlueprintPiece p) => string.Join(",", p.cost.Select(c => c.itemId + " " + c.count));

    [Test]
    public void RegistryHasFourAddOns()
    {
        Assert.That(CabinAddOns.All.Count, Is.EqualTo(4));
        Assert.That(CabinAddOns.All.Select(a => a.Id), Is.EquivalentTo(new[] { "fireplace", "shutters", "flowerboxes", "porch" }));
        Assert.That(CabinAddOns.ById("porch").Name, Is.EqualTo("Porch"));
        Assert.That(CabinAddOns.ById("nothing"), Is.Null);
        Assert.That(CabinAddOns.NameOf("flowerboxes"), Is.EqualTo("Flower Boxes"));
    }

    // PileKind lives in the game assembly (WoodManager), which the Economy rules can't see: the Build kinds map to add-ons there.
    static object Kind(string name) => System.Enum.Parse(RockArtReflect.Find("PileKind"), name);
    static object AddOnOfKind(string kind) => RockArtReflect.CallOn("WoodManager", "AddOnOfKind", Kind(kind));

    [Test]
    public void EachAddOnHasItsBuildKind()
    {
        Assert.That(AddOnOfKind("CabinFireplace"), Is.EqualTo("fireplace"));
        Assert.That(AddOnOfKind("CabinShutters"), Is.EqualTo("shutters"));
        Assert.That(AddOnOfKind("CabinFlowerBoxes"), Is.EqualTo("flowerboxes"));
        Assert.That(AddOnOfKind("CabinPorch"), Is.EqualTo("porch"));
        Assert.That(AddOnOfKind("Tent"), Is.Null);
        foreach (CabinAddOn a in CabinAddOns.All)
            Assert.That(AddOnOfKind(RockArtReflect.CallOn("WoodManager", "AddOnKind", a.Id).ToString()), Is.EqualTo(a.Id), a.Id);
    }

    [Test]
    public void FireplaceEntryKeepsItsText()
    {
        CabinAddOn f = CabinAddOns.ById("fireplace");
        Assert.That(f.LaidOut, Is.EqualTo(FireplaceRules.LaidOut));
        Assert.That(f.Name, Is.EqualTo(FireplaceRules.Name));
        Assert.That(f.Taken, Is.EqualTo(FireplaceRules.Taken));
        Assert.That(f.NotFinished, Is.EqualTo(FireplaceRules.NotFinished));
        Assert.That(f.Cancelled, Is.EqualTo(FireplaceRules.Cancelled));
    }

    [Test]
    public void ShuttersAndFlowerBoxesHangOnTheFiveWindows()
    {
        BuildingBlueprint bp = Bp();
        foreach (string addOn in new[] { "shutters", "flowerboxes" })
        {
            List<BlueprintPiece> pieces = Of(bp, addOn);
            Assert.That(pieces.Select(p => p.hangsOn), Is.EquivalentTo(Windows), addOn);
            foreach (BlueprintPiece p in pieces)
            {
                BlueprintPiece wall = Piece(bp, p.hangsOn);
                Assert.That(p.ringPosition, Is.EqualTo(wall.ringPosition), p.id);
                Assert.That(p.ringRotZ, Is.EqualTo(wall.ringRotZ), p.id);
                Assert.That(p.optional && p.step == 0, Is.True, p.id);
            }
        }
    }

    [Test]
    public void PorchStepsReplaceTheFrontSteps()
    {
        BuildingBlueprint bp = Bp();
        BlueprintPiece steps = Piece(bp, "porch_steps");
        Assert.That(steps.replaces, Is.EqualTo("front_steps"));
        Assert.That(steps.step, Is.EqualTo(0));   // first, so the door is never shut off (final review, 2026-12-26)
        List<BlueprintPiece> porch = Of(bp, "porch");
        Assert.That(porch.Count(p => p.id.StartsWith("porch_deck_")), Is.EqualTo(3));
        Assert.That(porch.Count(p => p.id.StartsWith("porch_post_")), Is.EqualTo(4));
        Assert.That(porch.Count(p => p.id.StartsWith("porch_roof_")), Is.EqualTo(3));
        Assert.That(porch.Count(p => p.id.StartsWith("porch_rail_")), Is.EqualTo(4));
        Assert.That(porch.Count, Is.EqualTo(15));
    }

    [Test]
    public void CostsAreTheStartingValues()
    {
        BuildingBlueprint bp = Bp();
        Assert.That(Costs(Piece(bp, "shutters_front_0")), Is.EqualTo("lumber 2"));
        Assert.That(Costs(Piece(bp, "flowerbox_front_0")), Is.EqualTo("logs 1,dirt 2"));
        Assert.That(Costs(Piece(bp, "porch_deck_0")), Is.EqualTo("logs 2,lumber 2"));
        Assert.That(Costs(Piece(bp, "porch_post_0")), Is.EqualTo("logs 1"));
        Assert.That(Costs(Piece(bp, "porch_roof_0")), Is.EqualTo("logs 1,branches 2"));
        Assert.That(Costs(Piece(bp, "porch_rail_left")), Is.EqualTo("lumber 1"));
        Assert.That(Costs(Piece(bp, "porch_steps")), Is.EqualTo("logs 2,lumber 1"));
    }

    [Test]
    public void HangsOnReplacedWallIsSkipped()
    {
        BuildingBlueprint bp = Bp();
        List<BlueprintPieceState> states = FinishedStates(bp);
        Build(bp, states, FireplaceRules.HearthId);
        System.Func<string, bool> laidOut = a => a == "shutters" || a == FireplaceRules.AddOn;
        Assert.That(BlueprintRules.ShownOnFinished(bp, states, Piece(bp, "shutters_right_1"), laidOut), Is.False, "nothing hangs on the hearth wall");
        Assert.That(BlueprintRules.ShownOnFinished(bp, states, Piece(bp, "shutters_left_1"), laidOut), Is.True);
        foreach (string id in new[] { "shutters_front_0", "shutters_front_3", "shutters_back_1" })
            Build(bp, states, id);
        Assert.That(BlueprintRules.AddOnComplete(bp, states, "shutters"), Is.False, "the left pair is still to build");
        Build(bp, states, "shutters_left_1");
        Assert.That(BlueprintRules.AddOnComplete(bp, states, "shutters"), Is.True, "the right pair doesn't count under a fireplace");
        BlueprintRules.AddOnProgress(bp, states, "shutters", out int total);
        Assert.That(total, Is.EqualTo(4));
    }

    [Test]
    public void LoadAddsMissingAddOnPieces()
    {
        BuildingBlueprint full = Bp();
        BuildingBlueprint old = ScriptableObject.CreateInstance<BuildingBlueprint>();
        old.displayName = full.displayName;
        old.stepNames = full.stepNames;
        old.pieces = full.pieces.Where(p => !p.optional || p.addOn == FireplaceRules.AddOn).ToList();
        Piece(old, "wall_front_2").cost = new List<BlueprintCost> { new BlueprintCost { itemId = "logs", count = 7 } };
        BuildingBlueprint upgraded = SmallCabinBlueprint.WithAddOns(old);
        Assert.That(upgraded.pieces.Select(p => p.id), Is.EquivalentTo(full.pieces.Select(p => p.id)), "every add-on piece is there");
        Assert.That(Piece(upgraded, "wall_front_2").cost[0].count, Is.EqualTo(7), "Mike's tuned values stay");
        Assert.That(upgraded.pieces.Count(p => p.id == FireplaceRules.HearthId), Is.EqualTo(1), "nothing doubled");
        Object.DestroyImmediate(old);
    }

    [Test]
    public void OldPieceStateIsOpen()
    {
        Assert.That(JsonUtility.FromJson<BlueprintPieceState>("{\"id\":\"x\",\"built\":true}").closed, Is.False);
    }

    [Test]
    public void ResettingAnAddOnOpensItsShutters()
    {
        BuildingBlueprint bp = Bp();
        List<BlueprintPieceState> states = FinishedStates(bp);
        BlueprintPieceState s = BlueprintRules.StateFor(states, "shutters_front_0");
        s.built = true;
        s.closed = true;
        BlueprintRules.ResetAddOn(bp, states, "shutters");
        Assert.That(s.closed, Is.False);
    }
}
