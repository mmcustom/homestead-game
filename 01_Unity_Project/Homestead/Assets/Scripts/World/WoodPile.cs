using System.Collections.Generic;
using UnityEngine;

// A pile or container in the World (WoodManager owns the state): what a felled tree left at its base, or storage the
// player built — Wood_Gathering_System.md's Wood Pile and Rock Pile, Primitive_Storage_System.md's Water Barrel, Food
// Cache, Storage Bin and Tool Rack. Looking at it shows what's in it. Perishable food keeps the day it was acquired
// while stored. With the Axe, swinging at a wood pile splits its Logs (then its Branches) into Firewood where they lie
// (AxeTool). Drawn from simple shapes; built storage shows its frame even when empty.
//
// A felled tree's pile and a Small Cabin's staged CabinSite are quick, incidental piles visited often while gathering:
// E takes everything that fits in one go, lightest first (Logs last), and R stores everything the pile accepts in one
// go — pouring water into the barrel from the Bucket aside, unchanged, bulk, same as always. Every deliberate,
// player-built storage kind (Wood Pile, Rock Pile, Water Barrel, Food Cache, Storage Bin, Tool Rack) instead opens
// StorageTransferScreen on E and on R (Primitive_Storage_System.md's Two-Way Transfer Screen, 2026-10-04 — the take
// side shipped 2026-10-02, the store side the day Mike's playtest showed he wanted it selectable too): the player's
// pack on the left, the structure on the right, click moves one and Shift-click the stack. The old bulk behaviors stay
// there as shortcut buttons — Store All Eligible, Take Everything, and the Water Barrel's "fill from the best quality".
public class WoodPile : MonoBehaviour, IInteractable, ISecondaryInteractable
{
    WoodPileState state;
    Material bark;
    readonly List<GameObject> pieces = new List<GameObject>();
    BoxCollider box;

    public WoodPileState State => state;

    public void Bind(WoodPileState pileState, Material barkMaterial)
    {
        state = pileState;
        bark = barkMaterial;
        box = gameObject.AddComponent<BoxCollider>();
        Rebuild();
    }

    string Name => WoodManager.PileName(state.kind);
    bool IsBarrel => state.IsWaterBarrel;
    static InventoryManager Inventory => InventoryManager.Instance;

    // The deliberate, player-built storage kinds — everything except a felled tree's incidental pile and a Small
    // Cabin's staged CabinSite — get the per-item transfer screen on E instead of an instant take-all.
    // The list itself lives in WoodManager.IsStore (2026-12-23), shared with the Inventory screen's Stored view and the Trading Post board.
    bool UsesTransferScreen => WoodManager.IsStore(state.kind);

    // A set-up Table or End Table (2026-12-18): a small store of a few things, drawn as the table with what it holds on top.
    bool IsTable => state != null && (state.kind == PileKind.Table || state.kind == PileKind.EndTable);
    string TableItem => WoodManager.SetUpItemOf(state.kind);

    // The Wall Tool Rack (2026-12-23, WallRackRules): a set-up store like the Table, drawn by WallRackView; R hangs what you carry on it.
    bool IsRack => state != null && state.kind == PileKind.WallToolRack;
    bool IsSetUpStore => IsTable || IsRack;

    // A felled tree's pile (and anything dropped as one) opens the take-only screen on E: the player picks what to take and the rest stays
    // (Mike, 2026-10-24). A Small Cabin's CabinSite keeps its instant E.
    public bool UsesTakeScreen => state != null && state.kind == PileKind.Felled;

    // --- Taking (E) ---

    public string InteractionPrompt
    {
        get
        {
            if (state == null)
                return "";
            if (IsSetUpStore && WoodManager.HammerEquipped)
                return state.IsEmpty ? $"Pick up the {Name}" : $"Pick up the {Name} and what is on it";
            if (IsCellar && !PlayerInside())
                return RootCellarRules.OutsidePrompt;
            if (IsBarn && !PlayerInside())
                return BarnRules.OutsidePrompt;
            if (IsRack)
                return "Open the " + WallRackRules.Prompt(state.Total);
            if (IsBarn)
                return $"Open the barn's shelves  ({Describe(state)}; {BarnRules.KgText(BarnSize, CartLoadKg(state))})";
            if (IsCellar)
                return $"Open the Root Cellar's shelves  ({Describe(state)}; {RootCellarRules.KgText(CartLoadKg(state))})";
            if (IsSaltBarrel)
                return $"Open {Name}  ({Describe(state)}; {SaltBarrelRules.KgText(CartLoadKg(state))})";
            if (UsesTransferScreen)
                return IsCart ? $"Open {Name}  ({Describe(state)}; {CartRules.KgText(CartLoadKg(state))})" : $"Open {Name}  ({Describe(state)})";
            // A Dirt Heap: E takes everything that fits, lightest first, so the Stone before the Dirt (terrain digging).
            if (IsEarthHeap && !state.IsEmpty)
                return AnythingFits() ? DirtRules.TakeOrder(state.Count(WoodManager.StoneId), state.Count(DirtRules.DirtId)) : $"{Name}  ({Describe(state)}) — no room to carry more";
            if (state.IsEmpty)
                return IsCabinSite ? WithSiteNeeds($"Remove {Name}  (empty — {(WoodManager.HammerEquipped ? "nothing to take back" : "equip the Hammer to take it down")})")
                                   : $"{Name}  (empty)";
            string contents = Describe(state);
            string verb = state.kind == PileKind.CabinSite ? "Take Materials" : UsesTakeScreen ? "Choose what to take" : "Take Wood";
            if (IsCabinSite && WellsAndOuthouses.MaterialsLocked(state))
                return WithSiteNeeds($"{Name}  ({contents})"); // the Hammer has begun: nothing can be taken back
            return WithSiteNeeds(AnythingFits() ? $"{verb}  ({contents})" : $"{Name}  ({contents}) — no room to carry more");
        }
    }

    // A Small Cabin site's look prompt gets a second line with every material still short, quantity first, or the next
    // step once it is complete (Mike's playtest, 2026-10-09: he could not tell what a partly stocked site was missing).
    string WithSiteNeeds(string prompt)
    {
        WoodManager wood = WoodManager.Instance;
        if (!IsCabinSite || wood == null)
            return prompt;
        string needs = wood.SiteNeedsDetail(state);
        // Fully stocked: the Hammer finishes it (hold click, AxeTool.UpdateHammering); once begun the materials are built in.
        string percent = $"{state.buildProgress * 100f:0}%";
        string done = (WoodManager.HammerEquipped ? $"Hold click with the Hammer to build ({percent})" : $"Fully stocked - equip the Hammer to build ({percent})") +
                      (WellsAndOuthouses.MaterialsLocked(state) ? "\nThe materials are built in - E no longer takes them back" : "");
        return prompt + "\n" + (needs != null ? $"Still needs:\n{needs}" : done);
    }

    // Always true so the contents show when looked at.
    public bool CanInteract(PlayerController player) => state != null && Inventory != null;

    public void Interact(PlayerController player)
    {
        if (state == null || Inventory == null)
            return;

        // A table is picked up whole with the Hammer, with everything on it (WoodManager.PickUpSetUp).
        if (IsSetUpStore && WoodManager.HammerEquipped)
        {
            if (WoodManager.Instance != null)
                ToolStatus.Flash(WoodManager.Instance.PickUpSetUp(state, transform), 4f);
            return;
        }

        // The Root Cellar's shelves are reached from inside (Mike, 2026-11-23: "Walk inside").
        if (IsCellar && !PlayerInside())
        {
            ToolStatus.Flash(RootCellarRules.OutsidePrompt, 3f);
            return;
        }
        if (IsBarn && !PlayerInside())
        {
            ToolStatus.Flash(BarnRules.OutsidePrompt, 3f);
            return;
        }
        // Opens even when empty now — there may be something to put in.
        if (UsesTransferScreen)
        {
            OpenScreen();
            return;
        }

        // An empty site has nothing to take, so E takes the site itself down (a stocked one is emptied first, then this).
        if (state.IsEmpty)
        {
            if (IsCabinSite)
                ToolStatus.Flash(RemoveStructure());
            return;
        }

        if (IsCabinSite && WellsAndOuthouses.MaterialsLocked(state))
        {
            ToolStatus.Flash("The materials are built in now - keep hammering to finish it.", 3f);
            return;
        }

        if (UsesTakeScreen)
        {
            OpenScreen();
            return;
        }

        int taken = TakeAll();
        if (taken == 0)
        {
            ToolStatus.Flash("Too heavy — no room to carry any of it");
            return;
        }
        if (!state.IsEmpty)
            ToolStatus.Flash($"Left behind: {Describe(state)}");
        if (WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(state);
    }

    // Everything that fits, lightest first, each batch keeping its day.
    int TakeAll()
    {
        var ids = new List<string>();
        foreach (WoodStack stack in state.contents)
            if (!ids.Contains(stack.itemId))
                ids.Add(stack.itemId);
        ids.Sort((a, b) => WeightOf(a).CompareTo(WeightOf(b)));

        int taken = 0;
        foreach (string itemId in ids)
            taken += TakeInto(itemId, state.Count(itemId));
        return taken;
    }

    // --- StorageTransferScreen's per-item take, and its two "old behavior" shortcut buttons ---

    // One unit of a kind stored, or (all) the whole stack — StorageTransferScreen's Take/Shift-click. The barrel
    // draws against Bucket/Canteen room instead of carry weight, same rule DrawWater always used.
    public int TakeOne(string itemId, bool all) => Take(itemId, all ? int.MaxValue : 1);

    // Up to count of a kind stored (the stepper's amount), oldest batch first; the barrel's litres draw against Bucket and Canteen room.
    // Takes what fits when the pack or the containers can't hold all of it, and returns how many came out.
    public int Take(string itemId, int count)
    {
        if (state == null || Inventory == null || count <= 0)
            return 0;
        int available = IsBarrel ? Mathf.Min(BucketRoom(), state.Count(itemId)) : state.Count(itemId);
        int want = Mathf.Min(count, available);
        int taken = TakeInto(itemId, want);
        if (taken > 0 && WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(state);
        return taken;
    }

    // The most Take(itemId, ...) could take right now: what is stored, held to the carry weight (a barrel: to Bucket and Canteen room).
    // 0 when nothing can come out.
    public int MaxTake(string itemId)
    {
        if (state == null || Inventory == null)
            return 0;
        ItemDefinition item = ItemDatabase.Get(itemId);
        if (item == null)
            return 0;
        int available = IsBarrel ? Mathf.Min(BucketRoom(), state.Count(itemId)) : state.Count(itemId);
        return Mathf.Max(0, Mathf.Min(available, Inventory.Player.SpaceFor(item)));
    }

    // Whether TakeOne(itemId, ...) could take anything right now, and why not if not.
    public bool CanTakeOne(string itemId, out string reason)
    {
        reason = "";
        if (state == null || Inventory == null)
            return false;
        if (IsBarrel)
        {
            if (BucketRoom() > 0)
                return true;
            reason = WaterQualities.Capacity(Inventory.Player) > 0 ? "water containers full" : "needs a Bucket or Canteen";
            return false;
        }
        ItemDefinition item = ItemDatabase.Get(itemId);
        if (item != null && Inventory.Player.SpaceFor(item) > 0)
            return true;
        reason = "too heavy to carry more";
        return false;
    }

    // --- The felled tree pile's take screen: all or nothing ---

    // Moves up to count of an item (the stepper's amount, or the whole stack) into the pack, but only if every one of them fits under the
    // carry limit; otherwise nothing moves and message says why (CarryRules). Returns how many were taken (0 or the whole choice).
    public int TakeWhole(string itemId, int count, out string message)
    {
        message = "";
        ItemDefinition item = ItemDatabase.Get(itemId);
        int want = Mathf.Min(count, state != null ? state.Count(itemId) : 0);
        if (item == null || Inventory == null || want <= 0)
        {
            message = "Nothing to take.";
            return 0;
        }

        float add = item.WeightKg * want;
        if (!CarryRules.Fits(Inventory.Player.FreeWeightKg, add) || Inventory.Player.SpaceFor(item) < want)
        {
            message = CarryRules.Refusal($"{want} {item.DisplayName}", Inventory.Player.FreeWeightKg, add, Inventory.MaxCarryWeightKg);
            return 0;
        }

        int taken = TakeInto(itemId, want);
        if (taken > 0 && WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(state); // an emptied felled pile goes away here
        message = $"Took {taken} {item.DisplayName}.";
        return taken;
    }

    // Everything in the pile, or nothing: the whole load has to fit at once.
    public bool TakeEverythingWhole(out string message)
    {
        message = "";
        if (state == null || Inventory == null || state.IsEmpty)
        {
            message = "Nothing to take.";
            return false;
        }

        float add = 0f;
        foreach (WoodStack stack in state.contents)
        {
            ItemDefinition item = ItemDatabase.Get(stack.itemId);
            if (item != null)
                add += item.WeightKg * stack.count;
        }
        if (!CarryRules.Fits(Inventory.Player.FreeWeightKg, add))
        {
            message = CarryRules.Refusal("everything in the pile", Inventory.Player.FreeWeightKg, add, Inventory.MaxCarryWeightKg);
            return false;
        }

        var ids = new List<string>();
        foreach (WoodStack stack in state.contents)
            if (!ids.Contains(stack.itemId))
                ids.Add(stack.itemId);
        ids.Sort((a, b) => WeightOf(a).CompareTo(WeightOf(b)));
        foreach (string itemId in ids)
            TakeInto(itemId, state.Count(itemId));

        message = state.IsEmpty ? "Took everything." : $"Took what could be taken. Left in the pile: {Describe(state)}";
        if (WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(state);
        return true;
    }

    // The old one-press "take everything"/"fill from the best quality" — now a shortcut inside the transfer screen.
    public string TakeAllToStatus()
    {
        int taken = TakeAll();
        if (taken > 0 && WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(state);
        return taken == 0 ? "Too heavy — no room to carry any of it."
             : state.IsEmpty ? "Took everything."
             : $"Took what fit. Left behind: {Describe(state)}";
    }

    public string DrawWaterToStatus()
    {
        int drawn = DrawWater();
        if (drawn > 0 && WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(state);
        return drawn > 0 ? $"Filled your Bucket with {drawn} L."
             : WaterQualities.Capacity(Inventory.Player) > 0 ? "Your water containers are full." : "Needs a Bucket or Canteen to carry water.";
    }

    int TakeInto(string itemId, int count)
    {
        ItemDefinition item = ItemDatabase.Get(itemId);
        if (item == null)
            return 0;
        int fits = Mathf.Min(count, Inventory.Player.SpaceFor(item));
        int added = 0;
        foreach (WoodStack batch in state.Take(itemId, fits))
            added += !item.TracksBatchDay ? Inventory.AddToPlayer(itemId, batch.count)
                   : Inventory.AddToPlayer(itemId, batch.count, item.IsPerishable ? FromPile(batch.day) : batch.day);
        return added;
    }

    // The Water Barrel fills the carried Buckets: purified water first, then the best raw water.
    int DrawWater()
    {
        int room = BucketRoom();
        if (room <= 0)
            return 0;
        int drawn = 0;
        string[] order = { Cooking.PurifiedWaterId, "water_excellent", "water_good", "water_questionable", "water_unsafe" };
        foreach (string itemId in order)
        {
            if (room <= 0)
                break;
            int n = TakeInto(itemId, Mathf.Min(room, state.Count(itemId)));
            room -= n;
            drawn += n;
        }
        if (drawn > 0)
            ToolStatus.Flash($"Filled your Bucket with {drawn} L");
        return drawn;
    }

    // Litres the player's Buckets and Canteens can still take.
    static int BucketRoom()
    {
        if (Inventory == null)
            return 0;
        return Mathf.Max(0, WaterQualities.Capacity(Inventory.Player) - WaterQualities.LitresCarried(Inventory.Player));
    }

    static float WeightOf(string itemId) => ItemDatabase.Get(itemId)?.WeightKg ?? 0f;

    // --- Storing (R) ---

    public string SecondaryPrompt
    {
        get
        {
            if (state == null)
                return "";
            int carried = CarriedStorable(out string what);
            // A Small Cabin site within 50 m of a Pole Barn is topped up from it after the pack (B1b).
            string barnWhat = "";
            int fromBarn = IsCabinSite ? CabinBarnLoadable(out barnWhat) : 0;
            if (fromBarn > 0)
                return carried > 0 ? BarnRules.StorePrompt(what) : BarnRules.LoadPrompt(barnWhat);
            // R stores what the site still takes; with nothing to store it takes the site down, like the Lean-To's
            // pack-up — the one key left over on the site, since E takes materials back.
            if (carried <= 0 && IsCabinSite && WellsAndOuthouses.MaterialsLocked(state))
                return "";
            if (IsRack)
                return carried <= 0 ? "" : WallRackRules.Room(state.Total) <= 0 ? WallRackRules.Full
                     : OnlyCarryingCharger() ? WallRackRules.ChargerFitPrompt : WallRackRules.HangPrompt(Mathf.Min(carried, WallRackRules.Room(state.Total)));
            if (carried <= 0)
                return IsCabinSite ? (WoodManager.HammerEquipped ? "Remove Site  (everything stocked comes back to you)"
                                                                 : "Remove Site  (equip the Hammer to take it down)") : "";
            if (IsBarrel)
            {
                int room = WoodManager.Instance != null ? WoodManager.Instance.CapacityOf(state.kind) - state.Total : 0;
                return room > 0 ? $"Pour In Water  ({Mathf.Min(room, carried)} L)" : "";
            }
            return UsesTransferScreen ? $"Store Items  ({what})" : $"Store {what}";
        }
    }

    public void SecondaryInteract(PlayerController player)
    {
        if (state == null || Inventory == null)
            return;

        // The built storage kinds open the transfer screen on R as well as E (Primitive_Storage_System.md's Two-Way
        // Transfer Screen, 2026-10-04); "Store All Eligible" in there is the old one-press bulk store. The Wall Tool Rack's R hangs things straight on.
        if (IsRack)
        {
            HangOnRack();
            return;
        }
        if (UsesTransferScreen)
        {
            OpenScreen();
            return;
        }

        // A CabinSite with nothing left to store takes itself down (see SecondaryPrompt).
        if (IsCabinSite && CarriedStorable(out _) <= 0 && CabinBarnLoadable(out _) <= 0)
        {
            ToolStatus.Flash(RemoveStructure());
            return;
        }

        // A felled tree's pile and a CabinSite keep the quick bulk store.
        bool wasComplete = IsCabinSite && WoodManager.Instance != null && WoodManager.Instance.SiteNeeds(state) == null;
        int stored = StoreEligible();
        if (IsCabinSite)
            stored += TopUpCabinFromBarns(); // then the rest from a Pole Barn within 50 m (B1b)
        if (stored <= 0)
        {
            // Nothing carried is still wanted: say how far along the site is, so the cap is not a silent refusal.
            if (IsCabinSite && WoodManager.Instance != null)
                ToolStatus.Flash($"Nothing more to add — {WoodManager.Instance.SiteNeedsDetail(state, "; ") ?? WoodManager.Instance.SiteProgress(state)}", 4f);
            return;
        }
        ToolStatus.Flash(IsBarrel ? $"Poured in {stored} L — the barrel holds {state.Total} L"
                         : IsCabinSite && WoodManager.Instance != null ? $"Stored — {WoodManager.Instance.SiteNeedsDetail(state, "; ") ?? WoodManager.Instance.SiteProgress(state)}"
                         : $"Stored — it now holds {Describe(state)}");
        if (WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(state);
        // The deposit that supplied the last missing material: a big notice, so the next step isn't missed.
        if (IsCabinSite && !wasComplete && WoodManager.Instance != null && WoodManager.Instance.SiteNeeds(state) == null)
            ToolStatus.Banner("Small Cabin site fully stocked - equip the Hammer and hold click on it to build it", 10f);
    }

    // R at the Wall Tool Rack: everything it holds that you carry goes on, up to its room, except the tool in your hand; a Battery Charger goes on its shelf.
    void HangOnRack()
    {
        if (CarriedStorable(out _) <= 0)
            return;
        if (WallRackRules.Room(state.Total) <= 0)
        {
            ToolStatus.Flash(WallRackRules.Full, 3f);
            return;
        }
        bool charger = Inventory.Player.Count(CordlessRules.ChargerId) > 0 && state.Count(CordlessRules.ChargerId) <= 0;
        int stored = StoreEligible();
        if (stored <= 0)
            return;
        if (WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(state);
        ToolStatus.Flash(charger && state.Count(CordlessRules.ChargerId) > 0 ? WallRackRules.ChargerFitted : WallRackRules.Hung(stored), 3f);
    }

    bool OnlyCarryingCharger()
    {
        foreach (ItemStack stack in Inventory.Player.Stacks)
            if (state.Accepts(stack.itemId) && stack.itemId != CordlessRules.ChargerId && (Inventory.EquippedTool == null || Inventory.EquippedTool.Id != stack.itemId))
                return false;
        return true;
    }

    void OpenScreen()
    {
        GameScreens screens = FindAnyObjectByType<GameScreens>();
        if (screens != null)
            screens.OpenStorage(this);
    }

    // --- Dismantling (Building_Housing_System.md, Tools: Hammer) ---
    //
    // The Hammer's Dismantle (specified 2026-10-03, built 2026-10-04) for the structures this component draws:
    //   A storage pile (Wood Pile, Rock Pile, Water Barrel, Food Cache, Storage Bin, Tool Rack) — Hammer equipped, and
    //     only when it's empty, so nothing silently disappears with it. Gives back half its building materials,
    //     rounded down, the Lean-To's precedent. Taken down from the transfer screen's button.
    //   A Small Cabin site — free to place and needs no tool, so none to take it down (Mike placed two by accident,
    //     2026-10-04). Everything stocked in it comes back in full, since it was only stored, never used up. E on an
    //     empty site, or R with nothing to store, takes it down.
    // Whatever the pack can't carry is left on the ground as pickup piles, never lost (StructureRefund). A finished
    // Small Cabin is WoodManager.DismantleCabin's; a felled tree's pile goes away by itself once emptied.

    bool IsCabinSite => state.kind == PileKind.CabinSite;

    // Whether this can be dismantled right now, and why not if not.
    public bool CanRemove(out string reason)
    {
        reason = "";
        if (state == null || Inventory == null)
            return false;
        if (IsSetUpStore)
        {
            // Not the stores' take-down (half the materials back): a table is picked up whole, with E and the Hammer.
            reason = "pick it up with the Hammer (E)";
            return false;
        }
        if (IsCabinSite)
        {
            // Placing a site and delivering to it are free; taking the site itself down is the Hammer's (Mike's rule), and not once
            // the Hammer has begun building it.
            if (WellsAndOuthouses.MaterialsLocked(state))
            {
                reason = "the Hammer has begun building it";
                return false;
            }
            if (!WoodManager.HammerEquipped)
            {
                reason = "equip the Hammer";
                return false;
            }
            return true;
        }
        if (!UsesTransferScreen)
        {
            reason = "can't be taken down";
            return false;
        }
        if (!WoodManager.HammerEquipped)
        {
            reason = "equip the Hammer";
            return false;
        }
        // Every other storage pile must be empty first so nothing silently disappears with it. A Hand Cart is the exception (Mike, 2026-10-30): its
        // load comes back to the pack, and what the pack cannot carry is left on the ground as pickup piles (StructureRefund), never lost.
        if (!state.IsEmpty && !IsCart)
        {
            reason = "empty it first";
            return false;
        }
        return true;
    }

    // Dismantles it for good and says what came back. The pack gets what fits; the rest is left as pickup piles where
    // the structure stood.
    public string RemoveStructure()
    {
        if (!CanRemove(out string reason))
            return $"Can't take the {Name} down — {reason}.";

        WoodManager wood = WoodManager.Instance;
        if (wood == null)
            return "Not available here.";

        var refund = new StructureRefund(transform.position, transform);

        // Everything stocked, each batch keeping its day.
        var ids = new List<string>();
        foreach (WoodStack stack in state.contents)
            if (!ids.Contains(stack.itemId))
                ids.Add(stack.itemId);
        foreach (string itemId in ids)
            foreach (WoodStack batch in state.Take(itemId, state.Count(itemId)))
                refund.Return(itemId, batch.count, ItemDatabase.Get(itemId)?.IsPerishable == true ? FromPile(batch.day) : batch.day);

        // Half the building materials of a storage pile (a site is free to place, so there's nothing to give back).
        if (!IsCabinSite)
            foreach (WoodStack cost in wood.CostOf(state.kind))
                refund.Return(cost.itemId, cost.count / 2);

        string name = Name;
        wood.RemovePile(state);
        return refund.Describe(name);
    }

    // --- Storing: the transfer screen's per-item store (the mirror of TakeOne), and the bulk store behind R ---

    // Litres the barrel can still take; unlimited for anything else.
    // The Drying Rack holds DryingRules.Capacity fresh pieces at once (dried food waiting to be taken does not count).
    int StorageRoom => IsBarrel && WoodManager.Instance != null ? Mathf.Max(0, WoodManager.Instance.CapacityOf(state.kind) - state.Total)
                     : state.kind == PileKind.DryingRack ? Mathf.Max(0, DryingRules.Capacity - SpoilageManager.DryingCount(state))
                     : IsRack ? WallRackRules.Room(state.Total) : int.MaxValue;

    // A Hand Cart (Vehicles_and_Hauling.md, Phase 1) is held to CartRules.CapacityKg by weight, so what fits depends on the item:
    // the whole units of it that still fit under the 100 kg (12 Logs, 20 Stone, 28 Clay, 66 Firewood in an empty cart). Anything else: StorageRoom.
    bool IsCart => state != null && state.kind == PileKind.HandCart;
    bool IsCellar => state != null && state.kind == PileKind.RootCellar;
    bool IsBarn => state != null && WoodManager.IsBarn(state.kind);   // the Pole Barn (B1a): a walk-in store, held to BarnRules.CapacityKg by weight
    BarnRules.Size BarnSize => WoodManager.BarnSizeOf(state.kind);
    bool IsSaltBarrel => state != null && state.kind == PileKind.SaltBarrel;

    int RoomFor(string itemId)
    {
        if (IsTable)
            return Mathf.Max(0, FurnitureRules.TableSlots(TableItem) - state.Total);
        if (IsRack)
            return WallRackRules.Room(state.Total);
        if (IsBarn)
        {
            ItemDefinition goods = ItemDatabase.Get(itemId);
            return BarnRules.UnitsThatFit(BarnSize, CartLoadKg(state), goods != null ? goods.WeightKg : 0f);
        }
        if (IsCellar)
        {
            ItemDefinition food = ItemDatabase.Get(itemId);
            return RootCellarRules.UnitsThatFit(CartLoadKg(state), food != null ? food.WeightKg : 0f);
        }
        if (IsSaltBarrel)
        {
            ItemDefinition goods = ItemDatabase.Get(itemId);
            return SaltBarrelRules.UnitsThatFit(CartLoadKg(state), goods != null ? goods.WeightKg : 0f);
        }
        if (!IsCart)
            return StorageRoom;
        ItemDefinition item = ItemDatabase.Get(itemId);
        return CartRules.UnitsThatFit(CartLoadKg(state), item != null ? item.WeightKg : 0f);
    }

    // The weight of everything stored, from the item assets (ItemDefinition.WeightKg); an unknown item weighs nothing.
    public static float CartLoadKg(WoodPileState pile)
    {
        float kg = 0f;
        foreach (WoodStack stack in pile.contents)
        {
            ItemDefinition item = ItemDatabase.Get(stack.itemId);
            if (item != null)
                kg += item.WeightKg * stack.count;
        }
        return kg;
    }

    // Whether StoreOne(itemId, ...) could store anything right now, and why not if not.
    public bool CanStoreOne(string itemId, out string reason)
    {
        reason = "";
        if (state == null || Inventory == null)
            return false;
        if (!state.Accepts(itemId))
        {
            reason = IsCart ? CartRules.DoesntHold(ItemDatabase.Get(itemId)?.DisplayName ?? itemId) : $"the {Name} doesn't hold that";
            return false;
        }
        if (Inventory.EquippedTool != null && Inventory.EquippedTool.Id == itemId)
        {
            reason = "equipped — put it away first";
            return false;
        }
        if (Inventory.Player.Count(itemId) <= 0)
        {
            reason = "none carried";
            return false;
        }
        if (RoomFor(itemId) <= 0)
        {
            reason = IsCart ? CartRules.NoRoomReason(CartLoadKg(state)) : IsBarn ? $"the barn is full ({BarnRules.KgText(BarnSize, CartLoadKg(state))})" : IsCellar ? $"the cellar is full ({RootCellarRules.KgText(CartLoadKg(state))})"
                   : IsSaltBarrel ? SaltBarrelRules.FullReason(CartLoadKg(state)) : "the barrel is full";
            return false;
        }
        return true;
    }

    // One unit of an item from the pack, or (all) the whole stack, into this pile — StorageTransferScreen's
    // Store/Shift-click. Returns how many went in.
    public int StoreOne(string itemId, bool all) => Store(itemId, all ? int.MaxValue : 1);

    // Up to count of an item from the pack into this pile (the stepper's amount), held to what is carried and the barrel's room.
    // Returns how many went in.
    public int Store(string itemId, int count)
    {
        if (count <= 0 || !CanStoreOne(itemId, out _))
            return 0;
        int want = Mathf.Min(Mathf.Min(count, Inventory.Player.Count(itemId)), RoomFor(itemId));
        int stored = StoreInto(itemId, want, IsBarrel);
        if (stored > 0 && WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(state);
        return stored;
    }

    // The most Store(itemId, ...) could store right now: what is carried, held to the barrel's room. 0 when nothing can go in.
    public int MaxStore(string itemId)
    {
        if (!CanStoreOne(itemId, out _))
            return 0;
        return Mathf.Max(0, Mathf.Min(Inventory.Player.Count(itemId), RoomFor(itemId)));
    }

    // Whether Store All Eligible would move anything.
    public bool AnythingToStore()
    {
        foreach (ItemStack stack in Inventory.Player.Stacks)
            if (CanStoreOne(stack.itemId, out _))
                return true;
        return false;
    }

    // The old one-press bulk store — everything carried that this takes, minus the equipped Tool — now a shortcut inside
    // the transfer screen.
    public string StoreAllToStatus()
    {
        int stored = StoreEligible();
        if (stored > 0 && WoodManager.Instance != null)
            WoodManager.Instance.NotifyChanged(state);
        if (stored <= 0)
            return IsBarrel && StorageRoom <= 0 ? "The barrel is full." : IsCart && CarriedStorable(out _) > 0 ? "No room: " + CartRules.NoRoomReason(CartLoadKg(state)) + "." : "Nothing you're carrying fits in here.";
        return IsBarrel ? $"Poured in {stored} L — the barrel holds {state.Total} L." : $"Stored {stored}.";
    }

    // Stores every kind of item carried that this pile accepts, up to its limits. Returns how many went in.
    int StoreEligible()
    {
        // The barrel's litres are one shared budget across every water type; a CabinSite's cap is per material
        // instead (each stops accepting more once it's got what Small Cabin needs — see WoodPileState.Accepts), so it
        // doesn't share a running total the way the barrel's room does.
        bool isCabinSite = state.kind == PileKind.CabinSite;
        int room = StorageRoom;
        int stored = 0;
        var ids = new List<string>();
        foreach (ItemStack stack in Inventory.Player.Stacks)
            if (state.Accepts(stack.itemId) && !ids.Contains(stack.itemId))
                ids.Add(stack.itemId);

        bool first = true;
        foreach (string itemId in ids)
        {
            if (room <= 0)
                break;
            if (Inventory.EquippedTool != null && Inventory.EquippedTool.Id == itemId)
                continue;

            int cap = isCabinSite && WoodManager.Instance != null
                ? Mathf.Max(0, WoodManager.Instance.CabinRequired(itemId) - state.Count(itemId))
                : room;
            if (IsCart)
                cap = Mathf.Min(cap, RoomFor(itemId)); // by weight, item by item: each store changes the room the next one has
            if (cap <= 0)
                continue;

            int removed = StoreInto(itemId, Mathf.Min(cap, Inventory.Player.Count(itemId)), IsBarrel && first);
            first = false;
            stored += removed;
            if (!isCabinSite)
                room -= removed;
        }
        return stored;
    }

    // Slice B1b: what the Pole Barns within 50 m of a Small Cabin site could add, after what the player carries.
    int CabinBarnLoadable(out string what)
    {
        what = "";
        WoodManager wood = WoodManager.Instance;
        if (wood == null || Inventory == null || WellsAndOuthouses.MaterialsLocked(state))
            return 0;
        int total = 0;
        var parts = new List<string>();
        foreach (WoodStack cost in wood.CostOf(PileKind.Cabin))
        {
            int missing = cost.count - state.Count(cost.itemId) - Inventory.Player.Count(cost.itemId);
            int n = Mathf.Min(missing, wood.BarnStock(state.position, cost.itemId));
            if (n <= 0)
                continue;
            total += n;
            parts.Add($"{n} {ItemDatabase.Get(cost.itemId)?.DisplayName ?? cost.itemId}");
        }
        what = Shorten(parts);
        return total;
    }

    int TopUpCabinFromBarns()
    {
        WoodManager wood = WoodManager.Instance;
        if (wood == null || WellsAndOuthouses.MaterialsLocked(state))
            return 0;
        int stored = 0;
        foreach (WoodStack cost in wood.CostOf(PileKind.Cabin))
        {
            int n = cost.count - state.Count(cost.itemId);
            if (n <= 0)
                continue;
            foreach (WoodStack batch in wood.TakeFromBarns(state.position, cost.itemId, n))
            {
                state.Add(cost.itemId, batch.count, WoodManager.IsWood(cost.itemId) ? batch.day : 0);
                stored += batch.count;
            }
        }
        return stored;
    }

    // Moves up to want of an item from the pack into the pile, each batch keeping the day it was acquired. Storing
    // isn't dropping: pour plays one pour (the barrel), otherwise it stays quiet. Returns how many moved.
    int StoreInto(string itemId, int want, bool pour)
    {
        if (want <= 0)
            return 0;

        // Note each batch's day before it leaves the inventory, oldest first as Remove takes them.
        var batches = new List<ItemStack>();
        foreach (ItemStack stack in Inventory.Player.Stacks)
            if (stack.itemId == itemId)
                batches.Add(new ItemStack { itemId = itemId, quantity = stack.quantity, acquiredDay = stack.acquiredDay });
        batches.Sort((a, b) => a.acquiredDay.CompareTo(b.acquiredDay));

        ItemDefinition item = ItemDatabase.Get(itemId);
        if (AudioManager.Instance != null)
        {
            if (pour)
                AudioManager.Instance.PlayOnConsume(SoundCue.Pour);
            else
                AudioManager.Instance.SilenceNextRemoval();
        }

        int removed = Inventory.RemoveFromPlayer(itemId, want);
        int left = removed;
        foreach (ItemStack batch in batches)
        {
            if (left <= 0)
                break;
            int n = Mathf.Min(left, batch.quantity);
            int day = item == null || !item.TracksBatchDay ? 0 : item.IsPerishable ? ToPile(batch.acquiredDay) : batch.acquiredDay;
            state.Add(itemId, n, day);
            left -= n;
        }
        return removed;
    }

    // Food keeps its freshness stamp on the clock of where it is (SpoilageManager): the Food Cache has its own, slower one.
    // A pile's day 0 means "no stamp" (food stored before batch days existed): it comes out as fresh today.
    int FromPile(int day) => day > 0 ? SpoilageManager.Convert(day, SpoilageManager.ClockOf(state.kind), FreshClock.Outdoor) : SpoilageManager.FreshStamp();
    int ToPile(int stamp) => SpoilageManager.Convert(stamp, FreshClock.Outdoor, SpoilageManager.ClockOf(state.kind));

    // How many storable items the player carries (not the equipped tool), and a short description.
    int CarriedStorable(out string what)
    {
        what = "";
        if (Inventory == null)
            return 0;
        var counts = new Dictionary<string, int>();
        foreach (ItemStack stack in Inventory.Player.Stacks)
        {
            if (!state.Accepts(stack.itemId) || (Inventory.EquippedTool != null && Inventory.EquippedTool.Id == stack.itemId))
                continue;
            counts[stack.itemId] = (counts.TryGetValue(stack.itemId, out int n) ? n : 0) + stack.quantity;
        }
        int total = 0;
        var parts = new List<string>();
        foreach (KeyValuePair<string, int> pair in counts)
        {
            total += pair.Value;
            parts.Add($"{pair.Value} {ItemDatabase.Get(pair.Key)?.DisplayName ?? pair.Key}");
        }
        what = Shorten(parts);
        return total;
    }

    bool AnythingFits()
    {
        foreach (WoodStack stack in state.contents)
        {
            ItemDefinition item = ItemDatabase.Get(stack.itemId);
            if (item != null && Inventory.Player.SpaceFor(item) > 0)
                return true;
        }
        return false;
    }

    // e.g. "2 Logs, 4 Branches, 5 Sticks" — water as litres, and long lists cut short.
    public static string Describe(WoodPileState pile)
    {
        if (pile.IsWaterBarrel)
            return pile.IsEmpty ? "empty" : $"{pile.Total} L of water";

        var parts = new List<string>();
        foreach (KeyValuePair<string, int> pair in Contents(pile))
            parts.Add($"{pair.Value} {ItemDatabase.Get(pair.Key)?.DisplayName ?? pair.Key}");
        // The Compost Bin says how its running job is getting on (SpoilageManager runs it).
        string compost = pile.kind == PileKind.CompostBin ? SpoilageManager.CompostStatus(pile) : pile.kind == PileKind.DryingRack ? SpoilageManager.DryingStatus(pile) : null;
        if (compost != null)
            return parts.Count > 0 ? $"{compost}; {Shorten(parts)}" : compost;
        return parts.Count > 0 ? Shorten(parts) : "empty";
    }

    // Each distinct kind stored, totalled across every batch, in a sensible display order (wood biggest first,
    // everything else in the order it went in) — used by Describe above and StorageTransferScreen's rows. Unlike
    // Describe, this breaks the Water Barrel out by quality too, since the screen needs to offer each one separately.
    public static List<KeyValuePair<string, int>> Contents(WoodPileState pile)
    {
        var counts = new List<KeyValuePair<string, int>>();
        foreach (WoodStack stack in pile.contents)
        {
            int i = counts.FindIndex(p => p.Key == stack.itemId);
            if (i < 0)
                counts.Add(new KeyValuePair<string, int>(stack.itemId, stack.count));
            else
                counts[i] = new KeyValuePair<string, int>(stack.itemId, counts[i].Value + stack.count);
        }
        // Wood biggest first; water best quality first (DrawWater's old priority), matching how a player would want
        // to draw it; everything else in the order it went in.
        string[] order = { WoodManager.LogsId, WoodManager.BranchesId, WoodManager.SticksId, FireManager.FirewoodId,
                            Cooking.PurifiedWaterId, "water_excellent", "water_good", "water_questionable", "water_unsafe" };
        counts.Sort((a, b) => Order(a.Key, order).CompareTo(Order(b.Key, order)));
        return counts;
    }

    static int Order(string itemId, string[] order)
    {
        int i = System.Array.IndexOf(order, itemId);
        return i < 0 ? order.Length : i;
    }

    static string Shorten(List<string> parts) =>
        parts.Count <= 4 ? string.Join(", ", parts) : string.Join(", ", parts.GetRange(0, 3)) + $" and {parts.Count - 3} more";

    // --- Looks ---

    // Wave 3 art (Art_Needed_List.md, Mike 2026-11-16): when Resources/Art/structure_<kind>.prefab (ArtSwap.StructureId) exists, it is shown and the kind's first
    // FramePieces primitives (the container: frame, barrel, box, rack, shed, shelves, cart) stop drawing. Everything drawn after them (the stored Logs, Stone,
    // water level, shelf boxes, tool pegs, the cart's load) stays the primitives it is today, in the same places. The art is made once and kept across Rebuild;
    // its own colliders are removed (the interaction box and the cart's handle collider stay the code's). Without the prefab nothing changes.
    public const string ArtPrefix = "Art/";
    public const string ArtName = "Art";

    public static int FramePieces(WoodPileState pile)
    {
        switch (pile.kind)
        {
            case PileKind.WoodStorage: return pile.IsBuilt ? 2 : 0; // the two ground poles
            case PileKind.RockStorage: return 6;                    // the ring of base stones
            case PileKind.WaterBarrel: return 1;                    // the barrel
            case PileKind.RainBarrel: return 2;                     // the barrel and its rim
            case PileKind.FoodCache: return 2;                      // the box and its lid
            case PileKind.StorageBin: return 2;                     // the bin and its dark inside
            case PileKind.FenceSupply: return 2;                    // the two bearer logs (Fence_Layout_and_Supply.md)
            case PileKind.SaltBarrel: return 4;                     // the barrel, two hoops and the lid
            case PileKind.CompostBin: return 2;                     // the slatted bin and the heap inside
            case PileKind.DryingRack: return 5;                     // two posts and three rails (the hanging food stays drawn)
            case PileKind.ToolRack: return 3;                       // the board and two feet
            case PileKind.WoodShed: return 18;                      // two skids, deck, four posts, five back and five side slats, roof
            case PileKind.Shelving: return 7;                       // two uprights, the back, four boards
            case PileKind.HandCart: return 10;                      // bed, two sides, front board, axle, two wheels, two handles, rest leg
            case PileKind.RootCellar: return CellarArtPieces;       // the timber front only: the mound and ring follow the ground and stay (Mike, 2026-12-24)
            default: return 0;
        }
    }

    void UseArt()
    {
        if (state == null)
            return;
        int frame = FramePieces(state);
        if (frame == 0)
            return;
        if (transform.Find(ArtName) == null)
        {
            GameObject prefab = Resources.Load<GameObject>(ArtPrefix + ArtSwap.StructureId(state.kind));
            if (prefab == null)
                return;
            GameObject made = Instantiate(prefab, transform, false);
            made.name = ArtName;
            foreach (Collider c in made.GetComponentsInChildren<Collider>(true))
                Destroy(c);
        }
        for (int i = 0; i < frame && i < pieces.Count; i++)
            if (pieces[i] != null && pieces[i].TryGetComponent(out MeshRenderer primitive))
                primitive.enabled = false;
    }

    public void Rebuild()
    {
        if (IsTable)
        {
            BuildTable();
            return;
        }
        if (IsRack)
        {
            WallRackView.Draw(transform, state, pieces, box);
            return;
        }
        BuildPrimitives();
        UseArt();
    }

    // A table (2026-12-18): its own art, and each thing it holds laid on top, shrunk to fit its place (two by two on a Table, side by side on an
    // End Table). Only the table's one box is aimed at.
    void BuildTable()
    {
        foreach (GameObject piece in pieces)
            if (piece != null)
                Destroy(piece);
        pieces.Clear();
        GameObject art = FurnitureView.SpawnArt(state.kind, transform);
        if (art != null)
        {
            pieces.Add(art);
            foreach (Collider c in art.GetComponentsInChildren<Collider>(true))
                Destroy(c);
        }
        SetUpRow row = SetUpRules.RowFor(TableItem);
        box.center = new Vector3(0f, row.height / 2f, 0f);
        box.size = new Vector3(row.footX - 0.04f, row.height, row.footZ - 0.04f);
        bool big = state.kind == PileKind.Table;
        Vector2[] places = big
            ? new[] { new Vector2(-0.35f, -0.18f), new Vector2(0.35f, -0.18f), new Vector2(-0.35f, 0.18f), new Vector2(0.35f, 0.18f) }
            : new[] { new Vector2(-0.11f, 0f), new Vector2(0.11f, 0f) };
        float size = big ? 0.3f : 0.18f;
        int next = 0;
        foreach (WoodStack stack in state.contents)
        {
            for (int i = 0; i < stack.count && next < places.Length; i++, next++)
            {
                GameObject prefab = ArtSwap.Resolve("item_" + stack.itemId) ?? ArtSwap.Resolve("tool_" + stack.itemId);
                if (prefab == null)
                    continue;
                GameObject thing = Instantiate(prefab, transform, false);
                thing.name = "On Table " + stack.itemId;
                foreach (Collider c in thing.GetComponentsInChildren<Collider>(true))
                    Destroy(c);
                Bounds b = default;
                bool any = false;
                foreach (Renderer r in thing.GetComponentsInChildren<Renderer>(true))
                {
                    if (!any) { b = r.bounds; any = true; }
                    else b.Encapsulate(r.bounds);
                }
                float biggest = any ? Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) : 0f;
                if (biggest > size)
                    thing.transform.localScale *= size / biggest;
                thing.transform.localPosition = new Vector3(places[next].x, row.height, places[next].y);
                thing.transform.localRotation = Quaternion.Euler(0f, 37f * next, 0f);
                pieces.Add(thing);
            }
        }
    }

    void BuildPrimitives()
    {
        foreach (GameObject piece in pieces)
            if (piece != null)
                Destroy(piece);
        pieces.Clear();
        if (state == null)
            return;

        var random = new System.Random(state.id * 7919);
        switch (state.kind)
        {
            case PileKind.RockStorage: BuildRocks(random); return;
            case PileKind.DirtHeap: BuildDirtHeap(random); return;
            case PileKind.TrenchSpoil: BuildSpoilBank(random); return;
            case PileKind.WaterBarrel:
            case PileKind.RainBarrel: BuildBarrel(); return;
            case PileKind.FoodCache: BuildBox(new Vector3(1f, 0.6f, 0.7f), 0.8f, true); return;
            case PileKind.StorageBin: BuildBox(new Vector3(1.1f, 0.55f, 0.75f), 1.15f, false); return;
            case PileKind.FenceSupply: BuildBox(new Vector3(1.6f, 0.5f, 0.9f), 0.9f, false); return; // its art (structure_fencesupply) replaces the box
            case PileKind.SaltBarrel: BuildSaltBarrel(); return;
            case PileKind.CompostBin: BuildBox(new Vector3(0.9f, 0.7f, 0.9f), 0.9f, false); return;
            case PileKind.DryingRack: BuildDryingRack(); return;
            case PileKind.ToolRack: BuildRack(); return;
            case PileKind.CabinSite: BuildCabinSite(random); return;
            case PileKind.WoodShed: BuildShed(random); return;
            case PileKind.Shelving: BuildShelving(); return;
            case PileKind.HandCart: BuildCart(random); return;
            case PileKind.RootCellar: BuildRootCellar(); return;
            case PileKind.DeliveryPad: BuildDeliveryPad(random); return;
            case PileKind.PoleBarnSmall:
            case PileKind.PoleBarnMedium:
            case PileKind.PoleBarnLarge: BuildPoleBarn(); return;
        }

        int logs = Mathf.Min(state.Count(WoodManager.LogsId), 6);
        int branches = Mathf.Min(state.Count(WoodManager.BranchesId), 8);
        int sticks = Mathf.Min(state.Count(WoodManager.SticksId), 10);
        int firewood = Mathf.Min(state.Count(FireManager.FirewoodId), 16);

        // A built pile's frame: two poles on the ground that the wood sits across.
        if (state.IsBuilt)
            foreach (float x in new[] { -0.55f, 0.55f })
                Piece(PrimitiveType.Cylinder, new Vector3(x, 0.03f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.06f, 0.8f, 0.06f), bark);

        for (int i = 0; i < logs; i++)
        {
            float x = ((i % 3) - 1) * 0.36f, y = 0.17f + (i / 3) * 0.3f;
            Piece(PrimitiveType.Cylinder, new Vector3(x, y, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.32f, 0.8f, 0.32f), bark);
        }
        for (int i = 0; i < branches; i++)
            Piece(PrimitiveType.Cylinder, new Vector3(0.8f + (float)random.NextDouble() * 0.4f, 0.05f + i * 0.04f, (float)random.NextDouble() * 1.2f - 0.6f),
                  new Vector3(90f, (float)random.NextDouble() * 60f - 30f, 0f), new Vector3(0.09f, 0.9f, 0.09f), bark);
        for (int i = 0; i < sticks; i++)
            Piece(PrimitiveType.Cylinder, new Vector3(-0.8f + (float)random.NextDouble() * 0.3f, 0.03f + i * 0.02f, (float)random.NextDouble() * 0.6f - 0.3f),
                  new Vector3(90f, (float)random.NextDouble() * 180f, 0f), new Vector3(0.035f, 0.35f, 0.035f), bark);
        for (int i = 0; i < firewood; i++)
            Piece(PrimitiveType.Cylinder, new Vector3(((i % 4) - 1.5f) * 0.2f, 0.09f + (i / 4) * 0.17f, -0.85f),
                  new Vector3(90f, 0f, 0f), new Vector3(0.17f, 0.2f, 0.17f), bark);

        bool anyWood = logs + branches + sticks + firewood > 0;
        box.center = new Vector3(0f, 0.25f, -0.1f);
        box.size = anyWood ? new Vector3(logs + branches > 0 ? 2.2f : 1.6f, logs > 3 || firewood > 8 ? 0.7f : 0.45f, 1.9f)
                           : new Vector3(1.3f, 0.3f, 1.7f);
    }

    // A Wood Shed: wood off the ground on a deck, a slatted back and left side, and a roof that slopes down to the back and is highest at
    // the open front (local +Z, the way the ghost opens). The right side is open too, so air gets through. Stored wood is stacked
    // inside: Firewood in the left bay, Logs and Branches in the right, Sticks at the front.
    void BuildShed(System.Random random)
    {
        const float halfWidth = 1.2f, halfDepth = 0.9f;
        var roofColor = new Color(0.46f, 0.38f, 0.22f);

        foreach (float x in new[] { -0.9f, 0.9f })
            Piece(PrimitiveType.Cylinder, new Vector3(x, 0.05f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.08f, 0.95f, 0.08f), bark); // skids
        Piece(PrimitiveType.Cube, new Vector3(0f, 0.12f, 0f), Vector3.zero, new Vector3(halfWidth * 2f, 0.05f, halfDepth * 2f), bark);   // deck

        foreach (float x in new[] { -halfWidth, halfWidth })
        {
            Piece(PrimitiveType.Cylinder, new Vector3(x, 0.925f, halfDepth), Vector3.zero, new Vector3(0.07f, 0.925f, 0.07f), bark);   // front posts, tall
            Piece(PrimitiveType.Cylinder, new Vector3(x, 0.75f, -halfDepth), Vector3.zero, new Vector3(0.07f, 0.75f, 0.07f), bark);    // back posts, short
        }
        for (int i = 0; i < 5; i++)
            Piece(PrimitiveType.Cube, new Vector3(0f, 0.3f + i * 0.28f, -halfDepth), Vector3.zero, new Vector3(halfWidth * 2f, 0.2f, 0.04f), bark); // back slats
        for (int i = 0; i < 5; i++)
            Piece(PrimitiveType.Cube, new Vector3(-halfWidth, 0.3f + i * 0.26f, 0f), Vector3.zero, new Vector3(0.04f, 0.2f, halfDepth * 2f), bark); // left slats
        Tinted(Piece(PrimitiveType.Cube, new Vector3(0f, 1.72f, 0f), new Vector3(-10f, 0f, 0f), new Vector3(halfWidth * 2f + 0.5f, 0.07f, halfDepth * 2f + 0.5f), null), roofColor);

        float deck = 0.145f;
        int firewood = Mathf.Min(state.Count(FireManager.FirewoodId), 25);
        for (int i = 0; i < firewood; i++)
            Piece(PrimitiveType.Cylinder, new Vector3(-1.0f + (i % 5) * 0.19f, deck + 0.085f + (i / 5) * 0.17f, -0.55f), new Vector3(90f, 0f, 0f), new Vector3(0.17f, 0.2f, 0.17f), bark);
        int logs = Mathf.Min(state.Count(WoodManager.LogsId), 9);
        for (int i = 0; i < logs; i++)
            Piece(PrimitiveType.Cylinder, new Vector3(0.25f + (i % 3) * 0.34f, deck + 0.16f + (i / 3) * 0.3f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.32f, 0.75f, 0.32f), bark);
        int branches = Mathf.Min(state.Count(WoodManager.BranchesId), 10);
        for (int i = 0; i < branches; i++)
            Piece(PrimitiveType.Cylinder, new Vector3(0.3f + (float)random.NextDouble() * 0.7f, deck + 0.05f + i * 0.035f, 0.1f + (float)random.NextDouble() * 0.3f),
                  new Vector3(90f, (float)random.NextDouble() * 30f - 15f, 0f), new Vector3(0.09f, 0.7f, 0.09f), bark);
        int sticks = Mathf.Min(state.Count(WoodManager.SticksId), 10);
        for (int i = 0; i < sticks; i++)
            Piece(PrimitiveType.Cylinder, new Vector3(-0.9f + (float)random.NextDouble() * 0.7f, deck + 0.03f + i * 0.02f, 0.5f + (float)random.NextDouble() * 0.25f),
                  new Vector3(90f, (float)random.NextDouble() * 180f, 0f), new Vector3(0.035f, 0.35f, 0.035f), bark);

        box.center = new Vector3(0f, 0.95f, 0f);
        box.size = new Vector3(halfWidth * 2f + 0.3f, 1.9f, halfDepth * 2f + 0.2f);
    }

    // --- The Root Cellar (Food_Spoilage_and_Preservation.md 6; Mike 2026-11-23: dug then built, walked into, 300 kg) ---

    static PlayerController cellarPlayer;

    // Whether the player is in the room or its doorway (the shelves answer only there).
    bool PlayerInside()
    {
        if (cellarPlayer == null)
            cellarPlayer = FindAnyObjectByType<PlayerController>();
        if (cellarPlayer == null)
            return true;
        Vector3 local = transform.InverseTransformPoint(cellarPlayer.transform.position);
        return IsBarn ? BarnRules.IsInside(BarnSize, local.x, local.z) : RootCellarRules.IsInside(local.x, local.z);
    }

    public const int CellarArtPieces = 3;          // the timber front's leaves and lintel, which the art replaces
    public const int CellarFramePieces = 35 + 14; // the visible pieces (35, the ring solid itself) and the colliders (14), all before the stored food

    static readonly Color EarthColor = new Color(0.27f, 0.22f, 0.15f);
    static readonly Color SodColor = new Color(0.24f, 0.33f, 0.13f);
    static readonly Color ShelfFood = new Color(0.62f, 0.48f, 0.3f);

    // The sunken Root Cellar (terrain digging, 2026-12-24; Mike: "recess into the ground"). A timber front at the door face (+Z) with the door at ground level;
    // inside, nine steps go down a plank-lined passage under a sloped plank-and-sod roof to a log-lined room FloorDepth below the grass, with two shelves
    // across its back. The earth mound (a dome: only its top is drawn, so it never shows from below) covers the room, and the dirt ring
    // (RootCellarRules.ApronStrips) covers the terrain hole's edge round it all. The terrain is opened under it by GroundCuts, so the colliders stand in for
    // the ground: a ramp under the steps, the room's floor, the walls, the passage roof, the front, the mound and the ring. The door is a SwingDoor; the
    // interaction box is the shelves. The stored food shows as small boxes on the shelves, after the frame.
    void BuildRootCellar()
    {
        float ph = RootCellarRules.PassageHalfWidth, hw = RootCellarRules.InnerHalfWidth, doorZ = RootCellarRules.DoorFaceZ;
        float mid = RootCellarRules.PassageBackZ, back = RootCellarRules.RoomBackZ, floor = -RootCellarRules.FloorDepth;
        float roomTop = floor + RootCellarRules.CeilingHeight;   // 0.5: the room's roof logs, just under the mound
        float door = RootCellarRules.DoorHalfWidth, doorTop = RootCellarRules.DoorHeight;
        const float frontTop = 2.7f, frontDepth = 0.3f, passageTop = RootCellarRules.EntryRoofFront, lining = 0.4f, roomWall = 0.12f;
        float frontZ = doorZ + 0.075f, roomZ = (mid + back) / 2f, roomDepth = mid - back;
        var roofFront = new Vector3(0f, passageTop, doorZ);
        var roofBack = new Vector3(0f, roomTop, mid);

        // 1-3: the timber front, either side of the doorway, and the lintel over it: all the art (structure_rootcellar) stands in for.
        foreach (float side in new[] { -1f, 1f })
            Piece(PrimitiveType.Cube, new Vector3(side * (door + 0.3f), frontTop / 2f, frontZ), Vector3.zero, new Vector3(0.6f, frontTop, frontDepth), bark);
        Piece(PrimitiveType.Cube, new Vector3(0f, (doorTop + frontTop) / 2f, frontZ), Vector3.zero, new Vector3(door * 2f, frontTop - doorTop, frontDepth), bark);
        // 4: the earth mound over the room (it follows the ground, so it stays when the art is in).
        GroundSkirt.Mound(transform, pieces, SodColor);
        // 5-12: the passage's plank walls, each side in four lengths stepping down under the sloped roof (the sod hides their tops).
        float slope = (passageTop - roomTop) / (doorZ - mid), length = (doorZ - mid) / 4f;
        foreach (float side in new[] { -1f, 1f })
            for (int k = 0; k < 4; k++)
            {
                float top = passageTop - slope * length * k, bottom = floor - 0.2f;
                Piece(PrimitiveType.Cube, new Vector3(side * (ph + lining / 2f), (top + bottom) / 2f, doorZ - length * (k + 0.5f)), Vector3.zero, new Vector3(lining, top - bottom, length), bark);
            }
        // 13-14: the passage roof, planks under sod, sloping from over the door down to the room's roof.
        Sloped(roofFront + new Vector3(0f, 0.08f, 0f), roofBack + new Vector3(0f, 0.08f, 0f), (ph + lining) * 2f + 0.1f, 0.08f, bark);
        Tinted(Sloped(roofFront + new Vector3(0f, 0.45f, 0f), roofBack + new Vector3(0f, 0.45f, 0f), (ph + lining) * 2f + 0.2f, 0.37f, null), SodColor);
        // 15-23: the steps, RootCellarRules.Steps of them, each a StepRise down a StepTread further in (the floor RootCellarRules.FloorYAt walks).
        for (int i = 1; i <= RootCellarRules.Steps; i++)
            Piece(PrimitiveType.Cube, new Vector3(0f, -RootCellarRules.StepRise * i - 0.3f, doorZ - RootCellarRules.StepTread * (i - 0.5f)), Vector3.zero,
                  new Vector3(ph * 2f, 0.6f, RootCellarRules.StepTread), bark);
        // 24-28: the room's log-lined walls: left, right, back, and the shoulders either side of the passage's opening.
        float wallY = (floor + roomTop) / 2f, wallH = roomTop - floor;
        foreach (float side in new[] { -1f, 1f })
            Piece(PrimitiveType.Cube, new Vector3(side * (hw + roomWall / 2f), wallY, roomZ), Vector3.zero, new Vector3(roomWall, wallH, roomDepth), bark);
        Piece(PrimitiveType.Cube, new Vector3(0f, wallY, back - roomWall / 2f), Vector3.zero, new Vector3((hw + roomWall) * 2f, wallH, roomWall), bark);
        foreach (float side in new[] { -1f, 1f })
            Piece(PrimitiveType.Cube, new Vector3(side * (ph + hw + roomWall) / 2f, wallY, mid + roomWall / 2f), Vector3.zero, new Vector3(hw + roomWall - ph, wallH, roomWall), bark);
        // 29: the room's log roof, seen from inside.
        Piece(PrimitiveType.Cube, new Vector3(0f, roomTop + 0.08f, roomZ), Vector3.zero, new Vector3((hw + roomWall) * 2f, 0.16f, roomDepth + roomWall * 2f), bark);
        // 30-33: the shelves across the back: two uprights and two boards.
        foreach (float side in new[] { -1f, 1f })
            Piece(PrimitiveType.Cube, new Vector3(side * (hw - 0.06f), floor + 0.8f, back + 0.22f), Vector3.zero, new Vector3(0.06f, 1.6f, 0.4f), bark);
        foreach (float y in new[] { 0.7f, 1.3f })
            Piece(PrimitiveType.Cube, new Vector3(0f, floor + y, back + 0.22f), Vector3.zero, new Vector3(hw * 2f - 0.1f, 0.04f, 0.4f), bark);
        // 34: the packed earth floor.
        Earth(Piece(PrimitiveType.Cube, new Vector3(0f, floor + 0.01f, roomZ), Vector3.zero, new Vector3(hw * 2f, 0.02f, roomDepth), null), EarthColor * 0.8f);
        // 35: the ring round it all, lying on the ground and solid (the terrain's own collider has its hole there), grassed over now it is built.
        GroundSkirt.Ring(transform, pieces, RootCellarRules.ApronStrips(), GroundSkirt.DugEarth, landing: true, grassed: true);

        // 36-49: the colliders (no renderer). 36-37: a ramp under the steps (walked down and up), and the passage roof.
        Ramp(new Vector3(0f, 0f, doorZ), new Vector3(0f, floor, mid), ph * 2f, 0.3f);
        Ramp(roofFront + new Vector3(0f, 0.4f, 0f), roofBack + new Vector3(0f, 0.4f, 0f), (ph + lining) * 2f, 0.4f);
        // 38-43: the room's floor, its sides, its back and the shoulders.
        Solid(new Vector3(0f, floor - 0.1f, roomZ), new Vector3(hw * 2f, 0.2f, roomDepth));
        foreach (float side in new[] { -1f, 1f })
            Solid(new Vector3(side * (hw + 0.15f), wallY, roomZ), new Vector3(0.3f, wallH, roomDepth));
        Solid(new Vector3(0f, wallY, back - 0.15f), new Vector3((hw + 0.3f) * 2f, wallH, 0.3f));
        foreach (float side in new[] { -1f, 1f })
            Solid(new Vector3(side * (ph + hw + 0.3f) / 2f, wallY, mid + 0.15f), new Vector3(hw + 0.3f - ph, wallH, 0.3f));
        // 44-45: the passage's walls, from below its floor up past the front.
        foreach (float side in new[] { -1f, 1f })
            Solid(new Vector3(side * (ph + lining / 2f), (floor - 0.2f + frontTop) / 2f, (doorZ + mid) / 2f), new Vector3(lining, frontTop - floor + 0.2f, doorZ - mid));
        // 46-48: the front either side of the doorway, and the lintel.
        foreach (float side in new[] { -1f, 1f })
            Solid(new Vector3(side * (door + 0.3f), frontTop / 2f, frontZ), new Vector3(0.6f, frontTop, frontDepth));
        Solid(new Vector3(0f, (doorTop + frontTop) / 2f, frontZ), new Vector3(door * 2f, frontTop - doorTop, frontDepth));
        // 49: the mound, above the room's roof (so it is never in the way down below).
        Solid(new Vector3(0f, roomTop + 0.45f, (mid + RootCellarRules.ApronBackZ) / 2f), new Vector3((hw + 1f) * 2f, 0.8f, mid - RootCellarRules.ApronBackZ));

        // The stored food: a small box per stack on the shelves, as the Kitchen Shelving shows it (up to 12).
        int shown = 0;
        foreach (WoodStack stack in state.contents)
        {
            if (shown >= 12)
                break;
            float x = -hw + 0.2f + (shown % 6) * 0.32f, y = floor + (shown < 6 ? 0.82f : 1.42f);
            Tinted(Piece(PrimitiveType.Cube, new Vector3(x, y, back + 0.22f), new Vector3(0f, shown * 17f, 0f), new Vector3(0.22f, 0.2f, 0.22f), null), ShelfFood);
            shown++;
        }

        box.center = new Vector3(0f, floor + 1f, back + 0.25f);
        box.size = new Vector3(hw * 2f - 0.1f, 2f, 0.5f);

        if (transform.Find("Door") == null)
            SwingDoor.Create(transform, new Vector3(-door + 0.03f, 0f, RootCellarRules.DoorFaceZ), door * 2f - 0.06f, doorTop - 0.03f, 0.05f,
                             Resources.Load<Material>(ArtPrefix + "structure_plank"));
    }

    // A slab whose top face runs from `from` to `to` (local), hanging `depth` below that line: a sloped roof.
    GameObject Sloped(Vector3 from, Vector3 to, float width, float depth, Material material)
    {
        Vector3 run = to - from;
        Quaternion turn = Quaternion.LookRotation(run.normalized, Vector3.up);
        return Piece(PrimitiveType.Cube, (from + to) / 2f - turn * Vector3.up * (depth / 2f), turn.eulerAngles, new Vector3(width, depth, run.magnitude), material);
    }

    // A sloped collider with nothing drawn, its top face running from `from` to `to` (local): the ramp under the cellar's steps, its passage roof.
    void Ramp(Vector3 from, Vector3 to, float width, float depth)
    {
        Vector3 run = to - from;
        Quaternion turn = Quaternion.LookRotation(run.normalized, Vector3.up);
        var go = new GameObject("Solid");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = (from + to) / 2f - turn * Vector3.up * (depth / 2f);
        go.transform.localRotation = turn;
        go.AddComponent<BoxCollider>().size = new Vector3(width, depth, run.magnitude);
        pieces.Add(go);
    }

    // A collider with nothing drawn, kept with the pieces (so Rebuild replaces it).
    void Solid(Vector3 center, Vector3 size)
    {
        var go = new GameObject("Solid");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = center;
        go.AddComponent<BoxCollider>().size = size;
        pieces.Add(go);
    }

    // Kitchen Shelving: four boards between two uprights against the kitchen's wall, 1.4 m tall (under the roof's 2.45 m and under head height,
    // so it never reads as a roof to OverheadCover). Each stack kept on it shows as a small box on a shelf: tan for food, grey-brown for dry goods.
    void BuildShelving()
    {
        const float width = 0.88f, depth = 0.34f, height = 1.4f, centerZ = -0.08f;
        var wood = new Color(0.33f, 0.25f, 0.17f);
        foreach (float x in new[] { -(width / 2f - 0.03f), width / 2f - 0.03f })
            Tinted(Piece(PrimitiveType.Cube, new Vector3(x, height / 2f, centerZ), Vector3.zero, new Vector3(0.06f, height, depth), bark), wood);
        Tinted(Piece(PrimitiveType.Cube, new Vector3(0f, height / 2f, centerZ - depth / 2f + 0.01f), Vector3.zero, new Vector3(width, height, 0.02f), bark), new Color(wood.r * 0.8f, wood.g * 0.8f, wood.b * 0.8f));
        float[] boards = { 0.12f, 0.5f, 0.88f, 1.26f };
        foreach (float y in boards)
            Tinted(Piece(PrimitiveType.Cube, new Vector3(0f, y, centerZ), Vector3.zero, new Vector3(width, 0.04f, depth), bark), wood);

        int shown = 0;
        foreach (WoodStack stack in state.contents)
        {
            if (shown >= 16)
                break;
            ItemDefinition item = ItemDatabase.Get(stack.itemId);
            bool food = item != null && item.IsFood;
            int row = shown / 4, column = shown % 4;
            float h = 0.08f + 0.02f * Mathf.Min(stack.count, 5);
            Tinted(Piece(PrimitiveType.Cube, new Vector3(-0.3f + column * 0.2f, boards[row] + 0.02f + h / 2f, centerZ + 0.02f), Vector3.zero, new Vector3(0.14f, h, 0.18f), null),
                   food ? new Color(0.62f, 0.5f, 0.3f) : new Color(0.45f, 0.4f, 0.35f));
            shown++;
        }

        box.center = new Vector3(0f, height / 2f, centerZ);
        box.size = new Vector3(width, height, depth);
    }

    // A Hand Cart (Vehicles_and_Hauling.md, Phase 1): a plank bed on one axle between two wooden wheels, with two handles at the back (local -Z, where the
    // player will stand to push in Phase 2) and the front at +Z. What it carries shows on the bed: Logs across it, Branches along it, Firewood, Stone, Clay
    // and Tall Grass heaped at the front. Its interaction box takes in the wheels and handles. Primitives only, like the other piles.
    void BuildCart(System.Random random)
    {
        var plank = new Color(0.36f, 0.27f, 0.18f);
        var wheelColor = new Color(0.3f, 0.22f, 0.15f);
        const float bedY = 0.42f;

        Tinted(Piece(PrimitiveType.Cube, new Vector3(0f, bedY, 0.05f), Vector3.zero, new Vector3(0.9f, 0.06f, 1.5f), bark), plank);        // bed
        foreach (float x in new[] { -0.45f, 0.45f })
            Tinted(Piece(PrimitiveType.Cube, new Vector3(x, bedY + 0.16f, 0.05f), Vector3.zero, new Vector3(0.04f, 0.3f, 1.5f), bark), plank); // sides
        Tinted(Piece(PrimitiveType.Cube, new Vector3(0f, bedY + 0.16f, 0.8f), Vector3.zero, new Vector3(0.9f, 0.3f, 0.04f), bark), plank);     // front board
        Piece(PrimitiveType.Cylinder, new Vector3(0f, 0.3f, 0.05f), new Vector3(0f, 0f, 90f), new Vector3(0.06f, 0.55f, 0.06f), bark);          // axle
        foreach (float x in new[] { -0.55f, 0.55f })
            Tinted(Piece(PrimitiveType.Cylinder, new Vector3(x, 0.3f, 0.05f), new Vector3(0f, 0f, 90f), new Vector3(0.6f, 0.05f, 0.6f), bark), wheelColor);
        foreach (float x in new[] { -0.32f, 0.32f })
            Piece(PrimitiveType.Cylinder, new Vector3(x, bedY + 0.1f, -0.95f), new Vector3(90f, 0f, 0f), new Vector3(0.05f, 0.65f, 0.05f), bark); // handles
        Piece(PrimitiveType.Cylinder, new Vector3(0f, 0.2f, -0.8f), Vector3.zero, new Vector3(0.05f, 0.2f, 0.05f), bark);                       // rest leg

        int logs = Mathf.Min(state.Count(WoodManager.LogsId), 6);
        for (int i = 0; i < logs; i++)
            Piece(PrimitiveType.Cylinder, new Vector3(0f, bedY + 0.18f + (i / 3) * 0.28f, -0.4f + (i % 3) * 0.38f), new Vector3(0f, 0f, 90f), new Vector3(0.3f, 0.4f, 0.3f), bark);
        int branches = Mathf.Min(state.Count(WoodManager.BranchesId), 8);
        for (int i = 0; i < branches; i++)
            Piece(PrimitiveType.Cylinder, new Vector3(-0.3f + (i % 4) * 0.2f, bedY + 0.05f + (i / 4) * 0.08f, 0.1f), new Vector3(90f, 0f, 0f), new Vector3(0.07f, 0.65f, 0.07f), bark);
        int firewood = Mathf.Min(state.Count(FireManager.FirewoodId), 8);
        for (int i = 0; i < firewood; i++)
            Piece(PrimitiveType.Cylinder, new Vector3(-0.3f + (i % 4) * 0.2f, bedY + 0.12f + (i / 4) * 0.17f, 0.62f), new Vector3(0f, 0f, 90f), new Vector3(0.16f, 0.2f, 0.16f), bark);
        int stones = Mathf.Min(state.Count(WoodManager.StoneId), 8);
        for (int i = 0; i < stones; i++)
            Stone(new Vector3(-0.28f + (i % 3) * 0.28f, bedY + 0.1f + (i / 6) * 0.14f, 0.2f + ((i / 3) % 2) * 0.28f), 0.2f, random);
        int clay = Mathf.Min(state.Count(WoodManager.ClayId), 4);
        for (int i = 0; i < clay; i++)
            Tinted(Piece(PrimitiveType.Sphere, new Vector3(-0.25f + (i % 2) * 0.5f, bedY + 0.12f, -0.55f + (i / 2) * 0.3f), Vector3.zero, new Vector3(0.24f, 0.18f, 0.22f), null), new Color(0.5f, 0.32f, 0.22f));
        int grass = Mathf.Min(state.Count(WoodManager.TallGrassId), 6);
        for (int i = 0; i < grass; i++)
            Tinted(Piece(PrimitiveType.Cylinder, new Vector3(-0.3f + (i % 3) * 0.3f, bedY + 0.2f + (i / 3) * 0.05f, 0.75f - (i % 2) * 0.1f), new Vector3(80f, (i * 25f) % 60f - 30f, 0f), new Vector3(0.05f, 0.4f, 0.05f), null), new Color(0.55f, 0.55f, 0.28f));
        // Dirt (Mike, 2026-12-27: it never showed in the cart): loose earth heaped in the bed, from a low spread for one load up to a heap over the
        // sides at ten (a full cart: 100 kg at 10 kg a load).
        int dirt = state.Count(DirtRules.DirtId);
        if (dirt > 0)
        {
            float full = Mathf.Clamp01(dirt / (CartRules.CapacityKg / DirtRules.DirtKg));
            EarthHeap(new Vector3(0f, bedY + 0.02f, 0.05f), 0f, new Vector3(0.86f, 0.08f + 0.36f * full, 1.44f), 1, GroundSkirt.DugEarth);
        }

        // The root box is the bed and wheels only; the handles have their own collider behind it (CartHandle), so looking at the bed opens the load
        // and looking at the handles grabs the cart, and neither ray is swallowed by a box that covers both.
        box.center = new Vector3(0f, 0.5f, 0.1f);
        box.size = new Vector3(1.4f, 1.0f, 1.6f);
        AddCartHandle();
        ApplyColliders();
    }

    // The Hand Cart's handles (Phase 2): a collider of their own, a little behind the bed, that grabs the cart instead of opening its load.
    void AddCartHandle()
    {
        var go = new GameObject("Cart Handle");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.62f, -1.0f);
        go.AddComponent<BoxCollider>().size = new Vector3(0.9f, 0.4f, 0.6f);
        go.AddComponent<CartHandle>().Bind(this);
        pieces.Add(go);
    }

    // While the cart is pushed (CartHandler) every collider on it is off: the player's CharacterController would otherwise collide with the cart it
    // is pushing, and nothing else (a look ray, a tool, an animal) should find it moving. A rebuild keeps the switch where it was.
    bool collidersOff;

    public void SetCollidersOn(bool on)
    {
        collidersOff = !on;
        ApplyColliders();
    }

    void ApplyColliders()
    {
        foreach (Collider c in GetComponentsInChildren<Collider>(true))
            c.enabled = !collidersOff;
    }

    // A heap of grey stones: a ring of base stones always, more piled on as Stone is stored.
    void BuildRocks(System.Random random)
    {
        int stones = Mathf.Min(state.Count(WoodManager.StoneId), 20);
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f * Mathf.PI * 2f;
            Stone(new Vector3(Mathf.Cos(a) * 0.55f, 0.06f, Mathf.Sin(a) * 0.55f), 0.18f, random);
        }
        for (int i = 0; i < stones; i++)
        {
            float a = (float)random.NextDouble() * Mathf.PI * 2f;
            float r = (float)random.NextDouble() * 0.4f * (1f - i / 24f);
            Stone(new Vector3(Mathf.Cos(a) * r, 0.1f + i * 0.025f, Mathf.Sin(a) * r), 0.26f, random);
        }
        box.center = new Vector3(0f, 0.2f, 0f);
        box.size = new Vector3(1.4f, stones > 8 ? 0.6f : 0.35f, 1.4f);
    }

    // A Dirt Heap (terrain digging, 2026-12-24): the earth dug out of a hole, a low mound that grows with its load (DirtRules.HeapScale), with the
    // Stone the Shovel turned up lying on it.
    void BuildDirtHeap(System.Random random)
    {
        int dirt = state.Count(DirtRules.DirtId), stones = state.Count(WoodManager.StoneId);
        float s = DirtRules.HeapScale(dirt, stones);
        const float FullWidth = 2.6f, FullHeight = 1.1f;
        // Loose earth, not a dome (Mike, 2026-12-27): a lumpy heap with a ragged foot, in the soil every dug piece wears. Fresh earth's own shade.
        EarthHeap(Vector3.zero, (float)random.NextDouble() * 360f, new Vector3(FullWidth * s, FullHeight * s, FullWidth * s * 0.85f), random.Next(DugEarthLook.HeapVariants), GroundSkirt.DugEarth);
        for (int i = 0; i < Mathf.Min(stones, 12); i++)
        {
            float a = (float)random.NextDouble() * Mathf.PI * 2f;
            float r = (float)random.NextDouble() * 0.35f * FullWidth * s;
            float f = r / (0.5f * FullWidth * s);
            float up = FullHeight * s * 0.92f * Mathf.Pow(Mathf.Max(0f, 1f - f * f), 1.25f); // bedded in the heap's slumped profile (DugEarthLook)
            Stone(new Vector3(Mathf.Cos(a) * r, up, Mathf.Sin(a) * r), 0.22f, random);
        }
        box.center = new Vector3(0f, FullHeight * s * 0.5f, 0f);
        box.size = new Vector3(FullWidth * s, Mathf.Max(0.3f, FullHeight * s), FullWidth * s * 0.85f);
    }

    // A Dirt Heap or a trench's spoil bank: E takes its Stone then its Dirt, R heaps Dirt back on.
    bool IsEarthHeap => state.kind == PileKind.DirtHeap || state.kind == PileKind.TrenchSpoil;

    // A trench's spoil bank (trenches, 2026-12-27): a ridge of loose earth beside each dug, open stretch, on the trench's left, sized by its share of
    // the bank's Dirt, the Stone dug with it lying on top. Each ridge has its own collider so the bank can be aimed at all along the trench.
    void BuildSpoilBank(System.Random random)
    {
        TrenchSave trench = null;
        if (Earthworks.Instance != null)
            foreach (TrenchSave t in Earthworks.Instance.Trenches)
                if (t.spoilPileId == state.id)
                    trench = t;
        List<TrenchRules.Stretch> stretches = trench != null ? TrenchRules.Stretches(trench.Points) : null;
        var open = new List<int>();
        if (stretches != null)
            for (int i = 0; i < stretches.Count && i < trench.dug.Count; i++)
                if (trench.dug[i] && !trench.filled[i])
                    open.Add(i);
        if (open.Count == 0)
        {
            BuildDirtHeap(random); // nothing open to lie beside (all filled, or its trench gone): a heap where it stands
            return;
        }
        int dirt = state.Count(DirtRules.DirtId), stones = state.Count(WoodManager.StoneId);
        Terrain terrain = Terrain.activeTerrain;
        int stonesLeft = Mathf.Min(stones, 16);
        foreach (int i in open)
        {
            TrenchRules.Stretch s = stretches[i];
            Quaternion along = Quaternion.Euler(0f, s.yaw, 0f);
            Vector3 world = new Vector3(s.cx, 0f, s.cz) + along * Vector3.left * Earthworks.SpoilOffset;
            if (terrain != null)
                world.y = terrain.SampleHeight(world) + terrain.transform.position.y;
            float share = (float)dirt / open.Count / Mathf.Max(1, TrenchRules.DirtFor(s, trench.Kind));
            float height = Mathf.Clamp(0.55f * share, 0.1f, 0.7f);
            Vector3 size = new Vector3(1.1f, height, s.length * 1.08f);
            Vector3 local = transform.InverseTransformPoint(world);
            float yaw = s.yaw - transform.eulerAngles.y;
            EarthHeap(local, yaw, size, random.Next(DugEarthLook.HeapVariants), GroundSkirt.DugEarth);
            var hit = new GameObject("Spoil Bank Ridge");
            hit.transform.SetParent(transform, false);
            hit.transform.localPosition = local + Vector3.up * height * 0.5f;
            hit.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            hit.AddComponent<BoxCollider>().size = new Vector3(size.x, Mathf.Max(0.3f, height), size.z);
            pieces.Add(hit);
            int here = open.Count > 0 ? Mathf.CeilToInt((float)stonesLeft / open.Count) : 0;
            for (int k = 0; k < here && stonesLeft > 0; k++, stonesLeft--)
            {
                float a = (float)random.NextDouble() - 0.5f;
                Stone(local + Quaternion.Euler(0f, yaw, 0f) * new Vector3(((float)random.NextDouble() - 0.5f) * 0.4f, height * 0.85f, a * s.length * 0.8f), 0.2f, random);
            }
        }
        box.center = Vector3.zero;
        box.size = new Vector3(0.05f, 0.05f, 0.05f); // the ridges carry the look ray; the pile's own spot is just where it was made
    }

    // A Small Cabin build site: four corner stakes mark the plot even empty, then each of the five materials stacks
    // up in its own corner as it's deposited — visibly growing over however many trips it takes, same as any other
    // pile (Building_Housing_System.md's staged-deposit build).
    void BuildCabinSite(System.Random random)
    {
        var clayColor = new Color(0.45f, 0.3f, 0.2f);
        var grassColor = new Color(0.62f, 0.55f, 0.28f);

        foreach (Vector2 corner in new[] { new Vector2(-1.5f, -1.5f), new Vector2(1.5f, -1.5f), new Vector2(-1.5f, 1.5f), new Vector2(1.5f, 1.5f) })
            Piece(PrimitiveType.Cylinder, new Vector3(corner.x, 0.25f, corner.y), Vector3.zero, new Vector3(0.04f, 0.25f, 0.04f), bark);

        int logs = Mathf.Min(state.Count(WoodManager.LogsId), 20);
        int branches = Mathf.Min(state.Count(WoodManager.BranchesId), 14);
        int grass = Mathf.Min(state.Count(WoodManager.TallGrassId), 15);
        int stone = Mathf.Min(state.Count(WoodManager.StoneId), 16);
        int clay = Mathf.Min(state.Count(WoodManager.ClayId), 10);

        for (int i = 0; i < logs; i++)
        {
            float x = -1.3f + (i % 5) * 0.3f, y = 0.17f + (i / 5) * 0.3f;
            Piece(PrimitiveType.Cylinder, new Vector3(x, y, -1.1f), new Vector3(90f, 0f, 0f), new Vector3(0.32f, 0.85f, 0.32f), bark);
        }
        for (int i = 0; i < branches; i++)
            Piece(PrimitiveType.Cylinder, new Vector3(1.1f + (float)random.NextDouble() * 0.5f, 0.05f + i * 0.035f, -1.3f + (float)random.NextDouble() * 0.7f),
                  new Vector3(90f, (float)random.NextDouble() * 40f - 20f, 0f), new Vector3(0.09f, 0.75f, 0.09f), bark);
        for (int i = 0; i < stone; i++)
        {
            float a = (float)random.NextDouble() * Mathf.PI * 2f, r = (float)random.NextDouble() * 0.4f;
            Stone(new Vector3(-1.2f + Mathf.Cos(a) * r, 0.1f + i * 0.02f, 1.2f + Mathf.Sin(a) * r), 0.24f, random);
        }
        for (int i = 0; i < clay; i++)
            Tinted(Piece(PrimitiveType.Sphere, new Vector3(-0.4f + (i % 3) * 0.3f, 0.08f, 1.3f + (i / 3) * 0.25f), Vector3.zero,
                        new Vector3(0.22f, 0.13f, 0.22f), null), clayColor);
        for (int i = 0; i < grass; i++)
            Tinted(Piece(PrimitiveType.Cylinder, new Vector3(0.9f + (float)random.NextDouble() * 0.5f, 0.02f + i * 0.015f, 0.9f + (float)random.NextDouble() * 0.5f),
                        new Vector3((float)random.NextDouble() * 20f, (float)random.NextDouble() * 360f, 80f), new Vector3(0.02f, 0.35f, 0.02f), null), grassColor);

        box.center = new Vector3(0f, 0.35f, 0f);
        box.size = new Vector3(3.4f, 0.9f, 3.4f);
    }

    // A hollowed-log barrel with the water showing at its level. A Rain Barrel is a bigger one with a dark rim band.
    // The barrel art (structure_barrel_hd, 2026-12-01) bulges and narrows toward the top, so the water level
    // follows its inside: inner width as a fraction of the art's outer width, every tenth of its height.
    static readonly float[] BarrelArtInside = { 0.866f, 0.884f, 0.888f, 0.916f, 0.926f, 0.94f, 0.908f, 0.884f, 0.838f, 0.76f, 0.726f }; // the ninth narrowed for the rim (BarrelRimBuilder)
    const float BarrelArtExtraWidth = 0.048f; // the art is this much wider than the primitive barrel

    public static float BarrelArtInsideWidth(float width, float height, float y)
    {
        float h = Mathf.Clamp01(y / height) * (BarrelArtInside.Length - 1);
        int i = Mathf.Min((int)h, BarrelArtInside.Length - 2);
        return Mathf.Lerp(BarrelArtInside[i], BarrelArtInside[i + 1], h - i) * (width + BarrelArtExtraWidth);
    }

    void BuildBarrel()
    {
        bool rain = state.kind == PileKind.RainBarrel;
        float height = rain ? 1.1f : 0.95f;
        float width = rain ? 0.9f : 0.7f;
        Piece(PrimitiveType.Cylinder, new Vector3(0f, height / 2f, 0f), Vector3.zero, new Vector3(width, height / 2f, width), bark);
        if (rain) // the rim is drawn with the barrel, before the water (Wave 3 art: FramePieces counts the fixed pieces first)
            Tinted(Piece(PrimitiveType.Cylinder, new Vector3(0f, height - 0.03f, 0f), Vector3.zero, new Vector3(width + 0.04f, 0.03f, width + 0.04f), null),
                   new Color(0.16f, 0.12f, 0.08f));
        int capacity = WoodManager.Instance != null ? WoodManager.Instance.CapacityOf(state.kind) : 1;
        float fill = Mathf.Clamp01(state.Total / (float)Mathf.Max(1, capacity));
        if (fill > 0f)
        {
            float level = 0.08f + (height - 0.1f) * fill;
            float water = width - 0.08f;
            bool art = Resources.Load<GameObject>(ArtPrefix + ArtSwap.StructureId(state.kind)) != null;
            if (art)
                water = Mathf.Min(water, BarrelArtInsideWidth(width, height, level) - 0.02f);
            // With the art, the water is the bucket's dark glossy water (Mike, 2026-12-01: the plain disc caught the sky and read as white).
            Material wet = art ? Resources.Load<Material>(ArtPrefix + "tool_bucket_water") : null;
            GameObject surface = Piece(PrimitiveType.Cylinder, new Vector3(0f, level, 0f), Vector3.zero, new Vector3(water, 0.005f, water), wet);
            if (wet == null)
                Tinted(surface, new Color(0.22f, 0.3f, 0.34f));
        }
        box.center = new Vector3(0f, height / 2f, 0f);
        box.size = new Vector3(width + 0.05f, height, width + 0.05f);
    }

    // The Salt Barrel (SaltBarrelRules): a lidded barrel about 0.9 m tall, with two dark hoops. Its contents are kept out of sight under the lid.
    void BuildSaltBarrel()
    {
        const float height = 0.9f, width = 0.62f;
        Piece(PrimitiveType.Cylinder, new Vector3(0f, height / 2f, 0f), Vector3.zero, new Vector3(width, height / 2f, width), bark);
        Color hoop = new Color(0.12f, 0.1f, 0.08f);
        foreach (float y in new[] { 0.2f, height - 0.2f })
            Tinted(Piece(PrimitiveType.Cylinder, new Vector3(0f, y, 0f), Vector3.zero, new Vector3(width + 0.03f, 0.025f, width + 0.03f), null), hoop);
        Tinted(Piece(PrimitiveType.Cylinder, new Vector3(0f, height + 0.02f, 0f), Vector3.zero, new Vector3(width + 0.02f, 0.02f, width + 0.02f), bark),
               new Color(0.3f, 0.23f, 0.16f));
        box.center = new Vector3(0f, height / 2f, 0f);
        box.size = new Vector3(width + 0.1f, height + 0.1f, width + 0.1f);
    }

    // A standing frame with a peg for each kind of Tool stored (up to 6), filling left to right, top to bottom.
    void BuildRack()
    {
        const float height = 1.1f, width = 0.9f;
        Piece(PrimitiveType.Cube, new Vector3(0f, height / 2f, 0f), Vector3.zero, new Vector3(width, height, 0.06f), bark);
        foreach (Vector3 post in new[] { new Vector3(-width / 2f, 0f, 0f), new Vector3(width / 2f, 0f, 0f) })
            Piece(PrimitiveType.Cylinder, post + new Vector3(0f, 0.02f, 0.03f), Vector3.zero, new Vector3(0.05f, 0.02f, 0.05f), bark);

        int kinds = 0;
        foreach (WoodStack stack in state.contents)
            if (stack.count > 0)
                kinds++;
        kinds = Mathf.Min(kinds, 6);
        for (int i = 0; i < kinds; i++)
        {
            float x = -width / 2f + 0.18f + (i % 3) * (width - 0.36f) / 2f;
            float y = height - 0.22f - (i / 3) * 0.4f;
            Piece(PrimitiveType.Cylinder, new Vector3(x, y, 0.09f), new Vector3(90f, 0f, 0f), new Vector3(0.035f, 0.16f, 0.035f), bark);
        }
        box.center = new Vector3(0f, height / 2f, 0f);
        box.size = new Vector3(width + 0.3f, height + 0.1f, 0.5f);
    }

    // The Drying Rack: two posts and three rails, then the food hanging from the rails, one small piece for each batch (fresh pieces
    // reddish brown, dried ones darker), up to twelve.
    void BuildDryingRack()
    {
        const float width = 1.2f, height = 1.3f;
        foreach (float x in new[] { -width / 2f, width / 2f })
            Piece(PrimitiveType.Cylinder, new Vector3(x, height / 2f, 0f), Vector3.zero, new Vector3(0.06f, height / 2f, 0.06f), bark);
        float[] rails = { 0.55f, 0.9f, 1.25f };
        foreach (float y in rails)
            Piece(PrimitiveType.Cylinder, new Vector3(0f, y, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.035f, width / 2f, 0.035f), bark);

        int shown = 0;
        foreach (WoodStack stack in state.contents)
        {
            if (stack.count <= 0)
                continue;
            bool fresh = DryingRules.Dries(stack.itemId);
            for (int n = 0; n < stack.count && shown < 12; n++, shown++)
            {
                float x = -width / 2f + 0.15f + (shown % 4) * (width - 0.3f) / 3f;
                float y = rails[2 - (shown / 4)] - 0.09f;
                GameObject piece = Piece(PrimitiveType.Cube, new Vector3(x, y, 0f), Vector3.zero, new Vector3(0.1f, 0.14f, 0.03f), null);
                Tinted(piece, fresh ? new Color(0.45f, 0.16f, 0.12f) : new Color(0.24f, 0.13f, 0.08f));
            }
        }
        box.center = new Vector3(0f, height / 2f, 0f);
        box.size = new Vector3(width + 0.2f, height + 0.1f, 0.4f);
    }

    // A lidded box of split wood (the Food Cache) or an open, lighter-coloured bin (the Storage Bin).
    // The Pole Barn (slice B1a): PoleBarnVisuals draws it; E answers at the shelves along the back, from inside.
    void BuildPoleBarn()
    {
        PoleBarnVisuals.Build(transform, BarnSize, pieces);
        float w = BarnRules.Width(BarnSize), l = BarnRules.Length(BarnSize);
        box.center = new Vector3(0f, 1.1f, l / 2f - 0.55f);
        box.size = new Vector3(w * 0.8f, 2.2f, 0.7f);
    }

    // The Delivery Pad (slice D1): a 3 m square of gravel with a timber edge, and a pallet with a tarp over it while anything waits on it.
    void BuildDeliveryPad(System.Random random)
    {
        const float half = 1.5f;
        box.center = new Vector3(0f, 0.4f, 0f);
        box.size = new Vector3(half * 2f, 0.8f, half * 2f);
        // The Blender model (structure_deliverypad), its Load child shown while anything waits on the pad; the shapes below without it.
        GameObject prefab = Resources.Load<GameObject>(ArtPrefix + "structure_deliverypad");
        if (prefab != null)
        {
            GameObject art = Instantiate(prefab, transform, false);
            art.name = "PadArt";
            foreach (Collider c in art.GetComponentsInChildren<Collider>())
                Destroy(c);
            foreach (Transform t in art.GetComponentsInChildren<Transform>(true))
                if (t.name == "Load")
                    t.gameObject.SetActive(!state.IsEmpty);
            pieces.Add(art);
            return;
        }
        Tinted(Piece(PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(half * 2f, 0.04f, half * 2f), null), new Color(0.52f, 0.5f, 0.46f));
        foreach (float s in new[] { -1f, 1f })
        {
            Piece(PrimitiveType.Cube, new Vector3(s * half, 0.05f, 0f), Vector3.zero, new Vector3(0.1f, 0.1f, half * 2f + 0.1f), bark);
            Piece(PrimitiveType.Cube, new Vector3(0f, 0.05f, s * half), Vector3.zero, new Vector3(half * 2f + 0.1f, 0.1f, 0.1f), bark);
        }
        for (int i = 0; i < 10; i++)
        {
            float g = 0.42f + (float)random.NextDouble() * 0.1f;
            Tinted(Piece(PrimitiveType.Sphere, new Vector3(((float)random.NextDouble() - 0.5f) * 2.6f, 0.04f, ((float)random.NextDouble() - 0.5f) * 2.6f), Vector3.zero,
                         new Vector3(0.12f, 0.05f, 0.12f), null), new Color(g, g * 0.97f, g * 0.92f));
        }
        if (!state.IsEmpty)
        {
            float h = Mathf.Clamp(0.3f + state.Total / 200f, 0.3f, 1.4f);
            Piece(PrimitiveType.Cube, new Vector3(0f, 0.11f, 0f), Vector3.zero, new Vector3(1.2f, 0.14f, 1.0f), bark);
            Tinted(Piece(PrimitiveType.Cube, new Vector3(0f, 0.18f + h / 2f, 0f), Vector3.zero, new Vector3(1.15f, h, 0.95f), null), new Color(0.16f, 0.3f, 0.55f)); // the tarp over the load
        }
        box.center = new Vector3(0f, 0.4f, 0f);
        box.size = new Vector3(half * 2f, 0.8f, half * 2f);
    }

    void BuildBox(Vector3 size, float tint, bool lid)
    {
        GameObject body = Piece(PrimitiveType.Cube, new Vector3(0f, size.y / 2f, 0f), Vector3.zero, size, bark);
        if (tint != 1f)
            Tinted(body, new Color(0.27f * tint, 0.2f * tint, 0.14f * tint));
        if (lid)
            Piece(PrimitiveType.Cube, new Vector3(0f, size.y + 0.03f, 0f), new Vector3(0f, 0f, 2f), new Vector3(size.x + 0.08f, 0.06f, size.z + 0.08f), bark);
        else
            Tinted(Piece(PrimitiveType.Cube, new Vector3(0f, size.y - 0.01f, 0f), Vector3.zero, new Vector3(size.x - 0.1f, 0.02f, size.z - 0.1f), null),
                   new Color(0.08f, 0.06f, 0.05f)); // the dark inside of an open bin
        box.center = new Vector3(0f, size.y / 2f, 0f);
        box.size = new Vector3(size.x + 0.1f, size.y + 0.1f, size.z + 0.1f);
    }

    void Stone(Vector3 position, float size, System.Random random) => MakeStone(transform, position, size, random, pieces);

    // Pile stones (rock art, 2026-12-25): the small forest stones, Resources/Art/stone_pile_a and _b (the swap points, made by Homestead >
    // Art > Build Rock Art), upright and turned at random; a grey sphere as before when neither loads. Both ways draw the same four random
    // numbers, so a pile's layout is the same with or without the art. LoadArt is replaceable for tests.
    public const string PileStoneA = "Art/stone_pile_a", PileStoneB = "Art/stone_pile_b";
    public static System.Func<string, GameObject> LoadArt = Resources.Load<GameObject>;

    public static GameObject MakeStone(Transform parent, Vector3 position, float size, System.Random random, List<GameObject> pieces)
    {
        float a = (float)random.NextDouble(), b = (float)random.NextDouble(), c = (float)random.NextDouble(), d = (float)random.NextDouble();
        GameObject art = LoadArt(b < 0.5f ? PileStoneA : PileStoneB) ?? LoadArt(b < 0.5f ? PileStoneB : PileStoneA);
        GameObject stone;
        if (art != null)
        {
            stone = Instantiate(art, parent, false);
            stone.transform.localPosition = position;
            stone.transform.localRotation = Quaternion.Euler(0f, a * 360f, 0f);
            stone.transform.localScale = new Vector3(size * (0.8f + c * 0.5f), size, size);
        }
        else
        {
            stone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Collider collider = stone.GetComponent<Collider>();
            if (Application.isPlaying) Destroy(collider); else DestroyImmediate(collider);
            stone.transform.SetParent(parent, false);
            stone.transform.localPosition = position;
            stone.transform.localRotation = Quaternion.Euler(a * 360f, b * 360f, 0f);
            stone.transform.localScale = new Vector3(size * (0.8f + c * 0.5f), size * 0.6f, size);
            float g = 0.38f + d * 0.12f;
            Tinted(stone, new Color(g, g * 0.98f, g * 0.95f));
        }
        pieces.Add(stone);
        return stone;
    }

    // Bare earth: the real soil (DugEarthLook, 2026-12-27), or the flat colour without it.
    static void Earth(GameObject piece, Color color)
    {
        if (!DugEarthLook.Apply(piece, color))
            Tinted(piece, color);
    }

    // Loose earth in a heap (DugEarthLook.HeapMesh): 1 across and 1 high, its base on `position`, scaled to `size`.
    GameObject EarthHeap(Vector3 position, float yaw, Vector3 size, int variant, Color color)
    {
        GameObject heap = Piece(PrimitiveType.Cube, position, new Vector3(0f, yaw, 0f), size, null);
        heap.name = "Earth Heap";
        heap.GetComponent<MeshFilter>().sharedMesh = DugEarthLook.HeapMesh(variant);
        Earth(heap, color);
        return heap;
    }

    static void Tinted(GameObject piece, Color color)
    {
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", color);
        piece.GetComponent<MeshRenderer>().SetPropertyBlock(block);
    }

    GameObject Piece(PrimitiveType shape, Vector3 position, Vector3 euler, Vector3 scale, Material material)
    {
        GameObject piece = GameObject.CreatePrimitive(shape);
        Destroy(piece.GetComponent<Collider>());
        piece.transform.SetParent(transform, false);
        piece.transform.localPosition = position;
        piece.transform.localRotation = Quaternion.Euler(euler);
        piece.transform.localScale = scale;
        if (material != null)
            piece.GetComponent<MeshRenderer>().sharedMaterial = material;
        pieces.Add(piece);
        return piece;
    }
}
