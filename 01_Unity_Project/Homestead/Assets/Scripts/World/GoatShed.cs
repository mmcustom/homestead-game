using System.Collections.Generic;
using UnityEngine;

// Slice L2a (Mike, 2026-11-29; Farming_and_Livestock.md "Goats (L2)"; GoatRules has the numbers and the words): the Goat Shed standing in the world.
//   A Goat Shed Site is a staged site; pounded with the Hammer it becomes a Goat Shed, a PlacedStructure that hands its look, prompts, E and R to this class.
//   E opens the shed screen (GoatScreen); R puts a carried bale of Hay in the rack, or carried water (worst first) in the trough.
//   Saved on its pile: soilMoisture = the Hay in the rack (kg); jobHours = the water in the trough (L); digProgress = the grass standing in the pen (kg);
//   chillDays = the pen's area (m², measured every six hours and when the screen opens); cropDamage = the hours the herd has gone without food or water.
//   The goats themselves are LivestockManager's; GoatHerd draws them grazing the pen by day and in the shed at night.
//   The pen: every 1 m square inside the closed ring of fence (FenceRules.Rings) that the spot just in front of the shed stands in, found by filling out from
//   that spot, out to 40 m.
// THE SWAP POINT: Resources/Art/structure_goatshed; the goats Resources/Art/livestock_goat (from the Animal pack deluxe).
public static class GoatShed
{
    static InventoryManager Inventory => InventoryManager.Instance;
    static int Carried(string id) => Inventory != null ? Inventory.Player.Count(id) : 0;

    public static bool IsKind(PileKind kind) => kind == PileKind.GoatShed;
    public static bool IsSite(PileKind kind) => kind == PileKind.GoatShedSite;
    public static bool IsAny(PileKind kind) => IsKind(kind) || IsSite(kind);

    // --- The shed's own numbers ---

    public static float HayKg(WoodPileState shed) => Mathf.Max(0f, shed.soilMoisture);
    public static float WaterL(WoodPileState shed) => Mathf.Max(0f, shed.jobHours);
    public static float GrassKg(WoodPileState shed) => Mathf.Max(0f, shed.digProgress);
    public static float PenArea(WoodPileState shed) => Mathf.Max(0f, shed.chillDays);

    public static void Set(WoodPileState shed, float hayKg, float waterL, float grassKg)
    {
        shed.soilMoisture = Mathf.Max(0f, hayKg);
        shed.jobHours = Mathf.Max(0f, waterL);
        shed.digProgress = Mathf.Max(0f, grassKg);
    }

    // The door (L2d) and whether the pen is all deer fence and gates (measured with the pen).
    public static bool DoorShut(WoodPileState shed) => (shed.cropFlags & GoatRules.DoorShutFlag) != 0;
    public static bool GoatProof(WoodPileState shed) => (shed.cropFlags & GoatRules.GoatProofFlag) != 0;

    // Free range (FR2): the switch on the shed screen, saved on cropFlags; it stays as set until changed.
    public static bool FreeRange(WoodPileState shed) => shed != null && (shed.cropFlags & FreeRangeRules.ShedFreeRangeFlag) != 0;

    public static void SetFreeRange(WoodPileState shed, bool on)
    {
        if (shed == null || FreeRange(shed) == on)
            return;
        shed.cropFlags = on ? shed.cropFlags | FreeRangeRules.ShedFreeRangeFlag : shed.cropFlags & ~FreeRangeRules.ShedFreeRangeFlag;
        if (on && JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.FreeRanged);
        if (WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(shed);
    }

    // Free range (FR2): the pen's gate, a step inside it and a step outside (world, on the ground's height left to the caller). False with no pen or no gate.
    public static bool PenGate(WoodPileState shed, out Vector3 inside, out Vector3 outside)
    {
        inside = outside = Vector3.zero;
        if (shed == null || WoodManager.Instance == null)
            return false;
        List<Vector2> cells = PenCells(shed);
        if (cells.Count == 0)
            return false;
        float g = GoatRules.PenGridMetres;
        Vector2 origin = cells[0];
        var keys = new HashSet<long>();
        foreach (Vector2 c in cells)
            keys.Add(CellKey(Mathf.RoundToInt((c.x - origin.x) / g), Mathf.RoundToInt((c.y - origin.y) / g)));
        bool InPen(FenceRules.Point p) => keys.Contains(CellKey(Mathf.RoundToInt((p.x - origin.x) / g), Mathf.RoundToInt((p.z - origin.y) / g)));
        if (!FenceRules.PenGate(WoodManager.Instance.FenceSegments(), InPen, out FenceRules.Point a, out FenceRules.Point b))
            return false;
        inside = new Vector3(a.x, 0f, a.z);
        outside = new Vector3(b.x, 0f, b.z);
        return true;
    }

    static long CellKey(int x, int z) => ((long)x << 32) ^ (uint)z;

    // Whether free-range goats can get out of their pen today (FreeRangeRules.GoatsCanLeave): through a gate, over wattle, or with no pen at all.
    public static bool CanFreeRange(WoodPileState shed) =>
        shed != null && FreeRangeRules.GoatsCanLeave(GoatRules.IsPen(PenArea(shed)), GoatProof(shed), GoatRules.IsPen(PenArea(shed)) && GoatProof(shed) && PenGate(shed, out _, out _));

    public static string ToggleDoor(WoodPileState s)
    {
        if (s == null || WoodManager.Instance == null)
            return null;
        s.cropFlags ^= GoatRules.DoorShutFlag;
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.GoatsGuarded);
        WoodManager.Instance.NotifyChanged(s);
        return DoorShut(s) ? "Shut the shed door: the goats are shut in, safe from coyotes." : "Opened the shed door: the goats can go out to graze.";
    }

    static int Loose(WoodPileState shed)
    {
        if (LivestockManager.Instance == null)
            return 0;
        return LivestockManager.Instance.GoatsIn(shed.id).FindAll(g => g.escaped).Count;
    }

    // A spot just outside the pen for a goat that has hopped it (L2d): beyond an edge square, away from the pen's middle. False with no pen.
    public static bool OutsideSpot(List<Vector2> cells, out Vector2 spot)
    {
        spot = Vector2.zero;
        if (cells == null || cells.Count == 0)
            return false;
        Vector2 middle = Vector2.zero;
        foreach (Vector2 c in cells)
            middle += c;
        middle /= cells.Count;
        Vector2 edge = cells[0];
        float far = -1f;
        for (int i = 0; i < 8; i++)
        {
            Vector2 c = cells[Random.Range(0, cells.Count)];
            float d = (c - middle).sqrMagnitude;
            if (d > far)
            {
                far = d;
                edge = c;
            }
        }
        foreach (Vector2 c in cells)
            if ((c - middle).sqrMagnitude > far && Vector2.Dot(c - middle, edge - middle) > 0f)
            {
                far = (c - middle).sqrMagnitude;
                edge = c;
            }
        Vector2 out1 = (edge - middle).sqrMagnitude > 0.01f ? (edge - middle).normalized : Vector2.right;
        spot = edge + out1 * Random.Range(2.5f, 5f);
        return true;
    }

    static int Goats(WoodPileState shed) => LivestockManager.Instance != null ? LivestockManager.Instance.GoatCount(shed.id) : 0;
    public static bool HasGoats(WoodPileState shed) => shed != null && Goats(shed) > 0;

    // --- The pen ---

    // The spot just in front of the shed's open side, where the pen is measured from.
    public static Vector3 FrontPoint(WoodPileState shed)
    {
        Vector3 forward = Quaternion.Euler(0f, shed.yaw, 0f) * Vector3.forward;
        return shed.position + forward * (GoatRules.ShedDepth / 2f + 0.8f);
    }

    // The centres of the pen's 1 m squares (world x and z), or none when the shed stands in no closed ring.
    public static List<Vector2> PenCells(WoodPileState shed)
    {
        var cells = new List<Vector2>();
        if (shed == null || WoodManager.Instance == null)
            return cells;
        return PenCellsFrom(FrontPoint(shed));
    }

    // The 1 m squares of the closed fence ring a point stands in (the goats' pen, the rabbits' run, L3), or none past 40 m out or with no ring.
    public static List<Vector2> PenCellsFrom(Vector3 start)
    {
        var cells = new List<Vector2>();
        if (WoodManager.Instance == null)
            return cells;
        // A pen fenced against the shed's (or any building's) walls is closed by them (Mike, 2026-12-23).
        List<FenceRules.Segment> rings = FenceRules.Rings(FenceRules.WithWalls(WoodManager.Instance.FenceSegments(), WoodManager.Instance.StructureWalls()));
        if (rings.Count < 3)
            return cells;
        float g = GoatRules.PenGridMetres;
        int reach = Mathf.CeilToInt(GoatRules.PenMaxMetres / g);
        if (!FenceRules.Inside(rings, new FenceRules.Point(start.x, start.z)))
            return cells;
        var seen = new HashSet<long>();
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(Vector2Int.zero);
        seen.Add(0L);
        while (queue.Count > 0)
        {
            Vector2Int c = queue.Dequeue();
            float x = start.x + c.x * g, z = start.z + c.y * g;
            cells.Add(new Vector2(x, z));
            foreach (Vector2Int step in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
            {
                Vector2Int n = c + step;
                long key = ((long)n.x << 32) ^ (uint)n.y;
                if (seen.Contains(key))
                    continue;
                seen.Add(key);
                if (!FenceRules.Inside(rings, new FenceRules.Point(start.x + n.x * g, start.z + n.y * g)))
                    continue;
                if (Mathf.Abs(n.x) > reach || Mathf.Abs(n.y) > reach)
                    return new List<Vector2>(); // it runs on past 40 m: too big to count as the shed's pen
                queue.Enqueue(n);
            }
        }
        return cells;
    }

    // Measures the pen again (the fences may have changed): its area, and the grass in it no more than it can hold.
    public static void RefreshPen(WoodPileState shed)
    {
        if (shed == null)
            return;
        float area = PenCells(shed).Count * GoatRules.PenGridMetres * GoatRules.PenGridMetres;
        shed.chillDays = GoatRules.IsPen(area) ? area : 0f;
        // Goat-proof (L2d): the shed's front stands inside a ring of deer fence and gates alone.
        bool proof = false;
        if (GoatRules.IsPen(area) && WoodManager.Instance != null)
        {
            var tall = new List<FenceRules.Segment>();
            foreach (FenceRules.Segment seg in WoodManager.Instance.FenceSegments())
                if (FenceRules.DeerProof(seg.type))
                    tall.Add(seg);
            Vector3 front = FrontPoint(shed);
            proof = FenceRules.Inside(FenceRules.Rings(FenceRules.WithWalls(tall, WoodManager.Instance.StructureWalls())), new FenceRules.Point(front.x, front.z));
        }
        shed.cropFlags = proof ? shed.cropFlags | GoatRules.GoatProofFlag : shed.cropFlags & ~GoatRules.GoatProofFlag;
        shed.digProgress = Mathf.Min(GrassKg(shed), shed.chillDays * GoatRules.GrassCapKgPerM2);
    }

    // --- Prompts and keys (PlacedStructure hands them here) ---

    public static string Header(WoodPileState s) =>
        GoatRules.Header(Goats(s), HayKg(s), Mathf.FloorToInt(WaterL(s)), PenArea(s), GrassKg(s), s.cropDamage, DoorShut(s), Loose(s));

    public static string Prompt(WoodPileState s) => GoatRules.Prompt;

    public static string SecondaryPrompt(WoodPileState s)
    {
        if (WoodManager.HammerEquipped)
            return HasGoats(s) ? GoatRules.GoatsFirst : "Dismantle the goat shed  (half its materials back)";
        int bales = LivestockSupply.HaveItem(GoatRules.HayId, s.position), water = LivestockSupply.WaterHave(s.position);
        if (bales > 0 && HayKg(s) + GoatRules.BaleKg <= GoatRules.RackCapKg + 0.01f && water > 0 && WaterL(s) < GoatRules.TroughCapL - 0.5f)
            return AnimalSupplyRules.Prompt;
        return GoatRules.SecondaryPrompt(bales, HayKg(s), water, Mathf.FloorToInt(WaterL(s))) ?? GoatRules.DoorPrompt(DoorShut(s));
    }

    // E: the shed screen.
    public static void Interact(PlacedStructure shed)
    {
        if (shed == null || shed.State == null)
            return;
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.GoatsKept);
        RefreshPen(shed.State);
        GoatScreen.Open(shed);
    }

    // R: the rack and the trough at once (Mike, 2026-12-23), from the pack, a barn, a barrel or the well within reach. Returns what it did (null if nothing).
    public static string Secondary(WoodPileState s) => FeedAndWater(s) ?? ToggleDoor(s); // nothing to pour: the door (L2d)

    public static string FeedAndWater(WoodPileState s)
    {
        if (s == null)
            return null;
        LivestockSupply.Begin();
        var what = new List<string>();
        bool fed = false;
        for (int i = 0; i < 8 && FillRack(s) != null; i++)
            fed = true;
        if (fed)
            what.Add("the hay rack");
        if (FillTrough(s) != null)
            what.Add("the trough");
        return what.Count > 0 ? AnimalSupplyRules.Filled(what, LivestockSupply.Sources) : null;
    }

    public static string FillRack(WoodPileState s)
    {
        if (s == null || Inventory == null || WoodManager.Instance == null)
            return null;
        if (HayKg(s) + GoatRules.BaleKg <= GoatRules.RackCapKg + 0.01f && LivestockSupply.TakeItem(GoatRules.HayId, s.position))
        {
            s.soilMoisture = HayKg(s) + GoatRules.BaleKg;
            WoodManager.Instance.NotifyChanged(s);
            return $"Put a bale of Hay in the rack  ({HayKg(s):0} kg)";
        }
        return null;
    }

    public static string FillTrough(WoodPileState s)
    {
        if (s == null || Inventory == null || WoodManager.Instance == null)
            return null;
        int room = GoatRules.TroughCapL - Mathf.CeilToInt(WaterL(s) - 0.001f);
        int poured = room > 0 ? LivestockSupply.TakeWater(room, s.position) : 0; // carried, then a barrel or the well within reach
        if (poured <= 0)
            return null;
        s.jobHours = Mathf.Min(GoatRules.TroughCapL, WaterL(s) + poured);
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.Pour);
        WoodManager.Instance.NotifyChanged(s);
        return $"Poured {poured} L into the trough  ({Mathf.FloorToInt(WaterL(s))}/{GoatRules.TroughCapL} L)";
    }

    // --- The look ---

    static readonly Color Plank = new Color(0.52f, 0.38f, 0.25f), Roof = new Color(0.32f, 0.3f, 0.28f), Post = new Color(0.4f, 0.29f, 0.19f),
                          Hay = new Color(0.78f, 0.68f, 0.38f), Trough = new Color(0.45f, 0.46f, 0.47f), Water = new Color(0.25f, 0.38f, 0.5f), Floor = new Color(0.62f, 0.55f, 0.36f);

    public const string HayRackArt = "prop_goat_hayrack", TroughArt = "prop_stock_trough", DoorLeafArt = "prop_goat_door_leaf";

    // Inside the shed, in its own frame: where the goats stand at night.
    public static Vector3 InsideCentre => new Vector3(0f, 0f, -0.2f);
    public static Vector2 InsideHalf => new Vector2(GoatRules.ShedWidth / 2f - 0.5f, GoatRules.ShedDepth / 2f - 0.6f);

    public static void Build(Transform parent, WoodPileState state, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        float w = GoatRules.ShedWidth, d = GoatRules.ShedDepth, h = GoatRules.ShedHeight;
        boxCenter = new Vector3(0f, h / 2f, 0f);
        boxSize = new Vector3(w, h, d);
        GameObject prefab = Resources.Load<GameObject>("Art/structure_goatshed");
        if (prefab != null)
        {
            GameObject art = Object.Instantiate(prefab, parent, false);
            art.name = prefab.name;
            foreach (Collider c in art.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(c);
            pieces?.Add(art);
        }
        else
        {
            // Three plank walls (back, left, right), the open front at +Z, a roof sloping to the back, and straw on the floor.
            Piece(parent, pieces, new Vector3(0f, (h - 0.3f) / 2f, -d / 2f + 0.03f), new Vector3(w, h - 0.3f, 0.06f), Plank);
            Piece(parent, pieces, new Vector3(-w / 2f + 0.03f, (h - 0.15f) / 2f, 0f), new Vector3(0.06f, h - 0.15f, d), Plank);
            Piece(parent, pieces, new Vector3(w / 2f - 0.03f, (h - 0.15f) / 2f, 0f), new Vector3(0.06f, h - 0.15f, d), Plank);
            foreach (float x in new[] { -w / 2f + 0.06f, w / 2f - 0.06f })
                Piece(parent, pieces, new Vector3(x, h / 2f, d / 2f - 0.06f), new Vector3(0.12f, h, 0.12f), Post);
            Piece(parent, pieces, new Vector3(0f, h - 0.12f, 0.05f), new Vector3(w + 0.3f, 0.06f, d + 0.5f), Roof).transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            Piece(parent, pieces, new Vector3(0f, 0.015f, 0f), new Vector3(w - 0.12f, 0.03f, d - 0.1f), Floor);
        }
        // The hay rack against the back wall, filled or not, and the trough at the front corner: Mike's ComfyUI props (2026-12-04) when they exist
        // (Resources/Art/prop_goat_hayrack, a hay crate on the floor; prop_stock_trough, carrying its own hay and water), else the primitives.
        float hay = Mathf.Clamp01(HayKg(state) / GoatRules.RackCapKg);
        if (ArtProps.Place(parent, pieces, HayRackArt, new Vector3(0.6f, 0f, -GoatRules.ShedDepth / 2f + 0.45f)) == null)
        {
            Piece(parent, pieces, new Vector3(0.6f, 1.0f, -GoatRules.ShedDepth / 2f + 0.25f), new Vector3(1.2f, 0.06f, 0.4f), Post);
            Piece(parent, pieces, new Vector3(0.6f, 1.35f, -GoatRules.ShedDepth / 2f + 0.43f), new Vector3(1.2f, 0.7f, 0.04f), Post);
            if (hay > 0.01f)
                Piece(parent, pieces, new Vector3(0.6f, 1.03f + 0.3f * hay, -GoatRules.ShedDepth / 2f + 0.25f), new Vector3(1.12f, 0.6f * hay, 0.34f), Hay);
        }
        if (ArtProps.Place(parent, pieces, TroughArt, new Vector3(-0.9f, 0f, GoatRules.ShedDepth / 2f - 0.45f)) == null)
        {
            Piece(parent, pieces, new Vector3(-0.9f, 0.2f, GoatRules.ShedDepth / 2f - 0.45f), new Vector3(0.9f, 0.4f, 0.45f), Trough);
            if (WaterL(state) > 0.5f)
                Piece(parent, pieces, new Vector3(-0.9f, 0.39f, GoatRules.ShedDepth / 2f - 0.45f), new Vector3(0.82f, 0.02f, 0.37f), Water);
        }

        // The door across the open side, shut (L2d): two plank leaves, each two of Mike's door leaves (Resources/Art/prop_goat_door_leaf, 0.69 m wide) side by side.
        if (DoorShut(state))
            foreach (float x in new[] { -0.72f, 0.72f })
            {
                if (ArtProps.Has(DoorLeafArt))
                {
                    ArtProps.Place(parent, pieces, DoorLeafArt, new Vector3(x - 0.355f, 0f, GoatRules.ShedDepth / 2f - 0.04f), 0f, -1f, 1f, 0.3f); // flattened: the model is 0.26 deep
                    ArtProps.Place(parent, pieces, DoorLeafArt, new Vector3(x + 0.355f, 0f, GoatRules.ShedDepth / 2f - 0.04f), 0f, 1f, 1f, 0.3f);
                }
                else
                    Piece(parent, pieces, new Vector3(x, 0.8f, GoatRules.ShedDepth / 2f - 0.04f), new Vector3(1.42f, 1.6f, 0.05f), new Color(0.42f, 0.3f, 0.19f));
            }

        var herd = new GameObject("Herd");
        herd.transform.SetParent(parent, false);
        herd.AddComponent<GoatHerd>().Bind(state.id);
        pieces?.Add(herd);
    }

    // A site: four corner stakes and a string line, the materials delivered stacked beside it.
    public static void BuildSite(Transform parent, WoodPileState state, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        float hw = GoatRules.ShedWidth / 2f, hd = GoatRules.ShedDepth / 2f;
        boxCenter = new Vector3(0f, 0.3f, 0f);
        boxSize = new Vector3(GoatRules.ShedWidth, 0.6f, GoatRules.ShedDepth);
        foreach (Vector2 corner in new[] { new Vector2(-hw, -hd), new Vector2(hw, -hd), new Vector2(-hw, hd), new Vector2(hw, hd) })
            Piece(parent, pieces, new Vector3(corner.x, 0.25f, corner.y), new Vector3(0.05f, 0.5f, 0.05f), Post);
        Piece(parent, pieces, new Vector3(0f, 0.4f, -hd), new Vector3(hw * 2f, 0.008f, 0.008f), Color.white);
        Piece(parent, pieces, new Vector3(0f, 0.4f, hd), new Vector3(hw * 2f, 0.008f, 0.008f), Color.white);
        Piece(parent, pieces, new Vector3(-hw, 0.4f, 0f), new Vector3(0.008f, 0.008f, hd * 2f), Color.white);
        Piece(parent, pieces, new Vector3(hw, 0.4f, 0f), new Vector3(0.008f, 0.008f, hd * 2f), Color.white);
        float progress = Mathf.Clamp01(state.buildProgress);
        if (progress > 0f)
            Piece(parent, pieces, new Vector3(0f, (GoatRules.ShedHeight - 0.3f) * progress / 2f, -hd + 0.03f), new Vector3(GoatRules.ShedWidth, (GoatRules.ShedHeight - 0.3f) * progress, 0.06f), Plank);
        int lumber = state.Count(GoatRules.LumberId), logs = state.Count(GoatRules.LogsId);
        for (int i = 0; i < lumber; i++)
            Piece(parent, pieces, new Vector3(hw - 0.4f, 0.04f + 0.06f * (i / 2), -0.3f + 0.14f * (i % 2)), new Vector3(0.12f, 0.05f, 1.8f), Plank);
        for (int i = 0; i < logs; i++)
            Piece(parent, pieces, new Vector3(-hw + 0.4f, 0.1f + 0.18f * (i / 2), -0.3f + 0.22f * (i % 2)), new Vector3(0.2f, 0.2f, 1.8f), Post);
        if (state.Count(GoatRules.NailsId) > 0)
            Piece(parent, pieces, new Vector3(0.3f, 0.06f, 0.6f), new Vector3(0.15f, 0.12f, 0.1f), new Color(0.5f, 0.2f, 0.15f));
    }

    static GameObject Piece(Transform parent, List<GameObject> pieces, Vector3 position, Vector3 scale, Color color)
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
        return piece;
    }
}
