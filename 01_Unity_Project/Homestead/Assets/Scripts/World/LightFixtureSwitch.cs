using UnityEngine;

// A mounted light fixture or switch (light fixtures, 2026-12-28, docs/superpowers/specs/2026-12-28-light-fixtures-design.md). E on a switch or an indoor
// light turns the building's indoor lights on or off; an outdoor light runs itself from dusk to dawn. R with the Hammer takes it down and gives the part
// back (to the pack; if the pack is full, it says so and stays up).
public class LightFixtureSwitch : MonoBehaviour, IInteractable, ISecondaryInteractable
{
    public LightFit fit;

    public const string TakeDownPrompt = "Take it down (the part comes back)";

    public static string PromptFor(LightRules.Kind kind, bool on, string building) =>
        kind == LightRules.Kind.Outdoor ? "Outdoor Light (on from dusk to dawn)" : $"Lights in the {building}: {(on ? "on - turn off" : "off - turn on")}";

    string BuildingName => Earthworks.NameOf != null ? Earthworks.NameOf(fit.buildingId) : "building";

    public string InteractionPrompt
    {
        get
        {
            PowerManager power = PowerManager.Instance;
            return fit == null || power == null ? "" : PromptFor(fit.Kind, power.LightsOnIn(fit.buildingId), BuildingName);
        }
    }

    public bool CanInteract(PlayerController player) => fit != null && PowerManager.Instance != null;

    public void Interact(PlayerController player)
    {
        PowerManager power = PowerManager.Instance;
        if (fit == null || power == null)
            return;
        if (fit.Kind == LightRules.Kind.Outdoor)
        {
            ToolStatus.Flash("It comes on by itself from dusk to dawn.", 2.5f);
            return;
        }
        bool on = power.FlipLights(fit.buildingId);
        string why = on && !PowerManager.WiredIn(power.State, fit.buildingId) ? " (no power here yet - the building has no live run)"
                   : on && !power.State.powered ? " (the batteries are flat)" : "";
        ToolStatus.Flash($"Lights in the {BuildingName} {(on ? "on" : "off")}{why}.", 2.5f);
    }

    public string SecondaryPrompt => WoodManager.HammerEquipped ? TakeDownPrompt : "";

    public void SecondaryInteract(PlayerController player)
    {
        PowerManager power = PowerManager.Instance;
        InventoryManager inv = InventoryManager.Instance;
        if (fit == null || power == null || inv == null || !WoodManager.HammerEquipped)
            return;
        string item = LightRules.ItemOf(fit.Kind);
        if (inv.AddToPlayer(item, 1) < 1)
        {
            ToolStatus.Flash("No room in your pack for it.", 2.5f);
            return;
        }
        power.TakeDown(fit);
        ToolStatus.Flash($"Took down the {LightRules.NameOf(fit.Kind)}.", 2.5f);
    }
}
