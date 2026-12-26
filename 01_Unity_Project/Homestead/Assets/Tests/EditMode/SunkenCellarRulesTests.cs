using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

// Terrain digging T3: the sunken Root Cellar costs 30 Dirt more (the earth heaped back over its roof, Mike: the dug dirt is a resource) and takes 60 Shovel
// blows to dig out, twice the old 30 now that it goes down 1.8 m. A site already being hammered (an old save stocked under the old cost) isn't asked for Dirt.
public class SunkenCellarRulesTests
{
    static Type Find(string name) =>
        AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch (Exception) { return new Type[0]; } })
                 .First(t => t.Name == name);

    [Test]
    public void TheCostIncludesThirtyDirt()
    {
        Type rules = Find("WellsAndOuthouses"), stack = Find("WoodStack");
        var cost = (Array)rules.GetMethod("RootCellarCost").Invoke(null, null);
        int Count(string id)
        {
            foreach (object s in cost)
                if ((string)stack.GetField("itemId").GetValue(s) == id)
                    return (int)stack.GetField("count").GetValue(s);
            return 0;
        }
        Assert.That(Count("stone"), Is.EqualTo(10));
        Assert.That(Count("logs"), Is.EqualTo(8));
        Assert.That(Count("lumber"), Is.EqualTo(4));
        Assert.That(Count("dirt"), Is.EqualTo(30));
        string source = System.IO.File.ReadAllText("Assets/Scripts/Managers/WellsAndOuthouses.cs");
        Assert.That(source, Does.Contain("new[] { new[] { RootCellarRules.StoneId, RootCellarRules.LogsId, RootCellarRules.LumberId, RootCellarRules.DirtId } }"), "Dirt is delivered with the rest, in any order");
    }

    [Test]
    public void SixtyBlowsToDig()
    {
        Assert.That(RootCellarRules.DigBlows, Is.EqualTo(60));
        Assert.That(RootCellarRules.SiteDirt, Is.EqualTo(30));
        Assert.That(RootCellarRules.DirtId, Is.EqualTo("dirt"));
    }

    [Test]
    public void OldSitesHammeringAreNotAskedForDirt()
    {
        Assert.That(RootCellarRules.DirtRequired(0f), Is.True);
        Assert.That(RootCellarRules.DirtRequired(0.2f), Is.False);
    }

    [Test]
    public void TheWordsNameTheDirt()
    {
        Assert.That(RootCellarRules.CostText, Does.Contain("30 Dirt"));
        Assert.That(RootCellarRules.BuiltMessage, Does.Contain("steps"));
    }
}
