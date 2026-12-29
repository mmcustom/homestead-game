using UnityEngine;
using UnityEngine.InputSystem;

// Wiring lights and switches (light switch wiring, 2026-12-28, docs/superpowers/specs/2026-12-28-light-switch-wiring-design.md; Mike: "lights should
// come from either a single pole or 3-way switch, which should get wired to the panel"), from the Build tab's Power entry. Click one thing, then the
// other: a light and a switch (14/2), a switch and its building's panel (14/2), two 3-way switches (14/3). The cable lays itself up to the light height,
// across and down (LightWiring.Path) and its feet come from the pack, then the barns. Stays on for the next link; Esc or a right click lets go of the
// first pick, or ends it. While it is on, PlacementMode.Active is true.
public class WireLinking : MonoBehaviour
{
    const float Reach = 6f, AimRange = 8f;

    static WireLinking instance;

    public static bool Active => instance != null && (instance.wiring || Time.frameCount <= instance.endedFrame + 1);

    public const string Keys = "Left click: pick    Esc / Right click: let go, or stop wiring";

    bool wiring;
    int beganFrame = -10, endedFrame = -10;
    LightFit first;
    PlayerController player;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    public static void Begin()
    {
        if (instance == null)
        {
            var go = new GameObject("Wire Linking") { hideFlags = HideFlags.DontSave };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<WireLinking>();
        }
        instance.wiring = true;
        instance.first = null;
        instance.beganFrame = Time.frameCount;
        instance.player = FindFirstObjectByType<PlayerController>();
    }

    void End(string message)
    {
        wiring = false;
        first = null;
        endedFrame = Time.frameCount;
        if (message != null)
            ToolStatus.Flash(message, 3f);
    }

    // What the crosshair is on: a light or switch, or a building's panel (its building id), and how far away.
    void Aimed(out LightFit fit, out int panelOf, out Vector3 at)
    {
        fit = null;
        panelOf = 0;
        at = Vector3.zero;
        Camera cam = Camera.main;
        if (cam == null || !Physics.Raycast(new Ray(cam.transform.position, cam.transform.forward), out RaycastHit hit, AimRange, ~0, QueryTriggerInteraction.Ignore))
            return;
        at = hit.point;
        LightFixtureSwitch part = hit.collider.GetComponentInParent<LightFixtureSwitch>();
        if (part != null)
        {
            fit = part.fit;
            return;
        }
        PanelSwitch panel = hit.collider.GetComponentInParent<PanelSwitch>();
        if (panel != null && !panel.mainPanel)
            panelOf = panel.buildingId;
    }

    static string NameOf(LightFit f) => LightRules.NameOf(f.Kind);

    // Cable spent short of a run goes back to the pack (review, 2026-12-28), not lost.
    static void PutBack(string cable, int spent)
    {
        if (spent > 0 && InventoryManager.Instance != null)
            InventoryManager.Instance.AddToPlayer(cable, spent);
    }

    void LateUpdate()
    {
        if (!wiring)
            return;
        GameManager game = GameManager.Instance;
        PowerManager power = PowerManager.Instance;
        if ((game != null && game.State != GameState.Playing) || player == null || power == null || WoodManager.Instance == null)
        {
            End(null);
            return;
        }
        if (first != null && !power.State.fixtures.Contains(first))
            first = null;
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool settled = Time.frameCount > beganFrame + 1;
        if (settled && ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || (mouse != null && mouse.rightButton.wasPressedThisFrame)))
        {
            if (first != null)
                first = null;
            else
                End("Done wiring.");
            return;
        }

        Aimed(out LightFit fit, out int panelOf, out Vector3 at);
        bool near = Vector3.Distance(player.transform.position, at) <= Reach;
        string problem = null, cable = null, what = fit != null ? NameOf(fit) : panelOf != 0 ? "panel" : null;
        int feet = 0;
        if (first != null && what != null)
        {
            if (fit != null)
            {
                problem = LightWiring.Problem(power.State, first, fit);
                cable = LightWiring.CableFor(first, fit);
                feet = LightWiring.Feet(LightWiring.Path(first.x, first.y, first.z, fit.x, fit.y, fit.z, PowerManager.CeilingY(first.buildingId)));
            }
            else
            {
                PanelFit panel = power.PanelOf(panelOf);
                problem = panelOf != first.buildingId ? LightWiring.OtherBuilding : LightWiring.PanelProblem(power.State, first, panel != null);
                cable = LightWiring.Cable2Id;
                if (panel != null)
                    feet = LightWiring.Feet(LightWiring.Path(first.x, first.y, first.z, panel.x, panel.y, panel.z, PowerManager.CeilingY(first.buildingId)));
            }
            if (problem == null && !near)
                problem = "too far";
            if (problem == null && WoodManager.Have(cable) < feet)
                problem = $"needs {feet} ft of {LightWiring.CableName(cable)} (you have {WoodManager.Have(cable)})";
        }
        else if (first == null && what == "panel")
            problem = "start at a light or a switch";
        else if (what != null && !near)
            problem = "too far";

        string line = first == null
            ? (what == null ? "Wire - click a light or a switch" : problem != null ? $"Wire - {what}: {problem}" : $"Wire - click to start at this {what}")
            : what == null ? $"Wire from the {NameOf(first)} - click what it goes to"
            : problem != null ? $"Wire the {NameOf(first)} to the {what} - {problem}"
            : $"Wire the {NameOf(first)} to the {what}: {feet} ft of {LightWiring.CableName(cable)} - click";
        ToolStatus.Report(line + "\n" + Keys, -1f, true, true);

        if (!settled || mouse == null || !mouse.leftButton.wasPressedThisFrame || what == null)
            return;
        if (problem != null)
        {
            ToolStatus.Flash(problem, 2.5f);
            return;
        }
        if (first == null)
        {
            first = fit;
            return;
        }
        int spent = WoodManager.Spend(cable, feet);
        if (spent < feet)
        {
            PutBack(cable, spent);
            ToolStatus.Flash($"needs {feet} ft of {LightWiring.CableName(cable)}", 2.5f);
            return;
        }
        if (fit != null)
            power.Wire(first, fit, feet);
        else
            power.WirePanel(first, feet);
        ToolStatus.Flash($"Wired the {NameOf(first)} to the {what} ({feet} ft of {LightWiring.CableName(cable)}).", 3f);
        first = null;
    }
}
