using System.Collections.Generic;

// The cabin's window add-ons as they stand (docs/superpowers/specs/2026-12-26-cabin-addons-design.md): whether every built pair of shutters
// is closed (the cabin keeps its heat a little better), and whether anything hangs on a window the fireplace would replace. Pure.
public static class ShutterStates
{
    // At least one pair of shutters built (and not on a wall the fireplace has replaced), and every such pair closed.
    public static bool AllClosed(BuildingBlueprint bp, IList<BlueprintPieceState> states)
    {
        bool any = false;
        foreach (BlueprintPiece p in bp.pieces)
        {
            if (!p.optional || p.addOn != ShutterRules.AddOn || BlueprintRules.HangsOnReplaced(bp, states, p))
                continue;
            BlueprintPieceState s = BlueprintRules.StateFor(states, p.id);
            if (s == null || !s.built)
                continue;
            if (!s.closed)
                return false;
            any = true;
        }
        return any;
    }

    // Shutters or a flower box built on that window, or with materials stocked in them.
    public static bool SomethingOnWindow(BuildingBlueprint bp, IList<BlueprintPieceState> states, string wallId)
    {
        foreach (BlueprintPiece p in bp.pieces)
        {
            if (!p.optional || p.hangsOn != wallId)
                continue;
            BlueprintPieceState s = BlueprintRules.StateFor(states, p.id);
            if (s != null && (s.built || (s.stocked != null && s.stocked.Count > 0)))
                return true;
        }
        return false;
    }
}
