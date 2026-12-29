using System.Collections.Generic;
using UnityEngine;

// The mounted light fixtures and switches (light fixtures, 2026-12-28), redrawn whenever the power state changes, like the panels (PanelViews). One swap
// point each (Resources/Art/util_light_ceiling, util_light_shop, util_light_outdoor, util_light_switch); plain primitives until the models are in. The
// glow itself is PowerManager's (one Light per lit fixture).
public class LightViews : MonoBehaviour
{
    static readonly Color White = new Color(0.92f, 0.92f, 0.9f), Housing = new Color(0.25f, 0.26f, 0.27f);

    PowerManager subscribed;
    readonly List<GameObject> drawn = new List<GameObject>();
    bool dirty = true, cableShown;

    public static string ArtPath(LightRules.Kind k) =>
        "Art/util_light_" + (k == LightRules.Kind.Ceiling ? "ceiling" : k == LightRules.Kind.Shop ? "shop" : k == LightRules.Kind.Outdoor ? "outdoor" : k == LightRules.Kind.ThreeWay ? "switch3" : "switch");

    // A stand-in's size: width, height, depth (metres). Overhead ones hang down from the spot; wall ones have their back on the wall.
    public static Vector3 SizeOf(LightRules.Kind k) =>
        k == LightRules.Kind.Ceiling ? new Vector3(0.3f, 0.05f, 0.3f) : k == LightRules.Kind.Shop ? new Vector3(0.15f, 0.06f, 1.2f)
      : k == LightRules.Kind.Outdoor ? new Vector3(0.15f, 0.2f, 0.12f) : new Vector3(0.07f, 0.12f, 0.02f);   // either switch

    // Puts a fixture (or its ghost) at its spot: overhead ones just under it, wall ones with their back on the wall facing yaw.
    public static void Place(Transform t, LightRules.Kind k, Vector3 spot, float yaw)
    {
        Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
        Vector3 size = SizeOf(k);
        Vector3 at = LightRules.Overhead(k) ? spot + Vector3.down * (size.y * 0.5f) : spot + turn * Vector3.forward * (size.z * 0.5f);
        t.SetPositionAndRotation(at, turn);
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
        // the cable shows only while wiring (Mike's first playtest, 2026-12-28)
        if (WireLinking.Active != cableShown)
            dirty = true;
        if (dirty && power != null)
            Rebuild(power);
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
        if (power.State.fixtures == null)
            return;
        foreach (LightFit f in power.State.fixtures)
        {
            LightRules.Kind k = f.Kind;
            GameObject art = Resources.Load<GameObject>(ArtPath(k));
            GameObject box;
            if (art != null)
                box = Instantiate(art, transform);
            else
            {
                box = GameObject.CreatePrimitive(k == LightRules.Kind.Ceiling ? PrimitiveType.Cylinder : PrimitiveType.Cube);
                box.transform.SetParent(transform, false);
                Vector3 size = SizeOf(k);
                // a cylinder primitive is 2 m tall: halve its height to the disc's
                box.transform.localScale = k == LightRules.Kind.Ceiling ? new Vector3(size.x, size.y * 0.5f, size.z) : size;
                box.GetComponent<Renderer>().material.color = k == LightRules.Kind.Outdoor ? Housing : White;
            }
            box.name = LightRules.NameOf(k);
            Place(box.transform, k, new Vector3(f.x, f.y, f.z), f.yaw);
            drawn.Add(box);
            if (box.GetComponentInChildren<Collider>() == null)
                box.AddComponent<BoxCollider>();
            box.AddComponent<LightFixtureSwitch>().fit = f;
            LetThrough(box);
        }
        cableShown = WireLinking.Active;
        if (cableShown)
            DrawCable(power);
    }

    // The homesteader walks through fixtures and switches; the E/R aim still finds them (Mike's first playtest, 2026-12-28: "i can't walk under it").
    static void LetThrough(GameObject box)
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player == null)
            return;
        Collider[] mine = player.GetComponentsInChildren<Collider>();
        foreach (Collider c in box.GetComponentsInChildren<Collider>())
            foreach (Collider m in mine)
                Physics.IgnoreCollision(c, m);
    }

    static readonly Color Cable = new Color(0.85f, 0.85f, 0.8f);

    // The cable (light switch wiring, 2026-12-28): each light to its switch, each 3-way pair once, each fed switch to its panel, up to the light height,
    // across and down, as LightWiring.Path lays it (and charges for it).
    void DrawCable(PowerManager power)
    {
        PowerState s = power.State;
        foreach (LightFit f in s.fixtures)
        {
            float ceiling = PowerManager.CeilingY(f.buildingId);
            LightFit other = LightWiring.Find(s, f.link);
            bool sw = LightRules.IsSwitch(f.Kind);
            if (other != null && (!sw || (LightRules.IsSwitch(other.Kind) && f.id < other.id)))
                DrawPath(LightWiring.Path(f.x, f.y, f.z, other.x, other.y, other.z, ceiling));
            PanelFit panel = sw && f.panelFeet > 0 ? power.PanelOf(f.buildingId) : null;
            if (panel != null)
                DrawPath(LightWiring.Path(f.x, f.y, f.z, panel.x, panel.y, panel.z, ceiling));
        }
    }

    void DrawPath(List<(float x, float y, float z)> path)
    {
        for (int i = 1; i < path.Count; i++)
        {
            Vector3 a = new Vector3(path[i - 1].x, path[i - 1].y, path[i - 1].z), b = new Vector3(path[i].x, path[i].y, path[i].z);
            float length = Vector3.Distance(a, b);
            if (length < 0.01f)
                continue;
            GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leg.name = "Cable";
            Destroy(leg.GetComponent<Collider>());
            leg.transform.SetParent(transform, false);
            Vector3 along = (b - a) / length;
            leg.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.LookRotation(along, Mathf.Abs(along.y) > 0.9f ? Vector3.forward : Vector3.up));
            leg.transform.localScale = new Vector3(0.02f, 0.02f, length);
            leg.GetComponent<Renderer>().material.color = Cable;
            drawn.Add(leg);
        }
    }
}
