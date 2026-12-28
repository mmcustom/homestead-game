using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

// The Wall Tool Rack (docs/superpowers/specs/2026-12-23-wall-tool-rack-design.md; Mike, 2026-12-23): a second, better rack set up against a
// wall like the furniture; it holds the tools, the cordless tools, Battery Packs and a fitted Battery Charger, and shows each kind in its own spot.
public class WallToolRackTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static readonly Func<string, bool> AllTools = id => id != CordlessRules.PackId && id != CordlessRules.EmptyPackId && id != CordlessRules.ChargerId;

    // --- Task 1: the rules ---

    [Test]
    public void NumbersMatchTheSpec()
    {
        Assert.That(WallRackRules.ItemId, Is.EqualTo("wall_tool_rack"));
        Assert.That(WallRackRules.Name, Is.EqualTo("Wall Tool Rack"));
        Assert.That(WallRackRules.Capacity, Is.EqualTo(20));
        Assert.That(WallRackRules.WeightKg, Is.EqualTo(30f));
        Assert.That(WallRackRules.StoreCents, Is.EqualTo(18000));
        Assert.That(WallRackRules.SellCents, Is.EqualTo(7200));
        Assert.That(WallRackRules.FootX, Is.EqualTo(2.4f));
        Assert.That(WallRackRules.FootZ, Is.EqualTo(0.35f));
        Assert.That(WallRackRules.Height, Is.EqualTo(1.9f));
        Assert.That(WallRackRules.Lumber, Is.EqualTo(6));
        Assert.That(WallRackRules.IronBars, Is.EqualTo(2));
        Assert.That(WallRackRules.Nails, Is.EqualTo(1));
    }

    [Test]
    public void HoldsToolsPacksAndTheCharger()
    {
        Assert.That(WallRackRules.Holds("axe", true), Is.True);
        Assert.That(WallRackRules.Holds(CordlessRules.ChainsawId, true), Is.True);
        Assert.That(WallRackRules.Holds(CordlessRules.PackId, false), Is.True);
        Assert.That(WallRackRules.Holds(CordlessRules.EmptyPackId, false), Is.True);
        Assert.That(WallRackRules.Holds(CordlessRules.ChargerId, false), Is.True);
        Assert.That(WallRackRules.Holds("logs", false), Is.False);
        Assert.That(WallRackRules.Holds(null, false), Is.False);
    }

    [Test]
    public void CordlessGoInHolstersLongToolsOnLongHooks()
    {
        Assert.That(WallRackRules.SpotFor(CordlessRules.DriverId, true), Is.EqualTo(WallRackRules.Spot.Holster));
        Assert.That(WallRackRules.SpotFor("shovel", true), Is.EqualTo(WallRackRules.Spot.Long));
        Assert.That(WallRackRules.SpotFor("hoe", true), Is.EqualTo(WallRackRules.Spot.Long));
        Assert.That(WallRackRules.SpotFor(CordlessRules.PackId, false), Is.EqualTo(WallRackRules.Spot.Shelf));
        Assert.That(WallRackRules.SpotFor(CordlessRules.ChargerId, false), Is.EqualTo(WallRackRules.Spot.Shelf));
        Assert.That(WallRackRules.SpotFor("bucket", true), Is.EqualTo(WallRackRules.Spot.Shelf));
        Assert.That(WallRackRules.SpotFor("hammer", true), Is.EqualTo(WallRackRules.Spot.Hook));
    }

    [Test]
    public void LayoutPutsEachKindOnceAndOverflowFallsToFreeHooks()
    {
        var kinds = new List<string> { "shovel", "iron_shovel", "hoe", "fishing_rod", "cane_pole" };   // five long tools, four long hooks
        for (int i = 0; i < 9; i++)
            kinds.Add("hand_" + i);                                                                    // nine hand tools, eight hooks
        List<WallRackRules.Placed> laid = WallRackRules.Layout(kinds, AllTools);
        Assert.That(laid.FindAll(p => p.spot == WallRackRules.Spot.Long).Count, Is.EqualTo(4));
        // the fifth long tool takes the first free hook, so only seven hand tools find one
        Assert.That(laid.Exists(p => p.itemId == "cane_pole" && p.spot == WallRackRules.Spot.Hook && p.index == 0), Is.True);
        Assert.That(laid.FindAll(p => p.spot == WallRackRules.Spot.Hook).Count, Is.EqualTo(8));
        Assert.That(laid.Exists(p => p.itemId == "hand_7"), Is.False, "kinds beyond the free spots are stored, not drawn");
        var seen = new HashSet<string>();
        foreach (WallRackRules.Placed p in laid)
            Assert.That(seen.Add(p.itemId), Is.True, "each kind shows once");
    }

    [Test]
    public void RoomStopsAtTwenty()
    {
        Assert.That(WallRackRules.Room(20), Is.EqualTo(0));
        Assert.That(WallRackRules.Room(25), Is.EqualTo(0));
        Assert.That(WallRackRules.Room(19), Is.EqualTo(1));
        Assert.That(WallRackRules.Prompt(12), Does.Contain("12/20"));
    }

    // --- Task 2: the item, recipe and shop ---

    [Test]
    public void TheRackIsAnItemYouCanCraftAndBuy()
    {
        string asset = Path.Combine(Application.dataPath, "Resources/Items/Materials/wall_tool_rack.asset");
        Assert.That(File.Exists(asset), Is.True, "the item asset");
        string text = File.ReadAllText(asset);
        Assert.That(text, Does.Contain("id: wall_tool_rack"));
        Assert.That(text, Does.Contain("displayName: Wall Tool Rack"));
        Assert.That(text, Does.Contain("weightKg: 30"));
        string crafting = SourceText("Scripts/Inventory/Crafting.cs");
        Assert.That(crafting, Does.Contain("Make(WallRackRules.ItemId, (WallRackRules.LumberId, WallRackRules.Lumber), (WallRackRules.IronBarId, WallRackRules.IronBars), (WallRackRules.NailsId, WallRackRules.Nails))"));
        MarketRow row = System.Array.Find(MarketCatalog.Rows, r => r.itemId == WallRackRules.ItemId);
        Assert.That(row.itemId, Is.EqualTo(WallRackRules.ItemId));
        Assert.That(row.baseCents, Is.EqualTo(18000));
        Assert.That(row.kind, Is.EqualTo(MarketKind.Stocked));
        Assert.That(row.sellCents, Is.EqualTo(7200));
        string tip = KnowHowRules.ItemTip(WallRackRules.ItemId);
        Assert.That(tip, Is.Not.Null.And.Length.LessThanOrEqualTo(80));
        Assert.That(SourceText("Scripts/Economy/Ledger.cs"), Does.Contain("{ WallRackRules.ItemId, LedgerCategory.BuyTools }"));
    }

    // --- Task 3: set up, placed, stored, picked up ---

    [Test]
    public void TheRackIsASetUpPieceThatIsAStore()
    {
        SetUpRow row = SetUpRules.RowFor(WallRackRules.ItemId);
        Assert.That(row.itemId, Is.EqualTo(WallRackRules.ItemId));
        Assert.That(row.use, Is.EqualTo(SetUpUse.Rack));
        Assert.That(row.footX, Is.EqualTo(2.4f));
        Assert.That(row.footZ, Is.EqualTo(0.35f));
        Assert.That(row.height, Is.EqualTo(1.9f));
        string wood = SourceText("Scripts/Managers/WoodManager.cs");
        Assert.That(wood, Does.Contain("k == PileKind.WallToolRack"), "IsSetUpKind");
        Assert.That(wood, Does.Contain("case PileKind.WallToolRack: return WallRackRules.ItemId;"), "SetUpItemOf");
        Assert.That(wood, Does.Contain("case PileKind.WallToolRack: return WallRackRules.Holds(itemId, WoodManager.IsTool(itemId));"), "Accepts");
        string pile = SourceText("Scripts/World/WoodPile.cs");
        Assert.That(pile, Does.Contain("WallRackRules.Room(state.Total)"), "its room");
        Assert.That(pile, Does.Contain("WallRackView.Draw("), "its drawing");
    }

    [Test]
    public void ItIsAppendedSoOldSavesKeepTheirKinds()
    {
        string wood = SourceText("Scripts/Managers/WoodManager.cs");
        Assert.That(wood, Does.Contain("CabinWoodStove, CabinFireplace, WallToolRack, DirtHeap,"));
        Assert.That(wood, Does.Contain("CabinShutters, CabinFlowerBoxes, CabinPorch,"));   // the cabin add-ons (2026-12-26)
        Assert.That(wood, Does.Contain("TrenchSpoil }"));   // a trench's Spoil Bank came last (2026-12-27)
    }

    [Test]
    public void ItSnapsBackAgainstAWall()
    {
        string wood = SourceText("Scripts/Managers/WoodManager.cs");
        Assert.That(wood, Does.Contain("WallRackRules.SnapBack("));
    }

    // --- Task 4: R, the drawing and the charger ---

    [Test]
    public void RHangsWhatYouCarryButNotWhatIsInHand()
    {
        string pile = SourceText("Scripts/World/WoodPile.cs");
        Assert.That(pile, Does.Contain("HangOnRack();"));
        Assert.That(pile, Does.Contain("int stored = StoreEligible();"), "R stores through StoreEligible, which skips the equipped tool");
        Assert.That(pile, Does.Contain(": IsRack ? WallRackRules.Room(state.Total) : int.MaxValue;"), "R stops at 20");
    }

    [Test]
    public void TheRackChargesOnePackAnHourWithAChargerOnIt()
    {
        string cordless = SourceText("Scripts/World/CordlessTools.cs");
        Assert.That(cordless, Does.Contain("pile.kind == PileKind.WallToolRack && pile.Count(CordlessRules.ChargerId) > 0"));
        Assert.That(cordless, Does.Contain("if (!IsCharging(pile) || pile.Count(CordlessRules.EmptyPackId) <= 0 || !Powered(pile))"));
    }

    [Test]
    public void TheFallbackSpotsSitOnTheRack()
    {
        for (int s = 0; s < WallRackRules.SpotCounts.Length; s++)
            for (int i = 0; i < WallRackRules.SpotCounts[s]; i++)
            {
                WallRackRules.FallbackSpot((WallRackRules.Spot)s, i, out float x, out float y, out _);
                Assert.That(Mathf.Abs(x), Is.LessThanOrEqualTo(WallRackRules.FootX / 2f), $"{(WallRackRules.Spot)s} {i}");
                Assert.That(y, Is.InRange(0.3f, WallRackRules.Height));
            }
    }

    [Test]
    public void TheArtHasASpotForEverySlotWhenItExists()
    {
        GameObject art = Resources.Load<GameObject>("Art/structure_wall_tool_rack");
        if (art == null)
            Assert.Ignore("No rack art yet.");
        var names = new HashSet<string>();
        foreach (Transform t in art.GetComponentsInChildren<Transform>(true))
            names.Add(t.name);
        for (int s = 0; s < WallRackRules.SpotCounts.Length; s++)
            for (int i = 0; i < WallRackRules.SpotCounts[s]; i++)
                Assert.That(names.Contains(WallRackRules.SpotName((WallRackRules.Spot)s, i)), Is.True, WallRackRules.SpotName((WallRackRules.Spot)s, i));
    }

    [Test]
    public void TheWallSnapSlidesBackOnlyWhenAWallIsClose()
    {
        Assert.That(WallRackRules.SnapBack(0.2f), Is.EqualTo(0.2f));
        Assert.That(WallRackRules.SnapBack(0.3f), Is.EqualTo(0.3f));
        Assert.That(WallRackRules.SnapBack(0.31f), Is.EqualTo(0f));
        Assert.That(WallRackRules.SnapBack(-1f), Is.EqualTo(0f));
    }
}
