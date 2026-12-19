using NUnit.Framework;

// Furniture (docs/superpowers/specs/2026-12-18-furniture-design.md): the beds' rest, the store prices, the tables' room.
public class FurnitureRulesTests
{
    static readonly string[] Beds = { FurnitureRules.BedRoughId, FurnitureRules.BedMattressId, FurnitureRules.BedStoreId };

    [Test]
    public void TheBedsRestBetterUpTheTiers()
    {
        Assert.That(FurnitureRules.RestBonus(FurnitureRules.BedRoughId), Is.EqualTo(0.25f));
        Assert.That(FurnitureRules.RestBonus(FurnitureRules.BedMattressId), Is.EqualTo(0.5f));
        Assert.That(FurnitureRules.RestBonus(FurnitureRules.BedStoreId), Is.EqualTo(0.75f));
        Assert.That(FurnitureRules.Insulation(FurnitureRules.BedRoughId), Is.EqualTo(0.25f));
        Assert.That(FurnitureRules.Insulation(FurnitureRules.BedMattressId), Is.EqualTo(0.33f));
        Assert.That(FurnitureRules.Insulation(FurnitureRules.BedStoreId), Is.EqualTo(0.45f));
        foreach (string bed in Beds)
            Assert.That(FurnitureRules.IsBed(bed), Is.True, bed);
        Assert.That(FurnitureRules.IsBed(WorkshopRules.ChairId), Is.False);
        Assert.That(FurnitureRules.RestBonus(WorkshopRules.ChairId), Is.EqualTo(0f));
    }

    [Test]
    public void StorePricesAndSellBack()
    {
        Assert.That(FurnitureRules.StoreCents(FurnitureRules.BedRoughId), Is.EqualTo(9000));
        Assert.That(FurnitureRules.StoreCents(FurnitureRules.BedMattressId), Is.EqualTo(15000));
        Assert.That(FurnitureRules.StoreCents(FurnitureRules.BedStoreId), Is.EqualTo(45000));
        Assert.That(FurnitureRules.StoreCents(FurnitureRules.StrawMattressId), Is.EqualTo(3000));
        foreach (string id in new[] { FurnitureRules.BedRoughId, FurnitureRules.BedMattressId, FurnitureRules.BedStoreId, FurnitureRules.StrawMattressId })
            Assert.That(FurnitureRules.SellCents(id), Is.EqualTo(FurnitureRules.StoreCents(id) * 2 / 5), id);
        Assert.That(FurnitureRules.WeightKg(FurnitureRules.BedRoughId), Is.EqualTo(25f));
        Assert.That(FurnitureRules.WeightKg(FurnitureRules.BedMattressId), Is.EqualTo(30f));
        Assert.That(FurnitureRules.WeightKg(FurnitureRules.BedStoreId), Is.EqualTo(40f));
        Assert.That(FurnitureRules.WeightKg(FurnitureRules.StrawMattressId), Is.EqualTo(5f));
    }

    [Test]
    public void TablesHoldFourAndTwo()
    {
        Assert.That(FurnitureRules.TableSlots(WorkshopRules.TableId), Is.EqualTo(4));
        Assert.That(FurnitureRules.TableSlots(WorkshopRules.EndTableId), Is.EqualTo(2));
        Assert.That(FurnitureRules.TableSlots(WorkshopRules.ChairId), Is.EqualTo(0));
        Assert.That(FurnitureRules.IsTable(WorkshopRules.TableId) && FurnitureRules.IsTable(WorkshopRules.EndTableId), Is.True);
        Assert.That(FurnitureRules.IsSeat(WorkshopRules.StoolId) && FurnitureRules.IsSeat(WorkshopRules.ChairId), Is.True);
        Assert.That(FurnitureRules.SeatedStaminaFactor, Is.EqualTo(2f));
    }

    [Test]
    public void TheMattressAndBedRecipes()
    {
        Assert.That(FurnitureRules.MattressTallGrass, Is.EqualTo(10));
        Assert.That(FurnitureRules.MattressCordage, Is.EqualTo(2));
        Assert.That(FurnitureRules.RoughBedLogs, Is.EqualTo(4));
        Assert.That(FurnitureRules.RoughBedBranches, Is.EqualTo(6));
        Assert.That(FurnitureRules.RoughBedCordage, Is.EqualTo(2));
        Assert.That(FurnitureRules.RoughBedHours, Is.EqualTo(6));
    }
}
