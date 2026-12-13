using System.IO;
using NUnit.Framework;
using UnityEngine;

// Step ladders: the three items, made at the Craft tab (Lumber and Boxes of Nails from the pack, the Tripod's way) and stocked at the
// Trading Post (docs/superpowers/specs/2026-12-12-step-ladders-design.md).
public class LadderItemsTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void TheCraftTabMakesAllThree()
    {
        string crafting = SourceText("Scripts/Inventory/Crafting.cs");
        Assert.That(crafting, Does.Contain("Make(LadderRules.Ladder6Id, (\"lumber\", 3), (\"nails_box\", 1)),"));
        Assert.That(crafting, Does.Contain("Make(LadderRules.Ladder8Id, (\"lumber\", 4), (\"nails_box\", 1)),"));
        Assert.That(crafting, Does.Contain("Make(LadderRules.Ladder10Id, (\"lumber\", 5), (\"nails_box\", 2)),"));
    }

    [Test]
    public void TheStoreStocksAllThree()
    {
        foreach (int f in LadderRules.SizesFt)
        {
            string id = LadderRules.IdFor(f);
            Assert.That(MarketCatalog.Table.BuyBaseCents(id), Is.EqualTo(LadderRules.StoreCents(f)), id);
            Assert.That(MarketCatalog.Table.SellBaseCents(id), Is.EqualTo(LadderRules.SellCents(f)), id);
        }
    }

    [Test]
    public void TheItemsExist()
    {
        foreach (int f in LadderRules.SizesFt)
        {
            string id = LadderRules.IdFor(f);
            // A Material, like the Tripod, Lumber and Nails: carried and set up, never held like a tool (2026-12-12).
            Assert.That(Resources.Load<ScriptableObject>("Items/Tools/" + id), Is.Null, id + " is not a Tool");
            var item = Resources.Load<ScriptableObject>("Items/Materials/" + id);
            Assert.That(item, Is.Not.Null, id);
            string json = JsonUtility.ToJson(item);
            Assert.That(json, Does.Contain($"\"id\":\"{id}\""));
            Assert.That(json, Does.Contain($"\"displayName\":\"{LadderRules.NameFor(f)}\""));
            Assert.That(json, Does.Contain($"\"weightKg\":{LadderRules.WeightKg(f):0.0}"));
            Assert.That(json, Does.Contain("\"category\":3"), id + " is a Material");
        }
    }

    [Test]
    public void TheHelpSaysHowToUseIt()
    {
        foreach (int f in LadderRules.SizesFt)
            Assert.That(KnowHowRules.ItemTip(LadderRules.IdFor(f)),
                Is.EqualTo("A wooden step ladder. Set it up from Build, then E to climb it; Space climbs down. With the Hammer, E picks it up."));
    }

    [Test]
    public void TheLedgerFilesThemAsBuildingMaterials()
    {
        foreach (int f in LadderRules.SizesFt)
        {
            Assert.That(LedgerCategories.PurchaseIsListed(LadderRules.IdFor(f)), Is.True, f + " ft");
            Assert.That(LedgerCategories.ForPurchase(LadderRules.IdFor(f)), Is.EqualTo(LedgerCategory.BuyBuildingMaterials));
        }
    }
}
