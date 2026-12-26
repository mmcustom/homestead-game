using System;

// The Root Cellar (Food_Spoilage_and_Preservation.md section 6, slice 6). Mike, 2026-11-23: dug out with the Shovel first, then built ("Dig, then build"),
// a room you walk into ("Walk inside"), holding 300 kg ("300 kg").
//
// The site is marked out, dug with the Shovel (like the Well's shaft, DigBlows blows), stocked with Stone, Logs and Lumber in any order with R, and
// pounded up with the Hammer. The finished cellar is sunk into the ground (2026-12-24): a doorway in its timber front (+Z), steps down a passage, and a
// room 1.8 m below the grass under an earth mound (the dug earth heaped back over its log roof). Shelves line its back wall; E at them, from inside, opens the storage screen. It takes
// food only, up to CapacityKg by weight, and everything in it ages on the Cellar clock: a steady x 0.3 all year, never freezing (SpoilageRules).
// Pure and engine-free so edit-mode tests cover it.
public static class RootCellarRules
{
    public const string StoneId = "stone";
    public const string LogsId = "logs";
    public const string LumberId = "lumber";

    // --- The site (about 159 kg: 10 Stone at 5 kg, 8 Logs at 8, 4 Lumber at 5), after the digging ---

    public const int SiteStone = 10;
    public const int SiteLogs = 8;
    public const int SiteLumber = 4;
    public const int SiteDirt = 30;     // terrain digging (2026-12-24): the earth heaped back over the roof, half what the dig gives
    public const string DirtId = "dirt";
    public const int DigBlows = 60;     // twice the old 30, now that it goes down 1.8 m
    public const int BuildBlows = 40;

    // --- What it holds ---

    public const float CapacityKg = 300f;

    // Whole units of an item weighing unitKg that still fit with loadKg already stored (a tiny tolerance keeps an exact fit).
    public static int UnitsThatFit(float loadKg, float unitKg)
    {
        float room = CapacityKg - Math.Max(0f, loadKg);
        if (room <= 0.0001f)
            return 0;
        if (unitKg <= 0f)
            return int.MaxValue;
        return (int)Math.Floor((room + 0.0001f) / unitKg);
    }

    public static string KgText(float loadKg) => $"{loadKg:0} of {CapacityKg:0} kg";

    // --- The sunken cellar (local space: +Z is the front, the doorway; 0 is the grass at the door) ---
    // Terrain digging, 2026-12-24 (Mike: "recess into the ground"). The door is at ground level at 1.4, where the old ground-level cellar's stone front
    // was, so a cellar from an old save keeps its doorway. Inside, nine steps go down a covered passage to a room whose floor is FloorDepth below the
    // grass; the earth mound covers both, its apron covering the hole's edge.
    public const float FloorDepth = 1.8f;
    public const float StepRise = 0.2f;
    public const int Steps = 9;
    public const float DoorFaceZ = 1.4f;            // the doorway, at ground level
    public const float DoorHalfWidth = 0.55f;       // a 1.1 m doorway, as the Cabin's
    public const float DoorHeight = 2.05f;
    public const float InnerHalfWidth = 1.0f;       // the room, 2 m across
    public const float CeilingHeight = 2.3f;        // the room's roof logs, above its floor
    public const float PassageHalfWidth = 0.65f;    // a 1.3 m passage
    public const float PassageBackZ = -1.2f;        // where the steps end and the room begins
    public const float RoomBackZ = -3.8f;           // the room, 2 m across (InnerHalfWidth) and 2.6 m deep
    public const float ApronHalfWidth = 2.4f;       // the dirt ring round the mound, either side
    public const float ApronFrontZ = 4.2f;     // the ring covers every opened cell: the landing (to 2.8), the margin and half a cell's diagonal
    public const float ApronBackZ = -5.2f;
    public const float MoundCrown = 1.5f;           // the mound's top above the grass
    public const float StepTread = (DoorFaceZ - PassageBackZ) / Steps;
    public static readonly float ReachMetres = (float)Math.Sqrt(ApronHalfWidth * ApronHalfWidth + ApronBackZ * ApronBackZ); // the apron's farthest corner, for spacing and placement

    // The floor's height (local, 0 the ground at the door) at a distance along the cellar: 0 outside the door, one StepRise lower each tread down the passage,
    // FloorDepth below in the room.
    public static float FloorYAt(float localZ)
    {
        if (localZ >= DoorFaceZ)
            return 0f;
        if (localZ <= PassageBackZ)
            return -FloorDepth;
        int step = (int)Math.Ceiling((DoorFaceZ - localZ) / StepTread - 1e-4);
        return -StepRise * Math.Min(Steps, Math.Max(1, step));
    }

    // The entry's plank roof: EntryRoofFront over the door, sloping down along the steps to the room's roof logs (CeilingHeight over the room's floor).
    public const float EntryRoofFront = 2.2f;

    public static float EntryRoofAt(float localZ)
    {
        float back = -FloorDepth + CeilingHeight, t = (localZ - PassageBackZ) / (DoorFaceZ - PassageBackZ);
        return back + (EntryRoofFront - back) * Math.Max(0f, Math.Min(1f, t));
    }

    // The dirt ring round the dug-out, as six strips: the apron less the passage and the room. Laid flat at the grass, it covers the jagged edge of the
    // terrain hole (whole 0.94 m cells) wherever the dug-out's own walls don't, for the pit as it is dug and under the finished cellar's mound.
    public static CutRect[] ApronStrips() => new[]
    {
        new CutRect(-ApronHalfWidth, ApronHalfWidth, DoorFaceZ, ApronFrontZ),             // in front of the door
        new CutRect(-ApronHalfWidth, ApronHalfWidth, ApronBackZ, RoomBackZ),              // behind the room
        new CutRect(InnerHalfWidth, ApronHalfWidth, RoomBackZ, PassageBackZ),             // either side of the room
        new CutRect(-ApronHalfWidth, -InnerHalfWidth, RoomBackZ, PassageBackZ),
        new CutRect(PassageHalfWidth, ApronHalfWidth, PassageBackZ, DoorFaceZ),           // either side of the passage
        new CutRect(-ApronHalfWidth, -PassageHalfWidth, PassageBackZ, DoorFaceZ),
    };

    // The landing at the door (play check, 2026-12-25: Mike had to crouch to get in - the ring followed the ground, which rose 0.2-0.3 m in front of the
    // door, so a standing homesteader's head met the lintel). Near the doorway the ring is drawn down towards the threshold's level: LandingPull is 1 at
    // the door and on the flat landing in front of it, falling smoothly to 0 by the landing's front, a metre back along the passage's sides, and out
    // past the front's shoulders, so the ring still meets the ground at every edge of the apron.
    // Across, the landing is level as wide as the cells opened for it are sure to be (±0.94), and back up to the ground by LandingSideEnd, so the
    // terrain's own cells beside it barely stand over the ring (third look, 2026-12-25: a strip of snowy ground showed beside the landing).
    public const float LandingSideStart = 0.9f, LandingSideEnd = 1.6f;
    public const float LandingBack = 1f;
    // Level with the threshold for LandingFlat out from the door (so a homesteader's round foot never rests on rising ground while their head is under
    // the lintel: second play check, 2026-12-25), then easing up to the ground by LandingFront, the landing's depth (GroundCutRules.LandingRect: no
    // terrain cell stands in it).
    public const float LandingFlat = 0.6f, LandingFront = 1.4f;

    public static float LandingPull(float x, float z)
    {
        float along = z >= DoorFaceZ ? (z - DoorFaceZ - LandingFlat) / (LandingFront - LandingFlat) : (DoorFaceZ - z) / LandingBack;
        float side = (Math.Abs(x) - LandingSideStart) / (LandingSideEnd - LandingSideStart);
        return (1f - Smooth(along)) * (1f - Smooth(side));
    }

    // The ring's height over ground that stands `ground` above (or below) the threshold.
    public static float RingYAt(float ground, float x, float z) => ground * (1f - LandingPull(x, z));

    // The mound's height above the ground (play check, 2026-12-25: "the mound is perfectly round? it doesn't look real"). An earth-covered cellar is a
    // long, low barrow rather than a dome: a squarish footprint longer than it is wide, a wandering outline, sides that slump to a soft toe, its crown a
    // little forward over the room, and lumpy sod. Lumps and outline are fixed sines, so every cellar's mound is the same shape and a save redraws it.
    public const float MoundCenterZ = -2.5f, MoundHalfWidth = 2.3f, MoundHalfDepth = 2.1f;

    public static float MoundHeight(float x, float z)
    {
        double nx = x / MoundHalfWidth, nz = (z - MoundCenterZ) / MoundHalfDepth;
        double r = Math.Pow(Math.Pow(Math.Abs(nx), 2.6) + Math.Pow(Math.Abs(nz), 2.6), 1 / 2.6);
        double a = Math.Atan2(nz, nx);
        double edge = 1 - 0.16 * (0.5 + 0.25 * Math.Sin(2 * a + 1.3) + 0.25 * Math.Sin(5 * a + 0.4));
        double rn = r / edge;
        if (rn >= 1)
            return 0f;
        double profile = 1 - Smooth((float)((rn - 0.1) / 0.9));
        double lumps = 0.09 * Math.Sin(x * 2.7 + 0.3) * Math.Sin(z * 2.1 + 1.1) + 0.05 * Math.Sin(x * 5.3 + z * 1.7 + 2.2);
        return (float)(MoundCrown * profile * (1 + 0.08 * nz) + lumps * Math.Sqrt(profile));
    }

    // The earth banked over the whole dug-out (play check, 2026-12-25: from the side the passage's plank wall and its flat sod slab stood bare, and on a
    // slope the room's log roof and walls stood out of the ground behind). Over the passage and out to BermTopHalfWidth, and over the room and out to
    // RoomCoverHalfWidth, the earth is up at CoverTopAt (CoverPull 1): over the passage roof's sod, and at least RoomCoverTop over the room's roof logs.
    // From there it slopes down to the ground by the apron's sides and back. It runs from the timber front, which hides its end face (only within
    // ±BermFrontHalfWidth: beyond, it eases down to the ground before the front). The mound stands on it where it is higher.
    public const float BermTopHalfWidth = 1.1f, BermFrontHalfWidth = 1.2f, BermFrontZ = DoorFaceZ - 0.08f;
    public const float RoomCoverHalfWidth = 1.5f, RoomCoverBackZ = RoomBackZ - 0.5f;
    public const float SodOverRoof = 0.68f;                                   // the passage roof's sod slab reaches 0.64 over the planks
    public const float RoomCoverTop = -FloorDepth + CeilingHeight + 0.5f;     // 1.0: half a metre over the room's roof logs

    public static float CoverTopAt(float z) => Math.Max(EntryRoofAt(z) + SodOverRoof, RoomCoverTop);

    public static float CoverPull(float x, float z)
    {
        if (z > BermFrontZ || z < ApronBackZ)
            return 0f;
        float ax = Math.Abs(x);
        float half = BermTopHalfWidth + (RoomCoverHalfWidth - BermTopHalfWidth) * Smooth((PassageBackZ + 0.4f - z) / 0.4f);
        float side = 1f - Smooth((ax - half) / (ApronHalfWidth - 0.1f - half));
        float front = ax <= BermFrontHalfWidth ? 1f : 1f - Smooth((z - 0.5f) / (BermFrontZ - 0.07f - 0.5f));
        float back = 1f - Smooth((RoomCoverBackZ - z) / (RoomCoverBackZ - (ApronBackZ + 0.1f)));
        return side * front * back;
    }

    // The earth's top over ground that stands `ground` (local) at a point: the cover over the dug-out, with half the mound heaped on it, so the top is
    // a rounded, lumpy barrow rather than the cover's flat loaf (third look, 2026-12-25).
    public const float MoundOverCover = 0.5f;

    public static float EarthYAt(float ground, float x, float z)
    {
        float baseY = Math.Max(ground, ground + (CoverTopAt(z) - ground) * CoverPull(x, z));
        return baseY + MoundHeight(x, z) * MoundOverCover;
    }

    static float Smooth(float t)
    {
        t = Math.Max(0f, Math.Min(1f, t));
        return t * t * (3f - 2f * t);
    }

    // Whether a point (in the cellar's local space) is inside the passage or the room, or standing in the doorway: the shelves answer only there.
    public static bool IsInside(float x, float z) =>
        (Math.Abs(x) <= PassageHalfWidth + 0.05f && z >= PassageBackZ && z <= DoorFaceZ + 0.35f) ||
        (Math.Abs(x) <= InnerHalfWidth + 0.05f && z >= RoomBackZ - 0.05f && z <= PassageBackZ);

    // --- The words ---

    public static string CostText => $"{SiteStone} Stone, {SiteLogs} Logs, {SiteLumber} Lumber and {SiteDirt} Dirt";

    // A site already being hammered was stocked under the old cost, before the Dirt: it isn't asked for Dirt now.
    public static bool DirtRequired(float buildProgress) => buildProgress <= 0f;

    public static string DugBanner => $"The cellar is dug - now deliver {CostText} with R, in any order.";

    public static string BuiltMessage =>
        $"Root Cellar built. Go in and down the steps: the shelves at the back hold up to {CapacityKg:0} kg of food (E from inside), and food kept there ages a third as fast, all year, and never freezes.";

    public static string OutsidePrompt => "Root Cellar  (walk in through the door - the shelves are at the back)";

    public static string Full(string itemName) => $"The Root Cellar is full ({CapacityKg:0} kg) - no room for {itemName}.";
}
