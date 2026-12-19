using NUnit.Framework;
using UnityEngine;

// The stone Fireplace & Chimney (docs/superpowers/specs/2026-12-19-stone-fireplace-design.md): its rules and its two add-on pieces in the
// Small Cabin's blueprint, both the built-in default and the saved asset. Pure.
public class FireplaceRulesTests
{
    static void CheckPieces(BuildingBlueprint bp)
    {
        BlueprintPiece wall = bp.pieces.Find(p => p.id == FireplaceRules.ReplacedWall);
        BlueprintPiece hearth = bp.pieces.Find(p => p.id == FireplaceRules.HearthId);
        BlueprintPiece chimney = bp.pieces.Find(p => p.id == FireplaceRules.ChimneyId);
        Assert.That(wall, Is.Not.Null);
        Assert.That(hearth, Is.Not.Null, "Hearth & Firebox");
        Assert.That(chimney, Is.Not.Null, "Chimney");
        foreach (BlueprintPiece p in new[] { hearth, chimney })
        {
            Assert.That(p.optional, Is.True);
            Assert.That(p.addOn, Is.EqualTo(FireplaceRules.AddOn));
            Assert.That(p.ringPosition.x, Is.EqualTo(wall.ringPosition.x).Within(1e-3f), "on the right wall");
            Assert.That(p.ringPosition.y, Is.EqualTo(wall.ringPosition.y).Within(1e-3f), "centred on its middle section");
            Assert.That(p.blowWeight, Is.EqualTo(FireplaceRules.BlowWeight));
        }
        Assert.That(hearth.step, Is.LessThan(chimney.step), "the chimney after the hearth");
        Assert.That(hearth.name, Is.EqualTo("Hearth & Firebox"));
        Assert.That(chimney.name, Is.EqualTo("Chimney"));
        Assert.That(hearth.replaces, Is.EqualTo("wall_right_1"), "the window wall gives way to the fireplace wall");
        Assert.That(BlueprintRules.Needs(hearth, "stone"), Is.EqualTo(8));
        Assert.That(BlueprintRules.Needs(hearth, "clay"), Is.EqualTo(3));
        Assert.That(BlueprintRules.Needs(chimney, "stone"), Is.EqualTo(8));
        Assert.That(BlueprintRules.Needs(chimney, "clay"), Is.EqualTo(2));
    }

    [Test]
    public void TheCabinBlueprintHasTheTwoFireplacePieces() => CheckPieces(SmallCabinBlueprint.Default());

    [Test]
    public void TheSavedAssetHasThemToo() => CheckPieces(SmallCabinBlueprint.Load());

    [Test]
    public void TheCabinStillFinishesWithoutThem()
    {
        BuildingBlueprint bp = SmallCabinBlueprint.Default();
        var states = BlueprintRules.NewStates(bp);
        foreach (BlueprintPiece p in bp.pieces)
            if (!p.optional)
                BlueprintRules.StateFor(states, p.id).built = true;
        Assert.That(BlueprintRules.Complete(bp, states), Is.True);
        Assert.That(BlueprintRules.AddOnComplete(bp, states, FireplaceRules.AddOn), Is.False);
        Assert.That(BlueprintRules.StepOpen(bp, states, bp.pieces.Find(p => p.id == FireplaceRules.HearthId)), Is.True);
        Assert.That(BlueprintRules.StepOpen(bp, states, bp.pieces.Find(p => p.id == FireplaceRules.ChimneyId)), Is.False);
    }

    [Test]
    public void TheFireBurnsInTheFireboxFacingIn()
    {
        Assert.That(FireplaceRules.FireX, Is.InRange(3.3f, 3.8f), "in the stone firebox, outside the right wall (inside face 3.0, outside 3.3)");
        Assert.That(FireplaceRules.FireZ, Is.EqualTo(0f));
        Assert.That(FireplaceRules.FireYaw, Is.EqualTo(-90f), "facing the room");
        Assert.That(FireplaceRules.ChimneyAboveRidge, Is.InRange(0.5f, 1f));
    }

    [Test]
    public void TheWordsAreSet()
    {
        Assert.That(FireplaceRules.Name, Is.EqualTo("Fireplace & Chimney"));
        Assert.That(FireplaceRules.Built, Is.EqualTo("Fireplace built - feed it with R and light it with E."));
        Assert.That(FireplaceRules.TakeDownLit, Is.EqualTo("Take down the fireplace (put the fire out first)"));
        Assert.That(FireplaceRules.TakeDownOut, Is.EqualTo("Take down the fireplace (gives back half its stone)"));
        Assert.That(FireplaceRules.DismantleLit, Is.EqualTo("Can't dismantle the Small Cabin - let the fireplace burn out first."));
    }
}
