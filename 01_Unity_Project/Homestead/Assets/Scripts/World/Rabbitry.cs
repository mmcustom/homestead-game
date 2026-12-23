using System.Collections.Generic;
using UnityEngine;

// Slice L3 (Mike, 2026-12-01; Farming_and_Livestock.md "Rabbits (L3)"; RabbitRules has the numbers and the words): the Rabbitry standing in the world.
//   A Rabbitry Site is a staged site; pounded with the Hammer it becomes a Rabbitry, a PlacedStructure that hands its look, prompts, E and R to this class.
//   E opens the rabbitry screen (RabbitScreen). R puts in, in turn: a carried bale of Hay, a bag of Rabbit Pellets, greens, or water; else it shuts or opens the
//   door. With the Shovel equipped, R mucks out the droppings tray as Rabbit Manure. With the Hammer, R takes it down once it is empty.
//   Saved on its pile: soilMoisture = Hay in the rack (kg); leachHours = Pellets in the feeder (kg); contaminatedHours = greens in the box (kg); jobHours = water (L);
//   digProgress = grass standing in the run (kg); chillDays = the run's area (m²); cropDamage = hours without food or water; cropFlags bit 1 = the door shut;
//   picksTaken = tonight's raider hour + 1; soilSpent = droppings in the tray (kg); jobCount = the day the heat warning was last given.
//   The run is the closed ring of fence the spot just outside the door stands in (GoatShed.PenCellsFrom), measured every 6 hours and when the screen opens.
//   The rabbits are LivestockManager's; RabbitHerd draws them in their cages and out in the run.
// THE SWAP POINT: Resources/Art/structure_rabbitry; the rabbits Resources/Art/livestock_rabbit (from the Forest Animals Pack).
public static class Rabbitry
{
    static InventoryManager Inventory => InventoryManager.Instance;
    static int Carried(string id) => Inventory != null ? Inventory.Player.Count(id) : 0;
    static string EquippedId => Inventory != null && Inventory.EquippedTool != null ? Inventory.EquippedTool.Id : null;
    public static bool ShovelEquipped => EquippedId != null && ToolRules.IsShovel(EquippedId);

    public static bool IsKind(PileKind kind) => kind == PileKind.Rabbitry;
    public static bool IsSite(PileKind kind) => kind == PileKind.RabbitrySite;
    public static bool IsAny(PileKind kind) => IsKind(kind) || IsSite(kind);

    // --- Its numbers ---

    public static float HayKg(WoodPileState s) => Mathf.Max(0f, s.soilMoisture);
    public static float PelletsKg(WoodPileState s) => Mathf.Max(0f, s.leachHours);
    public static float GreensKg(WoodPileState s) => Mathf.Max(0f, s.contaminatedHours);
    public static float WaterL(WoodPileState s) => Mathf.Max(0f, s.jobHours);
    public static float GrassKg(WoodPileState s) => Mathf.Max(0f, s.digProgress);
    public static float RunArea(WoodPileState s) => Mathf.Max(0f, s.chillDays);
    public static float TrayKg(WoodPileState s) => Mathf.Max(0f, s.soilSpent);
    public static bool DoorShut(WoodPileState s) => (s.cropFlags & RabbitRules.DoorShutFlag) != 0;

    public static void Set(WoodPileState s, float hayKg, float pelletsKg, float greensKg, float waterL, float grassKg)
    {
        s.soilMoisture = Mathf.Max(0f, hayKg);
        s.leachHours = Mathf.Max(0f, pelletsKg);
        s.contaminatedHours = Mathf.Max(0f, greensKg);
        s.jobHours = Mathf.Max(0f, waterL);
        s.digProgress = Mathf.Max(0f, grassKg);
    }

    // A new Rabbitry: empty, its door open, the run measured.
    public static void Reset(WoodPileState s)
    {
        Set(s, 0f, 0f, 0f, 0f, 0f);
        s.chillDays = 0f;
        s.cropDamage = 0f;
        s.cropFlags = 0;
        s.picksTaken = 0;
        s.soilSpent = 0f;
        s.jobCount = -1;
        RefreshRun(s);
    }

    static LivestockManager Stock => LivestockManager.Instance;
    static int Weaned(WoodPileState s) => Stock != null ? Stock.RabbitsWeaned(s.id) : 0;
    static int Kits(WoodPileState s) => Stock != null ? Stock.RabbitsIn(s.id).Count - Weaned(s) : 0;
    public static bool HasRabbits(WoodPileState s) => s != null && Stock != null && Stock.RabbitsIn(s.id).Count > 0;

    static float GreensCarriedKg()
    {
        float kg = 0f;
        foreach (string id in RabbitRules.GreensIds)
            kg += Carried(id) * RabbitRules.GreensKg(id);
        return kg;
    }

    // --- The run ---

    public static Vector3 FrontPoint(WoodPileState s)
    {
        Vector3 forward = Quaternion.Euler(0f, s.yaw, 0f) * Vector3.forward;
        return s.position + forward * (RabbitRules.ShedDepth / 2f + 0.6f);
    }

    public static List<Vector2> RunCells(WoodPileState s) => s == null ? new List<Vector2>() : GoatShed.PenCellsFrom(FrontPoint(s));

    public static void RefreshRun(WoodPileState s)
    {
        if (s == null)
            return;
        float area = RunCells(s).Count * GoatRules.PenGridMetres * GoatRules.PenGridMetres;
        s.chillDays = RabbitRules.IsRun(area) ? area : 0f;
        s.digProgress = Mathf.Min(GrassKg(s), s.chillDays * GoatRules.GrassCapKgPerM2);
    }

    // --- Prompts and keys ---

    public static string Header(WoodPileState s) =>
        RabbitRules.Header(Weaned(s), Kits(s), HayKg(s), PelletsKg(s), GreensKg(s), Mathf.FloorToInt(WaterL(s)), RunArea(s), GrassKg(s), s.cropDamage, DoorShut(s)) +
        (TrayKg(s) > 1f ? $"  Droppings {TrayKg(s):0}/{RabbitRules.TrayCapKg:0} kg" + (RabbitRules.TrayFull(TrayKg(s)) ? " - full!" : "") : "");

    public static string Prompt(WoodPileState s) => RabbitRules.Prompt;

    public static string SecondaryPrompt(WoodPileState s)
    {
        if (WoodManager.HammerEquipped)
            return HasRabbits(s) ? RabbitRules.RabbitsFirst : "Dismantle the rabbitry  (half its materials back)";
        if (ShovelEquipped)
            return RabbitRules.ShovelPrompt(TrayKg(s));
        int bales = LivestockSupply.HaveItem(RabbitRules.HayId, s.position), bags = LivestockSupply.HaveItem(RabbitRules.PelletsId, s.position);
        int water = LivestockSupply.WaterHave(s.position);
        bool feed = bales > 0 && HayKg(s) + RabbitRules.BaleKg <= RabbitRules.RackCapKg + 0.01f || bags > 0 && PelletsKg(s) + RabbitRules.BagKg <= RabbitRules.FeederCapKg + 0.01f;
        if (feed && water > 0 && WaterL(s) < RabbitRules.WaterCapL - 0.5f)
            return AnimalSupplyRules.Prompt;
        return RabbitRules.SecondaryPrompt(bales, HayKg(s), bags, PelletsKg(s), GreensCarriedKg(), GreensKg(s), water, Mathf.FloorToInt(WaterL(s)))
               ?? RabbitRules.DoorPrompt(DoorShut(s));
    }

    public static void Interact(PlacedStructure shed)
    {
        if (shed == null || shed.State == null)
            return;
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.RabbitsKept);
        RefreshRun(shed.State);
        RabbitScreen.Open(shed);
    }

    // R: the Shovel mucks out; otherwise feed and water all at once, else the door.
    public static string Secondary(WoodPileState s)
    {
        if (ShovelEquipped)
            return MuckOut(s) ?? RabbitRules.ShovelPrompt(TrayKg(s));
        return FeedAndWater(s) ?? ToggleDoor(s);
    }

    // Everything that has room, at once (Mike, 2026-12-23): Hay, Pellets (the pack, then a barn within reach), greens (the pack), then water
    // (carried, then a barrel or the well within reach).
    public static string FeedAndWater(WoodPileState s)
    {
        if (s == null)
            return null;
        LivestockSupply.Begin();
        var what = new List<string>();
        bool hay = false, pellets = false;
        for (int i = 0; i < 8 && FillRack(s) != null; i++)
            hay = true;
        for (int i = 0; i < 8 && FillFeeder(s) != null; i++)
            pellets = true;
        if (hay)
            what.Add("the hay rack");
        if (pellets)
            what.Add("the feeder");
        if (AddGreens(s) != null)
            what.Add("the greens box");
        if (FillWater(s) != null)
            what.Add("the water crocks");
        return what.Count > 0 ? AnimalSupplyRules.Filled(what, LivestockSupply.Sources) : null;
    }

    public static string FillRack(WoodPileState s)
    {
        if (s == null || Inventory == null || WoodManager.Instance == null)
            return null;
        if (HayKg(s) + RabbitRules.BaleKg > RabbitRules.RackCapKg + 0.01f || !LivestockSupply.TakeItem(RabbitRules.HayId, s.position))
            return null;
        s.soilMoisture = HayKg(s) + RabbitRules.BaleKg;
        Fed(s);
        return $"Put a bale of Hay in the rack  ({HayKg(s):0} kg)";
    }

    public static string FillFeeder(WoodPileState s)
    {
        if (s == null || Inventory == null || WoodManager.Instance == null)
            return null;
        if (PelletsKg(s) + RabbitRules.BagKg > RabbitRules.FeederCapKg + 0.01f || !LivestockSupply.TakeItem(RabbitRules.PelletsId, s.position))
            return null;
        s.leachHours = PelletsKg(s) + RabbitRules.BagKg;
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.Pour);
        Fed(s);
        return $"Poured a bag of Rabbit Pellets in the feeder  ({PelletsKg(s):0} kg)";
    }

    public static string AddGreens(WoodPileState s)
    {
        if (s == null || Inventory == null || WoodManager.Instance == null)
            return null;
        float added = 0f;
        foreach (string id in RabbitRules.GreensIds)
        {
            float each = RabbitRules.GreensKg(id);
            int fit = Mathf.FloorToInt((RabbitRules.GreensCapKg - GreensKg(s) - added) / each + 0.001f);
            int n = Mathf.Min(fit, Carried(id));
            if (n <= 0)
                continue;
            int removed = Inventory.RemoveFromPlayer(id, n);
            added += removed * each;
        }
        if (added <= 0f)
            return null;
        s.contaminatedHours = GreensKg(s) + added;
        Fed(s);
        return $"Put {added:0.0} kg of greens in the box  ({GreensKg(s):0.0}/{RabbitRules.GreensCapKg:0} kg)";
    }

    public static string FillWater(WoodPileState s)
    {
        if (s == null || Inventory == null || WoodManager.Instance == null)
            return null;
        int room = RabbitRules.WaterCapL - Mathf.CeilToInt(WaterL(s) - 0.001f);
        int poured = room > 0 ? LivestockSupply.TakeWater(room, s.position) : 0; // carried, then a barrel or the well within reach
        if (poured <= 0)
            return null;
        s.jobHours = Mathf.Min(RabbitRules.WaterCapL, WaterL(s) + poured);
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.Pour);
        Fed(s);
        return $"Poured {poured} L into the water crocks  ({Mathf.FloorToInt(WaterL(s))}/{RabbitRules.WaterCapL} L)";
    }

    public static string ToggleDoor(WoodPileState s)
    {
        if (s == null || WoodManager.Instance == null)
            return null;
        s.cropFlags ^= RabbitRules.DoorShutFlag;
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.RabbitsKept);
        WoodManager.Instance.NotifyChanged(s);
        if (Stock != null)
            Stock.NotifyChanged();
        return DoorShut(s) ? "Shut the rabbitry door: the rabbits are shut in, safe from foxes and raccoons." : "Opened the rabbitry door: the rabbits can go out to the run.";
    }

    // The Shovel: whole 5 kg loads of droppings into the pack as Rabbit Manure.
    public static string MuckOut(WoodPileState s)
    {
        if (s == null || Inventory == null || WoodManager.Instance == null)
            return null;
        int loads = RabbitRules.Loads(TrayKg(s));
        if (loads <= 0)
            return null;
        loads = Inventory.AddToPlayer(RabbitRules.ManureId, loads);
        if (loads <= 0)
            return "No room in your pack for the manure.";
        s.soilSpent = Mathf.Max(0f, TrayKg(s) - loads * RabbitRules.ManureLoadKg);
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayDig(s.position);
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.RabbitsKept);
        WoodManager.Instance.NotifyChanged(s);
        return loads == 1 ? "Mucked out 1 Rabbit Manure: spread it on a garden bed (E)." : $"Mucked out {loads} Rabbit Manure: spread it on a garden bed (E).";
    }

    static void Fed(WoodPileState s)
    {
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.RabbitsKept);
        WoodManager.Instance.NotifyChanged(s);
    }

    // --- The look ---

    static readonly Color Plank = new Color(0.55f, 0.41f, 0.27f), Roof = new Color(0.32f, 0.3f, 0.28f), Post = new Color(0.4f, 0.29f, 0.19f),
                          Wire = new Color(0.55f, 0.57f, 0.58f), Hay = new Color(0.78f, 0.68f, 0.38f), Pellets = new Color(0.47f, 0.55f, 0.28f),
                          Greens = new Color(0.3f, 0.55f, 0.22f), Crock = new Color(0.62f, 0.52f, 0.42f), Water = new Color(0.25f, 0.38f, 0.5f), Floor = new Color(0.62f, 0.55f, 0.36f),
                          Dung = new Color(0.3f, 0.24f, 0.16f);

    // The cages, in the rabbitry's own frame: two tiers of four along the back wall, 0.5 m apart between the art's side walls. Cage i's floor centre.
    // The art (structure_rabbitry, 2026-12-02) builds its wire cages on exactly these spots; the code-drawn shell uses them too.
    public const float CageWidth = 0.48f, CageDepth = 0.6f, CageHeight = 0.42f, CageSpacing = 0.5f;
    public static Vector3 CageFloor(int i)
    {
        int col = ((i % RabbitRules.Capacity) + RabbitRules.Capacity) % RabbitRules.Capacity % 4, tier = (i % RabbitRules.Capacity) / 4;
        return new Vector3(-1.5f * CageSpacing + col * CageSpacing, 0.45f + tier * 0.55f, -RabbitRules.ShedDepth / 2f + 0.16f + CageDepth / 2f);
    }

    public static void Build(Transform parent, WoodPileState state, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        float w = RabbitRules.ShedWidth, d = RabbitRules.ShedDepth, h = RabbitRules.ShedHeight;
        boxCenter = new Vector3(0f, h / 2f, 0f);
        boxSize = new Vector3(w, h, d);
        GameObject prefab = Resources.Load<GameObject>("Art/structure_rabbitry");
        if (prefab != null)
        {
            GameObject art = Object.Instantiate(prefab, parent, false);
            art.name = prefab.name;
            foreach (Collider c in art.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(c);
            pieces?.Add(art);
        }
        else
            BuildShell(parent, pieces);
        // The doors, drawn shut across the open front: two plank leaves.
        // Mike's ComfyUI props (2026-12-04) when they exist (Resources/Art/prop_*), else the primitives. The props carry their own hay, pellets, greens and water.
        if (DoorShut(state))
            foreach (float x in new[] { -0.59f, 0.59f })
                if (ArtProps.Place(parent, pieces, DoorLeafArt, new Vector3(x, 0f, RabbitRules.ShedDepth / 2f - 0.02f), 0f, x < 0f ? -1f : 1f, 1f, 0.22f) == null) // the left leaf mirrored: hinges outside; flattened (the model is 0.38 deep with a lean)
                    Piece(parent, pieces, new Vector3(x, 1.02f, RabbitRules.ShedDepth / 2f - 0.02f), new Vector3(1.16f, 2.04f, 0.05f), new Color(0.42f, 0.3f, 0.19f)); // up to the front beam
        // What is in the rack, the feeder, the greens box, the crocks and the droppings tray (front of the cages, on the floor).
        float hay = Mathf.Clamp01(HayKg(state) / RabbitRules.RackCapKg);
        if (hay > 0.01f && ArtProps.Place(parent, pieces, HayRackArt, new Vector3(0.95f, 0f, 0.35f)) == null)
            Piece(parent, pieces, new Vector3(0.95f, 0.15f + 0.15f * hay, 0.35f), new Vector3(0.35f, 0.3f * hay, 0.35f), Hay);
        float pel = Mathf.Clamp01(PelletsKg(state) / RabbitRules.FeederCapKg);
        if (ArtProps.Place(parent, pieces, FeederArt, new Vector3(0.95f, 0f, -0.05f)) == null)
        {
            Piece(parent, pieces, new Vector3(0.95f, 0.2f, -0.05f), new Vector3(0.3f, 0.4f, 0.25f), Post);
            if (pel > 0.01f)
                Piece(parent, pieces, new Vector3(0.95f, 0.05f + 0.33f * pel, -0.05f), new Vector3(0.26f, 0.02f, 0.21f), Pellets);
        }
        float gr = Mathf.Clamp01(GreensKg(state) / RabbitRules.GreensCapKg);
        if (gr > 0.01f && ArtProps.Place(parent, pieces, GreensCrateArt, new Vector3(-0.95f, 0f, 0.35f)) == null)
            Piece(parent, pieces, new Vector3(-0.95f, 0.05f + 0.06f * gr, 0.35f), new Vector3(0.35f, 0.1f + 0.12f * gr, 0.3f), Greens);
        if (ArtProps.Place(parent, pieces, WaterCrockArt, new Vector3(-0.95f, 0f, -0.05f)) == null)
        {
            Piece(parent, pieces, new Vector3(-0.95f, 0.08f, -0.05f), new Vector3(0.22f, 0.16f, 0.22f), Crock);
            if (WaterL(state) > 0.5f)
                Piece(parent, pieces, new Vector3(-0.95f, 0.161f, -0.05f), new Vector3(0.18f, 0.01f, 0.18f), Water);
        }
        float dung = Mathf.Clamp01(TrayKg(state) / RabbitRules.TrayCapKg);
        if (dung > 0.02f)
            Piece(parent, pieces, new Vector3(0f, 0.035f, -RabbitRules.ShedDepth / 2f + 0.4f), new Vector3(2.2f, 0.01f + 0.04f * dung, 0.6f), Dung);

        var herd = new GameObject("Rabbits");
        herd.transform.SetParent(parent, false);
        herd.AddComponent<RabbitHerd>().Bind(state.id);
        pieces?.Add(herd);
    }

    // The shell by code, when there is no art: walls, posts, roof, floor and the cages. RabbitryArtBuilder bakes the same into structure_rabbitry.
    public const string DoorLeafArt = "prop_shed_door_leaf", HayRackArt = "prop_rabbit_hayrack", FeederArt = "prop_rabbit_feeder", GreensCrateArt = "prop_greens_crate", WaterCrockArt = "prop_water_crock";

    public static void BuildShell(Transform parent, List<GameObject> pieces)
    {
        float w = RabbitRules.ShedWidth, d = RabbitRules.ShedDepth, h = RabbitRules.ShedHeight;
        // Back and side walls, open to the front (the cages are seen from outside), a roof, a floor, and the two tiers of wire cages along the back.
        Piece(parent, pieces, new Vector3(0f, h / 2f, -d / 2f + 0.03f), new Vector3(w, h, 0.06f), Plank);
        Piece(parent, pieces, new Vector3(-w / 2f + 0.03f, h / 2f, 0f), new Vector3(0.06f, h, d), Plank);
        Piece(parent, pieces, new Vector3(w / 2f - 0.03f, h / 2f, 0f), new Vector3(0.06f, h, d), Plank);
        foreach (float x in new[] { -w / 2f + 0.06f, w / 2f - 0.06f })
            Piece(parent, pieces, new Vector3(x, h / 2f, d / 2f - 0.06f), new Vector3(0.1f, h, 0.1f), Post);
        Piece(parent, pieces, new Vector3(0f, h + 0.03f, 0.05f), new Vector3(w + 0.3f, 0.06f, d + 0.4f), Roof).transform.localRotation = Quaternion.Euler(-6f, 0f, 0f);
        Piece(parent, pieces, new Vector3(0f, 0.015f, 0f), new Vector3(w - 0.12f, 0.03f, d - 0.12f), Floor);
        for (int i = 0; i < RabbitRules.Capacity; i++)
        {
            Vector3 f = CageFloor(i);
            // A wire floor on a frame, a side panel, and the open-mesh front: a top rail and thin uprights the rabbit shows between.
            Piece(parent, pieces, f + new Vector3(0f, -0.02f, 0f), new Vector3(CageWidth, 0.02f, CageDepth), Wire);
            Piece(parent, pieces, f + new Vector3(0f, CageHeight, 0f), new Vector3(CageWidth, 0.015f, CageDepth), Wire);
            Piece(parent, pieces, f + new Vector3(-CageWidth / 2f, CageHeight / 2f, 0f), new Vector3(0.012f, CageHeight, CageDepth), Wire);
            Piece(parent, pieces, f + new Vector3(0f, CageHeight, CageDepth / 2f), new Vector3(CageWidth, 0.03f, 0.03f), Post);
            for (int b = 0; b < 5; b++)
                Piece(parent, pieces, f + new Vector3(-CageWidth / 2f + 0.03f + b * (CageWidth - 0.06f) / 4f, CageHeight / 2f, CageDepth / 2f), new Vector3(0.008f, CageHeight, 0.008f), Wire);
        }
    }

    public static void BuildSite(Transform parent, WoodPileState state, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        float hw = RabbitRules.ShedWidth / 2f, hd = RabbitRules.ShedDepth / 2f;
        boxCenter = new Vector3(0f, 0.3f, 0f);
        boxSize = new Vector3(RabbitRules.ShedWidth, 0.6f, RabbitRules.ShedDepth);
        foreach (Vector2 corner in new[] { new Vector2(-hw, -hd), new Vector2(hw, -hd), new Vector2(-hw, hd), new Vector2(hw, hd) })
            Piece(parent, pieces, new Vector3(corner.x, 0.25f, corner.y), new Vector3(0.05f, 0.5f, 0.05f), Post);
        Piece(parent, pieces, new Vector3(0f, 0.4f, -hd), new Vector3(hw * 2f, 0.008f, 0.008f), Color.white);
        Piece(parent, pieces, new Vector3(0f, 0.4f, hd), new Vector3(hw * 2f, 0.008f, 0.008f), Color.white);
        Piece(parent, pieces, new Vector3(-hw, 0.4f, 0f), new Vector3(0.008f, 0.008f, hd * 2f), Color.white);
        Piece(parent, pieces, new Vector3(hw, 0.4f, 0f), new Vector3(0.008f, 0.008f, hd * 2f), Color.white);
        float progress = Mathf.Clamp01(state.buildProgress);
        if (progress > 0f)
            Piece(parent, pieces, new Vector3(0f, RabbitRules.ShedHeight * progress / 2f, -hd + 0.03f), new Vector3(RabbitRules.ShedWidth, RabbitRules.ShedHeight * progress, 0.06f), Plank);
        int lumber = state.Count(RabbitRules.LumberId), logs = state.Count(RabbitRules.LogsId), mesh = state.Count(RabbitRules.MeshId);
        for (int i = 0; i < lumber; i++)
            Piece(parent, pieces, new Vector3(hw - 0.35f, 0.04f + 0.06f * (i / 2), -0.2f + 0.14f * (i % 2)), new Vector3(0.12f, 0.05f, 1.6f), Plank);
        for (int i = 0; i < logs; i++)
            Piece(parent, pieces, new Vector3(-hw + 0.35f, 0.1f, -0.2f + 0.22f * i), new Vector3(0.2f, 0.2f, 1.5f), Post);
        for (int i = 0; i < mesh; i++)
            Piece(parent, pieces, new Vector3(0f, 0.15f, -0.2f + 0.32f * i), new Vector3(0.3f, 0.3f, 0.3f), Wire);
        if (state.Count(RabbitRules.NailsId) > 0)
            Piece(parent, pieces, new Vector3(0.3f, 0.06f, 0.5f), new Vector3(0.15f, 0.12f, 0.1f), new Color(0.5f, 0.2f, 0.15f));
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
