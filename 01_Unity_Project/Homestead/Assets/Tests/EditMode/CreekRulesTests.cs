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
        Assert.That(CreekRules.RiseAt(0f, 100f, 1f), Is.EqualTo(0f));
        Assert.That(CreekRules.RiseAt(5f, 100f, 1f), Is.EqualTo(0.5f).Within(0.0001f));
        Assert.That(CreekRules.RiseAt(20f, 100f, 1f), Is.EqualTo(1f).Within(0.0001f));
    }

    [Test]
    public void MarginGrowsWithTheFlood()
    {
        Assert.That(CreekRules.CrossingMargin(1f, 0f), Is.EqualTo(1f).Within(0.0001f));
        Assert.That(CreekRules.CrossingMargin(1f, 1f), Is.EqualTo(6.4f).Within(0.0001f));
    }

    // --- The sheet (Task 2) ---

    static (System.Collections.Generic.List<(float x, float y, float z)> v, System.Collections.Generic.List<int> t) Sheet(int n, float rise, int across)
    {
        var path = new System.Collections.Generic.List<(float, float)>();
        var halfs = new System.Collections.Generic.List<float>();
        var heights = new System.Collections.Generic.List<float>();
        var rises = new System.Collections.Generic.List<float>();
        for (int i = 0; i < n; i++) { path.Add((0f, i)); halfs.Add(1f); heights.Add(5f); rises.Add(rise); }
        return CreekRules.Sheet(path, halfs, heights, rises, across);
    }

    [Test]
    public void CalmSheetIsTodaysStrip()
    {
        var (v, _) = Sheet(2, 0f, 2);
        Assert.That(v.Count, Is.EqualTo(4));
        foreach (var p in v)
        {
            Assert.That(System.Math.Abs(p.x), Is.EqualTo(1.6f).Within(0.0001f));
            Assert.That(p.y, Is.EqualTo(5f));
        }
    }

    [Test]
    public void FloodSheetIsWiderAndHigher()
    {
        var (v, _) = Sheet(2, 1f, 2);
        foreach (var p in v)
        {
            Assert.That(System.Math.Abs(p.x), Is.EqualTo(7f).Within(0.0001f));
            Assert.That(p.y, Is.EqualTo(6f).Within(0.0001f));
        }
    }

    [Test]
    public void SheetHasQuadsBetweenSections()
    {
        var (v, t) = Sheet(3, 0f, 3);
        Assert.That(v.Count, Is.EqualTo(9));
        Assert.That(t.Count, Is.EqualTo(24));
    }

    [Test]
    public void SheetFacesUp()
    {
        var (v, t) = Sheet(2, 0f, 2);
        var a = v[t[0]]; var b = v[t[1]]; var c = v[t[2]];
        float ux = b.x - a.x, uz = b.z - a.z, wx = c.x - a.x, wz = c.z - a.z;
        Assert.That(uz * wx - ux * wz, Is.GreaterThan(0f), "the normal's y (cross of b-a and c-a) points up");
    }

    [Test]
    public void SummarySaysHowHigh()
    {
        Assert.That(CreekRules.RiseText(0.82f), Is.EqualTo(" It rose about 0.8 m."));
        Assert.That(CreekRules.RiseText(0.02f), Is.EqualTo(""));
    }

    // Loose ends (2027-01-01): a Fish Trap can't go in the floodwater past the calm creek's reach.
    [Test]
    public void FloodwaterIsPastTheCalmReach()
    {
        Assert.That(CreekRules.IsFloodwater(1.5f, 1f), Is.False);   // calm reach 1.6 m
        Assert.That(CreekRules.IsFloodwater(1.7f, 1f), Is.True);
        Assert.That(CreekRules.IsFloodwater(5f, 1f), Is.True);
    }

    // Loose ends (2027-01-01): the ripples run downstream, gather pace below the spring, speed up in a flood, and slow over the banks.
    [Test]
    public void FlowRunsDownstreamAndQuickensInAFlood()
    {
        var path = new[] { (0f, 0f), (0f, 10f), (0f, 20f) };
        var fromSpring = new[] { 0f, 10f, 20f };
        var flow = CreekRules.Flow(path, fromSpring, new[] { 0f, 0f, 0f }, 3);
        Assert.That(flow.Count, Is.EqualTo(9));
        Assert.That(flow[4].dx, Is.EqualTo(0f).Within(0.0001f));
        Assert.That(flow[4].dz, Is.EqualTo(1f).Within(0.0001f));                                    // downstream is +z here
        Assert.That(flow[4].speed, Is.EqualTo(CreekRules.FlowSpeed).Within(0.0001f));              // mid-channel, calm
        Assert.That(flow[1].speed, Is.LessThan(flow[4].speed));                                      // just below the spring
        Assert.That(flow[3].speed, Is.LessThan(flow[4].speed));                                      // over the bank
        var flood = CreekRules.Flow(path, fromSpring, new[] { 0f, 1f, 1f }, 3);
        Assert.That(flood[4].speed, Is.EqualTo(CreekRules.FlowSpeed * CreekRules.FlowAtFullFlood).Within(0.0001f));
    }
}
