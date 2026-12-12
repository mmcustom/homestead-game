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
    public void Refresh()
    {
        BuildingBlueprint bp = Blueprint;
        int step = BlueprintRules.CurrentStep(bp, state.blueprintPieces);
        foreach (BlueprintPiece piece in bp.pieces)
        {
            BlueprintPieceState s = BlueprintRules.StateFor(state.blueprintPieces, piece.id);
            bool built = s != null && s.built;
            bool wasCurrent = drawnStep >= 0 && piece.step == drawnStep, isCurrent = piece.step == step;
            if (pieces.TryGetValue(piece.id, out GameObject old) && old != null && drawnBuilt[piece.id] == built && (built || wasCurrent == isCurrent))
                continue;
            if (old != null)
                Destroy(old);
            GameObject go = BlueprintArt.Spawn(piece, transform);
            if (!built)
                BlueprintArt.MakeGhost(go, piece.step <= step);
            // Only a site's pieces are aimed at one by one; a finished cabin's are just its walls, and aiming at them finds its Shelter (sleep, dismantle).
            if (state.kind == PileKind.CabinBlueprintSite)
                go.AddComponent<BlueprintPieceView>().Bind(this, piece.id);
            pieces[piece.id] = go;
            drawnBuilt[piece.id] = built;
        }
        drawnStep = step;
    }

    // The built door piece, for the finished cabin's swinging door (Shelter).
    public Transform PieceTransform(string pieceId) => pieces.TryGetValue(pieceId, out GameObject go) && go != null ? go.transform : null;
}
