using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class EarthworksSaveData
{
    public int resolution;      // the height grid the points index (the property's 513)
    public List<int> points;    // z * resolution + x
    public List<float> change;  // metres above (+) or below (-) the untouched ground
    public List<float> fresh;   // game days outside Winter since the point last changed (its soil grasses back from 30 to 40)
    public List<TrenchSave> trenches; // the trenches (2026-12-27): absent in an older save
}

// One trench (TrenchRules): its kind, its staked points (world x, z), and per stretch (TrenchRules.Stretches) whether it is dug and whether it is filled
// back in, and how many days its filled ridge has been settling; the spoil bank pile holding its earth; and, reserved for the utilities rounds, what is laid in it.
[Serializable]
public class TrenchSave
{
    public int id;
    public int kind;
    public List<float> xs = new List<float>();
    public List<float> zs = new List<float>();
    public List<bool> dug = new List<bool>();
    public List<bool> filled = new List<bool>();
    public List<float> ridgeDays = new List<float>();
    public int spoilPileId;
    public string laid = "";
    // Buried utilities (2026-12-27): the conduit run laid in it, from the Power Shed (runFrom) to the building or well it feeds (runTo), and whether the
    // wire has been pulled through it yet (after the conduit, sweeps and panels; Mike, after Playtest A). Absent in an older save: no run.
    public int runFrom, runTo;
    public bool wired;
    // Auto-routed conduit trenches (2026-12-28): the two buildings a trench was staked between from a panel (plannedFrom feeds plannedTo); 0 for a
    // trench laid out by hand or from an older save, which is joined by its ends as before.
    public int plannedFrom, plannedTo;
    // Water pipe in trenches (2026-12-29, appended): PEX laid in a pipe trench staked from plannedFrom (the Drilled Well, or a fitting with water) to
    // the fitting plannedTo. Its water runs once every stretch is filled.
    public bool piped;

    public TrenchRules.Kind Kind => (TrenchRules.Kind)kind;

    public List<(float x, float z)> Points
    {
        get
        {
            var list = new List<(float x, float z)>();
            for (int i = 0; i < xs.Count && i < zs.Count; i++)
                list.Add((xs[i], zs[i]));
            return list;
        }
    }
}

// Free Shovel digging (2026-12-27, docs/superpowers/specs/2026-12-27-free-digging-and-trenches-design.md): the ground the homesteader has dug down or
// heaped up. Every change is to the play-time copy of the terrain (RuntimeTerrain), never the TerrainData asset, and is kept as a sparse list of
// height points against the untouched ground, so a save holds only what was dug. The rules are EarthworksRules'. GroundChanged tells what rests on the
// ground (stones, sticks, dropped items, the soil painting) to follow; on a load it is raised once the heights are back, before anything settles.
public class Earthworks : MonoBehaviour, ISaveable
{
    public static Earthworks Instance { get; private set; }

    // Replaceable for tests (as GroundCuts.DataOf): the terrain copy dug into, and the untouched ground it started as.
    public static Func<Terrain, TerrainData> DataOf = RuntimeTerrain.Data;
    public static Func<Terrain, TerrainData> OriginalOf = t => t.TryGetComponent(out RuntimeTerrain owner) && owner.Source != null ? owner.Source : t.terrainData;

    // Why a point may not move (EarthworksBlockers.Protected; replaceable for tests): a dig or heap that would move one is refused whole.
    public static Func<Vector3, string> ProtectedAt = EarthworksBlockers.Protected;

    public Terrain terrain;

    // Why the last dig or heap was refused (DirtRules' words): the limit, or what its slump would have reached.
    public string LastRefusal { get; private set; }

    // The world-space area whose ground is about to change (what rests on it notes how high above the ground it is), then has changed.
    public event Action<Bounds> GroundChanging;
    public event Action<Bounds> GroundChanged;
    // Raised once a game day when the soil has aged (for the painting).
    public event Action SoilAged;

    struct Point { public float change, fresh; }

    readonly Dictionary<int, Point> points = new Dictionary<int, Point>();
    int resolution;
    TerrainData appliedTo;                                   // the copy the points are on
    readonly HashSet<int> onCopy = new HashSet<int>();      // the points written to it, to put back on a reload

    // How far the slump may spread from a dig, in height points: 2 m at 0.75 m a point, and the brush, and a spare.
    const int Window = 6;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
    }

    void Start()
    {
        if (SaveManager.Instance != null)
            SaveManager.Instance.Register(this);
        if (TimeManager.Instance != null)
            TimeManager.Instance.DayChanged += OnDayChanged;
    }

    void OnDestroy()
    {
        if (SaveManager.Instance != null)
            SaveManager.Instance.Unregister(this);
        if (TimeManager.Instance != null)
            TimeManager.Instance.DayChanged -= OnDayChanged;
        if (Instance == this)
            Instance = null;
    }

    void LateUpdate()
    {
        // A new world (a load or a new game) makes a new terrain copy: put the kept changes on it.
        Terrain t = Ground();
        if (t != null && DataOf(t) != appliedTo)
        {
            ApplyAll();
            cutsPending = true;
        }
        if (cutsPending && GroundCuts.Instance != null)
            RefreshTrenchCuts();
    }

    // --- Trenches (2026-12-27) ---

    readonly List<TrenchSave> trenches = new List<TrenchSave>();
    int nextTrenchId = 1;
    bool cutsPending = true;

    public IReadOnlyList<TrenchSave> Trenches => trenches;

    // Raised when a trench is laid out, dug, filled or taken up (its stakes, cuts and spoil bank redraw).
    public event Action TrenchesChanged;

    public TrenchSave TrenchById(int id) => trenches.Find(t => t.id == id);

    // A staked line becomes a trench, nothing dug yet.
    public TrenchSave AddTrench(TrenchRules.Kind kind, List<(float x, float z)> points)
    {
        int stretches = TrenchRules.Stretches(points).Count;
        var trench = new TrenchSave { id = nextTrenchId++, kind = (int)kind };
        foreach ((float x, float z) p in points)
        {
            trench.xs.Add(p.x);
            trench.zs.Add(p.z);
        }
        for (int i = 0; i < stretches; i++)
        {
            trench.dug.Add(false);
            trench.filled.Add(false);
            trench.ridgeDays.Add(0f);
        }
        trenches.Add(trench);
        TrenchChanged();
        return trench;
    }

    // A trench staked from a panel (auto-routed conduit trenches, 2026-12-28): as AddTrench, remembering the building that feeds and the one fed.
    public TrenchSave AddRoutedTrench(TrenchRules.Kind kind, List<(float x, float z)> points, int plannedFrom, int plannedTo)
    {
        TrenchSave trench = AddTrench(kind, points);
        trench.plannedFrom = plannedFrom;
        trench.plannedTo = plannedTo;
        return trench;
    }

    // A trench staked to a building and not yet carrying its run (null when none): from its panel, or laid out by hand with an end there (review I5).
    public TrenchSave TrenchStakedTo(int targetId)
    {
        if (targetId == 0)
            return null;
        TrenchSave routed = trenches.Find(t => t.plannedTo == targetId && t.laid != "conduit" && !t.piped);   // a laid pipe trench is done (review, 2026-12-29)
        if (routed != null)
            return routed;
        return trenches.Find(t => t.plannedTo == 0 && t.laid != "conduit" && RunEnds(t, out _, out int target) && Mathf.Abs(target) == targetId);
    }

    public void RemoveTrench(int id)
    {
        TrenchSave trench = TrenchById(id);
        // a trench carrying a run is never taken up, nor one with pipe that still carries water to a fitting (review, 2026-12-29: an orphan can go)
        if (trench == null || trench.laid == "conduit" || (trench.piped && (PipeRunOfTrench == null || PipeRunOfTrench(trench.id))))
            return;
        trenches.Remove(trench);
        if (trench.spoilPileId > 0)
            SpoilRetire?.Invoke(trench.spoilPileId);
        TrenchChanged();
    }

    // --- The world a trench's digging touches (T8), replaceable for tests: its spoil bank pile (by id), the pack, the homesteader. ---

    public static Func<Vector3, float, int> MakeSpoil = (at, yaw) =>
        WoodManager.Instance != null ? WoodManager.Instance.PlaceByCrew(PileKind.TrenchSpoil, at, yaw).id : 0;
    public static Func<int, string, int> SpoilCount = (id, item) => SpoilState(id)?.Count(item) ?? 0;
    public static Action<int, string, int> SpoilAdd = (id, item, n) =>
    {
        WoodPileState p = SpoilState(id);
        if (p == null)
            return;
        p.Add(item, n);
        WoodManager.Instance.NotifyChanged(p);
    };
    public static Func<int, string, int, int> SpoilTake = (id, item, n) =>
    {
        WoodPileState p = SpoilState(id);
        if (p == null)
            return 0;
        int taken = 0;
        foreach (WoodStack s in p.Take(item, n))
            taken += s.count;
        WoodManager.Instance.NotifyChanged(p);
        return taken;
    };
    // Its trench is gone: an empty bank goes with it, one with earth or Stone left stays where it is as an ordinary Dirt Heap.
    public static Action<int> SpoilRetire = id =>
    {
        WoodPileState p = SpoilState(id);
        if (p == null)
            return;
        if (p.IsEmpty)
            WoodManager.Instance.RemovePile(p);
        else
        {
            p.kind = PileKind.DirtHeap;
            WoodManager.Instance.NotifyChanged(p); // its view rebuilds as the kind it now is
        }
    };
    public static Func<string, int> PackCount = item => InventoryManager.Instance != null ? InventoryManager.Instance.Player.Count(item) : 0;
    public static Func<string, int, int> PackTake = (item, n) => InventoryManager.Instance != null ? InventoryManager.Instance.RemoveFromPlayer(item, n) : 0;
    public static Func<Vector3?> PlayerAt = () =>
    {
        PlayerController p = FindFirstObjectByType<PlayerController>();
        return p != null ? p.transform.position : (Vector3?)null;
    };
    public static Action<Vector3> MovePlayer = to =>
    {
        PlayerController p = FindFirstObjectByType<PlayerController>();
        if (p != null)
            p.Teleport(to, p.transform.eulerAngles.y);
    };

    static WoodPileState SpoilState(int id)
    {
        WoodManager wood = WoodManager.Instance;
        if (wood == null || id <= 0)
            return null;
        foreach (WoodPileState p in wood.Piles)
            if (p.id == id)
                return p;
        return null;
    }

    // A trench's conduit run is live once the conduit is laid, the wire pulled and every stretch filled back in (buried utilities, 2026-12-27).
    public bool RunLive(int trenchId)
    {
        TrenchSave t = TrenchById(trenchId);
        if (t == null || t.laid != "conduit" || !t.wired || t.filled.Count == 0)
            return false;
        foreach (bool f in t.filled)
            if (!f)
                return false;
        return true;
    }

    // --- Conduit runs in trenches (buried utilities T5, 2026-12-27; amended after Playtest A, Mike) ---
    // The order: the building's panel fitted, the trench dug end to end, the conduit and both sweeps laid and connected into the two panels (LayConduit),
    // then the wire pulled through (PullWire). Filling may start once the conduit is in. Parts come from the pack, then the barns near the player.

    public static Func<string, int> PartsCount = WoodManager.Have;
    public static Func<string, int, int> PartsTake = WoodManager.Spend;
    // A Power Shed whose walls are within reach of a point (its id, else 0).
    public static Func<Vector3, float, int> ShedNear = (at, reach) => NearestPile(at, reach, k => k == PileKind.PowerShed);
    // A building that can be powered (or the Drilled Well) within reach: +id with its panel (or disconnect) fitted, -id without, 0 none.
    public static Func<Vector3, float, int> FedNear = (at, reach) =>
    {
        int id = NearestPile(at, reach, k => PowerManager.Wireable(k) || k == PileKind.DrilledWell);
        if (id == 0)
            return 0;
        return PowerManager.Instance != null && PowerManager.Instance.PanelOf(id) != null ? id : -id;
    };
    public static Func<int, bool> HasRunTo = id => PowerManager.Instance != null && PowerManager.HasRunIn(PowerManager.Instance.State, id);
    // Fed already, for laying a new run: by a trench run only (Mike, 2026-12-28: an old straight run gives way to one in a trench).
    public static Func<int, bool> TrenchRunTo = id => PowerManager.Instance != null && PowerManager.HasTrenchRunIn(PowerManager.Instance.State, id);
    public static Func<int, string> NameOf = id =>
    {
        WoodPileState p = PileState(id);
        return p != null ? WoodManager.PileName(p.kind) : "building";
    };
    // The power system hears of a laid run (its wire list points at the trench) and of anything that may change whether a run is live.
    public static Action<int, int, float, int> AddRun = (shed, target, metres, trenchId) =>
    {
        if (PowerManager.Instance != null)
            PowerManager.Instance.AddTrenchRun(shed, target, metres, trenchId);
    };
    public static Action RunsChanged = () =>
    {
        if (PowerManager.Instance != null)
            PowerManager.Instance.RunsChanged();
    };

    // Auto-routed conduit trenches (2026-12-28), replaceable for tests: whether a pile is a Power Shed, a pile's box (centre, half sizes, turn), where a
    // building's fitted panel is, and anything else built at a point that the physics check in EarthworksBlockers wouldn't see (nothing, in the game).
    public static Func<int, bool> IsShed = id => PileState(id)?.kind == PileKind.PowerShed;
    public static Func<int, (bool exists, float cx, float cz, float halfX, float halfZ, float yaw)> BoxOfPile = id =>
    {
        var b = PowerManager.BoxOf(id);
        return (b.exists, b.centre.x, b.centre.z, b.half.x, b.half.z, b.yaw);
    };
    public static Func<int, (bool has, float x, float z)> PanelSpot = id =>
    {
        PanelFit p = PowerManager.Instance != null ? PowerManager.Instance.PanelOf(id) : null;
        return p != null ? (true, p.x, p.z) : (false, 0f, 0f);
    };
    public static Func<float, float, bool> BuiltAt = (x, z) => false;

    public event Action<int> RunLaid;
    public event Action<int> WirePulled;

    static WoodPileState PileState(int id)
    {
        WoodManager wood = WoodManager.Instance;
        if (wood == null || id == 0)
            return null;
        foreach (WoodPileState p in wood.Piles)
            if (p.id == id)
                return p;
        return null;
    }

    // The pile of the given kinds whose walls are nearest a point, within reach (0 if none).
    static int NearestPile(Vector3 at, float reach, Func<PileKind, bool> kinds)
    {
        WoodManager wood = WoodManager.Instance;
        if (wood == null)
            return 0;
        int best = 0;
        float bestD = reach;
        foreach (WoodPileState p in wood.Piles)
        {
            if (!kinds(p.kind))
                continue;
            var box = PowerManager.BoxOf(p.id);
            if (!box.exists)
                continue;
            float d = UtilityRules.WallDistance(box.centre.x, box.centre.z, box.half.x, box.half.z, box.yaw, at.x, at.z);
            if (d <= bestD)
            {
                bestD = d;
                best = p.id;
            }
        }
        return best;
    }

    // Whether a building can pass power on to another (Mike: "from the Power Shed or from a building that already has power"): any but the Drilled Well.
    public static Func<int, bool> CanFeed = id =>
    {
        WoodPileState p = PileState(id);
        return p != null && p.kind != PileKind.DrilledWell;
    };

    // A trench's two ends: the source (a Power Shed, or a building with its panel that already has its own run) and the building or well it feeds, in
    // either order. targetId is negative when the fed building has no panel yet. False when no end is a source.
    public bool RunEnds(TrenchSave t, out int sourceId, out int targetId)
    {
        sourceId = targetId = 0;
        if (t == null || t.xs.Count < 2 || ShedNear == null || FedNear == null)
            return false;
        // Staked from a panel (2026-12-28): its two buildings, while both stand; the source must be a Power Shed or have power to pass on.
        if (t.plannedFrom != 0 && t.plannedTo != 0 && BoxOfPile != null && BoxOfPile(t.plannedFrom).exists && BoxOfPile(t.plannedTo).exists)
        {
            bool shed = IsShed != null && IsShed(t.plannedFrom);
            if (!shed && !(HasRunTo != null && HasRunTo(t.plannedFrom) && (CanFeed == null || CanFeed(t.plannedFrom))))
                return false;
            sourceId = t.plannedFrom;
            targetId = PanelSpot != null && PanelSpot(t.plannedTo).has ? t.plannedTo : -t.plannedTo;
            return true;
        }
        Vector3 first = new Vector3(t.xs[0], 0f, t.zs[0]), last = new Vector3(t.xs[t.xs.Count - 1], 0f, t.zs[t.zs.Count - 1]);
        foreach (bool forward in new[] { true, false })
        {
            Vector3 shedEnd = forward ? first : last, farEnd = forward ? last : first;
            int shed = ShedNear(shedEnd, UtilityRules.EndReach);
            int target = shed != 0 ? FedNear(farEnd, UtilityRules.EndReach) : 0;
            if (shed != 0 && target != 0)
            {
                sourceId = shed;
                targetId = target;
                return true;
            }
        }
        // Building to building: the end that already has power feeds the one that doesn't yet (when both do, the first; LayProblem then says the other
        // is fed already).
        int a = FedNear(first, UtilityRules.EndReach), b = FedNear(last, UtilityRules.EndReach);
        if (a == 0 || b == 0 || Mathf.Abs(a) == Mathf.Abs(b))
            return false;
        foreach (bool forward in new[] { true, false })
        {
            int source = forward ? a : b, target = forward ? b : a;
            if (source > 0 && HasRunTo != null && HasRunTo(source) && (CanFeed == null || CanFeed(source)))
            {
                sourceId = source;
                targetId = target;
                return true;
            }
        }
        return false;
    }

    // Both ends at buildings (no Power Shed), neither of which can pass power on yet.
    bool BuildingToBuilding(TrenchSave t)
    {
        Vector3 first = new Vector3(t.xs[0], 0f, t.zs[0]), last = new Vector3(t.xs[t.xs.Count - 1], 0f, t.zs[t.zs.Count - 1]);
        int a = FedNear(first, UtilityRules.EndReach), b = FedNear(last, UtilityRules.EndReach);
        return a != 0 && b != 0 && Mathf.Abs(a) != Mathf.Abs(b);
    }

    public static UtilityRules.RunParts PartsOf(TrenchSave t) => UtilityRules.PartsFor(TrenchRules.Length(t.Points), TrenchRules.Depth(t.Kind));

    static int Count(string item) => PartsCount != null ? PartsCount(item) : 0;

    // Why the conduit can't be laid in a trench now (null when it can).
    public string LayProblem(int trenchId)
    {
        TrenchSave t = TrenchById(trenchId);
        if (t == null)
            return UtilityRules.NoEnds;
        if (t.laid == "conduit")
            return t.wired ? UtilityRules.AlreadyWired : UtilityRules.Laid;
        if (t.dug.Count == 0 || t.dug.Contains(false) || t.filled.Contains(true))
            return UtilityRules.TrenchNotDug;
        if (!RunEnds(t, out _, out int target))
            return BuildingToBuilding(t) ? UtilityRules.NoSource : UtilityRules.NoEnds;
        if (target < 0)
            return UtilityRules.NoPanel(NameOf(-target));
        if (TrenchRunTo != null && TrenchRunTo(target))
            return UtilityRules.AlreadyFed(NameOf(target));
        UtilityRules.RunParts need = PartsOf(t);
        return UtilityRules.Missing(need, Count(UtilityRules.ConduitId), Count(UtilityRules.SweepId), need.wireFeet);
    }

    // Lays the conduit sticks along the whole trench and a sweep up at each end, connected into the shed's main panel and the building's panel. No wire.
    public bool LayConduit(int trenchId, out string why)
    {
        why = LayProblem(trenchId);
        if (why != null)
            return false;
        TrenchSave t = TrenchById(trenchId);
        RunEnds(t, out int shed, out int target);
        UtilityRules.RunParts need = PartsOf(t);
        PartsTake(UtilityRules.ConduitId, need.sticks);
        PartsTake(UtilityRules.SweepId, need.sweeps);
        t.laid = "conduit";
        t.runFrom = shed;
        t.runTo = target;
        t.wired = false;
        AddRun?.Invoke(shed, target, TrenchRules.Length(t.Points), t.id);
        TrenchChanged();
        RunLaid?.Invoke(t.id);
        RunsChanged?.Invoke();
        return true;
    }

    // The trench whose conduit run feeds a building (null when none does).
    public TrenchSave TrenchFeeding(int targetId) => targetId == 0 ? null : trenches.Find(t => t.laid == "conduit" && t.runTo == targetId);

    // Why the wire can't be pulled now (null when it can): only through conduit laid and connected at both ends.
    public string PullProblem(int trenchId)
    {
        TrenchSave t = TrenchById(trenchId);
        if (t == null || t.laid != "conduit")
            return UtilityRules.ConduitFirst;
        if (t.wired)
            return UtilityRules.AlreadyWired;
        UtilityRules.RunParts need = PartsOf(t);
        return UtilityRules.Missing(need, need.sticks, need.sweeps, Count(UtilityRules.WireId));
    }

    public bool PullWire(int trenchId, out string why)
    {
        why = PullProblem(trenchId);
        if (why != null)
            return false;
        TrenchSave t = TrenchById(trenchId);
        PartsTake(UtilityRules.WireId, PartsOf(t).wireFeet);
        t.wired = true;
        TrenchChanged();
        WirePulled?.Invoke(t.id);
        RunsChanged?.Invoke();
        return true;
    }

    // --- Water pipe in trenches (2026-12-29; Mike: "run with it") ---
    // Staked from the Drilled Well (its pump fitted) or a fitting with water, to a fitting with none; dug; then E on a stake lays the PEX and a PEX
    // Fittings Kit; the water runs once every stretch is filled. Hooks replaceable for tests.

    // Whether a pile can give water to a new run: the Drilled Well with its pump fitted, or a fitting whose water runs.
    public static Func<int, bool> PipeSource = id =>
    {
        WoodPileState p = PileState(id);
        if (p == null || PowerManager.Instance == null)
            return false;
        if (p.kind == PileKind.DrilledWell)
            return PoweredUpgrades.PumpFitted(p);
        return PowerManager.Instance.PipedWell(p) != null;
    };
    // Whether a fitting has its water run in a trench already.
    public static Func<int, bool> PipeRunTo = id => PowerManager.Instance != null && PowerManager.HasTrenchPipeIn(PowerManager.Instance.State, id);
    // The water system hears of a laid run: from its source (the well, or the fitting it tees off) to the fitting, along the trench.
    public static Action<int, int, float, int> AddPipeRun = (source, target, metres, trenchId) =>
    {
        if (PowerManager.Instance != null)
            PowerManager.Instance.AddTrenchPipe(source, target, metres, trenchId);
    };

    // Whether the water system still has a run along a trench (none once its well or fitting is gone).
    public static Func<int, bool> PipeRunOfTrench = id => PowerManager.Instance != null && PowerManager.Instance.State.pipes.Exists(p => p.trenchId == id);

    // A fitting mounted on or in a building (a Hose Bib on a greenhouse wall, the Kitchen's Slop Sink): that building, whose wall the pipe trench comes
    // to (review, 2026-12-29); 0 for one on open ground.
    public static Func<int, int> HostOf = id =>
    {
        WoodPileState fit = PileState(id);
        WoodManager wood = WoodManager.Instance;
        if (fit == null || wood == null)
            return 0;
        var own = PowerManager.BoxOf(id);
        foreach (WoodPileState p in wood.Piles)
        {
            if (p.id == id || PowerManager.Pipeable(p.kind))
                continue;
            var box = PowerManager.BoxOf(p.id);
            if (box.exists && box.half.x * box.half.z > 4f * own.half.x * own.half.z &&
                UtilityRules.WallDistance(box.centre.x, box.centre.z, box.half.x, box.half.z, box.yaw, fit.position.x, fit.position.z) <= 0.3f)
                return p.id;
        }
        return 0;
    };

    public event Action<int> PipeLaidIn;

    // Why the pipe can't be laid in a trench now (null when it can).
    public string PipeLayProblem(int trenchId)
    {
        TrenchSave t = TrenchById(trenchId);
        if (t == null)
            return WaterRules.NoPipeEnds;
        if (t.piped)
            return WaterRules.PipeLaid;
        if (t.Kind != TrenchRules.Kind.Pipe)
            return WaterRules.CableTrench;
        if (t.dug.Count == 0 || t.dug.Contains(false) || t.filled.Contains(true))
            return UtilityRules.TrenchNotDug;
        if (t.plannedFrom == 0 || t.plannedTo == 0 || BoxOfPile == null || !BoxOfPile(t.plannedFrom).exists || !BoxOfPile(t.plannedTo).exists)
            return WaterRules.NoPipeEnds;
        if (PipeSource == null || !PipeSource(t.plannedFrom))
            return WaterRules.NoWater(NameOf != null ? NameOf(t.plannedFrom) : "well");
        if (PipeRunTo != null && PipeRunTo(t.plannedTo))
            return WaterRules.AlreadyPiped(NameOf != null ? NameOf(t.plannedTo) : "fitting");
        return WaterRules.Missing(WaterRules.PexFeet(TrenchRules.Length(t.Points)), Count(PoweredRules.PipeId), Count(WaterRules.FittingsKitId));
    }

    public bool LayPipe(int trenchId, out string why)
    {
        why = PipeLayProblem(trenchId);
        if (why != null)
            return false;
        TrenchSave t = TrenchById(trenchId);
        float metres = TrenchRules.Length(t.Points);
        PartsTake(PoweredRules.PipeId, WaterRules.PexFeet(metres));
        PartsTake(WaterRules.FittingsKitId, 1);
        t.piped = true;
        AddPipeRun?.Invoke(t.plannedFrom, t.plannedTo, metres, t.id);
        TrenchChanged();
        PipeLaidIn?.Invoke(t.id);
        RunsChanged?.Invoke();
        return true;
    }

    // A trench's pipe is live once it is laid and every stretch is filled.
    public bool PipeLive(int trenchId)
    {
        TrenchSave t = TrenchById(trenchId);
        if (t == null || !t.piped || t.filled.Count == 0)
            return false;
        foreach (bool f in t.filled)
            if (!f)
                return false;
        return true;
    }

    // --- Digging and filling a trench (T8) ---

    public const float OnLineReach = 0.6f;   // the Shovel finds a trench's stretch this near its staked line

    // The trench stretch at a point: on the staked line (within OnLineReach) or down in an open stretch.
    public bool TrenchAt(Vector3 world, out int trenchId, out int stretch)
    {
        trenchId = stretch = -1;
        float best = OnLineReach;
        foreach (TrenchSave trench in trenches)
        {
            List<TrenchRules.Stretch> stretches = TrenchRules.Stretches(trench.Points);
            for (int i = 0; i < stretches.Count; i++)
            {
                Vector2 local = Local(stretches[i], world);
                float along = Mathf.Max(0f, Mathf.Abs(local.y) - stretches[i].length / 2f);
                float d = Mathf.Sqrt(local.x * local.x + along * along);
                if (d < best)
                {
                    best = d;
                    trenchId = trench.id;
                    stretch = i;
                }
            }
        }
        return trenchId >= 0;
    }

    // A world point in a stretch's own frame: x across it, y (z) along it from its middle.
    static Vector2 Local(TrenchRules.Stretch s, Vector3 world)
    {
        Vector3 d = Quaternion.Euler(0f, -s.yaw, 0f) * new Vector3(world.x - s.cx, 0f, world.z - s.cz);
        return new Vector2(d.x, d.z);
    }

    public int DugMetres(TrenchSave trench)
    {
        float m = 0f;
        List<TrenchRules.Stretch> stretches = TrenchRules.Stretches(trench.Points);
        for (int i = 0; i < stretches.Count && i < trench.dug.Count; i++)
            if (trench.dug[i])
                m += stretches[i].length;
        return Mathf.RoundToInt(m);
    }

    // One stretch dug out: its earth (and the Stone turned up with it) onto the trench's spoil bank, made beside the trench's start, on its left,
    // with the first stretch dug.
    public bool DigStretch(int trenchId, int stretch)
    {
        TrenchSave trench = TrenchById(trenchId);
        if (trench == null || stretch < 0 || stretch >= trench.dug.Count || trench.dug[stretch])
            return false;
        List<TrenchRules.Stretch> stretches = TrenchRules.Stretches(trench.Points);
        if (stretch >= stretches.Count)
            return false;
        if (trench.spoilPileId <= 0)
        {
            TrenchRules.Stretch first = stretches[0];
            Vector3 left = Quaternion.Euler(0f, first.yaw, 0f) * Vector3.left;
            Vector3 at = new Vector3(trench.xs[0], 0f, trench.zs[0]) + left * SpoilOffset + Quaternion.Euler(0f, first.yaw, 0f) * Vector3.forward * 0.6f;
            trench.spoilPileId = MakeSpoil != null ? MakeSpoil(at, first.yaw) : 0;
        }
        int before = 0;
        for (int i = 0; i < stretches.Count && i < trench.dug.Count; i++)
            if (trench.dug[i])
                before += TrenchRules.DirtFor(stretches[i], trench.Kind);
        int dirt = TrenchRules.DirtFor(stretches[stretch], trench.Kind), stone = 0;
        for (int k = 1; k <= dirt; k++)
            if (TrenchRules.StoneFor(before + k, trench.id * 7919))
                stone++;
        trench.dug[stretch] = true;
        if (trench.spoilPileId > 0)
        {
            SpoilAdd?.Invoke(trench.spoilPileId, DirtRules.DirtId, dirt);
            if (stone > 0)
                SpoilAdd?.Invoke(trench.spoilPileId, WoodManager.StoneId, stone);
        }
        TrenchChanged();
        return true;
    }

    public const float SpoilOffset = 1.1f;    // the spoil bank's ridges lie this far left of the trench's line

    // A dug stretch filled back in, from its spoil bank first and then the pack: its cut closes, a low ridge starts settling, and anyone standing
    // down in it comes back up onto the ground. why: "needs N Dirt" when there is not enough between the two.
    public bool FillStretch(int trenchId, int stretch, out string why)
    {
        why = null;
        TrenchSave trench = TrenchById(trenchId);
        if (trench == null || stretch < 0 || stretch >= trench.dug.Count || !trench.dug[stretch] || trench.filled[stretch])
            return false;
        List<TrenchRules.Stretch> stretches = TrenchRules.Stretches(trench.Points);
        TrenchRules.Stretch s = stretches[stretch];
        int need = TrenchRules.DirtFor(s, trench.Kind);
        int bank = trench.spoilPileId > 0 && SpoilCount != null ? SpoilCount(trench.spoilPileId, DirtRules.DirtId) : 0;
        int carried = PackCount != null ? PackCount(DirtRules.DirtId) : 0;
        if (bank + carried < need)
        {
            why = $"needs {need} Dirt";
            return false;
        }
        int fromBank = Mathf.Min(bank, need);
        if (fromBank > 0)
            SpoilTake(trench.spoilPileId, DirtRules.DirtId, fromBank);
        if (need - fromBank > 0)
            PackTake(DirtRules.DirtId, need - fromBank);
        trench.filled[stretch] = true;
        trench.ridgeDays[stretch] = 0f;
        LiftOutOf(s);
        TrenchChanged();
        if (trench.laid == "conduit" || trench.piped)
            RunsChanged?.Invoke();   // the last stretch filled over a wired run powers its building (or over pipe, waters its fitting)
        return true;
    }

    // The homesteader down in a stretch just filled is put back on the ground over it.
    void LiftOutOf(TrenchRules.Stretch s)
    {
        Vector3? at = PlayerAt?.Invoke();
        if (!at.HasValue)
            return;
        Vector2 local = Local(s, at.Value);
        if (Mathf.Abs(local.x) > TrenchRules.Width / 2f + 0.4f || Mathf.Abs(local.y) > s.length / 2f + 0.4f)
            return;
        Terrain t = Ground();
        float ground = t != null ? t.SampleHeight(at.Value) + t.transform.position.y : 0f;
        // As GroundCuts' own lift: anyone more than 0.3 m under the ground comes up onto it.
        if (GroundCuts.LiftOut(at.Value, ground - 0.3f, false) != at.Value)
            MovePlayer?.Invoke(new Vector3(at.Value.x, ground + 0.05f, at.Value.z));
    }

    // A day for the filled ridges: each settles over TrenchRules.RidgeSettleDays; a trench dug and wholly filled and settled is gone.
    void SettleRidges()
    {
        bool changed = false;
        for (int t = trenches.Count - 1; t >= 0; t--)
        {
            TrenchSave trench = trenches[t];
            bool anyDug = false, allDone = true;
            for (int i = 0; i < trench.dug.Count; i++)
            {
                if (!trench.dug[i])
                    continue;
                anyDug = true;
                if (trench.filled[i] && trench.ridgeDays[i] < TrenchRules.RidgeSettleDays)
                {
                    trench.ridgeDays[i] += 1f;
                    changed = true;
                }
                if (!trench.filled[i] || trench.ridgeDays[i] < TrenchRules.RidgeSettleDays)
                    allDone = false;
            }
            if (anyDug && allDone && trench.laid != "conduit")   // a trench carrying a run stays (its ridges still settle)
            {
                trenches.RemoveAt(t);
                if (trench.spoilPileId > 0)
                    SpoilRetire?.Invoke(trench.spoilPileId);
                changed = true;
            }
        }
        if (changed)
            TrenchChanged();
    }

    // Its cuts follow (GroundCuts) and its stakes, walls and spoil bank redraw.
    public void TrenchChanged()
    {
        RefreshTrenchCuts();
        TrenchesChanged?.Invoke();
    }

    // Every dug stretch not filled back in, as an outside cut of GroundCuts: hole cells, walls, its sloped ends' floor.
    public void RefreshTrenchCuts()
    {
        GroundCuts cuts = GroundCuts.Instance;
        if (cuts == null)
        {
            cutsPending = true;
            return;
        }
        cutsPending = false;
        Terrain t = Ground();
        var list = new List<GroundCuts.ExternalCut>();
        foreach (TrenchSave trench in trenches)
        {
            List<TrenchRules.Stretch> stretches = TrenchRules.Stretches(trench.Points);
            TrenchRules.Kind kind = trench.Kind;
            for (int i = 0; i < stretches.Count && i < trench.dug.Count; i++)
            {
                if (!trench.dug[i] || trench.filled[i])
                    continue;
                TrenchRules.Stretch s = stretches[i];
                list.Add(new GroundCuts.ExternalCut
                {
                    origin = new Vector3(s.cx, StretchGround(t, s), s.cz),
                    yaw = s.yaw,
                    rects = TrenchRules.HoleRects(s),
                    dug = new[] { TrenchRules.Dug(s) },
                    apron = TrenchRules.Apron(s),
                    floorY = localZ => TrenchRules.FloorY(s, kind, localZ),
                });
            }
        }
        cuts.SetExternal("trenches", list);
    }

    // The ground's height at a stretch's middle (a terrain hole keeps its heights, so this holds with the stretch open).
    public static float StretchGround(Terrain t, TrenchRules.Stretch s) =>
        t != null ? t.SampleHeight(new Vector3(s.cx, 0f, s.cz)) + t.transform.position.y : 0f;

    // How near a point is to any trench's staked line (metres; far with none).
    public float DistanceToTrenchLine(float x, float z, int skipId = -1)
    {
        float best = float.MaxValue;
        foreach (TrenchSave trench in trenches)
        {
            if (trench.id == skipId)
                continue;
            for (int i = 1; i < trench.xs.Count; i++)
                best = Mathf.Min(best, SegmentDistance(x, z, trench.xs[i - 1], trench.zs[i - 1], trench.xs[i], trench.zs[i]));
        }
        return best;
    }

    static float SegmentDistance(float px, float pz, float ax, float az, float bx, float bz)
    {
        float dx = bx - ax, dz = bz - az, len = dx * dx + dz * dz;
        float t = len <= 1e-6f ? 0f : Mathf.Clamp01(((px - ax) * dx + (pz - az) * dz) / len);
        float cx = ax + t * dx - px, cz = az + t * dz - pz;
        return Mathf.Sqrt(cx * cx + cz * cz);
    }

    // What is wrong with laying a trench along these points (null when it may be): TrenchRules' own limits, then the ground every half metre along
    // it (EarthworksBlockers.TrenchProblemAt: built, water, trees, dug ground, too steep) and other trenches.
    public string TrenchLayoutProblem(TrenchRules.Kind kind, IReadOnlyList<(float x, float z)> points) => LayoutProblemSharing(kind, points, null);

    // The same for a trench staked from a panel (2026-12-28): it may also run beside other trenches within EndReach of either building it joins, as
    // the buried-utilities design lets trenches lie side by side by a building they share.
    public string RoutedLayoutProblem(TrenchRules.Kind kind, IReadOnlyList<(float x, float z)> points, int sourceId, int targetId) =>
        LayoutProblemSharing(kind, points, new[] { sourceId, targetId });

    // Routed trenches beside a building they share keep two trench widths apart (review I2, 2026-12-28: side by side, never on top of each other or
    // crossing); a trench laid out by hand keeps the old rule (none by the Power Shed). Away from buildings, LineClear.
    public const float SideBySide = 2f * TrenchRules.Width;

    static float KeepApart(int[] shared, bool byBuilding) =>
        !byBuilding ? TrenchRules.LineClear : shared != null ? SideBySide : 0f;

    public const string TooClose = "the buildings are too close for a trench between them - lay one by hand from the Build tab";

    // Within EndReach of the walls of any of these buildings.
    static bool BySharedBuilding(int[] shared, float x, float z)
    {
        if (shared == null || BoxOfPile == null)
            return false;
        foreach (int id in shared)
        {
            var b = BoxOfPile(id);
            if (b.exists && UtilityRules.WallDistance(b.cx, b.cz, b.halfX, b.halfZ, b.yaw, x, z) <= UtilityRules.EndReach)
                return true;
        }
        return false;
    }

    string LayoutProblemSharing(TrenchRules.Kind kind, IReadOnlyList<(float x, float z)> points, int[] shared)
    {
        string problem = TrenchRules.LayoutProblem(points);
        if (problem != null)
            return problem;
        Terrain t = Ground();
        for (int i = 1; i < points.Count; i++)
        {
            (float x, float z) a = points[i - 1], b = points[i];
            float length = Mathf.Sqrt((b.x - a.x) * (b.x - a.x) + (b.z - a.z) * (b.z - a.z));
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / 0.5f));
            for (int k = 0; k <= steps; k++)
            {
                float f = (float)k / steps, x = Mathf.Lerp(a.x, b.x, f), z = Mathf.Lerp(a.z, b.z, f);
                float y = t != null ? t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y : 0f;
                string why = EarthworksBlockers.TrenchProblemAt(new Vector3(x, y, z), t);
                if (why != null)
                    return why;
                // Beside a Power Shed several trenches may run side by side into it (buried utilities: Mike's photo); elsewhere they keep apart.
                bool byShed = ShedNear != null && ShedNear(new Vector3(x, y, z), UtilityRules.EndReach) != 0;
                if (DistanceToTrenchLine(x, z) < KeepApart(shared, byShed || BySharedBuilding(shared, x, z)))
                    return TrenchRules.CrossesATrench;
                if (BuiltAt != null && BuiltAt(x, z))
                    return TrenchRules.SomethingBuilt;
            }
        }
        return null;
    }

    // A cable trench routed from one building's panel to another's (auto-routed conduit trenches, 2026-12-28; Mike: "from panel A to panel B"): each
    // end TrenchEndOut outside the wall nearest its panel (the Power Shed's toward the other building), round anything the layout rules forbid, and
    // checked by RoutedLayoutProblem. Null with why when there is no such line.
    // A pipe trench (water pipe in trenches, 2026-12-29) is routed the same way, from the well or fitting to the fitting itself (no panels).
    public List<(float x, float z)> RouteBetween(int sourceId, int targetId, out string problem) => RouteFor(sourceId, targetId, out problem, TrenchRules.Kind.Cable);

    public List<(float x, float z)> RouteFor(int sourceId, int targetId, out string problem, TrenchRules.Kind kind)
    {
        problem = null;
        var s = BoxOfPile != null ? BoxOfPile(sourceId) : default;
        bool pipeRoute = kind == TrenchRules.Kind.Pipe;
        int host = pipeRoute && HostOf != null ? HostOf(targetId) : 0;
        var g = BoxOfPile != null ? BoxOfPile(host != 0 ? host : targetId) : default;
        if (!s.exists || !g.exists || sourceId == targetId)
        {
            problem = UtilityRules.NoEnds;
            return null;
        }
        bool pipe = kind == TrenchRules.Kind.Pipe;
        // a pipe trench comes to the fitting's (or its building's) side facing the source (review, 2026-12-29)
        (bool has, float x, float z) panel = pipe ? (true, s.cx, s.cz) : PanelSpot != null ? PanelSpot(targetId) : default;
        if (!panel.has)
        {
            problem = UtilityRules.NoPanel(NameOf != null ? NameOf(targetId) : "building");
            return null;
        }
        var sourcePanel = !pipe && PanelSpot != null ? PanelSpot(sourceId) : default;
        (float x, float z) toward = sourcePanel.has ? (sourcePanel.x, sourcePanel.z) : (g.cx, g.cz);
        Terrain t = Ground();
        // Review I1: the two buildings' boxes are looked up once, not at every spot the search asks about.
        bool BySourceOrTarget(float x, float z) =>
            UtilityRules.WallDistance(s.cx, s.cz, s.halfX, s.halfZ, s.yaw, x, z) <= UtilityRules.EndReach ||
            UtilityRules.WallDistance(g.cx, g.cz, g.halfX, g.halfZ, g.yaw, x, z) <= UtilityRules.EndReach;
        bool Blocked(float x, float z)
        {
            if (UtilityRules.WallDistance(s.cx, s.cz, s.halfX, s.halfZ, s.yaw, x, z) < 0.6f ||
                UtilityRules.WallDistance(g.cx, g.cz, g.halfX, g.halfZ, g.yaw, x, z) < 0.6f)
                return true;   // the two buildings themselves, whatever the physics sees
            if (BuiltAt != null && BuiltAt(x, z))
                return true;
            float y = t != null ? t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y : 0f;
            if (EarthworksBlockers.TrenchProblemAt(new Vector3(x, y, z), t) != null)
                return true;
            bool byBuilding = BySourceOrTarget(x, z) || (ShedNear != null && ShedNear(new Vector3(x, y, z), UtilityRules.EndReach) != 0);
            return DistanceToTrenchLine(x, z) < KeepApart(new int[0], byBuilding);
        }

        // Review I2: each end at the wall spot nearest its panel, or slid along the wall (0.9 m steps) to the first spot that is clear and beside, not on,
        // another trench.
        (float x, float z)? PickEnd((bool exists, float cx, float cz, float halfX, float halfZ, float yaw) b, (float x, float z) at)
        {
            float span = 2f * Mathf.Max(b.halfX, b.halfZ);
            for (float step = 0f; step <= span; step += SideBySide)
                foreach (float slide in step == 0f ? new[] { 0f } : new[] { step, -step })
                {
                    (float x, float z) p = UtilityRules.TrenchEnd(b.cx, b.cz, b.halfX, b.halfZ, b.yaw, at.x, at.z, slide);
                    if (!Blocked(p.x, p.z))
                        return p;
                }
            return null;
        }
        (float x, float z)? start = PickEnd(s, toward), end = PickEnd(g, (panel.x, panel.z));
        if (start == null || end == null)
        {
            // Review I3: buildings this close leave no room for a trench's end beside either.
            bool close = UtilityRules.WallDistance(s.cx, s.cz, s.halfX, s.halfZ, s.yaw, g.cx, g.cz) <
                         Mathf.Max(g.halfX, g.halfZ) + 2f * UtilityRules.TrenchEndOut + TrenchRules.MinLeg;
            problem = close ? TooClose : TrenchRouter.NoWay;
            return null;
        }
        if (Mathf.Sqrt((start.Value.x - end.Value.x) * (start.Value.x - end.Value.x) + (start.Value.z - end.Value.z) * (start.Value.z - end.Value.z)) <
            TrenchRules.MinLeg)
        {
            problem = TooClose;
            return null;
        }

        List<(float x, float z)> points = TrenchRouter.Route(start.Value, end.Value, Blocked, out problem);
        if (points == null)
            return null;
        problem = RoutedLayoutProblem(kind, points, sourceId, targetId);
        return problem == null ? points : null;
    }

    Terrain Ground() => terrain != null ? terrain : Terrain.activeTerrain;

    // A new game: untouched ground.
    public void ResetEarthworks()
    {
        points.Clear();
        trenches.Clear();
        nextTrenchId = 1;
        ApplyAll();
        TrenchChanged();
    }

    // The height point nearest a world position, and the terrain it is on; false off the terrain.
    bool PointAt(Vector3 world, out Terrain t, out TerrainData data, out int x, out int z)
    {
        t = Ground();
        data = t != null ? DataOf(t) : null;
        x = z = 0;
        if (data == null)
            return false;
        int res = data.heightmapResolution;
        Vector3 local = world - t.transform.position;
        x = Mathf.RoundToInt(local.x / data.size.x * (res - 1));
        z = Mathf.RoundToInt(local.z / data.size.z * (res - 1));
        return x >= 0 && z >= 0 && x < res && z < res;
    }

    // The height point a world position falls on (for the brush checks and the painting).
    public bool NearestPoint(Vector3 world, out int x, out int z) => PointAt(world, out _, out _, out x, out z);

    // One Dirt dug at the point nearest `world` (EarthworksRules.Dig): false, and nothing changed, when it is as deep as it may go.
    public bool TryDig(Vector3 world) => Change(world, true);

    // One Dirt heaped there (EarthworksRules.Build): false when it is as high as it may go.
    public bool TryBuild(Vector3 world) => Change(world, false);

    bool Change(Vector3 world, bool digging)
    {
        if (!PointAt(world, out Terrain t, out TerrainData data, out int x, out int z))
            return false;
        if (appliedTo != data)
            ApplyAll();
        int res = data.heightmapResolution;
        resolution = res;
        int x0 = Mathf.Max(0, x - Window), z0 = Mathf.Max(0, z - Window);
        int x1 = Mathf.Min(res - 1, x + Window), z1 = Mathf.Min(res - 1, z + Window);
        int w = x1 - x0 + 1, h = z1 - z0 + 1;
        float scale = data.size.y;
        float[,] now = data.GetHeights(x0, z0, w, h);
        float[,] was = OriginalOf(t).GetHeights(x0, z0, w, h);
        var metres = new float[h, w];
        var original = new float[h, w];
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                metres[j, i] = now[j, i] * scale;
                original[j, i] = was[j, i] * scale;
            }
        bool changed = digging ? EarthworksRules.Dig(metres, original, x - x0, z - z0) : EarthworksRules.Build(metres, original, x - x0, z - z0);
        if (!changed)
        {
            LastRefusal = digging ? DirtRules.AtTheLimitDown : DirtRules.AtTheLimitUp;
            return false;
        }
        // Every point that would move, slump and all, must be free to: nothing built on it, no trunk or water's edge beside it.
        if (ProtectedAt != null)
        {
            Vector3 corner = t.transform.position;
            float sx = data.size.x / (res - 1), sz = data.size.z / (res - 1);
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    if (Mathf.Abs(metres[j, i] - now[j, i] * scale) < 1e-5f)
                        continue;
                    string why = ProtectedAt(new Vector3(corner.x + (x0 + i) * sx, corner.y + now[j, i] * scale, corner.z + (z0 + j) * sz));
                    if (why != null)
                    {
                        LastRefusal = why;
                        return false;
                    }
                }
        }
        LastRefusal = null;
        Bounds area = WorldBounds(t, data, x0, z0, x1, z1);
        GroundChanging?.Invoke(area);
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                if (Mathf.Abs(metres[j, i] - now[j, i] * scale) < 1e-5f)
                    continue;
                int key = (z0 + j) * res + x0 + i;
                points[key] = new Point { change = metres[j, i] - original[j, i], fresh = 0f };
                onCopy.Add(key);
                now[j, i] = metres[j, i] / scale;
            }
        data.SetHeights(x0, z0, now);
        GroundChanged?.Invoke(area);
        return true;
    }

    // Heights are written whole (SetHeights, not the delayed form), so the ground and its collider are right at once; nothing to sync. Kept for the
    // Shovel to call when it stops, should the delayed form ever be used.
    public void SyncLod()
    {
    }

    static Bounds WorldBounds(Terrain t, TerrainData data, int x0, int z0, int x1, int z1)
    {
        int res = data.heightmapResolution;
        Vector3 corner = t.transform.position;
        float sx = data.size.x / (res - 1), sz = data.size.z / (res - 1);
        var min = new Vector3(corner.x + x0 * sx, corner.y, corner.z + z0 * sz);
        var max = new Vector3(corner.x + x1 * sx, corner.y + data.size.y, corner.z + z1 * sz);
        var b = new Bounds();
        b.SetMinMax(min, max);
        return b;
    }

    // How bare the dug soil is at a height point (EarthworksRules.SoilWeight; 0 where the ground is untouched or grassed back).
    public float SoilAtPoint(int x, int z) =>
        resolution > 0 && points.TryGetValue(z * resolution + x, out Point p) ? EarthworksRules.SoilWeight(p.fresh) : 0f;

    // The same at the height point nearest a world position.
    public float SoilAt(Vector3 world) => PointAt(world, out _, out _, out int x, out int z) ? SoilAtPoint(x, z) : 0f;

    // The change at a height point (metres), 0 where the ground is untouched.
    public float ChangeAt(int x, int z) => points.TryGetValue(z * resolution + x, out Point p) ? p.change : 0f;

    // Every changed point and its soil's age.
    public IEnumerable<(int x, int z, float fresh)> ChangedPoints
    {
        get
        {
            foreach (KeyValuePair<int, Point> p in points)
                yield return (p.Key % resolution, p.Key / resolution, p.Value.fresh);
        }
    }

    public int Resolution => resolution;

    // --- Dug ponds (2026-12-29): the dug ground a pond can stand in ---

    const float DugBelow = -0.01f;  // a point lowered more than this is dug
    const int ClusterGap = 3;       // dug points this close (in points) belong to one patch
    const int PondMargin = 8;       // the window round a patch, so its rim and the ground beyond are in it

    // The windows (height-point rectangles x0, z0, x1, z1) round each patch of dug ground; only patches touching `area` when it is given.
    public List<(int x0, int z0, int x1, int z1)> DugPatches(Bounds? area)
    {
        var result = new List<(int, int, int, int)>();
        Terrain t = Ground();
        TerrainData data = t != null ? DataOf(t) : null;
        if (data == null || resolution == 0)
            return result;
        int res = resolution;
        var dug = new HashSet<int>();
        foreach (KeyValuePair<int, Point> p in points)
            if (p.Value.change < DugBelow)
                dug.Add(p.Key);
        int ax0 = 0, az0 = 0, ax1 = res - 1, az1 = res - 1;
        if (area.HasValue)
        {
            Vector3 corner = t.transform.position;
            float sx = data.size.x / (res - 1), sz = data.size.z / (res - 1);
            ax0 = Mathf.FloorToInt((area.Value.min.x - corner.x) / sx) - ClusterGap;
            az0 = Mathf.FloorToInt((area.Value.min.z - corner.z) / sz) - ClusterGap;
            ax1 = Mathf.CeilToInt((area.Value.max.x - corner.x) / sx) + ClusterGap;
            az1 = Mathf.CeilToInt((area.Value.max.z - corner.z) / sz) + ClusterGap;
        }
        var seen = new HashSet<int>();
        var stack = new Stack<int>();
        foreach (int start in dug)
        {
            int sx0 = start % res, sz0 = start / res;
            if (seen.Contains(start))
                continue;
            int x0 = sx0, z0 = sz0, x1 = sx0, z1 = sz0;
            seen.Add(start);
            stack.Push(start);
            while (stack.Count > 0)
            {
                int k = stack.Pop();
                int px = k % res, pz = k / res;
                x0 = Mathf.Min(x0, px); x1 = Mathf.Max(x1, px);
                z0 = Mathf.Min(z0, pz); z1 = Mathf.Max(z1, pz);
                for (int dz = -ClusterGap; dz <= ClusterGap; dz++)
                    for (int dx = -ClusterGap; dx <= ClusterGap; dx++)
                    {
                        int x = px + dx, z = pz + dz;
                        if (x < 0 || z < 0 || x >= res || z >= res)
                            continue;
                        int j = z * res + x;
                        if (dug.Contains(j) && seen.Add(j))
                            stack.Push(j);
                    }
            }
            result.Add((Mathf.Max(0, x0 - PondMargin), Mathf.Max(0, z0 - PondMargin), Mathf.Min(res - 1, x1 + PondMargin), Mathf.Min(res - 1, z1 + PondMargin)));
        }
        // Windows that overlap become one, so no pond is found twice or cut by a neighbour's window edge; only then are the ones `area` touches kept
        // (final review, 2026-12-29).
        var merged = PondRules.MergeWindows(result);
        if (area.HasValue)
            merged.RemoveAll(w => w.x1 < ax0 || w.x0 > ax1 || w.z1 < az0 || w.z0 > az1);
        return merged;
    }

    // The ground in a window as world heights (row-major, z * width + x), which points are dug, and the world position of its first point.
    public bool HeightWindow(int x0, int z0, int x1, int z1, out float[] heights, out bool[] dug, out Vector3 origin)
    {
        heights = null;
        dug = null;
        origin = Vector3.zero;
        Terrain t = Ground();
        TerrainData data = t != null ? DataOf(t) : null;
        if (data == null || resolution == 0)
            return false;
        int res = resolution, w = x1 - x0 + 1, h = z1 - z0 + 1;
        float[,] now = data.GetHeights(x0, z0, w, h);
        Vector3 corner = t.transform.position;
        float sx = data.size.x / (res - 1), sz = data.size.z / (res - 1);
        heights = new float[w * h];
        dug = new bool[w * h];
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                heights[j * w + i] = corner.y + now[j, i] * data.size.y;
                dug[j * w + i] = points.TryGetValue((z0 + j) * res + x0 + i, out Point p) && p.change < DugBelow;
            }
        origin = new Vector3(corner.x + x0 * sx, 0f, corner.z + z0 * sz);
        return true;
    }

    void OnDayChanged() => AdvanceDay(TimeManager.Instance != null && TimeManager.Instance.CurrentSeason == Season.Winter);

    // A game day passes: outside Winter every changed point's soil ages a day; a point back where it started whose soil has grassed over is forgotten.
    public void AdvanceDay(bool winter)
    {
        if (winter)
            return;
        SettleRidges();
        if (points.Count == 0)
            return;
        var keys = new List<int>(points.Keys);
        foreach (int key in keys)
        {
            Point p = points[key];
            p.fresh += 1f;
            if (EarthworksRules.IsRestored(p.change, 0f) && EarthworksRules.SoilWeight(p.fresh) <= 0f)
                points.Remove(key);
            else
                points[key] = p;
        }
        SoilAged?.Invoke();
    }

    // Puts every kept change on the current terrain copy, and the untouched ground back on any point this wrote that is no longer changed. Then
    // GroundChanged for the whole area, so what rests on the ground settles on the ground as it now is.
    void ApplyAll()
    {
        Terrain t = Ground();
        TerrainData data = t != null ? DataOf(t) : null;
        if (data == null)
            return;
        if (data != appliedTo)
            onCopy.Clear(); // a new copy starts untouched
        appliedTo = data;
        int res = data.heightmapResolution;
        if (resolution == 0)
            resolution = res;
        var touched = new HashSet<int>(onCopy);
        touched.UnionWith(points.Keys);
        if (touched.Count == 0)
            return;
        int x0 = int.MaxValue, z0 = int.MaxValue, x1 = int.MinValue, z1 = int.MinValue;
        foreach (int key in touched)
        {
            int x = key % res, z = key / res;
            x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x);
            z0 = Mathf.Min(z0, z); z1 = Mathf.Max(z1, z);
        }
        int w = x1 - x0 + 1, h = z1 - z0 + 1;
        float scale = data.size.y;
        GroundChanging?.Invoke(WorldBounds(t, data, x0, z0, x1, z1));
        float[,] heights = data.GetHeights(x0, z0, w, h);
        float[,] was = OriginalOf(t).GetHeights(x0, z0, w, h);
        foreach (int key in touched)
        {
            int x = key % res, z = key / res;
            float change = points.TryGetValue(key, out Point p) ? p.change : 0f;
            heights[z - z0, x - x0] = was[z - z0, x - x0] + change / scale;
        }
        data.SetHeights(x0, z0, heights);
        onCopy.Clear();
        onCopy.UnionWith(points.Keys);
        GroundChanged?.Invoke(WorldBounds(t, data, x0, z0, x1, z1));
    }

    string ISaveable.SaveFile => "world";
    string ISaveable.SaveKey => "earthworks";

    object ISaveable.CaptureState()
    {
        var data = new EarthworksSaveData { resolution = resolution, points = new List<int>(), change = new List<float>(), fresh = new List<float>(), trenches = new List<TrenchSave>(trenches) };
        foreach (KeyValuePair<int, Point> p in points)
        {
            data.points.Add(p.Key);
            data.change.Add(p.Value.change);
            data.fresh.Add(p.Value.fresh);
        }
        return data;
    }

    void ISaveable.RestoreState(string json)
    {
        EarthworksSaveData data = JsonUtility.FromJson<EarthworksSaveData>(json);
        points.Clear();
        if (data != null && data.points != null)
        {
            resolution = data.resolution;
            for (int i = 0; i < data.points.Count; i++)
                points[data.points[i]] = new Point { change = i < data.change.Count ? data.change[i] : 0f, fresh = i < data.fresh.Count ? data.fresh[i] : 0f };
        }
        trenches.Clear();
        nextTrenchId = 1;
        if (data != null && data.trenches != null)
            foreach (TrenchSave trench in data.trenches)
            {
                trenches.Add(trench);
                nextTrenchId = Mathf.Max(nextTrenchId, trench.id + 1);
            }
        // On whatever copy the world has now: a fresh one starts untouched; the same one (a load without a new world) has the old dig put back first.
        ApplyAll();
        TrenchChanged();
    }
}
