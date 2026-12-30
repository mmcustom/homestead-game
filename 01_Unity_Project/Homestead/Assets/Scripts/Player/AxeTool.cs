using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// The Axe (Wood_Gathering_System.md, 2026-09-26), used from the equipped tool slot. Hold Attack while looking at a
// tree's trunk up close to swing: one blow every so often, each costing a little stamina and landing a chop. Enough
// blows and it comes down (WoodManager), leaving a wood pile — a broad hardwood takes about 10, a tall one about 13,
// bigger trees more, a shrub 3. Hunger and thirst slow the work (SurvivalManager.WorkEfficiency). Looking away from
// the tree keeps its blows for a moment, so a glance aside doesn't lose them.
//
// Firewood: swinging at a wood pile splits its Logs, then its Branches, into Firewood where they lie. Carried Logs and
// Branches split from the Inventory screen instead (a Split button while the Axe is carried) — a few seconds each,
// with the chopping sound, carrying on while the screen is open. One Log makes 5 Firewood (10 hours of fire), two
// Branches make 1. All numbers are Claude Code's first proposal, pending Mike's playtest.
//
// The other swung tools work the same way (2026-09-26): the Stone Pick Axe on South Ridge's rock outcrop, a Stone every
// 4 blows (Stone_Gathering_System.md, sfx_pickaxe), and the Primitive Shovel on a stump, dug out in 6 blows
// (Wood_Gathering_System.md, sfx_digging).
//
// The Primitive Axe (2026-09-26) is a stone head on a stick handle, a tier below the Axe: it does everything the Axe
// does, taking half as many blows again (a broad hardwood about 15 instead of 10) and splitting carried wood half as
// slowly again. Either one carried lets the Inventory split wood; the metal Axe is used when both are.
//
// The Wood Saw (Mike, 2026-10-31) is bought at the Trading Post, a step above the Axe: the same swing, 0.65 times the blows (a broad
// hardwood about 7 instead of 11) and 0.65 times the splitting time. Equipped it fells and splits at a pile; carried, the fastest of
// the Saw, Axe and Primitive Axe sets the Inventory's splitting speed (AxeRules). Later it is also the tool boards will need.
//
// The iron Shovel and iron Pick Axe (Metalworking M4, Mike 2026-11-04) are made at the Smithy and do everything the stone ones do in 0.75 times the blows (25% fewer) on every dig
// and mine: a Stone 4 -> 3, a stump 6 -> 4.5 (the 5th blow), Clay or Sand 4 -> 3, and the Well shaft and the new Outhouse pit by the same fraction. ToolRules lists which ids are a
// shovel or a pick axe; ironToolBlowFactor below is the tunable. The Axe and the Saw are untouched.
//
// Clay and Sand (Building_Housing_System.md's Small Cabin, 2026-09-26; Pottery P1, 2026-11-02): the Shovel also digs the creek and
// pond banks, with no placed deposit object. Clay comes from the wet bank (dry ground with water within PotteryRules.WetBankMetres of
// the aim point) and from the bed in shallow water (PotteryRules.WadeDigDepthMetres); Sand from the dry bank beyond that, out to
// bankReach. A ClayBank patch is optional and always gives Clay, but none are placed in the scene. Every water question goes through
// WaterAt (Animal.IsOverWater), and PotteryRules.DigFor decides from plain numbers. Banks run the whole length of the property's
// water, so unlike the one rock outcrop this never runs out.
[DefaultExecutionOrder(90)]
public class AxeTool : MonoBehaviour
{
    public const string AxeId = AxeRules.AxeId;
    public const string PrimitiveAxeId = AxeRules.PrimitiveAxeId;
    public const string SawId = AxeRules.SawId;
    public const string PickAxeId = "stone_pick_axe";
    public const string ShovelId = "shovel";

    [SerializeField] PlayerController player;

    [Header("Swinging")]
    [SerializeField, Min(0.5f)] float reach = 2.3f;
    [SerializeField, Min(0.1f)] float swingSeconds = 0.9f;
    [SerializeField, Min(0f)] float staminaPerSwing = 4f;

    [Header("Blows to fell (at size 1)")]
    [SerializeField, Min(1f)] float broadHardwoodBlows = 10f;
    [SerializeField, Min(1f)] float tallHardwoodBlows = 13f;
    [SerializeField, Min(1f)] float shrubBlows = 3f;

    [Tooltip("How many times the blows (and splitting time) the Primitive Axe needs, compared with the Axe.")]
    [SerializeField, Min(1f)] float primitiveAxeFactor = AxeRules.DefaultPrimitiveFactor;

    [Tooltip("How many times the blows (and splitting time) the Wood Saw needs, compared with the Axe: under 1, so it is faster.")]
    [SerializeField, Range(0.1f, 1f)] float sawFactor = AxeRules.DefaultSawFactor;

    [Header("Pick Axe and Shovel")]
    [Tooltip("How many times the blows an iron Shovel or iron Pick Axe needs, compared with the stone ones (every dig and mine): under 1, so it is faster. 0.75 is 25% fewer.")]
    [SerializeField, Range(0.1f, 1f)] float ironToolBlowFactor = ToolRules.DefaultIronToolBlowFactor;
    [SerializeField, Min(1)] int blowsPerStone = 4;
    [SerializeField, Min(1)] int blowsPerStump = 6;
    [SerializeField, Min(1)] int blowsPerClay = 4;
    [Tooltip("How close to the water's edge counts as bank, for digging Sand (metres); the wet bank, where Clay is, is PotteryRules.WetBankMetres.")]
    [SerializeField, Min(0.5f)] float bankReach = PotteryRules.BankReachMetres;

    [Header("Firewood")]
    [SerializeField, Min(1)] int firewoodPerLog = 5;
    [Tooltip("Branches it takes to make one Firewood.")]
    [SerializeField, Min(1)] int branchesPerFirewood = 2;
    [Tooltip("Blows at a wood pile to split one Log / one lot of Branches.")]
    [SerializeField, Min(1)] int blowsPerLog = 4, blowsPerBranches = 2;
    [Tooltip("Seconds to split one carried Log / one lot of carried Branches from the Inventory.")]
    [SerializeField, Min(0.1f)] float splitLogSeconds = 4f, splitBranchesSeconds = 2f;

    InputAction attack;
    InputAction alt;   // R (Player/InteractAlt): with the Shovel on open ground and nothing else in focus, heaps carried Dirt (free digging, 2026-12-27)
    float nextSwing;

    // The tree or pile being worked, and how far along.
    int treeIndex = -1;
    WoodPile pileTarget;
    Object otherTarget; // the outcrop or stump the Pick Axe or Shovel is working
    bool diggingBank; // the Shovel digging Clay out of a creek/pond bank, which has no target object of its own
    PotteryRules.Dig diggingKind; // what the Shovel is aimed at on the bank: patch, wet bank, creek bed or dry bank (Pottery P1)
    bool diggingGround; // the Shovel digging Dirt out of plain open ground (terrain digging, 2026-12-24)

    // The last water measurement (WaterAt, IsWetBank, IsCreekBank), kept while the aim point stays within MeasureMoveMetres of it so
    // a steady aim costs nothing; it is refreshed after MeasureSeconds anyway, so a waterline that moves under a standing player is followed.
    const float MeasureMoveMetres = 0.25f, MeasureSeconds = 1f;
    Vector3 measuredAt;
    float measuredTime = float.NegativeInfinity;
    WaterReading measuredWater;
    float measuredWaterline;

    // What the water is at a point: over it or not, the surface height, and how deep it is above the ground there (0 on dry ground).
    public struct WaterReading
    {
        public bool over;
        public float surface, depth;
    }
    float blows;
    float lastBlowTime;

    // Carried wood queued to split from the Inventory.
    class SplitJob
    {
        public ItemDefinition item;
        public int remaining;
    }
    readonly List<SplitJob> splits = new List<SplitJob>();
    float splitProgress, nextSplitChop;

    public static AxeTool Instance { get; private set; }

    void Awake()
    {
        if (player == null)
            player = GetComponent<PlayerController>();
        attack = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Attack") : null;
        alt = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/InteractAlt", false) : null;
    }

    void OnEnable() => Instance = this;
    void OnDisable()
    {
        if (Instance == this)
            Instance = null;
    }

    static string Equipped
    {
        get
        {
            InventoryManager inventory = InventoryManager.Instance;
            return inventory != null && inventory.EquippedTool != null ? inventory.EquippedTool.Id : null;
        }
    }

    // Any of the three felling tools in the pack lets the Inventory split wood.
    public static bool AxeCarried => InventoryManager.Instance != null &&
                                     (InventoryManager.Instance.Player.Has(AxeId) || InventoryManager.Instance.Player.Has(PrimitiveAxeId) ||
                                      InventoryManager.Instance.Player.Has(SawId));

    // The fastest felling tool in the pack sets the Inventory's splitting speed: 0 when none is carried.
    float CarriedFactor
    {
        get
        {
            InventoryManager inventory = InventoryManager.Instance;
            return inventory == null ? 0f : AxeRules.FastestCarried(inventory.Player.Has(AxeId), inventory.Player.Has(PrimitiveAxeId),
                                                                    inventory.Player.Has(SawId), primitiveAxeFactor, sawFactor);
        }
    }

    // The equipped tool's blows multiplier: 1 for the Axe, more for the Primitive Axe, less for the Wood Saw.
    float AxeFactor => AxeRules.FactorFor(Equipped, primitiveAxeFactor, sawFactor);

    // The iron Shovel and iron Pick Axe need ironToolBlowFactor times the blows of the stone ones (ToolRules.BlowsNeeded); the Axe and the Saw are not affected.
    // What one swing counts for on an action whose blow count is fixed elsewhere (a Well shaft, an Outhouse pit): the work efficiency over the factor.
    float DigSwing => ToolRules.SwingWeight(Efficiency, Equipped, ironToolBlowFactor);

    void Update()
    {
        UpdateSplitting();
        string equipped = Equipped;
        if (attack == null || !player.CanUseTools)
            return;
        if (ToolRules.IsDiggingTool(equipped))
        {
            UpdateDigging(ToolRules.IsPickAxe(equipped));
            return;
        }
        if (equipped == WoodManager.HammerId || equipped == CordlessRules.DriverId) // the Impact Driver builds like the Hammer (E3)
        {
            UpdateHammering();
            return;
        }
        if (equipped == CordlessRules.CircularSawId) // the Circular Saw cuts Lumber at a wood pile (E3)
        {
            UpdateCircularSaw();
            return;
        }
        if (equipped == TanningVatRules.DrawKnifeId)
        {
            UpdateDrawKnife();
            return;
        }
        if (!AxeRules.IsFellingTool(equipped))
            return;

        // The Wood Saw on a Saw Pit (Saw_Pit_Sawmill_and_Salt_Barrel.md 1): sawing Logs into Lumber, stroke by stroke.
        if (equipped == SawId && player.AimRaycast(reach, out RaycastHit pitHit))
        {
            PlacedStructure pit = pitHit.collider.GetComponentInParent<PlacedStructure>();
            if (pit != null && pit.State != null && pit.State.kind == PileKind.SawPit)
            {
                SawAtPit(pit, pitHit.point);
                return;
            }
        }

        // What the axe would hit: a wood pile, or the trunk of a standing tree.
        WoodPile pile = null;
        int tree = -1;
        Vector3 point = Vector3.zero;
        WoodManager wood = WoodManager.Instance;
        if (player.AimRaycast(reach, out RaycastHit hit))
        {
            point = hit.point;
            pile = hit.collider.GetComponentInParent<WoodPile>();
            if (pile != null && pile.State.IsRock)
                pile = null; // nothing to chop in a heap of stones
            if (pile == null && wood != null)
                tree = wood.FindTree(hit.point, 0.6f);
        }

        // Switching to something else starts its count again — unless it was only a glance away.
        bool same = (pile != null && pile == pileTarget) || (tree >= 0 && tree == treeIndex);
        if (!same && (pile != null || tree >= 0))
        {
            pileTarget = pile;
            treeIndex = tree;
            blows = 0f;
        }
        else if (!same && Time.time - lastBlowTime > 4f)
        {
            pileTarget = null;
            treeIndex = -1;
            blows = 0f;
        }

        if (pile != null)
            WorkPile(pile, point);
        else if (tree >= 0)
            WorkTree(wood, tree, point);
        else
            ToolStatus.ReportIdle($"{InventoryManager.Instance.EquippedTool.DisplayName} — hold click on a tree trunk to chop it down, or on a wood pile to split Firewood");
    }

    // The Pick Axe on the rock outcrop, or the Shovel on a stump or a creek/pond bank.
    void UpdateDigging(bool pick)
    {
        Object target = null;
        bool bank = false, ground = false;
        PotteryRules.Dig dig = PotteryRules.Dig.None;
        Vector3 point = Vector3.zero;
        trenchHere = (-1, -1);
        if (player.AimRaycast(reach, out RaycastHit hit))
        {
            point = hit.point;
            target = pick ? (Object)hit.collider.GetComponentInParent<RockDeposit>() : hit.collider.GetComponentInParent<Stump>();
            // A Well Site whose shaft is not dug yet (WellsAndOuthouses): the Shovel digs it, blow by blow.
            if (!pick && target == null)
            {
                PlacedStructure site = hit.collider.GetComponentInParent<PlacedStructure>();
                if (site != null && site.State != null && (WellsAndOuthouses.RequiresDig(site.State.kind) || site.State.kind == PileKind.GardenBed) && site.State.digProgress < 1f)
                    target = site;
                // A full Outhouse pit: the Shovel digs the new one the shack moves onto (WellsAndOuthouses.PitDigBlow).
                else if (site != null && site.State != null && site.State.kind == PileKind.Outhouse && WellsAndOuthouses.Instance != null &&
                         WellsAndOuthouses.Instance.PitFull(site.State))
                    target = site;
            }
            // A felled tree's wood pile sits right beside its stump and can be in the way: take a stump just behind it.
            if (!pick && target == null)
                foreach (Collider nearby in Physics.OverlapSphere(hit.point, 0.8f, ~0, QueryTriggerInteraction.Ignore))
                    if (nearby.TryGetComponent(out Stump stump))
                    {
                        target = stump;
                        break;
                    }
            // A staked trench (2026-12-27): its stretch on the line, or the open stretch the homesteader is down in, before anything else on the ground.
            if (!pick && target == null && Earthworks.Instance != null && Earthworks.Instance.TrenchAt(hit.point, out int tId, out int tStretch))
            {
                trenchHere = (tId, tStretch);
                ground = false;
            }
            else
                trenchHere = (-1, -1);
            // The bank and the shallows (PotteryRules.DigFor): Clay at a patch, at the wet bank and on the bed in shallow water; Sand up the bank.
            if (!pick && target == null && trenchHere.id < 0)
            {
                dig = DigAt(hit.point, hit.collider.GetComponentInParent<ClayBank>() != null);
                bank = PotteryRules.CanDig(dig);
            }
            // Plain open ground, last of all (terrain digging, 2026-12-24): Dirt, now and then with a Stone.
            if (!pick && target == null && !bank && trenchHere.id < 0)
                ground = DirtRules.IsOpenGround(hit.collider is TerrainCollider, dig != PotteryRules.Dig.None, NearestPileMetres(hit.point), GroundCuts.Blocks(hit.point));
        }

        bool trench = trenchHere.id >= 0;
        bool changed = target != otherTarget || bank != diggingBank || dig != diggingKind || ground != diggingGround || trenchHere != diggingTrench;
        if (changed && (target != null || bank || ground || trench))
        {
            otherTarget = target;
            diggingBank = bank;
            diggingKind = dig;
            diggingGround = ground;
            diggingTrench = trenchHere;
            blows = 0f;
        }
        else if (changed && Time.time - lastBlowTime > 4f)
        {
            otherTarget = null;
            diggingBank = false;
            diggingKind = PotteryRules.Dig.None;
            diggingGround = false;
            diggingTrench = (-1, -1);
            blows = 0f;
        }

        if (trench)
        {
            if (HeapWanted)
                FillTrench(trenchHere.id, trenchHere.stretch, point);
            else
                DigTrench(trenchHere.id, trenchHere.stretch, point);
            return;
        }

        if (target == null && !bank && !ground)
        {
            if (!pick && dig == PotteryRules.Dig.TooDeep)
                ToolStatus.Report(PotteryRules.DigText(dig)); // a prompt about what is under you, not an idle line
            else
                ToolStatus.ReportIdle(pick ? $"{InventoryManager.Instance.EquippedTool.DisplayName} — hold click on the rock outcrop on South Ridge to mine Stone" : PotteryRules.ShovelIdleText);
            return;
        }

        if (pick)
            MineStone(point);
        else if (target is Stump stump)
            DigStump(stump, point);
        else if (target is PlacedStructure site && site.State.kind == PileKind.Outhouse)
            DigPit(site, point);
        else if (target is PlacedStructure well)
            DigWell(well, point);
        else if (bank)
            DigBank(point, dig);
        else
        {
            // Free digging (2026-12-27): not beside anything built, a tree or water (EarthworksBlockers says why).
            string why = Earthworks.Instance != null ? EarthworksBlockers.Why(point) : null;
            if (why != null)
                ToolStatus.Report("Open ground - " + why);
            else if (HeapWanted)
                HeapGround(point);
            else
                DigGround(point);
        }
    }

    (int id, int stretch) trenchHere = (-1, -1), diggingTrench = (-1, -1);

    // The Shovel on a staked trench (2026-12-27): TrenchRules.Blows a stretch (the iron Shovel's factor applies), then its earth goes onto the spoil bank.
    void DigTrench(int id, int stretch, Vector3 point)
    {
        Earthworks works = Earthworks.Instance;
        TrenchSave trench = works != null ? works.TrenchById(id) : null;
        if (trench == null)
            return;
        float total = TrenchRules.Length(trench.Points);
        string head = trench.Kind == TrenchRules.Kind.Pipe ? "Trench (pipe)" : "Trench (cable)";
        if (trench.dug[stretch])
        {
            ToolStatus.Report(trench.filled[stretch] ? $"{head} - filled here, settling" : $"{head} - dug here; hold R to fill it back in");
            return;
        }
        float needed = ToolRules.BlowsNeeded(TrenchRules.Blows(trench.Kind), Equipped, ironToolBlowFactor);
        ToolStatus.Report($"Digging trench - {works.DugMetres(trench):0} of {total:0} m", blows > 0f ? blows / needed : -1f);
        if (!Swing(point, AudioManager.Instance != null ? (System.Action<Vector3>)AudioManager.Instance.PlayDig : null))
            return;
        blows += Efficiency;
        if (blows < needed)
            return;
        blows = 0f;
        if (works.DigStretch(id, stretch))
        {
            ToolEvents.JobFinished();
            ToolStatus.Flash($"Dug a metre of trench ({works.DugMetres(trench):0} of {total:0} m)");
        }
    }

    int emptyWarnTrench = -1, emptyWarnFrame;
    float emptyWarnTime = float.NegativeInfinity;

    // A cable trench, none of it filled yet, with no conduit in it: filling it would bury nothing (water lines in pipe trenches come later).
    public static bool FillNeedsWarning(TrenchSave t) =>
        t != null && t.Kind == TrenchRules.Kind.Cable && t.laid != "conduit" && !t.filled.Contains(true);

    // R with the Shovel on a dug stretch: filled back in at once from its spoil bank, then the pack.
    void FillTrench(int id, int stretch, Vector3 point)
    {
        Earthworks works = Earthworks.Instance;
        TrenchSave trench = works != null ? works.TrenchById(id) : null;
        if (trench == null)
            return;
        if (!trench.dug[stretch] || trench.filled[stretch])
        {
            ToolStatus.Report(trench.filled[stretch] ? "Trench - filled here, settling" : "Trench - not dug here yet");
            return;
        }
        // A power trench with nothing laid in it asks first (Playtest A, Mike: one was filled empty without a word): a fresh R press within a few
        // seconds of the warning fills it anyway.
        if (FillNeedsWarning(trench))
        {
            bool fresh = alt != null && alt.WasPressedThisFrame();
            bool confirmed = emptyWarnTrench == id && Time.time - emptyWarnTime < 8f && fresh && Time.frameCount > emptyWarnFrame;
            if (!confirmed)
            {
                if (emptyWarnTrench != id || Time.time - emptyWarnTime >= 8f)
                {
                    emptyWarnTrench = id;
                    emptyWarnTime = Time.time;
                    emptyWarnFrame = Time.frameCount;
                }
                ToolStatus.Flash("Nothing is laid in this power trench yet (E on a stake lays the conduit). Press R again to fill it in empty.", 4f);
                return;
            }
        }
        ToolStatus.Report("Filling the trench");
        if (!Swing(point, AudioManager.Instance != null ? (System.Action<Vector3>)AudioManager.Instance.PlayDig : null, alt))
            return;
        if (works.FillStretch(id, stretch, out string why))
            ToolStatus.Flash("Filled a metre of trench back in");
        else if (why != null)
            ToolStatus.Flash("Trench - " + why);
    }

    // R held with the Shovel on open ground, the click not, and nothing else in focus for R to act on.
    bool HeapWanted => alt != null && alt.IsPressed() && (attack == null || !attack.IsPressed()) && (player == null || player.Focus == null);

    // R with the Shovel on open ground (free digging, 2026-12-27): one carried Dirt a blow heaps the ground there (Earthworks.TryBuild), up to 2 m.
    // The Dirt is spent only when the ground rises.
    void HeapGround(Vector3 point)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null || Earthworks.Instance == null)
            return;
        if (inventory.Player.Count(DirtRules.DirtId) <= 0)
        {
            ToolStatus.Report("Open ground - " + DirtRules.NeedsDirt);
            return;
        }
        ToolStatus.Report("Heaping Dirt");
        if (!Swing(point, AudioManager.Instance != null ? (System.Action<Vector3>)AudioManager.Instance.PlayDig : null, alt))
            return;
        if (!Earthworks.Instance.TryBuild(point))
        {
            ToolStatus.Flash(Earthworks.Instance.LastRefusal ?? DirtRules.AtTheLimitUp);
            return;
        }
        inventory.RemoveFromPlayer(DirtRules.DirtId, 1);
        ToolStatus.Flash("Heaped a Dirt");
    }

    // How far the nearest pile or building is from a point (metres; far when there are none).
    static float NearestPileMetres(Vector3 point)
    {
        WoodManager wood = WoodManager.Instance;
        float best = float.MaxValue;
        if (wood == null)
            return best;
        foreach (WoodPileState pile in wood.Piles)
        {
            float dx = pile.position.x - point.x, dz = pile.position.z - point.z, d = dx * dx + dz * dz;
            if (d < best)
                best = d;
        }
        return Mathf.Sqrt(best);
    }

    // The Shovel on plain open ground (terrain digging, 2026-12-24; Mike: "do both"): DirtRules.GroundBlowsPerDirt blows a Dirt, and one Dirt in about
    // eight turns up a Stone with it. Into the pack, or dropped beside the homesteader when the pack is full.
    void DigGround(Vector3 point)
    {
        InventoryManager inventory = InventoryManager.Instance;
        WoodManager wood = WoodManager.Instance;
        if (inventory == null || ItemDatabase.Get(DirtRules.DirtId) == null)
            return;
        float dirtBlows = ToolRules.BlowsNeeded(DirtRules.GroundBlowsPerDirt, Equipped, ironToolBlowFactor);
        bool carrying = inventory.Player.Count(DirtRules.DirtId) > 0;
        ToolStatus.Report(blows > 0f ? "Digging up Dirt" : carrying ? "Open ground - hold click to dig up Dirt, hold R to heap Dirt" : "Open ground - hold click to dig up Dirt",
                          blows > 0f ? blows / dirtBlows : -1f);
        if (!Swing(point, AudioManager.Instance != null ? (System.Action<Vector3>)AudioManager.Instance.PlayDig : null))
            return;
        blows += Efficiency;
        if (blows < dirtBlows)
            return;
        // Free digging (2026-12-27): the Dirt comes out of the ground, which goes down with it; none once it is as deep as it may go.
        if (Earthworks.Instance != null && !Earthworks.Instance.TryDig(point))
        {
            blows = 0f;
            ToolStatus.Flash(Earthworks.Instance.LastRefusal ?? DirtRules.AtTheLimitDown);
            return;
        }
        ToolEvents.JobFinished();

        blows = 0f;
        groundDirtDug++;
        bool stone = DirtRules.StoneWith(groundDirtDug, GroundStoneSeed);
        KeepDug(inventory, wood, DirtRules.DirtId);
        if (stone)
            KeepDug(inventory, wood, WoodManager.StoneId);
        ToolStatus.Flash(stone ? "Dug up a Dirt - and a Stone with it" : "Dug up a Dirt");
    }

    int groundDirtDug;              // the open-ground Dirt dug this session, for StoneWith
    const int GroundStoneSeed = 7919;

    // What the Shovel digs up from open ground: into the pack, or, when it won't fit, onto a Dirt Heap on undug ground beside the hole (playtest,
    // 2026-12-29: dropped at the homesteader's feet it lay down in the hole and stopped the Shovel as "something built"). Heaps within 2 m take it.
    void KeepDug(InventoryManager inventory, WoodManager wood, string itemId)
    {
        ItemDefinition item = ItemDatabase.Get(itemId);
        if (item != null && inventory.Player.SpaceFor(item) > 0)
        {
            inventory.AddToPlayer(itemId, 1);
            return;
        }
        if (wood == null)
            return;
        Earthworks works = Earthworks.Instance;
        Terrain ground = Terrain.activeTerrain;
        Vector3 at = player.transform.position;
        var spot = DirtRules.SpillSpot(at.x, at.z, player.transform.eulerAngles.y,
            (x, z) => works != null && works.NearestPoint(new Vector3(x, 0f, z), out int px, out int pz) && works.ChangeAt(px, pz) < -0.01f);
        if (!spot.HasValue || ground == null)
        {
            Keep(inventory, wood, itemId);
            return;
        }
        var heapAt = new Vector3(spot.Value.x, 0f, spot.Value.z);
        heapAt.y = ground.SampleHeight(heapAt) + ground.transform.position.y;
        WoodPileState heap = null;
        foreach (WoodPileState p in wood.Piles)
            if (p.kind == PileKind.DirtHeap && (new Vector2(p.position.x - heapAt.x, p.position.z - heapAt.z)).magnitude <= 2f)
            {
                heap = p;
                break;
            }
        if (heap == null)
            heap = wood.PlaceByCrew(PileKind.DirtHeap, heapAt, player.transform.eulerAngles.y);
        if (heap == null)
        {
            Keep(inventory, wood, itemId);
            return;
        }
        heap.Add(itemId, 1);
        wood.NotifyChanged(heap);
    }

    // One of an item into the pack, or on the ground beside the homesteader when it won't fit.
    void Keep(InventoryManager inventory, WoodManager wood, string itemId)
    {
        ItemDefinition item = ItemDatabase.Get(itemId);
        if (item != null && inventory.Player.SpaceFor(item) > 0)
            inventory.AddToPlayer(itemId, 1);
        else if (wood != null)
            wood.DropPile(player.transform.position + player.transform.forward * 0.8f, itemId, 1);
    }

    // The Hammer on a fully stocked staged site (Well, Outhouse, Water Barrel, Rain Barrel or Food Cache Site, or the Small Cabin site):
    // hold click and each blow advances the site a little (WellsAndOuthouses.BuildBlow), the way the Shovel digs the
    // Well shaft. At the end the site becomes the finished structure in place. Progress is saved on the site, so walking away and
    // coming back (or saving) keeps it. It uses the same swing timing, stamina and Efficiency as the other tools, with the chop sound.
    void UpdateHammering()
    {
        WellsAndOuthouses rules = WellsAndOuthouses.Instance;
        WoodManager wood = WoodManager.Instance;
        if (rules == null || wood == null)
            return;

        WoodPileState state = null;
        Vector3 point = Vector3.zero;
        if (player.AimRaycast(reach, out RaycastHit hit))
        {
            point = hit.point;
            PlacedStructure placed = hit.collider.GetComponentInParent<PlacedStructure>();
            WoodPile pile = placed == null ? hit.collider.GetComponentInParent<WoodPile>() : null;
            // A laid-out fence section or gate (Fence_Layout_and_Supply.md): built from the pack, a Fence Supply or a Pole Barn near it.
            // A piece of a modular building going up (docs/superpowers/specs/2026-12-11-modular-buildings-design.md): each piece is hammered in on its own.
            BlueprintPieceView pieceView = hit.collider.GetComponentInParent<BlueprintPieceView>();
            // On a site going up, or a finished cabin's add-on pieces (the stone fireplace, 2026-12-19).
            if (pieceView != null && pieceView.Site != null && WoodManager.IsModularCabin(pieceView.Site.kind))
            {
                HammerBlueprintPiece(wood, pieceView, point);
                return;
            }
            if (placed != null && placed.State != null && WoodManager.IsFenceSite(placed.State.kind))
            {
                HammerFenceSite(wood, placed.State, point);
                return;
            }
            if (placed != null && placed.State != null && WellsAndOuthouses.IsStagedSite(placed.State.kind))
                state = placed.State;
            else if (pile != null && pile.State != null && pile.State.kind == PileKind.CabinSite)
                state = pile.State;
        }
        if (state == null)
        {
            ToolStatus.ReportIdle("Hammer - stock a building site with its materials, then hold click on it to build it");
            return;
        }

        bool cabin = state.kind == PileKind.CabinSite;
        string name = WoodManager.PileName(state.kind);
        if (state.jobItem == BarnRules.CrewMarker)
        {
            ToolStatus.Report(BarnRules.CrewHasIt);
            return;
        }
        string needs = cabin ? wood.SiteNeeds(state) : WellsAndOuthouses.SiteNeeds(state);
        if (needs != null)
        {
            ToolStatus.Report($"{name} - still needs {needs}");
            return;
        }

        ToolStatus.Report(state.buildProgress > 0f ? $"Building the {name}" : $"{name} - hold click with the Hammer to build it", state.buildProgress > 0f ? state.buildProgress : -1f);
        if (!Swing(point))
            return;

        bool finished = rules.BuildBlow(state, Efficiency * (Equipped == CordlessRules.DriverId ? CordlessRules.DriverBuildFactor : 1f));
        if (!finished)
            return; // the prompts read the saved progress directly
        ToolEvents.JobFinished();

        if (cabin)
        {
            if (wood.CompleteCabin(player))
                ToolStatus.Flash("Small Cabin built — you can sleep in it, and its hearth is ready for Firewood.");
            else
                state.buildProgress = 0.99f; // CompleteCabin refused (the site is out of its own reach): try again next blow
            return;
        }
        string message = WellsAndOuthouses.FinishedMessageFor(state);
        if (rules.FinishSite(state))
            ToolStatus.Flash(message);
    }

    // The Hammer on one piece of a blueprint site: once its step is open and it is fully stocked, BlueprintRules.Blows build it, and the last
    // required piece turns the site into its finished building (WoodManager.CompleteBlueprint).
    void HammerBlueprintPiece(WoodManager wood, BlueprintPieceView view, Vector3 point)
    {
        WoodPileState site = view.Site;
        BuildingBlueprint bp = wood.BlueprintOf(site);
        BlueprintPiece piece = wood.BlueprintPieceOf(site, view.PieceId);
        BlueprintPieceState state = BlueprintRules.StateFor(site.blueprintPieces, view.PieceId);
        if (piece == null || state == null)
            return;
        if (state.built)
        {
            ToolStatus.Report($"{piece.name} - built");
            return;
        }
        if (!BlueprintRules.StepOpen(bp, site.blueprintPieces, piece))
        {
            ToolStatus.Report(BlueprintRules.NotYet(bp, piece, site.blueprintPieces));
            return;
        }
        if (!BlueprintRules.FullyStocked(piece, state))
        {
            var needs = new System.Collections.Generic.List<string>();
            foreach (BlueprintCost c in piece.cost)
            {
                int n = BlueprintRules.StillNeeds(piece, state, c.itemId);
                if (n > 0)
                    needs.Add($"{n} {ItemDatabase.Get(c.itemId)?.DisplayName ?? c.itemId}");
            }
            ToolStatus.Report($"{piece.name} - still needs {string.Join(", ", needs)}");
            return;
        }
        ToolStatus.Report(state.progress > 0f ? $"Building the {piece.name}" : $"{piece.name} - hold click with the Hammer to build it", state.progress > 0f ? state.progress : -1f);
        if (!Swing(point))
            return;
        if (!wood.BlueprintBlow(site, view.PieceId, Efficiency * (Equipped == CordlessRules.DriverId ? CordlessRules.DriverBuildFactor : 1f)))
            return;
        ToolEvents.JobFinished();
        if (wood.CompleteBlueprint(site))
            ToolStatus.Flash("Small Cabin built - you can sleep in it. Add a fireplace or a heater to warm it.");
        else if (wood.CompleteFireplace(site))   // the stone fireplace's last piece (2026-12-19): its fire is ready
            ToolStatus.Flash(FireplaceRules.Built, 5f);
        else
            ToolStatus.Flash($"{piece.name} built.");
    }

    // The Hammer on a Fence Site: its materials are taken on the first blow (WoodManager.FenceBlow), FenceRules.SectionBlows or GateBlows build it,
    // and it becomes the panel or gate in place.
    void HammerFenceSite(WoodManager wood, WoodPileState site, Vector3 point)
    {
        string name = WoodManager.FenceSiteName(site);
        float length = FenceRules.LengthOf(WoodManager.SiteTypeOf(site), site.jobHours);
        if (site.buildProgress <= 0f)
        {
            string needs = wood.FenceSiteNeeds(site);
            if (needs != null)
            {
                ToolStatus.Report($"{name} - {WoodManager.FenceNeedText(needs)}");
                return;
            }
        }
        ToolStatus.Report(site.buildProgress > 0f ? $"Building the {name}" : $"{name} ({length:0.0} m) - hold click with the Hammer to build", site.buildProgress > 0f ? site.buildProgress : -1f);
        if (!Swing(point))
            return;
        FenceRules.Type type = WoodManager.SiteTypeOf(site);
        if (!wood.FenceBlow(site, Efficiency * (Equipped == CordlessRules.DriverId ? CordlessRules.DriverBuildFactor : 1f)))
            return;
        ToolEvents.JobFinished();
        if (wood.CompleteFenceSite(site))
            ToolStatus.Flash($"{FenceRules.Name(type)} built.");
    }

    // The Shovel on a full Outhouse pit: hold click, a blow every interval (real time only, the usual swing stamina) until the new pit is
    // dug, then the shack moves onto it. Progress is saved on the Outhouse, so walking away keeps it. Only where a new pit is allowed.
    void DigPit(PlacedStructure outhouse, Vector3 point)
    {
        WoodPileState state = outhouse.State;
        WellsAndOuthouses rules = WellsAndOuthouses.Instance;
        if (rules == null || state == null)
            return;
        if (!outhouse.FindNewPitSpot(out Vector3 chosen))
        {
            ToolStatus.Report("No room to dig a new pit here - dismantle it and build the outhouse somewhere else");
            return;
        }

        ToolStatus.Report(state.digProgress > 0f ? "Digging a new pit" : "Outhouse - hold click to dig a new pit", state.digProgress > 0f ? state.digProgress : -1f);
        if (!Swing(point, AudioManager.Instance != null ? (System.Action<Vector3>)AudioManager.Instance.PlayDig : null))
            return;

        if (rules.PitDigBlow(state, DigSwing))
        {
            ToolEvents.JobFinished();
            otherTarget = null;
            outhouse.MoveToNewPit(chosen);
            ToolStatus.Flash("Dug a new pit and moved the outhouse over it - good for another season", 4f);
        }
    }

    // The Shovel on a Well Site's shaft: each blow advances the dig (WellsAndOuthouses.DigBlow). It takes real time only, no clock jump,
    // and a half-dug shaft stays half dug (saved on the site).
    void DigWell(PlacedStructure site, Vector3 point)
    {
        WoodPileState state = site.State;
        WellsAndOuthouses rules = WellsAndOuthouses.Instance;
        if (rules == null || state == null)
            return;

        bool cellar = state.kind == PileKind.RootCellarSite, sawPit = state.kind == PileKind.SawPitSite, bed = state.kind == PileKind.GardenBed, vat = state.kind == PileKind.TanningVatSite;
        bool raised = bed && (state.cropFlags & GardenRules.FlagRaised) != 0; // a Raised Bed's frame is filled with soil, not dug (GB2)
        ToolStatus.Report(state.digProgress > 0f ? (cellar ? "Digging out the cellar" : sawPit ? "Digging the saw pit" : raised ? "Filling the raised bed" : bed ? "Digging the garden bed" : vat ? "Digging the vat pit" : "Digging the well shaft")
                                                 : (cellar ? "Root Cellar site - hold click to dig it out" : sawPit ? "Saw Pit site - hold click to dig the trench" : raised ? "Raised Bed - hold click to fill it with soil" : bed ? "Garden Bed - hold click to dig it" : vat ? "Tanning Vat site - hold click to dig the pit" : "Well site - hold click to dig the shaft"),
                          state.digProgress > 0f ? state.digProgress : -1f);
        // A Raised Bed is filled with Dirt the homesteader carries, a quarter of the fill each (terrain digging, 2026-12-24): none carried, no blow.
        InventoryManager inventory = InventoryManager.Instance;
        int dirtCarried = raised && inventory != null ? inventory.Player.Count(DirtRules.DirtId) : 0;
        if (raised && dirtCarried <= 0 && GardenRules.RaisedDirtDue(state.digProgress, Mathf.Min(1f, state.digProgress + 0.0002f)) > 0)
        {
            ToolStatus.Report(GardenRules.RaisedNeedsDirt);
            return;
        }
        if (!Swing(point, AudioManager.Instance != null ? (System.Action<Vector3>)AudioManager.Instance.PlayDig : null))
            return;

        float swing = DigSwing;
        float before = state.digProgress;
        bool finished = rules.DigBlow(state, swing);
        if (raised)
        {
            int due = GardenRules.RaisedDirtDue(before, state.digProgress);
            if (due > dirtCarried)
            {
                state.digProgress = before; // not enough Dirt for this much more: the blow fills nothing
                ToolStatus.Report(GardenRules.RaisedNeedsDirt);
                return;
            }
            if (due > 0)
                inventory.RemoveFromPlayer(DirtRules.DirtId, due);
        }
        rules.AddDigYield(state, before, state.digProgress); // terrain digging: a Root Cellar's earth and stones heap up beside it
        otherTarget = finished ? null : otherTarget;
        if (finished)
        {
            ToolEvents.JobFinished();
            ToolStatus.Banner(cellar ? RootCellarRules.DugBanner : sawPit ? SawPitRules.DugBanner : raised ? GardenRules.RaisedFilledBanner : bed ? GardenRules.DugBanner : vat ? TanningVatRules.DugBanner : "The shaft is dug, its earth on the Dirt Heap beside it - line it with Stone (R stores Stone you carry).", 6f);
            WoodManager.Instance.NotifyChanged(state);
        }
        else if (before <= 0f || Mathf.FloorToInt(state.digProgress * 10f) != Mathf.FloorToInt(before * 10f))
        {
            WoodManager.Instance.NotifyChanged(state); // the visible shaft deepens a tenth at a time; the first blow opens a cellar's hole (GroundCuts)
        }
    }

    // The Draw Knife (Mike, 2026-11-25): held click on a Saw Pit with a Log still in its bark strips it, a stroke a pull, TanningVatRules.StripStrokes a Log.
    // The Log stays on the pit as a Peeled Log and its Tanbark is stacked beside it for E. The strokes so far are the pit's buildProgress (saved).
    void UpdateDrawKnife()
    {
        if (player.AimRaycast(reach, out RaycastHit hit))
        {
            PlacedStructure pit = hit.collider.GetComponentInParent<PlacedStructure>();
            if (pit != null && pit.State != null && pit.State.kind == PileKind.SawPit)
            {
                StripAtPit(pit, hit.point);
                return;
            }
        }
        ToolStatus.ReportIdle(TanningVatRules.NeedsDrawKnife);
    }

    void StripAtPit(PlacedStructure pit, Vector3 point)
    {
        WoodPileState state = pit.State;
        if (state.Count(SawPitRules.LogsId) <= 0)
        {
            ToolStatus.ReportIdle(state.Count(SawPitRules.PeeledLogId) > 0 ? "The Logs on the pit are already peeled - saw them with the Wood Saw"
                                                                            : "Lay Logs on the pit (R) to strip their bark");
            return;
        }
        ToolStatus.Report(state.buildProgress > 0f ? "Stripping bark" : "Saw Pit - hold click to strip a Log's bark", state.buildProgress > 0f ? SawPitRules.StripProgress(state.buildProgress) : -1f);
        if (!Swing(point))
            return;
        state.buildProgress = SawPitRules.AfterStripStroke(state.buildProgress, DigSwing, out bool logDone);
        if (logDone)
        {
            state.Take(SawPitRules.LogsId, 1);
            state.Add(SawPitRules.PeeledLogId, 1, 0);
            state.Add(SawPitRules.TanbarkId, TanningVatRules.TanbarkPerLog, 0);
            ToolEvents.JobFinished();
            ToolStatus.Banner(SawPitRules.Stripped(state.Count(SawPitRules.TanbarkId)), 4f);
            WoodManager.Instance.NotifyChanged(state);
        }
    }

    // One stroke of the Wood Saw on a Saw Pit holding at least two Logs: every pair of Logs takes SawPitRules.StrokesPerPair strokes and becomes
    // 3 Lumber stacked beside the pit. The strokes so far are the pit's jobHours (saved), so sawing can stop and carry on later. Peeled Logs are sawn first.
    void SawAtPit(PlacedStructure pit, Vector3 point)
    {
        WoodPileState state = pit.State;
        int logs = state.Count(SawPitRules.LogsId) + state.Count(SawPitRules.PeeledLogId);
        if (!SawPitRules.CanSaw(logs))
        {
            ToolStatus.ReportIdle(SawPitRules.Prompt(logs, state.Count(SawPitRules.LumberId), state.jobHours, true));
            return;
        }
        ToolStatus.Report(state.jobHours > 0f ? "Sawing Logs into Lumber" : "Saw Pit - hold click to saw", state.jobHours > 0f ? SawPitRules.Progress(state.jobHours) : -1f);
        if (!Swing(point))
            return;
        float before = state.jobHours;
        state.jobHours = SawPitRules.AfterStroke(state.jobHours, DigSwing, out bool pairDone);
        if (pairDone)
        {
            int peeled = Mathf.Min(SawPitRules.LogsPerPair, state.Count(SawPitRules.PeeledLogId));
            if (peeled > 0)
                state.Take(SawPitRules.PeeledLogId, peeled);
            if (SawPitRules.LogsPerPair - peeled > 0)
                state.Take(SawPitRules.LogsId, SawPitRules.LogsPerPair - peeled);
            state.Add(SawPitRules.LumberId, SawPitRules.LumberPerPair, 0);
            ToolEvents.JobFinished();
            ToolStatus.Banner(SawPitRules.PairDone(state.Count(SawPitRules.LumberId)), 4f);
            WoodManager.Instance.NotifyChanged(state);
        }
        else if (Mathf.FloorToInt(SawPitRules.Progress(state.jobHours) * 5f) != Mathf.FloorToInt(SawPitRules.Progress(before) * 5f))
        {
            WoodManager.Instance.NotifyChanged(state); // the cut shows along the log a fifth at a time
        }
    }

    // THE one place the dig rule asks about water: is the point over it, the surface height there, and how deep it is above the ground
    // (Animal.IsOverWater reads the Water layer, so a water surface that rises and falls, or a replaced water plane on that layer, is
    // followed with no other change; IsOverWater itself says dry when the water is within 5 cm of the ground).
    static WaterReading WaterAt(Vector3 point)
    {
        if (!Animal.IsOverWater(point, out float surface))
            return default;
        Terrain terrain = Terrain.activeTerrain;
        float ground = terrain != null ? terrain.SampleHeight(point) + terrain.transform.position.y : surface;
        return new WaterReading { over = true, surface = surface, depth = Mathf.Max(0f, surface - ground) };
    }

    // What the Shovel finds at the aim point. Measured again only when the aim moves MeasureMoveMetres or MeasureSeconds pass.
    PotteryRules.Dig DigAt(Vector3 point, bool onClayPatch)
    {
        if (onClayPatch)
            return PotteryRules.DigFor(true, false, 0f, float.PositiveInfinity);

        Vector3 moved = point - measuredAt;
        moved.y = 0f;
        if (Time.time - measuredTime >= MeasureSeconds || moved.sqrMagnitude > MeasureMoveMetres * MeasureMoveMetres)
        {
            measuredAt = point;
            measuredTime = Time.time;
            measuredWater = WaterAt(point);
            measuredWaterline = measuredWater.over ? 0f
                : IsWetBank(point) ? PotteryRules.WetBankMetres
                : IsCreekBank(point) ? PotteryRules.BankReachMetres
                : float.PositiveInfinity;
        }
        return PotteryRules.DigFor(false, measuredWater.over, measuredWater.depth, measuredWaterline);
    }

    // Whether any of 8 probes on a ring of this radius around a dry point is over water.
    bool WaterOnRing(Vector3 point, float radius)
    {
        const int rays = 8;
        for (int i = 0; i < rays; i++)
        {
            float angle = i * (360f / rays) * Mathf.Deg2Rad;
            if (WaterAt(point + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius).over)
                return true;
        }
        return false;
    }

    // Dry ground with water within PotteryRules.WetBankMetres: two rings, at 1 m and 2 m, so a narrow creek tip is not missed.
    bool IsWetBank(Vector3 point) => WaterOnRing(point, PotteryRules.InnerProbeMetres) || WaterOnRing(point, PotteryRules.WetBankMetres);

    // Dry ground close enough to the water's edge in some direction to count as a bank: a ring at bankReach. (Both ring tests are for a
    // point already known to be dry.)
    bool IsCreekBank(Vector3 point) => WaterOnRing(point, bankReach);

    // The Shovel on the bank or the bed in shallow water: Clay at a patch, the wet bank or the creek bed, Sand up the dry bank, with the same four blows.
    void DigBank(Vector3 point, PotteryRules.Dig dig)
    {
        bool sand = PotteryRules.GivesSand(dig);
        string what = PotteryRules.DigName(dig);
        string itemId = sand ? PotteryRules.SandId : WoodManager.ClayId;
        InventoryManager inventory = InventoryManager.Instance;
        ItemDefinition item = ItemDatabase.Get(itemId);
        if (inventory == null || item == null || inventory.Player.SpaceFor(item) <= 0)
        {
            ToolStatus.Report($"{PotteryRules.PlaceName(dig)} - no room to carry more {what}");
            return;
        }

        float clayBlows = ToolRules.BlowsNeeded(blowsPerClay, Equipped, ironToolBlowFactor);
        ToolStatus.Report(blows > 0f ? PotteryRules.DiggingText(dig) : PotteryRules.DigText(dig),
                          blows > 0f ? blows / clayBlows : -1f);
        if (!Swing(point, AudioManager.Instance != null ? (System.Action<Vector3>)AudioManager.Instance.PlayDig : null))
            return;
        blows += Efficiency;
        if (blows < clayBlows)
            return;
        ToolEvents.JobFinished();

        blows = 0f;
        inventory.AddToPlayer(itemId, 1);
        ToolStatus.Flash(PotteryRules.DugText(dig));
    }

    void MineStone(Vector3 point)
    {
        StoneManager stone = StoneManager.Instance;
        InventoryManager inventory = InventoryManager.Instance;
        if (stone == null || stone.DepositRemaining <= 0)
        {
            ToolStatus.Report("The outcrop is worked out — no more loose rock to break off");
            return;
        }
        ItemDefinition item = ItemDatabase.Get(WoodManager.StoneId);
        if (inventory == null || item == null || inventory.Player.SpaceFor(item) <= 0)
        {
            ToolStatus.Report("Rock Outcrop — no room to carry more Stone");
            return;
        }

        float stoneBlows = ToolRules.BlowsNeeded(blowsPerStone, Equipped, ironToolBlowFactor);
        ToolStatus.Report(blows > 0f ? "Breaking off Stone" : $"Rock Outcrop — hold click to mine Stone  ({stone.DepositRemaining} left)",
                          blows > 0f ? blows / stoneBlows : -1f);
        if (!Swing(point, AudioManager.Instance != null ? (System.Action<Vector3>)AudioManager.Instance.PlayPickaxe : null))
            return;
        blows += Efficiency;
        if (blows < stoneBlows)
            return;
        ToolEvents.JobFinished();

        blows = 0f;
        if (stone.TakeFromDeposit())
        {
            inventory.AddToPlayer(WoodManager.StoneId, 1);
            ToolStatus.Flash($"Broke off a Stone  ({stone.DepositRemaining} left in the outcrop)");
        }
    }

    void DigStump(Stump stump, Vector3 point)
    {
        float stumpBlows = ToolRules.BlowsNeeded(blowsPerStump, Equipped, ironToolBlowFactor);
        ToolStatus.Report(blows > 0f ? "Digging out the stump" : "Stump — hold click to dig it out", blows > 0f ? blows / stumpBlows : -1f);
        if (!Swing(point, AudioManager.Instance != null ? (System.Action<Vector3>)AudioManager.Instance.PlayDig : null))
            return;
        blows += Efficiency;
        if (blows < stumpBlows)
            return;
        ToolEvents.JobFinished();

        blows = 0f;
        otherTarget = null;
        if (WoodManager.Instance != null)
            WoodManager.Instance.RemoveStump(stump.TreeIndex);
        ToolStatus.Flash("Dug the stump out — its roots make a Firewood");
    }

    // The Circular Saw (E3) at a wood pile: CordlessRules.LogsPerCut Logs become LumberPerCut Lumber in CutBlows cuts, left in the pile.
    void UpdateCircularSaw()
    {
        WoodPile pile = null;
        Vector3 point = Vector3.zero;
        if (player.AimRaycast(reach, out RaycastHit hit))
        {
            point = hit.point;
            pile = hit.collider.GetComponentInParent<WoodPile>();
            if (pile != null && pile.State.IsRock)
                pile = null;
        }
        if (pile == null)
        {
            ToolStatus.ReportIdle($"Circular Saw - hold click on a wood pile to cut {CordlessRules.LogsPerCut} Logs into {CordlessRules.LumberPerCut} Lumber  ({CordlessTools.PackLine()})");
            return;
        }
        if (pile != pileTarget)
        {
            pileTarget = pile;
            treeIndex = -1;
            blows = 0f;
        }
        WoodPileState state = pile.State;
        if (state.Count(WoodManager.LogsId) < CordlessRules.LogsPerCut)
        {
            ToolStatus.Report($"Circular Saw - this pile needs {CordlessRules.LogsPerCut} Logs to cut Lumber");
            return;
        }
        ToolStatus.Report(blows > 0f ? "Cutting Lumber" : $"Wood pile - hold click to cut {CordlessRules.LogsPerCut} Logs into {CordlessRules.LumberPerCut} Lumber  ({CordlessTools.PackLine()})",
                          blows > 0f ? blows / CordlessRules.CutBlows : -1f);
        ToolEvents.WorkingOn(WorkKind.Saw);
        if (!Swing(point))
            return;
        blows += Efficiency;
        if (blows < CordlessRules.CutBlows)
            return;
        ToolEvents.JobFinished();
        blows = 0f;
        state.Take(WoodManager.LogsId, CordlessRules.LogsPerCut);
        state.Add(SawPitRules.LumberId, CordlessRules.LumberPerCut);
        WoodManager.Instance.NotifyChanged(state);
        ToolStatus.Flash($"Cut {CordlessRules.LogsPerCut} Logs into {CordlessRules.LumberPerCut} Lumber - press E to take it");
    }

    float BlowsToFell(WoodManager wood, int tree)
    {
        int prototype = wood.Prototype(tree);
        float size = AxeRules.TreeSize(wood.HeightScale(tree), wood.WidthScale(tree));
        float blowsAtSize1 = prototype == WoodManager.Shrub ? shrubBlows
                           : prototype == WoodManager.TallHardwood ? tallHardwoodBlows : broadHardwoodBlows;
        return AxeRules.FellBlows(blowsAtSize1, size, AxeFactor);
    }

    void WorkTree(WoodManager wood, int tree, Vector3 point)
    {
        float needed = BlowsToFell(wood, tree);
        string name = wood.NameOf(tree);
        ToolStatus.Report(blows > 0f ? $"Chopping {name} — keep swinging" : $"{name} — hold click to chop it down",
                          blows > 0f ? blows / needed : -1f);

        if (!Swing(point))
            return;
        blows += Efficiency;
        if (blows < needed)
            return;
        ToolEvents.JobFinished();

        wood.Fell(tree, player.transform.position);
        ToolStatus.Flash(wood.Prototype(tree) == WoodManager.Shrub ? "Cut down the shrub" : "Timber! The tree comes down");
        treeIndex = -1;
        blows = 0f;
    }

    void WorkPile(WoodPile pile, Vector3 point)
    {
        WoodPileState state = pile.State;
        bool logs = state.Count(WoodManager.LogsId) > 0;
        bool branches = state.Count(WoodManager.BranchesId) >= branchesPerFirewood;
        if (!logs && !branches)
        {
            ToolStatus.Report("Nothing here to split — press E to take the wood");
            return;
        }

        int needed = AxeRules.SplitBlows(logs ? blowsPerLog : blowsPerBranches, Equipped == CordlessRules.ChainsawId ? CordlessRules.ChainsawSplitFactor : AxeFactor);
        string what = logs ? "a Log" : $"{branchesPerFirewood} Branches";
        ToolStatus.Report(blows > 0f ? $"Splitting {what} into Firewood" : $"Wood pile — hold click to split {what} into Firewood",
                          blows > 0f ? blows / needed : -1f);

        ToolEvents.WorkingOn(WorkKind.Split); // the blow below is a split (Hands M0b)
        if (!Swing(point))
            return;
        blows += Efficiency;
        if (blows < needed)
            return;
        ToolEvents.JobFinished();

        blows = 0f;
        if (logs)
        {
            // The Firewood is as wet as the wood it came from (WoodMoisture): the day of the wettest batch used.
            state.Add(FireManager.FirewoodId, firewoodPerLog, WettestDay(state.Take(WoodManager.LogsId, 1)));
        }
        else
        {
            state.Add(FireManager.FirewoodId, 1, WettestDay(state.Take(WoodManager.BranchesId, branchesPerFirewood)));
        }
        ToolStatus.Flash(logs ? $"Split a Log into {firewoodPerLog} Firewood" : "Split Branches into Firewood");
        WoodManager.Instance.NotifyChanged(state);
    }

    // The most recently wetted stamp among the batches (0 when all were dry): a mix is as wet as its wettest part.
    static int WettestDay(List<WoodStack> batches)
    {
        int day = 0;
        foreach (WoodStack batch in batches)
            day = Mathf.Max(day, batch.day);
        return day;
    }

    static float Efficiency => SurvivalManager.Instance != null ? SurvivalManager.Instance.WorkEfficiency : 1f;

    // Swings if Attack is held and the tool is ready. Returns whether a blow landed. sound: the blow's sound (the chop
    // unless given).
    // The sound of one blow with the tool in hand: the Wood Saw's stroke, the Chainsaw's cut, or an axe's chop (2026-11-28).
    static void PlayBlow(Vector3 at)
    {
        AudioManager audio = AudioManager.Instance;
        if (audio == null)
            return;
        if (Equipped == SawId)
            audio.PlaySaw(at);
        else if (Equipped == CordlessRules.ChainsawId)
            audio.PlayChainsaw(at);
        else if (Equipped == CordlessRules.DriverId)
            audio.PlayDriver(at);       // Mike's drill recording (2026-12-23)
        else if (Equipped == CordlessRules.CircularSawId)
            audio.PlayCircularSaw(at);  // and his circular saw's
        else
            audio.PlayChop(at);
    }

    // held: the key that drives this swing (R for heaping Dirt); the attack button by default.
    bool Swing(Vector3 point, System.Action<Vector3> sound = null, InputAction held = null)
    {
        if (!(held ?? attack).IsPressed() || Time.time < nextSwing)
            return false;
        // A cordless tool (E3) runs off its Battery Pack: no charge, no blow; and it takes half the effort.
        string tool = Equipped;
        bool cordless = CordlessRules.IsCordless(tool);
        if (cordless && !CordlessTools.CanDraw(CordlessRules.WhPerBlow(tool)))
        {
            nextSwing = Time.time + 0.5f;
            ToolStatus.Flash(CordlessRules.Flat, 2f);
            return false;
        }
        if (!player.TrySpendStamina(CordlessRules.SwingStamina(tool, staminaPerSwing)))
        {
            nextSwing = Time.time + 0.5f;
            ToolStatus.Flash("Too tired to swing — catch your breath", 1.5f);
            ToolEvents.RaiseTired(Equipped); // the hands droop (Hands M0b)
            return false;
        }

        nextSwing = Time.time + swingSeconds;
        if (cordless)
            CordlessTools.Draw(CordlessRules.WhPerBlow(tool));
        ToolEvents.RaiseSwung(Equipped); // a blow landed: the hands swing (Hands M0b)
        lastBlowTime = Time.time;
        if (sound != null)
            sound(point);
        else
            PlayBlow(point);
        WorldFx.Blow(Equipped, point, transform.position); // chips, stone, dirt or dust where it landed (Wave 8)
        return true;
    }

    // --- Splitting carried wood (from the Inventory screen) ---

    public static bool IsSplittable(string itemId) => itemId == WoodManager.LogsId || itemId == WoodManager.BranchesId;

    // Queues one Log or one lot of Branches (int.MaxValue = all of them). Needs the Axe carried.
    public bool EnqueueSplit(ItemDefinition item, int count)
    {
        if (item == null || !IsSplittable(item.Id) || count <= 0)
            return false;
        if (!AxeCarried)
        {
            ToolStatus.Flash("Splitting wood needs the Axe");
            return false;
        }
        if (item.Id == WoodManager.BranchesId && Carried(item) < branchesPerFirewood)
        {
            ToolStatus.Flash($"Takes {branchesPerFirewood} Branches to make a Firewood");
            return false;
        }

        SplitJob job = FindSplit(item);
        if (job == null)
            splits.Add(job = new SplitJob { item = item });
        job.remaining = count == int.MaxValue || job.remaining == int.MaxValue ? int.MaxValue : job.remaining + count;
        return true;
    }

    public void CancelSplit(ItemDefinition item)
    {
        SplitJob job = FindSplit(item);
        if (job == null)
            return;
        if (splits.IndexOf(job) == 0)
            splitProgress = 0f;
        splits.Remove(job);
    }

    public bool IsSplitQueued(ItemDefinition item) => FindSplit(item) != null;

    public float SplitProgressOf(ItemDefinition item)
    {
        if (splits.Count == 0 || splits[0].item != item)
            return -1f;
        return Mathf.Clamp01(splitProgress / SplitSeconds(item));
    }

    // How many splits what is carried could make: one per Log, one per lot of Branches (the stepper's limit for a Split button).
    public int SplitCapacity(ItemDefinition item)
    {
        if (item == null || !IsSplittable(item.Id))
            return 0;
        return item.Id == WoodManager.BranchesId ? Carried(item) / branchesPerFirewood : Carried(item);
    }

    // Logs, or lots of Branches, still to split — capped at what's carried.
    public int SplitsLeft(ItemDefinition item)
    {
        SplitJob job = FindSplit(item);
        if (job == null)
            return 0;
        int possible = item.Id == WoodManager.BranchesId ? Carried(item) / branchesPerFirewood : Carried(item);
        return Mathf.Min(job.remaining, possible);
    }

    SplitJob FindSplit(ItemDefinition item)
    {
        foreach (SplitJob job in splits)
            if (job.item == item)
                return job;
        return null;
    }

    float SplitSeconds(ItemDefinition item) =>
        AxeRules.SplitSeconds(item.Id == WoodManager.LogsId ? splitLogSeconds : splitBranchesSeconds, CarriedFactor > 0f ? CarriedFactor : 1f);

    static int Carried(ItemDefinition item) =>
        InventoryManager.Instance != null ? InventoryManager.Instance.Player.Count(item.Id) : 0;

    void UpdateSplitting()
    {
        while (splits.Count > 0 && SplitsLeft(splits[0].item) <= 0)
        {
            splits.RemoveAt(0);
            splitProgress = 0f;
        }
        if (splits.Count == 0)
            return;

        GameState state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Playing;
        if (state != GameState.Playing && state != GameState.Menu)
            return;
        if (!AxeCarried)
        {
            splits.Clear();
            splitProgress = 0f;
            return;
        }

        SplitJob current = splits[0];
        float seconds = SplitSeconds(current.item);
        splitProgress += Time.unscaledDeltaTime; // carries on behind the Inventory screen, like cooking
        if (state == GameState.Playing)
            ToolStatus.Report($"Splitting {current.item.DisplayName} into Firewood, {SplitsLeft(current.item)} to go",
                              Mathf.Clamp01(splitProgress / seconds), false);

        // A chop about every swing's worth of time while splitting.
        if (Time.unscaledTime >= nextSplitChop)
        {
            nextSplitChop = Time.unscaledTime + swingSeconds;
            if (AudioManager.Instance != null)
                PlayBlow(player.transform.position + player.transform.forward * 0.8f);
        }

        if (splitProgress < seconds)
            return;
        splitProgress = 0f;

        InventoryManager inventory = InventoryManager.Instance;
        bool log = current.item.Id == WoodManager.LogsId;
        int used = log ? 1 : branchesPerFirewood;
        if (AudioManager.Instance != null)
            AudioManager.Instance.SilenceNextRemoval(); // the chop is the sound, not an item drop
        int wettest = 0;
        if (inventory.Player.RemoveBatches(current.item.Id, used, (day, count) => wettest = Mathf.Max(wettest, day)) == used)
        {
            inventory.AddToPlayer(FireManager.FirewoodId, log ? firewoodPerLog : 1, wettest); // as wet as the wood it came from
            if (current.remaining != int.MaxValue)
                current.remaining--;
        }
    }
}
