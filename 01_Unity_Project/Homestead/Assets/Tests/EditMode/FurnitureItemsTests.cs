using System.IO;
using NUnit.Framework;
using UnityEngine;

// Furniture (docs/superpowers/specs/2026-12-18-furniture-design.md): the beds and the straw mattress as items, how they are made, and
// every piece on the Trading Post's shelf.
public class FurnitureItemsTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static readonly string[] NewItems = { FurnitureRules.BedRoughId, FurnitureRules.BedMattressId, FurnitureRules.BedStoreId, FurnitureRules.StrawMattressId };
    static readonly string[] Workshop = { WorkshopRules.StoolId, WorkshopRules.ChairId, WorkshopRules.TableId, WorkshopRules.EndTableId };

    [Test]
    public void TheBenchMakesTheRoughBed()
    {
        WorkshopRules.Recipe bed = default;
        foreach (WorkshopRules.Recipe r in WorkshopRules.Recipes)
            if (r.itemId == FurnitureRules.BedRoughId)
                bed = r;
        Assert.That(bed.itemId, Is.EqualTo(FurnitureRules.BedRoughId), "on the bench");
        Assert.That(bed.logs, Is.EqualTo(FurnitureRules.RoughBedLogs));
        Assert.That(bed.branches, Is.EqualTo(FurnitureRules.RoughBedBranches));
        Assert.That(bed.cordage, Is.EqualTo(FurnitureRules.RoughBedCordage));
        Assert.That(bed.hours, Is.EqualTo(FurnitureRules.RoughBedHours));
        Assert.That(bed.weightKg, Is.EqualTo(FurnitureRules.WeightKg(FurnitureRules.BedRoughId)));
    }

    [Test]
    public void TheCraftTabMakesTheMattressAndTheMattressBed()
    {
        string crafting = SourceText("Scripts/Inventory/Crafting.cs");
        StringAssert.Contains("Make(FurnitureRules.StrawMattressId, (\"tall_grass\", FurnitureRules.MattressTallGrass), (\"cordage\", FurnitureRules.MattressCordage)),", crafting);
        StringAssert.Contains("Make(FurnitureRules.BedMattressId, (FurnitureRules.BedRoughId, 1), (FurnitureRules.StrawMattressId, 1)),", crafting);
    }

    [Test]
    public void TheStoreStocksEveryPiece()
    {
        foreach (string id in NewItems)
        {
            Assert.That(MarketCatalog.Table.BuyBaseCents(id), Is.EqualTo(FurnitureRules.StoreCents(id)), id);
            Assert.That(MarketCatalog.Table.SellBaseCents(id), Is.EqualTo(FurnitureRules.SellCents(id)), id);
        }
        // The Workshop's pieces already have rows (bought from the player, Crafted group); they stay as they are.
        foreach (WorkshopRules.Recipe r in WorkshopRules.Recipes)
            if (System.Array.IndexOf(Workshop, r.itemId) >= 0)
                Assert.That(MarketCatalog.Table.SellBaseCents(r.itemId), Is.EqualTo(r.baseCents), r.itemId);
    }

    [Test]
    public void TheItemsExistAsMaterials()
    {
        foreach (string id in NewItems)
        {
            var item = Resources.Load<ScriptableObject>("Items/Materials/" + id);
            Assert.That(item, Is.Not.Null, id);
            string json = JsonUtility.ToJson(item);
            StringAssert.Contains($"\"id\":\"{id}\"", json);
            StringAssert.Contains($"\"displayName\":\"{FurnitureRules.NameOf(id)}\"", json);
            StringAssert.Contains($"\"weightKg\":{FurnitureRules.WeightKg(id):0.0}", json);
            StringAssert.Contains("\"category\":3", json, id + " is a Material");
        }
    }

    [Test]
    public void TheHelpSaysHowToUseThem()
    {
        foreach (string bed in new[] { FurnitureRules.BedRoughId, FurnitureRules.BedMattressId, FurnitureRules.BedStoreId })
            StringAssert.Contains("Sleep", KnowHowRules.ItemTip(bed), bed);
        StringAssert.Contains("Mattress Bed", KnowHowRules.ItemTip(FurnitureRules.StrawMattressId));
        foreach (string seat in new[] { WorkshopRules.StoolId, WorkshopRules.ChairId })
            StringAssert.Contains("sit", KnowHowRules.ItemTip(seat), seat);
        foreach (string table in new[] { WorkshopRules.TableId, WorkshopRules.EndTableId })
            StringAssert.Contains("holds", KnowHowRules.ItemTip(table), table);
    }

    [Test]
    public void TheLedgerFilesThemAsShelterAndBedding()
    {
        foreach (string id in NewItems)
            Assert.That(LedgerCategories.ForPurchase(id), Is.EqualTo(LedgerCategory.BuyShelterBedding), id);
        // (The Workshop's pieces are never bought, so they need no purchase category.)
    }
}
