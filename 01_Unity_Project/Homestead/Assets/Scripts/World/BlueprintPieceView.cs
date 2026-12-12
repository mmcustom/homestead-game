using UnityEngine;

// One piece of a blueprint site, as the player aims at it (BlueprintSiteView): its header says what it is and what it needs (at most 3
// short lines), R stores what the player carries into it, E takes its materials back until the Hammer starts. The Hammer itself is
// AxeTool's (UpdateHammering finds this component on what it hits).
public class BlueprintPieceView : MonoBehaviour, IInteractable, ISecondaryInteractable, IPromptHeader
{
    BlueprintSiteView site;
    string pieceId;

    public string PieceId => pieceId;
    public WoodPileState Site => site != null ? site.State : null;

    public void Bind(BlueprintSiteView siteView, string id)
    {
        site = siteView;
        pieceId = id;
    }

    BuildingBlueprint Blueprint => site.Blueprint;
    BlueprintPiece Piece => Blueprint.pieces.Find(p => p.id == pieceId);
    BlueprintPieceState State => BlueprintRules.StateFor(Site.blueprintPieces, pieceId);
    bool Finished => Site == null || Site.kind != PileKind.CabinBlueprintSite;   // a finished cabin's pieces are just walls

    static int InPack(string itemId) => InventoryManager.Instance != null ? InventoryManager.Instance.Player.Count(itemId) : 0;
    static string NameOf(string itemId) => ItemDatabase.Get(itemId)?.DisplayName ?? itemId;

    public string PromptHeader => Finished || Piece == null ? null : BlueprintRules.PieceHeader(Blueprint, Site.blueprintPieces, Piece, InPack, NameOf);

    // With the Hammer in hand, E on a piece with nothing to take back offers to take the whole site down, on a second press within a few
    // seconds (the old cabin's rule), giving back what is stocked and half of what is built.
    const float ConfirmSeconds = 5f;
    static float confirmUntil;
    static bool Confirming => Time.unscaledTime < confirmUntil;

    bool CanTakeBackHere
    {
        get
        {
            BlueprintPieceState s = Finished ? null : State;
            return s != null && BlueprintRules.CanTakeBack(s) && s.stocked.Count > 0;
        }
    }

    public string InteractionPrompt
    {
        get
        {
            if (Finished)
                return "";
            if (CanTakeBackHere)
                return "Take materials back";
            if (!WoodManager.HammerEquipped)
                return "";
            return Confirming ? "Press E again to take the cabin site down" : "Take the cabin site down  (gives back what's stocked and half of what's built)";
        }
    }

    public bool CanInteract(PlayerController player) => !Finished;

    public void Interact(PlayerController player)
    {
        if (Finished || WoodManager.Instance == null)
            return;
        if (CanTakeBackHere)
        {
            WoodManager.Instance.TakeBackBlueprintPiece(Site, pieceId);
            return;
        }
        if (!WoodManager.HammerEquipped)
            return;
        if (!Confirming)
        {
            confirmUntil = Time.unscaledTime + ConfirmSeconds;
            ToolStatus.Flash("Take the cabin site down? Press E again to confirm.", ConfirmSeconds);
            return;
        }
        confirmUntil = 0f;
        ToolStatus.Flash(WoodManager.Instance.DismantleBlueprintSite(Site, site.transform), 6f);
    }

    public string SecondaryPrompt
    {
        get
        {
            if (Finished || Piece == null)
                return "";
            foreach (BlueprintCost c in Piece.cost)
                if (BlueprintRules.Accepts(Blueprint, Site.blueprintPieces, Piece, State, c.itemId, InPack(c.itemId)) > 0)
                    return "Store what you carry";
            return "";
        }
    }

    public void SecondaryInteract(PlayerController player)
    {
        if (!Finished && WoodManager.Instance != null)
            WoodManager.Instance.StockBlueprintPiece(Site, pieceId);
    }
}
