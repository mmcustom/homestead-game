using System.Collections.Generic;
using UnityEngine;

// Slice E4 (Mike, 2026-11-28): the Power Shed Site, where a hired electrician puts the power system (ElectricRules). A PlacedStructure of this kind hands
// its look, prompts, E and R to this class. R stores power parts carried (for a labour-only job); TradingPost runs the crew and, when it is done, turns
// the site into the Power Shed, stands the racks and the generator in front of and beside it, and wires the buildings (PowerManager.WireByCrew).
// THE SWAP POINT: none yet - stakes, a sign and, while the crew works, a reel of cable and a stack of boxes, all primitives.
public static class ElectricianSite
{
    static InventoryManager Inventory => InventoryManager.Instance;
    static int Carried(string id) => Inventory != null ? Inventory.Player.Count(id) : 0;

    // What a labour-only job can take, and how many of each.
    static readonly (string id, int cap)[] Storable =
    {
        (PowerRules.InverterId, 1), (PowerRules.BatteryId, PowerRules.BatteriesPerShed), (PowerRules.PanelId, 12), (PowerRules.GeneratorId, 1), (WateringRules.GasolineId, PowerRules.GasolineCapacity),
    };

    static bool Booked(WoodPileState s) => s.jobItem == ElectricRules.CrewMarker;

    public static string Prompt(WoodPileState s)
    {
        if (Booked(s))
            return ElectricRules.CrewHasIt;
        return $"{ElectricRules.SiteName} - book the electrician in the phone's Contractors app (P)";
    }

    public static string Header(WoodPileState s)
    {
        var parts = new List<string>();
        foreach (var (id, _) in Storable)
            if (s.Count(id) > 0)
                parts.Add($"{s.Count(id)} {ItemDatabase.Get(id)?.DisplayName ?? id}");
        return $"{ElectricRules.SiteName}{(parts.Count > 0 ? " - left for the crew: " + string.Join(", ", parts) : "")}";
    }

    public static string SecondaryPrompt(WoodPileState s)
    {
        if (Booked(s))
            return "";
        if (WoodManager.HammerEquipped)
            return "Take the site up  (what is stored here comes back)";
        int n = 0;
        foreach (var (id, cap) in Storable)
            n += Mathf.Min(Carried(id), cap - s.Count(id));
        return n > 0 ? $"Leave power parts here for the electrician  ({n})" : "";
    }

    public static void Interact(WoodPileState s) => ToolStatus.Flash(Booked(s) ? ElectricRules.CrewHasIt : ElectricRules.SiteHelp(), 5f);

    public static void Secondary(WoodPileState s)
    {
        if (Inventory == null || WoodManager.Instance == null || Booked(s))
            return;
        int total = 0;
        foreach (var (id, cap) in Storable)
        {
            int n = Mathf.Min(Carried(id), cap - s.Count(id));
            if (n <= 0)
                continue;
            int removed = Inventory.Player.Remove(id, n);
            s.Add(id, removed);
            total += removed;
        }
        if (total <= 0)
            return;
        WoodManager.Instance.NotifyChanged(s);
        ToolStatus.Flash($"Left {total} power part{(total == 1 ? "" : "s")} for the electrician", 2.5f);
    }

    public static void Build(Transform parent, WoodPileState state, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        boxCenter = new Vector3(0f, 0.5f, 0f);
        boxSize = new Vector3(2.0f, 1.0f, 1.6f);
        Color stake = new Color(0.55f, 0.42f, 0.26f), flag = new Color(1f, 0.45f, 0.05f), sign = new Color(0.9f, 0.88f, 0.8f), dark = new Color(0.12f, 0.12f, 0.13f);
        foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -0.8f, 0.8f })
            {
                Piece(parent, pieces, PrimitiveType.Cube, new Vector3(x, 0.4f, z), new Vector3(0.05f, 0.8f, 0.05f), stake);
                Piece(parent, pieces, PrimitiveType.Cube, new Vector3(x, 0.78f, z), new Vector3(0.12f, 0.05f, 0.01f), flag);
            }
        Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.9f, 0.82f), new Vector3(0.6f, 0.35f, 0.03f), sign);
        Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.5f, 0.82f), new Vector3(0.05f, 0.6f, 0.05f), stake);
        // the racks' row in front, marked with a string line
        Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0f, 0.05f, ElectricRules.RackFirstZ + ElectricRules.RackSpacing), new Vector3(0.02f, 0.02f, ElectricRules.RackSpacing * 2.5f), flag);
        if (state.buildProgress > 0f)
        {
            // a cable reel and crates of parts: the pack art (Resources/Art/prop_cable_reel, prop_parts_boxes, 2026-12-04) when it exists, else the primitives
            if (Prop(parent, pieces, CableReelArt, new Vector3(-0.5f, 0f, 0f), 0f) == null)
                Piece(parent, pieces, PrimitiveType.Cylinder, new Vector3(-0.5f, 0.2f, 0f), new Vector3(0.5f, 0.2f, 0.5f), dark);
            if (Prop(parent, pieces, PartsBoxesArt, new Vector3(0.5f, 0f, -0.2f), -12f) == null)
                Piece(parent, pieces, PrimitiveType.Cube, new Vector3(0.5f, 0.25f, -0.2f), new Vector3(0.6f, 0.5f, 0.5f), new Color(0.6f, 0.5f, 0.35f));
        }
    }

    public const string CableReelArt = "prop_cable_reel", PartsBoxesArt = "prop_parts_boxes";

    // One prop from Resources/Art, sitting on the ground at the given spot and turned about the vertical; null when there is no such art.
    static GameObject Prop(Transform parent, List<GameObject> pieces, string id, Vector3 position, float yaw)
    {
        GameObject prefab = Resources.Load<GameObject>("Art/" + id);
        if (prefab == null)
            return null;
        GameObject prop = Object.Instantiate(prefab, parent, false);
        prop.name = id;
        foreach (Collider c in prop.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(c);
        prop.transform.localPosition = position;
        prop.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        pieces?.Add(prop);
        return prop;
    }

    static void Piece(Transform parent, List<GameObject> pieces, PrimitiveType shape, Vector3 position, Vector3 scale, Color color)
    {
        GameObject piece = GameObject.CreatePrimitive(shape);
        Object.DestroyImmediate(piece.GetComponent<Collider>());
        piece.transform.SetParent(parent, false);
        piece.transform.localPosition = position;
        piece.transform.localScale = scale;
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", color);
        piece.GetComponent<MeshRenderer>().SetPropertyBlock(block);
        pieces?.Add(piece);
    }
}
