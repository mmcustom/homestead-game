
// The covered porch for the modular Small Cabin (docs/superpowers/specs/2026-12-26-cabin-addons-design.md): an add-on along the front wall,
// 2 m deep, built in four steps (deck, posts, roof, then railings and steps). Its steps take over from the cabin's front steps. Pure.
public static class PorchRules
{
    public const string AddOn = "porch";
    public const string Name = "Porch";
    public const string StepsId = "porch_steps";
    public const string ReplacedSteps = "front_steps";
    public const string StepsJoinDeck = "porch_deck_1";   // the deck section in front of the door, that joins the porch steps to it
    public const float SpotRingX = 2.4f, SpotRingY = -2.6f;   // in front of the door, past the deck

    public const float Depth = 2.0f;
    public const int DeckSections = 3;
    // The roof's front edge, over the posts (the posts stand from 0.2 m to 2.33 m). The cabin's front eave is only about 2.35 m up, so the porch
    // roof's back edge runs 0.3 m up under the cabin's shingles (it floated above them before, Mike's playtest 2026-12-26) and slopes out at
    // 9 degrees, leaving about 2 m above the deck to walk under.
    public const float RoofLowAboveDeck = 2.13f;
    public const float RoofPitch = 9f;
    public const float RoofBackReach = 1.25f;   // from the deck's middle line toward the cabin, under the shingles
    public const float StepsRun = 1.45f;   // the steps' run out from the deck edge, down to the ground

    // Starting values, tuned by Mike in the blueprint asset.
    public const int DeckLogs = 2, DeckLumber = 2, PostLogs = 1, RoofLogs = 1, RoofBranches = 2, RailLumber = 1, StepsLogs = 2, StepsLumber = 1;
    public const float DeckBlowWeight = 1.5f, RoofBlowWeight = 1.5f;

    // Laying it out: nothing else may stand on the deck or its steps (ring y from the front wall out to here).
    public const float FootprintDepth = 3.7f;   // the deck's front edge at 2.15, plus the steps' run
    public const string Blocked = "Something is in the way of the porch.";
}
