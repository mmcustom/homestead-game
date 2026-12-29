using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

// Slice E1 (Mike, 2026-11-28): the power system's hour (PowerRules has every number and the words). Created at start-up like the Ledger Manager; saved
// with the world. Every game hour: the Solar Panel Racks' watt-hours by the sun, the sky and their shade; the loads of everything wired to the Power Shed;
// the Generator by its own switch; the batteries' charge. While the system is powered, wired buildings have their lights on from dusk.
// Wiring (buried utilities, 2026-12-27): a building is fed by one run of conduit in a dug trench from the shed to the building's panel (Earthworks lays it,
// UtilityRules has the parts), live once the trench is filled. Runs from before trenches stay live along their straight line. The pipe from a Drilled Well
// is still laid the E2 way: R at the well, E on a fitting.
public class PowerManager : MonoBehaviour, ISaveable
{
    public static PowerManager Instance { get; private set; }

    PowerState state = new PowerState();
    long lastHour = -1;
    public PowerState State => state;
    public event System.Action Changed;


    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateIfMissing()
    {
        if (Instance == null)
            new GameObject("Power Manager").AddComponent<PowerManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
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
        if (SaveManager.Instance != null)
            SaveManager.Instance.Unregister(this);
        Instance = null;
    }

    // --- What is wired, and what it draws ---

    // What can be wired: buildings with lights (E1); a greenhouse's controller and heater come with its wire. A Drilled Well with its pump fitted (E2) too.
    public static bool WireableNow(WoodPileState target) => target != null && (Wireable(target.kind) || (target.kind == PileKind.DrilledWell && PoweredUpgrades.PumpFitted(target)));

    public static bool Wireable(PileKind kind) =>
        WoodManager.IsFinishedCabin(kind) || WoodManager.IsBarn(kind) || WoodManager.IsWalkIn(kind) || kind == PileKind.Workshop || kind == PileKind.PotterShed ||
        kind == PileKind.Smithy || kind == PileKind.Kitchen;

    public static WoodPileState Shed
    {
        get
        {
            if (WoodManager.Instance != null)
                foreach (WoodPileState p in WoodManager.Instance.Piles)
                    if (p.kind == PileKind.PowerShed)
                        return p;
            return null;
        }
    }

    public static int Batteries => Shed != null ? Shed.Count(PowerRules.BatteryId) : 0;

    // Wired means a live run reaches it (buried utilities, 2026-12-27): an old straight run, or conduit whose trench is filled.
    public bool IsWired(WoodPileState target) => target != null && WiredIn(state, target.id);

    // Whether any run is laid to it, live or not (one run per building).
    public bool HasRun(WoodPileState target) => target != null && HasRunIn(state, target.id);

    // Whether a wired thing has power now.
    public bool HasPower(WoodPileState target) => state.powered && IsWired(target);

    // --- Runs and panels (buried utilities, 2026-12-27) ---

    // Whether a trench's conduit run is live (every stretch filled); replaceable for tests.
    public static Func<int, bool> RunLiveOf = trenchId => Earthworks.Instance != null && Earthworks.Instance.RunLive(trenchId);

    // Live: its trench wired and filled (or an old straight run), and both breakers on, the run's in the shed and the building panel's main one (Mike).
    public static bool IsLive(PowerState s, WireRun w) => LiveAt(s, w, 0);

    // A run fed from a building rather than the Power Shed (Mike: "from the Power Shed or from a building that already has power") is live only while
    // that building is. A shed is never a run's target, so a source that is one is a building. depth stops a loop in a broken save.
    static bool LiveAt(PowerState s, WireRun w, int depth)
    {
        if (w == null || w.feederOff || !(w.trenchId == 0 || (RunLiveOf != null && RunLiveOf(w.trenchId))))
            return false;
        PanelFit panel = s != null && s.panels != null ? s.panels.Find(p => p.buildingId == w.targetId) : null;
        if (panel != null && panel.breakerOff)
            return false;
        if (s != null && s.wires != null && s.wires.Exists(r => r.targetId == w.shedId))
            return depth < 16 && WiredAt(s, w.shedId, depth + 1);
        return true;
    }

    public static bool WiredIn(PowerState s, int targetId) => WiredAt(s, targetId, 0);

    static bool WiredAt(PowerState s, int targetId, int depth) =>
        s != null && s.wires != null && s.wires.Exists(w => w.targetId == targetId && LiveAt(s, w, depth));

    // Flips a run's breaker at the shed / a building panel's main breaker; returns whether it is now on (false when there is no such run or panel).
    public static bool SwitchFeeder(PowerState s, int trenchId)
    {
        WireRun w = s != null && trenchId != 0 ? s.wires.Find(r => r.trenchId == trenchId) : null;
        if (w == null)
            return false;
        w.feederOff = !w.feederOff;
        return !w.feederOff;
    }

    public static bool SwitchPanel(PowerState s, int buildingId)
    {
        PanelFit p = s != null ? s.panels.Find(f => f.buildingId == buildingId) : null;
        if (p == null)
            return false;
        p.breakerOff = !p.breakerOff;
        return !p.breakerOff;
    }

    public WireRun RunOfTrench(int trenchId) => trenchId != 0 ? state.wires.Find(r => r.trenchId == trenchId) : null;

    public bool ToggleFeeder(int trenchId)
    {
        bool on = SwitchFeeder(state, trenchId);
        RunsChanged();
        return on;
    }

    public bool TogglePanel(int buildingId)
    {
        bool on = SwitchPanel(state, buildingId);
        RunsChanged();
        return on;
    }

    public static bool HasRunIn(PowerState s, int targetId) => s != null && s.wires != null && s.wires.Exists(w => w.targetId == targetId);

    // A loaded state with every list there (an older save has no panels, and an even older one no pipes).
    public static void Normalize(PowerState s)
    {
        if (s == null)
            return;
        if (s.wires == null)
            s.wires = new List<WireRun>();
        if (s.pipes == null)
            s.pipes = new List<WireRun>();
        if (s.panels == null)
            s.panels = new List<PanelFit>();
        if (s.fixtures == null)
            s.fixtures = new List<LightFit>();
        LightWiring.EnsureIds(s);
        if (s.lastLoads == null)
            s.lastLoads = new List<BuildingLoad>();
        if (s.pendingLoads == null)
            s.pendingLoads = new List<BuildingLoad>();
    }

    // Runs to or from something gone are dead and dropped, and so is the panel of a building that is gone, and its light fixtures (2026-12-28).
    public static void Prune(PowerState s, Func<int, bool> exists)
    {
        s.wires.RemoveAll(w => !exists(w.targetId) || !exists(w.shedId));
        s.pipes.RemoveAll(w => !exists(w.targetId) || !exists(w.shedId));
        s.panels.RemoveAll(p => !exists(p.buildingId));
        s.fixtures?.RemoveAll(f => !exists(f.buildingId));
    }

    // An old save: every building fed by a run from before trenches gets its panel (outdoor; a disconnect for a well), on its wall facing the shed.
    // pile: whether a pile is there, whether it is a well, and its box (centre, half sizes, turn).
    public static void Migrate(PowerState s, Func<int, (bool exists, bool isWell, Vector3 centre, Vector3 half, float yaw)> pile)
    {
        Normalize(s);
        foreach (WireRun w in s.wires)
        {
            if (w.trenchId != 0 || s.panels.Exists(p => p.buildingId == w.targetId))
                continue;
            var target = pile(w.targetId);
            var shed = pile(w.shedId);
            if (!target.exists || !shed.exists)
                continue;
            UtilityRules.Mount m = target.isWell ? UtilityRules.Mount.Disconnect : UtilityRules.Mount.Outdoor;
            var spot = UtilityRules.Spot(target.centre.x, target.centre.z, target.half.x, target.half.z, target.yaw, shed.centre.x, shed.centre.z, m);
            s.panels.Add(new PanelFit { buildingId = w.targetId, mount = (int)m, x = spot.x, y = target.centre.y - target.half.y + spot.height, z = spot.z, yaw = spot.yaw });
        }
    }

    // A pile's box in the world: centre, half sizes along its own axes, and its turn, from its view's renderers (its spot alone if it has none).
    public static (bool exists, bool isWell, Vector3 centre, Vector3 half, float yaw) BoxOf(int id)
    {
        WoodPileState p = Pile(id);
        if (p == null)
            return (false, false, Vector3.zero, Vector3.zero, 0f);
        bool well = p.kind == PileKind.DrilledWell;
        GameObject view = WoodManager.Instance != null ? WoodManager.Instance.ViewOf(id) : null;
        if (view == null)
            return (true, well, p.position, new Vector3(0.5f, 0.5f, 0.5f), p.yaw);
        Transform t = view.transform;
        bool any = false;
        Bounds local = new Bounds();
        foreach (Renderer r in view.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r is LineRenderer)
                continue;
            Bounds b = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 l = Quaternion.Inverse(t.rotation) * (corner - t.position);
                if (!any)
                    local = new Bounds(l, Vector3.zero);
                else
                    local.Encapsulate(l);
                any = true;
            }
        }
        if (!any)
            return (true, well, p.position, new Vector3(0.5f, 0.5f, 0.5f), p.yaw);
        return (true, well, t.position + t.rotation * local.center, local.extents, t.eulerAngles.y);
    }

    public PanelFit PanelOf(int buildingId) => state.panels.Find(p => p.buildingId == buildingId);

    // Fits a building's panel (one each). The caller has taken the part from the pack.
    public bool FitPanel(WoodPileState building, UtilityRules.Mount m, Vector3 at, float yaw)
    {
        if (building == null || PanelOf(building.id) != null)
            return false;
        state.panels.Add(new PanelFit { buildingId = building.id, mount = (int)m, x = at.x, y = at.y, z = at.z, yaw = yaw });
        Changed?.Invoke();
        return true;
    }

    public void RemovePanel(int buildingId)
    {
        if (state.panels.RemoveAll(p => p.buildingId == buildingId) > 0)
            Changed?.Invoke();
    }

    // A run laid in a trench (Earthworks): from the shed to the building, live once the trench is filled.
    public void AddTrenchRun(int shedId, int targetId, float metres, int trenchId)
    {
        if (!AddTrenchRunTo(state, shedId, targetId, metres, trenchId))
            return;
        RefreshLights();
        Changed?.Invoke();
    }

    // The run into the power state (false when that trench has its run already). It takes the place of an old straight run (no trench) to the same
    // building (Mike, 2026-12-28: "a new run and panel in the barn from the cabin"; old saves needn't be kept).
    public static bool AddTrenchRunTo(PowerState s, int shedId, int targetId, float metres, int trenchId)
    {
        if (s.wires.Exists(w => w.trenchId == trenchId && trenchId != 0))
            return false;
        s.wires.RemoveAll(w => w.targetId == targetId && w.trenchId == 0);
        s.wires.Add(new WireRun { shedId = shedId, targetId = targetId, metres = metres, trenchId = trenchId, feederOff = true });   // its breaker starts off (Mike)
        return true;
    }

    // Whether a run in a trench is laid to it (an old straight run doesn't count: a trench run replaces it).
    public static bool HasTrenchRunIn(PowerState s, int targetId) => s != null && s.wires != null && s.wires.Exists(w => w.targetId == targetId && w.trenchId != 0);

    // A trench filled or emptied: the lights and the panel words follow.
    public void RunsChanged()
    {
        RefreshLights();
        Changed?.Invoke();
    }

    // Slice E2: watt-hours used by something that runs only part of the hour (the pump, the Electric Heater, the controller and its fan), added to the next hour's load.
    public void AddLoadWh(float wh, int buildingId = 0)
    {
        if (buildingId != 0)
            AddTo(state.pendingLoads ?? (state.pendingLoads = new List<BuildingLoad>()), buildingId, wh);
        if (wh > 0f)
            state.pendingWh += wh;
    }

    public float LoadWattsNow()
    {
        TimeManager time = TimeManager.Instance;
        if (time == null || WoodManager.Instance == null)
            return 0f;
        return LoadWattsIn(state, PowerRules.LightsOn(time.HourOfDay, time.SunriseHour, time.SunsetHour));
    }

    // --- Light fixtures (2026-12-28; Mike: "just because a building has electric to it, doesn't mean there are lights in the building") ---
    // Since light switch wiring (2026-12-28; Mike: "lights should come from either a single pole or 3-way switch, which should get wired to the panel")
    // a light lights only through a switch wired back to the panel (LightWiring).

    // Whether a fixture would light with power: its building wired, its switch fed and closed, and (outdoor) dark.
    static bool Wants(PowerState s, LightFit f, bool dark) =>
        f != null && WiredIn(s, f.buildingId) && LightRules.Lit(f.Kind, LightWiring.Live(s, f), true, dark);

    // Whether a fixture is giving light now: as Wants, with the batteries up.
    public static bool FixtureLit(PowerState s, LightFit f, bool dark) => s != null && s.powered && Wants(s, f, dark);

    // What the fixtures that want to be lit draw (whether or not the batteries are up, so the hour's sums don't flicker).
    public static float LoadWattsIn(PowerState s, bool dark)
    {
        float watts = 0f;
        if (s?.fixtures != null)
            foreach (LightFit f in s.fixtures)
                if (Wants(s, f, dark))
                    watts += LightRules.Watts(f.Kind);
        return watts;
    }

    public static void AddFixture(PowerState s, LightFit f)
    {
        if (s.fixtures == null)
            s.fixtures = new List<LightFit>();
        f.id = 0;
        s.fixtures.Add(f);
        LightWiring.EnsureIds(s);
        if (s.lastLoads == null)
            s.lastLoads = new List<BuildingLoad>();
        if (s.pendingLoads == null)
            s.pendingLoads = new List<BuildingLoad>();
    }

    public static bool RemoveFixture(PowerState s, LightFit f)
    {
        if (s.fixtures == null || !s.fixtures.Contains(f))
            return false;
        LightWiring.Remove(s, f);
        return true;
    }

    // A building taken down takes its fixtures with it.
    public static void DropFixturesOf(PowerState s, int buildingId) => s.fixtures?.RemoveAll(f => f.buildingId == buildingId);

    // The instance side: mount, wire, take down and switch, then redraw and recount.
    public void Mount(LightFit f)
    {
        AddFixture(state, f);
        Redraw();
    }

    // Takes a part down; the cable joined to it comes back as feet of 14/2 and 14/3.
    public bool TakeDown(LightFit f, out int feet2, out int feet3)
    {
        feet2 = feet3 = 0;
        if (state.fixtures == null || !state.fixtures.Contains(f))
            return false;
        (feet2, feet3) = LightWiring.Remove(state, f);
        Redraw();
        return true;
    }

    public void Wire(LightFit a, LightFit b, int feet)
    {
        LightWiring.Connect(state, a, b, feet);
        Redraw();
    }

    public void WirePanel(LightFit sw, int feet)
    {
        LightWiring.ConnectPanel(sw, feet);
        Redraw();
    }

    // Flips a switch; returns whether its lights' circuit is now closed.
    public bool Flip(LightFit sw)
    {
        bool closed = LightWiring.Flip(state, sw);
        Redraw();
        return closed;
    }

    void Redraw()
    {
        RefreshLights();
        Changed?.Invoke();
    }

    // --- Each building's load, its feeder and its breakers (electrical realism, 2026-12-28) ---

    static void AddTo(List<BuildingLoad> list, int buildingId, float wh)
    {
        BuildingLoad b = list.Find(l => l.buildingId == buildingId);
        if (b == null)
            list.Add(new BuildingLoad { buildingId = buildingId, wh = wh });
        else
            b.wh += wh;
    }

    // The hour is over: each building's lights and what it drew besides become last hour's loads.
    void CloseHourLoads(bool powered)
    {
        if (!powered)
        {
            state.lastLoads = new List<BuildingLoad>();
            state.pendingLoads = new List<BuildingLoad>();
            return;
        }
        TimeManager time = TimeManager.Instance;
        bool dark = time != null && PowerRules.LightsOn(time.HourOfDay, time.SunriseHour, time.SunsetHour);
        var loads = new List<BuildingLoad>();
        if (state.pendingLoads != null)
            foreach (BuildingLoad b in state.pendingLoads)
                AddTo(loads, b.buildingId, b.wh);
        if (state.fixtures != null)
            foreach (LightFit f in state.fixtures)
                if (Wants(state, f, dark))
                    AddTo(loads, f.buildingId, LightRules.Watts(f.Kind));
        state.lastLoads = loads;
        state.pendingLoads = new List<BuildingLoad>();
    }

    // What a building drew on average last hour (watts).
    public static float BuildingWattsIn(PowerState s, int buildingId)
    {
        BuildingLoad b = s?.lastLoads?.Find(l => l.buildingId == buildingId);
        return b != null ? b.wh : 0f;
    }

    public float BuildingWatts(int buildingId) => BuildingWattsIn(state, buildingId);

    // The voltage drop on the feeder to a building at last hour's load (0 with no run).
    public static float DropPercentIn(PowerState s, int buildingId)
    {
        WireRun w = s?.wires?.Find(r => r.targetId == buildingId);
        return w == null ? 0f : CircuitRules.DropPercent(w.metres, BuildingWattsIn(s, buildingId));
    }

    public float DropPercent(int buildingId) => DropPercentIn(state, buildingId);

    // Resets a building's tripped lighting breakers; returns how many.
    public int ResetBreakers(int buildingId)
    {
        int n = LightWiring.ResetBreakers(state, buildingId);
        if (n > 0)
            Redraw();
        return n;
    }

    // The height cable runs at in a building (its light height), from the building's floor.
    public static float CeilingY(int buildingId)
    {
        WoodPileState p = Pile(buildingId);
        return p == null ? 0f : p.position.y + LightHeight(p.kind);
    }

    public float SolarWhNow()
    {
        TimeManager time = TimeManager.Instance;
        WoodManager wood = WoodManager.Instance;
        if (time == null || wood == null)
            return 0f;
        WeatherManager weather = WeatherManager.Instance;
        float clear = DayNightCycle.SunlightFor(weather != null ? weather.Current : WeatherType.Clear);
        float height = ColdFrameRules.Sun(time.HourOfDay, time.SunriseHour, time.SunsetHour, ColdFrameRules.NoonSin((int)time.CurrentSeason), 1f);
        float wh = 0f;
        foreach (WoodPileState rack in wood.Piles)
            if (rack.kind == PileKind.SolarRack)
                wh += PowerRules.SolarWh(rack.Count(PowerRules.PanelId), height, clear, PowerRules.Shade(TreesNear(rack.position)));
        return PowerRules.ClipToMppt(wh);   // the inverter's MPPT takes at most 8,000 W (electrical realism, 2026-12-28)
    }

    static int TreesNear(Vector3 at)
    {
        WoodManager wood = WoodManager.Instance;
        return wood != null ? wood.CountTrees(at, PowerRules.ShadeReachMetres) : 0;
    }

    static WoodPileState Pile(int id)
    {
        if (WoodManager.Instance != null)
            foreach (WoodPileState p in WoodManager.Instance.Piles)
                if (p.id == id)
                    return p;
        return null;
    }

    static WoodPileState GeneratorPile
    {
        get
        {
            if (WoodManager.Instance != null)
                foreach (WoodPileState p in WoodManager.Instance.Piles)
                    if (p.kind == PileKind.Generator)
                        return p;
            return null;
        }
    }

    // --- The hour ---

    void Update()
    {
        if (Instance != this || GameManager.Instance == null || !GameManager.Instance.InGame || TimeManager.Instance == null || WoodManager.Instance == null)
            return;
        UpdateWiring();
        long hour = (long)System.Math.Floor(TimeManager.Instance.TotalHours);
        if (lastHour < 0 || hour < lastHour)
            lastHour = hour;
        int steps = 0;
        while (lastHour < hour && steps < 24 * 60)
        {
            lastHour++;
            steps++;
            RunHour();
        }
        if (steps > 0)
        {
            RefreshLights();
            Changed?.Invoke();
        }
    }

    void RunHour()
    {
        WoodPileState shed = Shed;
        // Wires and pipes to things that are gone are taken off the list, and the panels of buildings that are gone.
        Prune(state, id => Pile(id) != null);
        if (shed == null)
        {
            state.powered = false;
            state.generatorOn = false;
            return;
        }
        WoodPileState gen = GeneratorPile;
        bool fuel = gen != null && (state.fuelLeft > 0f || gen.Count(WateringRules.GasolineId) > 0);
        // A breaker trips on the overload as it happens, and only where current flows (review, 2026-12-28).
        if (LightWiring.TripOverloaded(state, id => state.powered && WiredIn(state, id)).Count > 0)
        {
            RefreshLights();
            ToolStatus.Banner(CircuitRules.TripBanner, 6f);
        }
        float load = LoadWattsNow() + state.pendingWh;
        state.pendingWh = 0f;
        PowerHour h = PowerRules.Hour(state.chargeWh, shed.Count(PowerRules.BatteryId), true, SolarWhNow(), load, state.generatorOn, fuel);
        bool wasPowered = state.powered;
        state.lastNetWh = h.chargeWh - state.chargeWh;
        state.chargeWh = h.chargeWh;
        state.powered = h.powered;
        state.generatorOn = h.generatorOn;
        state.lastSolarWh = h.solarWh;
        state.lastLoadWh = h.loadWh;
        state.lastGeneratorWh = h.generatorWh;
        state.lastDcWh = h.dcWh;
        CloseHourLoads(h.powered);
        if (!h.powered)
            state.lastLoadWh = 0f;   // the inverter is off: nothing went out (review, 2026-12-28)
        if (h.generatorOn && gen != null)
            Burn(gen, h.gallons);
        CordlessTools.Hour(WoodManager.Instance); // the Battery Chargers (E3): one pack an hour on a powered building
        if (wasPowered && !state.powered && state.wires.Count > 0 && h.loadWh > 0f)
            ToolStatus.Banner(h.problem ?? PowerRules.BatteriesLow, 6f);
    }

    void Burn(WoodPileState gen, float gallons)
    {
        while (gallons > 0f)
        {
            if (state.fuelLeft <= 0f)
            {
                if (gen.Count(WateringRules.GasolineId) <= 0)
                    break;
                gen.Take(WateringRules.GasolineId, 1);
                state.fuelLeft += PowerRules.GallonsPerCan;
            }
            float use = Mathf.Min(gallons, state.fuelLeft);
            state.fuelLeft -= use;
            gallons -= use;
        }
        WoodManager.Instance.NotifyChanged(gen);
    }

    // --- Lights ---

    // One light for each lit fixture (light fixtures, 2026-12-28), keyed by the fixture; none for a building with nothing mounted.
    readonly Dictionary<LightFit, GameObject> lights = new Dictionary<LightFit, GameObject>();

    void RefreshLights()
    {
        TimeManager time = TimeManager.Instance;
        bool dark = time != null && PowerRules.LightsOn(time.HourOfDay, time.SunriseHour, time.SunsetHour);
        var keep = new HashSet<LightFit>();
        if (state.fixtures != null)
            foreach (LightFit f in state.fixtures)
            {
                if (!FixtureLit(state, f, dark))
                    continue;
                keep.Add(f);
                if (!lights.TryGetValue(f, out GameObject go) || go == null)
                {
                    go = new GameObject($"Electric Light {f.buildingId} ({f.Kind})");
                    bool overhead = LightRules.Overhead(f.Kind);
                    Quaternion turn = Quaternion.Euler(0f, f.yaw, 0f);
                    go.transform.position = new Vector3(f.x, f.y, f.z) + (overhead ? Vector3.down * 0.15f : turn * Vector3.forward * 0.25f);
                    Light l = go.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = new Color(1f, 0.9f, 0.75f);
                    l.range = LightRules.Range(f.Kind);
                    l.shadows = LightShadows.None;
                    l.intensity = LightRules.Intensity(f.Kind);   // softer after Mike's first playtest (2026-12-28)
                    go.AddComponent<HDAdditionalLightData>();
                    lights[f] = go;
                }
            }
        var gone = new List<LightFit>();
        foreach (var pair in lights)
            if (!keep.Contains(pair.Key))
                gone.Add(pair.Key);
        foreach (LightFit f in gone)
        {
            if (lights[f] != null)
                Destroy(lights[f]);
            lights.Remove(f);
        }
    }

    // The height overhead lights hang at in a building (light fixtures mount at it).
    public static float LightHeight(PileKind kind) =>
        WoodManager.IsBarn(kind) ? BarnRules.EaveHeight(WoodManager.BarnSizeOf(kind)) - 0.3f : WoodManager.IsWalkIn(kind) ? 2f : 2.5f;   // 2.5 (was 2.2): above head height (Mike's first playtest, 2026-12-28)

    // --- Wiring ---

    void UpdateWiring()
    {
        if (PipingFrom == null)
            return;
        if (Pile(PipingFrom.id) == null || GameManager.Instance.State != GameState.Playing)
            PipingFrom = null;
        else
            ToolStatus.Report($"Laying pipe from the Drilled Well  ({Carried(PoweredRules.PipeId)} ft of PEX Pipe carried)  -  E on a Hose Bib, Hose Reel or Sink to plumb it, R at the well to stop");
    }

    // The electrician (E4) runs the cable: no cable from the pack (it was billed by the foot).
    public void WireByCrew(WoodPileState shed, WoodPileState target)
    {
        if (shed == null || target == null || IsWired(target))
            return;
        var run = new WireRun { shedId = shed.id, targetId = target.id, metres = Vector3.Distance(shed.position, target.position) };
        state.wires.Add(run);
        Migrate(state, BoxOf);   // and fits its panel
        RefreshLights();
        Changed?.Invoke();
    }

    // --- Water lines (slice E2) ---

    // The pipe being laid (null when not): the Drilled Well it starts from.
    public static WoodPileState PipingFrom { get; private set; }

    static int Carried(string id) => InventoryManager.Instance != null ? InventoryManager.Instance.Player.Count(id) : 0;

    public void StartPiping(WoodPileState well)
    {
        PipingFrom = well;
        ToolStatus.Flash("Laying pipe from the Drilled Well - press E on a Hose Bib, Hose Reel or Sink to plumb it; R at the well to stop", 5f);
    }

    public static void StopPiping() => PipingFrom = null;

    public static bool Pipeable(PileKind kind) => kind == PileKind.HoseBib || kind == PileKind.HoseReel || kind == PileKind.SinkFaucet || kind == PileKind.SlopSink;

    public bool IsPiped(WoodPileState target) => target != null && state.pipes.Exists(p => p.targetId == target.id);

    // The Drilled Well a fitting is plumbed to, or null.
    public WoodPileState PipedWell(WoodPileState target)
    {
        if (target == null)
            return null;
        WireRun run = state.pipes.Find(p => p.targetId == target.id);
        return run != null ? Pile(run.shedId) : null;
    }

    public float PipeMetres(WoodPileState target)
    {
        WireRun run = target != null ? state.pipes.Find(p => p.targetId == target.id) : null;
        return run != null ? run.metres : 0f;
    }

    // E while laying pipe: connects the thing aimed at if it can be. Returns whether E was used.
    public bool TryConnect(WoodPileState target)
    {
        if (PipingFrom != null)
            return TryPipe(target);
        return false;
    }

    public bool TryPipe(WoodPileState target)
    {
        if (PipingFrom == null || target == null || target.id == PipingFrom.id)
            return false;
        if (!Pipeable(target.kind))
        {
            ToolStatus.Flash(PoweredRules.NotPipeable, 3f);
            return true;
        }
        if (IsPiped(target))
        {
            ToolStatus.Flash($"The {WoodManager.PileName(target.kind)} is plumbed already", 3f);
            return true;
        }
        float metres = Vector3.Distance(PipingFrom.position, target.position);
        if (metres > PoweredRules.MaxPipeMetres)
        {
            ToolStatus.Flash($"Too far - {metres:0} m; a pipe run can be up to {PoweredRules.MaxPipeMetres:0} m", 3f);
            return true;
        }
        int feet = PoweredRules.PipeFeet(metres);
        int carried = Carried(PoweredRules.PipeId);
        if (carried < feet)
        {
            ToolStatus.Flash($"That run needs {feet} ft of PEX Pipe - you carry {carried} ft", 3.5f);
            return true;
        }
        InventoryManager.Instance.RemoveFromPlayer(PoweredRules.PipeId, feet);
        var run = new WireRun { shedId = PipingFrom.id, targetId = target.id, metres = metres };
        state.pipes.Add(run);
        DrawTrench(run, PipeColour);
        ToolStatus.Flash($"Plumbed the {WoodManager.PileName(target.kind)} - {feet} ft of pipe buried", 3.5f);
        if (JournalManager.Instance != null)
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.PoweredPlaced);
        WoodManager.Instance.NotifyChanged(target);
        Changed?.Invoke();
        return true;
    }

    // --- The trench lines ---

    static readonly Color PipeColour = new Color(0.2f, 0.22f, 0.26f);

    readonly List<GameObject> trenches = new List<GameObject>();

    void DrawTrenches()
    {
        foreach (GameObject t in trenches)
            if (t != null)
                Destroy(t);
        trenches.Clear();
        // Wire runs are no longer painted on the grass (2026-12-27): new ones show in their trench, old ones are simply buried.
        foreach (WireRun p in state.pipes)
            DrawTrench(p, PipeColour);
    }

    void DrawTrench(WireRun w, Color colour)
    {
        WoodPileState a = Pile(w.shedId), b = Pile(w.targetId);
        if (a == null || b == null)
            return;
        var root = new GameObject($"Cable Trench {w.shedId}-{w.targetId}");
        trenches.Add(root);
        Terrain terrain = Terrain.activeTerrain;
        int n = Mathf.Max(1, Mathf.CeilToInt(w.metres / 2f));
        for (int i = 0; i < n; i++)
        {
            Vector3 p0 = Vector3.Lerp(a.position, b.position, i / (float)n), p1 = Vector3.Lerp(a.position, b.position, (i + 1) / (float)n);
            if (terrain != null)
            {
                p0.y = terrain.SampleHeight(p0) + terrain.transform.position.y;
                p1.y = terrain.SampleHeight(p1) + terrain.transform.position.y;
            }
            GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(seg.GetComponent<Collider>());
            seg.transform.SetParent(root.transform, true);
            seg.transform.position = (p0 + p1) / 2f + Vector3.up * 0.01f;
            seg.transform.rotation = Quaternion.LookRotation(p1 - p0);
            seg.transform.localScale = new Vector3(0.25f, 0.03f, Vector3.Distance(p0, p1) + 0.05f);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", colour);
            seg.GetComponent<MeshRenderer>().SetPropertyBlock(block);
        }
    }

    // --- Saving ---

    public void ResetPower()
    {
        state = new PowerState();
        lastHour = -1;
        PipingFrom = null;
        foreach (var pair in lights)
            if (pair.Value != null)
                Destroy(pair.Value);
        lights.Clear();
        DrawTrenches();
        Changed?.Invoke();
    }

    public void RestoreState(PowerState data)
    {
        ResetPower();
        state = data ?? new PowerState();
        Normalize(state);
        pendingDraw = true;
    }

    bool pendingDraw;

    void LateUpdate()
    {
        // The trenches and lights wait for the world to be loaded.
        if (pendingDraw && WoodManager.Instance != null && GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
        {
            pendingDraw = false;
            int before = state.panels.Count;
            Migrate(state, BoxOf);   // a save from before trenches: every building already wired gets its panel (2026-12-27)
            DrawTrenches();
            RefreshLights();
            if (state.panels.Count != before)
                Changed?.Invoke();
        }
    }

    string ISaveable.SaveFile => "world";
    string ISaveable.SaveKey => "power";
    object ISaveable.CaptureState() => state;
    void ISaveable.RestoreState(string json) => RestoreState(JsonUtility.FromJson<PowerState>(json));
}
