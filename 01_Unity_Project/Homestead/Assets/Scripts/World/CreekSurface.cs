using System.Collections.Generic;
using UnityEngine;

// The creek rises and falls (2026-12-29, docs/superpowers/specs/2026-12-29-creek-rising-design.md; Mike: "run with it"). BassHoleSurface splits the
// property's water into the Bass Hole and "Creek Water" (the creek strip and the spring pool). This splits "Creek Water" once more: the spring pool
// stays as it is, and the creek strip is replaced by a sheet of flat cross-sections along the creek's line (CreekFlow) at today's surface height
// plus the rise from the stream stage (CreekRules), widening as it rises so a flood spreads over any ground lower than the water. The sheet is a
// child of the property water on the Water layer with a collider, so the parent's WaterSource answers for it (drink, fill, wading depth, and
// placement refused in water) as it did for the creek. Rebuilt when the rise moves 2 cm. Creates itself at startup.
public class CreekSurface : MonoBehaviour
{
    public static CreekSurface Instance { get; private set; }

    const string SpringZone = "Spring Hollow";
    const int Across = 9;
    const float CheckEvery = 1f;
    const float SkipNearSpring = 4f;            // PropertyTerrainBuilder.WaterMesh: the strip starts 4 m from the spring
    // The creek ends where the Bass Hole's own water begins: BassHoleSurface takes every triangle inside its zone and pins the join (review I1).
    static readonly Vector2 PondCentre = new Vector2(-185f, -150f);
    const float PondZoneFallback = 32f;

    WaterSource water;
    WaterSource tried;                  // the property water last split (or failed to split), so a failure isn't retried every frame
    WaterSource waitingFor;             // the property water being set up for, and since when
    float waitingSince;
    const float WaitForSplit = 5f;
    Mesh sheet, calmSheet, springMesh;  // made here, so destroyed here (loose ends, 2027-01-01: they leaked on every world reload)
    MeshCollider sheetCollider;
    GameObject sheetObject;
    readonly List<(float x, float z)> path = new List<(float x, float z)>();
    readonly List<float> halfs = new List<float>();
    readonly List<float> heights = new List<float>();
    readonly List<float> fromSpring = new List<float>();
    readonly List<float> toPond = new List<float>();
    float shownRise = float.NaN;
    float nextCheck;

    // The creek's rise as now shown (0 when calm), for the crossing danger.
    public float CurrentRise => float.IsNaN(shownRise) ? 0f : shownRise;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (Instance != null)
            return;
        var go = new GameObject("Creek Surface");
        go.hideFlags = HideFlags.DontSave;
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<CreekSurface>();
    }

    void OnDestroy() => Release();

    // Drops everything made for the last property water: the three meshes, and the sheet's object if it outlived its parent.
    void Release()
    {
        if (sheetObject != null) Destroy(sheetObject);
        if (sheet != null) Destroy(sheet);
        if (calmSheet != null) Destroy(calmSheet);
        if (springMesh != null) Destroy(springMesh);
        sheetObject = null; sheet = null; calmSheet = null; springMesh = null; sheetCollider = null;
        water = null;
        shownRise = float.NaN;
    }

    void Update()
    {
        WaterSource property = WaterSource.Property;
        if (property != tried)
        {
            if (property != waitingFor)
            {
                Release();
                waitingFor = property;
                waitingSince = Time.unscaledTime;
            }
            if (property == null)
                tried = null;
            else if (Split(property, out string why))
            {
                tried = property;
                water = property;
                calmSheet = new Mesh { name = "Creek water (calm, for the map)", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                Fill(calmSheet, 0f);
            }
            // BassHoleSurface makes "Creek Water" on its own first frame with the new water: wait for it a while before giving up.
            else if (property.transform.Find("Creek Water") != null || Time.unscaledTime - waitingSince > WaitForSplit)
            {
                tried = property;
                Debug.LogWarning($"[CreekSurface] The creek can't rise or flood this session: {why}. It stays at its calm level.");
            }
            nextCheck = 0f;
        }
        if (water == null || sheet == null || Time.unscaledTime < nextCheck)
            return;
        nextCheck = Time.unscaledTime + CheckEvery;

        StreamManager stream = StreamManager.Instance;
        float rise = stream != null ? CreekRules.Rise(stream.StageMm, stream.highWaterAtMm, stream.flashFloodAtMm) : 0f;
        if (!float.IsNaN(shownRise) && Mathf.Abs(rise - shownRise) < CreekRules.RebuildStep)
            return;
        Build(rise);
    }

    void Build(float rise)
    {
        shownRise = rise;
        Fill(sheet, rise);
        sheetCollider.sharedMesh = null;
        sheetCollider.sharedMesh = sheet;
    }

    // The map paints the creek at its calm width, whatever it is doing when the map is drawn (loose ends, 2027-01-01).
    public static Mesh MapMeshFor(MeshCollider part) =>
        Instance != null && Instance.sheetCollider != null && part == Instance.sheetCollider ? Instance.calmSheet : null;

    // True for the flood sheet's water that lies out over the banks, past where the calm creek reaches: floodwater, not the creek proper.
    public static bool IsFloodwater(Collider surface, Vector3 point)
    {
        CreekSurface s = Instance;
        if (s == null || s.sheetCollider == null || surface != s.sheetCollider || s.path.Count == 0)
            return false;
        int nearest = 0;
        float best = float.MaxValue;
        for (int i = 0; i < s.path.Count; i++)
        {
            float dx = s.path[i].x - point.x, dz = s.path[i].z - point.z, d = dx * dx + dz * dz;
            if (d < best) { best = d; nearest = i; }
        }
        return CreekRules.IsFloodwater(Mathf.Sqrt(best), s.halfs[nearest]);
    }

    void Fill(Mesh target, float rise)
    {
        var rises = new List<float>(path.Count);
        var reach = new List<(float plus, float minus)>(path.Count);
        Terrain terrain = Terrain.activeTerrain;
        for (int i = 0; i < path.Count; i++)
        {
            float r = CreekRules.RiseAt(fromSpring[i], toPond[i], rise);
            rises.Add(r);
            float calm = CreekRules.HalfWidth(halfs[i], 0f), flood = CreekRules.HalfWidth(halfs[i], r), level = heights[i] + r;
            if (terrain == null || flood <= calm)
            {
                reach.Add((flood, flood));
                continue;
            }
            var (sx, sz) = CreekRules.Side(path, i);
            float px = path[i].x, pz = path[i].z;
            float Ground(float d, float sign) => terrain.SampleHeight(new Vector3(px + sx * d * sign, 0f, pz + sz * d * sign)) + terrain.transform.position.y;
            reach.Add((CreekRules.Reach(d => Ground(d, 1f), level, calm, flood), CreekRules.Reach(d => Ground(d, -1f), level, calm, flood)));
        }
        var (vertices, triangles) = CreekRules.Sheet(path, halfs, heights, rises, Across, reach);
        Transform t = water.transform;
        var local = new Vector3[vertices.Count];
        for (int i = 0; i < local.Length; i++)
            local[i] = t.InverseTransformPoint(new Vector3(vertices[i].x, vertices[i].y, vertices[i].z));
        // The water shader's ripples ride the flow in UV1 (direction on the ground, speed): downstream, quicker as it rises (loose ends, 2027-01-01).
        var flows = CreekRules.Flow(path, fromSpring, rises, Across);
        var flow = new List<Vector4>(flows.Count);
        foreach (var f in flows)
        {
            Vector3 d = t.InverseTransformDirection(new Vector3(f.dx, 0f, f.dz));
            flow.Add(new Vector4(d.x, d.z, f.speed, 0f));
        }
        target.Clear();
        target.vertices = local;
        target.SetUVs(1, flow);
        target.triangles = triangles.ToArray();
        target.RecalculateNormals();
        target.RecalculateBounds();
    }

    // The spring pool stays on "Creek Water"; the creek strip's heights are read off it at each point of the creek's line, then it is dropped.
    bool Split(WaterSource source, out string why)
    {
        Transform creek = source.transform.Find("Creek Water");
        var filter = creek != null ? creek.GetComponent<MeshFilter>() : null;
        var renderer = creek != null ? creek.GetComponent<MeshRenderer>() : null;
        Mesh rest = filter != null ? filter.sharedMesh : null;
        why = creek == null ? "no \"Creek Water\" under the property water (BassHoleSurface hasn't split it)"
            : renderer == null ? "\"Creek Water\" has no renderer"
            : rest == null ? "\"Creek Water\" has no mesh"
            : !rest.isReadable ? "\"Creek Water\"'s mesh isn't readable"
            : null;
        if (why != null)
            return false;
        Vector2 spring = CreekFlow.PathPoint(0);
        Vector2 pondCentre = PondCentre;
        float pondRadius = PondZoneFallback;
        foreach (WaterSource.QualityZone z in source.Zones)
        {
            if (z.name == SpringZone) spring = new Vector2(z.center.x, z.center.z);
            if (z.name == BassHoleSurface.PondZone) { pondCentre = new Vector2(z.center.x, z.center.z); pondRadius = z.radius; }
        }

        Transform t = source.transform;
        Vector3[] verts = rest.vertices;
        int[] tris = rest.triangles;
        var springTris = new List<int>();
        var creekPoints = new List<Vector3>();
        for (int i = 0; i < tris.Length; i += 3)
        {
            Vector3 c = t.TransformPoint((verts[tris[i]] + verts[tris[i + 1]] + verts[tris[i + 2]]) / 3f);
            if (CreekRules.IsSpringPool(Vector2.Distance(new Vector2(c.x, c.z), spring))) // the disc only (review I2: the strip below it is creek)
            {
                springTris.Add(tris[i]); springTris.Add(tris[i + 1]); springTris.Add(tris[i + 2]);
            }
            else
                for (int k = 0; k < 3; k++)
                    creekPoints.Add(t.TransformPoint(verts[tris[i + k]]));
        }
        if (creekPoints.Count == 0)
        {
            why = "\"Creek Water\" holds only the spring pool, no creek strip";
            return false;
        }

        // The creek's line, as the builder drew its strip: from 4 m below the spring to the Bass Hole's zone edge.
        path.Clear(); halfs.Clear(); heights.Clear(); fromSpring.Clear(); toPond.Clear();
        float along = 0f;
        Vector2 previous = Vector2.zero;
        for (int s = 0; s < CreekFlow.SampleCount; s++)
        {
            Vector2 p = CreekFlow.PathPoint(s);
            if (Vector2.Distance(p, spring) < SkipNearSpring)
                continue;
            if (Vector2.Distance(p, pondCentre) < pondRadius)
                break;
            if (path.Count > 0)
                along += Vector2.Distance(p, previous);
            previous = p;
            path.Add((p.x, p.y));
            halfs.Add(CreekFlow.HalfWidthOfSegment(Mathf.Min(s, CreekFlow.SampleCount - 2)));
            heights.Add(NearestHeight(creekPoints, p));
            fromSpring.Add(along);
        }
        if (path.Count < 2)
        {
            why = $"the creek's line has {path.Count} point(s) between the spring and the Bass Hole";
            return false;
        }
        for (int i = 0; i < path.Count; i++)
            toPond.Add(along - fromSpring[i]);

        // The spring pool keeps "Creek Water" (and the parent's collider); the sheet is new.
        springMesh = new Mesh { name = "Spring water" };
        var map = new Dictionary<int, int>();
        var springVerts = new List<Vector3>();
        // The spring's outflow for the ripples (UV1) goes with it; it was dropped before (loose ends, 2027-01-01).
        var sourceFlow = new List<Vector4>();
        rest.GetUVs(1, sourceFlow);
        bool hasFlow = sourceFlow.Count == verts.Length;
        var springFlow = new List<Vector4>();
        var springIdx = new int[springTris.Count];
        for (int i = 0; i < springTris.Count; i++)
        {
            if (!map.TryGetValue(springTris[i], out int v))
            {
                v = springVerts.Count;
                map[springTris[i]] = v;
                springVerts.Add(verts[springTris[i]]);
                if (hasFlow) springFlow.Add(sourceFlow[springTris[i]]);
            }
            springIdx[i] = v;
        }
        springMesh.SetVertices(springVerts);
        if (hasFlow) springMesh.SetUVs(1, springFlow);
        springMesh.triangles = springIdx;
        springMesh.RecalculateNormals();
        springMesh.RecalculateBounds();
        filter.sharedMesh = springMesh;
        var parentCollider = source.GetComponent<MeshCollider>();
        if (parentCollider != null)
        {
            parentCollider.sharedMesh = null;
            parentCollider.sharedMesh = springMesh;
        }

        var go = sheetObject = new GameObject("Creek Flood Water");
        go.transform.SetParent(source.transform, false);
        go.layer = source.gameObject.layer;
        sheet = new Mesh { name = "Creek water", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        go.AddComponent<MeshFilter>().sharedMesh = sheet;
        go.AddComponent<MeshRenderer>().sharedMaterial = renderer.sharedMaterial;
        sheetCollider = go.AddComponent<MeshCollider>();
        return true;
    }

    static float NearestHeight(List<Vector3> points, Vector2 at)
    {
        float best = float.MaxValue, y = 0f;
        foreach (Vector3 p in points)
        {
            float d = (p.x - at.x) * (p.x - at.x) + (p.z - at.y) * (p.z - at.y);
            if (d < best) { best = d; y = p.y; }
        }
        return y;
    }
}
