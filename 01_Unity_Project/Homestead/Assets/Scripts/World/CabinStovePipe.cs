using UnityEngine;

// The modular cabin's Wood Stove standing in the world (docs/superpowers/specs/2026-12-18-wood-stove-design.md): only its stovepipe, from the
// stove's top up through the back roof slope (Resources/Art/structure_cabinwoodstove). The stove itself is drawn by its fire (Campfire.SyncPieces,
// Art/structure_cabin_stove), which is also what E, R, F and G aim at; so the pipe has no collider.
public class CabinStovePipe : MonoBehaviour
{
    WoodPileState state;

    public WoodPileState State => state;

    public void Bind(WoodPileState pile)
    {
        state = pile;
        GameObject prefab = ArtSwap.Resolve(ArtSwap.StructureId(pile.kind));
        if (prefab == null)
            return;
        GameObject art = Instantiate(prefab, transform, false);
        art.name = "Art";
        art.transform.localPosition = Vector3.up * StoveRules.FloorHeight;   // the pile stands on the ground plane; the stove on the floor
        foreach (Collider c in art.GetComponentsInChildren<Collider>(true))
            Destroy(c);
    }
}
