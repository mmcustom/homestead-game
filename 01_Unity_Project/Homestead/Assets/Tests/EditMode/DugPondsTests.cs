using System.Collections.Generic;
using NUnit.Framework;

// Dug ponds (2026-12-29): reshaping a pond keeps its water (a split shares it by cells, a join adds it), a new pond starts empty with the next number,
// and a saved pond is found again by its lowest point. PondRules (Homestead.Economy).
public class DugPondsTests
{
    static HashSet<int> Cells(int from, int count)
    {
        var s = new HashSet<int>();
        for (int i = 0; i < count; i++)
            s.Add(from + i);
        return s;
    }

    [Test]
    public void NewPondStartsEmptyAndNumbered()
    {
        int next = 3;
        var r = PondRules.CarryWater(new List<(string, HashSet<int>, float)>(), new List<HashSet<int>> { Cells(0, 20) }, ref next);
        Assert.That(r.Count, Is.EqualTo(1));
        Assert.That(r[0].name, Is.EqualTo("Dug pond 3"));
        Assert.That(r[0].volume, Is.EqualTo(0f));
        Assert.That(next, Is.EqualTo(4));
    }

    [Test]
    public void GrowingKeepsTheWater()
    {
        int next = 2;
        var before = new List<(string, HashSet<int>, float)> { ("Dug pond 1", Cells(0, 20), 5f) };
        var r = PondRules.CarryWater(before, new List<HashSet<int>> { Cells(0, 40) }, ref next);
        Assert.That(r[0].name, Is.EqualTo("Dug pond 1"));
        Assert.That(r[0].volume, Is.EqualTo(5f));
        Assert.That(next, Is.EqualTo(2));
    }

    [Test]
    public void SplitSharesTheWater()
    {
        int next = 2;
        var before = new List<(string, HashSet<int>, float)> { ("Dug pond 1", Cells(0, 40), 8f) };
        var r = PondRules.CarryWater(before, new List<HashSet<int>> { Cells(0, 30), Cells(31, 9) }, ref next);
        Assert.That(r[0].name, Is.EqualTo("Dug pond 1"));
        Assert.That(r[0].volume, Is.EqualTo(8f * 30f / 39f).Within(0.0001f));
        Assert.That(r[1].name, Is.EqualTo("Dug pond 2"));
        Assert.That(r[1].volume, Is.EqualTo(8f * 9f / 39f).Within(0.0001f));
    }

    [Test]
    public void JoinAddsTheWater()
    {
        int next = 3;
        var before = new List<(string, HashSet<int>, float)> { ("Dug pond 1", Cells(0, 20), 2f), ("Dug pond 2", Cells(30, 10), 1f) };
        var r = PondRules.CarryWater(before, new List<HashSet<int>> { Cells(0, 40) }, ref next);
        Assert.That(r.Count, Is.EqualTo(1));
        Assert.That(r[0].name, Is.EqualTo("Dug pond 1"));
        Assert.That(r[0].volume, Is.EqualTo(3f));
    }

    [Test]
    public void FilledInLosesItsWater()
    {
        int next = 2;
        var before = new List<(string, HashSet<int>, float)> { ("Dug pond 1", Cells(0, 20), 2f) };
        Assert.That(PondRules.CarryWater(before, new List<HashSet<int>>(), ref next), Is.Empty);
    }

    [Test]
    public void RestoreMatchesNearestLowestPoint()
    {
        const int res = 513;
        var saved = new List<(string, int)> { ("Dug pond 1", 100 * res + 100), ("Dug pond 2", 300 * res + 300) };
        Assert.That(PondRules.MatchSaved(saved, 100 * res + 102, res), Is.EqualTo(0));
        Assert.That(PondRules.MatchSaved(saved, 302 * res + 300, res), Is.EqualTo(1));
        Assert.That(PondRules.MatchSaved(saved, 100 * res + 104, res), Is.EqualTo(-1));
    }
}
