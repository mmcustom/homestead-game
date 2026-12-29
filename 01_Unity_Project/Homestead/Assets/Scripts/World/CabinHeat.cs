using System.Collections.Generic;
using UnityEngine;

// Slice H1 (Mike, 2026-11-28; Cabin_Heat.md; HearthRules has the numbers and the words): the Small Cabin's heaters.
//   A Cabin Propane Heater or Cabin Electric Heater is a house fitting (WoodManager.IsHouseFitting) in the cabin's heater spot, on the left wall. It is a
//   PlacedStructure that hands its look, prompts, E and R to this class. E switches it on and off; R loads a Propane Tank, or sets the warmth (16, 19, 22 C).
//   Saved on its pile: cropFlags bit 1 = on; litres = the setting in C (0 = the default); the spare tanks in contents and the hours left in the tank in use
//   in jobHours (as the greenhouse's Propane Heater).
//   While on and fuelled (or wired and powered), SurvivalManager breathes the cabin's held air (AirC) anywhere inside the cabin, awake or asleep.
//   FireManager.PassHours calls PassHours, so being away and sleeping count.
// THE SWAP POINT: Resources/Art/structure_cabinpropaneheater and structure_cabinelectricheater (ArtSwap.StructureId).
public static class CabinHeat
{
    public const int On = 1;

    // The heater spot in the cabin's own frame: against the left wall, a little toward the back, facing into the room.
    public static readonly Vector3 SpotLocal = new Vector3(-1.62f, 0f, -0.55f);
    public const float SpotYaw = 90f;
    // The modular cabin's (6 x 4.5 m inside, the door at the front, -Z): against its left wall, a little toward the back, facing into the room.
    public static readonly Vector3 ModularSpotLocal = new Vector3(-2.6f, 0f, 0.4f);
    const float ModularInsideHalfX = 3.0f, ModularInsideHalfZ = 2.25f;

    static InventoryManager Inventory => InventoryManager.Instance;
    static int Carried(string id) => Inventory != null ? Inventory.Player.Count(id) : 0;

    public static bool IsKind(PileKind kind) => kind == PileKind.CabinPropaneHeater || kind == PileKind.CabinElectricHeater;
    static bool IsPropane(WoodPileState s) => s.kind == PileKind.CabinPropaneHeater;

    public static bool IsOn(WoodPileState s) => (s.cropFlags & On) != 0;
    public static int Target(WoodPileState s) => HearthRules.TargetOf(s.litres);

    // The heater spot of a cabin, on the ground plane under the cabin (Placement Mode reads the terrain under the floor), and its facing.
    public static Vector3 SpotOf(WoodPileState cabin) => cabin.position + Quaternion.Euler(0f, cabin.yaw, 0f) * (cabin.kind == PileKind.ModularCabin ? ModularSpotLocal : SpotLocal);

    // The cabin a heater stands in, or null.
    public static WoodPileState CabinOf(WoodPileState heater)
    {
        WoodManager wood = WoodManager.Instance;
        if (wood == null || heater == null)
            return null;
        foreach (WoodPileState pile in wood.Piles)
        {
            if (!WoodManager.IsFinishedCabin(pile.kind))
                continue;
            Vector3 spot = SpotOf(pile);
            if (Vector2.Distance(new Vector2(spot.x, spot.z), new Vector2(heater.position.x, heater.position.z)) < 0.4f)
                return pile;
        }
        return null;
    }

    // The heater in a cabin's spot, or null.
    public static WoodPileState HeaterIn(WoodPileState cabin)
    {
        WoodManager wood = WoodManager.Instance;
        if (wood == null || cabin == null)
            return null;
        Vector3 spot = SpotOf(cabin);
        foreach (WoodPileState pile in wood.Piles)
            if (IsKind(pile.kind) && Vector2.Distance(new Vector2(spot.x, spot.z), new Vector2(pile.position.x, pile.position.z)) < 0.4f)
                return pile;
        return null;
    }

    static bool Wired(WoodPileState s)
    {
        WoodPileState cabin = CabinOf(s);
        return cabin != null && PowerManager.Instance != null && PowerManager.Instance.IsWired(cabin);
    }

    static bool Powered(WoodPileState s)
    {
        WoodPileState cabin = CabinOf(s);
        return cabin != null && PowerManager.Instance != null && PowerManager.Instance.HasPower(cabin);
    }

    // Whether it is warming the cabin now.
    public static bool Running(WoodPileState s) =>
        IsOn(s) && (IsPropane(s) ? s.jobHours > 0f || s.Count(HearthRules.TankId) > 0 : Powered(s));

    static float OutsideC => WeatherManager.Instance != null ? WeatherManager.Instance.TemperatureC : 15f;

    // --- The air in the cabin ---

    // Whether a point is inside a cabin's walls (and below its roof).
    public static bool Inside(WoodPileState cabin, Vector3 point)
    {
        Vector3 local = Quaternion.Inverse(Quaternion.Euler(0f, cabin.yaw, 0f)) * (point - cabin.position);
        bool modular = cabin.kind == PileKind.ModularCabin;
        float halfX = modular ? ModularInsideHalfX : Shelter.CabinWidth / 2f, halfZ = modular ? ModularInsideHalfZ : Shelter.CabinDepth / 2f;
        return Mathf.Abs(local.x) < halfX && Mathf.Abs(local.z) < halfZ && local.y > -0.5f && local.y < Shelter.RidgeHeight;
    }

    // The air the player breathes at a point: the weather's, or a running heater's held warmth inside its cabin.
    public static float AirC(Vector3 point, float outsideC)
    {
        WoodManager wood = WoodManager.Instance;
        if (wood == null)
            return outsideC;
        float air = outsideC;
        // Inside a modular cabin with all its built shutters closed, it is a little warmer in the cold (2026-12-26).
        foreach (WoodPileState pile in wood.Piles)
            if (pile.kind == PileKind.ModularCabin && Inside(pile, point))
                air = Mathf.Max(air, ShutterRules.AirWithShutters(outsideC, ShutterStates.AllClosed(wood.BlueprintOf(pile), pile.blueprintPieces)));
        foreach (WoodPileState pile in wood.Piles)
        {
            if (!IsKind(pile.kind) || !Running(pile))
                continue;
            WoodPileState cabin = CabinOf(pile);
            if (cabin == null || !Inside(cabin, point))
                continue;
            air = Mathf.Max(air, HearthRules.HeldAirC(outsideC, Target(pile), IsPropane(pile) ? HearthRules.PropaneLiftC : HearthRules.ElectricLiftC));
        }
        return air;
    }

    // --- Time passing (FireManager.PassHours) ---

    public static void PassHours(float hours)
    {
        WoodManager wood = WoodManager.Instance;
        if (wood == null || hours <= 0f)
            return;
        float outside = OutsideC;
        foreach (WoodPileState pile in wood.Piles)
        {
            if (!IsKind(pile.kind) || !IsOn(pile))
                continue;
            if (IsPropane(pile))
            {
                float burn = HearthRules.TankBurnPerHour(outside, Target(pile)) * hours;
                if (burn <= 0f)
                    continue;
                bool had = pile.jobHours > 0f || pile.Count(HearthRules.TankId) > 0;
                while (burn > 0f)
                {
                    if (pile.jobHours <= 0f)
                    {
                        if (pile.Count(HearthRules.TankId) <= 0)
                            break;
                        pile.Take(HearthRules.TankId, 1);
                        pile.jobHours += HearthRules.TankHoursAtFull;
                        wood.NotifyChanged(pile);
                    }
                    float used = Mathf.Min(burn, pile.jobHours);
                    pile.jobHours -= used;
                    burn -= used;
                }
                if (pile.jobHours < 0.0001f)
                    pile.jobHours = 0f;
                if (had && pile.jobHours <= 0f && pile.Count(HearthRules.TankId) <= 0)
                {
                    ToolStatus.Flash(HearthRules.PropaneOutBanner, 4f);
                    wood.NotifyChanged(pile);
                }
            }
            else if (Powered(pile))
            {
                PowerManager.Instance.AddLoadWh(HearthRules.ElectricWh(outside, Target(pile), hours), CabinOf(pile)?.id ?? 0);
            }
        }
    }

    // --- Prompts and keys (PlacedStructure hands them here) ---

    public static string Header(WoodPileState s) =>
        HearthRules.HeaterHeader(IsPropane(s), IsOn(s), Running(s), Target(s), s.Count(HearthRules.TankId), s.jobHours, Wired(s), Powered(s));

    public static string Prompt(WoodPileState s) => HearthRules.HeaterPrompt(IsOn(s));

    public static string SecondaryPrompt(WoodPileState s)
    {
        if (WoodManager.HammerEquipped)
            return $"Take the {HearthRules.HeaterName(IsPropane(s))} out  (it comes back whole{(s.Count(HearthRules.TankId) > 0 ? ", with its tanks" : "")})";
        return HearthRules.HeaterSecondary(IsPropane(s), Carried(HearthRules.TankId), s.Count(HearthRules.TankId), Target(s));
    }

    // E: on or off.
    public static void Interact(WoodPileState s)
    {
        if (WoodManager.Instance == null)
            return;
        s.cropFlags ^= On;
        WoodManager.Instance.NotifyChanged(s);
        if (IsOn(s) && JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.HearthUpgraded);
        ToolStatus.Flash(Header(s), 3f);
    }

    // R: load a tank carried (propane, with room), else step the warmth setting.
    public static void Secondary(WoodPileState s)
    {
        if (WoodManager.Instance == null || Inventory == null)
            return;
        if (IsPropane(s) && Carried(HearthRules.TankId) > 0 && s.Count(HearthRules.TankId) < HearthRules.TankCap)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.SilenceNextRemoval();
            int removed = Inventory.Player.Remove(HearthRules.TankId, 1);
            s.Add(HearthRules.TankId, removed);
            WoodManager.Instance.NotifyChanged(s);
            ToolStatus.Flash($"Loaded a Propane Tank  ({s.Count(HearthRules.TankId)}/{HearthRules.TankCap})", 2.5f);
            return;
        }
        s.litres = HearthRules.NextTarget(s.litres);
        WoodManager.Instance.NotifyChanged(s);
        ToolStatus.Flash($"Warmth set to {Target(s)} C", 2f);
    }

    // --- The look ---

    public static void Build(Transform parent, WoodPileState state, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        // It stands on the cabin's floor, which is above the ground its pile was placed on.
        WoodPileState cabin = CabinOf(state);
        float lift = cabin != null ? cabin.position.y + Shelter.FloorHeight - state.position.y : Shelter.FloorHeight;
        bool propane = IsPropane(state);
        boxCenter = new Vector3(0f, lift + 0.32f, 0f);
        boxSize = new Vector3(0.5f, 0.64f, 0.35f);
        GameObject prefab = Resources.Load<GameObject>(propane ? "Art/structure_cabinpropaneheater" : "Art/structure_cabinelectricheater");
        if (prefab != null)
        {
            GameObject art = Object.Instantiate(prefab, parent, false);
            art.name = prefab.name;
            art.transform.localPosition = new Vector3(0f, lift, 0f);
            foreach (Collider c in art.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(c);
            pieces?.Add(art);
            return;
        }
        if (propane)
        {
            Piece(parent, pieces, new Vector3(0f, lift + 0.22f, 0f), new Vector3(0.42f, 0.44f, 0.24f), new Color(0.62f, 0.1f, 0.08f));   // the red case
            Piece(parent, pieces, new Vector3(0f, lift + 0.3f, 0.125f), new Vector3(0.32f, 0.22f, 0.01f), new Color(0.85f, 0.35f, 0.12f)); // the ceramic face
            Piece(parent, pieces, new Vector3(0f, lift + 0.47f, 0f), new Vector3(0.3f, 0.04f, 0.06f), new Color(0.1f, 0.1f, 0.1f));       // the handle
        }
        else
        {
            for (int i = 0; i < 7; i++)
                Piece(parent, pieces, new Vector3(-0.21f + 0.07f * i, lift + 0.36f, 0f), new Vector3(0.05f, 0.5f, 0.16f), new Color(0.86f, 0.86f, 0.84f)); // the fins
            Piece(parent, pieces, new Vector3(0f, lift + 0.05f, 0f), new Vector3(0.44f, 0.04f, 0.26f), new Color(0.2f, 0.2f, 0.2f));                   // the feet
        }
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
