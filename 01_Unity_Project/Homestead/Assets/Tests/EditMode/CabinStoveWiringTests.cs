using System.IO;
using NUnit.Framework;
using UnityEngine;

// Setting up the Wood Stove in a modular cabin (docs/superpowers/specs/2026-12-18-wood-stove-design.md): a house fitting in the cabin's one stove
// spot, costing the store-bought stove, that comes with its fire (the Stove piece fitted). Engine code is checked by its source text.
public class CabinStoveWiringTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static string Wood => SourceText("Scripts/Managers/WoodManager.cs");

    static string Body(string source, string signature)
    {
        int at = source.IndexOf(signature);
        Assert.That(at, Is.GreaterThanOrEqualTo(0), signature + ": found");
        int end = source.IndexOf("\n    }\n", at);
        return source.Substring(at, (end < 0 ? source.Length : end) - at);
    }

    [Test]
    public void OnlyAModularCabinTakesIt()
    {
        StringAssert.Contains("|| kind == PileKind.CabinWoodStove", Wood, "a house fitting");
        StringAssert.Contains("fitting == PileKind.CabinWoodStove ? host == PileKind.ModularCabin", Wood, "only the modular cabin");
        string slot = Body(Wood, "public static bool HeatSlotOf(WoodPileState house, PileKind heatKind, out Vector3 world, out float yaw)");
        StringAssert.Contains("world = StoveSpotOf(house);", slot);
        StringAssert.Contains("yaw = house.yaw + StoveRules.SpotYaw;", slot);
        StringAssert.Contains("new Vector3(StoveRules.SpotX, 0f, StoveRules.SpotZ)", Body(Wood, "public static Vector3 StoveSpotOf(WoodPileState cabin)"));
    }

    [Test]
    public void SettingUpCostsTheStove()
    {
        StringAssert.Contains("case PileKind.CabinWoodStove: return new[] { new WoodStack { itemId = HearthRules.StoveId, count = 1 } };", Wood);
        StringAssert.Contains("case PileKind.CabinWoodStove: return StoveRules.Name;", Wood);
        StringAssert.Contains("PileKind.CabinWoodStove", Body(Wood, "public static readonly PileKind[] Buildable"));
        string heat = Body(Wood, "bool CanBuildHeatAt(PileKind kind, BuildSpot spot, out string reason)");
        StringAssert.Contains("StoveRules.NotInCabin", heat);
        StringAssert.Contains("StoveRules.Taken", heat, "one stove per cabin");
        StringAssert.Contains("if (!HammerEquipped && kind != PileKind.CabinWoodStove)", heat, "no Hammer needed");
        string screen = SourceText("Scripts/UI/CraftingScreen.cs");
        StringAssert.Contains("case PileKind.CabinWoodStove:", screen);
        StringAssert.Contains("Goes in a finished cabin's stove spot, on the back wall. No Hammer needed.", screen);
    }

    [Test]
    public void TheFireComesWithTheStove()
    {
        string build = Body(Wood, "public bool BuildPile(PileKind kind, PlayerController player, BuildSpot spot, float yaw, float fenceLength)");
        StringAssert.Contains("if (kind == PileKind.CabinWoodStove && FireManager.Instance != null)", build);
        StringAssert.Contains("FireManager.Instance.BuildFurnished(FireboxOf(pile), pile.yaw, (int)HearthRules.Piece.Stove);", build);
        StringAssert.Contains("public CampfireState BuildFurnished(Vector3 position, float yaw, int upgrades = 0)", SourceText("Scripts/Managers/FireManager.cs"), "the stove is fitted before its view is drawn");
        StringAssert.Contains("stove.position + Vector3.up * StoveRules.FloorHeight", Body(Wood, "public static Vector3 FireboxOf(WoodPileState stove)"), "on the cabin's floor");
        Assert.That(StoveRules.FloorHeight, Is.EqualTo(0.3f), "the modular cabin's floor top, above its origin");
    }

    [Test]
    public void TheFireIsFoundBySpot()
    {
        StringAssert.Contains("FireManager.Instance.FireNear(FireboxOf(stove), 0.5f)", Body(Wood, "public CampfireState StoveFire(WoodPileState stove)"));
        StringAssert.Contains("go.AddComponent<CabinStovePipe>().Bind(pile);", Body(Wood, "void SpawnPile(WoodPileState pile)"), "the stove's own art is its pipe");
    }
}
