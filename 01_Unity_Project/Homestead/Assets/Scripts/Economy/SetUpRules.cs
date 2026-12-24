// The shared set-up system (docs/superpowers/specs/2026-12-18-furniture-design.md): every piece you carry, set up from the Build tab and
// pick up whole with the Hammer. One row per piece: what it is for, the footprint its feet stand on (x across, z front to back, metres)
// and its height. Seats also give the height you sit at. The step ladders were the first of these (2026-12-12).
public enum SetUpUse { Ladder, Bed, Seat, Table, Rack }   // Rack: the Wall Tool Rack (2026-12-23), a store like the Table

public struct SetUpRow
{
    public string itemId;
    public SetUpUse use;
    public float footX, footZ, height;
    public float seatHeight;   // seats only: where the sitter's hips are
}

public static class SetUpRules
{
    public static readonly SetUpRow[] Rows =
    {
        Ladder(6), Ladder(8), Ladder(10),
        // Doubles (2026-12-18): Mike's log bed (mod_interior_furniture1) scaled to 2.1 m long is 1.38 m wide with a 1.07 m headboard.
        Row(FurnitureRules.BedRoughId, SetUpUse.Bed, 1.4f, 2.1f, 1.1f),
        Row(FurnitureRules.BedMattressId, SetUpUse.Bed, 1.4f, 2.1f, 1.1f),
        Row(FurnitureRules.BedStoreId, SetUpUse.Bed, 1.4f, 2.15f, 1.25f),
        Row(WorkshopRules.StoolId, SetUpUse.Seat, 0.45f, 0.45f, 0.5f, 0.45f),
        Row(WorkshopRules.ChairId, SetUpUse.Seat, 0.5f, 0.55f, 1.0f, 0.45f),   // 1.0 tall: the chair's art is 0.98
        Row(WorkshopRules.TableId, SetUpUse.Table, 1.4f, 0.85f, 0.75f),
        Row(WorkshopRules.EndTableId, SetUpUse.Table, 0.55f, 0.55f, 0.6f),
        Row(WallRackRules.ItemId, SetUpUse.Rack, WallRackRules.FootX, WallRackRules.FootZ, WallRackRules.Height),   // docs/superpowers/specs/2026-12-23-wall-tool-rack-design.md
    };

    static SetUpRow Ladder(int feet) =>
        Row(LadderRules.IdFor(feet), SetUpUse.Ladder, LadderRules.FootprintX, LadderRules.FootprintZ, LadderRules.HeightMetres(feet));

    static SetUpRow Row(string id, SetUpUse use, float x, float z, float h, float seat = 0f) =>
        new SetUpRow { itemId = id, use = use, footX = x, footZ = z, height = h, seatHeight = seat };

    public static bool IsSetUpItem(string itemId)
    {
        foreach (SetUpRow r in Rows)
            if (r.itemId == itemId)
                return true;
        return false;
    }

    // The row for a piece (a default row, with no item id, for anything else).
    public static SetUpRow RowFor(string itemId)
    {
        foreach (SetUpRow r in Rows)
            if (r.itemId == itemId)
                return r;
        return default;
    }
}
