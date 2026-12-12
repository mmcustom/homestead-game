using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Mike's tree species and their stumps (2026-12-06, TreeSpeciesRules): which hardwoods become which species, what they are drawn
// with, and the stump each leaves.
public class StumpSpeciesTests
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    static Type Find(string name)
    {
        foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = a.GetType(name);
            if (t != null)
                return t;
        }
        throw new Exception(name + " not found");
    }

    static object Species(string name) => Enum.Parse(Find("TreeSpecies"), name);
    static string Stump(string species) => (string)Find("WoodManager").GetMethod("StumpArtFor", Any).Invoke(null, new[] { Species(species) });
    static string SpeciesOf(int index, int prototype, float scale) =>
        Find("TreeSpeciesRules").GetMethod("SpeciesOf").Invoke(null, new object[] { index, prototype, scale }).ToString();
    static int Drawn(int index, int prototype, float scale, int count) =>
        (int)Find("TreeSpeciesRules").GetMethod("DrawnPrototype").Invoke(null, new object[] { index, prototype, scale, scale, count });

    [Test]
    public void EachTreeLeavesItsOwnSpeciesStump()
    {
        Assert.That(Stump("Maple"), Is.EqualTo("Art/world_stump_maple"));
        Assert.That(Stump("Poplar"), Is.EqualTo("Art/world_stump_poplar"));
        Assert.That(Stump("Beech"), Is.EqualTo("Art/world_stump_beech"));
        foreach (string s in new[] { "Oak", "Birch", "Sycamore", "Walnut" })
            Assert.That(Stump(s), Is.EqualTo("Art/world_stump_" + s.ToLowerInvariant()));
        Assert.That(Stump("Hardwood"), Is.EqualTo("Art/world_stump"), "a plain hardwood");
    }

    [Test]
    public void EverySpeciesStumpIsInResources()
    {
        foreach (string s in new[] { "maple", "poplar", "beech", "oak", "birch", "sycamore", "walnut" })
            Assert.That(Resources.Load<GameObject>("Art/world_stump_" + s), Is.Not.Null, s);
    }

    [Test]
    public void TheBroadHardwoodsAreMixedRoughlyAsPlanned()
    {
        var counts = new Dictionary<string, int>();
        for (int i = 0; i < 20000; i++)
        {
            string s = SpeciesOf(i, 0, 1f); // under the Maples' size, so never a Maple
            counts[s] = counts.TryGetValue(s, out int n) ? n + 1 : 1;
        }
        float rest = 20000 - counts["Beech"];
        Assert.That(counts.ContainsKey("Maple"), Is.False);
        Assert.That(counts["Oak"] / rest, Is.InRange(0.3f, 0.4f));
        Assert.That(counts["Walnut"] / rest, Is.InRange(0.15f, 0.25f));
        Assert.That(counts["Sycamore"] / rest, Is.InRange(0.1f, 0.2f));
        Assert.That(counts["Birch"] / rest, Is.InRange(0.06f, 0.14f));
        Assert.That(counts["Hardwood"] / rest, Is.InRange(0.15f, 0.25f));
    }

    [Test]
    public void TallHardwoodsArePoplarsAndShrubsStayShrubs()
    {
        Assert.That(SpeciesOf(3, 1, 1f), Is.EqualTo("Poplar"));
        Assert.That(SpeciesOf(3, 2, 1f), Is.EqualTo("Shrub"));
    }

    [Test]
    public void SpeciesAreDrawnWithTheirArtOnlyWhenItIsThere()
    {
        int oak = -1;
        for (int i = 0; i < 500 && oak < 0; i++)
            if (SpeciesOf(i, 0, 1f) == "Oak") oak = i;
        Assert.That(Drawn(oak, 0, 1f, 10), Is.EqualTo(6), "the oak prototype");
        Assert.That(Drawn(oak, 0, 1f, 5), Is.EqualTo(0), "no species art: drawn as the Hardwood it is");
        Assert.That(Drawn(oak, 2, 1f, 10), Is.EqualTo(2), "a shrub is never a species tree");
    }
}
