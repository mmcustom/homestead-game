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
    Mesh sheet;
    MeshCollider sheetCollider;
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

    void Update()
    {
        WaterSource property = WaterSource.Property;
        if (property != water)
        {
            water = null;
            sheet = null;
            shownRise = float.NaN;
            if (property != null && Split(property))
                water = property;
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
        sheet.Clear();
        sheet.vertices = local;
        sheet.triangles = triangles.ToArray();
        sheet.RecalculateNormals();
        sheet.RecalculateBounds();
        sheetCollider.sharedMesh = null;
        sheetCollider.sharedMesh = sheet;
    }

    // The spring pool stays on "Creek Water"; the creek strip's heights are read off it at each point of the creek's line, then it is dropped.
    bool Split(WaterSource source)
    {
        Transform creek = source.transform.Find("Creek Water");
        var filter = creek != null ? creek.GetComponent<MeshFilter>() : null;
        var renderer = creek != null ? creek.GetComponent<MeshRenderer>() : null;
        Mesh rest = filter != null ? filter.sharedMesh : null;
        if (rest == null || !rest.isReadable || renderer == null)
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
            return false;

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
            return false;
        for (int i = 0; i < path.Count; i++)
            toPond.Add(along - fromSpring[i]);

        // The spring pool keeps "Creek Water" (and the parent's collider); the sheet is new.
        var springMesh = new Mesh { name = "Spring water" };
        var map = new Dictionary<int, int>();
        var springVerts = new List<Vector3>();
        var springIdx = new int[springTris.Count];
        for (int i = 0; i < springTris.Count; i++)
        {
            if (!map.TryGetValue(springTris[i], out int v))
            {
                v = springVerts.Count;
                map[springTris[i]] = v;
                springVerts.Add(verts[springTris[i]]);
            }
            springIdx[i] = v;
        }
        springMesh.SetVertices(springVerts);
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

        var go = new GameObject("Creek Flood Water");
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
