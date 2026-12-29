using NUnit.Framework;

// The Bass Hole rises and falls (2026-12-29): its surface offset from its level, and how much of it each vertex takes. BassHoleRules (Homestead.Economy).
public class BassHoleRulesTests
{
    [Test] public void FullIsToday() => Assert.That(BassHoleRules.Offset(1f, false), Is.EqualTo(0f));
    [Test] public void FloorIsAMetreDown() => Assert.That(BassHoleRules.Offset(0.35f, false), Is.EqualTo(-0.975f).Within(0.0001f));
    [Test] public void OverflowIsAQuarterUp() => Assert.That(BassHoleRules.Offset(1f, true), Is.EqualTo(0.25f));
    [Test] public void JoinNeverMoves() => Assert.That(BassHoleRules.Weight(0f, 10f, false), Is.EqualTo(0f));

    [Test]
    public void ShoreEdgeStaysOnTheBankWhenRising()
    {
        Assert.That(BassHoleRules.Weight(10f, 0f, true), Is.EqualTo(0f));
        Assert.That(BassHoleRules.Weight(10f, 0f, false), Is.EqualTo(1f));
        Assert.That(BassHoleRules.Weight(3f, 10f, false), Is.EqualTo(0.5f).Within(0.0001f));
    }
}
