using System.IO;
using NUnit.Framework;
using UnityEngine;

// The shared set-up system (docs/superpowers/plans/2026-12-18-furniture.md Task 3): the step ladders' "carried item, set up from the Build tab,
// picked up whole with the Hammer" now serves the beds, seats and tables too, one row each in SetUpRules. Engine code is checked by its
// source text, as LadderWiringTests does (these tests cannot reference the game assembly).
public class SetUpWiringTests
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

    static readonly string[] Kinds = { "RoughStool", "Chair", "Table", "EndTable", "BedRough", "BedMattress", "BedStore" };

    [Test]
    public void TheSevenKindsGoOnTheEnd()
    {
        StringAssert.Contains("StepLadder6, StepLadder8, StepLadder10, RoughStool, Chair, Table, EndTable, BedRough, BedMattress, BedStore, ", Wood);
        StringAssert.Contains("public static bool IsSetUpKind(PileKind k) => IsLadderKind(k) || (k >= PileKind.RoughStool && k <= PileKind.BedStore) || k == PileKind.WallToolRack;", Wood);
        string item = Body(Wood, "public static string SetUpItemOf(PileKind k)");
        foreach (string id in new[] { "WorkshopRules.StoolId", "WorkshopRules.ChairId", "WorkshopRules.TableId", "WorkshopRules.EndTableId",
                                      "FurnitureRules.BedRoughId", "FurnitureRules.BedMattressId", "FurnitureRules.BedStoreId", "LadderRules.IdFor(LadderFeet(k))" })
            StringAssert.Contains(id, item);
    }

    [Test]
    public void OnePlacementRuleForEverySetUpKind()
    {
        string build = Body(Wood, "public bool CanBuildPileAt(PileKind kind, PlayerController player, BuildSpot spot, float yaw, bool aimed, out string reason, float fenceLength)");
        int setUp = build.IndexOf("if (IsSetUpKind(kind))");
        Assert.That(setUp, Is.GreaterThanOrEqualTo(0), "a set-up branch");
        Assert.That(setUp, Is.LessThan(build.IndexOf("float spacing =")), "before the spacing checks");
        StringAssert.Contains("return CanSetUpAt(kind, spot, yaw, aimed, out reason);", build);
        string rules = Body(Wood, "bool CanSetUpAt(PileKind kind, BuildSpot spot, float yaw, bool aimed, out string reason)");
        StringAssert.Contains("SetUpRow row = SetUpRules.RowFor(SetUpItemOf(kind));", rules);
        foreach (string s in new[] { "row.footX", "row.footZ", "row.height", "LadderRules.FeetLevelEnough(", "IsGhost" })
            StringAssert.Contains(s, rules);
        StringAssert.DoesNotContain("LadderRules.FootprintX", rules, "the row's footprint, not the ladder's");
        StringAssert.Contains("IsSetUpKind(kind) ? SetUpFeetPoint(kind, point, yaw)", Body(Wood, "public static Vector3 SitePoint("));
    }

    [Test]
    public void PickingUpReturnsTheItemAndWhatItHolds()
    {
        string pick = Body(Wood, "public string PickUpSetUp(WoodPileState piece, Transform view)");
        StringAssert.Contains("new StructureRefund(", pick);
        StringAssert.Contains("refund.Return(SetUpItemOf(piece.kind), 1);", pick);
        StringAssert.Contains("foreach (WoodStack c in piece.contents)", pick, "a table gives back what is on it");
        StringAssert.Contains("RemovePile(piece);", pick);
    }

    [Test]
    public void EveryPieceShowsSetUp()
    {
        string buildable = Body(Wood, "public static readonly PileKind[] Buildable");
        foreach (string k in Kinds)
            StringAssert.Contains("PileKind." + k, buildable, k + " on the Build tab");
        StringAssert.Contains("return new[] { new WoodStack { itemId = SetUpItemOf(kind), count = 1 } };", Wood, "setting up takes the piece itself");
        StringAssert.Contains("if (WoodManager.IsSetUpKind(kind))", SourceText("Scripts/UI/CraftingScreen.cs"));
        StringAssert.Contains("WoodManager.IsSetUpKind(kind) ? WoodManager.SetUpArtId(kind)", SourceText("Scripts/World/ArtSwap.cs"));
        string art = Body(Wood, "public static string SetUpArtId(PileKind k)");
        StringAssert.Contains("\"structure_\"", art, "ladders and beds stand as structures");
        StringAssert.Contains("\"item_\"", art, "stools, chairs and tables stand as their item art");
        string spawn = Body(Wood, "void SpawnPile(WoodPileState pile)");
        StringAssert.Contains("go.AddComponent<FurnitureView>().Bind(pile);", spawn);
        StringAssert.Contains("WoodManager.IsSetUpKind(kind)", SourceText("Scripts/World/PlacementGhost.cs"));
        string view = SourceText("Scripts/World/FurnitureView.cs");
        StringAssert.Contains("WoodManager.HammerEquipped", view);
        StringAssert.Contains("PickUpSetUp(", view);
    }
}
