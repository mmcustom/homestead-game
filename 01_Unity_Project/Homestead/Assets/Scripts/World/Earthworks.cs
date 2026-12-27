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

    public void RemoveTrench(int id)
    {
        if (trenches.RemoveAll(t => t.id == id) > 0)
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
    public string TrenchLayoutProblem(TrenchRules.Kind kind, IReadOnlyList<(float x, float z)> points)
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
                if (DistanceToTrenchLine(x, z) < TrenchRules.LineClear)
                    return TrenchRules.CrossesATrench;
            }
        }
        return null;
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

    void OnDayChanged() => AdvanceDay(TimeManager.Instance != null && TimeManager.Instance.CurrentSeason == Season.Winter);

    // A game day passes: outside Winter every changed point's soil ages a day; a point back where it started whose soil has grassed over is forgotten.
    public void AdvanceDay(bool winter)
    {
        if (winter || points.Count == 0)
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
