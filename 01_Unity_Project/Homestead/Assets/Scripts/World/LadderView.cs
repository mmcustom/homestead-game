using UnityEngine;

// A Step Ladder standing in the world (docs/superpowers/specs/2026-12-12-step-ladders-design.md): its art, E to climb it (PlayerController)
// or, with the Hammer, E to pick it up whole (WoodManager.PickUpLadder). The climbing side, with the treads, faces the ladder's -Z; set up,
// that side faces the player who set it up.
public class LadderView : MonoBehaviour, IInteractable
{
    WoodPileState state;

    public WoodPileState State => state;
    public int Feet => state != null ? WoodManager.LadderFeet(state.kind) : 0;

    // Someone is on it: it can't be climbed again or picked up until they climb down.
    public bool Occupied { get; set; }

    public void Bind(WoodPileState pile)
    {
        state = pile;
        SpawnArt(pile.kind, transform);
    }

    // The ladder's art (Resources/Art/structure_step_ladder_<n>ft), for the standing ladder and its placement ghost.
    public static GameObject SpawnArt(PileKind kind, Transform parent)
    {
        GameObject prefab = ArtSwap.Resolve(ArtSwap.StructureId(kind));
        if (prefab == null)
            return null;
        GameObject art = Instantiate(prefab, parent, false);
        art.name = "Art";
        return art;
    }

    // Where the climber's feet go: on the stand tread, two feet below the top.
    public Vector3 StandPoint
    {
        get
        {
            float y = LadderRules.StandHeight(Feet);
            return transform.TransformPoint(new Vector3(0f, y, LadderRules.TreadZ(Feet, y)));
        }
    }

    // On the ladder the climber faces it, toward its rear legs (the ladder's own +Z).
    public float FacingYaw => transform.eulerAngles.y;

    // Where the climber steps off: on the ground in front of the treads.
    public Vector3 FrontSpot => transform.TransformPoint(new Vector3(0f, 0f, LadderRules.FrontZAtFoot - 0.6f));

    public string InteractionPrompt => WoodManager.HammerEquipped ? "Pick up the ladder" : "Climb the ladder";

    public bool CanInteract(PlayerController player) => state != null && !Occupied;

    public void Interact(PlayerController player)
    {
        if (state == null || Occupied || player == null)
            return;
        if (WoodManager.HammerEquipped)
        {
            if (WoodManager.Instance != null)
                ToolStatus.Flash(WoodManager.Instance.PickUpLadder(state, transform), 4f);
            return;
        }
        player.ClimbOnto(this);
    }
}
