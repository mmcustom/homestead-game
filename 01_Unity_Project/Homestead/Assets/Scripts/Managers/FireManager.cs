using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class CampfireState
{
    public int id;
    public Vector3 position;
    public float yaw;
    public float fuelHours;
    public bool lit;
    public float ashOwed;   // Ash the fuel still in the ring will leave (AshRules); absent in a save from before Ash
    public float ashMade;   // Ash burnt and waiting in the ring to be collected; the fraction carries on to the next burn
    public bool builtWithSticks; // built from Sticks, not Firewood, so a dismantle refunds half the Sticks; absent (false) in an older save
    public bool tripod;     // a Tripod stands over the fire (TripodRules); absent (false) in a save from before the tripod
    public string vessel;   // what hangs on it: cooking_pot, clay_pot, potash_kettle, or empty/absent for nothing
    public int upgrades;    // slice H1: the hearth pieces fitted (HearthRules.Piece bits); absent (0) in an older save
}

// The Bow Drill's tuning, in the Inspector on FireManager. Chances are 0-1.
[Serializable]
public class BowDrillSettings
{
    [Tooltip("Real seconds of holding click for one attempt.")]
    [Min(0.5f)] public float drillSeconds = 6f;
    [Tooltip("Stamina one attempt costs.")]
    [Min(0f)] public float staminaCost = 15f;
    [Tooltip("How close to the Campfire you must be, metres.")]
    [Min(0.5f)] public float reach = 3f;

    [Header("Chance of catching, by weather")]
    [Range(0f, 1f)] public float chanceCalm = 0.45f;          // Clear, Cloudy, Cold Front
    [Range(0f, 1f)] public float chanceWind = 0.35f;
    [Range(0f, 1f)] public float chanceLightPrecipitation = 0.20f; // Light Rain, Snow
    [Range(0f, 1f)] public float chanceHeavyPrecipitation = 0.10f; // Heavy Rain, Thunderstorm
    [Tooltip("A Campfire under a roof ignores the rain and snow penalty.")]
    public bool coverIgnoresPrecipitation = true;

    [Header("Growing ember (frustration guard)")]
    [Tooltip("Each failed attempt at the same Campfire adds this to the next attempt's chance...")]
    [Range(0f, 1f)] public float emberBonusPerFailure = 0.10f;
    [Tooltip("...up to this much.")]
    [Range(0f, 1f)] public float emberBonusCap = 0.30f;
    [Tooltip("In-game hours away from that Campfire after which the bonus is forgotten.")]
    [Min(0.1f)] public float emberForgetHours = 1f;
}

[Serializable]
public struct FireSaveData
{
    public List<CampfireState> fires;
    public int nextId;
}

// Core_Survival_System.md's Fire System: campfires need fuel, an ignition source and maintenance. The player builds a
// campfire from Firewood, lights it with Flint and Steel, and it burns its fuel down over in-game time; add more
// Firewood or it goes out. This manager owns every campfire's state so fires persist across scenes and saves, and
// spawns a Campfire object for each one in the World. Cooking and Water Purification should use NearestLit.
//
// Numbers are Claude Code's first proposal (2026-09-25), pending Mike's playtest: 3 Firewood to build, 2 in-game hours
// of burning per Firewood (2.5 real minutes), up to 12 hours of fuel at once. Like Hydration and Hunger, fuel burns at
// the normal clock rate — the debug fast-forward and day skips don't burn it. Sleep should call PassHours.
public class FireManager : MonoBehaviour, ISaveable
{
    public const string FirewoodId = "firewood";
    public const string IgnitionId = "flint_and_steel";

    public static FireManager Instance { get; private set; }

    [SerializeField] Campfire campfirePrefab;

    [Header("Fuel")]
    [SerializeField, Min(1)] int firewoodToBuild = 3;
    [Tooltip("Or build a Campfire from this many Sticks instead of the Firewood. A convenience number, not a weight or burn-time match.")]
    [SerializeField, Min(1)] int campfireSticksCost = 6;
    [Tooltip("In-game hours of burning each piece of Firewood adds.")]
    [SerializeField, Min(0.1f)] float hoursPerFirewood = 2f;
    [Tooltip("Wood as direct fuel (Core_Survival_System.md): unsplit wood burns as long as the Firewood it splits into. " +
             "One Log splits into 5 Firewood, 2 Branches into 1. Stick is a first-pass number to tune by feel.")]
    [SerializeField, Min(0.01f)] float hoursPerLog = 10f;
    [SerializeField, Min(0.01f)] float hoursPerBranch = 1f;
    [SerializeField, Min(0.01f)] float hoursPerStick = 0.15f;
    [Tooltip("A campfire can't hold more fuel than this, in in-game hours.")]
    [SerializeField, Min(1f)] float maxFuelHours = 12f;

    [Header("Placement")]
    [Tooltip("How far in front of the player a new campfire goes (metres).")]
    [SerializeField, Min(0.5f)] float buildDistance = 1.8f;
    [Tooltip("Campfires can't be built closer together than this (metres).")]
    [SerializeField, Min(0f)] float minSpacing = 3f;
    [Tooltip("Steepest ground a campfire can sit on (degrees).")]
    [SerializeField, Range(0f, 60f)] float maxSlope = 25f;

    [Header("Bow Drill (Core_Survival_System.md) — first-pass numbers for Mike to tune by feel")]
    [SerializeField] BowDrillSettings bowDrill = new BowDrillSettings();

    readonly List<CampfireState> fires = new List<CampfireState>();
    readonly Dictionary<int, Campfire> views = new Dictionary<int, Campfire>();
    int nextId = 1;

    public event Action<CampfireState> FireChanged;

    public IReadOnlyList<CampfireState> Fires => fires;
    public int FirewoodToBuild => firewoodToBuild;
    public int CampfireSticksCost => campfireSticksCost;

    // What a Campfire would be paid for with right now: 3 Firewood if the player has them, else 6 Sticks, else null.
    // The Build tab lists the alternatives in the same order.
    public string BuildPayment(out int count)
    {
        count = 0;
        InventoryContainer carried = Carried;
        if (carried == null)
            return null;
        if (carried.Count(FirewoodId) >= firewoodToBuild)
        {
            count = firewoodToBuild;
            return FirewoodId;
        }
        if (carried.Count(WoodManager.SticksId) >= campfireSticksCost)
        {
            count = campfireSticksCost;
            return WoodManager.SticksId;
        }
        return null;
    }
    public float HoursPerFirewood => hoursPerFirewood;
    public float MaxFuelHours => maxFuelHours;

    static bool Playing => GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;
    static InventoryContainer Carried => InventoryManager.Instance != null ? InventoryManager.Instance.Player : null;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start()
    {
        if (Instance == this && SaveManager.Instance != null)
            SaveManager.Instance.Register(this);
    }

    void OnDestroy()
    {
        if (Instance != this)
            return;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (SaveManager.Instance != null)
            SaveManager.Instance.Unregister(this);
        Instance = null;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == GameManager.WorldScene)
            SpawnViews();
    }

    void Update()
    {
        TimeManager time = TimeManager.Instance;
        if (time == null || !time.IsRunning || !Playing)
            return;

        PassHours(Time.deltaTime * time.GameHoursPerRealSecond);
    }

    // Burns every lit fire's fuel for an amount of in-game time, e.g. hours spent asleep.
    public void PassHours(float hours)
    {
        if (hours <= 0f)
            return;

        // A stove, a night-time damper or a stone ring burns the fuel slower (HearthRules, slice H1).
        float hourNow = TimeManager.Instance != null ? TimeManager.Instance.HourOfDay : 12f;
        foreach (CampfireState fire in fires)
        {
            if (!fire.lit)
                continue;

            float before = fire.fuelHours;
            fire.fuelHours = Mathf.Max(0f, before - hours * HearthRules.BurnFactor(fire.upgrades, hourNow));
            float released = AshRules.Release(fire.ashOwed, before, before - fire.fuelHours);
            fire.ashOwed = Mathf.Max(0f, fire.ashOwed - released);
            fire.ashMade += released;
            if (fire.fuelHours <= 0f)
            {
                fire.lit = false;
                fire.ashMade += fire.ashOwed; // burnt out: whatever was still owed is made now
                fire.ashOwed = 0f;
                Changed(fire);
            }
        }
        CabinHeat.PassHours(hours); // the cabin heaters burn their propane and draw their power (slice H1)
    }

    // --- Building ---

    // Whether a campfire can be started at all — a player in the World and the Firewood or Sticks to pay for it — before any
    // spot is looked at. The Craft and Build screen asks this to start Placement Mode.
    public bool CanStartBuild(PlayerController player, out string reason)
    {
        if (player == null || Carried == null)
        {
            reason = "Not available here.";
            return false;
        }

        if (BuildPayment(out _) == null)
        {
            reason = $"Needs {firewoodToBuild} Firewood or {campfireSticksCost} Sticks.";
            return false;
        }

        reason = "";
        return true;
    }

    // The old fixed spot: a probe the build distance ahead of the player and whatever it lands on.
    BuildSpot ProbeAhead(PlayerController player)
    {
        Vector3 forward = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized;
        Vector3 probe = player.transform.position + forward * buildDistance + Vector3.up * 3f;
        if (!Physics.Raycast(probe, Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore) ||
            hit.collider.transform.IsChildOf(player.transform))
            return new BuildSpot { point = probe, normal = Vector3.up, onTerrain = false };
        return new BuildSpot
        {
            point = hit.point,
            normal = hit.normal,
            onTerrain = true, // for a campfire this means "something solid to stand on": it takes any ground, not only the terrain
            inWaterSource = hit.collider.GetComponentInParent<WaterSource>() != null,
        };
    }

    // Where a campfire would go if built now in front of the player, or why it can't be built there.
    public bool CanBuild(PlayerController player, out Vector3 position, out string reason)
    {
        position = Vector3.zero;
        if (player == null)
        {
            reason = "Not available here.";
            return false;
        }

        BuildSpot spot = ProbeAhead(player);
        if (!CanBuildAt(player, spot, false, out reason))
            return false;
        position = spot.point;
        return true;
    }

    // Every rule for a campfire at a given spot. For this one onTerrain only means a solid surface was found (the old rule
    // took any collider but the player's own); aimed only changes the wording of the ground messages.
    public bool CanBuildAt(PlayerController player, BuildSpot spot, bool aimed, out string reason)
    {
        if (!CanStartBuild(player, out reason))
            return false;

        if (!spot.onTerrain)
        {
            reason = aimed ? "No level ground there." : "No level ground in front of you.";
            return false;
        }

        if (spot.inWaterSource)
        {
            reason = "Can't build a fire in water.";
            return false;
        }

        if (Vector3.Angle(spot.normal, Vector3.up) > maxSlope)
        {
            reason = aimed ? "The ground there is too steep." : "The ground in front of you is too steep.";
            return false;
        }

        foreach (CampfireState fire in fires)
        {
            if (Vector3.Distance(fire.position, spot.point) < minSpacing)
            {
                reason = "Too close to another campfire.";
                return false;
            }
        }

        reason = "";
        return true;
    }

    // Builds an unlit campfire in front of the player, using up the Firewood as its first fuel.
    public bool Build(PlayerController player)
    {
        if (player == null)
            return false;
        return Build(player, ProbeAhead(player), player.transform.eulerAngles.y);
    }

    // Builds an unlit campfire at a chosen spot and facing, using up the Firewood as its first fuel.
    public bool Build(PlayerController player, BuildSpot spot, float yaw)
    {
        if (!CanBuildAt(player, spot, true, out _))
            return false;

        string payment = BuildPayment(out int paid);
        // The wood that pays for it is its first fuel, so how long that lasts depends on whether each batch was wet or dry.
        float firstFuelHours = 0f;
        Carried.RemoveBatches(payment, paid, (day, count) => firstFuelHours += count * BurnHours(payment) * BurnFactorOf(payment, day));
        var fire = new CampfireState
        {
            id = nextId++,
            position = spot.point,
            yaw = yaw,
            fuelHours = Mathf.Min(maxFuelHours, firstFuelHours),
            lit = false,
            ashOwed = AshRules.Owed(payment, paid),
            builtWithSticks = payment == WoodManager.SticksId,
        };
        fires.Add(fire);
        SpawnView(fire);
        return true;
    }

    // A fire that comes already built with a structure (Building_Housing_System.md's Small Cabin hearth) rather than
    // paid for in Firewood — unlit and out of fuel until the player tends it themselves, same as any other campfire
    // from there on.
    // upgrades: hearth pieces it comes with (the modular cabin's Wood Stove, 2026-12-18), fitted before its view is drawn.
    public CampfireState BuildFurnished(Vector3 position, float yaw, int upgrades = 0)
    {
        var fire = new CampfireState { id = nextId++, position = position, yaw = yaw, fuelHours = 0f, lit = false, upgrades = upgrades };
        fires.Add(fire);
        SpawnView(fire);
        return fire;
    }

    // Moves a fire (and its world object) to a new spot, keeping its fuel and whether it is lit — a Small Cabin's hearth
    // saved outside the walls is moved indoors this way (WoodManager.MigrateHearths).
    public void MoveFire(CampfireState fire, Vector3 position, float yaw)
    {
        if (fire == null)
            return;
        fire.position = position;
        fire.yaw = yaw;
        if (views.TryGetValue(fire.id, out Campfire view) && view != null)
            view.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        FireChanged?.Invoke(fire);
    }

    // A fire taken away with the structure it belonged to — a Small Cabin's hearth when the cabin is dismantled.
    public void RemoveFire(CampfireState fire)
    {
        if (fire == null || !fires.Remove(fire))
            return;
        // Whatever fire this was (a hearth with its Cabin or Kitchen, say), a tripod over it and the vessel hung on it come back whole.
        if (fire.tripod || !string.IsNullOrEmpty(fire.vessel) || fire.upgrades != 0)
        {
            Transform tripodView = views.TryGetValue(fire.id, out Campfire shown) && shown != null ? shown.transform : null;
            var refund = new StructureRefund(fire.position, tripodView);
            ReturnTripod(fire, refund);
            ReturnPieces(fire, refund); // and the hearth pieces (slice H1)
            ToolStatus.Flash(refund.Describe(fire.tripod ? "tripod" : "hearth pieces"), 5f);
        }
        if (views.TryGetValue(fire.id, out Campfire view) && view != null)
            Destroy(view.gameObject);
        views.Remove(fire.id);
        FireChanged?.Invoke(fire);
    }

    // The fire closest to a spot within range, lit or not, or null.
    public CampfireState FireNear(Vector3 position, float range)
    {
        CampfireState best = null;
        float bestDistance = range;
        foreach (CampfireState fire in fires)
        {
            float d = Vector3.Distance(fire.position, position);
            if (d <= bestDistance)
            {
                best = fire;
                bestDistance = d;
            }
        }
        return best;
    }

    // --- Tending ---

    public static bool HasIgnition => Carried != null && Carried.Has(IgnitionId);
    public static int FirewoodCarried => Carried != null ? Carried.Count(FirewoodId) : 0;

    // --- Fuel choice (Core_Survival_System.md, Wood as Direct Fuel) ---

    // Default order of the fuels the player can pick between; Logs last. The pick itself is not saved.
    public static readonly string[] FuelIds = { FirewoodId, WoodManager.BranchesId, WoodManager.SticksId, WoodManager.LogsId };
    static string selectedFuel;

    // In-game hours of burning one of this item adds to a fire; 0 if it is not fuel.
    public float BurnHours(string itemId)
    {
        if (itemId == FirewoodId) return hoursPerFirewood;
        if (itemId == WoodManager.LogsId) return hoursPerLog;
        if (itemId == WoodManager.BranchesId) return hoursPerBranch;
        if (itemId == WoodManager.SticksId) return hoursPerStick;
        return 0f;
    }

    // How many pieces go onto a fire, taking the batches in the order given (the pack gives up the oldest, driest first), each adding
    // burn x factor(day) hours, until the next piece would pass the cap (0.01 h of tolerance) or most pieces are in. newHours is what the
    // fire then holds. Pure, so the edit-mode tests can run it.
    public static int PiecesThatFit(IEnumerable<(int day, int quantity)> batches, float burn, float hours, float cap, int most, Func<int, float> factor, out float newHours)
    {
        int count = 0;
        foreach ((int day, int quantity) in batches)
        {
            float each = burn * factor(day);
            int room = Mathf.FloorToInt((cap + 0.01f - hours) / each);
            int take = Mathf.Min(quantity, Mathf.Min(room, most - count));
            if (take > 0)
            {
                hours += take * each;
                count += take;
            }
            if (take < quantity)
                break;
        }
        newHours = hours;
        return count;
    }

    // Wet wood burns for a fraction of its normal time (WoodMoisture); a batch of anything else burns as normal.
    public static float BurnFactorOf(string itemId, int batchDay) => WoodMoisture.Applies(itemId) ? WoodMoisture.BurnFactor(batchDay) : 1f;

    // Hours one piece adds when it is the next one the pack gives up (the oldest, driest batch goes first), wet or dry.
    public float NextBurnHours(string itemId)
    {
        float burn = BurnHours(itemId);
        if (burn <= 0f || Carried == null || !WoodMoisture.Applies(itemId))
            return burn;
        var batches = Carried.Batches(itemId);
        return batches.Count > 0 ? burn * BurnFactorOf(itemId, batches[0].day) : burn;
    }

    // "wet " or "dry " in front of a fuel's name for the next piece; nothing for fuel that has no wet or dry.
    public string NextMoisture(string itemId)
    {
        if (itemId == null || Carried == null || !WoodMoisture.Applies(itemId))
            return "";
        var batches = Carried.Batches(itemId);
        return batches.Count > 0 && !WoodMoisture.IsDry(batches[0].day) ? "wet " : "dry ";
    }

    // "a Log", "a Branch", "a Stick", "Firewood".
    public static string FuelName(string itemId, bool withArticle = true)
    {
        if (itemId == WoodManager.LogsId) return withArticle ? "a Log" : "Log";
        if (itemId == WoodManager.BranchesId) return withArticle ? "a Branch" : "Branch";
        if (itemId == WoodManager.SticksId) return withArticle ? "a Stick" : "Stick";
        return "Firewood";
    }

    // How many of the fuel kinds (Firewood, Branches, Sticks, Logs) the player is carrying.
    public static int CarriedFuelKinds
    {
        get
        {
            if (Carried == null)
                return 0;
            int kinds = 0;
            foreach (string id in FuelIds)
                if (Carried.Count(id) > 0)
                    kinds++;
            return kinds;
        }
    }

    // The fuel E adds: the player's pick if still carried, else the first carried in default order, else null.
    public static string SelectedFuel
    {
        get
        {
            if (Carried == null)
                return null;
            if (selectedFuel != null && Carried.Count(selectedFuel) > 0)
                return selectedFuel;
            foreach (string id in FuelIds)
                if (Carried.Count(id) > 0)
                    return id;
            return null;
        }
    }

    // Steps the pick to the next fuel kind the player is carrying. Returns the new pick, or null with nothing to cycle.
    public static string CycleFuel()
    {
        string current = SelectedFuel;
        if (current == null)
            return null;
        int start = System.Array.IndexOf(FuelIds, current);
        for (int step = 1; step <= FuelIds.Length; step++)
        {
            string id = FuelIds[(start + step) % FuelIds.Length];
            if (Carried.Count(id) > 0)
            {
                selectedFuel = id;
                return id;
            }
        }
        return current;
    }

    // True when a whole piece of this fuel fits under the cap (0.01 h of tolerance).
    public bool Fits(CampfireState fire, string itemId) =>
        fire != null && itemId != null && fire.fuelHours + NextBurnHours(itemId) <= maxFuelHours + 0.01f;

    public bool CanLight(CampfireState fire) => fire != null && !fire.lit && fire.fuelHours > 0f && HasIgnition;

    public bool CanAddFuel(CampfireState fire) => Fits(fire, SelectedFuel);

    public bool Light(CampfireState fire) => CanLight(fire) && Ignite(fire);

    // Lights a fire that has fuel, whatever started it (Flint and Steel above, or the Bow Drill).
    public bool Ignite(CampfireState fire)
    {
        if (fire == null || fire.lit || fire.fuelHours <= 0f)
            return false;

        fire.lit = true;
        Changed(fire);
        return true;
    }

    public BowDrillSettings BowDrill => bowDrill;

    // Puts a burning fire out on purpose. The fuel left stays in the ring, so it can be relit later with Flint and Steel
    // instead of rebuilt — nothing is lost but the time it spent burning.
    public bool Extinguish(CampfireState fire)
    {
        if (fire == null || !fire.lit)
            return false;

        fire.lit = false;
        Changed(fire);
        return true;
    }

    // Adds one of the selected fuel, only if its whole burn time fits. Otherwise says so and consumes nothing.
    public bool AddFuel(CampfireState fire) => AddFuelPieces(fire, 1) > 0;

    // Shift: adds as many of the selected fuel as fit under the cap.
    public int AddFuelUpTo(CampfireState fire) => AddFuelPieces(fire, int.MaxValue);

    int AddFuelPieces(CampfireState fire, int most)
    {
        string id = SelectedFuel;
        if (fire == null || id == null)
            return 0;

        // Pieces go in as the pack gives them up, oldest (driest) batch first, each adding its own wet or dry burn time, until the next
        // one would not fit under the cap.
        int count = PiecesThatFit(Carried.Batches(id), BurnHours(id), fire.fuelHours, maxFuelHours, most, day => BurnFactorOf(id, day), out float hours);
        if (count <= 0)
        {
            ToolStatus.Flash($"Not enough room for {FuelName(id)} (needs {NextBurnHours(id):0.##} h)");
            return 0;
        }

        Carried.Remove(id, count);
        fire.fuelHours = Mathf.Min(maxFuelHours, hours);
        fire.ashOwed += AshRules.Owed(id, count);
        Changed(fire);
        return count;
    }

    // --- Dismantling a plain Campfire (Hammer in hand, fire out) ---

    // A plain Campfire is one a hearth, a Kitchen or a Grill does not own: those go with their structure's own Dismantle.
    public bool IsPlain(CampfireState fire) =>
        fire != null && fires.Contains(fire) && !(WoodManager.Instance != null && WoodManager.Instance.IsStructureFire(fire));

    public bool CanDismantle(CampfireState fire, out string reason)
    {
        reason = "";
        if (!IsPlain(fire))
        {
            reason = "Not a plain Campfire.";
            return false;
        }
        if (fire.lit)
        {
            reason = "Put the fire out first.";
            return false;
        }
        if (!WoodManager.HammerEquipped)
        {
            reason = "Equip a Hammer to dismantle.";
            return false;
        }
        return true;
    }

    FireRefundResult RefundOf(CampfireState fire) =>
        FireRefund.Of(fire.builtWithSticks, firewoodToBuild, campfireSticksCost, fire.fuelHours, hoursPerFirewood, fire.ashMade, fire.tripod, fire.vessel);

    // "1 Firewood, 2 Ash" for the prompt: what dismantling the fire gives back now; "nothing" when it gives nothing.
    public string RefundText(CampfireState fire)
    {
        FireRefundResult r = RefundOf(fire);
        var parts = new List<string>();
        if (r.firewood > 0)
            parts.Add($"{r.firewood} Firewood");
        if (r.sticks > 0)
            parts.Add($"{r.sticks} Sticks");
        if (r.ash > 0)
            parts.Add($"{r.ash} Ash");
        if (r.tripod > 0)
            parts.Add("1 " + ItemName(TripodRules.TripodId));
        if (!string.IsNullOrEmpty(r.vessel))
            parts.Add("1 " + ItemName(r.vessel));
        AddPieceText(fire, parts); // slice H1
        return parts.Count == 0 ? "nothing" : string.Join(", ", parts);
    }

    // Takes a plain Campfire down: half the build materials, the unspent fuel as Firewood and the whole Ash go to the pack (what does not
    // fit is left on the ground, like any refund), and the fire is removed from the world and from the saved list.
    public string DismantleCampfire(CampfireState fire)
    {
        if (!CanDismantle(fire, out string reason))
            return reason;

        FireRefundResult r = RefundOf(fire);
        Transform view = views.TryGetValue(fire.id, out Campfire v) && v != null ? v.transform : null;
        var refund = new StructureRefund(fire.position, view);
        refund.Return(FirewoodId, r.firewood);
        refund.Return(WoodManager.SticksId, r.sticks);
        refund.Return(AshRules.ItemId, r.ash);
        ReturnTripod(fire, refund); // the tripod and its vessel come back whole
        ReturnPieces(fire, refund); // and the crane or the ring and grate (slice H1)
        RemoveFire(fire);
        return refund.Describe("Campfire");
    }

    // --- The Tripod (the Cooking Pot redesign; TripodRules has the rules) ---

    static string ItemName(string itemId) => ItemDatabase.Get(itemId)?.DisplayName ?? itemId;

    // Whether the Build tab's Set Up can start: a Tripod in the pack and a fire to put it on.
    public bool CanStartTripod(PlayerController player, out string reason)
    {
        if (player == null || Carried == null)
        {
            reason = "Not available here.";
            return false;
        }
        if (!Carried.Has(TripodRules.TripodId))
        {
            reason = $"Needs a Tripod: craft one from {TripodRules.Branches} Branches and {TripodRules.Cordage} Cordage.";
            return false;
        }
        if (fires.Count == 0)
        {
            reason = "Needs a fire to set it up on.";
            return false;
        }
        reason = "";
        return true;
    }

    // Whether a Tripod can go on this fire: not the Grill's, not one that has a tripod already.
    public bool CanSetUpTripod(CampfireState fire, out string reason)
    {
        if (fire != null && HearthRules.Hangs(fire.upgrades))
        {
            reason = HearthRules.Has(fire.upgrades, HearthRules.Piece.Stove) ? "The pot goes on the stove's top here - no tripod needed." : "The crane hangs the pot here - no tripod needed.";
            return false;
        }
        bool grill = fire != null && WoodManager.Instance != null && WoodManager.Instance.IsGrillFire(fire);
        TripodRules.SetUpResult result = TripodRules.CanSetUp(Carried != null && Carried.Has(TripodRules.TripodId), fire != null && fire.tripod, grill);
        reason = TripodRules.SetUpMessage(result);
        return fire != null && fires.Contains(fire) && result == TripodRules.SetUpResult.Ok;
    }

    // Puts the Tripod from the pack onto the fire (no Hammer). The item is placed, not used up: dismantling returns it.
    public bool SetUpTripod(CampfireState fire)
    {
        if (!CanSetUpTripod(fire, out _) || InventoryManager.Instance == null)
            return false;
        if (AudioManager.Instance != null)
            AudioManager.Instance.SilenceNextRemoval();
        if (InventoryManager.Instance.RemoveFromPlayer(TripodRules.TripodId, 1) != 1)
            return false;
        fire.tripod = true;
        fire.vessel = "";
        Changed(fire);
        return true;
    }

    // E on the tripod: hangs the Pot (else the Kettle), swaps one for the other, or takes the vessel down into the pack (or onto the ground
    // by the fire when the pack cannot carry it). Allowed while the fire burns. Returns the message to show.
    public string TripodStep(CampfireState fire)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (fire == null || !(fire.tripod || HearthRules.Hangs(fire.upgrades)) || inventory == null) // or the stove's top or the crane (H1)
            return "";

        TripodRules.Step step = TripodRules.NextStep(fire.vessel, TripodRules.PotToHang(inventory.Player.Has(TripodRules.PotId), inventory.Player.Has(TripodRules.ClayPotId)), inventory.Player.Has(TripodRules.KettleId));
        if (step.kind == TripodRules.StepKind.None)
            return TripodRules.StepDone(step, ItemName);

        if (step.hang != null)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.SilenceNextRemoval();
            if (inventory.RemoveFromPlayer(step.hang, 1) != 1)
                return "";
        }
        if (step.takeDown != null)
        {
            Transform view = views.TryGetValue(fire.id, out Campfire v) && v != null ? v.transform : null;
            new StructureRefund(fire.position, view).Return(step.takeDown, 1);
        }

        fire.vessel = step.hang ?? "";
        Changed(fire);
        if (TripodRules.IsCookingPot(step.hang) && JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.PotHung);
        return TripodRules.StepDone(step, ItemName) + (step.hang != null ? KnowHowRules.AfterHang(step.hang) : "");
    }

    // R with the Hammer on the tripod, fire out: the tripod comes down and it and its vessel come back whole.
    public string DismantleTripod(CampfireState fire)
    {
        if (fire == null || !fire.tripod)
            return "";
        TripodRules.DismantleResult result = TripodRules.CanDismantle(fire.lit, WoodManager.HammerEquipped);
        if (result != TripodRules.DismantleResult.Ok)
            return TripodRules.DismantleMessage(result);

        Transform view = views.TryGetValue(fire.id, out Campfire v) && v != null ? v.transform : null;
        var refund = new StructureRefund(fire.position, view);
        ReturnTripod(fire, refund);
        Changed(fire);
        return refund.Describe("Tripod");
    }

    // Gives the tripod and its vessel back (whole) and clears them from the fire.
    void ReturnTripod(CampfireState fire, StructureRefund refund)
    {
        if (!string.IsNullOrEmpty(fire.vessel))
            refund.Return(fire.vessel, 1);
        if (fire.tripod)
            refund.Return(TripodRules.TripodId, 1);
        fire.tripod = false;
        fire.vessel = "";
    }

    // --- Hearth pieces (slice H1; HearthRules has the rules) ---

    // What kind of fire this is, for which pieces it takes.
    public HearthRules.Host HostOf(CampfireState fire)
    {
        WoodManager wood = WoodManager.Instance;
        if (wood == null || fire == null)
            return HearthRules.Host.Campfire;
        if (wood.StoveOwning(fire) != null)
            return HearthRules.Host.Hearth;   // the modular cabin's Wood Stove (2026-12-18): a cabin hearth with the stove fitted
        if (wood.CabinOfFireplace(fire) != null)
            return HearthRules.Host.Fireplace;   // the modular cabin's stone fireplace (2026-12-19): an open hearth
        if (wood.IsGrillFire(fire))
            return HearthRules.Host.Grill;
        if (wood.CabinOfHearth(fire) != null)
            return HearthRules.Host.Hearth;
        return wood.IsStructureFire(fire) ? HearthRules.Host.Kitchen : HearthRules.Host.Campfire;
    }

    static int CarriedCount(string itemId) => Carried != null && itemId != null ? Carried.Count(itemId) : 0;

    // R at a fire (or its crane or stove top): fit the piece carried, or with the Hammer take the last one out. "" when neither applies.
    public string PieceSecondaryPrompt(CampfireState fire)
    {
        if (fire == null || !fires.Contains(fire))
            return "";
        // The modular cabin's Wood Stove (2026-12-18) comes out whole, its fire with it: never just the Stove piece, leaving a bare fire indoors.
        if (WoodManager.HammerEquipped && WoodManager.Instance != null && WoodManager.Instance.StoveOwning(fire) != null)
            return fire.lit ? "Take out the Wood Stove  (put the fire out first)" : "Take out the Wood Stove  (it comes back whole)";
        HearthRules.Host host = HostOf(fire);
        if (WoodManager.HammerEquipped && host != HearthRules.Host.Campfire)
        {
            HearthRules.Piece last = HearthRules.Last(fire.upgrades);
            if (last != HearthRules.Piece.None)
                return fire.lit ? $"Take out the {HearthRules.NameOf(last)}  (put the fire out first)" : $"Take out the {HearthRules.NameOf(last)}  (it comes back whole)";
            // The stone fireplace (2026-12-19), once its fitted pieces are out, comes down with its fire.
            if (host == HearthRules.Host.Fireplace)
                return fire.lit ? FireplaceRules.TakeDownLit : FireplaceRules.TakeDownOut;
        }
        if (WoodManager.HammerEquipped)
            return "";
        HearthRules.Piece offered = HearthRules.Offered(fire.upgrades, host, CarriedCount);
        if (offered == HearthRules.Piece.None)
            return "";
        HearthRules.Fit fit = HearthRules.CanFit(offered, fire.upgrades, host, fire.lit, fire.tripod, CarriedCount(HearthRules.StoneId));
        return fit == HearthRules.Fit.Ok ? $"Fit the {HearthRules.NameOf(offered)}" : HearthRules.FitMessage(fit, offered);
    }

    // Does what PieceSecondaryPrompt offered. False when it offered nothing (the caller does its own R then).
    public bool PieceSecondary(CampfireState fire)
    {
        if (PieceSecondaryPrompt(fire).Length == 0 || InventoryManager.Instance == null)
            return false;
        WoodPileState stove = WoodManager.Instance != null ? WoodManager.Instance.StoveOwning(fire) : null;
        if (WoodManager.HammerEquipped && stove != null)
        {
            Transform view = views.TryGetValue(fire.id, out Campfire shown) && shown != null ? shown.transform : null;
            ToolStatus.Flash(WoodManager.Instance.TakeOutStove(stove, view), 4f);
            return true;
        }
        HearthRules.Host host = HostOf(fire);
        if (WoodManager.HammerEquipped && host == HearthRules.Host.Fireplace && HearthRules.Last(fire.upgrades) == HearthRules.Piece.None)
        {
            Transform shownAt = views.TryGetValue(fire.id, out Campfire firePlace) && firePlace != null ? firePlace.transform : null;
            ToolStatus.Flash(WoodManager.Instance.TakeDownFireplace(WoodManager.Instance.CabinOfFireplace(fire), shownAt), 5f);
            return true;
        }
        if (WoodManager.HammerEquipped)
        {
            HearthRules.Piece last = HearthRules.Last(fire.upgrades);
            if (fire.lit)
            {
                ToolStatus.Flash($"Put the fire out to take out the {HearthRules.NameOf(last)}", 3f);
                return true;
            }
            Transform view = views.TryGetValue(fire.id, out Campfire v) && v != null ? v.transform : null;
            var refund = new StructureRefund(fire.position, view);
            ReturnPiece(fire, last, refund);
            Changed(fire);
            ToolStatus.Flash(refund.Describe(HearthRules.NameOf(last)), 4f);
            return true;
        }
        HearthRules.Piece offered = HearthRules.Offered(fire.upgrades, host, CarriedCount);
        HearthRules.Fit fit = HearthRules.CanFit(offered, fire.upgrades, host, fire.lit, fire.tripod, CarriedCount(HearthRules.StoneId));
        if (fit == HearthRules.Fit.Ok)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.SilenceNextRemoval();
            if (InventoryManager.Instance.RemoveFromPlayer(HearthRules.ItemOf(offered), 1) != 1)
                return true;
            if (offered == HearthRules.Piece.Ring)
                InventoryManager.Instance.RemoveFromPlayer(HearthRules.StoneId, HearthRules.RingStone);
            fire.upgrades |= (int)offered;
            Changed(fire);
            if (JournalManager.Instance != null)
                JournalManager.Instance.NoteHappening(KnowHowRules.Happening.HearthUpgraded);
        }
        ToolStatus.Flash(HearthRules.FitMessage(fit, offered), 3f);
        return true;
    }

    // Gives one piece back (the ring also gives back its Stone) and takes it off the fire.
    static void ReturnPiece(CampfireState fire, HearthRules.Piece piece, StructureRefund refund)
    {
        if (piece == HearthRules.Piece.None || !HearthRules.Has(fire.upgrades, piece))
            return;
        refund.Return(HearthRules.ItemOf(piece), 1);
        // A pot on the stove's top or the crane's hook comes off with it, when no tripod holds it.
        if ((piece == HearthRules.Piece.Stove || piece == HearthRules.Piece.Crane) && !fire.tripod && !string.IsNullOrEmpty(fire.vessel))
        {
            refund.Return(fire.vessel, 1);
            fire.vessel = "";
        }
        if (piece == HearthRules.Piece.Ring)
            refund.Return(HearthRules.StoneId, HearthRules.RingStone);
        fire.upgrades &= ~(int)piece;
    }

    // Every piece back, whole: a fire dismantled or taken away with its cabin or kitchen.
    static void ReturnPieces(CampfireState fire, StructureRefund refund)
    {
        foreach (HearthRules.Piece piece in HearthRules.Pieces)
            ReturnPiece(fire, piece, refund);
    }

    // "Fire Grate, 6 Stone" for a dismantle prompt: the pieces that come back.
    static void AddPieceText(CampfireState fire, List<string> parts)
    {
        foreach (HearthRules.Piece piece in HearthRules.Pieces)
        {
            if (!HearthRules.Has(fire.upgrades, piece))
                continue;
            parts.Add("1 " + ItemName(HearthRules.ItemOf(piece)));
            if (piece == HearthRules.Piece.Ring)
                parts.Add(HearthRules.RingStone + " Stone");
        }
    }

    // --- Ash (Early_Income_Design.md section 1) ---

    // Whole Ash waiting in a fire's ring, ready to collect (burning fuel makes it; the fraction carries on).
    public static int AshReady(CampfireState fire) => fire != null ? AshRules.Whole(fire.ashMade) : 0;

    // G at a fire, lit or out: takes the whole Ash in the ring into the pack and says how much. Returns how many it took.
    public int CollectAsh(CampfireState fire)
    {
        int ready = AshReady(fire);
        InventoryManager inventory = InventoryManager.Instance;
        if (ready <= 0 || inventory == null)
        {
            ToolStatus.Flash("No Ash to collect yet", 2f);
            return 0;
        }

        // The first Ash collected says where Ash goes next (the know-how unlock itself waits until this flash is gone).
        bool firstAsh = JournalManager.Instance != null && !JournalManager.Instance.HasKnowHow(KnowHowRules.Ash);
        int taken = inventory.AddToPlayer(AshRules.ItemId, ready);
        if (taken <= 0)
        {
            ToolStatus.Flash($"{ready} Ash in the ring — no room to carry it", 2f);
            return 0;
        }

        fire.ashMade = AshRules.AfterCollect(fire.ashMade, taken);
        Changed(fire);
        ToolStatus.Flash(KnowHowRules.AshCollected(taken, ready, firstAsh), firstAsh ? 4f : 2f);
        return taken;
    }

    // For Cooking and Water Purification: the closest burning campfire within range, or null.
    public CampfireState NearestLit(Vector3 position, float range)
    {
        CampfireState best = null;
        float bestDistance = range;
        foreach (CampfireState fire in fires)
        {
            float d = Vector3.Distance(fire.position, position);
            if (fire.lit && d <= bestDistance)
            {
                best = fire;
                bestDistance = d;
            }
        }
        return best;
    }

    void Changed(CampfireState fire)
    {
        if (views.TryGetValue(fire.id, out Campfire view) && view != null)
            view.Refresh();
        FireChanged?.Invoke(fire);
    }

    // --- World objects ---

    void SpawnViews()
    {
        foreach (Campfire view in views.Values)
        {
            if (view != null)
                Destroy(view.gameObject);
        }
        views.Clear();

        if (!SceneManager.GetSceneByName(GameManager.WorldScene).isLoaded)
            return;

        foreach (CampfireState fire in fires)
            SpawnView(fire);
    }

    void SpawnView(CampfireState fire)
    {
        if (campfirePrefab == null)
        {
            Debug.LogError("[FireManager] No campfire prefab assigned.", this);
            return;
        }

        Campfire view = Instantiate(campfirePrefab, fire.position, Quaternion.Euler(0f, fire.yaw, 0f));
        view.name = $"Campfire {fire.id}";
        view.Bind(fire);
        // A Wood-Fired Grill's fire is drawn smaller than a ring campfire so it fits its firebox (WoodManager.FireViewScale).
        if (WoodManager.Instance != null)
            view.transform.localScale = Vector3.one * WoodManager.Instance.FireViewScale(fire);
        views[fire.id] = view;
    }

    // Draws an existing fire at a size (a grill's fire, once its grill is standing).
    public void SetViewScale(CampfireState fire, float scale)
    {
        if (fire != null && views.TryGetValue(fire.id, out Campfire view) && view != null)
            view.transform.localScale = Vector3.one * scale;
    }

    // No fires — used when starting a new game.
    public void ResetFires()
    {
        fires.Clear();
        nextId = 1;
        SpawnViews();
    }

    public FireSaveData CaptureState() => new FireSaveData { fires = new List<CampfireState>(fires), nextId = nextId };

    // Runs after the World has loaded (GameManager.ContinueGame), so the restored fires are spawned straight away.
    public void RestoreState(FireSaveData data)
    {
        fires.Clear();
        if (data.fires != null)
            fires.AddRange(data.fires);
        nextId = Mathf.Max(1, data.nextId);
        SpawnViews();
    }

    // Save_Data_Model.md's World Block.
    string ISaveable.SaveFile => "world";
    string ISaveable.SaveKey => "fires";
    object ISaveable.CaptureState() => CaptureState();
    void ISaveable.RestoreState(string json) => RestoreState(JsonUtility.FromJson<FireSaveData>(json));
}
