using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

// The modular Small Cabin wired into the game (docs/superpowers/plans/2026-12-11-modular-small-cabin.md). Engine types are reached through
// their source text, as the other wiring tests do.
public class ModularCabinWiringTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");
    static string Wood => SourceText("Scripts/Managers/WoodManager.cs");

    // Stands in for WoodPileState (Assembly-CSharp, out of the tests' reach): the same field, saved by the same JsonUtility.
    [Serializable]
    class SavedPile
    {
        public int id;
        public List<BlueprintPieceState> blueprintPieces = new List<BlueprintPieceState>();
    }

    [Test]
    public void TheTwoNewKindsGoOnTheEnd()
    {
        Assert.That(Wood, Does.Contain("SplitRailFence, FenceSite, FenceSupply, CabinBlueprintSite, ModularCabin, StepLadder6, StepLadder8, StepLadder10, "));   // the furniture kinds follow (2026-12-18, SetUpWiringTests)
    }

    [Test]
    public void ThePileSavesItsPieces()
    {
        Assert.That(Wood, Does.Contain("public List<BlueprintPieceState> blueprintPieces = new List<BlueprintPieceState>();"));
    }

    [Test]
    public void SavedPiecesSurviveASaveAndLoad()
    {
        var pile = new SavedPile { id = 7 };
        pile.blueprintPieces.Add(new BlueprintPieceState { id = "footing_corner_0", built = true });
        pile.blueprintPieces.Add(new BlueprintPieceState { id = "footing_front_0", progress = 0.4f, stocked = new List<BlueprintCost> { new BlueprintCost { itemId = "logs", count = 1 } } });
        pile.blueprintPieces.Add(new BlueprintPieceState { id = "floor_0_0" });

        SavedPile back = JsonUtility.FromJson<SavedPile>(JsonUtility.ToJson(pile));
        Assert.That(back.blueprintPieces.Count, Is.EqualTo(3));
        Assert.That(back.blueprintPieces[0].built, Is.True);
        Assert.That(back.blueprintPieces[1].progress, Is.EqualTo(0.4f).Within(0.0001f));
        Assert.That(back.blueprintPieces[1].Count("logs"), Is.EqualTo(1));
        Assert.That(back.blueprintPieces[2].built, Is.False);
        Assert.That(back.blueprintPieces[2].id, Is.EqualTo("floor_0_0"));
    }

    [Test]
    public void AnOldSaveLoadsWithNoPieces()
    {
        SavedPile old = JsonUtility.FromJson<SavedPile>("{\"id\":3}");
        Assert.That(old.blueprintPieces, Is.Not.Null);
        Assert.That(old.blueprintPieces, Is.Empty);
    }

    [Test]
    public void AModularCabinCountsAsAFinishedCabin()
    {
        Assert.That(Wood, Does.Contain("public static bool IsFinishedCabin(PileKind k) => k == PileKind.Cabin || k == PileKind.ModularCabin;"));
        Assert.That(SourceText("Scripts/World/CabinHeat.cs"), Does.Contain("IsFinishedCabin("), "cabin heaters go in either cabin");
        Assert.That(SourceText("Scripts/Managers/SleepManager.cs"), Does.Contain("IsFinishedCabin("), "sleeps like a cabin");
        Assert.That(SourceText("Scripts/Managers/PowerManager.cs"), Does.Contain("IsFinishedCabin("), "can be wired like a cabin");
        Assert.That(Wood, Does.Contain("kind == PileKind.TarpShelter || kind == PileKind.ModularCabin"), "is a shelter");
    }

    [Test]
    public void StockingGoesThroughTheRules()
    {
        string wood = Wood;
        Assert.That(wood, Does.Contain("public int StockBlueprintPiece(WoodPileState site, string pieceId)"));
        Assert.That(wood, Does.Contain("BlueprintRules.Accepts("), "Review Focus 2: nothing is taken before a piece's step opens");
        Assert.That(wood, Does.Contain("public int TakeBackBlueprintPiece(WoodPileState site, string pieceId)"));
        Assert.That(wood, Does.Contain("BlueprintRules.CanTakeBack("), "Review Focus 3: nothing comes back once the Hammer starts");
        Assert.That(wood, Does.Contain("AddComponent<BlueprintSiteView>()"), "a blueprint site is drawn by its own view");
    }

    [Test]
    public void EachPieceCanBeAimedAtAndUsed()
    {
        Assert.That(SourceText("Scripts/World/BlueprintPieceView.cs"), Does.Contain("class BlueprintPieceView : MonoBehaviour, IInteractable, ISecondaryInteractable, IPromptHeader"));
        Assert.That(SourceText("Scripts/World/BlueprintSiteView.cs"), Does.Contain("BlueprintArt.MakeGhost("));
    }

    [Test]
    public void TheHammerBuildsAPieceAndTheLastOneFinishesTheCabin()
    {
        string axe = SourceText("Scripts/Player/AxeTool.cs");
        Assert.That(axe, Does.Contain("BlueprintPieceView"));
        Assert.That(axe, Does.Contain("wood.BlueprintBlow("));
        string wood = Wood;
        int at = wood.IndexOf("public bool CompleteBlueprint(WoodPileState site)");
        Assert.That(at, Is.GreaterThan(0));
        string body = wood.Substring(at, wood.IndexOf("\n    }\n", at) - at);
        Assert.That(body, Does.Contain("PileKind.ModularCabin"));
        Assert.That(body, Does.Not.Contain("BuildFurnished"), "the modular cabin has no hearth until a fireplace is added");
    }

    [Test]
    public void TheBuildScreenPlacesTheNewCabin()
    {
        string crafting = SourceText("Scripts/UI/CraftingScreen.cs");
        Assert.That(crafting, Does.Contain("PileKind.CabinBlueprintSite"));
        Assert.That(crafting, Does.Contain("Whole cabin: 36 Logs, 22 Branches, 18 Stone, 6 Clay."));
    }

    [Test]
    public void TheNewCabinNeedsItsOwnRoomToBePlaced()
    {
        Assert.That(Wood, Does.Contain("CabinLayoutFor("), "Review Focus 4: placement uses the bigger footprint");
        Assert.That(Wood, Does.Contain("public static CabinLayout CabinLayoutFor(PileKind kind)"));
    }

    [Test]
    public void TheFinishedCabinSleepsAndItsDoorSwings()
    {
        string shelter = SourceText("Scripts/World/Shelter.cs");
        Assert.That(shelter, Does.Contain("PileKind.ModularCabin"));
        Assert.That(shelter, Does.Contain("SwingDoor.Wrap("));
        Assert.That(SourceText("Scripts/World/SwingDoor.cs"), Does.Contain("public static SwingDoor Wrap(Transform leaf, float width, float height)"));
    }

    [Test]
    public void RainBarrelsFindTheNewEaves()
    {
        Assert.That(Wood, Does.Contain("RainCatchment.IsAtEave(CabinLayout.Modular"));
    }

    [Test]
    public void TakingItDownGivesFairRefunds()
    {
        Assert.That(Wood, Does.Contain("public List<BlueprintCost> DismantleRefund(WoodPileState pile)"));
        Assert.That(Wood, Does.Contain("BlueprintRules.Refund("));
    }

    [Test]
    public void AHeaterStandsAgainstTheNewCabinsLeftWallOnItsFloor()
    {
        string heat = SourceText("Scripts/World/CabinHeat.cs");
        Assert.That(heat, Does.Contain("public static readonly Vector3 ModularSpotLocal = new Vector3(-2.6f, 0f, 0.4f);"));
        Assert.That(heat, Does.Contain("bool modular = cabin.kind == PileKind.ModularCabin;"), "Inside() uses the new cabin's own room");
        Assert.That(heat, Does.Contain("cabin.kind == PileKind.ModularCabin ? ModularSpotLocal : SpotLocal"));
    }

    // Playtest fixes, 2026-12-12.
    [Test]
    public void PlacingShowsTheWholeCabinAndItsDoorSide()
    {
        string ghost = SourceText("Scripts/World/PlacementGhost.cs");
        Assert.That(ghost, Does.Contain("BlueprintArt.Spawn(piece, ghost.root.transform)"));
        Assert.That(ghost, Does.Contain("slots[i] = material;"), "every material slot goes green or red, not just the first (roof, log ends, stones)");
        string placing = SourceText("Scripts/Player/PlacementMode.cs");
        Assert.That(placing, Does.Contain("the Small Cabin site"));
        Assert.That(placing, Does.Contain("ghost.SetPose(WoodManager.SitePoint(kind, spot.point, yaw), yaw);"));
    }

    [Test]
    public void TheSiteStandsOnItsHighestGround()
    {
        Assert.That(Wood, Does.Contain("public static Vector3 SitePoint(PileKind kind, Vector3 point, float yaw)"));
        Assert.That(Wood, Does.Contain("position = SitePoint(kind, spot.point, yaw),"));
        Assert.That(Wood, Does.Contain("Too uneven here for the cabin"));
    }

    [Test]
    public void TheSiteShowsOneStepAtATimeAndLightsTheAimedPiece()
    {
        Assert.That(SourceText("Scripts/World/BlueprintSiteView.cs"), Does.Contain("BlueprintRules.ShownWhileBuilding("));
        string piece = SourceText("Scripts/World/BlueprintPieceView.cs");
        Assert.That(piece, Does.Contain("BlueprintArt.Highlight"));
        Assert.That(piece, Does.Contain("Take the whole site down"));
        Assert.That(piece, Does.Not.Contain("Press E again"), "E is a hold key; the prompt shows the key itself");
    }

    [Test]
    public void TheOldCabinKeepsItsHearth()
    {
        // Review Focus 1: an old cabin's hearth is found and kept exactly as before; the modular cabin has none.
        string wood = Wood;
        Assert.That(wood, Does.Contain("CampfireState hearth = cabin.kind == PileKind.Cabin ? HearthOf(cabin) : null;"), "the old cabin's hearth still has to be out before it comes down");
        Assert.That(wood, Does.Contain("foreach (WoodStack cost in CostOf(PileKind.Cabin))"), "the old cabin still gives back half its own cost");
        Assert.That(wood, Does.Contain("site.kind = PileKind.Cabin;"), "an old Cabin Site still finishes as the old cabin");
    }
}
