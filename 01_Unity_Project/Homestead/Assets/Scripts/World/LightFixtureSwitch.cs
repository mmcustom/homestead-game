using UnityEngine;

// A mounted light fixture or switch (light fixtures, 2026-12-28; light switch wiring, 2026-12-28, docs/superpowers/specs/2026-12-28-light-switch-wiring-
// design.md). E on a switch flips it (a 3-way pair: either end flips the lights); E on a light says which switch runs it, or that it isn't wired yet.
// R with the Hammer takes it down and gives the part back, with every cable joined to it (to the pack; if the pack has no room for the part, it says so and
// stays up).
public class LightFixtureSwitch : MonoBehaviour, IInteractable, ISecondaryInteractable
{
    public LightFit fit;

    public const string TakeDownPrompt = "Take it down (the part and its cable come back)";
    public const string NotWired = "not wired to a switch yet";
    public const string NotFed = "not wired to the panel yet";

    // A switch: a single pole says which way it sits; a 3-way just flips the lights.
    public static string SwitchPrompt(LightRules.Kind kind, bool off, bool fed)
    {
        string what = kind == LightRules.Kind.ThreeWay ? "3-Way Switch: flip the lights" : $"Single Pole Switch: {(off ? "off - turn on" : "on - turn off")}";
        return fed ? what : $"{what} ({NotFed})";
    }

    // A light: which kind of switch runs it, or that none does.
    public static string LightPrompt(LightRules.Kind kind, LightRules.Kind? switchKind)
    {
        string name = LightRules.NameOf(kind);
        string dusk = kind == LightRules.Kind.Outdoor ? " (comes on at dusk)" : "";
        return switchKind == null ? $"{name} - {NotWired}" : $"{name} - on a {LightRules.NameOf(switchKind.Value)}{dusk}";
    }

    static LightRules.Kind? SwitchOf(PowerState s, LightFit light)
    {
        LightFit sw = LightWiring.Find(s, light.link);
        return sw != null && LightRules.IsSwitch(sw.Kind) ? sw.Kind : (LightRules.Kind?)null;
    }

    public string InteractionPrompt
    {
        get
        {
            PowerManager power = PowerManager.Instance;
            if (fit == null || power == null)
                return "";
            return LightRules.IsSwitch(fit.Kind) ? SwitchPrompt(fit.Kind, fit.off, LightWiring.Fed(power.State, fit)) : LightPrompt(fit.Kind, SwitchOf(power.State, fit));
        }
    }

    public bool CanInteract(PlayerController player) => fit != null && PowerManager.Instance != null;

    public void Interact(PlayerController player)
    {
        PowerManager power = PowerManager.Instance;
        if (fit == null || power == null)
            return;
        if (!LightRules.IsSwitch(fit.Kind))
        {
            LightRules.Kind? sw = SwitchOf(power.State, fit);
            ToolStatus.Flash(sw == null ? "Not wired yet - Build tab, Power: Wire lights and switches." : $"It's on a {LightRules.NameOf(sw.Value)} - flip it there.", 3f);
            return;
        }
        bool closed = power.Flip(fit);
        string why = !closed ? "" : !LightWiring.Fed(power.State, fit) ? $" (it's {NotFed})"
                   : !PowerManager.WiredIn(power.State, fit.buildingId) ? " (no power here yet - the building has no live run)"
                   : !power.State.powered ? " (the batteries are flat)" : "";
        ToolStatus.Flash($"Lights {(closed ? "on" : "off")}{why}.", 2.5f);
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
        power.TakeDown(fit, out int feet2, out int feet3);
        int lost = 0;
        if (feet2 > 0)
            lost += feet2 - inv.AddToPlayer(LightWiring.Cable2Id, feet2);
        if (feet3 > 0)
            lost += feet3 - inv.AddToPlayer(LightWiring.Cable3Id, feet3);
        string cable = feet2 + feet3 > 0 ? $" and {feet2 + feet3} ft of cable" : "";
        string spill = lost > 0 ? $" ({lost} ft of cable didn't fit in your pack)" : "";
        ToolStatus.Flash($"Took down the {LightRules.NameOf(fit.Kind)}{cable}.{spill}", 3f);
    }
}
