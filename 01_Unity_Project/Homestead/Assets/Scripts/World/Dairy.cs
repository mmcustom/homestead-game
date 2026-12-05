using System.Collections.Generic;
using UnityEngine;

// Slice L2c (DairyRules has the numbers and the words): cheese, cream and butter at a Countertop in the Covered Outdoor Kitchen.
//   E at the Countertop starts a batch (soft cheese with Rennet, or cream without), shows how long is left, and takes it off when it is done.
//   R fits a carried Butter Churn; with the Hammer, R first takes the churn and any batch back, then dismantles the counter as before.
//   Bare hands, held click at a Countertop with the churn fitted and Goat Cream in the pack churns it (MeleeAttack); the strokes are counted here, not saved.
//   Saved on the Countertop's pile: jobItem = the batch (DairyRules' markers, null when none); digProgress = the game hour it started; cropFlags bit 1 = the churn.
// THE SWAP POINT: the churn on the counter is Resources/Art/item_butter_churn; the batch is drawn as simple shapes.
public static class Dairy
{
    static InventoryManager Inventory => InventoryManager.Instance;
    static int Carried(string id) => Inventory != null ? Inventory.Player.Count(id) : 0;
    static double Now => TimeManager.Instance != null ? TimeManager.Instance.TotalHours : 0.0;

    public static bool IsCounter(PileKind kind) => kind == PileKind.Countertop;
    public static bool HasChurn(WoodPileState s) => (s.cropFlags & DairyRules.ChurnFlag) != 0;
    public static bool Busy(WoodPileState s) => s != null && DairyRules.IsDairyJob(s.jobItem);

    static float HoursLeft(WoodPileState s) => DairyRules.HoursLeft(s.jobItem, s.digProgress, Now);

    // --- E ---

    public static string Prompt(WoodPileState s, string name) =>
        name + "\n" + DairyRules.Prompt(Busy(s) ? s.jobItem : null, Busy(s) ? HoursLeft(s) : 0f, Carried(DairyRules.MilkId), Carried(DairyRules.SaltId), Carried(DairyRules.RennetId)) +
        (HasChurn(s) && Carried(DairyRules.CreamId) >= DairyRules.ChurnCream ? "\nHold click with bare hands to churn the cream" : "");

    public static void Interact(WoodPileState s)
    {
        if (s == null || Inventory == null || WoodManager.Instance == null)
            return;
        if (Busy(s))
        {
            if (!DairyRules.Ready(s.jobItem, s.digProgress, Now))
            {
                ToolStatus.Flash(DairyRules.Prompt(s.jobItem, HoursLeft(s), 0, 0, 0), 3f);
                return;
            }
            if (s.jobItem == DairyRules.CheeseJob)
            {
                Inventory.AddToPlayer(DairyRules.CheeseId, 1);
                ToolStatus.Flash(DairyRules.CheeseMade, 4f);
            }
            else
            {
                Inventory.AddToPlayer(DairyRules.CreamId, DairyRules.CreamGiven);
                Inventory.AddToPlayer(DairyRules.MilkId, DairyRules.SkimmedBack);
                ToolStatus.Flash(DairyRules.CreamSkimmed, 4f);
            }
            s.jobItem = null;
            s.digProgress = 0f;
            WoodManager.Instance.NotifyChanged(s);
            return;
        }
        string job = null;
        if (DairyRules.CanCheese(Carried(DairyRules.MilkId), Carried(DairyRules.SaltId), Carried(DairyRules.RennetId)))
        {
            Inventory.RemoveFromPlayer(DairyRules.MilkId, DairyRules.CheeseMilk);
            Inventory.RemoveFromPlayer(DairyRules.SaltId, DairyRules.CheeseSalt);
            Inventory.RemoveFromPlayer(DairyRules.RennetId, DairyRules.CheeseRennet);
            job = DairyRules.CheeseJob;
        }
        else if (DairyRules.CanCream(Carried(DairyRules.MilkId)))
        {
            Inventory.RemoveFromPlayer(DairyRules.MilkId, DairyRules.CreamMilk);
            job = DairyRules.CreamJob;
        }
        if (job == null)
        {
            ToolStatus.Flash(DairyRules.Prompt(null, 0f, Carried(DairyRules.MilkId), Carried(DairyRules.SaltId), Carried(DairyRules.RennetId)), 3f);
            return;
        }
        s.jobItem = job;
        s.digProgress = (float)Now;
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.DairyMade);
        ToolStatus.Flash(DairyRules.Started(job), 4f);
        WoodManager.Instance.NotifyChanged(s);
    }

    // --- R ---

    public static string SecondaryPrompt(WoodPileState s)
    {
        if (WoodManager.HammerEquipped)
            return HasChurn(s) || Busy(s) ? "Take the churn and the batch back first" : null;
        if (Carried(DairyRules.ChurnId) > 0 && !HasChurn(s))
            return "Fit the Butter Churn on the counter";
        return null;
    }

    // R without the Hammer: fit a carried churn. Returns what it did, or null.
    public static string Secondary(WoodPileState s)
    {
        if (s == null || Inventory == null || WoodManager.Instance == null || HasChurn(s) || Carried(DairyRules.ChurnId) <= 0)
            return null;
        Inventory.RemoveFromPlayer(DairyRules.ChurnId, 1);
        s.cropFlags |= DairyRules.ChurnFlag;
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.DairyMade);
        WoodManager.Instance.NotifyChanged(s);
        return DairyRules.ChurnFitted;
    }

    // R with the Hammer, before the counter comes down: the churn and the batch's makings come back. Returns what it did, or null when there was nothing.
    public static string TakeBack(WoodPileState s)
    {
        if (s == null || Inventory == null || WoodManager.Instance == null || !HasChurn(s) && !Busy(s))
            return null;
        if (HasChurn(s))
        {
            Inventory.AddToPlayer(DairyRules.ChurnId, 1);
            s.cropFlags &= ~DairyRules.ChurnFlag;
        }
        if (s.jobItem == DairyRules.CheeseJob)
        {
            Inventory.AddToPlayer(DairyRules.MilkId, DairyRules.CheeseMilk); // the curd is spoiled; the milk is all that is kept
        }
        else if (s.jobItem == DairyRules.CreamJob)
        {
            Inventory.AddToPlayer(DairyRules.MilkId, DairyRules.CreamMilk);
        }
        s.jobItem = null;
        s.digProgress = 0f;
        WoodManager.Instance.NotifyChanged(s);
        return "Took the churn and the batch off the counter. R again with the Hammer takes the counter down.";
    }

    // --- Churning (MeleeAttack's bare-hands held click) ---

    static int churnSpot;
    static float churnStrokes, nextStroke;

    static WoodPileState AimedCounter(PlayerController player)
    {
        if (player == null || !player.AimRaycast(DairyRules.ReachMetres, out RaycastHit hit))
            return null;
        PlacedStructure aimed = hit.collider.GetComponentInParent<PlacedStructure>();
        return aimed != null && aimed.State != null && aimed.State.kind == PileKind.Countertop ? aimed.State : null;
    }

    public static string AimText(PlayerController player, bool hands, out float progress)
    {
        progress = -1f;
        if (!hands)
            return null;
        WoodPileState s = AimedCounter(player);
        if (s == null || !HasChurn(s) || Carried(DairyRules.CreamId) < DairyRules.ChurnCream)
            return null;
        float strokes = churnSpot == s.id ? churnStrokes : 0f;
        progress = strokes / DairyRules.ChurnStrokes;
        return DairyRules.ChurnAim(strokes);
    }

    public static bool ChurnStroke(PlayerController player)
    {
        WoodPileState s = AimedCounter(player);
        if (s == null || !HasChurn(s) || Inventory == null || Carried(DairyRules.CreamId) < DairyRules.ChurnCream)
            return false;
        if (Time.time < nextStroke)
            return true;
        nextStroke = Time.time + DairyRules.ChurnStrokeSeconds;
        if (churnSpot != s.id)
        {
            churnSpot = s.id;
            churnStrokes = 0f;
        }
        churnStrokes += 1f;
        if (churnStrokes < DairyRules.ChurnStrokes)
            return true;
        churnStrokes = 0f;
        Inventory.RemoveFromPlayer(DairyRules.CreamId, DairyRules.ChurnCream);
        Inventory.AddToPlayer(DairyRules.ButterId, 1);
        Inventory.AddToPlayer(DairyRules.ButtermilkId, 1);
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.DairyMade);
        ToolStatus.Flash(DairyRules.Churned, 3f);
        return true;
    }

    // --- The look: the churn standing on the counter, and the batch ---

    public const string CrockArt = "prop_cheese_crock";

    public static void Draw(Transform parent, WoodPileState s, List<GameObject> pieces)
    {
        if (s == null)
            return;
        if (HasChurn(s))
        {
            GameObject prefab = Resources.Load<GameObject>("Art/item_butter_churn");
            GameObject churn;
            if (prefab != null)
            {
                churn = Object.Instantiate(prefab, parent, false);
                foreach (Collider c in churn.GetComponentsInChildren<Collider>())
                    Object.DestroyImmediate(c);
            }
            else
            {
                churn = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(churn.GetComponent<Collider>());
                churn.transform.SetParent(parent, false);
                churn.transform.localScale = new Vector3(0.2f, 0.22f, 0.2f);
                Tint(churn, new Color(0.55f, 0.42f, 0.27f));
            }
            churn.transform.localPosition = new Vector3(0.25f, prefab != null ? 0.96f : 1.18f, 0.02f);
            pieces?.Add(churn);
        }
        if (Busy(s))
        {
            // A wide crock on the counter: Mike's crock under its cheesecloth (Resources/Art/prop_cheese_crock, 2026-12-05) when it exists, else a
            // cylinder of white curds, or milk with cream on top.
            if (ArtProps.Place(parent, pieces, CrockArt, new Vector3(-0.15f, 0.95f, 0.02f)) != null)
                return;
            GameObject crock = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(crock.GetComponent<Collider>());
            crock.transform.SetParent(parent, false);
            crock.transform.localPosition = new Vector3(-0.15f, 1.02f, 0.02f);
            crock.transform.localScale = new Vector3(0.26f, 0.07f, 0.26f);
            Tint(crock, s.jobItem == DairyRules.CheeseJob ? new Color(0.95f, 0.94f, 0.9f) : new Color(0.98f, 0.95f, 0.82f));
            pieces?.Add(crock);
        }
    }

    static void Tint(GameObject go, Color color)
    {
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", color);
        go.GetComponent<MeshRenderer>().SetPropertyBlock(block);
    }
}
