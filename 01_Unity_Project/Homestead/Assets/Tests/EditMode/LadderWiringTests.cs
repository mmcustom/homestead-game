using System.IO;
using NUnit.Framework;
using UnityEngine;

// Step ladders: setting one up from the Build tab and picking it up again (docs/superpowers/specs/2026-12-12-step-ladders-design.md).
// Engine code is checked by its source text, as ModularCabinWiringTests does (these tests cannot reference the game assembly).
public class LadderWiringTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static string Wood => SourceText("Scripts/Managers/WoodManager.cs");

    // The text of one method or block, from its signature to the next blank-line-then-comment or 160 lines, whichever is first.
    static string Body(string source, string signature)
    {
        int at = source.IndexOf(signature);
        Assert.That(at, Is.GreaterThanOrEqualTo(0), signature + ": found");
        int end = source.IndexOf("\n    }\n", at);
        return source.Substring(at, (end < 0 ? source.Length : end) - at);
    }

    [Test]
    public void TheThreeKindsGoOnTheEnd()
    {
        StringAssert.Contains("CabinBlueprintSite, ModularCabin, StepLadder6, StepLadder8, StepLadder10, ", Wood);   // the furniture follows them (SetUpWiringTests)
    }

    [Test]
    public void LaddersSkipTheSpacingRules()
    {
        string rules = Body(Wood, "public bool CanBuildPileAt(PileKind kind, PlayerController player, BuildSpot spot, float yaw, bool aimed, out string reason, float fenceLength)");
        int ladder = rules.IndexOf("if (IsSetUpKind(kind))");   // the shared set-up branch (2026-12-18)
        int spacing = rules.IndexOf("float spacing =");
        Assert.That(ladder, Is.GreaterThanOrEqualTo(0), "a ladder branch");
        Assert.That(ladder, Is.LessThan(spacing), "before the spacing checks");
        StringAssert.Contains("return CanSetUpAt(kind, spot, yaw, aimed, out reason);", rules);
    }

    [Test]
    public void ALadderCanStandOnABuiltFloor()
    {
        string rules = Body(Wood, "bool CanSetUpAt(");
        StringAssert.DoesNotContain("onTerrain", rules, "a floor or a deck will do, not only the ground");
        StringAssert.Contains("IsGhost", rules, "not on a piece that is only a ghost");
        StringAssert.Contains("LadderRules.FeetLevelEnough(", rules, "all four feet near level");
        StringAssert.Contains("row.footX", rules, "the ladder's row in SetUpRules keeps LadderRules' footprint (SetUpRulesTests)");
        StringAssert.Contains("row.footZ", rules);
        StringAssert.Contains("public bool IsGhost => ghostRenderers != null;", SourceText("Scripts/World/BlueprintPieceView.cs"));
    }

    // Play Mode check 2026-12-12: aimed at the top of a footing beam, all four feet reached the ground 0.85 m lower and the ladder would
    // have floated on the beam, with the beam itself let through as "the surface under it". A ladder stands on its feet.
    [Test]
    public void ALadderStandsAtItsFeetNotWhereItWasAimed()
    {
        StringAssert.Contains("IsSetUpKind(kind) ? SetUpFeetPoint(kind, point, yaw)", Body(Wood, "public static Vector3 SitePoint("));
        string rules = Body(Wood, "bool CanSetUpAt(");
        StringAssert.Contains("Vector3 feetAt = new Vector3(spot.point.x, highest, spot.point.z);", rules, "the clear space starts at the feet");
        StringAssert.Contains("if (i > 0)\n                under.Add(hit.collider);", rules, "only what the feet touch is the surface");
    }

    [Test]
    public void PickingUpGivesItBackWhole()
    {
        string pick = Body(Wood, "public string PickUpSetUp(WoodPileState piece, Transform view)");
        StringAssert.Contains("new StructureRefund(", pick);
        StringAssert.Contains("refund.Return(SetUpItemOf(piece.kind), 1);", pick);
        StringAssert.Contains("RemovePile(piece);", pick);
        StringAssert.Contains("LadderRules.IdFor(LadderFeet(k))", Body(Wood, "public static string SetUpItemOf(PileKind k)"));
    }

    [Test]
    public void SettingUpCostsTheLadderItself()
    {
        StringAssert.Contains("case PileKind.StepLadder6:", Wood);
        StringAssert.Contains("return new[] { new WoodStack { itemId = SetUpItemOf(kind), count = 1 } };", Wood);
        string screen = SourceText("Scripts/UI/CraftingScreen.cs");
        StringAssert.Contains("e.actionLabel = \"Set Up\";", screen);
    }

    [Test]
    public void LadderViewPrompts()
    {
        string view = SourceText("Scripts/World/LadderView.cs");
        StringAssert.Contains("\"Climb the ladder\"", view);
        StringAssert.Contains("\"Pick up the ladder\"", view);
        StringAssert.Contains("WoodManager.HammerEquipped", view);
        StringAssert.DoesNotContain("Press E", view);
        StringAssert.Contains("player.ClimbOnto(this)", view);
        StringAssert.Contains("PickUpSetUp(", view);
    }
}
