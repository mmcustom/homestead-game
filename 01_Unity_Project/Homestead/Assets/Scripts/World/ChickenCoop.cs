using System.Collections.Generic;
using UnityEngine;

// Slice L1a (Mike, 2026-11-28; Farming_and_Livestock.md; ChickenRules has the numbers and the words): the Chicken Coop standing in the world.
//   A Chicken Coop Site (from materials) or a Chicken Coop (Kit) Site is a staged site; pounded with the Hammer it becomes a Chicken Coop, a PlacedStructure that
//   hands its look, prompts, E and R to this class. E opens the coop screen (CoopScreen); R fills the feeder and the waterer at once (LivestockSupply: the pack,
//   then a barn, a barrel or the well within 50 m).
//   Saved on its pile: soilMoisture = the feed in the feeder (kg); jobHours = the water in the waterer (L); jobCount = the eggs in the nest; chillDays = the part of
//   an egg on its way; cropDamage = the hours the coop has gone without feed or water. The birds themselves are LivestockManager's.
//   The house stands at the back (local -Z) and the fenced run in front (+Z); the birds (CoopFlock) wander the run by day and are shut in at night.
// THE SWAP POINT: Resources/Art/structure_chickencoop; the hens Resources/Art/livestock_hen_0, _1 and _2 (from the Animal pack deluxe).
public static class ChickenCoop
{
    public const string FeederArt = "prop_coop_feeder", WatererArt = "prop_coop_waterer", AutoDoorArt = "prop_coop_auto_door";
    public const string RunGateArt = "prop_coop_run_gate"; // free range (2026-12-22): Resources/Art/prop_coop_run_gate

    static InventoryManager Inventory => InventoryManager.Instance;
    static int Carried(string id) => Inventory != null ? Inventory.Player.Count(id) : 0;

    public static bool IsKind(PileKind kind) => kind == PileKind.ChickenCoop;
    public static bool IsSite(PileKind kind) => kind == PileKind.ChickenCoopSite || kind == PileKind.ChickenCoopKitSite;
    public static bool IsAny(PileKind kind) => IsKind(kind) || IsSite(kind);

    // --- The coop's own numbers ---

    public static float FeedKg(WoodPileState coop) => Mathf.Max(0f, coop.soilMoisture);
    public static float WaterL(WoodPileState coop) => Mathf.Max(0f, coop.jobHours);
    public static int Eggs(WoodPileState coop) => Mathf.Max(0, coop.jobCount);

    public static void Use(WoodPileState coop, float feedKg, float waterL)
    {
        coop.soilMoisture = Mathf.Max(0f, coop.soilMoisture - feedKg);
        coop.jobHours = Mathf.Max(0f, coop.jobHours - waterL);
    }

    public static void AddEggs(WoodPileState coop, float eggs)
    {
        coop.chillDays += eggs;
        int whole = Mathf.FloorToInt(coop.chillDays);
        if (whole <= 0)
            return;
        coop.chillDays -= whole;
        coop.jobCount = Mathf.Min(ChickenRules.NestCap, coop.jobCount + whole);
    }

    // --- The door and fittings (L1c) ---

    public static bool DoorShut(WoodPileState coop) => ChickenRules.Flag(coop.cropFlags, ChickenRules.DoorShutFlag);
    public static bool HasAutoDoor(WoodPileState coop) => ChickenRules.Flag(coop.cropFlags, ChickenRules.AutoDoorFlag);
    public static bool HasNetting(WoodPileState coop) => ChickenRules.Flag(coop.cropFlags, ChickenRules.NettingFlag);

    // Free range (FR1): the switch on the coop screen, saved on cropFlags; it stays as set until changed.
    public static bool FreeRange(WoodPileState coop) => coop != null && ChickenRules.Flag(coop.cropFlags, FreeRangeRules.CoopFreeRangeFlag);

    public static void SetFreeRange(WoodPileState coop, bool on)
    {
        if (coop == null || FreeRange(coop) == on)
            return;
        coop.cropFlags = ChickenRules.With(coop.cropFlags, FreeRangeRules.CoopFreeRangeFlag, on);
        if (on && JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.FreeRanged);
        if (WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(coop);
    }

    public static void SetDoor(WoodPileState coop, bool shut, bool redraw = true)
    {
        if (DoorShut(coop) == shut)
            return;
        coop.cropFlags = ChickenRules.With(coop.cropFlags, ChickenRules.DoorShutFlag, shut);
        if (redraw && WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(coop);
    }

    // The coop screen's door button, and R with nothing to pour.
    public static string ToggleDoor(WoodPileState coop)
    {
        if (coop == null)
            return null;
        SetDoor(coop, !DoorShut(coop));
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
        return DoorShut(coop) ? "Shut the pop door: the birds are shut in." : "Opened the pop door: the birds can go out to the run.";
    }

    // A fox sent to the coop (WildlifeManager.SendRaider) has reached it (Animal's raid): the player is told, in time to chase it off.
    public static void FoxArrived(WoodPileState coop)
    {
        if (!DoorShut(coop))
            ToolStatus.Banner(ChickenRules.FoxAtCoop, 8f, "fox");
    }

    // ... and has stayed long enough: with the door still open it takes a bird.
    public static void FoxAte(WoodPileState coop)
    {
        if (DoorShut(coop))
        {
            ToolStatus.Banner(ChickenRules.FoxGaveUp, 6f, "fox");
            return;
        }
        if (LivestockManager.Instance != null)
            LivestockManager.Instance.TakeBird(coop, true);
    }

    static int Birds(WoodPileState coop) => LivestockManager.Instance != null ? LivestockManager.Instance.CountIn(coop.id) : 0;

    static int Hens(WoodPileState coop)
    {
        if (LivestockManager.Instance == null)
            return 0;
        int n = 0;
        foreach (BirdState bird in LivestockManager.Instance.BirdsIn(coop.id))
            if (!bird.rooster && ChickenRules.IsGrown(bird.ageDays))
                n++;
        return n;
    }

    static int Sitting(WoodPileState coop) => LivestockManager.Instance != null && LivestockManager.Instance.SittingHen(coop.id) != null ? 1 : 0;

    public static bool HasBirds(WoodPileState coop) => coop != null && Birds(coop) > 0;

    // --- Prompts and keys (PlacedStructure hands them here) ---

    public static string Header(WoodPileState s) =>
        ChickenRules.Header(Birds(s), Hens(s), FeedKg(s), Mathf.FloorToInt(WaterL(s)), Eggs(s), s.cropDamage, Sitting(s), ChickenRules.DoorWords(DoorShut(s), HasAutoDoor(s)));

    public static string Prompt(WoodPileState s) => ChickenRules.Prompt;

    public static string SecondaryPrompt(WoodPileState s)
    {
        if (WoodManager.HammerEquipped)
            return HasBirds(s) ? ChickenRules.BirdsFirst : "Dismantle the coop  (half its materials back)";
        int bags = LivestockSupply.HaveItem(ChickenRules.FeedId, s.position), water = LivestockSupply.WaterHave(s.position);
        bool fitting = Carried(ChickenRules.AutoDoorId) > 0 && !HasAutoDoor(s) || Carried(ChickenRules.NettingId) > 0 && !HasNetting(s);
        if (!fitting && bags > 0 && FeedKg(s) + ChickenRules.FeedBagKg <= ChickenRules.FeederCapKg + 0.01f && water > 0 && WaterL(s) < ChickenRules.WatererCapL - 0.5f)
            return AnimalSupplyRules.Prompt;
        return ChickenRules.SecondaryPrompt(bags, FeedKg(s), water, Mathf.FloorToInt(WaterL(s)),
            Carried(ChickenRules.AutoDoorId) > 0, HasAutoDoor(s), Carried(ChickenRules.NettingId) > 0, HasNetting(s), DoorShut(s));
    }

    // E: the coop screen.
    public static void Interact(PlacedStructure coop)
    {
        if (coop == null || coop.State == null)
            return;
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.ChickensKept);
        CoopScreen.Open(coop);
    }

    // R: a bag of feed into the feeder, else water into the waterer. Returns what it did (null if nothing).
    public static string Secondary(WoodPileState s)
    {
        if (s == null || Inventory == null || WoodManager.Instance == null)
            return null;
        // The fittings first (L1c).
        if (Carried(ChickenRules.AutoDoorId) > 0 && !HasAutoDoor(s))
        {
            Inventory.RemoveFromPlayer(ChickenRules.AutoDoorId, 1);
            s.cropFlags = ChickenRules.With(s.cropFlags, ChickenRules.AutoDoorFlag, true);
            if (JournalManager.Instance != null)
                JournalManager.Instance.NoteHappening(KnowHowRules.Happening.FlockGuarded);
            WoodManager.Instance.NotifyChanged(s);
            return ChickenRules.AutoDoorFitted;
        }
        if (Carried(ChickenRules.NettingId) > 0 && !HasNetting(s))
        {
            Inventory.RemoveFromPlayer(ChickenRules.NettingId, 1);
            s.cropFlags = ChickenRules.With(s.cropFlags, ChickenRules.NettingFlag, true);
            if (JournalManager.Instance != null)
                JournalManager.Instance.NoteHappening(KnowHowRules.Happening.FlockGuarded);
            WoodManager.Instance.NotifyChanged(s);
            return ChickenRules.NettingFitted;
        }
        return FeedAndWater(s) ?? ToggleDoor(s); // nothing to fit or pour: R shuts or opens the pop door (L1c)
    }

    // Everything that has room, at once (Mike, 2026-12-23): the feeder bag by bag, then the waterer, from the pack, a barn, a barrel or the well.
    public static string FeedAndWater(WoodPileState s)
    {
        if (s == null)
            return null;
        LivestockSupply.Begin();
        var what = new List<string>();
        bool fed = false;
        for (int i = 0; i < 8 && FillFeeder(s) != null; i++)
            fed = true;
        if (fed)
            what.Add("the feeder");
        if (FillWaterer(s) != null)
            what.Add("the waterer");
        return what.Count > 0 ? AnimalSupplyRules.Filled(what, LivestockSupply.Sources) : null;
    }

    // A bag of feed into the feeder, from the pack or a barn within reach, if a whole bag fits (null when it can't).
    public static string FillFeeder(WoodPileState s)
    {
        if (s == null || Inventory == null || WoodManager.Instance == null)
            return null;
        if (FeedKg(s) + ChickenRules.FeedBagKg <= ChickenRules.FeederCapKg + 0.01f && LivestockSupply.TakeItem(ChickenRules.FeedId, s.position))
        {
            s.soilMoisture = FeedKg(s) + ChickenRules.FeedBagKg;
            if (AudioManager.Instance != null)
                AudioManager.Instance.Play(SoundCue.Pour);
            WoodManager.Instance.NotifyChanged(s);
            return $"Filled the feeder  ({FeedKg(s):0.0} kg)";
        }
        return null;
    }

    // Water into the waterer: carried (worst first), then a barrel or the well within reach (null when it can't).
    public static string FillWaterer(WoodPileState s)
    {
        if (s == null || Inventory == null || WoodManager.Instance == null)
            return null;
        int room = ChickenRules.WatererCapL - Mathf.CeilToInt(WaterL(s) - 0.001f);
        int poured = room > 0 ? LivestockSupply.TakeWater(room, s.position) : 0;
        if (poured > 0)
        {
            s.jobHours = Mathf.Min(ChickenRules.WatererCapL, WaterL(s) + poured);
            if (AudioManager.Instance != null)
                AudioManager.Instance.Play(SoundCue.Pour);
            WoodManager.Instance.NotifyChanged(s);
            return $"Poured {poured} L into the waterer  ({Mathf.FloorToInt(WaterL(s))}/{ChickenRules.WatererCapL} L)";
        }
        return null;
    }

    // The coop screen's Collect Eggs: every egg in the nest into the pack (what doesn't fit stays).
    public static int CollectEggs(WoodPileState s)
    {
        if (s == null || Inventory == null || Eggs(s) <= 0)
            return 0;
        int added = Inventory.AddToPlayer(ChickenRules.EggsId, Eggs(s));
        s.jobCount = Eggs(s) - added;
        if (WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(s);
        return added;
    }

    // The birds changed (arrived, sold or lost): the view redraws its flock.
    public static void FlockChanged(WoodPileState coop)
    {
        if (WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(coop);
    }

    // --- The look ---

    static readonly Color Plank = new Color(0.55f, 0.4f, 0.26f), Roof = new Color(0.3f, 0.26f, 0.22f), Post = new Color(0.42f, 0.3f, 0.2f),
                          Mesh = new Color(0.55f, 0.57f, 0.58f), Ground = new Color(0.36f, 0.3f, 0.22f), Box = new Color(0.7f, 0.58f, 0.38f);

    const float HouseZ = -(ChickenRules.RunDepth) / 2f;                       // the house's centre: the back 1.2 m of the 3.6 m footprint
    const float RunZ = ChickenRules.HouseDepth / 2f;                           // the run's centre

    // The run in the coop's own frame, for the birds: its centre and half-sizes, a little inside the fence.
    public static Vector3 RunCentre => new Vector3(0f, 0f, RunZ);
    public static Vector2 RunHalf => new Vector2(ChickenRules.RunWidth / 2f - 0.25f, ChickenRules.RunDepth / 2f - 0.25f);
    public static Vector3 DoorLocal => new Vector3(0.45f, 0f, HouseZ + ChickenRules.HouseDepth / 2f + 0.25f);

    public static void Build(Transform parent, WoodPileState state, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        float depth = ChickenRules.HouseDepth + ChickenRules.RunDepth;
        boxCenter = new Vector3(0f, 0.7f, 0f);
        boxSize = new Vector3(ChickenRules.RunWidth, 1.4f, depth);
        GameObject prefab = Resources.Load<GameObject>("Art/structure_chickencoop");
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
            float hz = -depth / 2f + ChickenRules.HouseDepth / 2f;
            float w = ChickenRules.HouseWidth, d = ChickenRules.HouseDepth;
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Piece(parent, pieces, new Vector3(x * (w / 2f - 0.06f), 0.2f, hz + z * (d / 2f - 0.06f)), new Vector3(0.08f, 0.4f, 0.08f), Post);   // the legs
            Piece(parent, pieces, new Vector3(0f, 0.92f, hz), new Vector3(w, 1.0f, d), Plank);                                                     // the house
            Piece(parent, pieces, new Vector3(0f, 1.5f, hz - 0.3f), new Vector3(w + 0.2f, 0.06f, d / 2f + 0.25f), Roof).transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            Piece(parent, pieces, new Vector3(0f, 1.5f, hz + 0.3f), new Vector3(w + 0.2f, 0.06f, d / 2f + 0.25f), Roof).transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            Piece(parent, pieces, new Vector3(w / 2f + 0.2f, 0.65f, hz), new Vector3(0.4f, 0.45f, 0.9f), Box);                                     // the nest boxes
            Piece(parent, pieces, new Vector3(0.45f, 0.62f, hz + d / 2f + 0.005f), new Vector3(0.36f, 0.42f, 0.02f), Roof);                        // the pop door
            Piece(parent, pieces, new Vector3(0.45f, 0.2f, hz + d / 2f + 0.32f), new Vector3(0.3f, 0.03f, 0.7f), Plank).transform.localRotation = Quaternion.Euler(30f, 0f, 0f); // the ramp
            // The run: corner posts, top and bottom rails, and the mesh as thin wires.
            float rz0 = -depth / 2f + ChickenRules.HouseDepth, rz1 = depth / 2f, rw = ChickenRules.RunWidth / 2f;
            foreach (Vector2 corner in new[] { new Vector2(-rw, rz0), new Vector2(rw, rz0), new Vector2(-rw, rz1), new Vector2(rw, rz1) })
                Piece(parent, pieces, new Vector3(corner.x, 0.6f, corner.y), new Vector3(0.08f, 1.2f, 0.08f), Post);
            // The front has the gate's opening in the middle (free range, 2026-12-22): its bottom rail and mesh stop at the gate posts.
            float gh = FreeRangeRules.GateWidth / 2f, side = rw - gh, sideX = (rw + gh) / 2f;
            foreach (float y in new[] { 0.04f, 1.18f })
            {
                if (y > 1f)
                    Piece(parent, pieces, new Vector3(0f, y, rz1), new Vector3(rw * 2f, 0.05f, 0.05f), Post);
                else
                    foreach (float sx in new[] { -sideX, sideX })
                        Piece(parent, pieces, new Vector3(sx, y, rz1), new Vector3(side, 0.05f, 0.05f), Post);
                Piece(parent, pieces, new Vector3(-rw, y, (rz0 + rz1) / 2f), new Vector3(0.05f, 0.05f, rz1 - rz0), Post);
                Piece(parent, pieces, new Vector3(rw, y, (rz0 + rz1) / 2f), new Vector3(0.05f, 0.05f, rz1 - rz0), Post);
            }
            foreach (float px in new[] { -gh - 0.03f, gh + 0.03f })
                Piece(parent, pieces, new Vector3(px, 0.59f, rz1), new Vector3(0.06f, 1.18f, 0.06f), Post);   // the gate posts
            for (int i = 1; i < 12; i++)
            {
                float t = i / 12f, fx = -rw + t * rw * 2f;
                if (Mathf.Abs(fx) > gh + 0.03f)
                    Piece(parent, pieces, new Vector3(fx, 0.6f, rz1), new Vector3(0.012f, 1.14f, 0.012f), Mesh);
                Piece(parent, pieces, new Vector3(-rw, 0.6f, rz0 + t * (rz1 - rz0)), new Vector3(0.012f, 1.14f, 0.012f), Mesh);
                Piece(parent, pieces, new Vector3(rw, 0.6f, rz0 + t * (rz1 - rz0)), new Vector3(0.012f, 1.14f, 0.012f), Mesh);
            }
            for (int i = 1; i < 6; i++)
            {
                float y = i * 0.2f;
                foreach (float sx in new[] { -sideX, sideX })
                    Piece(parent, pieces, new Vector3(sx, y, rz1), new Vector3(side, 0.012f, 0.012f), Mesh);
                Piece(parent, pieces, new Vector3(-rw, y, (rz0 + rz1) / 2f), new Vector3(0.012f, 0.012f, rz1 - rz0), Mesh);
                Piece(parent, pieces, new Vector3(rw, y, (rz0 + rz1) / 2f), new Vector3(0.012f, 0.012f, rz1 - rz0), Mesh);
            }
            Piece(parent, pieces, new Vector3(0f, 0.005f, (rz0 + rz1) / 2f), new Vector3(rw * 2f, 0.01f, rz1 - rz0), Ground);                       // the scratched-bare run floor
        }
        // The feeder and waterer in the run, filled or not: Mike's galvanized feeder and waterer (Resources/Art/prop_coop_feeder, prop_coop_waterer, 2026-12-05)
        // when they exist, else boxes. The art carries its own feed and water.
        if (ArtProps.Place(parent, pieces, FeederArt, new Vector3(-0.75f, 0f, RunZ - 0.7f)) == null)
        {
            Piece(parent, pieces, new Vector3(-0.75f, 0.2f, RunZ - 0.7f), new Vector3(0.28f, 0.4f, 0.28f), new Color(0.6f, 0.62f, 0.6f));
            if (FeedKg(state) > 0.5f)
                Piece(parent, pieces, new Vector3(-0.75f, 0.03f, RunZ - 0.7f), new Vector3(0.42f, 0.04f, 0.42f), new Color(0.78f, 0.66f, 0.36f));
        }
        if (ArtProps.Place(parent, pieces, WatererArt, new Vector3(-0.3f, 0f, RunZ - 0.7f)) == null)
        {
            Piece(parent, pieces, new Vector3(-0.3f, 0.18f, RunZ - 0.7f), new Vector3(0.26f, 0.36f, 0.26f), new Color(0.82f, 0.82f, 0.8f));
            if (WaterL(state) > 0.5f)
                Piece(parent, pieces, new Vector3(-0.3f, 0.025f, RunZ - 0.7f), new Vector3(0.38f, 0.03f, 0.38f), new Color(0.25f, 0.4f, 0.55f));
        }

        // The pop door shut, the automatic door's motor box, and the netting over the run (L1c). With the automatic door fitted and its art there
        // (Resources/Art/prop_coop_auto_door: the sliding door in its frame with the motor and solar panel above), that model is the door.
        float doorZ = -depth / 2f + ChickenRules.HouseDepth;
        bool autoArt = HasAutoDoor(state) && ArtProps.Place(parent, pieces, AutoDoorArt, new Vector3(0.45f, 0.395f, doorZ + 0.07f)) != null;
        if (!autoArt)
        {
            if (DoorShut(state))
                Piece(parent, pieces, new Vector3(0.45f, 0.63f, doorZ + 0.015f), new Vector3(0.38f, 0.44f, 0.03f), new Color(0.34f, 0.24f, 0.15f));
            if (HasAutoDoor(state))
            {
                Piece(parent, pieces, new Vector3(0.45f, 1.0f, doorZ + 0.06f), new Vector3(0.18f, 0.12f, 0.08f), new Color(0.2f, 0.22f, 0.24f));
                Piece(parent, pieces, new Vector3(0.45f, 1.07f, doorZ + 0.07f), new Vector3(0.14f, 0.01f, 0.08f), new Color(0.12f, 0.14f, 0.3f)); // the little solar panel
            }
        }
        if (HasNetting(state))
        {
            float rz0 = doorZ, rz1 = depth / 2f, rw = ChickenRules.RunWidth / 2f;
            for (int i = 1; i < 12; i++)
            {
                float t = i / 12f;
                Piece(parent, pieces, new Vector3(-rw + t * rw * 2f, 1.21f, (rz0 + rz1) / 2f), new Vector3(0.006f, 0.006f, rz1 - rz0), new Color(0.15f, 0.15f, 0.15f));
                Piece(parent, pieces, new Vector3(0f, 1.21f, rz0 + t * (rz1 - rz0)), new Vector3(rw * 2f, 0.006f, 0.006f), new Color(0.15f, 0.15f, 0.15f));
            }
        }

        // The run's front gate (free range, 2026-12-22): hung on its hinge post at the right of the opening, it swings out by itself (CoopGate).
        // Swap point: Resources/Art/prop_coop_run_gate (Claude's Blender gate, hinged at its origin and reaching 0.58 m to -x); without it a drawn gate.
        var gate = new GameObject("Run Gate");
        gate.transform.SetParent(parent, false);
        gate.transform.localPosition = new Vector3(FreeRangeRules.GateWidth / 2f, 0f, depth / 2f);
        if (ArtProps.Place(gate.transform, null, RunGateArt, Vector3.zero) == null)
        {
            float gw = FreeRangeRules.GateWidth - 0.02f;
            foreach (float gx in new[] { -0.02f, -gw + 0.02f })
                Piece(gate.transform, null, new Vector3(gx, 0.57f, 0f), new Vector3(0.04f, 1.08f, 0.04f), Post);
            foreach (float gy in new[] { 0.05f, 1.09f })
                Piece(gate.transform, null, new Vector3(-gw / 2f, gy, 0f), new Vector3(gw, 0.04f, 0.04f), Post);
            for (int i = 1; i < 6; i++)
                Piece(gate.transform, null, new Vector3(-gw * i / 6f, 0.57f, -0.02f), new Vector3(0.008f, 1.0f, 0.008f), Mesh);
            for (int j = 1; j < 6; j++)
                Piece(gate.transform, null, new Vector3(-gw / 2f, 0.05f + j * 0.17f, -0.02f), new Vector3(gw, 0.008f, 0.008f), Mesh);
        }
        gate.AddComponent<CoopGate>().Bind(state.id);
        pieces?.Add(gate);

        // The birds.
        var flock = new GameObject("Flock");
        flock.transform.SetParent(parent, false);
        flock.AddComponent<CoopFlock>().Bind(state.id);
        pieces?.Add(flock);
    }

    // A site: the four corner stakes and a string line, the materials delivered stacked beside it.
    public static void BuildSite(Transform parent, WoodPileState state, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        float depth = ChickenRules.HouseDepth + ChickenRules.RunDepth, rw = ChickenRules.RunWidth / 2f;
        boxCenter = new Vector3(0f, 0.3f, 0f);
        boxSize = new Vector3(ChickenRules.RunWidth, 0.6f, depth);
        foreach (Vector2 corner in new[] { new Vector2(-rw, -depth / 2f), new Vector2(rw, -depth / 2f), new Vector2(-rw, depth / 2f), new Vector2(rw, depth / 2f) })
            Piece(parent, pieces, new Vector3(corner.x, 0.25f, corner.y), new Vector3(0.05f, 0.5f, 0.05f), Post);
        Piece(parent, pieces, new Vector3(0f, 0.4f, -depth / 2f), new Vector3(rw * 2f, 0.008f, 0.008f), Color.white);
        Piece(parent, pieces, new Vector3(0f, 0.4f, depth / 2f), new Vector3(rw * 2f, 0.008f, 0.008f), Color.white);
        Piece(parent, pieces, new Vector3(-rw, 0.4f, 0f), new Vector3(0.008f, 0.008f, depth), Color.white);
        Piece(parent, pieces, new Vector3(rw, 0.4f, 0f), new Vector3(0.008f, 0.008f, depth), Color.white);
        float progress = Mathf.Clamp01(state.buildProgress);
        if (progress > 0f)
            Piece(parent, pieces, new Vector3(0f, 0.92f * progress / 2f + 0.01f, -depth / 2f + ChickenRules.HouseDepth / 2f),
                  new Vector3(ChickenRules.HouseWidth, 0.92f * progress, ChickenRules.HouseDepth), Plank);
        int lumber = state.Count(ChickenRules.LumberId), logs = state.Count(ChickenRules.LogsId), mesh = state.Count(ChickenRules.MeshId), kits = state.Count(ChickenRules.KitId);
        for (int i = 0; i < lumber; i++)
            Piece(parent, pieces, new Vector3(rw - 0.4f, 0.04f + 0.06f * (i / 2), -0.3f + 0.14f * (i % 2)), new Vector3(0.12f, 0.05f, 1.8f), Plank);
        for (int i = 0; i < logs; i++)
            Piece(parent, pieces, new Vector3(-rw + 0.4f, 0.1f + 0.18f * (i / 2), -0.3f + 0.22f * (i % 2)), new Vector3(0.2f, 0.2f, 1.8f), Post);
        for (int i = 0; i < mesh; i++)
            Piece(parent, pieces, new Vector3(0f, 0.25f, 0.9f + 0.3f * i), new Vector3(0.3f, 0.5f, 0.3f), Mesh);
        if (state.Count(ChickenRules.NailsId) > 0)
            Piece(parent, pieces, new Vector3(0.5f, 0.06f, 0.4f), new Vector3(0.15f, 0.12f, 0.1f), new Color(0.5f, 0.2f, 0.15f));
        for (int i = 0; i < kits; i++)
            Piece(parent, pieces, new Vector3(0f, 0.15f + 0.3f * i, 0f), new Vector3(1.2f, 0.3f, 0.6f), Box);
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
