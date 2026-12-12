using NUnit.Framework;

// Step ladders (docs/superpowers/specs/2026-12-12-step-ladders-design.md): the pure numbers. Wooden, 6, 8 and 10 ft; crafted at the
// Workshop bench or bought at the Trading Post; you stand 2 ft below the top.
public class LadderRulesTests
{
    [Test]
    public void ThreeSizes()
    {
        Assert.That(LadderRules.SizesFt, Is.EqualTo(new[] { 6, 8, 10 }));
        Assert.That(LadderRules.IdFor(8), Is.EqualTo("step_ladder_8ft"));
        Assert.That(LadderRules.FeetOf("step_ladder_10ft"), Is.EqualTo(10));
        Assert.That(LadderRules.FeetOf("lumber"), Is.EqualTo(0));
        Assert.That(LadderRules.NameFor(6), Is.EqualTo("Step Ladder (6 ft)"));
    }

    [Test]
    public void YouStandTwoFeetBelowTheTop()
    {
        Assert.That(LadderRules.StandHeight(6), Is.EqualTo(1.219f).Within(0.001f));
        Assert.That(LadderRules.StandHeight(8), Is.EqualTo(1.829f).Within(0.001f));
        Assert.That(LadderRules.StandHeight(10), Is.EqualTo(2.438f).Within(0.001f));
    }

    [Test]
    public void TheFrontRailsSlope()
    {
        Assert.That(LadderRules.TreadZ(8, 0f), Is.EqualTo(-0.45f).Within(0.0001f));
        Assert.That(LadderRules.TreadZ(8, LadderRules.HeightMetres(8)), Is.EqualTo(-0.05f).Within(0.0001f));
        Assert.That(LadderRules.TreadZ(8, LadderRules.HeightMetres(8) / 2f), Is.EqualTo(-0.25f).Within(0.0001f));
    }

    [Test]
    public void CostsAndPrices()
    {
        Assert.That(new[] { LadderRules.WeightKg(6), LadderRules.WeightKg(8), LadderRules.WeightKg(10) }, Is.EqualTo(new[] { 6f, 8f, 11f }));
        Assert.That(new[] { LadderRules.Lumber(6), LadderRules.Lumber(8), LadderRules.Lumber(10) }, Is.EqualTo(new[] { 3, 4, 5 }));
        Assert.That(new[] { LadderRules.Nails(6), LadderRules.Nails(8), LadderRules.Nails(10) }, Is.EqualTo(new[] { 1, 1, 2 }));
        Assert.That(new[] { LadderRules.StoreCents(6), LadderRules.StoreCents(8), LadderRules.StoreCents(10) }, Is.EqualTo(new[] { 7000L, 8000L, 13000L }));
        Assert.That(new[] { LadderRules.SellCents(6), LadderRules.SellCents(8), LadderRules.SellCents(10) }, Is.EqualTo(new[] { 2800L, 3200L, 5200L }));
        foreach (int f in LadderRules.SizesFt)
            Assert.That(LadderRules.StoreCents(f), Is.GreaterThan(LadderRules.Lumber(f) * 800L + LadderRules.Nails(f) * 4000L), f + " ft");
    }

    [Test]
    public void FeetMustBeFairlyLevel()
    {
        Assert.That(LadderRules.FeetLevelEnough(10.3f, 10.0f), Is.True);
        Assert.That(LadderRules.FeetLevelEnough(10.31f, 10.0f), Is.False);
    }
}
