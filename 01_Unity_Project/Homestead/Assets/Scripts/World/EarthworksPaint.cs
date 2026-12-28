using System.Collections.Generic;
using UnityEngine;

// Free Shovel digging (2026-12-27): dug ground shows the forest soil (Resources/Art/terrain_dug_soil, the soil Mike approved for dug earth), one more
// terrain layer on the play-time copy, painted over the field's own painting as bare as the ground is (Earthworks.SoilAtPoint: bare for 30 days outside
// Winter, then grassing back over 10), feathered between height points. It goes into SeasonalGround's base painting, so snow and leaves cover it and it
// is there again after the thaw. The field's own weights under each painted texel are kept, so grassing back gives them back exactly.
public class EarthworksPaint : MonoBehaviour
{
    public const string LayerPath = "Art/terrain_dug_soil";

    static TerrainLayer art;
    static TerrainLayer Art => art != null ? art : art = Resources.Load<TerrainLayer>(LayerPath);

    // Adds the soil layer to a terrain copy (RuntimeTerrain, after the creek banks and before the seasons): at weight 0, so nothing shows yet.
    public static void AddSoilLayer(TerrainData copy)
    {
        if (copy == null || Art == null)
            return;
        TerrainLayer[] layers = copy.terrainLayers;
        if (System.Array.IndexOf(layers, Art) >= 0)
            return;
        if (!EarthworksRules.CanAddSoilLayer(layers.Length))
        {
            Debug.LogWarning($"[EarthworksPaint] no room for the dug-soil layer beside {layers.Length} layers and the seasons' two: dug ground keeps the field's painting");
            return;
        }
        var all = new TerrainLayer[layers.Length + 1];
        layers.CopyTo(all, 0);
        all[layers.Length] = Art;
        copy.terrainLayers = all;
    }

    // The soil layer's index on a terrain, or -1.
    public static int SoilLayer(TerrainData data) => data == null || Art == null ? -1 : System.Array.IndexOf(data.terrainLayers, Art);

    Earthworks works;
    SeasonalGround seasonal;
    TerrainData paintedOn;
    readonly Dictionary<int, float[]> field = new Dictionary<int, float[]>(); // texel -> the field's own base weights under the soil
    bool pending, anyEver;
    Bounds pendingArea, everArea;

    void LateUpdate()
    {
        if (works == null && Earthworks.Instance != null)
        {
            works = Earthworks.Instance;
            works.GroundChanged += Queue;
            works.SoilAged += QueueAll;
            QueueChangedPoints(); // a load can have put its dig back before this was listening
        }
        if (pending)
            Paint();
    }

    void OnDestroy()
    {
        if (works == null)
            return;
        works.GroundChanged -= Queue;
        works.SoilAged -= QueueAll;
    }

    void Queue(Bounds area)
    {
        if (pending)
            pendingArea.Encapsulate(area);
        else
            pendingArea = area;
        pending = true;
        if (anyEver)
            everArea.Encapsulate(area);
        else
            everArea = area;
        anyEver = true;
    }

    // Grassing back: everything ever dug this session, so a point forgotten once grassed over is painted back too.
    void QueueAll()
    {
        if (anyEver)
            Queue(everArea);
    }

    void QueueChangedPoints()
    {
        Terrain t = Terrain.activeTerrain;
        if (works == null || t == null || t.terrainData == null || works.Resolution <= 1)
            return;
        float sx = t.terrainData.size.x / (works.Resolution - 1), sz = t.terrainData.size.z / (works.Resolution - 1);
        foreach ((int x, int z, float _) in works.ChangedPoints)
        {
            Vector3 at = t.transform.position + new Vector3(x * sx, 0f, z * sz);
            Queue(new Bounds(at, new Vector3(2f * sx, 1f, 2f * sz)));
        }
    }

    void Paint()
    {
        Terrain t = Terrain.activeTerrain;
        if (t == null || t.terrainData == null || works == null)
            return;
        TerrainData data = t.terrainData;
        if (data != paintedOn)
        {
            field.Clear();
            paintedOn = data;
            seasonal = FindFirstObjectByType<SeasonalGround>();
        }
        if (seasonal != null && seasonal.Data != data)
            seasonal = null;
        if (seasonal != null && !seasonal.Ready)
            return; // the seasons build their base painting first; paint after
        int soil = SoilLayer(data);
        pending = false;
        if (soil < 0)
            return;

        int res = data.alphamapResolution, hres = data.heightmapResolution;
        Vector3 corner = t.transform.position, size = data.size;
        int x0 = Mathf.Clamp(Mathf.FloorToInt((pendingArea.min.x - corner.x) / size.x * res) - 1, 0, res - 1);
        int x1 = Mathf.Clamp(Mathf.CeilToInt((pendingArea.max.x - corner.x) / size.x * res) + 1, 0, res - 1);
        int z0 = Mathf.Clamp(Mathf.FloorToInt((pendingArea.min.z - corner.z) / size.z * res) - 1, 0, res - 1);
        int z1 = Mathf.Clamp(Mathf.CeilToInt((pendingArea.max.z - corner.z) / size.z * res) + 1, 0, res - 1);
        int w = x1 - x0 + 1, h = z1 - z0 + 1;
        int layers = seasonal != null ? seasonal.BaseLayers : data.alphamapLayers;
        if (soil >= layers)
            return;
        float[,,] current = seasonal == null ? data.GetAlphamaps(x0, z0, w, h) : null;
        var patch = new float[h, w, layers];
        for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                int tx = x0 + i, tz = z0 + j, key = tz * res + tx;
                if (!field.TryGetValue(key, out float[] own))
                {
                    own = new float[layers];
                    for (int l = 0; l < layers; l++)
                        own[l] = seasonal != null ? seasonal.BaseWeight(tz, tx, l) : current[j, i, l];
                }
                // The texel's centre among the height points, and the soil there between the four round it.
                float fx = (tx + 0.5f) / res * (hres - 1), fz = (tz + 0.5f) / res * (hres - 1);
                int px = Mathf.Clamp(Mathf.FloorToInt(fx), 0, hres - 2), pz = Mathf.Clamp(Mathf.FloorToInt(fz), 0, hres - 2);
                float ax = fx - px, az = fz - pz;
                float bare = Mathf.Lerp(Mathf.Lerp(works.SoilAtPoint(px, pz), works.SoilAtPoint(px + 1, pz), ax),
                                        Mathf.Lerp(works.SoilAtPoint(px, pz + 1), works.SoilAtPoint(px + 1, pz + 1), ax), az);
                float[] weights;
                if (bare <= 0.001f)
                {
                    field.Remove(key);
                    weights = own;
                }
                else
                {
                    field[key] = own;
                    weights = EarthworksRules.BlendSoil(own, soil, bare);
                }
                for (int l = 0; l < layers; l++)
                    patch[j, i, l] = weights[l];
            }
        if (seasonal != null)
            seasonal.OverrideBase(x0, z0, patch);
        else
            data.SetAlphamaps(x0, z0, patch);
    }
}
