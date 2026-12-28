using UnityEngine;
using UnityEngine.InputSystem;

// Mounting a light fixture or switch (light fixtures, 2026-12-28, docs/superpowers/specs/2026-12-28-light-fixtures-design.md; Mike: "just because a
// building has electric to it, doesn't mean there are lights in the building"), from the Build tab's Power entries, as the panels are fitted
// (PanelFitting). A ceiling or shop light: stand inside a building that can be powered and aim up; the ghost sits where the aim meets the building's light
// height (PowerManager.LightHeight). An outdoor light or a switch: aim at the building's wall (outside face, inside face), as UtilityRules.WallSpot tells
// them apart. Green when it may go there, red with the reason; a click mounts it, taking the part from the pack and then the barns (WoodManager.Spend).
// The Hammer is needed in the pack. Esc or a right click cancels. While it is on, PlacementMode.Active is true.
public class LightFitting : MonoBehaviour
{
    const float Reach = 6f, AimRange = 12f;

    static LightFitting instance;

    public static bool Active => instance != null && (instance.fitting || Time.frameCount <= instance.endedFrame + 1);

    bool fitting;
    int beganFrame = -10, endedFrame = -10;
    LightRules.Kind kind;
    PlayerController player;
    GameObject ghost;
    Material good, bad;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    public static void Begin(LightRules.Kind k)
    {
        if (instance == null)
        {
            var go = new GameObject("Light Fitting") { hideFlags = HideFlags.DontSave };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<LightFitting>();
        }
        instance.kind = k;
        instance.fitting = true;
        instance.beganFrame = Time.frameCount;
        instance.player = FindFirstObjectByType<PlayerController>();
        instance.MakeGhost();
    }

    void MakeGhost()
    {
        if (ghost != null)
            Destroy(ghost);
        ghost = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ghost.name = "Light Ghost";
        ghost.hideFlags = HideFlags.DontSave;
        Destroy(ghost.GetComponent<Collider>());
        DontDestroyOnLoad(ghost);
        ghost.transform.localScale = LightViews.SizeOf(kind) + Vector3.one * 0.02f;
        if (good == null)
        {
            good = Tint(new Color(0.35f, 0.95f, 0.35f, 1f));
            bad = Tint(new Color(0.95f, 0.3f, 0.25f, 1f));
        }
        ghost.SetActive(false);
    }

    static Material Tint(Color color)
    {
        Shader unlit = Shader.Find("HDRP/Unlit") ?? Shader.Find("Unlit/Color");
        var m = new Material(unlit) { hideFlags = HideFlags.DontSave };
        if (m.HasProperty("_UnlitColor"))
            m.SetColor("_UnlitColor", color);
        m.color = color;
        return m;
    }

    void End(string message)
    {
        fitting = false;
        endedFrame = Time.frameCount;
        if (ghost != null)
            ghost.SetActive(false);
        if (message != null)
            ToolStatus.Flash(message, 3f);
    }

    bool StillFitting()
    {
        GameManager game = GameManager.Instance;
        if (game != null && game.State != GameState.Playing)
            return false;
        return player != null && PowerManager.Instance != null && WoodManager.Instance != null;
    }

    // The building that can be powered which the homesteader stands inside (null when none).
    WoodPileState Inside()
    {
        Vector3 at = player.transform.position;
        foreach (WoodPileState p in WoodManager.Instance.Piles)
        {
            if (!PowerManager.Wireable(p.kind))
                continue;
            var box = PowerManager.BoxOf(p.id);
            if (box.exists && UtilityRules.WallDistance(box.centre.x, box.centre.z, box.half.x, box.half.z, box.yaw, at.x, at.z) <= 0f)
                return p;
        }
        return null;
    }

    // The building (that can be powered) under the crosshair, and where the aim hit it.
    WoodPileState Aimed(out Vector3 aim, out Vector3 normal)
    {
        aim = Vector3.zero;
        normal = Vector3.up;
        Camera cam = Camera.main;
        if (cam == null || !Physics.Raycast(new Ray(cam.transform.position, cam.transform.forward), out RaycastHit hit, AimRange, ~0, QueryTriggerInteraction.Ignore))
            return null;
        aim = hit.point;
        normal = hit.normal;
        WoodManager wood = WoodManager.Instance;
        foreach (WoodPileState p in wood.Piles)
        {
            if (!PowerManager.Wireable(p.kind))
                continue;
            GameObject view = wood.ViewOf(p.id);
            if (view != null && hit.collider.transform.IsChildOf(view.transform))
                return p;
        }
        return null;
    }

    static float Ground(float x, float z)
    {
        Terrain t = Terrain.activeTerrain;
        return t != null ? t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y : 0f;
    }

    static float Flat(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    void LateUpdate()
    {
        if (!fitting)
            return;
        if (!StillFitting())
        {
            End(null);
            return;
        }
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool settled = Time.frameCount > beganFrame + 1;
        if (settled && ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || (mouse != null && mouse.rightButton.wasPressedThisFrame)))
        {
            End($"Cancelled - no {LightRules.NameOf(kind)} mounted.");
            return;
        }

        WoodPileState building;
        string problem = null;
        Vector3 at = Vector3.zero;
        float yaw = 0f;
        if (LightRules.Overhead(kind))
        {
            building = Inside();
            if (building == null)
                problem = LightRules.StandInside;
            else
            {
                var box = PowerManager.BoxOf(building.id);
                float height = building.position.y + PowerManager.LightHeight(building.kind);
                Transform cam = Camera.main != null ? Camera.main.transform : null;
                (bool ok, float x, float z) spot = cam != null
                    ? LightRules.OverheadSpot(cam.position.x, cam.position.y, cam.position.z, cam.forward.x, cam.forward.y, cam.forward.z, height)
                    : (false, 0f, 0f);
                // a shop light runs along the building's length
                yaw = box.yaw + (box.half.x > box.half.z ? 90f : 0f);
                if (!spot.ok)
                    problem = LightRules.AimUp;
                else if (UtilityRules.WallDistance(box.centre.x, box.centre.z, box.half.x, box.half.z, box.yaw, spot.x, spot.z) > 0f)
                    problem = LightRules.AimUp;
                at = new Vector3(spot.x, height, spot.z);
            }
        }
        else
        {
            building = Aimed(out Vector3 aim, out Vector3 normal);
            if (building == null)
                problem = LightRules.AimAtWall;
            else
            {
                var box = PowerManager.BoxOf(building.id);
                var spot = UtilityRules.WallSpot(aim.x, aim.z, Ground(aim.x, aim.z), normal.x, normal.z, box.centre.x, box.centre.z);
                at = new Vector3(spot.x, aim.y, spot.z);
                yaw = spot.yaw;
                bool outside = spot.mount == UtilityRules.Mount.Outdoor;
                if (Mathf.Abs(normal.y) > 0.5f)
                    problem = LightRules.AimAtWall;
                else if (kind == LightRules.Kind.Outdoor && !outside)
                    problem = LightRules.AimOutside;
                else if (kind == LightRules.Kind.Switch && outside)
                    problem = LightRules.AimInside;
            }
        }
        string item = LightRules.ItemOf(kind);
        if (problem == null && Flat(player.transform.position, at) > Reach)
            problem = "too far";
        else if (problem == null && WoodManager.Have(item) <= 0)
            problem = LightRules.Needs(kind);
        else if (problem == null && !InventoryManager.Instance.Player.Has(WoodManager.HammerId))
            problem = LightRules.NeedsHammer;

        bool show = building != null && (problem == null || problem == LightRules.Needs(kind) || problem == LightRules.NeedsHammer || problem == "too far" ||
                                         (!LightRules.Overhead(kind) && problem != LightRules.AimAtWall));
        if (ghost != null)
        {
            ghost.SetActive(show);
            if (show)
            {
                LightViews.Place(ghost.transform, kind, at, yaw);
                ghost.GetComponent<Renderer>().sharedMaterial = problem == null ? good : bad;
            }
        }
        string name = LightRules.NameOf(kind);
        ToolStatus.Report((problem != null ? $"{name} - {problem}" : $"{name} - click to mount it in the {WoodManager.PileName(building.kind)}") +
                          "\nLeft click: mount    Esc / Right click: cancel", -1f, true, true);

        if (!settled || mouse == null || !mouse.leftButton.wasPressedThisFrame)
            return;
        if (problem != null)
        {
            ToolStatus.Flash(problem, 2.5f);
            return;
        }
        if (WoodManager.Spend(item, 1) < 1)
        {
            ToolStatus.Flash(LightRules.Needs(kind), 2.5f);
            return;
        }
        PowerManager.Instance.Mount(new LightFit { buildingId = building.id, kind = (int)kind, x = at.x, y = at.y, z = at.z, yaw = yaw });
        string after = kind == LightRules.Kind.Outdoor ? " It comes on at dusk." : kind == LightRules.Kind.Switch ? " E on it turns the lights on and off." :
                       PowerManager.WiredIn(PowerManager.Instance.State, building.id) ? "" : " It lights once the building has power.";
        End($"Mounted the {name} in the {WoodManager.PileName(building.kind)}.{after}");
    }
}
