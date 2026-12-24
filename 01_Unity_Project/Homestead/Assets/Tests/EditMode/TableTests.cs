using System.IO;
using NUnit.Framework;
using UnityEngine;

// Tables (docs/superpowers/specs/2026-12-18-furniture-design.md): a set-up Table or End Table is a small store. E opens the transfer screen,
// it takes anything but water, four items on a Table and two on an End Table, shows what it holds on top, and the Hammer picks it up with
// everything on it. A table is drawn by WoodPile (the stores' component); engine code is checked by its source text.
public class TableTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static string Pile => SourceText("Scripts/World/WoodPile.cs");
    static string Wood => SourceText("Scripts/Managers/WoodManager.cs");

    static string Body(string source, string signature)
    {
        int at = source.IndexOf(signature);
        Assert.That(at, Is.GreaterThanOrEqualTo(0), signature + ": found");
        int end = source.IndexOf("\n    }\n", at);
        return source.Substring(at, (end < 0 ? source.Length : end) - at);
    }

    [Test]
    public void ATableIsASmallStore()
    {
        StringAssert.Contains("|| IsStoreSetUp(k);", Wood, "the transfer screen (tables and the Wall Tool Rack; the list moved to WoodManager.IsStore, 2026-12-23)");
        StringAssert.Contains("case PileKind.Table:\n            case PileKind.EndTable: return !WoodManager.IsWater(itemId);", Wood, "anything but water");
        StringAssert.Contains("else if (IsSetUpKind(pile.kind) && !IsStoreSetUp(pile.kind))", Body(Wood, "void SpawnPile(WoodPileState pile)"), "a table (and the Wall Tool Rack, 2026-12-23) is a store, not a FurnitureView");
        Assert.That(FurnitureRules.IsTable(WorkshopRules.TableId) && FurnitureRules.IsTable(WorkshopRules.EndTableId), Is.True);
        Assert.That(FurnitureRules.IsTable(WorkshopRules.ChairId), Is.False);
    }

    [Test]
    public void ItHoldsFourOrTwo()
    {
        Assert.That(FurnitureRules.TableSlots(WorkshopRules.TableId), Is.EqualTo(4));
        Assert.That(FurnitureRules.TableSlots(WorkshopRules.EndTableId), Is.EqualTo(2));
        StringAssert.Contains("if (IsTable)\n            return Mathf.Max(0, FurnitureRules.TableSlots(TableItem) - state.Total);", Body(Pile, "int RoomFor(string itemId)"));
    }

    [Test]
    public void WhatItHoldsShowsOnTop()
    {
        string build = Body(Pile, "void BuildTable()");
        StringAssert.Contains("FurnitureView.SpawnArt(state.kind, transform)", build);
        StringAssert.Contains("foreach (WoodStack stack in state.contents)", build);
        StringAssert.Contains("if (IsTable)\n        {\n            BuildTable();\n            return;\n        }", Body(Pile, "public void Rebuild()"));
    }

    [Test]
    public void PickingUpGivesBackItsContents()
    {
        string interact = Body(Pile, "public void Interact(PlayerController player)");
        int hammer = interact.IndexOf("if (IsSetUpStore && WoodManager.HammerEquipped)");   // tables and the Wall Tool Rack (2026-12-23)
        Assert.That(hammer, Is.GreaterThanOrEqualTo(0), "the Hammer picks a table up");
        Assert.That(hammer, Is.LessThan(interact.IndexOf("OpenScreen();")), "before the screen opens");
        StringAssert.Contains("WoodManager.Instance.PickUpSetUp(state, transform)", interact);
        StringAssert.Contains("foreach (WoodStack c in piece.contents)", Body(Wood, "public string PickUpSetUp(WoodPileState piece, Transform view)"));
        StringAssert.Contains("if (IsSetUpStore)", Body(Pile, "public bool CanRemove(out string reason)"), "not the stores' take-down: no half refund");
    }
}
