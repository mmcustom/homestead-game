using NUnit.Framework;

// The shared set-up system (docs/superpowers/specs/2026-12-18-furniture-design.md): one row per piece you carry, set up and pick up whole.
public class SetUpRulesTests
{
    static readonly string[] All =
    {
        LadderRules.Ladder6Id, LadderRules.Ladder8Id, LadderRules.Ladder10Id,
        FurnitureRules.BedRoughId, FurnitureRules.BedMattressId, FurnitureRules.BedStoreId,
        WorkshopRules.StoolId, WorkshopRules.ChairId, WorkshopRules.TableId, WorkshopRules.EndTableId,
        WallRackRules.ItemId,   // the Wall Tool Rack (2026-12-23)
    };

    [Test]
    public void EveryPieceHasARow()
    {
        Assert.That(SetUpRules.Rows.Length, Is.EqualTo(All.Length));
        foreach (string id in All)
        {
            Assert.That(SetUpRules.IsSetUpItem(id), Is.True, id);
            Assert.That(SetUpRules.RowFor(id).itemId, Is.EqualTo(id), id);
        }
        Assert.That(SetUpRules.IsSetUpItem("logs"), Is.False);
        Assert.That(SetUpRules.IsSetUpItem(FurnitureRules.StrawMattressId), Is.False, "a mattress is carried, not set up");
    }

    [Test]
    public void TheLaddersKeepTheirOwnSizes()
    {
        foreach (int feet in LadderRules.SizesFt)
        {
            SetUpRow row = SetUpRules.RowFor(LadderRules.IdFor(feet));
            Assert.That(row.use, Is.EqualTo(SetUpUse.Ladder));
            Assert.That(row.footX, Is.EqualTo(LadderRules.FootprintX));
            Assert.That(row.footZ, Is.EqualTo(LadderRules.FootprintZ));
            Assert.That(row.height, Is.EqualTo(LadderRules.HeightMetres(feet)).Within(0.001f));
        }
    }

    [Test]
    public void EachPieceIsItsUse()
    {
        Assert.That(SetUpRules.RowFor(FurnitureRules.BedStoreId).use, Is.EqualTo(SetUpUse.Bed));
        Assert.That(SetUpRules.RowFor(WorkshopRules.ChairId).use, Is.EqualTo(SetUpUse.Seat));
        Assert.That(SetUpRules.RowFor(WorkshopRules.EndTableId).use, Is.EqualTo(SetUpUse.Table));
    }

    [Test]
    public void SeatsHaveASeatHeightAndBedsAreBedSized()
    {
        foreach (string seat in new[] { WorkshopRules.StoolId, WorkshopRules.ChairId })
            Assert.That(SetUpRules.RowFor(seat).seatHeight, Is.EqualTo(0.45f).Within(0.1f), seat);
        foreach (string bed in new[] { FurnitureRules.BedRoughId, FurnitureRules.BedMattressId, FurnitureRules.BedStoreId })
        {
            SetUpRow row = SetUpRules.RowFor(bed);
            Assert.That(row.footX, Is.EqualTo(1.4f).Within(0.05f), bed + " width: a double, as Mike's log bed (mod_interior_furniture1) is");
            Assert.That(row.footZ, Is.EqualTo(2.1f).Within(0.15f), bed + " length");
        }
    }
}
