using System.Collections.Generic;
using UnityEngine;

// A hidden nest out in the yard (free range, FR1): a little scrape in the grass with the eggs a hen has laid there. E picks them up.
// Swap point: Resources/Art/livestock_hidden_nest replaces the drawn scrape; the eggs are drawn on top either way.
public class HiddenNestView : MonoBehaviour, IInteractable
{
    public const string ArtPath = "Art/livestock_hidden_nest";
    static readonly Dictionary<int, HiddenNestView> views = new Dictionary<int, HiddenNestView>();
    static readonly Color Straw = new Color(0.62f, 0.52f, 0.33f), Shell = new Color(0.93f, 0.88f, 0.78f);

    int nestId;
    int drawnEggs = -1;
    bool drawnSitting;
    float floor;
    Transform eggsRoot;

    HiddenNest Nest => LivestockManager.Instance != null ? LivestockManager.Instance.Nests.Find(n => n.id == nestId) : null;

    // Makes, updates and removes the nest objects to match the saved nests.
    public static void Sync(List<HiddenNest> nests)
    {
        var keep = new HashSet<int>();
        if (nests != null)
            foreach (HiddenNest nest in nests)
            {
                keep.Add(nest.id);
                if (!views.TryGetValue(nest.id, out HiddenNestView view) || view == null)
                    views[nest.id] = view = Make(nest);
                view.Redraw(nest);
            }
        foreach (int id in new List<int>(views.Keys))
            if (!keep.Contains(id))
            {
                if (views[id] != null)
                    Destroy(views[id].gameObject);
                views.Remove(id);
            }
    }

    static HiddenNestView Make(HiddenNest nest)
    {
        var go = new GameObject("Hidden Nest " + nest.id);
        var p = new Vector3(nest.x, 0f, nest.z);
        p.y = Ground(p);
        go.transform.position = p;
        var art = Resources.Load<GameObject>(ArtPath);
        bool hasModel = art != null;
        if (hasModel)
        {
            GameObject model = Instantiate(art, go.transform, false);
            model.transform.localRotation = Quaternion.Euler(0f, (nest.id * 137.5f) % 360f, 0f);
            foreach (Collider c in model.GetComponentsInChildren<Collider>())
                Destroy(c);
        }
        else
        {
            var scrape = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(scrape.GetComponent<Collider>());
            scrape.transform.SetParent(go.transform, false);
            scrape.transform.localScale = new Vector3(0.35f, 0.02f, 0.35f);
            scrape.GetComponent<Renderer>().material.color = Straw;
        }
        var box = go.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.1f, 0f);
        box.size = new Vector3(0.45f, 0.25f, 0.45f);
        var view = go.AddComponent<HiddenNestView>();
        view.nestId = nest.id;
        view.floor = hasModel ? FreeRangeRules.HiddenNestFloor : 0.01f; // the drawn scrape is only 2 cm thick
        return view;
    }

    void Redraw(HiddenNest nest)
    {
        int eggs = Mathf.Min(FreeRangeRules.HiddenNestCap, Mathf.FloorToInt(nest.eggs));
        bool sitting = nest.sitterId != 0;
        if (eggs == drawnEggs && sitting == drawnSitting)
            return;
        drawnEggs = eggs;
        drawnSitting = sitting;
        if (eggsRoot != null)
            Destroy(eggsRoot.gameObject);
        eggsRoot = new GameObject("Eggs").transform;
        eggsRoot.SetParent(transform, false);
        for (int i = 0; i < eggs; i++)
        {
            var egg = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(egg.GetComponent<Collider>());
            egg.transform.SetParent(eggsRoot, false);
            FreeRangeRules.NestEggSpot(i, floor, out float x, out float y, out float z);
            egg.transform.localPosition = new Vector3(x, y, z);
            egg.transform.localScale = new Vector3(0.045f, 0.06f, 0.045f);
            egg.GetComponent<Renderer>().material.color = Shell;
        }
    }

    static float Ground(Vector3 at)
    {
        Terrain terrain = Terrain.activeTerrain;
        return terrain != null ? terrain.SampleHeight(at) + terrain.transform.position.y : at.y;
    }

    // --- E ---
    public string InteractionPrompt
    {
        get
        {
            HiddenNest nest = Nest;
            if (nest == null)
                return "";
            if (nest.sitterId != 0)
                return "A hen is sitting here. Leave her be.";
            int eggs = Mathf.FloorToInt(nest.eggs);
            return eggs > 0 ? $"A hidden nest: pick up {eggs} egg{(eggs == 1 ? "" : "s")}" : "A hidden nest (no eggs yet)";
        }
    }

    public bool CanInteract(PlayerController player)
    {
        HiddenNest nest = Nest;
        return nest != null && nest.sitterId == 0 && nest.eggs >= 1f;
    }

    public void Interact(PlayerController player)
    {
        if (LivestockManager.Instance == null)
            return;
        int got = LivestockManager.Instance.PickNest(nestId);
        ToolStatus.Banner(got > 0 ? $"Found a hidden nest: {got} egg{(got == 1 ? "" : "s")}." : "No room in your pack for the eggs.", 6f, "chickens");
    }
}
