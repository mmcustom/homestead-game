using System.Collections.Generic;
using UnityEngine;

// The fitted electrical panels (buried utilities, 2026-12-27): each building's load center on its wall (indoor or the weatherproof outdoor one) and the
// Drilled Well's fused disconnect on a short post, redrawn whenever the power state changes. One swap point each (Resources/Art/util_panel_indoor,
// util_panel_outdoor, util_disconnect); plain gray boxes until the models are in.
public class PanelViews : MonoBehaviour
{
    public const string IndoorArt = "Art/util_panel_indoor", OutdoorArt = "Art/util_panel_outdoor", DisconnectArt = "Art/util_disconnect";
    static readonly Color Gray = new Color(0.62f, 0.63f, 0.64f), PostColour = new Color(0.45f, 0.35f, 0.24f);

    PowerManager subscribed;
    readonly List<GameObject> drawn = new List<GameObject>();
    bool dirty = true;

    // A panel's box: width, height, depth (metres).
    public static Vector3 SizeOf(UtilityRules.Mount m) =>
        m == UtilityRules.Mount.Indoor ? new Vector3(0.36f, 0.6f, 0.1f) : m == UtilityRules.Mount.Outdoor ? new Vector3(0.36f, 0.64f, 0.12f) : new Vector3(0.13f, 0.22f, 0.13f);

    // Puts a panel (or its ghost) with its back on the wall at the spot, its face toward yaw; the spot is the panel's middle height.
    public static void Place(Transform t, UtilityRules.Mount m, Vector3 spot, float yaw)
    {
        Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
        Vector3 size = SizeOf(m);
        t.SetPositionAndRotation(spot + turn * Vector3.forward * (size.z * 0.5f), turn);
    }

    void LateUpdate()
    {
        PowerManager power = PowerManager.Instance;
        if (power != subscribed)
        {
            if (subscribed != null)
                subscribed.Changed -= MarkDirty;
            subscribed = power;
            if (power != null)
                power.Changed += MarkDirty;
            dirty = true;
        }
        if (power != null && SeatFitted(power))
        {
            dirty = true;
            TrenchVisuals.PanelsMoved();
        }
        if (dirty && power != null)
            Rebuild(power);
    }

    // Panels fitted before they were seated on the wall (Mike, 2026-12-29: "the panels need to actually mount to the structures") hang where the aim hit
    // under an eave or off a log: each wall panel is checked once, when its building is drawn, and moved onto that building's nearest wall face on its
    // side (from a point 0.3 m in front of it, so one already on the wall stays put). True when one moved.
    public const float OldPanelReach = 6f;
    readonly HashSet<PanelFit> checkedFits = new HashSet<PanelFit>();

    bool SeatFitted(PowerManager power)
    {
        bool moved = false;
        WoodManager wood = WoodManager.Instance;
        if (wood == null)
            return false;
        foreach (PanelFit p in power.State.panels)
        {
            if (checkedFits.Contains(p))
                continue;
            var m = (UtilityRules.Mount)p.mount;
            GameObject view = m == UtilityRules.Mount.Disconnect ? null : wood.ViewOf(p.buildingId);
            if (m != UtilityRules.Mount.Disconnect && view == null)
                continue; // not drawn yet: check it once it is
            checkedFits.Add(p);
            if (view == null)
                continue;
            var box = PowerManager.BoxOf(p.buildingId);
            if (!box.exists)
                continue;
            Vector3 at = new Vector3(p.x, p.y, p.z);
            Vector3 front = Quaternion.Euler(0f, p.yaw, 0f) * Vector3.forward * 0.3f;
            if (!PanelFitting.SeatOnWall(view.transform, new Vector2(box.centre.x, box.centre.z), at + front, m, OldPanelReach, out Vector3 seat, out float yaw))
                continue;
            float moveBy = new Vector2(seat.x - at.x, seat.z - at.z).magnitude;
            if (moveBy < 0.03f && Mathf.Abs(Mathf.DeltaAngle(yaw, p.yaw)) < 2f)
                continue;
            p.x = seat.x;
            p.z = seat.z;
            p.yaw = yaw;
            moved = true;
        }
        return moved;
    }

    void OnDestroy()
    {
        if (subscribed != null)
            subscribed.Changed -= MarkDirty;
        Clear();
    }

    void MarkDirty() => dirty = true;

    void Clear()
    {
        foreach (GameObject g in drawn)
            if (g != null)
                Destroy(g);
        drawn.Clear();
    }

    void Rebuild(PowerManager power)
    {
        dirty = false;
        Clear();
        foreach (PanelFit p in power.State.panels)
        {
            var m = (UtilityRules.Mount)p.mount;
            var root = new GameObject($"Panel {p.buildingId}");
            root.transform.SetParent(transform, false);
            drawn.Add(root);
            string artPath = m == UtilityRules.Mount.Indoor ? IndoorArt : m == UtilityRules.Mount.Outdoor ? OutdoorArt : DisconnectArt;
            GameObject art = Resources.Load<GameObject>(artPath);
            GameObject box;
            if (art != null)
                box = Instantiate(art, root.transform);
            else
            {
                box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.transform.SetParent(root.transform, false);
                box.transform.localScale = SizeOf(m);
                box.GetComponent<Renderer>().material.color = Gray;
            }
            box.name = UtilityRules.MountName(m);
            Place(box.transform, m, new Vector3(p.x, p.y, p.z), p.yaw);
            // E on it: pull the wire in, then its main breaker (PanelSwitch).
            if (box.GetComponentInChildren<Collider>() == null)
                box.AddComponent<BoxCollider>();
            box.AddComponent<PanelSwitch>().buildingId = p.buildingId;
            if (m == UtilityRules.Mount.Disconnect && art == null)
            {
                // its post, from the ground to just under the box
                Terrain t = Terrain.activeTerrain;
                float ground = t != null ? t.SampleHeight(new Vector3(p.x, 0f, p.z)) + t.transform.position.y : p.y - 1.2f;
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = "Disconnect Post";
                post.transform.SetParent(root.transform, false);
                float h = Mathf.Max(0.3f, p.y - 0.11f - ground);
                Quaternion turn = Quaternion.Euler(0f, p.yaw, 0f);
                post.transform.SetPositionAndRotation(new Vector3(p.x, ground + h * 0.5f, p.z) - turn * Vector3.forward * 0.06f, turn);
                post.transform.localScale = new Vector3(0.09f, h, 0.09f);
                post.GetComponent<Renderer>().material.color = PostColour;
            }
        }
    }
}
