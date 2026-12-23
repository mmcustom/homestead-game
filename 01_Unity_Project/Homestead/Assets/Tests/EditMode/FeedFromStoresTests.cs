using System.IO;
using NUnit.Framework;
using UnityEngine;

// Mike, 2026-12-23: feeding and watering the animals draws on the barn's stores the way building does. Feed and Hay come from the pack, then a
// Pole Barn within 50 m; water from what is carried, then a Water Barrel or the well within 50 m. R (and the screens' buttons) fill everything at once.
public class FeedFromStoresTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void TheReachIsTheBarnsFiftyMetres()
    {
        Assert.That(AnimalSupplyRules.ReachMetres, Is.EqualTo(BarnRules.FeedRadius));
        Assert.That(AnimalSupplyRules.ReachMetres, Is.EqualTo(50f));
        Assert.That(AnimalSupplyRules.InReach(30f, 40f), Is.True);
        Assert.That(AnimalSupplyRules.InReach(40f, 40f), Is.False);
    }

    [Test]
    public void WordsAreJoinedTheWayPeopleSayThem()
    {
        Assert.That(AnimalSupplyRules.Words(new[] { "the feeder" }), Is.EqualTo("the feeder"));
        Assert.That(AnimalSupplyRules.Words(new[] { "the feeder", "the waterer" }), Is.EqualTo("the feeder and the waterer"));
        Assert.That(AnimalSupplyRules.Words(new[] { "the hay rack", "the feeder", "the water crocks" }), Is.EqualTo("the hay rack, the feeder and the water crocks"));
    }

    [Test]
    public void TheMessageSaysWhatWasFilledAndWhereFrom()
    {
        Assert.That(AnimalSupplyRules.Filled(new[] { "the feeder", "the waterer" }, new string[0]), Is.EqualTo("Filled the feeder and the waterer"));
        Assert.That(AnimalSupplyRules.Filled(new[] { "the hay rack", "the trough" }, new[] { AnimalSupplyRules.FromBarn, AnimalSupplyRules.FromWell }),
            Is.EqualTo("Filled the hay rack and the trough  (from the barn and the well)"));
    }

    [Test]
    public void WithNothingToHandItSaysWhatIsMissing()
    {
        string said = AnimalSupplyRules.Missing("Chicken Feed");
        Assert.That(said, Does.Contain("Chicken Feed"));
        Assert.That(said, Does.Contain("50 m"));
        Assert.That(said.Length, Is.LessThan(100)); // stays short on screen
    }

    [Test]
    public void TheSupplyTakesFromThePackThenTheBarnBarrelAndWell()
    {
        string supply = SourceText("Scripts/World/LivestockSupply.cs");
        Assert.That(supply, Does.Contain("TakeFromBarns("));
        Assert.That(supply, Does.Contain("IsWaterBarrel"));
        Assert.That(supply, Does.Contain("PileKind.Well"));
        Assert.That(supply, Does.Contain("PotashRules.WaterWorstFirst"));
    }

    [Test]
    public void EveryAnimalHouseFillsFromTheSupply()
    {
        foreach (string file in new[] { "Scripts/World/ChickenCoop.cs", "Scripts/World/GoatShed.cs", "Scripts/World/Rabbitry.cs" })
        {
            string src = SourceText(file);
            Assert.That(src, Does.Contain("LivestockSupply.TakeItem("), file);
            Assert.That(src, Does.Contain("LivestockSupply.TakeWater("), file);
            Assert.That(src, Does.Contain("FeedAndWater(s)"), file);
        }
    }

    [Test]
    public void TheScreensButtonsUseTheSupplyToo()
    {
        Assert.That(SourceText("Scripts/UI/CoopScreen.cs"), Does.Contain("LivestockSupply."));
        Assert.That(SourceText("Scripts/UI/GoatScreen.cs"), Does.Contain("LivestockSupply."));
        Assert.That(SourceText("Scripts/UI/RabbitScreen.cs"), Does.Contain("Rabbitry.FeedAndWater("));
    }
}
