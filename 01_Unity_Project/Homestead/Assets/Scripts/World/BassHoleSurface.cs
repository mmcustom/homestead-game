using System.Collections.Generic;
using UnityEngine;

// The Bass Hole rises and falls (2026-12-29, docs/superpowers/specs/2026-12-29-dug-ponds-design.md; Mike: "ok, sounds good"). The property's water is
// one static mesh (spring, creek and pond), so at play time its triangles are split in two: the Bass Hole's (centroid inside its "Bass Hole pond"
// zone) and the rest. Each becomes a child of the water object with the same material, on the Water layer, so the parent's WaterSource still answers
// for both; the parent's own renderer is switched off and its collider takes the rest. The Bass Hole's vertices then follow its PondManager level
// (BassHoleRules): none of it moves where it meets the creek, and a rise never lifts its shore edge off the bank. The creek stays put this round.
// Creates itself at startup; splits again whenever the world (and so the water object) is new.
public class BassHoleSurface : MonoBehaviour
{
    public const string PondZone = "Bass Hole pond";
    const float CheckEvery = 2f;
    const float MoveStep = 0.01f;

    static BassHoleSurface instance;

    WaterSource water;          // the property's water this split belongs to
    Mesh pondMesh, restMesh;
    MeshCollider pondCollider;
    Vector3[] baseVertices;     // the pond part's vertices as built
    float[] toJoin, toShore;    // each vertex's distance to the creek join and to the shore edge
    float shownOffset = float.NaN;
    float nextCheck;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (instance != null)
            return;
        var go = new GameObject("Bass Hole Surface");
        go.hideFlags = HideFlags.DontSave;
        DontDestroyOnLoad(go);
        instance = go.AddComponent<BassHoleSurface>();
    }

    WaterSource tried;          // the property water last split (or failed to split), so a failure isn't retried every frame

    void OnDestroy() => Release();

    // The two meshes are made here, so destroyed here (loose ends, 2027-01-01: they leaked on every world reload).
    void Release()
    {
        if (pondMesh != null) Destroy(pondMesh);
        if (restMesh != null) Destroy(restMesh);
        pondMesh = null; restMesh = null; pondCollider = null;
        water = null;
        shownOffset = float.NaN;
    }

    void Update()
    {
        WaterSource property = WaterSource.Property;
        if (property != tried)
        {
            Release();
            tried = property;
            if (property != null)
            {
                if (Split(property))
                    water = property;
                else
                    Debug.LogWarning("[BassHoleSurface] The Bass Hole can't rise or fall this session: the property water has no readable collider mesh, renderer or \"Bass Hole pond\" zone.");
            }
        }
        if (water == null || pondMesh == null || Time.unscaledTime < nextCheck)
            return;
        nextCheck = Time.unscaledTime + CheckEvery;
        PondManager pm = PondManager.Instance;
        if (pm == null)
            return;
        float offset = BassHoleRules.Offset(pm.LevelOf(PondZone), pm.IsOverflowing(PondZone));
        if (!float.IsNaN(shownOffset) && Mathf.Abs(offset - shownOffset) < MoveStep)
            return;
        Apply(offset);
    }

    // The pond's vertices at an offset from today's height (metres; down is negative).
    public void Apply(float offset)
    {
        shownOffset = offset;
        var moved = new Vector3[baseVertices.Length];
        bool rising = offset > 0f;
        for (int i = 0; i < moved.Length; i++)
        {
            moved[i] = baseVertices[i];
            moved[i].y += offset * BassHoleRules.Weight(toJoin[i], toShore[i], rising);
        }
        pondMesh.vertices = moved;
        pondMesh.RecalculateBounds();
        pondCollider.sharedMesh = null;
        pondCollider.sharedMesh = pondMesh;
    }

    bool Split(WaterSource source)
    {
        var parentCollider = source.GetComponent<MeshCollider>();
        var parentRenderer = source.GetComponent<MeshRenderer>();
        // The collider keeps the original mesh: the renderer's may be static-batched into a combined mesh.
        Mesh original = parentCollider != null ? parentCollider.sharedMesh : null;
        if (original == null || !original.isReadable || parentRenderer == null)
            return false;
        WaterSource.QualityZone zone = default;
        bool found = false;
        foreach (WaterSource.QualityZone z in source.Zones)
            if (z.name == PondZone) { zone = z; found = true; }
        if (!found)
            return false;

        Transform t = source.transform;
        Vector3[] verts = original.vertices;
        int[] tris = original.triangles;
        var pondTris = new List<int>();
        var restTris = new List<int>();
        var centre = new Vector2(zone.center.x, zone.center.z);
        for (int i = 0; i < tris.Length; i += 3)
        {
            Vector3 c = t.TransformPoint((verts[tris[i]] + verts[tris[i + 1]] + verts[tris[i + 2]]) / 3f);
            List<int> into = Vector2.Distance(new Vector2(c.x, c.z), centre) <= zone.radius ? pondTris : restTris;
            into.Add(tris[i]); into.Add(tris[i + 1]); into.Add(tris[i + 2]);
        }
        if (pondTris.Count == 0)
            return false;

        var flow = new List<Vector4>();
        original.GetUVs(1, flow);
        pondMesh = Part(verts, flow, pondTris, "Bass Hole water", out Vector3[] pondVerts);
        restMesh = Part(verts, flow, restTris, "Creek and spring water", out Vector3[] restVerts);
        baseVertices = pondVerts;
        Distances(pondMesh, pondVerts, restVerts);

        Child(source, "Bass Hole Water", pondMesh, parentRenderer.sharedMaterial, true);
        Child(source, "Creek Water", restMesh, parentRenderer.sharedMaterial, false);
        pondCollider = source.transform.Find("Bass Hole Water").GetComponent<MeshCollider>();
        parentRenderer.enabled = false;
        parentCollider.sharedMesh = restMesh;
        return true;
    }

    // A mesh of some of the original's triangles, with only the vertices they use.
    // The flow in UV1 (the water shader's ripples) goes with each vertex (loose ends, 2027-01-01: it was dropped, so the split water sat still).
    static Mesh Part(Vector3[] verts, List<Vector4> flow, List<int> tris, string name, out Vector3[] used)
    {
        bool hasFlow = flow != null && flow.Count == verts.Length;
        var map = new Dictionary<int, int>();
        var list = new List<Vector3>();
        var partFlow = new List<Vector4>();
        var remapped = new int[tris.Count];
        for (int i = 0; i < tris.Count; i++)
        {
            if (!map.TryGetValue(tris[i], out int v))
            {
                v = list.Count;
                map[tris[i]] = v;
                list.Add(verts[tris[i]]);
                if (hasFlow) partFlow.Add(flow[tris[i]]);
            }
            remapped[i] = v;
        }
        used = list.ToArray();
        var mesh = new Mesh { name = name };
        if (used.Length > 65535)
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = used;
        if (hasFlow) mesh.SetUVs(1, partFlow);
        mesh.triangles = remapped;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // Join vertices sit where the pond part meets the rest (the same position in both); shore vertices are the pond part's other edge vertices.
    void Distances(Mesh pond, Vector3[] pondVerts, Vector3[] restVerts)
    {
        var restAt = new HashSet<Vector3Int>();
        foreach (Vector3 v in restVerts)
            restAt.Add(Key(v));
        var edgeUse = new Dictionary<(int, int), int>();
        int[] tris = pond.triangles;
        for (int i = 0; i < tris.Length; i += 3)
            for (int k = 0; k < 3; k++)
            {
                int a = tris[i + k], b = tris[i + (k + 1) % 3];
                var e = a < b ? (a, b) : (b, a);
                edgeUse[e] = edgeUse.TryGetValue(e, out int n) ? n + 1 : 1;
            }
        var join = new List<Vector3>();
        var shore = new List<Vector3>();
        var edgeVerts = new HashSet<int>();
        foreach (var e in edgeUse)
            if (e.Value == 1) { edgeVerts.Add(e.Key.Item1); edgeVerts.Add(e.Key.Item2); }
        foreach (int v in edgeVerts)
        {
            if (restAt.Contains(Key(pondVerts[v])))
                join.Add(pondVerts[v]);
            else
                shore.Add(pondVerts[v]);
        }
        toJoin = new float[pondVerts.Length];
        toShore = new float[pondVerts.Length];
        for (int i = 0; i < pondVerts.Length; i++)
        {
            toJoin[i] = Nearest(pondVerts[i], join);
            toShore[i] = Nearest(pondVerts[i], shore);
        }
    }

    static float Nearest(Vector3 p, List<Vector3> points)
    {
        if (points.Count == 0)
            return float.MaxValue;
        float best = float.MaxValue;
        foreach (Vector3 q in points)
            best = Mathf.Min(best, Vector2.Distance(new Vector2(p.x, p.z), new Vector2(q.x, q.z)));
        return best;
    }

    static Vector3Int Key(Vector3 v) => new Vector3Int(Mathf.RoundToInt(v.x * 100f), Mathf.RoundToInt(v.y * 100f), Mathf.RoundToInt(v.z * 100f));

    static void Child(WaterSource parent, string name, Mesh mesh, Material material, bool collider)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.layer = parent.gameObject.layer;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        if (collider)
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
    }
}
