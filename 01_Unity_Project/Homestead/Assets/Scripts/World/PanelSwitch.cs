using UnityEngine;

// E on a panel (buried utilities, 2026-12-27; Mike): with the conduit laid and connected at both ends, either panel pulls the wire through ("we should
// click on the either panel to pull in the wire"); after that E flips the panel's breaker (a plain switch for now: "power shouldn't come on until you
// turn both breakers (or switches for now) on at each panel"). Two kinds: a building's own panel (its main breaker), and the Power Shed's main panel
// where a run comes in (that run's breaker), drawn by TrenchVisuals at the top of the run's riser.
public class PanelSwitch : MonoBehaviour, IInteractable, ISecondaryInteractable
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
        // An old straight run (no trench) gives way to a trench run (Mike, 2026-12-28), so only a trench run stops it.
        return !mainPanel && Trench() == null && power != null && !PowerManager.HasTrenchRunIn(power.State, buildingId);
    }

    // R on a building's panel with power (Mike, 2026-12-28: "from panel A to panel B"; "a new run and panel in the barn from the cabin"): lays out a run
    // from this building to the nearest other building with its panel fitted (Q the next).
    public const string RunFromPrompt = "Run power from here to another building";

    bool CanFeedFromHere()
    {
        PowerManager power = PowerManager.Instance;
        return !mainPanel && power != null && PowerManager.HasRunIn(power.State, buildingId) && (Earthworks.CanFeed == null || Earthworks.CanFeed(buildingId));
    }

    public string SecondaryPrompt => CanFeedFromHere() ? RunFromPrompt : "";

    public void SecondaryInteract(PlayerController player)
    {
        if (!CanFeedFromHere())
            return;
        if (!TrenchStaking.BeginFrom(buildingId))
            ToolStatus.Flash("no other building has its panel fitted and needs a run - fit one (Build tab, Power)", 3f);
    }

    // Review I4: while a trench to it is staked or being dug, the panel says what comes next.
    public static string StakedPrompt(string source) => $"Trench staked from the {source} - dig it, then lay the conduit (E on a stake)";

    string StakedSource()
    {
        TrenchSave staked = Works != null ? Works.TrenchStakedTo(buildingId) : null;
        if (staked == null)
            return null;
        int from = staked.plannedFrom;
        if (from == 0)
            Works.RunEnds(staked, out from, out _);
        return Earthworks.NameOf != null && from != 0 ? Earthworks.NameOf(from) : "Power Shed";
    }

    public string InteractionPrompt
    {
        get
        {
            if (!NoRunYet())
                return PromptFor(mainPanel ? "main" : "building", TargetName, CanPull(), IsOn()) + Info();
            string source = StakedSource();
            return source != null ? StakedPrompt(source) : StakePrompt(TargetName);
        }
    }

    // Electrical realism (2026-12-28; Mike: "i do want to be true as possible to the actual systems equipment and hardware"): a building's panel shows its
    // 60 A main, its 15 A lighting circuits, last hour's load and amps, and the voltage drop on its feeder; the shed's breaker its feeder.
    public static string InfoLine(int circuits, int tripped, float watts, float drop, bool overContinuous)
    {
        string line = $"{CircuitRules.FeederAmps} A main, 120/240 V - {circuits} lighting circuit{(circuits == 1 ? "" : "s")} ({CircuitRules.BranchAmps} A) - " +
                      $"{watts:0} W ({CircuitRules.FeederAmpsDrawn(watts):0.0} A) - {drop:0.0}% voltage drop";
        if (drop > CircuitRules.DropWarnPercent)
            line += $" (over {CircuitRules.DropWarnPercent:0}%: a long run for this load)";
        if (overContinuous)
            line += $" - a lighting circuit is over 80% of its {CircuitRules.BranchAmps} A ({CircuitRules.BranchContinuousWatts:0} W continuous)";
        return tripped > 0 ? line + " - " + CircuitRules.Tripped(tripped) : line;
    }

    string Info()
    {
        PowerManager power = PowerManager.Instance;
        if (power == null)
            return "";
        if (mainPanel)
        {
            WireRun run = power.RunOfTrench(trenchId);
            return run == null ? "" : $"\n{CircuitRules.FeederAmps} A double-pole breaker, {CircuitRules.FeederWire}, {run.metres:0} m - {power.DropPercent(run.targetId):0.0}% voltage drop";
        }
        return "\n" + InfoLine(LightWiring.Circuits(power.State, buildingId), LightWiring.TrippedIn(power.State, buildingId), power.BuildingWatts(buildingId), power.DropPercent(buildingId),
                                 LightWiring.OverContinuous(power.State, buildingId));
    }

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
        // a tripped lighting breaker is reset before the main is touched (electrical realism, 2026-12-28)
        if (!mainPanel)
        {
            int reset = power.ResetBreakers(buildingId);
            if (reset > 0)
            {
                ToolStatus.Flash($"Reset {reset} tripped 15 A lighting breaker{(reset == 1 ? "" : "s")} in the {TargetName}.", 3f);
                return;
            }
        }
        bool on = mainPanel ? power.ToggleFeeder(trenchId) : power.TogglePanel(buildingId);
        string name = mainPanel ? $"The breaker for the {TargetName}" : $"The {TargetName}'s main breaker";
        string after = on && t != null && !Works.RunLive(t.id) ? " (no power yet: the trench isn't filled in)" : "";
        ToolStatus.Flash($"{name} is {(on ? "on" : "off")}{after}.", 3f);
    }
}
