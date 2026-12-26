using UnityEngine;

// A bed, seat or table standing in the world (docs/superpowers/specs/2026-12-18-furniture-design.md): its art; E to sleep in a bed (SleepManager,
// in the cabin it stands in, if any); and with the Hammer, E to pick it up whole (WoodManager.PickUpSetUp; a table gives back what is on it). The foot of a bed, and the front of a seat or table, faces its -Z;
// set up, that side faces the player who set it up.
public class FurnitureView : MonoBehaviour, IInteractable, ISecondaryInteractable
{
    WoodPileState state;

    public WoodPileState State => state;
    public string ItemId => state != null ? WoodManager.SetUpItemOf(state.kind) : null;
    public SetUpUse Use => state != null ? WoodManager.SetUpUseOf(state.kind) : SetUpUse.Table;

    // Someone is using it (asleep in the bed, sitting on the seat): it can't be picked up until they get up.
    public bool Occupied { get; set; }

    public void Bind(WoodPileState pile)
    {
        state = pile;
        SpawnArt(pile.kind, transform);
    }

    // The piece's art (Resources/Art/structure_bed_* or item_<id>), for the standing piece and its placement ghost.
    public static GameObject SpawnArt(PileKind kind, Transform parent)
    {
        GameObject prefab = ArtSwap.Resolve(ArtSwap.StructureId(kind));
        if (prefab == null)
            return null;
        GameObject art = Instantiate(prefab, parent, false);
        art.name = "Art";
        if (FurnitureRules.ArtTurned(WoodManager.SetUpItemOf(kind)))
            art.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * art.transform.localRotation;
        if (art.GetComponentInChildren<Collider>(true) == null)
        {
            // Item art (a stool, chair or table) may come without a collider: one box over it, so it can be aimed at and walked into.
            Bounds b = default;
            bool any = false;
            foreach (Renderer r in art.GetComponentsInChildren<Renderer>(true))
            {
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            if (any)
            {
                var box = art.AddComponent<BoxCollider>();
                box.center = art.transform.InverseTransformPoint(b.center);
                box.size = b.size;
            }
        }
        return art;
    }

    string Name => WoodManager.PileName(state.kind);

    // --- Sitting (a Rough Stool or Chair) ---

    SetUpRow Row => SetUpRules.RowFor(ItemId);
    public string SeatName => Name.ToLowerInvariant();

    // The sitter's feet, at the seat's middle on the floor; they face its front (the seat's -Z).
    public Vector3 SitPoint => transform.TransformPoint(new Vector3(0f, 0f, 0.05f));
    public float FacingYaw => transform.eulerAngles.y + 180f;

    // Eyes about 0.7 m above the seat.
    public float EyeHeight => Row.seatHeight + 0.7f;

    // Where the sitter stands up to if where they sat down from has no room: the floor in front of the seat.
    public Vector3 FrontSpot => transform.TransformPoint(new Vector3(0f, 0f, -(Row.footZ / 2f + 0.45f)));

    static bool Night
    {
        get
        {
            TimeManager time = TimeManager.Instance;
            return time == null || time.HourOfDay >= 19f || time.HourOfDay < 6f;
        }
    }

    public string InteractionPrompt
    {
        get
        {
            if (WoodManager.HammerEquipped)
                return $"Pick up the {Name}";
            if (Use == SetUpUse.Bed)
                return Night ? $"Sleep in the {Name}  (until morning)" : $"Rest in the {Name}  (3 hours)";
            if (Use == SetUpUse.Seat)
                return "Sit down";
            return Name;
        }
    }

    public bool CanInteract(PlayerController player) =>
        state != null && !Occupied && (WoodManager.HammerEquipped || Use == SetUpUse.Seat || (Use == SetUpUse.Bed && SleepManager.Instance != null));

    public void Interact(PlayerController player)
    {
        if (state == null || Occupied || player == null)
            return;
        if (WoodManager.HammerEquipped)
        {
            if (WoodManager.Instance != null)
                ToolStatus.Flash(WoodManager.Instance.PickUpSetUp(state, transform), 4f);
            return;
        }
        if (Use == SetUpUse.Bed && SleepManager.Instance != null)
            SleepManager.Instance.Sleep(SleepManager.ShelterOfBed(state), state);
        else if (Use == SetUpUse.Seat)
            player.SitOn(this);
    }

    // With the Hammer, R moves it (Mike's playtest, 2026-12-26): picked up whole, then placed again at once, turned the way it stood; the wheel
    // turns it, a click sets it down, and Esc leaves it in the pack.
    public string SecondaryPrompt => state != null && !Occupied && WoodManager.HammerEquipped ? $"Move the {Name}" : "";

    public void SecondaryInteract(PlayerController player)
    {
        if (state == null || Occupied || !WoodManager.HammerEquipped || WoodManager.Instance == null)
            return;
        PileKind kind = state.kind;
        float yaw = transform.eulerAngles.y;
        ToolStatus.Flash(WoodManager.Instance.PickUpSetUp(state, transform), 3f);
        PlacementMode.BeginMove(kind, yaw);
    }
}
