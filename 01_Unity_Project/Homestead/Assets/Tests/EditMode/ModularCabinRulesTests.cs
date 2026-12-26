using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Modular buildings (docs/superpowers/specs/2026-12-11-modular-buildings-design.md): the Small Cabin is built piece by piece from a
// blueprint. These pin the pure rules: the piece list, step order, stocking, locking, completion and refunds.
public class ModularCabinRulesTests
{
    static BuildingBlueprint Cabin => SmallCabinBlueprint.Default();

    static BlueprintPiece First(BuildingBlueprint bp, string artId) => bp.pieces.First(p => p.artId == artId);

    static int Total(List<BlueprintCost> costs, string id) => costs.Where(c => c.itemId == id).Sum(c => c.count);

    static void BuildSteps(BuildingBlueprint bp, List<BlueprintPieceState> states, int throughStep)
    {
        foreach (BlueprintPiece p in bp.pieces)
            if (p.step <= throughStep)
                BlueprintRules.StateFor(states, p.id).built = true;
    }

    // Playtest 2026-12-12: once placed, only the step being built shows as ghosts (later steps hid the footing and caught the aim);
    // what is built shows as itself; optional add-ons show only once built.
    [Test]
    public void OnlyTheStepBeingBuiltIsShown()
    {
        var bp = Cabin;
        var states = BlueprintRules.NewStates(bp);
        BlueprintPiece footing = First(bp, "mod_footing"), wall = First(bp, "mod_log_wall");
        Assert.That(BlueprintRules.ShownWhileBuilding(footing, BlueprintRules.StateFor(states, footing.id), 0), Is.True);
        Assert.That(BlueprintRules.ShownWhileBuilding(wall, BlueprintRules.StateFor(states, wall.id), 0), Is.False);
        BuildSteps(bp, states, 1);
        Assert.That(BlueprintRules.ShownWhileBuilding(footing, BlueprintRules.StateFor(states, footing.id), 2), Is.True, "built stays");
        Assert.That(BlueprintRules.ShownWhileBuilding(wall, BlueprintRules.StateFor(states, wall.id), 2), Is.True);
        BlueprintPiece optional = bp.pieces.FirstOrDefault(p => p.optional);
        if (optional != null)
            Assert.That(BlueprintRules.ShownWhileBuilding(optional, BlueprintRules.StateFor(BlueprintRules.NewStates(bp), optional.id), optional.step), Is.False, "an unbuilt add-on piece never shows on a site");
    }

    [Test]
    public void TheHeaderCountsTheStep()
    {
        var bp = Cabin;
        var states = BlueprintRules.NewStates(bp);
        Assert.That(BlueprintRules.StepProgress(bp, states, 0, out int total), Is.EqualTo(0));
        Assert.That(total, Is.EqualTo(18));
        BlueprintPiece footing = First(bp, "mod_footing");
        BlueprintRules.StateFor(states, footing.id).built = true;
        Assert.That(BlueprintRules.StepProgress(bp, states, 0, out _), Is.EqualTo(1));
        BlueprintPiece corner = bp.pieces.First(p => p.step == 0 && p.id != footing.id);
        string header = BlueprintRules.PieceHeader(bp, states, corner, _ => 0, id => id);
        Assert.That(header, Does.StartWith(corner.name + " (Step 1 of 7: Foundation, 1 of 18 built)"));
    }

    [Test]
    public void TheCabinHasSevenStepsInOrder()
    {
        Assert.That(Cabin.stepNames, Is.EqualTo(new[] { "Foundation", "Floor", "Walls", "Gables", "Roof", "Front steps", "Door" }));
    }

    [Test]
    public void EveryPieceOfTheSpecIsThere()
    {
        BuildingBlueprint bp = Cabin;
        var expected = new Dictionary<string, int>
        {
            { "mod_footing_corner", 4 }, { "mod_footing", 8 }, { "mod_footing_side", 6 }, { "mod_floor", 12 },
            { "mod_log_wall_corner", 2 }, { "mod_log_wall_corner_mirror", 2 }, { "mod_door_wall", 1 }, { "mod_window_wall", 3 },
            { "mod_log_wall", 4 }, { "mod_window_wall_side", 2 }, { "mod_log_wall_side", 4 }, { "mod_gable_window_wall", 1 },
            { "mod_gable_wall", 1 }, { "mod_roof_frame", 1 }, { "mod_roof", 8 }, { "mod_gable_trim", 2 }, { "mod_front_steps", 1 },
            { "mod_cabin_door", 1 },
        };
        foreach (var kv in expected)
            Assert.That(bp.pieces.Count(p => p.artId == kv.Key), Is.EqualTo(kv.Value), kv.Key);
        Assert.That(bp.pieces.Count(p => !p.optional), Is.EqualTo(63), "63 required pieces");
        // The optional pieces are the add-ons: the fireplace (2026-12-19), then shutters, flower boxes and the porch (2026-12-26).
        Assert.That(bp.pieces.Where(p => p.optional).Select(p => p.addOn).Distinct(), Is.EquivalentTo(new[] { FireplaceRules.AddOn, "shutters", "flowerboxes", "porch" }));
        Assert.That(bp.pieces.Count(p => p.optional), Is.EqualTo(2 + 5 + 5 + 15), "fireplace 2, shutters 5, flower boxes 5, porch 15");
        Assert.That(bp.pieces.Select(p => p.id).Distinct().Count(), Is.EqualTo(63 + 27), "ids are unique");
    }

    [Test]
    public void TheDoorAndStepsSitOnTheFrontWall()
    {
        BuildingBlueprint bp = Cabin;
        Assert.That(Vector3.Distance(First(bp, "mod_door_wall").ringPosition, new Vector3(2.4f, 0f, 0f)), Is.LessThan(0.001f));
        Assert.That(Vector3.Distance(First(bp, "mod_front_steps").ringPosition, new Vector3(2.4f, 0f, 0f)), Is.LessThan(0.001f));
        Assert.That(Vector3.Distance(First(bp, "mod_cabin_door").ringPosition, new Vector3(1.895f, 0f, 0.37f)), Is.LessThan(0.001f));
    }

    [Test]
    public void AWallCannotBeStockedBeforeTheFloorIsDone()
    {
        BuildingBlueprint bp = Cabin;
        List<BlueprintPieceState> states = BlueprintRules.NewStates(bp);
        BlueprintPiece wall = First(bp, "mod_log_wall");
        BlueprintPieceState ws = BlueprintRules.StateFor(states, wall.id);
        Assert.That(BlueprintRules.Accepts(bp, states, wall, ws, "logs", 5), Is.EqualTo(0));
        Assert.That(BlueprintRules.NotYet(bp, wall, states), Is.EqualTo("Build the Foundation first"));

        BuildSteps(bp, states, 1);
        int need = BlueprintRules.StillNeeds(wall, ws, "logs");
        Assert.That(need, Is.GreaterThan(0));
        Assert.That(BlueprintRules.Accepts(bp, states, wall, ws, "logs", 5), Is.EqualTo(Mathf.Min(5, need)));
    }

    [Test]
    public void StockingStopsAtWhatThePieceNeeds()
    {
        BuildingBlueprint bp = Cabin;
        List<BlueprintPieceState> states = BlueprintRules.NewStates(bp);
        BuildSteps(bp, states, 1);
        BlueprintPiece wall = First(bp, "mod_log_wall");     // 1 log
        BlueprintPieceState ws = BlueprintRules.StateFor(states, wall.id);
        Assert.That(BlueprintRules.Accepts(bp, states, wall, ws, "logs", 3), Is.EqualTo(1));
        ws.stocked.Add(new BlueprintCost { itemId = "logs", count = 1 });
        Assert.That(BlueprintRules.Accepts(bp, states, wall, ws, "logs", 3), Is.EqualTo(0));
        Assert.That(BlueprintRules.FullyStocked(wall, ws), Is.True);
    }

    [Test]
    public void HammeringLocksThePiecesMaterials()
    {
        BuildingBlueprint bp = Cabin;
        List<BlueprintPieceState> states = BlueprintRules.NewStates(bp);
        BlueprintPiece footing = First(bp, "mod_footing");
        BlueprintPieceState fs = BlueprintRules.StateFor(states, footing.id);
        Assert.That(BlueprintRules.CanTakeBack(fs), Is.True);
        fs.progress = 0.01f;
        Assert.That(BlueprintRules.CanTakeBack(fs), Is.False);
        Assert.That(BlueprintRules.Accepts(bp, states, footing, fs, "stone", 1), Is.EqualTo(0));
        fs.progress = 0f;
        fs.built = true;
        Assert.That(BlueprintRules.CanTakeBack(fs), Is.False);
    }

    [Test]
    public void TheCabinIsCompleteWhenEveryRequiredPieceIsBuilt()
    {
        BuildingBlueprint bp = Cabin;
        List<BlueprintPieceState> states = BlueprintRules.NewStates(bp);
        BuildSteps(bp, states, 6);
        BlueprintRules.StateFor(states, First(bp, "mod_cabin_door").id).built = false;
        Assert.That(BlueprintRules.Complete(bp, states), Is.False);
        BlueprintRules.StateFor(states, First(bp, "mod_cabin_door").id).built = true;
        Assert.That(BlueprintRules.Complete(bp, states), Is.True);

        bp.pieces.Add(new BlueprintPiece { id = "porch", name = "Porch", step = 5, optional = true, cost = new List<BlueprintCost>() });
        states.Add(new BlueprintPieceState { id = "porch" });
        Assert.That(BlueprintRules.Complete(bp, states), Is.True, "an unbuilt optional piece never blocks completion");
    }

    [Test]
    public void TakingDownAHalfBuiltSiteRefundsFairly()
    {
        BuildingBlueprint bp = ScriptableObject.CreateInstance<BuildingBlueprint>();
        bp.stepNames = new[] { "One" };
        bp.pieces = new List<BlueprintPiece>
        {
            new BlueprintPiece { id = "a", step = 0, cost = new List<BlueprintCost> { new BlueprintCost { itemId = "logs", count = 2 }, new BlueprintCost { itemId = "clay", count = 1 } } },
            new BlueprintPiece { id = "b", step = 0, cost = new List<BlueprintCost> { new BlueprintCost { itemId = "stone", count = 3 } } },
        };
        var states = new List<BlueprintPieceState>
        {
            new BlueprintPieceState { id = "a", built = true },
            new BlueprintPieceState { id = "b", stocked = new List<BlueprintCost> { new BlueprintCost { itemId = "stone", count = 1 } } },
        };
        List<BlueprintCost> refund = BlueprintRules.Refund(bp, states);
        Assert.That(Total(refund, "logs"), Is.EqualTo(1));
        Assert.That(Total(refund, "stone"), Is.EqualTo(1));
        Assert.That(Total(refund, "clay"), Is.EqualTo(0), "half of 1 rounds down");
        Assert.That(refund.Select(c => c.itemId).Distinct().Count(), Is.EqualTo(refund.Count), "merged by item");
    }

    [Test]
    public void APiecesPromptIsShortAndSaysWhatItNeeds()
    {
        BuildingBlueprint bp = Cabin;
        List<BlueprintPieceState> states = BlueprintRules.NewStates(bp);
        System.Func<string, int> pack = id => 2;
        System.Func<string, string> name = id => char.ToUpper(id[0]) + id.Substring(1);

        BlueprintPiece wall = First(bp, "mod_log_wall");
        string notYet = BlueprintRules.PieceHeader(bp, states, wall, pack, name);
        Assert.That(notYet, Does.StartWith("Log Wall (Step 3 of 7: Walls, 0 of "));
        Assert.That(notYet, Does.Contain("Build the Foundation first"));

        BlueprintPiece footing = First(bp, "mod_footing");
        BlueprintPieceState fs = BlueprintRules.StateFor(states, footing.id);
        string shortOf = BlueprintRules.PieceHeader(bp, states, footing, pack, name);
        Assert.That(shortOf, Does.Contain("Stone"));

        fs.stocked.Add(new BlueprintCost { itemId = "stone", count = 1 });
        string ready = BlueprintRules.PieceHeader(bp, states, footing, pack, name);
        Assert.That(ready, Does.Contain("hold click with the Hammer to build it"));

        foreach (string h in new[] { notYet, shortOf, ready })
            Assert.That(h.Count(c => c == '\n'), Is.LessThanOrEqualTo(2), "at most 3 short lines: " + h);
    }

    [Test]
    public void APieceTakesThreeBlowsAndTheRoofFrameNine()
    {
        Assert.That(BlueprintRules.Blows(First(Cabin, "mod_log_wall")), Is.EqualTo(2));   // 2 a piece (Mike, 2026-12-18: 3 made the cabin too long to hammer)
        Assert.That(BlueprintRules.Blows(First(Cabin, "mod_roof_frame")), Is.EqualTo(6));   // weight 3
        Assert.That(BlueprintRules.Blows(First(Cabin, "mod_gable_wall")), Is.EqualTo(4));   // weight 2
    }

    [Test]
    public void HammeringAnUnstockedPieceDoesNothing()
    {
        BuildingBlueprint bp = Cabin;
        List<BlueprintPieceState> states = BlueprintRules.NewStates(bp);
        BlueprintPiece footing = First(bp, "mod_footing");
        BlueprintPieceState fs = BlueprintRules.StateFor(states, footing.id);
        Assert.That(BlueprintRules.TryBlow(bp, states, footing, fs, 1f, out bool finished), Is.False);
        Assert.That(fs.progress, Is.EqualTo(0f));

        BlueprintPiece wall = First(bp, "mod_log_wall");
        BlueprintPieceState ws = BlueprintRules.StateFor(states, wall.id);
        ws.stocked.Add(new BlueprintCost { itemId = "logs", count = 1 });
        Assert.That(BlueprintRules.TryBlow(bp, states, wall, ws, 1f, out _), Is.False, "its step isn't open yet");
        Assert.That(ws.progress, Is.EqualTo(0f));

        fs.stocked.Add(new BlueprintCost { itemId = "stone", count = 1 });
        for (int i = 0; i < BlueprintRules.BlowsPerPiece - 1; i++)   // every blow but the last (2 a piece since 2026-12-18)
        {
            Assert.That(BlueprintRules.TryBlow(bp, states, footing, fs, 1f, out finished), Is.True);
            Assert.That(finished, Is.False);
        }
        Assert.That(BlueprintRules.TryBlow(bp, states, footing, fs, 1f, out finished), Is.True);
        Assert.That(finished, Is.True, "the last blow builds it");
        Assert.That(fs.built, Is.True);
        Assert.That(fs.stocked, Is.Empty, "its materials are built in");
    }

    [Test]
    public void AFinishedModularCabinGivesHalfBack()
    {
        List<BlueprintCost> back = BlueprintRules.FinishedRefund(Cabin);
        Assert.That(Total(back, "logs"), Is.EqualTo(18));
        Assert.That(Total(back, "branches"), Is.EqualTo(11));
        Assert.That(Total(back, "stone"), Is.EqualTo(9));
        Assert.That(Total(back, "clay"), Is.EqualTo(3));
    }

    [Test]
    public void TheWholeCabinCostsAboutWhatTheSpecSays()
    {
        List<BlueprintCost> total = BlueprintRules.TotalCost(Cabin, false);
        Assert.That(Total(total, "logs"), Is.EqualTo(36));
        Assert.That(Total(total, "branches"), Is.EqualTo(22));
        Assert.That(Total(total, "stone"), Is.EqualTo(18));
        Assert.That(Total(total, "clay"), Is.EqualTo(6));
    }
}
