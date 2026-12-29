using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class DugPondsSaveData
{
    public List<string> names = new List<string>();
    public List<int> lowest = new List<int>(); // each pond's lowest height point (z * resolution + x), to find it again
    public int next = 1;
}

// Dug ponds (2026-12-29, docs/superpowers/specs/2026-12-29-dug-ponds-design.md; Mike: "lets go with ponds", any dug hole that holds water). Works out the
// ponds in dug ground (PondRules) when the ground changes, keeps each pond's water as its PondManager level (so evaporation, Low / Very Low, quality and
// the level's save come from there), gives it its rain by volume with the ground draining into it, and shows each as a flat water surface at its level
// with its own WaterSource (drink, fill, wade). Creates itself at startup, so nothing is added to a scene.
public class DugPonds : MonoBehaviour, ISaveable
{
    public static DugPonds Instance { get; private set; }

    [Tooltip("The ground draining into a pond, as a multiple of the pond's own area (the design's first pass: 2).")]
    public float catchmentPerArea = 2f;
    [Tooltip("A pond's surface is rebuilt when its water moves this much (metres).")]
    public float rebuildStep = 0.02f;

    sealed class Pond
    {
        public string name;
        public PondRules.Basin basin;
        public float[] heights;
        public int width, x0, z0;
        public Vector3 origin;
        public HashSet<int> cells;      // world height-point indices
        public int lowestWorld;
        public float capacity, area;
        public GameObject go;
        public Mesh mesh;
        public float shown = float.NaN;
    }

    readonly List<Pond> ponds = new List<Pond>();
    readonly List<Bounds> dirty = new List<Bounds>();
    bool dirtyAll = true;
    int nextNumber = 1;
    List<(string name, int lowestWorld)> pendingSaved;
    Earthworks linkedWorks;
    bool linkedSave;
    float nextCheck;

    public event Action PondsChanged;

    // The map's water layer includes dug ponds, but building the map image is costly (final review, 2026-12-29): it is built again only when a
    // pond with water appears, goes or changes its outline, and only once the ground has been still for a few seconds, never while digging.
    const float MinimapQuiet = 3f;
    bool minimapDue;
    float nextMinimap;

    void NoteMinimap()
    {
        minimapDue = true;
        nextMinimap = Time.unscaledTime + MinimapQuiet;
    }

    public IReadOnlyList<string> Names
    {
        get
        {
            var list = new List<string>();
            foreach (Pond p in ponds)
                list.Add(p.name);
            return list;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (Instance != null)
            return;
        var go = new GameObject("Dug Ponds");
        go.hideFlags = HideFlags.DontSave;
        DontDestroyOnLoad(go);
        go.AddComponent<DugPonds>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        Unlink();
        if (Instance == this)
            Instance = null;
    }

    // --- Links: the ground, the rain hour, the save ---

    void Update()
    {
        if (Instance != this)
            return;
        if (!linkedSave && SaveManager.Instance != null)
        {
            SaveManager.Instance.Register(this);
            linkedSave = true;
        }
        if (PondManager.Instance != null)
        {
            PondManager.Instance.HourApplied -= OnHour;
            PondManager.Instance.HourApplied += OnHour;
        }
        if (Earthworks.Instance != linkedWorks)
        {
            if (linkedWorks != null)
                linkedWorks.GroundChanged -= OnGround;
            linkedWorks = Earthworks.Instance;
            if (linkedWorks != null)
                linkedWorks.GroundChanged += OnGround;
            dirtyAll = true;
        }
        if (minimapDue && Time.unscaledTime >= nextMinimap)
        {
            minimapDue = false;
            MinimapTerrain.Invalidate();
        }
        if (Time.unscaledTime >= nextCheck)
        {
            nextCheck = Time.unscaledTime + 1f;
            foreach (Pond p in ponds)
                ShowLevel(p); // evaporation and loads move levels outside the rain hour
        }
    }

    void LateUpdate()
    {
        if (Instance != this)
            return;
        if (dirtyAll)
            RebuildAll();
        else if (dirty.Count > 0)
            RebuildDirty();
    }

    void Unlink()
    {
        if (linkedWorks != null)
            linkedWorks.GroundChanged -= OnGround;
        linkedWorks = null;
        if (PondManager.Instance != null)
            PondManager.Instance.HourApplied -= OnHour;
        if (linkedSave && SaveManager.Instance != null)
            SaveManager.Instance.Unregister(this);
        linkedSave = false;
    }

    void OnGround(Bounds area) => dirty.Add(area);

    // One rain hour: what falls on each pond and drains into it, as a share of what it holds when full.
    void OnHour(WeatherType precipitation)
    {
        PondManager pm = PondManager.Instance;
        float mm = WeatherManager.Instance != null ? WeatherManager.Instance.RainMmPerHour(precipitation) : 0f;
        if (pm == null || mm <= 0f)
            return;
        foreach (Pond p in ponds)
        {
            if (p.capacity <= 0f)
                continue;
            pm.SetLevel(p.name, pm.LevelOf(p.name) + PondRules.RainVolume(mm, p.area, catchmentPerArea) / p.capacity);
            ShowLevel(p);
            NoteFilled(p);
        }
    }

    // The first time a dug pond holds water: a Water Sources entry in the journal and the "Digging a Pond" Know-how (once each; both managers
    // ignore repeats).
    static void NoteFilled(Pond p)
    {
        if (p.go == null || !p.go.activeSelf)
            return;
        if (DiscoveryManager.Instance != null && !DiscoveryManager.Instance.IsDiscovered("dug_pond"))
        {
            WaterSource source = p.go.GetComponent<WaterSource>();
            Vector3 at = source != null && source.Zones.Length > 0 ? source.Zones[0].center : p.origin;
            DiscoveryManager.Instance.Discover("dug_pond", "Dug pond", DiscoveryCategory.WaterSource, at);
        }
        if (JournalManager.Instance != null && !JournalManager.Instance.HasKnowHow(KnowHowRules.DugPond))
            JournalManager.Instance.NoteHappening(KnowHowRules.Happening.PondFilled);
    }

    // --- Finding the ponds ---

    // Every pond worked out again from the ground: a load, a new world, or the first look. Saved ponds keep their names (and their levels in
    // PondManager) by their lowest points; others are new and empty.
    void RebuildAll()
    {
        dirtyAll = false;
        dirty.Clear();
        PondManager pm = PondManager.Instance;
        var old = new List<Pond>(ponds);
        var saved = pendingSaved;
        pendingSaved = null;
        if (saved == null)
        {
            saved = new List<(string, int)>();
            foreach (Pond p in old)
                saved.Add((p.name, p.lowestWorld));
        }
        foreach (Pond p in old)
            DestroyPond(p);
        ponds.Clear();
        if (Earthworks.Instance == null)
        {
            PondsChanged?.Invoke();
            return;
        }

        var kept = new HashSet<string>();
        foreach (Pond p in FindPonds(null))
        {
            int match = PondRules.MatchSaved(saved, p.lowestWorld, Earthworks.Instance.Resolution);
            if (match >= 0 && !kept.Contains(saved[match].name))
            {
                p.name = saved[match].name;
                if (pm != null && !pm.HasLevel(p.name))
                    pm.SetLevel(p.name, 0f);
            }
            else
            {
                p.name = "Dug pond " + nextNumber++;
                pm?.SetLevel(p.name, 0f);
            }
            kept.Add(p.name);
            pm?.MarkDug(p.name);
            ponds.Add(p);
            ShowLevel(p);
        }
        foreach (var s in saved)
            if (!kept.Contains(s.name))
                pm?.Forget(s.name);
        PondsChanged?.Invoke();
    }

    // The ponds near a change worked out again, their water carried over (PondRules.CarryWater).
    void RebuildDirty()
    {
        if (Earthworks.Instance == null)
        {
            dirty.Clear();
            return;
        }
        Bounds area = dirty[0];
        for (int i = 1; i < dirty.Count; i++)
            area.Encapsulate(dirty[i]);
        dirty.Clear();

        PondManager pm = PondManager.Instance;
        int res = Earthworks.Instance.Resolution;
        // The ponds the changed ground reaches are looked at again whole, so a pond filled in (it has no dug patch any more) goes, and one only
        // partly reached is found again entire (playtest, 2026-12-29).
        Bounds reach = area;
        reach.Expand(new Vector3(PondRules.Cell * 8f, 0f, PondRules.Cell * 8f));
        var affected = new List<Pond>();
        Bounds look = area;
        foreach (Pond p in ponds)
        {
            Bounds cells = CellBounds(p);
            if (cells.min.x <= reach.max.x && cells.max.x >= reach.min.x && cells.min.z <= reach.max.z && cells.max.z >= reach.min.z)
            {
                affected.Add(p);
                look.Encapsulate(cells);
            }
        }
        List<Pond> found = FindPonds(look, out List<(int x0, int z0, int x1, int z1)> windows);
        foreach (Pond p in ponds)
        {
            if (affected.Contains(p))
                continue;
            foreach (int c in p.cells)
            {
                int x = c % res, z = c / res;
                bool inside = false;
                foreach (var w in windows)
                    if (x >= w.x0 && x <= w.x1 && z >= w.z0 && z <= w.z1) { inside = true; break; }
                if (inside)
                {
                    affected.Add(p);
                    break;
                }
            }
        }
        if (affected.Count == 0 && found.Count == 0)
            return;

        var before = new List<(string name, HashSet<int> cells, float volume)>();
        foreach (Pond p in affected)
            before.Add((p.name, p.cells, (pm != null ? pm.LevelOf(p.name) : 0f) * p.capacity));
        var after = new List<HashSet<int>>();
        foreach (Pond p in found)
            after.Add(p.cells);
        List<(string name, float volume)> carried = PondRules.CarryWater(before, after, ref nextNumber);

        // A pond that keeps its name keeps its water object (final review, 2026-12-29: no tear-down on every Shovel blow, so the Drink / Fill
        // prompt holds while digging); only its mesh, position and zone are brought up to date.
        var oldByName = new Dictionary<string, Pond>();
        foreach (Pond p in affected)
        {
            oldByName[p.name] = p;
            ponds.Remove(p);
        }
        var kept = new HashSet<string>();
        for (int i = 0; i < found.Count; i++)
        {
            Pond p = found[i];
            p.name = carried[i].name;
            kept.Add(p.name);
            float level = p.capacity > 0f ? Mathf.Min(carried[i].volume, p.capacity) / p.capacity : 0f;
            pm?.SetLevel(p.name, level);
            pm?.MarkDug(p.name);
            if (oldByName.TryGetValue(p.name, out Pond old) && old.go != null)
            {
                p.go = old.go;
                p.mesh = old.mesh;
                old.go = null;
                old.mesh = null;
                p.go.transform.position = p.origin;
                Configure(p);
                if (level > 0f && !old.cells.SetEquals(p.cells))
                    NoteMinimap(); // a pond with water changed its outline
            }
            else if (level > 0f)
                NoteMinimap();
            ponds.Add(p);
            ShowLevel(p);
        }
        foreach (Pond p in affected)
        {
            if (p.go != null && p.go.activeSelf)
                NoteMinimap(); // a pond with water is gone
            DestroyPond(p);
            if (!kept.Contains(p.name))
                pm?.Forget(p.name);
        }
        PondsChanged?.Invoke();
    }

    List<Pond> FindPonds(Bounds? area) => FindPonds(area, out _);

    // The world rectangle a pond's points cover (height ignored).
    static Bounds CellBounds(Pond p)
    {
        float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
        foreach (int i in p.basin.points)
        {
            float x = p.origin.x + (i % p.width) * PondRules.Cell, z = p.origin.z + (i / p.width) * PondRules.Cell;
            x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x);
            z0 = Mathf.Min(z0, z); z1 = Mathf.Max(z1, z);
        }
        var b = new Bounds();
        b.SetMinMax(new Vector3(x0, -1000f, z0), new Vector3(x1, 1000f, z1));
        return b;
    }

    List<Pond> FindPonds(Bounds? area, out List<(int x0, int z0, int x1, int z1)> windows)
    {
        var result = new List<Pond>();
        Earthworks works = Earthworks.Instance;
        windows = works != null ? works.DugPatches(area) : new List<(int, int, int, int)>();
        if (works == null)
            return result;
        int res = works.Resolution;
        foreach (var w in windows)
        {
            if (!works.HeightWindow(w.x0, w.z0, w.x1, w.z1, out float[] heights, out bool[] dug, out Vector3 origin))
                continue;
            int width = w.x1 - w.x0 + 1, depth = w.z1 - w.z0 + 1;
            foreach (PondRules.Basin b in PondRules.Find(heights, dug, width, depth))
            {
                var p = new Pond { basin = b, heights = heights, width = width, x0 = w.x0, z0 = w.z0, origin = origin, cells = new HashSet<int>() };
                foreach (int i in b.points)
                    p.cells.Add((w.z0 + i / width) * res + w.x0 + i % width);
                p.lowestWorld = (w.z0 + b.lowest / width) * res + w.x0 + b.lowest % width;
                p.capacity = PondRules.Capacity(b, heights);
                p.area = PondRules.Area(b);
                result.Add(p);
            }
        }
        return result;
    }

    // --- The water's surface ---

    void ShowLevel(Pond p)
    {
        PondManager pm = PondManager.Instance;
        float level = pm != null ? pm.LevelOf(p.name) : 0f;
        if (level <= 0f || p.capacity <= 0f)
        {
            if (p.go != null && p.go.activeSelf)
            {
                p.go.SetActive(false);
                NoteMinimap(); // dried up: off the map
            }
            p.shown = float.NaN;
            return;
        }
        if (p.go == null || !p.go.activeSelf)
            NoteMinimap(); // water at last: on the map
        // Drawn just under the rim when full, so water and ground never fight at the shore (final review, 2026-12-29).
        float height = PondRules.ShownHeight(PondRules.HeightForVolume(p.basin, p.heights, level * p.capacity), p.basin.spill);
        if (p.go != null && p.go.activeSelf && !float.IsNaN(p.shown) && Mathf.Abs(height - p.shown) < rebuildStep)
            return;
        p.shown = height;
        if (p.go == null)
            MakeObject(p);
        p.go.SetActive(true);

        var (vertices, triangles) = PondRules.SurfaceMesh(p.basin, p.width, height);
        var verts = new Vector3[vertices.Count];
        for (int i = 0; i < verts.Length; i++)
            verts[i] = new Vector3(vertices[i].x, vertices[i].y, vertices[i].z);
        p.mesh.Clear();
        p.mesh.vertices = verts;
        p.mesh.triangles = triangles.ToArray();
        p.mesh.RecalculateNormals();
        p.mesh.RecalculateBounds();
        var collider = p.go.GetComponent<MeshCollider>();
        collider.sharedMesh = null;
        collider.sharedMesh = p.mesh;
    }

    void MakeObject(Pond p)
    {
        p.go = new GameObject(p.name);
        p.go.transform.SetParent(transform, false);
        p.go.transform.position = p.origin;
        int water = LayerMask.NameToLayer("Water");
        if (water >= 0)
            p.go.layer = water;
        p.mesh = new Mesh { name = p.name };
        p.go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
        var renderer = p.go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = WaterMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        p.go.AddComponent<MeshCollider>();
        p.go.AddComponent<WaterSource>();
        Configure(p);
    }

    // The pond's name and WaterSource zone (a reused object is brought up to date the same way).
    static void Configure(Pond p)
    {
        p.go.name = p.name;
        if (p.mesh != null)
            p.mesh.name = p.name;
        // The zone is centred on the pond and reaches its farthest point (WaterSource answers for a dug pond from anywhere anyway).
        Vector3 centre = Vector3.zero;
        foreach (int i in p.basin.points)
            centre += new Vector3(p.origin.x + (i % p.width) * PondRules.Cell, 0f, p.origin.z + (i / p.width) * PondRules.Cell);
        centre /= Mathf.Max(1, p.basin.points.Count);
        float radius = 0f;
        foreach (int i in p.basin.points)
            radius = Mathf.Max(radius, Vector2.Distance(new Vector2(centre.x, centre.z),
                new Vector2(p.origin.x + (i % p.width) * PondRules.Cell, p.origin.z + (i / p.width) * PondRules.Cell)));
        p.go.GetComponent<WaterSource>().ConfigureDug(p.name, centre, radius + PondRules.Cell);
    }

    static Material WaterMaterial()
    {
        WaterSource property = WaterSource.Property;
        Renderer r = property != null ? property.GetComponentInChildren<Renderer>(true) : null;
        return r != null ? r.sharedMaterial : null;
    }

    void DestroyPond(Pond p)
    {
        if (p.go != null)
            Destroy(p.go);
        if (p.mesh != null)
            Destroy(p.mesh);
        p.go = null;
        p.mesh = null;
    }

    // --- Save: names and lowest points; the water itself is in PondManager's save ---

    string ISaveable.SaveFile => "world";
    string ISaveable.SaveKey => "dugponds";

    object ISaveable.CaptureState()
    {
        var data = new DugPondsSaveData { next = nextNumber };
        foreach (Pond p in ponds)
        {
            data.names.Add(p.name);
            data.lowest.Add(p.lowestWorld);
        }
        return data;
    }

    void ISaveable.RestoreState(string json)
    {
        DugPondsSaveData data = JsonUtility.FromJson<DugPondsSaveData>(json);
        pendingSaved = new List<(string, int)>();
        if (data != null && data.names != null && data.lowest != null)
            for (int i = 0; i < data.names.Count && i < data.lowest.Count; i++)
                pendingSaved.Add((data.names[i], data.lowest[i]));
        nextNumber = data != null ? Mathf.Max(1, data.next) : 1;
        dirtyAll = true;
    }
}
