using System.Collections.Generic;
using UnityEngine;

// A blueprint site in the world (docs/superpowers/specs/2026-12-11-modular-buildings-design.md 5): every piece of its blueprint, the built
// ones as their real art and the rest as see-through ghosts, each with a BlueprintPieceView so the player can aim at it, stock it (R),
// take its materials back (E) and hammer it in. WoodManager owns the saved state; this only draws it. A finished modular cabin uses the
// same view with every piece built.
public class BlueprintSiteView : MonoBehaviour
{
    WoodPileState state;
    readonly Dictionary<string, GameObject> pieces = new Dictionary<string, GameObject>();
    readonly Dictionary<string, bool> drawnBuilt = new Dictionary<string, bool>();
    int drawnStep = -1;

    public WoodPileState State => state;

    public BuildingBlueprint Blueprint => WoodManager.Instance != null ? WoodManager.Instance.BlueprintOf(state) : SmallCabinBlueprint.Load();

    public void Bind(WoodPileState pileState)
    {
        state = pileState;
        if (WoodManager.Instance != null)
            WoodManager.Instance.EnsureBlueprintStates(state);
        Refresh();
    }

    // Redraws only the pieces whose look changed: built since last time, or moved between "this step" and "a later step".
    // Redraws only the pieces whose look changed. On a site going up, what is built shows as itself and only the step being built shows
    // as ghosts (BlueprintRules.ShownWhileBuilding; later steps hid the footing and caught the aim, playtest 2026-12-12). A finished
    // cabin shows what is built.
    public void Refresh()
    {
        BuildingBlueprint bp = Blueprint;
        int step = BlueprintRules.CurrentStep(bp, state.blueprintPieces);
        bool site = state.kind == PileKind.CabinBlueprintSite;
        foreach (BlueprintPiece piece in bp.pieces)
        {
            BlueprintPieceState s = BlueprintRules.StateFor(state.blueprintPieces, piece.id);
            bool built = s != null && s.built;
            // A finished cabin shows what is built, less what a built add-on piece replaces, and a laid-out add-on's pieces as ghosts (2026-12-19).
            bool shown = site ? BlueprintRules.ShownWhileBuilding(piece, s, step)
                : BlueprintRules.ShownOnFinished(bp, state.blueprintPieces, piece, addOn => WoodManager.HasAddOn(state, addOn));
            pieces.TryGetValue(piece.id, out GameObject old);
            if (!shown)
            {
                if (old != null)
                    Destroy(old);
                pieces.Remove(piece.id);
                drawnBuilt.Remove(piece.id);
                continue;
            }
            if (old != null && drawnBuilt.TryGetValue(piece.id, out bool wasBuilt) && wasBuilt == built)
                continue;
            if (old != null)
                Destroy(old);
            GameObject go = BlueprintArt.Spawn(piece, transform);
            if (!built)
                BlueprintArt.MakeGhost(go, true);
            // Only a site's pieces are aimed at one by one; a finished cabin's are just its walls, and aiming at them finds its Shelter,
            // except an add-on's ghosts, which are stocked and hammered like a site's.
            if (site || (!built && piece.optional) || TakenDownByItsPieces(piece, built))
            {
                var view = go.AddComponent<BlueprintPieceView>();
                view.Bind(this, piece.id);
                if (!built)
                    view.MarkGhost();
            }
            // A built pair of shutters swings open and shut (2026-12-26).
            if (built && piece.optional && piece.addOn == ShutterRules.AddOn)
                go.AddComponent<ShutterView>().Bind(s.closed);
            // A built flower box shows the season's flowers (2026-12-26).
            if (built && piece.optional && piece.addOn == FlowerBoxRules.AddOn)
                go.AddComponent<FlowerBoxView>().Bind();
            pieces[piece.id] = go;
            drawnBuilt[piece.id] = built;
        }
        drawnStep = step;
    }

    // A built piece of the shutters, flower boxes or porch (2026-12-26) can be aimed at, so the Hammer takes the add-on down from it (the
    // fireplace comes down at its fire instead).
    static bool TakenDownByItsPieces(BlueprintPiece piece, bool built) => built && piece.optional && piece.addOn != FireplaceRules.AddOn;

    // The built door piece, for the finished cabin's swinging door (Shelter).
    public Transform PieceTransform(string pieceId) => pieces.TryGetValue(pieceId, out GameObject go) && go != null ? go.transform : null;
}
