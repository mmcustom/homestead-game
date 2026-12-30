using NUnit.Framework;

// The creek rises and falls (2026-12-29, docs/superpowers/specs/2026-12-29-creek-rising-design.md; Mike: "run with it"): how high the water stands
// from the stream stage, how far it spreads, how it eases off at the spring and the Bass Hole, and the crossing margin. CreekRules (Homestead.Economy).
public class CreekRulesTests
{
    static float Rise(float mm) => CreekRules.Rise(mm, 15f, 25f);

    [Test]
    public void RiseFollowsTheStage()
    {
        Assert.That(Rise(0f), Is.EqualTo(0f));
        Assert.That(Rise(15f), Is.EqualTo(0f));
        Assert.That(Rise(20f), Is.EqualTo(0.15f).Within(0.0001f));
        Assert.That(Rise(25f), Is.EqualTo(0.3f).Within(0.0001f));
        Assert.That(Rise(35f), Is.EqualTo(0.65f).Within(0.0001f));
        Assert.That(Rise(45f), Is.EqualTo(1.0f).Within(0.0001f));
        Assert.That(Rise(60f), Is.EqualTo(1.0f).Within(0.0001f));
    }

    [Test]
    public void SheetWidensWithTheRise()
    {
        Assert.That(CreekRules.HalfWidth(1f, 0f), Is.EqualTo(1.6f).Within(0.0001f));
        Assert.That(CreekRules.HalfWidth(1f, 1f), Is.EqualTo(7f).Within(0.0001f));
        Assert.That(CreekRules.HalfWidth(1f, 0.5f), Is.EqualTo(4.3f).Within(0.0001f));
    }

    [Test]
    public void SpringEndDoesNotRise()
    {
        Assert.That(CreekRules.RiseAt(0f, 100f, 1f, 0f), Is.EqualTo(0f));
        Assert.That(CreekRules.RiseAt(5f, 100f, 1f, 0f), Is.EqualTo(0.5f).Within(0.0001f));
        Assert.That(CreekRules.RiseAt(20f, 100f, 1f, 0f), Is.EqualTo(1f).Within(0.0001f));
    }

    [Test]
    public void PondEndMeetsTheBassHole()
    {
        Assert.That(CreekRules.RiseAt(100f, 0f, 1f, 0.25f), Is.EqualTo(0.25f).Within(0.0001f));
        Assert.That(CreekRules.RiseAt(100f, 15f, 1f, 0.25f), Is.EqualTo(1f).Within(0.0001f));
        Assert.That(CreekRules.RiseAt(100f, 7.5f, 1f, 0.25f), Is.EqualTo(0.625f).Within(0.0001f));
    }

    [Test]
    public void MarginGrowsWithTheFlood()
    {
        Assert.That(CreekRules.CrossingMargin(1f, 0f), Is.EqualTo(1f).Within(0.0001f));
        Assert.That(CreekRules.CrossingMargin(1f, 1f), Is.EqualTo(6.4f).Within(0.0001f));
    }

    [Test]
    public void SummarySaysHowHigh()
    {
        Assert.That(CreekRules.RiseText(0.82f), Is.EqualTo(" It rose about 0.8 m."));
        Assert.That(CreekRules.RiseText(0.02f), Is.EqualTo(""));
    }
}
