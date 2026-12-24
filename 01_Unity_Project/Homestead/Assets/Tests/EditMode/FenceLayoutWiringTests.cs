using System.IO;
using NUnit.Framework;
using UnityEngine;

// Fence Layout and Supply (05_Documentation/Game_Systems/Fence_Layout_and_Supply.md, Mike 2026-12-07): how the world wires up the laid-out Fence Sites,
// the Fence Supply and the Split Rail Fence. Source-text checks, as GardenGB4bTests does, for the engine-side parts.
public class FenceLayoutWiringTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static string Wood => SourceText("Scripts/Managers/WoodManager.cs");

    // The text of a method, from its signature to the next blank-line-separated member (enough for these checks).
    static string Body(string source, string signature)
    {
        int at = source.IndexOf(signature, System.StringComparison.Ordinal);
        Assert.That(at, Is.GreaterThanOrEqualTo(0), signature + " not found");
        int end = source.IndexOf("\n\n", at, System.StringComparison.Ordinal);
        return end < 0 ? source.Substring(at) : source.Substring(at, end - at);
    }

    [Test]
    public void TheNewKindsAreAppended()
    {
        Assert.That(Wood, Does.Contain("RabbitrySite, Rabbitry, SplitRailFence, FenceSite, FenceSupply"));
        Assert.That(Wood, Does.Contain("public int fenceSiteType;"));
        Assert.That(Wood, Does.Contain("public int fenceLineType;"));
    }

    [Test]
    public void ASiteIsNotAFenceUntilItIsBuilt()
    {
        string isFence = Body(Wood, "public static bool IsFenceKind(PileKind kind)");
        Assert.That(isFence, Does.Contain("PileKind.SplitRailFence"));
        Assert.That(isFence, Does.Not.Contain("PileKind.FenceSite"));
        Assert.That(Wood, Does.Contain("public List<FenceRules.Segment> FenceSegments(bool includeSites)"));
    }

    [Test]
    public void ASiteLyingOnAPlannedSectionIsRefused()
    {
        string check = Body(Wood, "bool CanBuildFenceAt(");
        Assert.That(check, Does.Contain("IsFenceSite(other.kind)"));
        Assert.That(check, Does.Contain("There's a fence there already."));
    }

    [Test]
    public void SplitRailGatesTakeSplitRailHeight()
    {
        Assert.That(Body(Wood, "public float GateHeightOf(WoodPileState gate)"), Does.Contain("FenceRules.GateHeight(deer, wattle, split)"));
    }

    [Test]
    public void ASiteBuildsFromThePackThenSuppliesThenBarnsWithin50m()
    {
        Assert.That(Body(Wood, "public int SpendForFence(Vector3 at, string itemId, int count)"), Does.Contain("FenceRules.SupplyTake("));
        Assert.That(Body(Wood, "public List<WoodPileState> SuppliesFeeding(Vector3 at)"), Does.Contain("BarnRules.Feeds("), "the barn's 50 m");
        Assert.That(Body(Wood, "public int FenceHave(Vector3 at, string itemId)"), Does.Contain("BarnStock(at, itemId)"));
        Assert.That(Wood, Does.Contain("public string FenceSiteNeeds(WoodPileState site)"));
    }

    [Test]
    public void AFenceSupplyHoldsFenceMaterialsAndMustBeEmptiedToTakeDown()
    {
        Assert.That(Body(Wood, "public bool Accepts(string itemId)"), Does.Contain("case PileKind.FenceSupply: return System.Array.IndexOf(FenceRules.SupplyItems, itemId) >= 0;"));
        string pile = SourceText("Scripts/World/WoodPile.cs");
        Assert.That(Body(Wood, "public static bool IsStore(PileKind k) =>"), Does.Contain("PileKind.FenceSupply"), "a store (the list moved to WoodManager.IsStore, 2026-12-23)");
        Assert.That(pile, Does.Contain("if (!state.IsEmpty && !IsCart)"), "a Fence Supply is taken down only when empty, like every storage pile");
        Assert.That(SourceText("Scripts/UI/StorageTransferScreen.cs"), Does.Contain("case PileKind.FenceSupply:"));
        Assert.That(Body(Wood, "public static readonly PileKind[] Buildable ="), Does.Contain("PileKind.FenceSupply"));
        Assert.That(Body(Wood, "public static readonly PileKind[] Buildable ="), Does.Contain("PileKind.SplitRailFence"));
    }

    [Test]
    public void TheHammerBuildsASiteIntoTheSamePanelAsBefore()
    {
        string hammer = SourceText("Scripts/Player/AxeTool.cs");
        Assert.That(hammer, Does.Contain("WoodManager.IsFenceSite(placed.State.kind)"));
        Assert.That(hammer, Does.Contain("wood.FenceBlow("));
        string blow = Body(Wood, "public bool FenceBlow(WoodPileState site, float efficiency)");
        Assert.That(blow, Does.Contain("SpendForFence(site.position"), "the materials are taken on the first blow");
        Assert.That(blow, Does.Contain("FenceRules.SectionBlows"));
        Assert.That(blow, Does.Contain("FenceRules.GateBlows"));
        string complete = Body(Wood, "public bool CompleteFenceSite(WoodPileState site)");
        Assert.That(complete, Does.Contain("PanelKindFor(SiteTypeOf(site))"));
        Assert.That(complete, Does.Contain("RefreshGatesBeside(site)"));
        Assert.That(complete, Does.Contain("KnowHowRules.Happening.FencePlaced"));
    }

    [Test]
    public void OnlyAnUnbuiltSiteSwapsBetweenSectionAndGate()
    {
        string toggle = Body(Wood, "public bool ToggleSiteGate(WoodPileState site)");
        Assert.That(toggle, Does.Contain("!IsFenceSite(site.kind) || site.buildProgress > 0f"));
        string placed = SourceText("Scripts/World/PlacedStructure.cs");
        Assert.That(placed, Does.Contain("WoodManager.Instance.ToggleSiteGate(state)"));
        Assert.That(placed, Does.Contain("\"Clear the site (free)\""));
    }

    [Test]
    public void PlacementLaysOutAWholeLine()
    {
        string placing = SourceText("Scripts/Player/PlacementMode.cs");
        Assert.That(placing, Does.Contain("FenceRules.Run("));
        Assert.That(placing, Does.Contain("PlanFenceSite("));
        Assert.That(placing, Does.Contain("\"Left click: add    G: gate    Right click: undo    Enter: stop here    Esc: done\""));
        Assert.That(Body(placing, "bool StillPlacing()"), Does.Contain("game.State != GameState.Playing"), "a load or a screen still ends the layout");
        Assert.That(Wood, Does.Contain("public WoodPileState PlanFenceSite(FenceRules.Type siteType, FenceRules.Type lineType, BuildSpot spot, float yaw, float length)"));
    }

    [Test]
    public void LayingOutAFenceIsFreeAndNeedsNoHammer()
    {
        Assert.That(Wood, Does.Contain("foreach (WoodStack c in IsFenceKind(kind) ? new WoodStack[0] : CostOf(kind))"), "CanStartBuild asks no materials for a fence");
        Assert.That(Body(Wood, "public static bool NeedsHammerToBuild(PileKind kind)"), Does.Not.Contain("PileKind.WattleFence"));
        string crafting = SourceText("Scripts/UI/CraftingScreen.cs");
        Assert.That(crafting, Does.Contain("case PileKind.SplitRailFence: return FenceRules.SplitRailHelp;"));
        Assert.That(crafting, Does.Contain("case PileKind.FenceSupply:"));
    }

    [Test]
    public void TheWorldDrawsSplitRailAndSites()
    {
        string placed = SourceText("Scripts/World/PlacedStructure.cs");
        Assert.That(placed, Does.Contain("case PileKind.SplitRailFence:"));
        Assert.That(placed, Does.Contain("case PileKind.FenceSite:"));
        string visuals = SourceText("Scripts/World/FenceVisuals.cs");
        Assert.That(visuals, Does.Contain("case FenceRules.Type.SplitRail: SplitRail("));
        Assert.That(visuals, Does.Contain("\"structure_fencegate_splitrail\""), "a gate in split rail has its own model");
        Assert.That(visuals, Does.Contain("BuildSite("));
    }
}
