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

    // A ghost piece lights up while the player aims at it (playtest 2026-12-12), so it is clear which piece R and the Hammer act on.
    Renderer[] ghostRenderers;
    bool lit;
    static PlayerController player;
    static float nextPlayerSearch;

    public void MarkGhost() => ghostRenderers = GetComponentsInChildren<Renderer>(true);

    // Only a ghost: the piece isn't built yet (a Step Ladder can't stand on it, WoodManager.CanSetUpLadderAt).
    public bool IsGhost => ghostRenderers != null;

    void Update()
    {
        if (ghostRenderers == null)
            return;
        if (player == null && Time.unscaledTime >= nextPlayerSearch)
        {
            nextPlayerSearch = Time.unscaledTime + 1f;
            player = FindAnyObjectByType<PlayerController>();
        }
        bool aimed = player != null && ReferenceEquals(player.Focus, this);
        if (aimed == lit)
            return;
        lit = aimed;
        Material shown = aimed ? BlueprintArt.Highlight : BlueprintArt.GhostMaterial;
        if (shown == null)
            return;
        foreach (Renderer r in ghostRenderers)
        {
            if (r == null)
                continue;
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++)
                mats[i] = shown;
            r.sharedMaterials = mats;
        }
    }

    BuildingBlueprint Blueprint => site.Blueprint;
    BlueprintPiece Piece => Blueprint.pieces.Find(p => p.id == pieceId);
    BlueprintPieceState State => BlueprintRules.StateFor(Site.blueprintPieces, pieceId);
    // A finished cabin's pieces are just walls, except a laid-out add-on's ghosts (the Fireplace & Chimney, 2026-12-19) and the built pieces
    // of the shutters, flower boxes and porch, which the Hammer takes down (2026-12-26).
    bool Finished => Site == null || (Site.kind != PileKind.CabinBlueprintSite && !AddOnGhost && !BuiltAddOn);
    bool AddOnGhost => Site != null && Site.kind == PileKind.ModularCabin && Piece != null && Piece.optional && (State == null || !State.built);
    bool BuiltAddOn => Site != null && Site.kind == PileKind.ModularCabin && Piece != null && Piece.optional && Piece.addOn != FireplaceRules.AddOn
        && State != null && State.built;
    // A built pair of shutters: E without the Hammer opens or closes it (its ShutterView swings the leaves).
    bool BuiltShutters => BuiltAddOn && Piece.addOn == ShutterRules.AddOn;
    static string AddOnName(BlueprintPiece p) => p == null ? null : CabinAddOns.NameOf(p.addOn);
    // "the fireplace", "the shutters", "the flower boxes", "the porch"
    string AddOnWords => Piece == null ? "" : Piece.addOn == FireplaceRules.AddOn ? "fireplace" : CabinAddOns.NameOf(Piece.addOn).ToLowerInvariant();

    static int InPack(string itemId) => InventoryManager.Instance != null ? InventoryManager.Instance.Player.Count(itemId) : 0;
    static string NameOf(string itemId) => ItemDatabase.Get(itemId)?.DisplayName ?? itemId;

    public string PromptHeader => Finished || BuiltAddOn || Piece == null ? null : BlueprintRules.PieceHeader(Blueprint, Site.blueprintPieces, Piece, InPack, NameOf, AddOnName(Piece));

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
            if (BuiltShutters && !WoodManager.HammerEquipped)
                return ShutterRules.PromptFor(false, State.closed);   // E opens or closes them (2026-12-26)
            if (!WoodManager.HammerEquipped)
                return "";
            if (BuiltAddOn)
                return Confirming ? $"Confirm: take down the {AddOnWords}" : $"Take down the {AddOnWords}  (gives back half of what's built)";
            if (AddOnGhost)
                return Confirming ? $"Confirm: cancel the {AddOnWords}" : $"Cancel the {AddOnWords}  (gives back what's stocked and half of what's built)";
            return Confirming ? "Confirm: take the whole site down" : "Take the whole site down  (gives back what's stocked and half of what's built)";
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
        if (BuiltShutters && !WoodManager.HammerEquipped)
        {
            bool closed = !State.closed;
            WoodManager.Instance.SetShutterClosed(Site, pieceId, closed);
            if (TryGetComponent(out ShutterView swing))
                swing.Swing(closed);
            return;
        }
        if (!WoodManager.HammerEquipped)
            return;
        if (!Confirming)
        {
            confirmUntil = Time.unscaledTime + ConfirmSeconds;
            ToolStatus.Flash(BuiltAddOn ? $"Take down the {AddOnWords}? Use E on it again within 5 seconds to confirm."
                : AddOnGhost ? $"Cancel the {AddOnWords}? Use E on it again within 5 seconds to confirm." : "Take the whole site down? Use E on it again within 5 seconds to confirm.", ConfirmSeconds);
            return;
        }
        confirmUntil = 0f;
        if (BuiltAddOn)
        {
            ToolStatus.Flash(WoodManager.Instance.TakeDownAddOn(Site, Piece.addOn, site.transform), 6f);
            return;
        }
        if (AddOnGhost)
        {
            ToolStatus.Flash(Piece.addOn == FireplaceRules.AddOn ? WoodManager.Instance.CancelFireplace(Site) : WoodManager.Instance.CancelAddOn(Site, Piece.addOn), 6f);
            return;
        }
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
