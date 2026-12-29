using System.Collections.Generic;
using UnityEngine;

// Slice E3 (Mike, 2026-11-28): the cordless platform (CordlessRules has the numbers and the words).
//   The pack in the tool: PortableLight saves its charge (packWh) with the player. Draw takes watt-hours from it; when it runs dry the empty comes back to
//   the pack as an Empty Battery Pack and the next charged one carried is clipped in by itself.
//   The Battery Charger: a PlacedStructure plugged into a wireable building within 6 m. It hands its look, prompts, E and R to this class; PowerManager's
//   hour calls Hour, which charges one empty pack an hour while that building has power.
// THE SWAP POINT: Resources/Art/structure_batterycharger; the tools' icons come from Resources/Art/item_<id> (in hand they are ToolViewPrimitives' shapes).
public static class CordlessTools
{
    static InventoryManager Inventory => InventoryManager.Instance;
    static int Carried(string id) => Inventory != null ? Inventory.Player.Count(id) : 0;

    // --- The pack ---

    static bool usedOnce;

    public static float PackWh => PortableLight.Instance != null ? PortableLight.Instance.packWh : 0f;

    // Whether wh can be drawn now (from the pack in the tool, topped up by a charged one carried).
    public static bool CanDraw(float wh) => PackWh >= wh || Carried(CordlessRules.PackId) > 0;

    // Takes wh from the pack in the tool, clipping in a charged one when it runs out. False (taking nothing) when there is no charge to be had.
    public static bool Draw(float wh)
    {
        PortableLight light = PortableLight.Instance;
        if (light == null || Inventory == null)
            return false;
        if (light.packWh < wh)
        {
            if (Carried(CordlessRules.PackId) <= 0)
                return false;
            Inventory.Player.Remove(CordlessRules.PackId, 1);
            if (light.packWh > 0f)
                Inventory.AddToPlayer(CordlessRules.EmptyPackId, 1); // what was left in the old one is too little for the job
            light.packWh = CordlessRules.PackWh;
            ToolStatus.Flash("Clipped in a fresh Battery Pack", 2f);
        }
        if (!usedOnce && JournalManager.Instance != null)
        {
            usedOnce = true;
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.CordlessPlaced);
        }
        light.packWh -= wh;
        if (light.packWh <= 0.001f)
        {
            light.packWh = 0f;
            Inventory.AddToPlayer(CordlessRules.EmptyPackId, 1);
            ToolStatus.Flash(Carried(CordlessRules.PackId) > 0 ? "The Battery Pack is flat - the next one goes in when you work" : "The Battery Pack is flat", 2.5f);
        }
        return true;
    }

    public static string PackLine() => CordlessRules.PackLine(PackWh, Carried(CordlessRules.PackId));

    // --- The Charger ---

    // The building a charger is plugged into: the nearest wireable one within reach, or null.
    public static WoodPileState BuildingOf(WoodPileState charger)
    {
        WoodManager wood = WoodManager.Instance;
        if (wood == null || charger == null)
            return null;
        return BuildingNear(wood, charger.position);
    }

    public static WoodPileState BuildingNear(WoodManager wood, Vector3 point)
    {
        WoodPileState best = null;
        float bestD = CordlessRules.ChargerReachMetres;
        foreach (WoodPileState pile in wood.Piles)
        {
            if (!PowerManager.Wireable(pile.kind))
                continue;
            // A barn or greenhouse is long: measured from its end wall, not its middle.
            float half = WoodManager.IsBarn(pile.kind) || WoodManager.IsWalkIn(pile.kind) ? WoodManager.HouseLength(pile.kind) / 2f : 0f;
            float d = Vector2.Distance(new Vector2(pile.position.x, pile.position.z), new Vector2(point.x, point.z)) - half;
            if (d <= bestD)
            {
                best = pile;
                bestD = d;
            }
        }
        return best;
    }

    static bool Powered(WoodPileState charger)
    {
        WoodPileState building = BuildingOf(charger);
        return building != null && PowerManager.Instance != null && PowerManager.Instance.HasPower(building);
    }

    // A Wall Tool Rack with a Battery Charger on it (2026-12-23) charges the empty packs on the rack the same way.
    public static bool IsCharging(WoodPileState pile) =>
        pile.kind == PileKind.BatteryCharger || pile.kind == PileKind.WallToolRack && pile.Count(CordlessRules.ChargerId) > 0;

    // One empty pack charged an hour on every powered charger.
    public static void Hour(WoodManager wood)
    {
        foreach (WoodPileState pile in wood.Piles)
        {
            if (!IsCharging(pile) || pile.Count(CordlessRules.EmptyPackId) <= 0 || !Powered(pile))
                continue;
            pile.Take(CordlessRules.EmptyPackId, 1);
            pile.Add(CordlessRules.PackId, 1);
            PowerManager.Instance.AddLoadWh(CordlessRules.ChargeWhFromWall, BuildingOf(pile)?.id ?? 0);
            wood.NotifyChanged(pile);
        }
    }

    public static string Header(WoodPileState s)
    {
        WoodPileState building = BuildingOf(s);
        return CordlessRules.ChargerHeader(Powered(s), s.Count(CordlessRules.EmptyPackId), s.Count(CordlessRules.PackId), building != null ? WoodManager.PileName(building.kind) : null);
    }

    public static string Prompt(WoodPileState s) => CordlessRules.ChargerPrompt(s.Count(CordlessRules.PackId));

    public static string SecondaryPrompt(WoodPileState s)
    {
        if (WoodManager.HammerEquipped)
            return $"Take the {CordlessRules.ChargerName} down  (it comes back whole, with the packs on it)";
        int room = CordlessRules.ChargerBays - s.Count(CordlessRules.EmptyPackId) - s.Count(CordlessRules.PackId);
        return CordlessRules.ChargerLoadPrompt(Carried(CordlessRules.EmptyPackId), room);
    }

    // E: take the charged packs.
    public static void Interact(WoodPileState s)
    {
        int n = s.Count(CordlessRules.PackId);
        if (n <= 0 || Inventory == null)
        {
            ToolStatus.Flash(Header(s), 3f);
            return;
        }
        int added = Inventory.AddToPlayer(CordlessRules.PackId, n);
        if (added > 0)
        {
            s.Take(CordlessRules.PackId, added);
            WoodManager.Instance.NotifyChanged(s);
        }
        ToolStatus.Flash(added > 0 ? $"Took {added} charged Battery Pack{(added == 1 ? "" : "s")}" : "No room to carry them", 2.5f);
    }

    // R: put the empty packs carried on charge.
    public static void Secondary(WoodPileState s)
    {
        if (Inventory == null || WoodManager.Instance == null)
            return;
        int room = CordlessRules.ChargerBays - s.Count(CordlessRules.EmptyPackId) - s.Count(CordlessRules.PackId);
        int n = Mathf.Min(room, Carried(CordlessRules.EmptyPackId));
        if (n <= 0)
            return;
        int removed = Inventory.Player.Remove(CordlessRules.EmptyPackId, n);
        s.Add(CordlessRules.EmptyPackId, removed);
        WoodManager.Instance.NotifyChanged(s);
        ToolStatus.Flash(Powered(s) ? $"Put {removed} pack{(removed == 1 ? "" : "s")} on charge - one an hour" : $"Put {removed} pack{(removed == 1 ? "" : "s")} on - it charges once its building is wired and has power", 3f);
    }

    public static void Build(Transform parent, WoodPileState state, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        boxCenter = new Vector3(0f, 0.45f, 0f);
        boxSize = new Vector3(0.6f, 0.9f, 0.45f);
        GameObject prefab = Resources.Load<GameObject>("Art/structure_batterycharger");
        int packs = state.Count(CordlessRules.EmptyPackId) + state.Count(CordlessRules.PackId);
        if (prefab != null)
        {
            GameObject art = Object.Instantiate(prefab, parent, false);
            art.name = prefab.name;
            foreach (Collider c in art.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(c);
            for (int i = 1; i <= CordlessRules.ChargerBays; i++)
                foreach (Transform t in art.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Pack_" + i)
                        t.gameObject.SetActive(i <= packs);
            pieces?.Add(art);
            return;
        }
        Piece(parent, pieces, new Vector3(0f, 0.38f, 0f), new Vector3(0.6f, 0.76f, 0.4f), new Color(0.45f, 0.33f, 0.2f));      // the bench
        Piece(parent, pieces, new Vector3(0f, 0.8f, 0f), new Vector3(0.4f, 0.08f, 0.16f), new Color(0.12f, 0.12f, 0.13f));      // the charger
        for (int i = 0; i < packs; i++)
            Piece(parent, pieces, new Vector3(-0.15f + 0.1f * i, 0.87f, 0f), new Vector3(0.08f, 0.06f, 0.12f), new Color(0.7f, 0.1f, 0.08f));
    }

    static void Piece(Transform parent, List<GameObject> pieces, Vector3 position, Vector3 scale, Color color)
    {
        GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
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
