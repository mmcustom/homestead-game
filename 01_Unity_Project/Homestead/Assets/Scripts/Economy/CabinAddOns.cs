using System.Collections.Generic;

// The modular Small Cabin's add-ons (docs/superpowers/specs/2026-12-26-cabin-addons-design.md): optional pieces of its own blueprint, laid
// out from the Build tab on the finished cabin, then stocked and hammered piece by piece. One entry each: its id (the blueprint pieces'
// addOn), its name, where the Build tab's ghost snaps on the cabin (in the blueprint's ring coordinates) and what the player is told.
// Pure and engine-free so edit-mode tests cover it. Each add-on's Build kind is in the game assembly (WoodManager.AddOnKind).
public sealed class CabinAddOn
{
    public string Id, Name;
    public float SpotRingX, SpotRingY;   // where its Build ghost snaps, in ring coordinates (X along the front wall, Y front to back), on the ground
    public string LaidOut, Taken, NotFinished, Cancelled, TakenDown, Info;
}

public static class CabinAddOns
{
    public static readonly IReadOnlyList<CabinAddOn> All = new List<CabinAddOn>
    {
        new CabinAddOn
        {
            Id = FireplaceRules.AddOn, Name = FireplaceRules.Name, SpotRingX = 6.925f, SpotRingY = 2.4f,
            LaidOut = FireplaceRules.LaidOut, Taken = FireplaceRules.Taken, NotFinished = FireplaceRules.NotFinished,
            Cancelled = FireplaceRules.Cancelled, TakenDown = FireplaceRules.TakenDown,
            Info = "Outside a finished cabin's right gable end. Built from Stone and Clay with the Hammer.",
        },
        new CabinAddOn
        {
            Id = ShutterRules.AddOn, Name = ShutterRules.Name, SpotRingX = ShutterRules.SpotRingX, SpotRingY = ShutterRules.SpotRingY,
            LaidOut = "Shutters laid out - stock each pair with Lumber and build it with the Hammer.",
            Taken = "This cabin already has its shutters laid out.",
            NotFinished = "Lay them out at a finished cabin's front-left window.",
            Cancelled = "Shutters cancelled - what was stocked is back, and half of what was built.",
            TakenDown = "Shutters taken down.",
            Info = "On a finished cabin's windows. A pair per window, built from Lumber with the Hammer.",
        },
        new CabinAddOn
        {
            Id = FlowerBoxRules.AddOn, Name = FlowerBoxRules.Name, SpotRingX = FlowerBoxRules.SpotRingX, SpotRingY = FlowerBoxRules.SpotRingY,
            LaidOut = "Flower boxes laid out - stock each with Logs and Dirt and build it with the Hammer.",
            Taken = "This cabin already has its flower boxes laid out.",
            NotFinished = "Lay them out at a finished cabin's front-right window.",
            Cancelled = "Flower boxes cancelled - what was stocked is back, and half of what was built.",
            TakenDown = "Flower boxes taken down.",
            Info = "Under a finished cabin's windows. Built from Logs and Dirt with the Hammer.",
        },
        new CabinAddOn
        {
            Id = PorchRules.AddOn, Name = PorchRules.Name, SpotRingX = PorchRules.SpotRingX, SpotRingY = PorchRules.SpotRingY,
            LaidOut = "Porch laid out - stock its pieces and build them with the Hammer, deck first.",
            Taken = "This cabin already has a porch laid out.",
            NotFinished = "Lay it out in front of a finished cabin's door.",
            Cancelled = "Porch cancelled - what was stocked is back, and half of what was built.",
            TakenDown = "Porch taken down - the front steps are back.",
            Info = "Along a finished cabin's front. Built from Logs, Lumber and Branches with the Hammer; its steps take over from the front steps.",
        },
    };

    public static CabinAddOn ById(string id)
    {
        foreach (CabinAddOn a in All)
            if (a.Id == id)
                return a;
        return null;
    }

    public static string NameOf(string id) => ById(id)?.Name ?? id;
}
