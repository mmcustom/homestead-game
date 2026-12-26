// Furniture (docs/superpowers/specs/2026-12-18-furniture-design.md): beds in three tiers, seats and tables. Plain numbers only, so the
// tests and the game read the same values. The stool, chair, table and end table keep their Workshop ids (WorkshopRules).
public static class FurnitureRules
{
    public const string BedRoughId = "bed_rough", BedMattressId = "bed_mattress", BedStoreId = "bed_store";
    public const string StrawMattressId = "straw_mattress";

    // Recipes (the spec): the Rough Log Bed at the Workshop bench; the Straw Mattress and the Mattress Bed at the Craft tab.
    public const int RoughBedLogs = 4, RoughBedBranches = 6, RoughBedCordage = 2, RoughBedHours = 6;
    public const int MattressTallGrass = 10, MattressCordage = 2;

    // Sitting: stamina comes back this many times as fast.
    public const float SeatedStaminaFactor = 2f;

    public static bool IsBed(string id) => id == BedRoughId || id == BedMattressId || id == BedStoreId;
    public static bool IsSeat(string id) => id == WorkshopRules.StoolId || id == WorkshopRules.ChairId;

    // Item art made with its front toward +Z (the Chair's back is at -Z): turned round where it stands, so its front faces -Z like every
    // other piece, toward the player who set it up and the way the sitter looks (Mike's playtest, 2026-12-26).
    public static bool ArtTurned(string id) => id == WorkshopRules.ChairId;
    public static bool IsTable(string id) => id == WorkshopRules.TableId || id == WorkshopRules.EndTableId;

    public static string NameOf(string id) =>
        id == BedRoughId ? "Rough Log Bed" : id == BedMattressId ? "Mattress Bed" : id == BedStoreId ? "Store-bought Bed"
        : id == StrawMattressId ? "Straw Mattress" : null;

    // Added to the shelter's health recovery while asleep, in place of the Sleeping Bag's.
    public static float RestBonus(string bedId) => bedId == BedRoughId ? 0.25f : bedId == BedMattressId ? 0.5f : bedId == BedStoreId ? 0.75f : 0f;

    // The share of the cold a bed keeps off, in place of the Sleeping Bag's quarter.
    public static float Insulation(string bedId) => bedId == BedRoughId ? 0.25f : bedId == BedMattressId ? 0.33f : bedId == BedStoreId ? 0.45f : 0f;

    // The Sleeping Bag's health recovery while asleep (SleepManager): a bed never rests you worse than that.
    public const float BagRecovery = 1.5f;

    // Asleep in a bed, inside a shelter or not (shelterInsulation 0 outdoors): the bed keeps off its share of what the shelter lets through.
    public static float SleepInsulation(float shelterInsulation, string bedId) => 1f - (1f - shelterInsulation) * (1f - Insulation(bedId));

    // Asleep in a bed: the shelter's recovery (1 outdoors), never below the bag's, plus the bed's own rest.
    public static float SleepRecovery(float shelterRecovery, string bedId) => System.Math.Max(shelterRecovery, BagRecovery) + RestBonus(bedId);

    public static int TableSlots(string id) => id == WorkshopRules.TableId ? 4 : id == WorkshopRules.EndTableId ? 2 : 0;

    public static long StoreCents(string id) =>
        id == BedRoughId ? 9000 : id == BedMattressId ? 15000 : id == BedStoreId ? 45000 : id == StrawMattressId ? 3000 : 0;

    public static long SellCents(string id) => StoreCents(id) * 2 / 5;

    public static float WeightKg(string id) =>
        id == BedRoughId ? 25f : id == BedMattressId ? 30f : id == BedStoreId ? 40f : id == StrawMattressId ? 5f : 0f;
}
