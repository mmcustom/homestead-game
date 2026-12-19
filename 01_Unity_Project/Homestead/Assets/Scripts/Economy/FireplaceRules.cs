// The stone Fireplace & Chimney for the modular Small Cabin (docs/superpowers/specs/2026-12-19-stone-fireplace-design.md): an add-on of the
// cabin's own blueprint, laid out from the Build tab outside the right gable end, stocked and hammered in two pieces, giving an open-hearth
// fire. Pure and engine-free so edit-mode tests cover it.
public static class FireplaceRules
{
    public const string Name = "Fireplace & Chimney";
    public const string AddOn = "fireplace";
    public const string HearthId = "fireplace_hearth";
    public const string ChimneyId = "fireplace_chimney";
    public const string HearthName = "Hearth & Firebox";
    public const string ChimneyName = "Chimney";
    public const string ReplacedWall = "wall_right_1";   // the right wall's middle (window) section

    // Starting values (Mike, "about"); he tunes them in the blueprint asset.
    public const int HearthStone = 8, HearthClay = 3, ChimneyStone = 8, ChimneyClay = 2;
    public const float BlowWeight = 3f;                  // three times a wall's Hammer blows

    // The chimney's top stands this far above the ridge (the real rule: 2 ft above anything within 10 ft).
    public const float ChimneyAboveRidge = 0.6f;

    // The chimney's top in the cabin's own space, over its cap, for the smoke (Art/Blender_Work/fireplace: the stack's centre 0.53 m outside the
    // wall's centre line, the cap's top at 5.84).
    public const float ChimneyTopX = 3.68f, ChimneyTopY = 5.85f;

    // The fire, in the cabin's own space: the right wall's inside face is at x +3.0 (6 m inside), its outside face at +3.3, and the opening is
    // centred on z 0. It burns in the stone firebox outside the wall (0.77 m deep, Art/Blender_Work/fireplace), facing into the room (-X).
    public const float FireX = 3.55f, FireZ = 0f, FireYaw = -90f;

    // The fireplace's footprint outside the right wall, in cabin space, for "something is in the way" (the stone is 2.1 m wide, 1.04 m deep).
    public const float FootprintMinX = 3.3f, FootprintMaxX = 4.25f, FootprintHalfZ = 1.1f;

    public const string LaidOut = "Fireplace laid out - stock its pieces and build them with the Hammer.";
    public const string Built = "Fireplace built - feed it with R and light it with E.";
    public const string NotFinished = "Lay it out on a finished cabin's right gable end.";
    public const string Taken = "This cabin already has a fireplace.";
    public const string Blocked = "Something is in the way of the chimney.";
    public const string TakeDownLit = "Take down the fireplace (put the fire out first)";
    public const string TakeDownOut = "Take down the fireplace (gives back half its stone)";
    public const string StillLit = "Let the fire burn out first.";
    public const string DismantleLit = "Can't dismantle the Small Cabin - let the fireplace burn out first.";
    public const string Cancelled = "Fireplace cancelled - what was stocked is back, and half of what was built.";
    public const string TakenDown = "Fireplace taken down - the window wall is back.";
}
