using System;
using UnityEngine;

[Serializable]
public struct GroundSnowSaveData
{
    public float amount;
}

// Seasonal ground cover painted onto the terrain (Weather_System.md and Season_System.md: Visual Feedback).
//
// Snow builds while it snows below freezing, lingers while it stays below freezing, and melts once it warms up —
// including a mid-Winter thaw. Less settles under tree canopy and none under a roof, the same cover the falling
// snow respects (OverheadCover). The amount is saved, since it depends on weather history.
//
// Leaf litter follows the calendar: it builds under the trees as their leaves drop over the second half of Fall,
// stays through Winter (under any snow), and breaks down over early Spring. Derived from the date, so not saved.
//
// Presentation only: no gameplay effect reads either. Painted as extra layers on RuntimeTerrain's copy of the
// terrain data, so the asset is never modified, and repainted over several frames to avoid a hitch. Footsteps keep
// the surface underneath (GroundSurface ignores these layers).
public class SeasonalGround : MonoBehaviour, ISaveable
{
    [Header("Snow")]
    [Tooltip("Share of full cover gained per in-game hour of snowfall below freezing.")]
    [SerializeField, Min(0f)] float buildPerHour = 0.15f;
    [Tooltip("Share lost per in-game hour just above freezing.")]
    [SerializeField, Min(0f)] float meltPerHour = 0.02f;
    [Tooltip("Extra share lost per in-game hour for each °C above freezing.")]
    [SerializeField, Min(0f)] float meltPerHourPerDegreeC = 0.01f;
    [Tooltip("How much a full tree canopy keeps off the ground, 0–1.")]
    [SerializeField, Range(0f, 1f)] float canopyShelter = 0.7f;
    [SerializeField, Min(0.1f)] float snowTileSize = 3f;

    [Header("Leaf litter")]
    [Tooltip("Season progress through Fall over which litter builds (matches SeasonalTrees' leaf drop).")]
    [SerializeField] Vector2 litterBuildsInFall = new Vector2(0.45f, 1f);
    [Tooltip("Season progress through Spring over which litter breaks down.")]
    [SerializeField] Vector2 litterFadesInSpring = new Vector2(0f, 0.5f);
    [SerializeField, Min(0.1f)] float litterTileSize = 2.5f;

    [Header("Creek banks")]
    [Tooltip("Share of the snow a full Wet Clay or Creek Sand cell keeps, 0-1: the damp banks stay mostly bare so the dig spots can be seen all year.")]
    [SerializeField, Range(0f, 1f)] float bankSnowShare = 0.25f;
    [Tooltip("Share of the leaf litter a full Wet Clay or Creek Sand cell keeps, 0-1.")]
    [SerializeField, Range(0f, 1f)] float bankLitterShare = 0.25f;

    [Tooltip("Repaint once either amount has changed by this much.")]
    [SerializeField, Range(0.005f, 0.2f)] float repaintStep = 0.02f;

    const int RowsPerFrame = 32; // ~5ms of repainting per frame
    const int CoverResolution = 256;

    Terrain terrain;
    TerrainData data;
    float[,,] baseAlphas; // the terrain's own painting
    float[] snowMask;     // 0–1 per cover cell: how much snow can settle there
    float[] canopyMask;   // 0–1 per cover cell: how much of it sits under tree crowns
    float[,,] slice;
    TerrainLayer litterLayerAsset, snowLayerAsset;
    int res, baseLayers, litterLayer, snowLayer;
    int bankClayLayer = -1, bankSandLayer = -1; // CreekBanks' layers in the terrain's own painting, or -1 when the terrain has none

    float amount, litter;
    float paintedSnow = -1f, paintedLitter = -1f;
    int paintRow = -1;
    float paintSnow, paintLitter;
    float lastHours = -1f;
    bool restored;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    float holdUntilHours = -1f; // testing only: until this game hour the weather neither builds nor melts the snow
#endif

    public float Amount => amount;
    public float Litter => litter;

    void OnEnable()
    {
        if (SaveManager.Instance != null)
            SaveManager.Instance.Register(this);
    }

    void OnDisable()
    {
        if (SaveManager.Instance != null)
            SaveManager.Instance.Unregister(this);
    }

    void Start()
    {
        terrain = Terrain.activeTerrain;
        if (terrain == null || terrain.terrainData == null)
        {
            enabled = false;
            return;
        }

        data = RuntimeTerrain.Data(terrain);
        res = data.alphamapResolution;
        baseLayers = data.alphamapLayers;
        baseAlphas = data.GetAlphamaps(0, 0, res, res);

        TerrainLayer[] layers = data.terrainLayers;
        for (int i = 0; i < layers.Length && i < baseLayers; i++)
        {
            if (layers[i] == null)
                continue;
            if (layers[i].name == CreekBankRules.ClayLayerName)
                bankClayLayer = i;
            else if (layers[i].name == CreekBankRules.SandLayerName)
                bankSandLayer = i;
        }

        var withSeasonal = new TerrainLayer[layers.Length + GroundCoverRules.SeasonalLayers];
        layers.CopyTo(withSeasonal, 0);
        litterLayer = layers.Length;
        snowLayer = layers.Length + 1;
        withSeasonal[litterLayer] = litterLayerAsset = MakeLayer("Leaf Litter (runtime)", GroundLayerArt.LeafLitter, LitterColor, litterTileSize, 0.1f);
        withSeasonal[snowLayer] = snowLayerAsset = MakeLayer("Snow (runtime)", GroundLayerArt.Snow, SnowColor, snowTileSize, 0.35f);
        data.terrainLayers = withSeasonal;
        slice = new float[RowsPerFrame, res, snowLayer + 1];

        BuildMasks();
        if (!restored)
            amount = 0f;
        litter = LitterForDate();
        Repaint(immediate: true);
    }

    void OnDestroy()
    {
        foreach (TerrainLayer layer in new[] { litterLayerAsset, snowLayerAsset })
        {
            if (layer == null)
                continue;
            if (!GroundLayerArt.IsArt(layer.diffuseTexture))
                Destroy(layer.diffuseTexture);
            Destroy(layer);
        }
    }

    void Update()
    {
        if (data == null)
            return;

        TimeManager time = TimeManager.Instance;
        WeatherManager weather = WeatherManager.Instance;
        if (time != null && weather != null)
        {
            float hours = time.TotalDays * 24f + time.HourOfDay;
            float elapsed = lastHours < 0f ? 0f : Mathf.Max(0f, hours - lastHours);
            lastHours = hours;

            bool held = false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            held = hours < holdUntilHours;
#endif
            float temperature = weather.TemperatureC;
            if (held)
            {
                // a held amount is left exactly as set: no melting, no building
            }
            else if (temperature > 0f)
                amount -= (meltPerHour + meltPerHourPerDegreeC * temperature) * elapsed;
            else if (weather.IsSnowing)
                amount += buildPerHour * elapsed;
            amount = Mathf.Clamp01(amount);
        }
        litter = LitterForDate();

        if (paintRow < 0 && (Changed(amount, paintedSnow) || Changed(litter, paintedLitter)))
            Repaint(immediate: false);

        if (paintRow >= 0)
            PaintRows();
    }

    bool Changed(float now, float painted) =>
        Mathf.Abs(now - painted) >= repaintStep || (now == 0f && painted > 0f) || (now == 1f && painted < 1f);

    float LitterForDate()
    {
        TimeManager time = TimeManager.Instance;
        if (time == null)
            return 0f;
        float progress = time.SeasonProgress;
        switch (time.CurrentSeason)
        {
            case Season.Fall: return Smooth(litterBuildsInFall.x, litterBuildsInFall.y, progress);
            case Season.Winter: return 1f;
            case Season.Spring: return 1f - Smooth(litterFadesInSpring.x, litterFadesInSpring.y, progress);
            default: return 0f;
        }
    }

    static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));

    void Repaint(bool immediate)
    {
        paintSnow = amount;
        paintLitter = litter;
        paintRow = 0;
        if (immediate)
        {
            while (paintRow >= 0)
                PaintRows();
        }
    }

    // One texel of the painting: snow over litter over the terrain's own painting (the creek banks included, which keep only a share of both:
    // GroundCoverRules.Cover), written into `into` at (iz, ix); the weights always sum to 1.
    void Compose(int row, int x, float[,,] into, int iz, int ix)
    {
        int cell = row * CoverResolution / res * CoverResolution + x * CoverResolution / res;
        float bank = 0f;
        if (bankClayLayer >= 0)
            bank += baseAlphas[row, x, bankClayLayer];
        if (bankSandLayer >= 0)
            bank += baseAlphas[row, x, bankSandLayer];
        GroundCoverRules.Cover(paintSnow * snowMask[cell], paintLitter * canopyMask[cell], Mathf.Clamp01(bank), bankSnowShare, bankLitterShare,
                               out float keep, out float litterWeight, out float snowWeight);
        for (int layer = 0; layer < baseLayers; layer++)
            into[iz, ix, layer] = baseAlphas[row, x, layer] * keep;
        into[iz, ix, litterLayer] = litterWeight;
        into[iz, ix, snowLayer] = snowWeight;
    }

    // Free Shovel digging (2026-12-27): the dug soil (EarthworksPaint) is part of the terrain's own painting, so it is written into the base every
    // repaint starts from: snow and leaves lie over it as over any ground, and it is still there when they go. The patch holds the base layers'
    // weights from (x0, z0); its texels are repainted at once.
    public bool Ready => baseAlphas != null && snowMask != null;
    public TerrainData Data => data;
    public int BaseLayers => baseLayers;
    public float BaseWeight(int row, int x, int layer) => baseAlphas[row, x, layer];

    public void OverrideBase(int x0, int z0, float[,,] patch)
    {
        if (!Ready)
            return;
        int h = patch.GetLength(0), w = patch.GetLength(1), layers = Mathf.Min(patch.GetLength(2), baseLayers);
        var painted = new float[h, w, snowLayer + 1];
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                int row = z0 + j, x = x0 + i;
                for (int layer = 0; layer < layers; layer++)
                    baseAlphas[row, x, layer] = patch[j, i, layer];
                Compose(row, x, painted, j, i);
            }
        data.SetAlphamaps(x0, z0, painted);
    }

    void PaintRows()
    {
        int rows = Mathf.Min(RowsPerFrame, res - paintRow);
        for (int z = 0; z < rows; z++)
        {
            int row = paintRow + z;
            for (int x = 0; x < res; x++)
                Compose(row, x, slice, z, x);
        }

        if (rows == RowsPerFrame)
        {
            data.SetAlphamaps(0, paintRow, slice);
        }
        else
        {
            var last = new float[rows, res, snowLayer + 1];
            Array.Copy(slice, last, last.Length);
            data.SetAlphamaps(0, paintRow, last);
        }

        paintRow += rows;
        if (paintRow >= res)
        {
            paintRow = -1;
            paintedSnow = paintSnow;
            paintedLitter = paintLitter;
        }
    }

    // Where snow can settle (open ground fully, under canopy partly, under a roof not at all) and where leaves fall.
    void BuildMasks()
    {
        snowMask = new float[CoverResolution * CoverResolution];
        canopyMask = new float[CoverResolution * CoverResolution];
        Vector3 origin = terrain.transform.position;
        Vector3 size = data.size;
        for (int z = 0; z < CoverResolution; z++)
        for (int x = 0; x < CoverResolution; x++)
        {
            var point = new Vector3(origin.x + (x + 0.5f) / CoverResolution * size.x, 0f,
                                    origin.z + (z + 0.5f) / CoverResolution * size.z);
            point.y = terrain.SampleHeight(point) + origin.y + 0.5f;
            float canopy = OverheadCover.CanopyFraction(point);
            int cell = z * CoverResolution + x;
            canopyMask[cell] = canopy;
            snowMask[cell] = OverheadCover.Roofed(point) ? 0f : 1f - canopyShelter * canopy;
        }
    }

    static Color SnowColor(System.Random random)
    {
        float shade = 0.86f + 0.1f * (float)random.NextDouble();
        return new Color(shade, shade + 0.01f, shade + 0.04f);
    }

    // Brown leaves with scattered orange and yellow.
    static Color LitterColor(System.Random random)
    {
        float pick = (float)random.NextDouble();
        Color color = pick < 0.6f ? new Color(0.33f, 0.2f, 0.1f)
                    : pick < 0.85f ? new Color(0.5f, 0.26f, 0.08f)
                    : new Color(0.56f, 0.42f, 0.12f);
        return color * (0.75f + 0.35f * (float)random.NextDouble());
    }

    // The layer's art when there is some (GroundLayerArt), otherwise a small generated texture of the paint's colours.
    static TerrainLayer MakeLayer(string layerName, string artId, Func<System.Random, Color> paint, float tileSize, float smoothness)
    {
        var layer = new TerrainLayer { name = layerName, tileSize = new Vector2(tileSize, tileSize), smoothness = smoothness };
        if (GroundLayerArt.Apply(layer, artId))
            return layer;

        const int Size = 128;
        var texture = new Texture2D(Size, Size, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat };
        var random = new System.Random(1851);
        var pixels = new Color[Size * Size];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = paint(random);
        texture.SetPixels(pixels);
        texture.Apply(true);

        layer.diffuseTexture = texture;
        return layer;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // Testing only (TimeDebugControls, Ctrl+Home): sets the snow amount now and holds it there for hold game hours, so the weather does not melt it (or add to it) while it is looked at.
    // The ground repaints through the normal path (Update sees the change and repaints over about 32 frames). The held amount is saved like any other; the hold itself is not.
    public void DebugSetSnow(float value, float holdGameHours)
    {
        amount = Mathf.Clamp01(value);
        TimeManager time = TimeManager.Instance;
        holdUntilHours = time != null ? time.TotalDays * 24f + time.HourOfDay + Mathf.Max(0f, holdGameHours) : -1f;
    }
#endif

    string ISaveable.SaveFile => "world";
    string ISaveable.SaveKey => "groundSnow";
    object ISaveable.CaptureState() => new GroundSnowSaveData { amount = amount };

    void ISaveable.RestoreState(string json)
    {
        amount = Mathf.Clamp01(JsonUtility.FromJson<GroundSnowSaveData>(json).amount);
        restored = true;
        if (data != null)
            Repaint(immediate: true);
    }
}
