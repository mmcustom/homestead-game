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
    bool dirty = true;

    public static string ArtPath(LightRules.Kind k) =>
        "Art/util_light_" + (k == LightRules.Kind.Ceiling ? "ceiling" : k == LightRules.Kind.Shop ? "shop" : k == LightRules.Kind.Outdoor ? "outdoor" : "switch");

    // A stand-in's size: width, height, depth (metres). Overhead ones hang down from the spot; wall ones have their back on the wall.
    public static Vector3 SizeOf(LightRules.Kind k) =>
        k == LightRules.Kind.Ceiling ? new Vector3(0.3f, 0.05f, 0.3f) : k == LightRules.Kind.Shop ? new Vector3(0.15f, 0.06f, 1.2f)
      : k == LightRules.Kind.Outdoor ? new Vector3(0.15f, 0.2f, 0.12f) : new Vector3(0.07f, 0.12f, 0.02f);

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
                box.GetComponent<Renderer>().material.color = k == LightRules.Kind.Outdoor || k == LightRules.Kind.Switch ? (k == LightRules.Kind.Switch ? White : Housing) : White;
            }
            box.name = LightRules.NameOf(k);
            Place(box.transform, k, new Vector3(f.x, f.y, f.z), f.yaw);
            drawn.Add(box);
            if (box.GetComponentInChildren<Collider>() == null)
                box.AddComponent<BoxCollider>();
            box.AddComponent<LightFixtureSwitch>().fit = f;
        }
    }
}
