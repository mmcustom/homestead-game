using UnityEngine;

// E on a panel (buried utilities, 2026-12-27; Mike): with the conduit laid and connected at both ends, either panel pulls the wire through ("we should
// click on the either panel to pull in the wire"); after that E flips the panel's breaker (a plain switch for now: "power shouldn't come on until you
// turn both breakers (or switches for now) on at each panel"). Two kinds: a building's own panel (its main breaker), and the Power Shed's main panel
// where a run comes in (that run's breaker), drawn by TrenchVisuals at the top of the run's riser.
public class PanelSwitch : MonoBehaviour, IInteractable
{
    public bool mainPanel;   // the shed's main panel (by trenchId); else a building's panel (by buildingId)
    public int buildingId;
    public int trenchId;

    Earthworks Works => Earthworks.Instance;

    TrenchSave Trench()
    {
        if (Works == null)
            return null;
        return mainPanel ? Works.TrenchById(trenchId) : Works.TrenchFeeding(buildingId);
    }

    int Target => mainPanel ? (Trench() != null ? Trench().runTo : 0) : buildingId;

    bool CanPull()
    {
        TrenchSave t = Trench();
        return t != null && !t.wired && Works.PullProblem(t.id) == null;
    }

    bool IsOn()
    {
        PowerManager power = PowerManager.Instance;
        if (power == null)
            return false;
        if (mainPanel)
        {
            WireRun w = power.RunOfTrench(trenchId);
            return w != null && !w.feederOff;
        }
        PanelFit p = power.PanelOf(buildingId);
        return p != null && !p.breakerOff;
    }

    string TargetName => Earthworks.NameOf != null && Target != 0 ? Earthworks.NameOf(Target) : "building";

    public static string PromptFor(string where, string target, bool canPull, bool on)
    {
        bool main = where == "main";
        if (canPull)
            return main ? $"Pull the wire to the {target}" : "Pull the wire from the Power Shed";
        string state = on ? "on - turn off" : "off - turn on";
        return main ? $"Breaker for the {target}: {state}" : $"{target} main breaker: {state}";
    }

    // Auto-routed conduit trenches (2026-12-28): a building's panel with no run yet (none laid, none from an older save) stakes a trench to it instead.
    public static string StakePrompt(string target) => $"Stake a trench to the {target}";

    bool NoRunYet()
    {
        PowerManager power = PowerManager.Instance;
        return !mainPanel && Trench() == null && power != null && !PowerManager.HasRunIn(power.State, buildingId);
    }

    public string InteractionPrompt => NoRunYet() ? StakePrompt(TargetName) : PromptFor(mainPanel ? "main" : "building", TargetName, CanPull(), IsOn());

    public bool CanInteract(PlayerController player) => PowerManager.Instance != null;

    public void Interact(PlayerController player)
    {
        PowerManager power = PowerManager.Instance;
        if (power == null)
            return;
        if (NoRunYet())
        {
            TrenchStaking.Begin(buildingId);
            return;
        }
        TrenchSave t = Trench();
        if (t != null && !t.wired)
        {
            // Not wired yet: pull it, or say what stands in the way (the breaker waits for the wire).
            if (Works.PullWire(t.id, out string why))
            {
                ToolStatus.Flash(UtilityRules.Wired, 5f);
                return;
            }
            if (why != UtilityRules.AlreadyWired)
            {
                ToolStatus.Flash(why, 3f);
                return;
            }
        }
        bool on = mainPanel ? power.ToggleFeeder(trenchId) : power.TogglePanel(buildingId);
        string name = mainPanel ? $"The breaker for the {TargetName}" : $"The {TargetName}'s main breaker";
        string after = on && t != null && !Works.RunLive(t.id) ? " (no power yet: the trench isn't filled in)" : "";
        ToolStatus.Flash($"{name} is {(on ? "on" : "off")}{after}.", 3f);
    }
}
