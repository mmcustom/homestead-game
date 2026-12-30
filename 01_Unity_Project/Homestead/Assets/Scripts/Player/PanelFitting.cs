using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Fitting a building's electrical panel (buried utilities, 2026-12-27, docs/superpowers/specs/2026-12-27-buried-utilities-design.md; Mike): from the Build
// tab's Electrical Panel (indoor), Electrical Panel (outdoor) or Fused Disconnect. Aim at a building's wall within reach: a ghost sits where the aim hits
// it (UtilityRules.WallSpot; the disconnect on its post by UtilityRules.Spot), green when it may go there and red with the reason when not. Click fits it,
// taking the part from the pack, then the barns near the player (WoodManager.Have / Spend; Mike, after Playtest A); Esc or a right click cancels. The
// Hammer is needed in the pack. While it is on, PlacementMode.Active is true.
public class PanelFitting : MonoBehaviour
{
    const float Reach = 6f, AimRange = 12f;

    static PanelFitting instance;

    public static bool Active => instance != null && (instance.fitting || Time.frameCount <= instance.endedFrame + 1);

    bool fitting;
    int beganFrame = -10, endedFrame = -10;
    UtilityRules.Mount mount;
    PlayerController player;
    GameObject ghost;
    Material good, bad;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    // Buildings with room on an inside wall for a panel (Claude's list, open to change): the cabins, the barns, the Workshop, the Potter Shed and the
    // Smithy. Greenhouses, hoop houses and the open Kitchen take only the outdoor panel.
    public static bool RoomInside(PileKind kind) =>
        WoodManager.IsFinishedCabin(kind) || WoodManager.IsBarn(kind) || kind == PileKind.Workshop || kind == PileKind.PotterShed || kind == PileKind.Smithy;

    // Fits a panel into the power state, taking its part from the pack: false (with why) when the building has one already or the part isn't carried.
    public static bool FitInto(PowerState s, int buildingId, UtilityRules.Mount m, Vector3 at, float yaw, Func<string, int> packCount,
                               Func<string, int, int> packTake, out string why)
    {
        why = null;
        if (s.panels.Exists(p => p.buildingId == buildingId))
        {
            why = "it has a panel already";
            return false;
        }
        string item = UtilityRules.MountItem(m);
        if (packCount(item) <= 0)
        {
            why = "needs a " + ItemName(item);
            return false;
        }
        packTake(item, 1);
        s.panels.Add(new PanelFit { buildingId = buildingId, mount = (int)m, x = at.x, y = at.y, z = at.z, yaw = yaw, breakerOff = true });   // fitted off (Mike)
        return true;
    }

    // Seating a wall panel (Mike's playtest, 2026-12-29: "the panels need to actually mount to the structures"). The aim's hit, dropped to chest height,
    // can be under the eaves, off a roof edge, a rounded log or the porch, so the panel is put on the building's own nearest wall face at that height
    // instead: horizontal rays all round from near, only this building's colliders, only an upright face on the mount's side (outside for the outdoor
    // panel, inside for the indoor one). The spot is on the face, at near's height; yaw faces the way the face does. False when no such face is in reach.
    public const float SeatReach = 2f;
    const int SeatRays = 48;

    public static bool SeatOnWall(Transform building, Vector2 centre, Vector3 near, UtilityRules.Mount m, float reach, out Vector3 spot, out float yaw)
    {
        spot = Vector3.zero;
        yaw = 0f;
        if (building == null || m == UtilityRules.Mount.Disconnect)
            return false;
        float best = float.MaxValue;
        for (int i = 0; i < SeatRays; i++)
        {
            float a = i * Mathf.PI * 2f / SeatRays;
            var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            foreach (RaycastHit h in Physics.RaycastAll(near, dir, reach, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.distance >= best || !h.collider.transform.IsChildOf(building))
                    continue;
                Vector3 n = h.normal;
                if (Mathf.Abs(n.y) > 0.5f)
                    continue;
                n.y = 0f;
                n.Normalize();
                bool outward = n.x * (h.point.x - centre.x) + n.z * (h.point.z - centre.y) >= 0f;
                if (outward != (m == UtilityRules.Mount.Outdoor))
                    continue;
                best = h.distance;
                spot = new Vector3(h.point.x, near.y, h.point.z);
                yaw = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg;
            }
        }
        return best < float.MaxValue;
    }

    static string ItemName(string id) =>
        id == UtilityRules.PanelId ? "Load Center" : id == UtilityRules.OutdoorPanelId ? "Outdoor Load Center" : "Fused Disconnect";

    public static void Begin(UtilityRules.Mount m)
    {
        if (instance == null)
        {
            var go = new GameObject("Panel Fitting") { hideFlags = HideFlags.DontSave };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PanelFitting>();
        }
        instance.mount = m;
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
        ghost.name = "Panel Ghost";
        ghost.hideFlags = HideFlags.DontSave;
        Destroy(ghost.GetComponent<Collider>());
        DontDestroyOnLoad(ghost);
        ghost.transform.localScale = PanelViews.SizeOf(mount);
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
            End("Cancelled - no panel fitted.");
            return;
        }

        WoodPileState building = Aimed(out Vector3 aim, out Vector3 normal);
        string problem = null;
        Vector3 at = Vector3.zero;
        float yaw = 0f;
        if (building == null)
            problem = mount == UtilityRules.Mount.Disconnect ? "aim at a Drilled Well with its pump" : "aim at a building that can be powered";
        else
        {
            var box = PowerManager.BoxOf(building.id);
            bool well = building.kind == PileKind.DrilledWell;
            UtilityRules.Mount face = mount;
            if (mount == UtilityRules.Mount.Disconnect)
            {
                var spot = UtilityRules.Spot(box.centre.x, box.centre.z, box.half.x, box.half.z, box.yaw, aim.x, aim.z, mount);
                at = new Vector3(spot.x, Ground(spot.x, spot.z) + spot.height, spot.z);
                yaw = spot.yaw;
            }
            else
            {
                // Playtest A (Mike, 2026-12-27): on the wall right where the aim hits it, not on the building's box.
                var spot = UtilityRules.WallSpot(aim.x, aim.z, Ground(aim.x, aim.z), normal.x, normal.z, box.centre.x, box.centre.z);
                at = new Vector3(spot.x, spot.y, spot.z);
                yaw = spot.yaw;
                face = spot.mount;
            }
            if (Array.IndexOf(UtilityRules.MountsFor(RoomInside(building.kind), well), mount) < 0)
                problem = well ? "a well takes the Fused Disconnect" : mount == UtilityRules.Mount.Indoor ? "no room inside - fit the outdoor panel" : "not here";
            else if (Mathf.Abs(normal.y) > 0.5f && mount != UtilityRules.Mount.Disconnect)
                problem = "aim at a wall";
            else if (face != mount)
                problem = mount == UtilityRules.Mount.Indoor ? "aim at an inside wall" : "aim at an outside wall";
            else if (mount != UtilityRules.Mount.Disconnect)
            {
                // onto the wall itself at chest height, not hanging under the eave or off a log where the aim hit (Mike, 2026-12-29)
                Vector3 off = new Vector3(normal.x, 0f, normal.z).normalized * 0.3f;
                GameObject view = WoodManager.Instance.ViewOf(building.id);
                if (view != null && SeatOnWall(view.transform, new Vector2(box.centre.x, box.centre.z), at + off, mount, SeatReach, out Vector3 seat, out float seatYaw))
                {
                    at = seat;
                    yaw = seatYaw;
                }
                else
                    problem = "aim at the wall itself";
            }
            if (problem == null)
            {
                if (PowerManager.Instance.PanelOf(building.id) != null)
                    problem = "it has a panel already";
                else if (Flat(player.transform.position, at) > Reach)
                    problem = "too far";
                else if (WoodManager.Have(UtilityRules.MountItem(mount)) <= 0)
                    problem = "needs a " + ItemName(UtilityRules.MountItem(mount));
                else if (!InventoryManager.Instance.Player.Has(WoodManager.HammerId))
                    problem = "needs the Hammer";
            }
        }

        if (ghost != null)
        {
            ghost.SetActive(building != null);
            if (building != null)
            {
                PanelViews.Place(ghost.transform, mount, at, yaw);
                ghost.GetComponent<Renderer>().sharedMaterial = problem == null ? good : bad;
            }
        }
        string name = UtilityRules.MountName(mount);
        ToolStatus.Report((problem != null ? $"{name} - {problem}" : $"{name} - click to fit it on the {WoodManager.PileName(building.kind)}") +
                          "\nLeft click: fit    Esc / Right click: cancel", -1f, true, true);

        if (!settled || mouse == null || !mouse.leftButton.wasPressedThisFrame)
            return;
        if (problem != null)
        {
            ToolStatus.Flash(problem, 2.5f);
            return;
        }
        if (FitInto(PowerManager.Instance.State, building.id, mount, at, yaw, id => WoodManager.Have(id), (id, n) => WoodManager.Spend(id, n), out string why))
        {
            PowerManager.Instance.RunsChanged();
            End($"Fitted the {name} on the {WoodManager.PileName(building.kind)}.");
        }
        else
            ToolStatus.Flash(why, 2.5f);
    }

    // The building (or well, for the disconnect) under the crosshair that can take this mount, and where the aim hit it.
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
            bool fits = mount == UtilityRules.Mount.Disconnect ? p.kind == PileKind.DrilledWell : PowerManager.Wireable(p.kind);
            if (!fits)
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
}
