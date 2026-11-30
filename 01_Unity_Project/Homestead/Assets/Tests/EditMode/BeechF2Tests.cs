using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Forest Environment F2: beech trees mixed through the woods, and beechnuts under them in Fall (Mike, 2026-11-30).
public class BeechF2Tests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void AboutOneInFiveHardwoodsIsABeechAndNeverAMaple()
    {
        int hardwoods = 0, beech = 0;
        for (int i = 0; i < 20000; i++)
        {
            if (MapleRules.IsMaple(i, MapleRules.BroadHardwood, 1.3f))
                Assert.That(BeechRules.IsBeech(i, MapleRules.BroadHardwood, 1.3f), Is.False, "a maple is never a beech");
            else
            {
                hardwoods++;
                if (BeechRules.IsBeech(i, MapleRules.BroadHardwood, 1.3f)) beech++;
            }
            Assert.That(BeechRules.IsBeech(i, 1, 1.3f), Is.False, "only the broad Hardwoods");
            Assert.That(BeechRules.IsBeech(i, 2, 1.0f), Is.False, "never a shrub");
        }
        Assert.That(beech / (float)hardwoods, Is.InRange(0.17f, 0.23f));
        Assert.That(BeechRules.IsBeech(-1, MapleRules.BroadHardwood, 1f), Is.False);
    }

    [Test]
    public void ABeechIsDrawnAsOneAndAsAYoungOneWhileSmall()
    {
        int i = Enumerable.Range(0, 1000).First(n => BeechRules.IsBeech(n, MapleRules.BroadHardwood, 1.1f));
        Assert.That(BeechRules.DrawnPrototype(i, 0, 1.1f, 1.1f, 5), Is.EqualTo(BeechRules.BeechPrototype));
        Assert.That(BeechRules.DrawnPrototype(i, 0, 1.1f, 0.4f, 5), Is.EqualTo(BeechRules.YoungBeechPrototype), "regrowing");
        Assert.That(BeechRules.DrawnPrototype(i, 0, 1.1f, 1.1f, 3), Is.EqualTo(0), "without the art it stays a Hardwood");
        int j = Enumerable.Range(0, 1000).First(n => !BeechRules.IsBeech(n, MapleRules.BroadHardwood, 1.1f));
        Assert.That(BeechRules.DrawnPrototype(j, 0, 1.1f, 1.1f, 5), Is.EqualTo(0));
        Assert.That(BeechRules.Name(true), Is.EqualTo("Young Beech"));
        Assert.That(BeechRules.Name(false), Is.EqualTo("Beech"));
    }

    [Test]
    public void BeechnutsAreForagedEatenRoastedAndSold()
    {
        Assert.That(KnowHowRules.ForItem(BeechRules.NutsId), Is.EqualTo(new[] { KnowHowRules.Beech }));
        Assert.That(KnowHowRules.ForItem(BeechRules.RoastedId), Is.EqualTo(new[] { KnowHowRules.Beech }));
        Assert.That(KnowHowRules.ItemTip(BeechRules.NutsId).Length, Is.LessThanOrEqualTo(80));
        Assert.That(KnowHowRules.ItemTip(BeechRules.RoastedId).Length, Is.LessThanOrEqualTo(80));
        var nuts = MarketCatalog.Rows.First(r => r.itemId == BeechRules.NutsId);
        var roasted = MarketCatalog.Rows.First(r => r.itemId == BeechRules.RoastedId);
        Assert.That(nuts.kind, Is.EqualTo(MarketKind.Bought));
        Assert.That(nuts.group, Is.EqualTo(MarketGroup.Forage));
        Assert.That(roasted.pool, Is.EqualTo(BeechRules.NutsId));
        Assert.That(SourceText("Scripts/Survival/Cooking.cs"), Does.Contain("{ BeechRules.NutsId, BeechRules.RoastedId }"));
        string placer = SourceText("Scripts/Editor/ForagePlacer.cs");
        Assert.That(placer.Split(new[] { "S(BeechRules.NutsId, \"Beech Mast\"" }, System.StringSplitOptions.None).Length - 1, Is.EqualTo(3), "three Beech Mast patches");
        Assert.That(SourceText("Scripts/Foraging/ForageSpecies.cs"), Does.Contain("case ForageLook.GroundNuts: return ForageType.Nuts;"));
    }

    [Test]
    public void YoungBeechKeepTheirLeavesThroughWinter()
    {
        string trees = SourceText("Scripts/World/SeasonalTrees.cs");
        Assert.That(trees, Does.Contain("case Season.Winter: return keep;"));
        Assert.That(SourceText("Scripts/World/RuntimeTerrain.cs"), Does.Contain("BeechPrototypes.Add(owner.copy);"));
        Assert.That(SourceText("Scripts/Managers/WoodManager.cs"), Does.Contain("instance.prototypeIndex = DrawnPrototype(i);"));
        Assert.That(SourceText("Scripts/Player/AxeTool.cs"), Does.Contain("string name = wood.NameOf(tree);"));
    }
}
