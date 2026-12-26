using System;
using System.Collections.Generic;
using UnityEngine;

// The rules of building from a blueprint, as pure functions (docs/superpowers/specs/2026-12-11-modular-buildings-design.md 5):
// steps open in order, each piece takes only what it still needs, the Hammer locks a piece's materials once it starts, and the
// building is complete when every required piece is built.
public static class BlueprintRules
{
    public const int BlowsPerPiece = 2;   // Mike, 2026-12-18: 3 made the cabin (201 blows) too long to hammer; 2 makes it 134

    // The lowest step that still has an unbuilt required piece; stepNames.Length once every required piece is built.
    public static int CurrentStep(BuildingBlueprint bp, IList<BlueprintPieceState> states)
    {
        int lowest = bp.stepNames != null ? bp.stepNames.Length : 0;
        foreach (BlueprintPiece p in bp.pieces)
        {
            if (p.optional || p.step >= lowest)
                continue;
            BlueprintPieceState s = StateFor(states, p.id);
            if (s == null || !s.built)
                lowest = p.step;
        }
        return lowest;
    }

    // A required piece's step opens in order; an add-on piece opens once the building is done and the add-on's earlier pieces are built.
    public static bool StepOpen(BuildingBlueprint bp, IList<BlueprintPieceState> states, BlueprintPiece piece) =>
        piece.optional ? Complete(bp, states) && !HangsOnReplaced(bp, states, piece) && !WindowTaken(bp, states, piece) && AddOnOpen(bp, states, piece) : piece.step <= CurrentStep(bp, states);

    // A piece that replaces a window wall (the fireplace's hearth) waits while shutters or a flower box are built or stocked on that window:
    // they would vanish under it (final review, 2026-12-26).
    public static bool WindowTaken(BuildingBlueprint bp, IList<BlueprintPieceState> states, BlueprintPiece piece) =>
        !string.IsNullOrEmpty(piece.replaces) && ShutterStates.SomethingOnWindow(bp, states, piece.replaces);

    // A window add-on (shutters, flower box) whose wall has given way to another piece (the fireplace's hearth wall) isn't there at all.
    public static bool HangsOnReplaced(BuildingBlueprint bp, IList<BlueprintPieceState> states, BlueprintPiece piece) =>
        !string.IsNullOrEmpty(piece.hangsOn) && IsReplaced(bp, states, piece.hangsOn);

    // --- Add-ons (docs/superpowers/specs/2026-12-19-stone-fireplace-design.md): optional pieces laid out on a finished building ---

    // Every piece of the same add-on with a lower step is built.
    public static bool AddOnOpen(BuildingBlueprint bp, IList<BlueprintPieceState> states, BlueprintPiece piece)
    {
        foreach (BlueprintPiece p in bp.pieces)
        {
            if (p == piece || !p.optional || p.addOn != piece.addOn || p.step >= piece.step || HangsOnReplaced(bp, states, p))
                continue;
            BlueprintPieceState s = StateFor(states, p.id);
            if (s == null || !s.built)
                return false;
        }
        return true;
    }

    // Whether a finished building draws a piece: what is built (unless a built add-on piece replaces it), and an add-on's pieces once it is laid out.
    public static bool ShownOnFinished(BuildingBlueprint bp, IList<BlueprintPieceState> states, BlueprintPiece piece, Func<string, bool> laidOut)
    {
        if (HangsOnReplaced(bp, states, piece))
            return false;
        BlueprintPieceState s = StateFor(states, piece.id);
        if (s != null && s.built)
            return !IsReplaced(bp, states, piece.id);
        return piece.optional && !string.IsNullOrEmpty(piece.addOn) && laidOut != null && laidOut(piece.addOn);
    }

    // A built piece stands in this one's place.
    public static bool IsReplaced(BuildingBlueprint bp, IList<BlueprintPieceState> states, string pieceId)
    {
        foreach (BlueprintPiece p in bp.pieces)
        {
            if (p.replaces != pieceId)
                continue;
            BlueprintPieceState s = StateFor(states, p.id);
            if (s == null || !s.built)
                continue;
            // The porch steps stand in for the front steps only once the middle deck joins them to the door (2026-12-26).
            BlueprintPieceState with = string.IsNullOrEmpty(p.replacesWith) ? null : StateFor(states, p.replacesWith);
            if (string.IsNullOrEmpty(p.replacesWith) || (with != null && with.built))
                return true;
        }
        return false;
    }

    public static bool AddOnComplete(BuildingBlueprint bp, IList<BlueprintPieceState> states, string addOn)
    {
        bool any = false;
        foreach (BlueprintPiece p in bp.pieces)
        {
            if (!p.optional || p.addOn != addOn || HangsOnReplaced(bp, states, p))
                continue;
            any = true;
            BlueprintPieceState s = StateFor(states, p.id);
            if (s == null || !s.built)
                return false;
        }
        return any;
    }

    // Taking an add-on down or cancelling it: what is stocked comes back whole, and half (rounded down) of what its built pieces took.
    public static List<BlueprintCost> AddOnRefund(BuildingBlueprint bp, IList<BlueprintPieceState> states, string addOn)
    {
        var whole = new Dictionary<string, int>();
        var halves = new Dictionary<string, int>();
        foreach (BlueprintPiece p in bp.pieces)
        {
            if (!p.optional || p.addOn != addOn)
                continue;
            BlueprintPieceState s = StateFor(states, p.id);
            if (s == null)
                continue;
            if (s.built)
                foreach (BlueprintCost c in p.cost)
                    Add(halves, c.itemId, c.count);
            else if (s.stocked != null)
                foreach (BlueprintCost c in s.stocked)
                    Add(whole, c.itemId, c.count);
        }
        foreach (var kv in halves)
            Add(whole, kv.Key, kv.Value / 2);
        return ToList(whole);
    }

    // Clears an add-on's pieces (unbuilt, nothing stocked, no progress); the building's own pieces are untouched.
    public static void ResetAddOn(BuildingBlueprint bp, IList<BlueprintPieceState> states, string addOn)
    {
        foreach (BlueprintPiece p in bp.pieces)
        {
            if (!p.optional || p.addOn != addOn)
                continue;
            BlueprintPieceState s = StateFor(states, p.id);
            if (s == null)
                continue;
            s.built = false;
            s.progress = 0f;
            s.stocked?.Clear();
            s.closed = false;   // shutters laid out again start open
        }
    }

    public static int Needs(BlueprintPiece piece, string itemId)
    {
        int n = 0;
        foreach (BlueprintCost c in piece.cost)
            if (c.itemId == itemId)
                n += c.count;
        return n;
    }

    public static int StillNeeds(BlueprintPiece piece, BlueprintPieceState state, string itemId) =>
        Math.Max(0, Needs(piece, itemId) - (state != null ? state.Count(itemId) : 0));

    // How many of `offered` this piece takes now: none before its step opens, once it is built, or once the Hammer has started on it.
    public static int Accepts(BuildingBlueprint bp, IList<BlueprintPieceState> states, BlueprintPiece piece, BlueprintPieceState state, string itemId, int offered)
    {
        if (state == null || state.built || state.progress > 0f || !StepOpen(bp, states, piece))
            return 0;
        return Math.Max(0, Math.Min(offered, StillNeeds(piece, state, itemId)));
    }

    public static bool CanTakeBack(BlueprintPieceState s) => s != null && !s.built && s.progress <= 0f;

    public static bool FullyStocked(BlueprintPiece p, BlueprintPieceState s)
    {
        foreach (BlueprintCost c in p.cost)
            if (StillNeeds(p, s, c.itemId) > 0)
                return false;
        return true;
    }

    public static int Blows(BlueprintPiece p) => Math.Max(1, Mathf.RoundToInt(BlowsPerPiece * p.blowWeight));

    // One Hammer blow on a piece. Does nothing (returns false) unless its step is open and it is fully stocked. Progress goes up by
    // efficiency / Blows (as WellsAndOuthouses.AdvanceBuild); the finishing blow marks it built and its materials are built in.
    public static bool TryBlow(BuildingBlueprint bp, IList<BlueprintPieceState> states, BlueprintPiece piece, BlueprintPieceState state, float efficiency, out bool finished)
    {
        finished = false;
        if (state == null || state.built || !StepOpen(bp, states, piece) || !FullyStocked(piece, state))
            return false;
        state.progress = Mathf.Min(1f, state.progress + efficiency / Math.Max(1, Blows(piece)));
        if (state.progress >= 0.999f)
        {
            state.built = true;
            state.progress = 0f;
            state.stocked.Clear();
            finished = true;
        }
        return true;
    }

    public static bool Complete(BuildingBlueprint bp, IList<BlueprintPieceState> states) => CurrentStep(bp, states) >= bp.stepNames.Length;

    public static List<BlueprintPieceState> NewStates(BuildingBlueprint bp)
    {
        var list = new List<BlueprintPieceState>();
        foreach (BlueprintPiece p in bp.pieces)
            list.Add(new BlueprintPieceState { id = p.id });
        return list;
    }

    public static BlueprintPieceState StateFor(IList<BlueprintPieceState> states, string id)
    {
        if (states != null)
            foreach (BlueprintPieceState s in states)
                if (s.id == id)
                    return s;
        return null;
    }

    // Taking a site down: what is stocked in unbuilt pieces comes back whole, and half (rounded down) of what built pieces took.
    public static List<BlueprintCost> Refund(BuildingBlueprint bp, IList<BlueprintPieceState> states)
    {
        var whole = new Dictionary<string, int>();
        var halves = new Dictionary<string, int>();
        foreach (BlueprintPiece p in bp.pieces)
        {
            BlueprintPieceState s = StateFor(states, p.id);
            if (s == null)
                continue;
            if (s.built)
                foreach (BlueprintCost c in p.cost)
                    Add(halves, c.itemId, c.count);
            else if (s.stocked != null)
                foreach (BlueprintCost c in s.stocked)
                    Add(whole, c.itemId, c.count);
        }
        foreach (var kv in halves)
            Add(whole, kv.Key, kv.Value / 2);
        return ToList(whole);
    }

    // Taking a finished building down: half (rounded down) of what its required pieces took, the Lean-To's precedent.
    public static List<BlueprintCost> FinishedRefund(BuildingBlueprint bp)
    {
        var half = new List<BlueprintCost>();
        foreach (BlueprintCost c in TotalCost(bp, false))
            if (c.count / 2 > 0)
                half.Add(new BlueprintCost { itemId = c.itemId, count = c.count / 2 });
        return half;
    }

    public static List<BlueprintCost> TotalCost(BuildingBlueprint bp, bool includeOptional)
    {
        var sum = new Dictionary<string, int>();
        foreach (BlueprintPiece p in bp.pieces)
            if (includeOptional || !p.optional)
                foreach (BlueprintCost c in p.cost)
                    Add(sum, c.itemId, c.count);
        return ToList(sum);
    }

    public static string NotYet(BuildingBlueprint bp, BlueprintPiece piece, IList<BlueprintPieceState> states)
    {
        if (piece.optional)
        {
            if (!Complete(bp, states))
                return $"Finish the {bp.displayName} first";
            if (WindowTaken(bp, states, piece))
                return ShutterRules.RightWindowTaken;
            BlueprintPiece before = null;
            foreach (BlueprintPiece p in bp.pieces)
            {
                if (!p.optional || p.addOn != piece.addOn || p.step >= piece.step)
                    continue;
                BlueprintPieceState ps = StateFor(states, p.id);
                if ((ps == null || !ps.built) && (before == null || p.step < before.step))
                    before = p;
            }
            if (before != null)
                return $"Build the {before.name} first";
        }
        int step = Mathf.Clamp(CurrentStep(bp, states), 0, bp.stepNames.Length - 1);
        return $"Build the {bp.stepNames[step]} first";
    }

    // What the player reads aiming at a piece (at most 3 short lines; Mike has trouble reading small text): the piece and its step, then
    // either why it can't be worked yet, its first short material, or that the Hammer builds it now.
    // Whether a piece is drawn on a site still going up: what is built shows as itself, and only the step being built shows as ghosts
    // (later steps hid the footing and caught the player's aim, playtest 2026-12-12). Optional add-ons show only once built.
    public static bool ShownWhileBuilding(BlueprintPiece piece, BlueprintPieceState state, int currentStep) =>
        (state != null && state.built) || (!piece.optional && piece.step == currentStep);

    // How many of an add-on's pieces are built, and how many it has.
    public static int AddOnProgress(BuildingBlueprint bp, IList<BlueprintPieceState> states, string addOn, out int total)
    {
        int built = 0;
        total = 0;
        foreach (BlueprintPiece p in bp.pieces)
        {
            if (!p.optional || p.addOn != addOn || HangsOnReplaced(bp, states, p))
                continue;
            total++;
            BlueprintPieceState s = StateFor(states, p.id);
            if (s != null && s.built)
                built++;
        }
        return built;
    }

    // How many of a step's required pieces are built, and how many it has.
    public static int StepProgress(BuildingBlueprint bp, IList<BlueprintPieceState> states, int step, out int total)
    {
        int built = 0;
        total = 0;
        foreach (BlueprintPiece p in bp.pieces)
        {
            if (p.optional || p.step != step)
                continue;
            total++;
            BlueprintPieceState s = StateFor(states, p.id);
            if (s != null && s.built)
                built++;
        }
        return built;
    }

    public static string PieceHeader(BuildingBlueprint bp, IList<BlueprintPieceState> states, BlueprintPiece piece, Func<string, int> packCount, Func<string, string> displayName, string addOnName = null)
    {
        string head;
        if (piece.optional)
        {
            int done = AddOnProgress(bp, states, piece.addOn, out int all);
            head = $"{piece.name} ({addOnName ?? piece.addOn}: {done} of {all} built)";
        }
        else
        {
            int steps = bp.stepNames.Length;
            int built = StepProgress(bp, states, piece.step, out int total);
            head = $"{piece.name} (Step {piece.step + 1} of {steps}: {bp.stepNames[Mathf.Clamp(piece.step, 0, steps - 1)]}, {built} of {total} built)";
        }
        BlueprintPieceState s = StateFor(states, piece.id);
        if (s != null && s.built)
            return head + "\nBuilt";
        if (!StepOpen(bp, states, piece))
            return head + "\n" + NotYet(bp, piece, states);
        if (FullyStocked(piece, s))
            return head + "\n" + (s != null && s.progress > 0f ? $"Building - {s.progress * 100f:0}% (hold click with the Hammer)" : "Stocked - hold click with the Hammer to build it");
        foreach (BlueprintCost c in piece.cost)
        {
            if (StillNeeds(piece, s, c.itemId) <= 0)
                continue;
            string line = MaterialCheckRules.SiteProgress(displayName(c.itemId), s != null ? s.Count(c.itemId) : 0, c.count, packCount(c.itemId));
            return head + "\n" + line + "\nR stores what you carry";
        }
        return head;
    }

    static void Add(Dictionary<string, int> d, string id, int n)
    {
        if (n <= 0)
            return;
        d.TryGetValue(id, out int have);
        d[id] = have + n;
    }

    static List<BlueprintCost> ToList(Dictionary<string, int> d)
    {
        var list = new List<BlueprintCost>();
        foreach (var kv in d)
            list.Add(new BlueprintCost { itemId = kv.Key, count = kv.Value });
        return list;
    }
}
