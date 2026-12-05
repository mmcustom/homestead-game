using System.Collections.Generic;
using UnityEngine;

// Slice L2b (Mike, 2026-11-29: held work at a milk stand, twice a day; GoatRules has the numbers and the words): the Milk Stand.
//   Built in one go with the Hammer (3 Lumber and a Box of Nails). The goat shed screen sends a doe in milk to the nearest free stand; she stands on its platform
//   with her head in the stanchion. Hold click on her with the Bucket in hand (MeleeAttack): each stroke draws 0.1 L from her udder, and every whole litre is a
//   Goat Milk in the pack. When she is milked out she goes back to the herd; E at the stand sends her back sooner.
//   Saved on its pile: jobCount = the id of the doe on it (0: none); jobHours = the milk in the pail not yet a whole litre.
// THE SWAP POINT: Resources/Art/structure_milkstand (the doe on it is Resources/Art/livestock_goat).
public static class MilkStand
{
    static InventoryManager Inventory => InventoryManager.Instance;
    static float nextStroke;

    public static bool IsKind(PileKind kind) => kind == PileKind.MilkStand;
    public static bool Busy(WoodPileState s) => s != null && s.jobCount != 0;

    static GoatState Doe(WoodPileState s) => s != null && s.jobCount != 0 && LivestockManager.Instance != null ? LivestockManager.Instance.GoatById(s.jobCount) : null;

    public static WoodPileState FreeStand(Vector3 near)
    {
        if (WoodManager.Instance == null)
            return null;
        WoodPileState best = null;
        float bestD = float.MaxValue;
        foreach (WoodPileState pile in WoodManager.Instance.Piles)
        {
            if (pile.kind != PileKind.MilkStand || Busy(pile))
                continue;
            float d = Vector3.Distance(pile.position, near);
            if (d < bestD)
            {
                best = pile;
                bestD = d;
            }
        }
        return best;
    }

    public static bool AnyStand()
    {
        if (WoodManager.Instance == null)
            return false;
        foreach (WoodPileState pile in WoodManager.Instance.Piles)
            if (pile.kind == PileKind.MilkStand)
                return true;
        return false;
    }

    public static void Receive(WoodPileState stand, GoatState doe)
    {
        stand.jobCount = doe.id;
        stand.jobHours = 0f;
        doe.onStand = stand.id;
        if (WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(stand);
    }

    // She leaves the stand (milked out, sent back, sold or lost).
    public static void Release(GoatState doe)
    {
        if (doe == null || doe.onStand == 0 || WoodManager.Instance == null)
            return;
        foreach (WoodPileState pile in WoodManager.Instance.Piles)
        {
            if (pile.id != doe.onStand || pile.kind != PileKind.MilkStand)
                continue;
            pile.jobCount = 0;
            pile.jobHours = 0f;
            WoodManager.Instance.NotifyChanged(pile);
        }
        doe.onStand = 0;
        if (LivestockManager.Instance != null)
            LivestockManager.Instance.NotifyChanged();
    }

    // A doe on a stand has dried off: she goes back.
    public static void DoeChanged(GoatState doe)
    {
        if (doe != null && !doe.lactating)
            Release(doe);
    }

    // --- Prompts and keys ---

    public static string Header(WoodPileState s)
    {
        GoatState doe = Doe(s);
        if (doe == null)
            return $"{GoatRules.StandName}: empty";
        string hooves = GoatRules.HoofWords(doe.hoofDays);
        return $"{GoatRules.StandName}: a {GoatRules.GoatName(doe.buck, doe.ageDays).ToLowerInvariant()}" + (doe.lactating ? $", {doe.udderL:0.0} L to milk" : "") + (hooves != null ? ", " + hooves : "");
    }

    public static string Prompt(WoodPileState s) => Doe(s) != null ? "Send her back to the herd" : "Send a doe in milk, or a goat needing care, here from the goat shed screen";

    public static string SecondaryPrompt(WoodPileState s) => WoodManager.HammerEquipped ? (Busy(s) ? GoatRules.StandBusy : "Dismantle the Milk Stand  (half its materials back)") : null;

    // E: send her back.
    public static void Interact(WoodPileState s)
    {
        GoatState doe = Doe(s);
        if (doe == null)
        {
            if (Busy(s))
            {
                s.jobCount = 0; // her goat is gone
                if (WoodManager.Instance != null)
                    WoodManager.Instance.NotifyChanged(s);
            }
            ToolStatus.Flash("Send a doe in milk here from the goat shed screen (E at the shed).", 3f);
            return;
        }
        GiveRest(s);
        Release(doe);
        ToolStatus.Flash("She's back with the herd.", 3f);
    }

    // What is left in the pail when she leaves: half a litre or more counts as one more Goat Milk.
    static void GiveRest(WoodPileState s)
    {
        if (s.jobHours >= 0.5f && Inventory != null)
            Inventory.AddToPlayer(GoatRules.MilkId, 1);
        s.jobHours = 0f;
    }

    // --- The held work (MeleeAttack) ---

    static PlacedStructure AimedStructure(PlayerController player)
    {
        if (player == null || !player.AimRaycast(GoatRules.StandReachMetres, out RaycastHit hit))
            return null;
        return hit.collider.GetComponentInParent<PlacedStructure>();
    }

    static WoodPileState AimedStand(PlayerController player)
    {
        PlacedStructure aimed = AimedStructure(player);
        return aimed != null && aimed.State != null && aimed.State.kind == PileKind.MilkStand ? aimed.State : null;
    }

    public static string AimText(PlayerController player, bool bucket, out float progress)
    {
        progress = -1f;
        if (!bucket)
            return null;
        WoodPileState s = AimedStand(player);
        GoatState doe = Doe(s);
        if (doe == null)
            return null;
        float total = doe.udderL + s.jobHours;
        progress = total > 0f ? s.jobHours / total : 1f;
        return GoatRules.StandAim(doe.udderL, s.jobHours);
    }

    // One stroke, if the Bucket is aimed at a doe on a stand. Returns whether it milked.
    public static bool MilkStroke(PlayerController player)
    {
        if (Time.time < nextStroke)
            return false;
        WoodPileState s = AimedStand(player);
        GoatState doe = Doe(s);
        if (doe == null || Inventory == null)
            return false;
        nextStroke = Time.time + GoatRules.StrokeSeconds;
        if (doe.udderL < GoatRules.StrokeL)
            return true;
        doe.udderL -= GoatRules.StrokeL;
        s.jobHours += GoatRules.StrokeL;
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.Pour);
        if (s.jobHours >= 1f - 0.001f)
        {
            Inventory.AddToPlayer(GoatRules.MilkId, 1);
            s.jobHours = Mathf.Max(0f, s.jobHours - 1f);
            ToolStatus.Flash("+1 Goat Milk", 1.5f);
        }
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.GoatsMilked);
        if (doe.udderL < GoatRules.StrokeL)
        {
            GiveRest(s);
            Release(doe);
            ToolStatus.Flash("She's milked out and back with the herd.", 3f);
        }
        return true;
    }

    // --- Care on the stand: hoof trimming (L2d), and since L2f treating a wound or a sickness, vaccinating and deworming. Bare hands, held click, with the
    //     supplies in the pack (VetRules.NextCare picks the job: an emergency first) ---

    static int trimSpot;
    static float trimStrokes, nextTrim;
    static VetRules.Care trimCare;

    static int Carried(string id) => Inventory != null ? Inventory.Player.Count(id) : 0;

    static VetRules.Care CareFor(GoatState goat) => goat == null ? VetRules.Care.None
        : VetRules.NextCare(goat.ailment, goat.vaxDays, goat.wormDays, goat.hoofDays, Carried(VetRules.WoundKitId) > 0, Carried(VetRules.MedicineId) > 0,
                            Carried(VetRules.VaccineId) > 0, Carried(VetRules.DewormerId) > 0, Carried(GoatRules.TrimmersId) > 0);

    public static string TrimAimText(PlayerController player, bool hands, out float progress)
    {
        progress = -1f;
        if (!hands)
            return null;
        WoodPileState s = AimedStand(player);
        GoatState goat = Doe(s);
        VetRules.Care care = CareFor(goat);
        if (care == VetRules.Care.None)
            return null;
        float strokes = trimSpot == s.id && trimCare == care ? trimStrokes : 0f;
        progress = strokes / VetRules.StrokesFor(care);
        return VetRules.CareAim(care, Mathf.Min(100, Mathf.RoundToInt(progress * 100f)));
    }

    public static bool TrimStroke(PlayerController player)
    {
        WoodPileState s = AimedStand(player);
        GoatState goat = Doe(s);
        VetRules.Care care = CareFor(goat);
        if (care == VetRules.Care.None)
            return false;
        if (Time.time < nextTrim)
            return true;
        nextTrim = Time.time + GoatRules.TrimStrokeSeconds;
        if (trimSpot != s.id || trimCare != care)
        {
            trimSpot = s.id;
            trimCare = care;
            trimStrokes = 0f;
        }
        trimStrokes += 1f;
        if (trimStrokes < VetRules.StrokesFor(care))
            return true;
        trimStrokes = 0f;
        switch (care)
        {
            case VetRules.Care.Wound:
            case VetRules.Care.Medicine: goat.ailment = VetRules.None; break;
            case VetRules.Care.Vaccine: goat.vaxDays = 0f; break;
            case VetRules.Care.Dewormer: goat.wormDays = 0f; break;
            default: goat.hoofDays = 0f; break;
        }
        string used = VetRules.ItemFor(care);
        if (used != null && Inventory != null)
            Inventory.RemoveFromPlayer(used, 1);
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(care == VetRules.Care.Trim ? KnowHowRules.Happening.GoatsGuarded : KnowHowRules.Happening.AnimalAiling);
        bool more = CareFor(goat) != VetRules.Care.None;
        bool milk = goat.lactating && !goat.buck && goat.udderL >= GoatRules.StrokeL;
        ToolStatus.Flash(VetRules.CareDone(care) + (more ? " Keep holding click for the next job." : milk ? " Milk her now, or E sends her back." : ""), 4f);
        if (!milk && !more)
            Release(goat);
        if (LivestockManager.Instance != null)
            LivestockManager.Instance.NotifyChanged();
        return true;
    }

    // --- The look ---

    static readonly Color Wood = new Color(0.5f, 0.37f, 0.23f), Dark = new Color(0.33f, 0.24f, 0.15f);
    public const float PlatformHeight = 0.45f;

    public const string PailArt = "prop_milk_pail";

    public static void Build(Transform parent, WoodPileState state, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        boxCenter = new Vector3(0f, 0.6f, 0f);
        boxSize = new Vector3(0.6f, 1.2f, 1.4f);
        GameObject prefab = Resources.Load<GameObject>("Art/structure_milkstand");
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
            // A platform on four legs, a ramp at the back, a stanchion and feed box at the front (+Z).
            Piece(parent, pieces, new Vector3(0f, PlatformHeight, 0f), new Vector3(0.5f, 0.05f, 1.1f), Wood);
            foreach (Vector2 leg in new[] { new Vector2(-0.2f, -0.5f), new Vector2(0.2f, -0.5f), new Vector2(-0.2f, 0.5f), new Vector2(0.2f, 0.5f) })
                Piece(parent, pieces, new Vector3(leg.x, PlatformHeight / 2f, leg.y), new Vector3(0.06f, PlatformHeight, 0.06f), Dark);
            foreach (float x in new[] { -0.12f, 0.12f })
                Piece(parent, pieces, new Vector3(x, PlatformHeight + 0.4f, 0.53f), new Vector3(0.05f, 0.8f, 0.05f), Dark);
            Piece(parent, pieces, new Vector3(0f, PlatformHeight + 0.8f, 0.53f), new Vector3(0.4f, 0.06f, 0.06f), Dark);
            Piece(parent, pieces, new Vector3(0f, PlatformHeight + 0.15f, 0.62f), new Vector3(0.3f, 0.2f, 0.2f), Wood);
            Piece(parent, pieces, new Vector3(0f, PlatformHeight / 2f, -0.8f), new Vector3(0.45f, 0.04f, 0.65f), Wood).transform.localRotation = Quaternion.Euler(-38f, 0f, 0f);
        }
        GoatState doe = Doe(state);
        if (doe != null)
        {
            GameObject goatPrefab = Resources.Load<GameObject>("Art/livestock_goat");
            GameObject goat;
            if (goatPrefab != null)
            {
                goat = Object.Instantiate(goatPrefab, parent, false);
                foreach (Collider c in goat.GetComponentsInChildren<Collider>())
                    Object.DestroyImmediate(c);
                Animator animator = goat.GetComponentInChildren<Animator>();
                if (animator != null && animator.HasState(0, Animator.StringToHash("eat")))
                    animator.Play("eat");
            }
            else
            {
                goat = Piece(parent, null, new Vector3(0f, 0.45f, 0f), new Vector3(0.35f, 0.7f, 1.0f), new Color(0.85f, 0.8f, 0.72f));
            }
            goat.name = "Doe";
            goat.transform.localPosition = new Vector3(0f, PlatformHeight + 0.03f, -0.1f);
            goat.transform.localRotation = Quaternion.identity;
            pieces?.Add(goat);
            // The milk pail on the ground at her flank while she is on the stand (Mike's, Resources/Art/prop_milk_pail, 2026-12-05; nothing without it).
            ArtProps.Place(parent, pieces, PailArt, new Vector3(0.42f, 0f, -0.25f), 15f);
        }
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
