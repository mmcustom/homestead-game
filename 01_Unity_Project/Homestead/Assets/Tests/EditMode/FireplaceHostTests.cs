using NUnit.Framework;

// The stone fireplace's fire (docs/superpowers/specs/2026-12-19-stone-fireplace-design.md): an open hearth of its own kind. The Fire Back,
// Cooking Crane and Damper & Fire Screen fit it; the Wood Stove (the cabin has its own spot) and the Stone Fire Ring don't. Pure (HearthRules).
public class FireplaceHostTests
{
    static HearthRules.Fit Fit(HearthRules.Piece p, HearthRules.Host h) => HearthRules.CanFit(p, 0, h, false, false, 0);

    [Test]
    public void TheOpenHearthPiecesFitIt()
    {
        Assert.That(Fit(HearthRules.Piece.FireBack, HearthRules.Host.Fireplace), Is.EqualTo(HearthRules.Fit.Ok));
        Assert.That(Fit(HearthRules.Piece.Screen, HearthRules.Host.Fireplace), Is.EqualTo(HearthRules.Fit.Ok));
        Assert.That(Fit(HearthRules.Piece.Crane, HearthRules.Host.Fireplace), Is.EqualTo(HearthRules.Fit.Ok));
    }

    [Test]
    public void TheStoveAndTheRingDont()
    {
        Assert.That(Fit(HearthRules.Piece.Stove, HearthRules.Host.Fireplace), Is.EqualTo(HearthRules.Fit.WrongFire));
        Assert.That(HearthRules.CanFit(HearthRules.Piece.Ring, 0, HearthRules.Host.Fireplace, false, false, 6), Is.EqualTo(HearthRules.Fit.WrongFire));
    }

    [Test]
    public void TheOldHearthIsUnchanged()
    {
        Assert.That(Fit(HearthRules.Piece.Stove, HearthRules.Host.Hearth), Is.EqualTo(HearthRules.Fit.Ok));
        Assert.That(Fit(HearthRules.Piece.FireBack, HearthRules.Host.Hearth), Is.EqualTo(HearthRules.Fit.Ok));
        Assert.That(Fit(HearthRules.Piece.FireBack, HearthRules.Host.Campfire), Is.EqualTo(HearthRules.Fit.WrongFire));
        Assert.That((int)HearthRules.Host.Fireplace, Is.EqualTo(4), "appended");
    }
}
