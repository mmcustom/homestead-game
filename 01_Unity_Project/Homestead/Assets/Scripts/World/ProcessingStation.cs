using System.Collections.Generic;
using UnityEngine;

// Slice L1d (ProcessingRules has the numbers and the words): the Processing Station and the dressing at a Countertop or the Slop Sink.
//   The station's pile keeps its work: jobItem the stage (ProcessingRules' markers, null when the cone is empty), jobCount 1 for a rooster, jobHours the strokes
//   done on the current step, litres the water in the scald pot, cropFlags bit 1 the Drum Plucker, and Firewood in its contents.
//   The Knife's held click (MeleeAttack) dispatches the bird; E scalds it; bare hands' held click (MeleeAttack's punch) plucks it. The Knife at a Countertop or the
//   Slop Sink, with a Plucked Chicken in the pack, dresses it (its strokes are counted here, not saved: a reload starts that bird's dressing over).
// THE SWAP POINT: Resources/Art/structure_processingstation.
public static class ProcessingStation
{
    static InventoryManager Inventory => InventoryManager.Instance;
    static int Carried(string id) => Inventory != null ? Inventory.Player.Count(id) : 0;

    public static bool IsKind(PileKind kind) => kind == PileKind.ProcessingStation;

    public static bool Busy(WoodPileState s) => s != null && !string.IsNullOrEmpty(s.jobItem);
    public static bool Rooster(WoodPileState s) => s.jobCount == 1;
    public static bool HasPlucker(WoodPileState s) => (s.cropFlags & ProcessingRules.PluckerFlag) != 0;
    public static bool HasGambrel(WoodPileState s) => (s.cropFlags & GoatButcherRules.GambrelFlag) != 0; // L2e
    public static bool HasGoat(WoodPileState s) => s != null && GoatButcherRules.IsGoatMarker(s.jobItem);
    public static int Firewood(WoodPileState s) => s.Count(ProcessingRules.FirewoodId);

    static int WaterCarried()
    {
        int n = 0;
        foreach (string id in PotashRules.WaterWorstFirst)
            n += Carried(id);
        return n;
    }

    // --- The coop screen sends a bird ---

    public static WoodPileState FreeStation(Vector3 near)
    {
        if (WoodManager.Instance == null)
            return null;
        WoodPileState best = null;
        float bestD = float.MaxValue;
        foreach (WoodPileState pile in WoodManager.Instance.Piles)
        {
            if (pile.kind != PileKind.ProcessingStation || Busy(pile))
                continue;
            float d = Vector3.Distance(pile.position, near);
            if (d < bestD)
            {
                bestD = d;
                best = pile;
            }
        }
        return best;
    }

    public static bool AnyStation()
    {
        if (WoodManager.Instance == null)
            return false;
        foreach (WoodPileState pile in WoodManager.Instance.Piles)
            if (pile.kind == PileKind.ProcessingStation)
                return true;
        return false;
    }

    // --- The shed screen sends a goat (L2e): to the nearest free station with a Gambrel fitted ---

    public static WoodPileState FreeGambrel(Vector3 near, out string refusal)
    {
        refusal = GoatButcherRules.NoStation;
        if (WoodManager.Instance == null)
            return null;
        WoodPileState best = null;
        float bestD = float.MaxValue;
        foreach (WoodPileState pile in WoodManager.Instance.Piles)
        {
            if (pile.kind != PileKind.ProcessingStation)
                continue;
            if (!HasGambrel(pile))
            {
                if (best == null && refusal == GoatButcherRules.NoStation)
                    refusal = GoatButcherRules.NoGambrel;
                continue;
            }
            if (Busy(pile))
            {
                refusal = GoatButcherRules.StationBusy;
                continue;
            }
            float d = Vector3.Distance(pile.position, near);
            if (d < bestD)
            {
                bestD = d;
                best = pile;
            }
        }
        if (best != null)
            refusal = null;
        return best;
    }

    // She waits at the station, still one of the herd (atGambrel is the station's id), until she is dispatched or led back.
    public static void ReceiveGoat(WoodPileState station, GoatState goat)
    {
        station.jobItem = GoatButcherRules.WaitingMarker;
        station.jobCount = goat.id;
        station.jobHours = 0f;
        station.digProgress = goat.ageDays;
        goat.atGambrel = station.id;
        if (WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(station);
    }

    // A waiting goat goes back to the herd (E at the station; or she was sold or died). Nothing happens once she is hung.
    public static void ReleaseGoat(GoatState goat)
    {
        if (goat == null || goat.atGambrel == 0)
            return;
        WoodPileState s = null;
        if (WoodManager.Instance != null)
            foreach (WoodPileState pile in WoodManager.Instance.Piles)
                if (pile.id == goat.atGambrel)
                    s = pile;
        goat.atGambrel = 0;
        if (s != null && s.jobItem == GoatButcherRules.WaitingMarker && s.jobCount == goat.id)
        {
            s.jobItem = null;
            s.jobCount = 0;
            s.jobHours = 0f;
            s.digProgress = 0f;
            WoodManager.Instance.NotifyChanged(s);
        }
    }

    static GoatState WaitingGoat(WoodPileState s) =>
        s.jobItem == GoatButcherRules.WaitingMarker && LivestockManager.Instance != null ? LivestockManager.Instance.GoatById(s.jobCount) : null;

    static bool GoatBuck(WoodPileState s)
    {
        if (s.jobItem == GoatButcherRules.HungMarker)
            return GoatButcherRules.BuckOf(s.jobCount);
        GoatState g = WaitingGoat(s);
        return g != null && g.buck;
    }

    // A rabbit from the rabbitry screen (L3c): it has left the rabbitry; the station keeps its kind (jobCount 1 a buck) and age (digProgress).
    public static bool HasRabbit(WoodPileState s) => s != null && RabbitButcherRules.IsRabbitMarker(s.jobItem);

    public static void ReceiveRabbit(WoodPileState station, bool buck, float ageDays)
    {
        station.jobItem = RabbitButcherRules.LiveMarker;
        station.jobCount = buck ? 1 : 0;
        station.jobHours = 0f;
        station.digProgress = ageDays;
        if (WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(station);
    }

    public static void Receive(WoodPileState station, bool rooster)
    {
        station.jobItem = ProcessingRules.LiveMarker;
        station.jobCount = rooster ? 1 : 0;
        station.jobHours = 0f;
        if (WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(station);
    }

    // --- Prompts and keys ---

    public static string Header(WoodPileState s) =>
        HasGoat(s) ? GoatButcherRules.Header(s.jobItem, GoatBuck(s), s.digProgress, s.jobHours)
        : HasRabbit(s) ? RabbitButcherRules.Header(s.jobItem, s.digProgress, s.jobHours)
                   : ProcessingRules.Header(s.jobItem, Rooster(s), s.litres, Firewood(s), HasPlucker(s)) + (HasGambrel(s) ? "  Gambrel" : "");
    public static string Prompt(WoodPileState s) => HasGoat(s) ? GoatButcherRules.Prompt(s.jobItem) : HasRabbit(s) ? RabbitButcherRules.Prompt(s.jobItem) : ProcessingRules.Prompt(s.jobItem, s.litres, Firewood(s));

    public static string SecondaryPrompt(WoodPileState s)
    {
        if (!WoodManager.HammerEquipped && Carried(GoatButcherRules.GambrelId) > 0 && !HasGambrel(s) && !(Carried(ProcessingRules.PluckerId) > 0 && !HasPlucker(s)))
            return "Fit the Gambrel";
        return ProcessingRules.SecondaryPrompt(WoodManager.HammerEquipped, Busy(s), Carried(ProcessingRules.PluckerId) > 0, HasPlucker(s), Carried(ProcessingRules.FirewoodId), Firewood(s), WaterCarried(), s.litres);
    }

    // E: scald a dispatched bird; lead a waiting goat back; otherwise say what to do.
    public static void Interact(WoodPileState s)
    {
        if (s.jobItem == GoatButcherRules.WaitingMarker)
        {
            GoatState goat = WaitingGoat(s);
            if (goat != null)
                ReleaseGoat(goat);
            else
            {
                s.jobItem = null;
                s.jobCount = 0;
                WoodManager.Instance.NotifyChanged(s);
            }
            if (LivestockManager.Instance != null)
                LivestockManager.Instance.NotifyChanged();
            if (goat != null)
                LivestockManager.Instance.RedrawShedOf(goat);
            ToolStatus.Flash(GoatButcherRules.LedBack, 3f);
            return;
        }
        if (s.jobItem != ProcessingRules.DispatchedMarker)
        {
            ToolStatus.Flash(Prompt(s), 4f);
            return;
        }
        string refusal = ProcessingRules.ScaldRefusal(s.litres, Firewood(s));
        if (refusal != null)
        {
            ToolStatus.Flash(refusal, 4f);
            return;
        }
        s.Take(ProcessingRules.FirewoodId, ProcessingRules.ScaldFirewood);
        s.litres -= ProcessingRules.ScaldWaterL;
        s.jobItem = ProcessingRules.ScaldedMarker;
        s.jobHours = 0f;
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.Pour);
        ToolStatus.Flash(ProcessingRules.Scalded, 4f);
        WoodManager.Instance.NotifyChanged(s);
    }

    // R: fit the Drum Plucker, fill the scald pot, or lay Firewood (the Hammer's R is Dismantle, in PlacedStructure). Returns what it did.
    public static string Secondary(WoodPileState s)
    {
        if (Inventory == null || WoodManager.Instance == null)
            return null;
        if (Carried(ProcessingRules.PluckerId) > 0 && !HasPlucker(s))
        {
            Inventory.RemoveFromPlayer(ProcessingRules.PluckerId, 1);
            s.cropFlags |= ProcessingRules.PluckerFlag;
            WoodManager.Instance.NotifyChanged(s);
            return ProcessingRules.PluckerFitted;
        }
        if (Carried(GoatButcherRules.GambrelId) > 0 && !HasGambrel(s))
        {
            Inventory.RemoveFromPlayer(GoatButcherRules.GambrelId, 1);
            s.cropFlags |= GoatButcherRules.GambrelFlag;
            WoodManager.Instance.NotifyChanged(s);
            return GoatButcherRules.GambrelFitted;
        }
        int room = ProcessingRules.PotCapL - s.litres;
        if (WaterCarried() > 0 && room > 0)
        {
            int poured = 0;
            foreach (string id in PotashRules.WaterWorstFirst)
            {
                if (room <= 0)
                    break;
                int n = Mathf.Min(room, Carried(id));
                if (n <= 0)
                    continue;
                int removed = Inventory.RemoveFromPlayer(id, n);
                room -= removed;
                poured += removed;
            }
            s.litres += poured;
            if (AudioManager.Instance != null)
                AudioManager.Instance.Play(SoundCue.Pour);
            WoodManager.Instance.NotifyChanged(s);
            return $"Poured {poured} L into the scald pot  ({s.litres}/{ProcessingRules.PotCapL} L)";
        }
        int woodRoom = ProcessingRules.FirewoodCap - Firewood(s);
        int wood = Mathf.Min(woodRoom, Carried(ProcessingRules.FirewoodId));
        if (wood > 0)
        {
            int removed = Inventory.RemoveFromPlayer(ProcessingRules.FirewoodId, wood);
            s.Add(ProcessingRules.FirewoodId, removed, 0);
            WoodManager.Instance.NotifyChanged(s);
            return $"Laid {removed} Firewood under the scald pot";
        }
        return SecondaryPrompt(s);
    }

    // --- Held work (MeleeAttack) ---

    static PlacedStructure AimedStructure(PlayerController player)
    {
        if (player == null || !player.AimRaycast(ProcessingRules.ReachMetres, out RaycastHit hit))
            return null;
        return hit.collider.GetComponentInParent<PlacedStructure>();
    }

    static bool IsDressingSpot(PileKind kind) => kind == PileKind.Countertop || kind == PileKind.SlopSink;

    // Dressing strokes, by the spot being worked (not saved).
    static int dressSpot = -1;
    static float dressStrokes;

    // The HUD line and progress for what a held click would do here: the Knife at the station (dispatch) or at a Countertop or Slop Sink with a Plucked
    // Chicken (dress), bare hands at the station (pluck). Null when none applies.
    public static string AimText(PlayerController player, bool knife, bool hands, out float progress)
    {
        progress = -1f;
        if (!knife && !hands)
            return null;
        PlacedStructure aimed = AimedStructure(player);
        WoodPileState s = aimed != null ? aimed.State : null;
        if (s == null)
            return null;
        if (s.kind == PileKind.ProcessingStation)
        {
            if (knife && s.jobItem == GoatButcherRules.WaitingMarker)
            {
                progress = s.jobHours / GoatButcherRules.DispatchStrokes;
                return GoatButcherRules.DispatchAim(s.jobHours);
            }
            if (knife && s.jobItem == GoatButcherRules.HungMarker)
            {
                progress = s.jobHours / GoatButcherRules.DressStrokesFor(s.digProgress);
                return GoatButcherRules.DressAim(s.jobHours, s.digProgress);
            }
            if (s.jobItem == GoatButcherRules.WaitingMarker)
                return GoatButcherRules.WaitingAimHint;
            if (knife && s.jobItem == RabbitButcherRules.LiveMarker) // L3c
            {
                progress = s.jobHours / RabbitButcherRules.DispatchStrokes;
                return RabbitButcherRules.DispatchAim(s.jobHours);
            }
            if (knife && s.jobItem == RabbitButcherRules.HungMarker)
            {
                progress = s.jobHours / RabbitButcherRules.DressStrokesFor(s.digProgress);
                return RabbitButcherRules.DressAim(s.jobHours, s.digProgress);
            }
            if (knife && s.jobItem == ProcessingRules.LiveMarker)
            {
                progress = s.jobHours / ProcessingRules.DispatchStrokes;
                return ProcessingRules.DispatchAim(s.jobHours);
            }
            if (hands && s.jobItem == ProcessingRules.ScaldedMarker)
            {
                progress = s.jobHours / ProcessingRules.PluckStrokesFor(HasPlucker(s));
                return ProcessingRules.PluckAim(s.jobHours, HasPlucker(s));
            }
            return null;
        }
        if (knife && IsDressingSpot(s.kind) && Carried(ProcessingRules.PluckedId) > 0)
        {
            float strokes = dressSpot == s.id ? dressStrokes : 0f;
            progress = strokes / ProcessingRules.DressStrokes;
            return ProcessingRules.DressAim(strokes);
        }
        return null;
    }

    // One Knife blow (MeleeAttack, at the click). True when it was work here, so the Knife does not strike as usual.
    public static bool KnifeStroke(PlayerController player)
    {
        PlacedStructure aimed = AimedStructure(player);
        WoodPileState s = aimed != null ? aimed.State : null;
        if (s == null)
            return false;
        if (s.kind == PileKind.ProcessingStation && HasGoat(s))
        {
            GoatStroke(s);
            return true;
        }
        if (s.kind == PileKind.ProcessingStation && HasRabbit(s))
        {
            RabbitStroke(s);
            return true;
        }
        if (s.kind == PileKind.ProcessingStation && s.jobItem == ProcessingRules.LiveMarker)
        {
            s.jobHours += 1f;
            if (s.jobHours >= ProcessingRules.DispatchStrokes)
            {
                s.jobItem = ProcessingRules.DispatchedMarker;
                s.jobHours = 0f;
                ToolStatus.Banner(ProcessingRules.Thanks(Rooster(s)), 5f);
                if (LivestockManager.Instance != null)
                    LivestockManager.Instance.State.taken++;
                if (JournalManager.Instance != null)
                    JournalManager.Instance.NoteHappening(KnowHowRules.Happening.BirdProcessed);
                ToolEvents.JobFinished();
            }
            WoodManager.Instance.NotifyChanged(s);
            return true;
        }
        if (IsDressingSpot(s.kind) && Carried(ProcessingRules.PluckedId) > 0)
        {
            if (dressSpot != s.id)
            {
                dressSpot = s.id;
                dressStrokes = 0f;
            }
            dressStrokes += 1f;
            if (dressStrokes >= ProcessingRules.DressStrokes)
            {
                dressStrokes = 0f;
                if (AudioManager.Instance != null)
                    AudioManager.Instance.SilenceNextRemoval();
                Inventory.RemoveFromPlayer(ProcessingRules.PluckedId, 1);
                Give(ProcessingRules.WholeId, 1, s);
                Give(ProcessingRules.GibletsId, 1, s);
                Give(ProcessingRules.SoupBonesId, 1, s);
                Give(ProcessingRules.OffalId, 1, s);
                ToolStatus.Banner(ProcessingRules.Dressed, 6f);
                if (JournalManager.Instance != null)
                    JournalManager.Instance.NoteHappening(KnowHowRules.Happening.BirdProcessed);
                ToolEvents.JobFinished();
            }
            return true;
        }
        return false;
    }

    // A Knife stroke on a goat at the station (L2e): dispatch her, then skin and dress her on the gambrel.
    static void GoatStroke(WoodPileState s)
    {
        if (s.jobItem == GoatButcherRules.WaitingMarker)
        {
            GoatState goat = WaitingGoat(s);
            if (goat == null)
            {
                s.jobItem = null;
                s.jobCount = 0;
                WoodManager.Instance.NotifyChanged(s);
                return;
            }
            s.jobHours += 1f;
            if (s.jobHours >= GoatButcherRules.DispatchStrokes)
            {
                s.jobItem = GoatButcherRules.HungMarker;
                s.jobCount = GoatButcherRules.KindCode(goat.buck);
                s.digProgress = goat.ageDays;
                s.jobHours = 0f;
                if (LivestockManager.Instance != null)
                    LivestockManager.Instance.Butchered(goat);
                ToolStatus.Banner(GoatButcherRules.Thanks(goat.buck) + " " + GoatButcherRules.Hung, 6f);
                if (JournalManager.Instance != null)
                    JournalManager.Instance.NoteHappening(KnowHowRules.Happening.GoatButchered);
                ToolEvents.JobFinished();
            }
            WoodManager.Instance.NotifyChanged(s);
            return;
        }
        s.jobHours += 1f;
        if (s.jobHours >= GoatButcherRules.DressStrokesFor(s.digProgress))
        {
            bool buck = GoatButcherRules.BuckOf(s.jobCount);
            float age = s.digProgress;
            s.jobItem = null;
            s.jobCount = 0;
            s.jobHours = 0f;
            s.digProgress = 0f;
            if (AudioManager.Instance != null)
                AudioManager.Instance.SilenceNextRemoval();
            foreach ((string item, int count) in GoatButcherRules.Yield(buck, age))
                Give(item, count, s);
            ToolStatus.Banner(GoatButcherRules.Dressed(buck, age), 7f);
            if (JournalManager.Instance != null)
                JournalManager.Instance.NoteHappening(KnowHowRules.Happening.GoatButchered);
            ToolEvents.JobFinished();
        }
        WoodManager.Instance.NotifyChanged(s);
    }

    // A Knife stroke on a rabbit at the station (L3c): dispatch it, then skin and dress it hung by a hind leg.
    static void RabbitStroke(WoodPileState s)
    {
        s.jobHours += 1f;
        bool buck = s.jobCount == 1;
        if (s.jobItem == RabbitButcherRules.LiveMarker)
        {
            if (s.jobHours >= RabbitButcherRules.DispatchStrokes)
            {
                s.jobItem = RabbitButcherRules.HungMarker;
                s.jobHours = 0f;
                ToolStatus.Banner(RabbitButcherRules.Thanks(buck) + " " + RabbitButcherRules.Hung, 6f);
                if (JournalManager.Instance != null)
                    JournalManager.Instance.NoteHappening(KnowHowRules.Happening.RabbitButchered);
                ToolEvents.JobFinished();
            }
            WoodManager.Instance.NotifyChanged(s);
            return;
        }
        if (s.jobHours >= RabbitButcherRules.DressStrokesFor(s.digProgress))
        {
            float age = s.digProgress;
            s.jobItem = null;
            s.jobCount = 0;
            s.jobHours = 0f;
            s.digProgress = 0f;
            if (AudioManager.Instance != null)
                AudioManager.Instance.SilenceNextRemoval();
            foreach ((string item, int count) in RabbitButcherRules.Yield(age))
                Give(item, count, s);
            ToolStatus.Banner(RabbitButcherRules.Dressed(age), 7f);
            if (JournalManager.Instance != null)
                JournalManager.Instance.NoteHappening(KnowHowRules.Happening.RabbitButchered);
            ToolEvents.JobFinished();
        }
        WoodManager.Instance.NotifyChanged(s);
    }

    // One bare-handed stroke (MeleeAttack's punch). True when it was plucking here.
    public static bool PluckStroke(PlayerController player)
    {
        PlacedStructure aimed = AimedStructure(player);
        WoodPileState s = aimed != null ? aimed.State : null;
        if (s == null || s.kind != PileKind.ProcessingStation || s.jobItem != ProcessingRules.ScaldedMarker)
            return false;
        s.jobHours += 1f;
        if (s.jobHours >= ProcessingRules.PluckStrokesFor(HasPlucker(s)))
        {
            s.jobItem = null;
            s.jobHours = 0f;
            s.jobCount = 0;
            Give(ProcessingRules.FeathersId, ProcessingRules.FeathersPerBird, s);
            Give(ProcessingRules.PluckedId, 1, s);
            ToolStatus.Banner(ProcessingRules.Plucked(ProcessingRules.FeathersPerBird), 7f);
            ToolEvents.JobFinished();
        }
        WoodManager.Instance.NotifyChanged(s);
        return true;
    }

    // Into the pack; what doesn't fit waits on the spot's pile (the station, Countertop or Slop Sink) for E to take.
    static void Give(string id, int count, WoodPileState spot)
    {
        int added = Inventory != null ? Inventory.AddToPlayer(id, count) : 0;
        if (added < count && spot != null)
        {
            spot.Add(id, count - added, TimeManager.Instance != null ? TimeManager.Instance.TotalDays : 0);
            ToolStatus.Flash("No room in your pack: the rest is left here", 3f);
        }
    }

    // E at the station with no work and things left on it: take them.
    public static bool TakeLeftovers(WoodPileState s)
    {
        if (Inventory == null)
            return false;
        bool took = false;
        for (int i = s.contents.Count - 1; i >= 0; i--)
        {
            WoodStack stack = s.contents[i];
            if (stack.itemId == ProcessingRules.FirewoodId)
                continue;
            int got = Inventory.AddToPlayer(stack.itemId, stack.count);
            if (got <= 0)
                continue;
            took = true;
            stack.count -= got;
            if (stack.count <= 0)
                s.contents.RemoveAt(i);
        }
        if (took)
            WoodManager.Instance.NotifyChanged(s);
        return took;
    }

    // --- The look ---

    static readonly Color Wood = new Color(0.5f, 0.36f, 0.22f), Steel = new Color(0.55f, 0.56f, 0.57f), Dark = new Color(0.15f, 0.13f, 0.12f),
                          Bird = new Color(0.92f, 0.9f, 0.85f), Plucked = new Color(0.93f, 0.8f, 0.68f), Water = new Color(0.25f, 0.35f, 0.45f), Fire = new Color(0.35f, 0.2f, 0.1f);

    public static void Build(Transform parent, WoodPileState state, List<GameObject> pieces, out Vector3 boxCenter, out Vector3 boxSize)
    {
        // Mike's station (2026-12-23) reaches from the post at the left (-1.13 m) past the long table at the right (1.3 m), 1.75 m deep.
        boxCenter = new Vector3(0.1f, 0.6f, 0f);
        boxSize = new Vector3(2.5f, 1.2f, 1.75f);
        GameObject prefab = Resources.Load<GameObject>("Art/structure_processingstation");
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
            // The plucking table (right), the cone on its post (left), the scald pot on its fire ring (middle).
            Piece(parent, pieces, new Vector3(0.55f, 0.85f, 0f), new Vector3(0.9f, 0.05f, 0.7f), Wood);
            foreach (Vector2 leg in new[] { new Vector2(0.15f, -0.3f), new Vector2(0.95f, -0.3f), new Vector2(0.15f, 0.3f), new Vector2(0.95f, 0.3f) })
                Piece(parent, pieces, new Vector3(leg.x, 0.42f, leg.y), new Vector3(0.06f, 0.84f, 0.06f), Wood);
            Piece(parent, pieces, new Vector3(-0.8f, 0.6f, 0f), new Vector3(0.08f, 1.2f, 0.08f), Wood);
            Piece(parent, pieces, new Vector3(-0.8f, 1.0f, -0.12f), new Vector3(0.22f, 0.3f, 0.22f), Steel);
            Piece(parent, pieces, new Vector3(-0.2f, 0.08f, 0f), new Vector3(0.6f, 0.16f, 0.6f), Dark);
            Piece(parent, pieces, new Vector3(-0.2f, 0.42f, 0f), new Vector3(0.45f, 0.5f, 0.45f), Steel);
        }
        if (state.litres > 0)
        {
            // A round water surface in the round pot (Mike, 2026-12-01: "the water looks square in the pot"), the bucket's dark water, its width
            // following the pot's sides as they flare from the bottom (0.19 m across at 0.2 m up) to the rim (0.21 m at 0.62 m).
            float full = Mathf.Clamp01(state.litres / (float)ProcessingRules.PotCapL);
            float level = Mathf.Lerp(PotFloor, PotRim, full), radius = PotRadius;
            GameObject surface = Piece(parent, pieces, new Vector3(-0.2f, level, 0f), new Vector3(radius * 2f, 0.004f, radius * 2f), Water, PrimitiveType.Cylinder);
            Material wet = Resources.Load<Material>("Art/tool_bucket_water");
            if (wet != null)
            {
                MeshRenderer mr = surface.GetComponent<MeshRenderer>();
                mr.SetPropertyBlock(null);
                mr.sharedMaterial = wet;
            }
        }
        int wood = Firewood(state);
        for (int i = 0; i < Mathf.Min(wood, 4); i++)
            Piece(parent, pieces, new Vector3(-0.2f + (i - 1.5f) * 0.1f, 0.12f, 0f), new Vector3(0.07f, 0.07f, 0.5f), Fire);
        if (HasPlucker(state) && !PropArt(parent, pieces, PluckerArt, PluckerAt))
        {
            Piece(parent, pieces, new Vector3(0.75f, 1.1f, 0.05f), new Vector3(0.4f, 0.4f, 0.4f), new Color(0.7f, 0.72f, 0.74f));
            Piece(parent, pieces, new Vector3(0.98f, 1.1f, 0.05f), new Vector3(0.04f, 0.2f, 0.04f), Dark);
        }
        // The Gambrel (L2e): a tall post at the back left, an arm and the steel spreader; a goat tied beside it, then hanging from it.
        if (HasGambrel(state) && !PropArt(parent, pieces, GambrelArt, GambrelAt))
        {
            Piece(parent, pieces, new Vector3(-0.95f, 1.15f, 0.32f), new Vector3(0.1f, 2.3f, 0.1f), Wood);
            Piece(parent, pieces, new Vector3(-0.7f, 2.25f, 0.32f), new Vector3(0.6f, 0.08f, 0.08f), Wood);
            Piece(parent, pieces, new Vector3(-0.45f, 2.05f, 0.32f), new Vector3(0.02f, 0.35f, 0.02f), Steel);
            Piece(parent, pieces, new Vector3(-0.45f, 1.88f, 0.32f), new Vector3(0.45f, 0.03f, 0.03f), Steel);
        }
        if (state.jobItem == GoatButcherRules.WaitingMarker)
            Goat(parent, pieces, state);
        else if (state.jobItem == GoatButcherRules.HungMarker)
        {
            float size = GoatRules.IsKid(state.digProgress) ? 0.55f : GoatRules.IsGrown(state.digProgress) ? 1f : 0.8f;
            if (!PropArt(parent, pieces, GoatCarcassArt, SpreaderAt, size))
                Piece(parent, pieces, new Vector3(-0.45f, 1.88f - 0.5f * size, 0.32f), new Vector3(0.32f * size, 0.95f * size, 0.26f * size), GoatCarcass);
        }
        // A rabbit (L3c): sitting on the table, then hung by a hind leg from a hook on the cone's post.
        if (state.jobItem == RabbitButcherRules.LiveMarker)
            Rabbit(parent, pieces, state);
        else if (state.jobItem == RabbitButcherRules.HungMarker)
        {
            Piece(parent, pieces, new Vector3(-0.62f, 1.18f, 0.12f), new Vector3(0.12f, 0.02f, 0.02f), Steel);
            if (!HungRabbit(parent, pieces, state))
            {
                float size = RabbitRules.IsGrown(state.digProgress) ? 1f : 0.8f;
                Piece(parent, pieces, new Vector3(-0.55f, 1.18f - 0.22f * size, 0.12f), new Vector3(0.11f * size, 0.42f * size, 0.1f * size), GoatCarcass);
            }
        }
        // The bird: head-down in the cone, then on the table to scald and pluck.
        if (state.jobItem == ProcessingRules.LiveMarker || state.jobItem == ProcessingRules.DispatchedMarker)
            Piece(parent, pieces, new Vector3(-0.8f, 1.22f, -0.12f), new Vector3(0.2f, 0.26f, 0.3f), Bird);
        else if (state.jobItem == ProcessingRules.ScaldedMarker)
            Piece(parent, pieces, new Vector3(TableX, 0.95f, 0f), new Vector3(0.24f, 0.18f, 0.34f), Bird);
        if (state.contents.Exists(st => st.itemId == ProcessingRules.PluckedId) && !PropArt(parent, pieces, PluckedArt, TableAt))
            Piece(parent, pieces, new Vector3(TableX, 0.93f, 0f), new Vector3(0.2f, 0.14f, 0.3f), Plucked);
    }

    // --- The station's add-on art (Mike, 2026-12-04: real art for everything) ---
    // Each is a prefab in Resources/Art made at real size, placed at its spot unscaled (the hung goat is sized by age). Without the prefab the boxes above stay.
    //   prop_drum_plucker: standing on the ground at the table's right end; origin at its feet, centred.
    //   prop_gambrel_post: origin at the post's foot, 2.3 m tall; its arm reaches toward +X and the spreader hangs on chains under the arm's end, at SpreaderAt (1.26 m up).
    //   prop_goat_carcass: origin at the hind feet where they hang from the spreader; the carcass hangs down along -Y.
    //   prop_plucked_chicken: lying on the table; origin under its middle.
    public const string PluckerArt = "prop_drum_plucker", GambrelArt = "prop_gambrel_post", GoatCarcassArt = "prop_goat_carcass", PluckedArt = "prop_plucked_chicken";
    // Mike's station model (2026-12-23): his scald pot is centred on -0.2 with its floor at 0.47 m and its rim at 0.62 m, 0.17 m round; the birds lie on his
    // long table at 0.7 m, its top 0.875 m up; the drum plucker stands clear past the table's right side.
    public const float PotFloor = 0.47f, PotRim = 0.62f, PotRadius = 0.17f, TableX = 0.7f;
    public static readonly Vector3 PluckerAt = new Vector3(1.6f, 0f, 0.05f), GambrelAt = new Vector3(-0.95f, 0f, 0.32f),
                                   SpreaderAt = new Vector3(-0.49f, 1.258f, 0.32f), TableAt = new Vector3(TableX, 0.875f, 0f);

    static bool PropArt(Transform parent, List<GameObject> pieces, string id, Vector3 at, float scale = 1f)
    {
        GameObject prefab = Resources.Load<GameObject>("Art/" + id);
        if (prefab == null)
            return false;
        GameObject art = Object.Instantiate(prefab, parent, false);
        art.name = id;
        foreach (Collider c in art.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(c);
        art.transform.localPosition = at;
        art.transform.localRotation = Quaternion.identity;
        art.transform.localScale = Vector3.one * scale;
        pieces?.Add(art);
        return true;
    }

    static readonly Color GoatCarcass = new Color(0.62f, 0.3f, 0.25f), GoatCoat = new Color(0.78f, 0.72f, 0.62f);

    // The waiting goat, standing tied in front of the gambrel post: the herd's goat art if it is in, or a box.
    static void Goat(Transform parent, List<GameObject> pieces, WoodPileState state)
    {
        float scale = GoatRules.IsKid(state.digProgress) ? 0.55f : GoatRules.IsGrown(state.digProgress) ? 1f : 0.8f;
        GameObject prefab = Resources.Load<GameObject>("Art/livestock_goat");
        if (prefab != null)
        {
            GameObject art = Object.Instantiate(prefab, parent, false);
            art.name = "Goat";
            foreach (Collider c in art.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(c);
            art.transform.localPosition = new Vector3(-0.95f, 0f, 0.85f);
            art.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            art.transform.localScale = art.transform.localScale * scale;
            pieces?.Add(art);
            return;
        }
        Piece(parent, pieces, new Vector3(-0.95f, 0.55f * scale, 0.85f), new Vector3(0.8f * scale, 0.45f * scale, 0.3f * scale), GoatCoat);
    }

    // The rabbit hung from the hook by a hind leg, head down (Mike, 2026-12-01: the same rabbit, not a red block): the rabbit's dead pose
    // (Pose_Dead of animal_rabbit), turned head-down, its hind end at the hook, sized as the rabbit was. False without that art.
    public static readonly Vector3 RabbitHook = new Vector3(-0.55f, 1.17f, 0.12f);

    static bool HungRabbit(Transform parent, List<GameObject> pieces, WoodPileState state)
    {
        GameObject prefab = Resources.Load<GameObject>("Art/animal_rabbit");
        Transform pose = prefab != null ? prefab.transform.Find("Pose_Dead") : null;
        if (pose == null)
            return false;
        GameObject body = Object.Instantiate(pose.gameObject, parent, false);
        body.name = "Hung Rabbit";
        foreach (Collider c in body.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(c);
        HangRabbit(parent, body.transform, RabbitRules.IsGrown(state.digProgress) ? 1f : 0.75f);
        pieces?.Add(body);
        return true;
    }

    // Turns a dead pose head-down and hangs it with its top (the hind feet) at the hook. size: 1 for a grown rabbit (the rabbitry's rabbit's size).
    public static void HangRabbit(Transform station, Transform body, float size)
    {
        body.localScale = Vector3.one * size; // the wild rabbit's pose is drawn at 0.8; a tame grown rabbit is full size
        body.localRotation = Quaternion.Euler(90f, 0f, 0f); // head (its +Z) down
        body.localPosition = RabbitHook;
        bool any = false;
        Bounds b = default;
        foreach (Renderer r in body.GetComponentsInChildren<Renderer>())
        {
            if (!any) { b = r.bounds; any = true; }
            else b.Encapsulate(r.bounds);
        }
        if (!any)
            return;
        Vector3 hook = station.TransformPoint(RabbitHook);
        body.position += new Vector3(hook.x - b.center.x, hook.y - b.max.y, hook.z - b.center.z);
    }

    // The rabbit waiting on the table: the rabbitry's art if it is in, or a small box.
    static void Rabbit(Transform parent, List<GameObject> pieces, WoodPileState state)
    {
        float scale = RabbitRules.IsGrown(state.digProgress) ? 1f : 0.75f;
        GameObject prefab = Resources.Load<GameObject>("Art/livestock_rabbit");
        if (prefab != null)
        {
            GameObject art = Object.Instantiate(prefab, parent, false);
            art.name = "Rabbit";
            foreach (Collider c in art.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(c);
            art.transform.localPosition = new Vector3(0.5f, 0.875f, 0f);
            art.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            art.transform.localScale = art.transform.localScale * scale;
            pieces?.Add(art);
            return;
        }
        Piece(parent, pieces, new Vector3(0.5f, 0.98f, 0f), new Vector3(0.36f * scale, 0.2f * scale, 0.2f * scale), new Color(0.6f, 0.52f, 0.42f));
    }

    static GameObject Piece(Transform parent, List<GameObject> pieces, Vector3 position, Vector3 scale, Color color, PrimitiveType shape = PrimitiveType.Cube)
    {
        GameObject piece = GameObject.CreatePrimitive(shape);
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
