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
