using System.Collections.Generic;
using UnityEngine;

// Slice F1 (ForestFloorRules has the numbers): the forest floor's ground cover, grown when the world loads, and kept clear of anything built.
//   On the property's terrain (ForestFloorPlacer adds it and fills in the pack's ground-cover prefabs). At Start it gives RuntimeTerrain's copy of the
//   terrain data one detail layer per prefab and paints them from the tree layout: ferns, grasses, ivy, lily of the valley and small plants where it is
//   wooded, never on a path (the dirt and gravel painting), in water or on steep ground. The TerrainData asset is never touched.
//   Anything built (every WoodManager pile's view) has the cover cleared under it, and the clutter ForestFloorPlacer placed there hidden; this is redone
//   when the piles change and when a save loads. The cover thins with the season and under snow (SeasonDensity).
//   Presentation only.
[RequireComponent(typeof(Terrain))]
public class ForestFloor : MonoBehaviour
{
    [System.Serializable]
    public class CoverPrefab
    {
        public GameObject prefab;
        public ForestFloorRules.Cover cover;
    }

    [SerializeField] CoverPrefab[] covers = new CoverPrefab[0];
    [SerializeField] Transform clutter;   // the "Forest Floor" root the placer filled
    [SerializeField] int seed = 20261129;

    Terrain terrain;
    TerrainData data;
    float baseDensity = 1f;
    SeasonalGround ground;
    readonly HashSet<int> pending = new HashSet<int>();
    int lastPileCount = -1;
    float nextSeasonCheck;
    bool painted;
    readonly List<int> grassLayers = new List<int>(), dryLayers = new List<int>();
    bool grassDry;

    public static ForestFloor Instance { get; private set; }

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        if (WoodManager.Instance != null)
            WoodManager.Instance.PileChanged -= OnPileChanged;
    }

    void Start()
    {
        terrain = GetComponent<Terrain>();
        if (terrain == null || covers.Length == 0)
            return;
        data = RuntimeTerrain.Data(terrain);
        Paint();
        ground = FindAnyObjectByType<SeasonalGround>();
        if (WoodManager.Instance != null)
            WoodManager.Instance.PileChanged += OnPileChanged;
    }

    void OnPileChanged(WoodPileState pile) => pending.Add(pile.id);

    void LateUpdate()
    {
        if (!painted)
            return;
        WoodManager wood = WoodManager.Instance;
        if (wood != null)
        {
            if (wood.Piles.Count != lastPileCount)
            {
                lastPileCount = wood.Piles.Count;
                foreach (WoodPileState pile in wood.Piles)
                    ClearUnder(pile);
                pending.Clear();
            }
            else if (pending.Count > 0)
            {
                foreach (WoodPileState pile in wood.Piles)
                    if (pending.Contains(pile.id))
                        ClearUnder(pile);
                pending.Clear();
            }
        }
        if (Time.unscaledTime >= nextSeasonCheck)
        {
            nextSeasonCheck = Time.unscaledTime + 2f;
            TimeManager time = TimeManager.Instance;
            float snow = ground != null ? ground.Amount : 0f;
            if (time != null)
            {
                terrain.detailObjectDensity = baseDensity * ForestFloorRules.SeasonDensity((int)time.CurrentSeason, time.SeasonProgress, snow);
                SetGrassDry(ForestFloorRules.GrassIsDry((int)time.CurrentSeason, time.SeasonProgress));
            }
        }
    }

    // --- Painting the ground cover ---

    void Paint()
    {
        var prototypes = new List<DetailPrototype>();
        foreach (CoverPrefab c in covers)
        {
            if (c.prefab == null)
                continue;
            prototypes.Add(new DetailPrototype
            {
                prototype = c.prefab,
                usePrototypeMesh = true,
                useInstancing = true,
                renderMode = DetailRenderMode.VertexLit,
                minWidth = 0.8f, maxWidth = 1.3f, minHeight = 0.8f, maxHeight = 1.3f,
                noiseSpread = 0.4f,
                healthyColor = Color.white, dryColor = Color.white,
            });
        }
        if (prototypes.Count == 0)
            return;
        int res = ForestFloorRules.DetailResolution;
        // The property's terrain is in coverage mode (0-255 cover per cell, Unity's default since 2022); the painting below counts plants per cell.
        data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
        data.SetDetailResolution(res, ForestFloorRules.DetailPatch);
        data.detailPrototypes = prototypes.ToArray();
        terrain.detailObjectDistance = ForestFloorRules.DetailDistance;
        baseDensity = 1f;
        terrain.detailObjectDensity = baseDensity;

        Vector3 size = data.size, origin = terrain.transform.position;
        float cell = size.x / res;
        int[] treesNear = TreeCounts(res, cell);
        bool[] wet = WaterCells(res, cell, origin);

        // The painting: which cells are path (dirt or gravel, layers 1 and 2) at the alphamap's resolution.
        int ares = data.alphamapResolution;
        float[,,] alpha = data.GetAlphamaps(0, 0, ares, ares);
        int layers = alpha.GetLength(2);

        var layerMaps = new int[prototypes.Count][,];
        for (int i = 0; i < layerMaps.Length; i++)
            layerMaps[i] = new int[res, res];
        var byKind = new Dictionary<ForestFloorRules.Cover, List<int>>();
        grassLayers.Clear();
        dryLayers.Clear();
        int li = 0;
        foreach (CoverPrefab c in covers)
        {
            if (c.prefab == null)
                continue;
            int layer = li++;
            if (c.cover == ForestFloorRules.Cover.Grass) grassLayers.Add(layer);
            if (c.cover == ForestFloorRules.Cover.DryGrass) { dryLayers.Add(layer); continue; }   // filled from the grass in Fall (SetGrassDry)
            if (!byKind.TryGetValue(c.cover, out List<int> list))
                byKind[c.cover] = list = new List<int>();
            list.Add(layer);
        }

        var random = new System.Random(seed);
        float ox = (float)random.NextDouble() * 1000f, oy = (float)random.NextDouble() * 1000f;
        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                int k = y * res + x;
                if (wet[k])
                    continue;
                float wooded = ForestFloorRules.Woodedness(treesNear[k]);
                if (wooded <= 0f)
                    continue;
                float u = (x + 0.5f) / res, v = (y + 0.5f) / res;
                if (data.GetSteepness(u, v) > ForestFloorRules.MaxSlopeDegrees)
                    continue;
                int ax = Mathf.Min(ares - 1, (int)(u * ares)), ay = Mathf.Min(ares - 1, (int)(v * ares));
                float path = (layers > 1 ? alpha[ay, ax, 1] : 0f) + (layers > 2 ? alpha[ay, ax, 2] : 0f);
                if (path > ForestFloorRules.PathWeight)
                    continue;
                int kindIndex = 0;
                foreach (var pair in byKind)
                {
                    float n = Mathf.PerlinNoise(ox + kindIndex * 37.1f + x * cell / 9f, oy + kindIndex * 51.7f + y * cell / 9f);
                    kindIndex++;
                    int count = ForestFloorRules.CountWithJitter(pair.Key, wooded, n, random);
                    if (count <= 0)
                        continue;
                    List<int> choices = pair.Value;
                    layerMaps[choices[random.Next(choices.Count)]][y, x] += count;
                }
            }
        }
        for (int i = 0; i < layerMaps.Length; i++)
            data.SetDetailLayer(0, 0, i, layerMaps[i]);
        grassDry = false;
        painted = true;
    }

    // Fall and Winter: the grass cells' plants move over to the dry-grass layers (and back in Spring), keeping any cells cleared under building.
    void SetGrassDry(bool dry)
    {
        if (dry == grassDry || grassLayers.Count == 0 || dryLayers.Count == 0)
            return;
        grassDry = dry;
        List<int> from = dry ? grassLayers : dryLayers, to = dry ? dryLayers : grassLayers;
        int res = data.detailWidth;
        var sums = new int[to.Count][,];
        for (int t = 0; t < to.Count; t++)
            sums[t] = new int[res, res];
        var empty = new int[res, res];
        for (int f = 0; f < from.Count; f++)
        {
            int[,] m = data.GetDetailLayer(0, 0, res, res, from[f]);
            int[,] into = sums[f % to.Count];
            for (int y = 0; y < res; y++)
                for (int x = 0; x < res; x++)
                    into[y, x] += m[y, x];
            data.SetDetailLayer(0, 0, from[f], empty);
        }
        for (int t = 0; t < to.Count; t++)
            data.SetDetailLayer(0, 0, to[t], sums[t]);
    }

    // How many trees stand within reach of each detail cell, from a coarse grid of the terrain's tree instances.
    int[] TreeCounts(int res, float cell)
    {
        Vector3 size = data.size;
        const float Coarse = 4f;
        int cw = Mathf.CeilToInt(size.x / Coarse), ch = Mathf.CeilToInt(size.z / Coarse);
        var grid = new int[cw * ch];
        foreach (TreeInstance t in data.treeInstances)
        {
            int gx = Mathf.Clamp((int)(t.position.x * size.x / Coarse), 0, cw - 1), gy = Mathf.Clamp((int)(t.position.z * size.z / Coarse), 0, ch - 1);
            grid[gy * cw + gx]++;
        }
        int reach = Mathf.CeilToInt(ForestFloorRules.TreeReachMetres / Coarse);
        var near = new int[cw * ch];
        for (int gy = 0; gy < ch; gy++)
            for (int gx = 0; gx < cw; gx++)
            {
                int n = 0;
                for (int dy = -reach; dy <= reach; dy++)
                    for (int dx = -reach; dx <= reach; dx++)
                    {
                        int x = gx + dx, y = gy + dy;
                        if (x >= 0 && y >= 0 && x < cw && y < ch)
                            n += grid[y * cw + x];
                    }
                near[gy * cw + gx] = n;
            }
        var result = new int[res * res];
        for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
                result[y * res + x] = near[Mathf.Min(ch - 1, (int)(y * cell / Coarse)) * cw + Mathf.Min(cw - 1, (int)(x * cell / Coarse))];
        return result;
    }

    // Cells over water (the creek, spring and pond), from a coarse grid of downward rays.
    static bool[] WaterCellsCoarse(Terrain terrain, Vector3 origin, Vector3 size, out int cw, out int ch, float coarse)
    {
        cw = Mathf.CeilToInt(size.x / coarse);
        ch = Mathf.CeilToInt(size.z / coarse);
        var wet = new bool[cw * ch];
        int waterLayer = LayerMask.NameToLayer("Water");
        for (int gy = 0; gy < ch; gy++)
            for (int gx = 0; gx < cw; gx++)
            {
                var p = new Vector3(origin.x + (gx + 0.5f) * coarse, origin.y + size.y + 5f, origin.z + (gy + 0.5f) * coarse);
                if (Physics.Raycast(p, Vector3.down, out RaycastHit hit, size.y + 20f, ~0, QueryTriggerInteraction.Collide) &&
                    (hit.collider.GetComponentInParent<WaterSource>() != null || (waterLayer >= 0 && hit.collider.gameObject.layer == waterLayer)))
                    wet[gy * cw + gx] = true;
            }
        return wet;
    }

    bool[] WaterCells(int res, float cell, Vector3 origin)
    {
        const float Coarse = 3f;
        bool[] coarse = WaterCellsCoarse(terrain, origin, data.size, out int cw, out int ch, Coarse);
        var result = new bool[res * res];
        for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
                result[y * res + x] = coarse[Mathf.Min(ch - 1, (int)(y * cell / Coarse)) * cw + Mathf.Min(cw - 1, (int)(x * cell / Coarse))];
        return result;
    }

    // --- Keeping it clear of anything built ---

    void ClearUnder(WoodPileState pile)
    {
        if (WoodManager.Instance == null || data == null)
            return;
        GameObject view = WoodManager.Instance.ViewOf(pile.id);
        Bounds b;
        if (view != null && TryBounds(view, out b))
        { }
        else
            b = new Bounds(pile.position, new Vector3(1.5f, 2f, 1.5f));
        b.Expand(ForestFloorRules.ClearUnderBuildMetres * 2f);
        ClearBounds(b);
    }

    static bool TryBounds(GameObject go, out Bounds b)
    {
        b = default;
        bool any = false;
        foreach (Collider c in go.GetComponentsInChildren<Collider>())
        {
            if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds);
        }
        if (!any)
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
        return any;
    }

    public void ClearBounds(Bounds b)
    {
        if (data == null || data.detailPrototypes.Length == 0)
            return;
        Vector3 origin = terrain.transform.position, size = data.size;
        int res = data.detailWidth;
        int x0 = Mathf.Clamp(Mathf.FloorToInt((b.min.x - origin.x) / size.x * res), 0, res - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt((b.min.z - origin.z) / size.z * res), 0, res - 1);
        int x1 = Mathf.Clamp(Mathf.CeilToInt((b.max.x - origin.x) / size.x * res), 0, res - 1);
        int y1 = Mathf.Clamp(Mathf.CeilToInt((b.max.z - origin.z) / size.z * res), 0, res - 1);
        int w = x1 - x0 + 1, h = y1 - y0 + 1;
        var empty = new int[h, w];
        for (int layer = 0; layer < data.detailPrototypes.Length; layer++)
            data.SetDetailLayer(x0, y0, layer, empty);
        if (clutter != null)
            foreach (Transform piece in clutter)
            {
                Vector3 p = piece.position;
                if (p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z)
                    piece.gameObject.SetActive(false);
            }
    }

    // The placer fills these in (Editor).
    public void Configure(CoverPrefab[] coverPrefabs, Transform clutterRoot)
    {
        covers = coverPrefabs;
        clutter = clutterRoot;
    }
}
