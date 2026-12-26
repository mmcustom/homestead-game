using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Window shutters on the modular Small Cabin (docs/superpowers/plans/2026-12-26-cabin-addons.md, Task 3): E opens and closes a pair, all
// built pairs closed keep the cabin 1 degree warmer in the cold, they save, and nothing hangs on the window the fireplace replaces.
public class ShutterTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static BuildingBlueprint Bp() => SmallCabinBlueprint.Default();

    static List<BlueprintPieceState> Finished(BuildingBlueprint bp)
    {
        List<BlueprintPieceState> states = BlueprintRules.NewStates(bp);
        foreach (BlueprintPiece p in bp.pieces)
            if (!p.optional)
                BlueprintRules.StateFor(states, p.id).built = true;
        return states;
    }

    static BlueprintPieceState S(List<BlueprintPieceState> states, string id) => BlueprintRules.StateFor(states, id);

    [Test]
    public void AllClosedNeedsABuiltPairAndEveryBuiltPairClosed()
    {
        BuildingBlueprint bp = Bp();
        List<BlueprintPieceState> states = Finished(bp);
        Assert.That(ShutterStates.AllClosed(bp, states), Is.False, "none built");
        S(states, "shutters_front_0").built = true;
        S(states, "shutters_front_3").built = true;
        S(states, "shutters_front_0").closed = true;
        Assert.That(ShutterStates.AllClosed(bp, states), Is.False, "one pair still open");
        S(states, "shutters_front_3").closed = true;
        Assert.That(ShutterStates.AllClosed(bp, states), Is.True);
        S(states, "shutters_back_1").stocked.Add(new BlueprintCost { itemId = "lumber", count = 1 });
        Assert.That(ShutterStates.AllClosed(bp, states), Is.True, "an unbuilt pair doesn't matter");
    }

    [Test]
    public void ClosedShuttersLiftColdAirOneDegree()
    {
        Assert.That(ShutterRules.AirWithShutters(5f, true), Is.EqualTo(6f));
        Assert.That(ShutterRules.AirWithShutters(5f, false), Is.EqualTo(5f));
        Assert.That(ShutterRules.AirWithShutters(20f, true), Is.EqualTo(20f), "no help in warm weather");
    }

    [Test]
    public void ClosedSurvivesRoundTrip()
    {
        var s = new BlueprintPieceState { id = "shutters_front_0", built = true, closed = true };
        Assert.That(JsonUtility.FromJson<BlueprintPieceState>(JsonUtility.ToJson(s)).closed, Is.True);
    }

    [Test]
    public void RelaidShuttersStartOpen()
    {
        BuildingBlueprint bp = Bp();
        List<BlueprintPieceState> states = Finished(bp);
        S(states, "shutters_left_1").built = true;
        S(states, "shutters_left_1").closed = true;
        BlueprintRules.ResetAddOn(bp, states, ShutterRules.AddOn);
        Assert.That(S(states, "shutters_left_1").closed, Is.False);
    }

    [Test]
    public void FireplaceRefusedOverRightWindowPieces()
    {
        BuildingBlueprint bp = Bp();
        List<BlueprintPieceState> states = Finished(bp);
        Assert.That(ShutterStates.SomethingOnWindow(bp, states, FireplaceRules.ReplacedWall), Is.False);
        S(states, "shutters_right_1").stocked.Add(new BlueprintCost { itemId = "lumber", count = 1 });
        Assert.That(ShutterStates.SomethingOnWindow(bp, states, FireplaceRules.ReplacedWall), Is.True, "stocked counts");
        S(states, "shutters_right_1").stocked.Clear();
        S(states, "flowerbox_right_1").built = true;
        Assert.That(ShutterStates.SomethingOnWindow(bp, states, FireplaceRules.ReplacedWall), Is.True, "a flower box counts too");
        string can = SourceText("Scripts/Managers/WoodManager.cs");
        StringAssert.Contains("ShutterStates.SomethingOnWindow(BlueprintOf(house), house.blueprintPieces, FireplaceRules.ReplacedWall) ? ShutterRules.RightWindowTaken", can);
    }

    [Test]
    public void HammerTakesDownOthersToggle()
    {
        Assert.That(ShutterRules.PromptFor(true, false), Is.EqualTo(""), "the Hammer offers take-down (BlueprintPieceView)");
        Assert.That(ShutterRules.PromptFor(false, true), Is.EqualTo(ShutterRules.PromptOpen));
        Assert.That(ShutterRules.PromptFor(false, false), Is.EqualTo(ShutterRules.PromptClose));
    }

    [Test]
    public void TheCabinAirUsesTheShutters()
    {
        string heat = SourceText("Scripts/World/CabinHeat.cs");
        StringAssert.Contains("ShutterRules.AirWithShutters(", heat);
        string site = SourceText("Scripts/World/BlueprintSiteView.cs");
        StringAssert.Contains("AddComponent<ShutterView>()", site, "built shutters swing");
    }

    [Test]
    public void ShutterArtHasTwoLeaves()
    {
        foreach (string id in new[] { "mod_window_shutters", "mod_window_shutters_side" })
        {
            GameObject prefab = Resources.Load<GameObject>("Art/Modular/" + id);
            Assert.That(prefab, Is.Not.Null, id);
            Transform left = FindDeep(prefab.transform, "LeafLeft"), right = FindDeep(prefab.transform, "LeafRight");
            Assert.That(left, Is.Not.Null, id + ": LeafLeft");
            Assert.That(right, Is.Not.Null, id + ": LeafRight");
            int tris = 0;
            foreach (MeshFilter mf in prefab.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null)
                    tris += (int)(mf.sharedMesh.GetIndexCount(0) / 3);
            Assert.That(tris, Is.LessThan(12000), id + ": triangles");
            Assert.That(prefab.GetComponentInChildren<Collider>(true), Is.Not.Null, id + ": can be aimed at");
        }
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name)
            return t;
        foreach (Transform c in t)
        {
            Transform f = FindDeep(c, name);
            if (f != null)
                return f;
        }
        return null;
    }

    // Final review (2026-12-26): with the Fireplace laid out first, shutters or a flower box built on its window vanished when the hearth
    // went in. The hearth now waits while anything is built or stocked on that window.
    [Test]
    public void TheHearthWaitsWhileSomethingIsOnItsWindow()
    {
        BuildingBlueprint bp = SmallCabinBlueprint.Default();
        List<BlueprintPieceState> states = BlueprintRules.NewStates(bp);
        foreach (BlueprintPiece p in bp.pieces.Where(p => !p.optional))
            BlueprintRules.StateFor(states, p.id).built = true;
        BlueprintPiece hearth = bp.pieces.First(p => p.addOn == "fireplace" && !string.IsNullOrEmpty(p.replaces));
        BlueprintPiece shutters = bp.pieces.First(p => p.addOn == ShutterRules.AddOn && p.hangsOn == hearth.replaces);
        BlueprintPiece box = bp.pieces.First(p => p.addOn == FlowerBoxRules.AddOn && p.hangsOn == hearth.replaces);
        Assert.That(BlueprintRules.StepOpen(bp, states, hearth), Is.True, "nothing on the window");
        BlueprintRules.StateFor(states, shutters.id).built = true;
        Assert.That(BlueprintRules.StepOpen(bp, states, hearth), Is.False, "built shutters");
        Assert.That(BlueprintRules.NotYet(bp, hearth, states), Is.EqualTo(ShutterRules.RightWindowTaken));
        BlueprintRules.StateFor(states, shutters.id).built = false;
        BlueprintRules.StateFor(states, box.id).stocked = new List<BlueprintCost> { new BlueprintCost { itemId = "logs", count = 1 } };
        Assert.That(BlueprintRules.StepOpen(bp, states, hearth), Is.False, "a stocked flower box");
    }}
