
// The covered porch for the modular Small Cabin (docs/superpowers/specs/2026-12-26-cabin-addons-design.md): an add-on along the front wall,
// 2 m deep, built in four steps (deck, posts, roof, then railings and steps). Its steps take over from the cabin's front steps. Pure.
public static class PorchRules
{
    public const string AddOn = "porch";
    public const string Name = "Porch";
    public const string StepsId = "porch_steps";
    public const string ReplacedSteps = "front_steps";
    public const float SpotRingX = 2.4f, SpotRingY = -2.6f;   // in front of the door, past the deck

    public const float Depth = 2.0f;
    public const int DeckSections = 3;
    public const float RoofLowAboveDeck = 2.3f;   // the roof's front edge, over the posts

    // Starting values, tuned by Mike in the blueprint asset.
    public const int DeckLogs = 2, DeckLumber = 2, PostLogs = 1, RoofLogs = 1, RoofBranches = 2, RailLumber = 1, StepsLogs = 2, StepsLumber = 1;
    public const float DeckBlowWeight = 1.5f, RoofBlowWeight = 1.5f;

    // Laying it out: nothing else may stand on the deck or its steps (ring y from the front wall out to here).
    public const float FootprintDepth = 3.3f;
    public const string Blocked = "Something is in the way of the porch.";
}
