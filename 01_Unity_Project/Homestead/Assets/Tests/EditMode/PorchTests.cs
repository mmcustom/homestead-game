using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// The covered porch along the cabin's front (docs/superpowers/plans/2026-12-26-cabin-addons.md, Task 5): its steps take over from the
// front steps only once built, and its art can be walked on, climbed and stood under.
public class PorchTests
{
    static BuildingBlueprint Bp() => SmallCabinBlueprint.Default();

    static List<BlueprintPieceState> Finished(BuildingBlueprint bp)
    {
        List<BlueprintPieceState> states = BlueprintRules.NewStates(bp);
        foreach (BlueprintPiece p in bp.pieces.Where(p => !p.optional))
            BlueprintRules.StateFor(states, p.id).built = true;
        return states;
    }

    [Test]
    public void TakingThePorchDownBringsTheFrontStepsBack()
    {
        BuildingBlueprint bp = Bp();
        List<BlueprintPieceState> states = Finished(bp);
        foreach (BlueprintPiece p in bp.pieces.Where(p => p.addOn == PorchRules.AddOn))
            BlueprintRules.StateFor(states, p.id).built = true;
        Assert.That(BlueprintRules.IsReplaced(bp, states, "front_steps"), Is.True);
        BlueprintRules.ResetAddOn(bp, states, PorchRules.AddOn);
        Assert.That(BlueprintRules.IsReplaced(bp, states, "front_steps"), Is.False);
    }

    [Test]
    public void HalfBuiltPorchKeepsTheFrontSteps()
    {
        BuildingBlueprint bp = Bp();
        List<BlueprintPieceState> states = Finished(bp);
        foreach (BlueprintPiece p in bp.pieces.Where(p => p.addOn == PorchRules.AddOn && p.id.StartsWith("porch_deck")))
            BlueprintRules.StateFor(states, p.id).built = true;
        Assert.That(BlueprintRules.IsReplaced(bp, states, "front_steps"), Is.False);
    }

    [Test]
    public void PorchFitsUnderTheCabinRoofAndItsFootprint()
    {
        // The cabin's front eave is only about 2.35 m above its base, so the porch roof laps onto the cabin roof and its front edge stands
        // on posts high enough to walk under (2026-12-26).
        // Mike's playtest (2026-12-26): the roof floated above the cabin's; it now runs 0.3 m up under the shingles at 9 degrees, its posts 2.13 m up.
        Assert.That(PorchRules.RoofLowAboveDeck, Is.EqualTo(2.13f).Within(0.001f));
        BlueprintPiece steps = Bp().pieces.First(p => p.id == PorchRules.StepsId);
        Assert.That(PorchRules.FootprintDepth, Is.GreaterThanOrEqualTo(-steps.ringPosition.y + PorchRules.StepsRun), "the steps' run is kept clear");
    }

    [Test]
    public void PorchArtHasColliders()
    {
        foreach (string id in new[] { "mod_porch_deck", "mod_porch_steps", "mod_porch_roof" })
        {
            GameObject prefab = Resources.Load<GameObject>("Art/Modular/" + id);
            Assert.That(prefab, Is.Not.Null, id);
            Assert.That(prefab.GetComponentsInChildren<Collider>(true).Any(c => !c.isTrigger), Is.True, id + ": a solid collider");
        }
        GameObject stepsArt = Resources.Load<GameObject>("Art/Modular/mod_porch_steps");
        Assert.That(stepsArt.GetComponentsInChildren<MeshCollider>(true), Is.Empty, "the steps are a smooth ramp, not their treads");
        Assert.That(stepsArt.GetComponentsInChildren<BoxCollider>(true).Any(b =>
        {
            float tilt = Vector3.Angle(b.transform.up, Vector3.up);
            return tilt >= 20f && tilt <= 45f;
        }), Is.True, "a ramp tilted 20 to 45 degrees");
        foreach (string id in new[] { "mod_porch_deck", "mod_porch_post", "mod_porch_roof", "mod_porch_rail_end", "mod_porch_rail_short",
                                      "mod_porch_rail_long", "mod_porch_steps" })
        {
            GameObject prefab = Resources.Load<GameObject>("Art/Modular/" + id);
            Assert.That(prefab, Is.Not.Null, id);
            int tris = 0;
            foreach (MeshFilter mf in prefab.GetComponentsInChildren<MeshFilter>(true))
                for (int s = 0; s < mf.sharedMesh.subMeshCount; s++)
                    tris += (int)(mf.sharedMesh.GetIndexCount(s) / 3);
            Assert.That(tris, Is.LessThanOrEqualTo(21000), id + ": triangles");
        }
    }

    [Test]
    public void PorchRoofRunsUpUnderTheCabinShinglesAndTheStepsHaveFullRails()
    {
        GameObject roof = Resources.Load<GameObject>("Art/Modular/mod_porch_roof");
        Bounds b = new Bounds();
        bool any = false;
        foreach (Renderer r in roof.GetComponentsInChildren<Renderer>(true))
        {
            Bounds rb = r.bounds;
            if (!any) { b = rb; any = true; } else b.Encapsulate(rb);
        }
        Assert.That(b.max.z, Is.GreaterThan(1.2f), "its back edge reaches 0.3 m past the wall, under the cabin's shingles");
        BoxCollider cover = roof.GetComponentsInChildren<BoxCollider>(true).Single();
        Assert.That(Vector3.Angle(cover.transform.up, Vector3.up), Is.EqualTo(9f).Within(0.5f));
        GameObject steps = Resources.Load<GameObject>("Art/Modular/mod_porch_steps");
        var mats = steps.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Select(m => m.name).ToList();
        CollectionAssert.Contains(mats, "mod_porch_steps_rail", "full handrails from the stair handrail model");
    }

    // Final review (2026-12-26): the deck covers the front steps and stands ~1.2 m up, so a deck built before its steps shut the player out of
    // the door. The steps come first, and the front steps stay until the middle deck section joins the porch steps to the door.
    [Test]
    public void TheStepsComeFirstThenDeckPostsRoofAndRailings()
    {
        List<BlueprintPiece> porch = Bp().pieces.Where(p => p.addOn == PorchRules.AddOn).ToList();
        Assert.That(porch.First(p => p.id == PorchRules.StepsId).step, Is.EqualTo(0));
        Assert.That(porch.Where(p => p.id.StartsWith("porch_deck_")).Select(p => p.step).Distinct(), Is.EqualTo(new[] { 1 }));
        Assert.That(porch.Where(p => p.id.StartsWith("porch_post_")).Select(p => p.step).Distinct(), Is.EqualTo(new[] { 2 }));
        Assert.That(porch.Where(p => p.id.StartsWith("porch_roof_")).Select(p => p.step).Distinct(), Is.EqualTo(new[] { 3 }));
        Assert.That(porch.Where(p => p.id.StartsWith("porch_rail_")).Select(p => p.step).Distinct(), Is.EqualTo(new[] { 4 }));
    }

    [Test]
    public void FrontStepsStayUntilTheDeckReachesThePorchSteps()
    {
        BuildingBlueprint bp = Bp();
        List<BlueprintPieceState> states = Finished(bp);
        BlueprintRules.StateFor(states, PorchRules.StepsId).built = true;
        Assert.That(BlueprintRules.IsReplaced(bp, states, "front_steps"), Is.False, "porch steps alone: the front steps still reach the door");
        BlueprintRules.StateFor(states, "porch_deck_1").built = true;
        Assert.That(BlueprintRules.IsReplaced(bp, states, "front_steps"), Is.True, "steps and the middle deck: the porch reaches the door");
        BlueprintRules.StateFor(states, PorchRules.StepsId).built = false;
        Assert.That(BlueprintRules.IsReplaced(bp, states, "front_steps"), Is.False);
    }

    [Test]
    public void AnOlderAssetTakesTheCodesPorchOrderButKeepsItsCosts()
    {
        BuildingBlueprint saved = Bp();
        BlueprintPiece steps = saved.pieces.First(p => p.id == PorchRules.StepsId);
        steps.step = 3;
        steps.replacesWith = null;
        steps.cost = new List<BlueprintCost> { new BlueprintCost { itemId = "logs", count = 9 } };
        SmallCabinBlueprint.WithAddOns(saved);
        Assert.That(steps.step, Is.EqualTo(0));
        Assert.That(steps.replacesWith, Is.EqualTo("porch_deck_1"));
        Assert.That(steps.cost.Single().count, Is.EqualTo(9), "Mike's tuned cost stays");
        Assert.That(SmallCabinBlueprint.Load().pieces.First(p => p.id == PorchRules.StepsId).step, Is.EqualTo(0), "the saved asset");
    }}
