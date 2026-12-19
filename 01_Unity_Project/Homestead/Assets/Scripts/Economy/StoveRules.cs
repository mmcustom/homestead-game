// The Wood Stove in the modular Small Cabin (docs/superpowers/specs/2026-12-18-wood-stove-design.md). Pure and engine-free.
//   The store-bought Wood Stove (HearthRules.StoveId) is set up from the Build tab in a finished modular cabin's one stove spot, on the back wall,
//   right of centre, facing into the room. Setting it up builds the cabin's fire there with the Stove piece fitted (half the wood, a pot on top);
//   the fire draws the stove, and the stove's own art is its stovepipe up through the back roof slope. With the Hammer, fire out, R takes it out whole.
public static class StoveRules
{
    public const string Name = "Wood Stove";

    // The spot in the modular cabin's own frame (6 x 4.5 m inside, the door at the front, -Z): 0.45 m in from the back wall's inner face (+2.25),
    // a metre right of centre, its door facing into the room. The heater spot is on the left wall (CabinHeat.ModularSpotLocal).
    public const float SpotX = 1.0f;
    public const float SpotZ = 1.8f;
    public const float SpotYaw = 180f;   // a fitted stove's door faces its fire's +Z (Campfire.SyncPieces): turned to face the room, away from the back wall

    // The modular cabin's floor top, above its origin (its floor pieces are 0.1 to 0.3 m): the stove and its fire stand on it.
    public const float FloorHeight = 0.3f;

    // The back roof slope's top surface in the cabin's frame (measured from the roof pieces): 4.84 m at the ridge (z = 0), 2.35 m at the eave (z = 2.95).
    public const float RidgeTop = 4.84f, EaveTop = 2.35f, EaveZ = 2.95f;
    public static float RoofTopAt(float z) => RidgeTop + (EaveTop - RidgeTop) * (z < 0f ? -z : z) / EaveZ;

    // The stovepipe's top: 0.6 m above the roof surface where it comes through.
    public const float PipeAboveRoof = 0.6f;
    public static float PipeTopAbove(float roofHeightAtPipe) => roofHeightAtPipe + PipeAboveRoof;

    public const string NotInCabin = "Set it up inside a finished cabin, at its stove spot.";
    public const string Taken = "The cabin already has a stove.";
    public const string StillLit = "Let the fire burn out first.";
}
