using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Slice F1: dressing the woods from the NatureManufacture Forest Environment pack (Mike, 2026-11-29).
public class ForestFloorF1Tests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void GroundCoverFollowsTheWoods()
    {
        Assert.That(ForestFloorRules.Woodedness(0), Is.EqualTo(0f));
        Assert.That(ForestFloorRules.Woodedness(ForestFloorRules.TreesForFull), Is.EqualTo(1f));
        Assert.That(ForestFloorRules.Woodedness(50), Is.EqualTo(1f));
        foreach (ForestFloorRules.Cover c in System.Enum.GetValues(typeof(ForestFloorRules.Cover)))
        {
            Assert.That(ForestFloorRules.CoverCount(c, 0f, 1f), Is.EqualTo(0), c + ": nothing in the open");
            Assert.That(ForestFloorRules.CoverCount(c, 0.6f, 0f), Is.EqualTo(0), c + ": patchy, not everywhere");
        }
        Assert.That(ForestFloorRules.CoverCount(ForestFloorRules.Cover.Fern, 1f, 0.9f), Is.EqualTo(3), "thick ferns in deep woods");
        Assert.That(ForestFloorRules.CoverCount(ForestFloorRules.Cover.Grass, 1f, 0.9f), Is.EqualTo(0), "no grass in the deep shade");
        Assert.That(ForestFloorRules.CoverCount(ForestFloorRules.Cover.Grass, 0.4f, 0.9f), Is.EqualTo(3), "grass at the woods' edge");
    }

    [Test]
    public void TheMixHasHeatherPatchesAndGrassThatDriesInFall()
    {
        Assert.That(ForestFloorRules.CoverCount(ForestFloorRules.Cover.Heather, 0.3f, 0.9f), Is.EqualTo(2), "heather in a clearing");
        Assert.That(ForestFloorRules.CoverCount(ForestFloorRules.Cover.Heather, 1f, 0.9f), Is.EqualTo(0), "no heather in the deep shade");
        Assert.That(ForestFloorRules.CoverCount(ForestFloorRules.Cover.Heather, 0.3f, 0.6f), Is.EqualTo(0), "only in patches");
        Assert.That(ForestFloorRules.CoverCount(ForestFloorRules.Cover.DryGrass, 0.4f, 0.9f), Is.EqualTo(ForestFloorRules.CoverCount(ForestFloorRules.Cover.Grass, 0.4f, 0.9f)));
        Assert.That(ForestFloorRules.GrassIsDry(0, 0.9f), Is.False, "green in Spring");
        Assert.That(ForestFloorRules.GrassIsDry(1, 0.9f), Is.False, "green in Summer");
        Assert.That(ForestFloorRules.GrassIsDry(2, 0.1f), Is.False, "still green early in Fall");
        Assert.That(ForestFloorRules.GrassIsDry(2, 0.5f), Is.True, "straw-coloured by mid-Fall");
        Assert.That(ForestFloorRules.GrassIsDry(3, 0.5f), Is.True, "dry through Winter");
        string placer = SourceText("Scripts/Editor/ForestFloorPlacer.cs");
        foreach (string kind in new[] { "Cover.Grass", "Cover.Ivy", "Cover.Lily", "Cover.Plant", "Cover.Heather", "Cover.DryGrass" })
            Assert.That(placer, Does.Contain(kind), kind + " is in the mix");
        Assert.That(SourceText("Scripts/World/ForestFloor.cs"), Does.Contain("SetGrassDry(ForestFloorRules.GrassIsDry("));
    }

    [Test]
    public void ItThinsWithTheSeasonAndUnderSnow()
    {
        Assert.That(ForestFloorRules.SeasonDensity(1, 0.5f, 0f), Is.EqualTo(1f), "full in Summer");
        Assert.That(ForestFloorRules.SeasonDensity(3, 0.5f, 0f), Is.LessThan(0.5f), "thin in Winter");
        Assert.That(ForestFloorRules.SeasonDensity(2, 1f, 0f), Is.LessThan(ForestFloorRules.SeasonDensity(2, 0.2f, 0f)), "dying back through Fall");
        Assert.That(ForestFloorRules.SeasonDensity(0, 1f, 0f), Is.EqualTo(1f).Within(1e-5f), "back by late Spring");
        Assert.That(ForestFloorRules.SeasonDensity(1, 0.5f, 1f), Is.EqualTo(0f), "buried by deep snow");
    }

    [Test]
    public void TheHooksAreInPlace()
    {
        string floor = SourceText("Scripts/World/ForestFloor.cs");
        Assert.That(floor, Does.Contain("RuntimeTerrain.Data(terrain)"), "the TerrainData asset is never touched");
        Assert.That(floor, Does.Contain("SetDetailScatterMode(DetailScatterMode.InstanceCountMode)"), "counts of plants, not coverage");
        Assert.That(floor, Does.Contain("WoodManager.Instance.PileChanged += OnPileChanged"), "cleared under anything built");
        Assert.That(SourceText("Scripts/Managers/WoodManager.cs"), Does.Contain("public GameObject ViewOf(int id)"));
        Assert.That(SourceText("Scripts/Editor/ForestFloorPlacer.cs"), Does.Contain("[MenuItem(\"Homestead/Dress the Woods\")]"));
    }
}
