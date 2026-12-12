using System.Collections.Generic;
using NUnit.Framework;

// Fence Layout and Supply (05_Documentation/Game_Systems/Fence_Layout_and_Supply.md, Mike 2026-12-07): a whole fence line laid out at once, the last
// section stretched or shrunk to close it; the Split Rail Fence that keeps nothing out; costs and the supply order.
public class FenceLayoutRulesTests
{
    static FenceRules.Point P(float x, float z) => new FenceRules.Point(x, z);

    static FenceRules.Segment S(float ax, float az, float bx, float bz, FenceRules.Type type) =>
        new FenceRules.Segment { a = P(ax, az), b = P(bx, bz), type = type };

    static List<FenceRules.Segment> Ring(FenceRules.Type first, FenceRules.Type rest) => new List<FenceRules.Segment>
    {
        S(-2f, -2f, 2f, -2f, first),
        S(2f, -2f, 2f, 2f, rest),
        S(2f, 2f, -2f, 2f, rest),
        S(-2f, 2f, -2f, -2f, rest),
    };

    [Test]
    public void SplitRailIsWaistHighAndKeepsNothingOut()
    {
        Assert.That(FenceRules.Height(FenceRules.Type.SplitRail), Is.EqualTo(1.2f));
        Assert.That(FenceRules.DeerProof(FenceRules.Type.SplitRail), Is.False);
        FenceRules.Protection split = FenceRules.ProtectionAt(Ring(FenceRules.Type.SplitRail, FenceRules.Type.SplitRail), P(0f, 0f));
        Assert.That(split.rabbits, Is.False);
        Assert.That(split.deer, Is.False);
        FenceRules.Protection mixed = FenceRules.ProtectionAt(Ring(FenceRules.Type.SplitRail, FenceRules.Type.Deer), P(0f, 0f));
        Assert.That(mixed.rabbits, Is.False, "a split rail section is a gap to a rabbit");
        Assert.That(mixed.deer, Is.False);
        Assert.That(FenceRules.ProtectionAt(Ring(FenceRules.Type.Deer, FenceRules.Type.Deer), P(0f, 0f)).deer, Is.True, "deer fence still works");
    }

    [Test]
    public void GateBesideSplitRailIsSplitRailHeight()
    {
        Assert.That(FenceRules.GateHeight(false, false, true), Is.EqualTo(1.2f));
        Assert.That(FenceRules.GateHeight(true, false, true), Is.EqualTo(FenceRules.DeerHeight));
        Assert.That(FenceRules.GateHeight(false, true, true), Is.EqualTo(FenceRules.WattleHeight));
        Assert.That(FenceRules.GateHeight(false, false, false), Is.EqualTo(FenceRules.DeerHeight));
    }

    [Test]
    public void ARunAwayFromAnyEndIsOneFullSection()
    {
        List<FenceRules.Placement> run = FenceRules.Run(P(0f, 0f), P(10f, 0f), new List<FenceRules.Segment>(), null, FenceRules.Type.Wattle);
        Assert.That(run.Count, Is.EqualTo(1));
        Assert.That(run[0].length, Is.EqualTo(2.4f).Within(0.01f));
        Assert.That(run[0].x, Is.EqualTo(1.2f).Within(0.01f));
        Assert.That(run[0].z, Is.EqualTo(0f).Within(0.01f));
        Assert.That(run[0].closes, Is.False);
    }

    [Test]
    public void ARunCloseToAnEndIsFittedToIt()
    {
        var standing = new List<FenceRules.Segment> { S(3f, 0f, 3f, 2.4f, FenceRules.Type.Wattle) };
        List<FenceRules.Placement> run = FenceRules.Run(P(0f, 0f), P(2.9f, 0.1f), standing, null, FenceRules.Type.Wattle);
        Assert.That(run.Count, Is.EqualTo(1));
        Assert.That(run[0].closes, Is.True);
        Assert.That(run[0].length, Is.EqualTo(3.0f).Within(0.01f), "stretched");
    }

    [Test]
    public void ARunShrinksToAShortGap()
    {
        var standing = new List<FenceRules.Segment> { S(1f, 0f, 1f, 2.4f, FenceRules.Type.Wattle) };
        List<FenceRules.Placement> run = FenceRules.Run(P(0f, 0f), P(1f, 0f), standing, null, FenceRules.Type.Wattle);
        Assert.That(run.Count, Is.EqualTo(1));
        Assert.That(run[0].closes, Is.True);
        Assert.That(run[0].length, Is.EqualTo(1.0f).Within(0.01f), "shrunk");
    }

    [Test]
    public void ALongGapGetsFullSectionsThenAFittedOne()
    {
        List<FenceRules.Placement> run = FenceRules.Run(P(0f, 0f), P(7f, 0f), new List<FenceRules.Segment>(), P(7f, 0f), FenceRules.Type.Wattle);
        Assert.That(run.Count, Is.EqualTo(3));
        Assert.That(run[0].length, Is.EqualTo(2.4f).Within(0.01f));
        Assert.That(run[1].length, Is.EqualTo(2.4f).Within(0.01f));
        Assert.That(run[2].length, Is.EqualTo(2.2f).Within(0.01f));
        Assert.That(run[0].closes || run[1].closes, Is.False);
        Assert.That(run[2].closes, Is.True);
        Assert.That(run[2].x, Is.EqualTo(5.9f).Within(0.01f), "end to end along the line");
    }

    [Test]
    public void AGapUnderMinLengthIsNotFitted()
    {
        var standing = new List<FenceRules.Segment> { S(0.2f, 0f, 0.2f, 2.4f, FenceRules.Type.Wattle) };
        List<FenceRules.Placement> run = FenceRules.Run(P(0f, 0f), P(0.2f, 0f), standing, null, FenceRules.Type.Wattle);
        foreach (FenceRules.Placement p in run)
            Assert.That(p.closes, Is.False);
    }

    [Test]
    public void ARunNeverClosesOntoItsOwnStart()
    {
        // The line so far ends at (0,0); its own free end there is not a target, so aiming at it carries on the way the line runs.
        var standing = new List<FenceRules.Segment> { S(-2.4f, 0f, 0f, 0f, FenceRules.Type.Wattle) };
        List<FenceRules.Placement> run = FenceRules.Run(P(0f, 0f), P(0f, 0f), standing, null, FenceRules.Type.Wattle);
        Assert.That(run.Count, Is.EqualTo(1));
        Assert.That(run[0].closes, Is.False);
        Assert.That(run[0].x, Is.EqualTo(1.2f).Within(0.01f), "carries on along +X");
    }

    static string CostText(FenceRules.Type type, FenceRules.Type line)
    {
        var parts = new List<string>();
        foreach (FenceRules.Cost c in FenceRules.CostOf(type, line))
            parts.Add($"{c.count} {c.itemId}");
        return string.Join(", ", parts);
    }

    [Test]
    public void GatesCostWhatTheirLineIsMadeOf()
    {
        Assert.That(CostText(FenceRules.Type.Wattle, FenceRules.Type.Wattle), Is.EqualTo("4 sticks, 6 branches"));
        Assert.That(CostText(FenceRules.Type.Deer, FenceRules.Type.Deer), Is.EqualTo("1 logs, 1 wire_mesh"));
        Assert.That(CostText(FenceRules.Type.SplitRail, FenceRules.Type.SplitRail), Is.EqualTo("2 logs"));
        Assert.That(CostText(FenceRules.Type.Gate, FenceRules.Type.SplitRail), Is.EqualTo("2 logs, 1 cordage"));
        Assert.That(CostText(FenceRules.Type.Gate, FenceRules.Type.Deer), Is.EqualTo("2 lumber, 1 cordage"));
        Assert.That(CostText(FenceRules.Type.Gate, FenceRules.Type.Wattle), Is.EqualTo("2 lumber, 1 cordage"));
    }

    [Test]
    public void ThePackIsUsedFirstThenSuppliesThenBarns()
    {
        Assert.That(FenceRules.SupplyTake(5, 1, new List<int> { 2, 9 }, new List<int> { 9 }), Is.EqualTo(new[] { 1, 2, 2, 0 }));
        Assert.That(FenceRules.SupplyTake(5, 0, new List<int>(), new List<int> { 3 }), Is.EqualTo(new[] { 0, 3 }), "short: only what there is");
        Assert.That(FenceRules.SupplyItems, Is.EquivalentTo(new[] { "sticks", "branches", "logs", "lumber", "cordage", "wire_mesh" }));
    }

    [Test]
    public void SectionsTakeSixBlowsAndGatesEight()
    {
        Assert.That(FenceRules.SectionBlows, Is.EqualTo(6));
        Assert.That(FenceRules.GateBlows, Is.EqualTo(8));
    }
}
