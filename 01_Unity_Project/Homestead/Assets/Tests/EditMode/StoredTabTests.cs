using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

// The Inventory screen's Stored view (docs/superpowers/specs/2026-12-23-request-board-design.md; Mike, 2026-12-23: "we'll need a screen to
// check the storage inventory"): every item held in any store on the property, one row per item with the total and where it is, nearest first.
public class StoredTabTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static StoreEntry E(string store, float distance, string item, int count) =>
        new StoreEntry { store = store, distance = distance, itemId = item, count = count };

    [Test]
    public void TheSameItemInTwoStoresIsOneRowWithTheTotal()
    {
        List<StoreTotals.Row> rows = StoreTotals.Rows(new[] { E("Root Cellar", 40f, "egg", 6), E("Pole Barn", 10f, "egg", 20), E("Pole Barn", 10f, "log", 3) });
        Assert.That(rows.Count, Is.EqualTo(2));
        StoreTotals.Row eggs = rows.Find(r => r.itemId == "egg");
        Assert.That(eggs.total, Is.EqualTo(26));
        Assert.That(StoreTotals.Where(eggs), Is.EqualTo("Pole Barn 20, Root Cellar 6"), "nearest first");
    }

    [Test]
    public void TwoStoresWithTheSameNameAreListedSeparately()
    {
        List<StoreTotals.Row> rows = StoreTotals.Rows(new[] { E("Storage Bin", 5f, "stone", 3), E("Storage Bin", 9f, "stone", 2) });
        Assert.That(rows[0].total, Is.EqualTo(5));
        Assert.That(StoreTotals.Where(rows[0]), Is.EqualTo("Storage Bin 3, Storage Bin 2"));
    }

    [Test]
    public void EmptyEntriesAreLeftOut()
    {
        Assert.That(StoreTotals.Rows(new[] { E("Pole Barn", 1f, "egg", 0), E("Pole Barn", 1f, "", 4) }), Is.Empty);
        Assert.That(StoreTotals.Rows(null), Is.Empty);
    }

    [Test]
    public void FindIsCaseInsensitiveAndBlankMatchesAll()
    {
        Assert.That(StoreTotals.Matches("Maple Syrup", "syr"), Is.True);
        Assert.That(StoreTotals.Matches("Maple Syrup", "  SYRUP "), Is.True);
        Assert.That(StoreTotals.Matches("Maple Syrup", "egg"), Is.False);
        Assert.That(StoreTotals.Matches("Maple Syrup", ""), Is.True);
        Assert.That(StoreTotals.Matches("Maple Syrup", null), Is.True);
    }

    [Test]
    public void TheStoresAreTheKindsThatOpenTheTransferScreen()
    {
        Assert.That(SourceText("Scripts/World/WoodPile.cs"), Does.Contain("bool UsesTransferScreen => WoodManager.IsStore(state.kind);"),
                    "one list of store kinds, shared by E and the Stored view");
        string wood = SourceText("Scripts/Managers/WoodManager.cs");
        Assert.That(wood, Does.Contain("public static bool IsStore(PileKind k)"));
        Assert.That(wood, Does.Contain("public List<StoreEntry> StoreEntries()"));
        Assert.That(wood, Does.Contain("public List<WoodStack> TakeFromStores(string itemId, int count)"));
    }

    [Test]
    public void TheInventoryScreenHasAStoredView()
    {
        Assert.That(SourceText("Scripts/UI/InventoryScreen.cs"), Does.Contain("StoredView.Build("));
        Assert.That(SourceText("Scripts/UI/StoredView.cs"), Does.Contain("StoreTotals.Rows(WoodManager.Instance.StoreEntries())"));
    }
}
