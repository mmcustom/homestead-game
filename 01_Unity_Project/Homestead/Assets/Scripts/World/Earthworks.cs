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
            ApplyAll();
    }

    Terrain Ground() => terrain != null ? terrain : Terrain.activeTerrain;

    // A new game: untouched ground.
    public void ResetEarthworks()
    {
        points.Clear();
        ApplyAll();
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
        var data = new EarthworksSaveData { resolution = resolution, points = new List<int>(), change = new List<float>(), fresh = new List<float>() };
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
        // On whatever copy the world has now: a fresh one starts untouched; the same one (a load without a new world) has the old dig put back first.
        ApplyAll();
    }
}
