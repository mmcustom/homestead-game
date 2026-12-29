using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Laying out a trench (2026-12-27, docs/superpowers/specs/2026-12-27-free-digging-and-trenches-design.md), from the Build tab's Trench (cable) or
// Trench (pipe): click the start, each bend and the end; the staked line so far and the next leg to the aim show on the ground, green while it may be
// laid and red with the reason why not (Earthworks.TrenchLayoutProblem). E, or a click on the last point, finishes; Esc or a right click cancels and
// nothing is laid. While it is on, PlacementMode.Active is true, so the click, E and Esc do nothing else (no swing, no pause).
public class TrenchLayout : MonoBehaviour
{
    const float Reach = 6f;          // a point is set within this of the homesteader
    const float AimRange = 40f;
    const float FinishMetres = 0.6f; // a click this near the last point finishes there
    const float Lift = 0.06f;        // the line drawn just above the ground
    public const string Keys = "Left click: add a point    E or click the last point: finish    Esc / Right click: cancel";

    static TrenchLayout instance;

    // True while laying out, and for a frame after, so the key that ended it does nothing else.
    public static bool Active => instance != null && (instance.laying || Time.frameCount <= instance.endedFrame + 1);

    bool laying;
    int beganFrame = -10, endedFrame = -10;
    TrenchRules.Kind kind;
    readonly List<(float x, float z)> points = new List<(float x, float z)>();
    PlayerController player;
    LineRenderer line;
    Material good, bad;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    static TrenchLayout Ensure()
    {
        if (instance != null)
            return instance;
        var go = new GameObject("Trench Layout") { hideFlags = HideFlags.DontSave };
        DontDestroyOnLoad(go);
        instance = go.AddComponent<TrenchLayout>();
        return instance;
    }

    public static void Begin(TrenchRules.Kind trenchKind)
    {
        TrenchLayout t = Ensure();
        t.kind = trenchKind;
        t.points.Clear();
        t.laying = true;
        t.beganFrame = Time.frameCount;
        t.player = FindFirstObjectByType<PlayerController>();
        t.MakeLine();
    }

    public static void Cancel()
    {
        if (instance != null && instance.laying)
            instance.End(null);
    }

    string Label => kind == TrenchRules.Kind.Pipe ? "pipe, 1.0 m deep" : "cable, 0.6 m deep";

    void MakeLine()
    {
        if (line == null)
        {
            line = gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.widthMultiplier = TrenchRules.Width;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            good = Tint(new Color(0.35f, 0.95f, 0.35f, 1f));
            bad = Tint(new Color(0.95f, 0.3f, 0.25f, 1f));
        }
        line.positionCount = 0;
        line.enabled = true;
    }

    static Material Tint(Color color)
    {
        Shader unlit = Shader.Find("HDRP/Unlit") ?? Shader.Find("Unlit/Color");
        var m = new Material(unlit) { hideFlags = HideFlags.DontSave };
        if (m.HasProperty("_UnlitColor"))
            m.SetColor("_UnlitColor", color);
        m.color = color;
        return m;
    }

    void End(string message)
    {
        laying = false;
        endedFrame = Time.frameCount;
        points.Clear();
        if (line != null)
            line.enabled = false;
        if (message != null)
            ToolStatus.Flash(message, 3.5f);
    }

    bool StillLaying()
    {
        GameManager game = GameManager.Instance;
        if (game != null && game.State != GameState.Playing)
            return false;
        if (player == null || Earthworks.Instance == null)
            return false;
        SurvivalManager survival = SurvivalManager.Instance;
        if (survival != null && survival.IsCollapsed)
            return false;
        SleepManager sleep = SleepManager.Instance;
        return sleep == null || !sleep.IsSleeping;
    }

    // After the player's own Update, so the line follows this frame's aim.
    void LateUpdate()
    {
        if (!laying)
            return;
        if (!StillLaying())
        {
            End(null);
            return;
        }
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool settled = Time.frameCount > beganFrame + 1; // the click on Lay Out doesn't also set the first point
        if (settled && ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || (mouse != null && mouse.rightButton.wasPressedThisFrame)))
        {
            End("Trench layout cancelled - nothing was laid out.");
            return;
        }

        bool haveAim = Aim(out Vector3 at);
        bool tooFar = haveAim && Flat(player.transform.position, at) > Reach;
        var withAim = new List<(float x, float z)>(points);
        if (haveAim)
            withAim.Add((at.x, at.z));
        string problem = !haveAim ? "aim at the ground"
                       : tooFar ? "too far"
                       : withAim.Count >= 2 ? Earthworks.Instance.TrenchLayoutProblem(kind, withAim)
                       : EarthworksBlockers.TrenchProblemAt(at);
        if (problem == TrenchRules.NeedsEnds)
            problem = null;
        Draw(withAim, problem == null);

        int bends = Mathf.Max(0, withAim.Count - 2);
        string head = problem != null ? $"Trench ({Label}) - {problem}" : $"Trench ({Label}): {TrenchRules.Length(withAim):0.0} m, {bends} bend{(bends == 1 ? "" : "s")}";
        ToolStatus.Report(head + "\n" + Keys, -1f, true, true);

        if (!settled)
            return;
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
            Finish();
        else if (mouse != null && mouse.leftButton.wasPressedThisFrame && haveAim)
        {
            if (points.Count >= 2 && Flat(new Vector3(points[points.Count - 1].x, 0f, points[points.Count - 1].z), at) <= FinishMetres)
                Finish();
            else if (problem != null)
                ToolStatus.Flash(problem, 2.5f);
            else
                points.Add((at.x, at.z));
        }
    }

    void Finish()
    {
        string problem = points.Count < 2 ? TrenchRules.NeedsEnds : Earthworks.Instance.TrenchLayoutProblem(kind, points);
        if (problem != null)
        {
            ToolStatus.Flash(problem, 2.5f);
            return;
        }
        Earthworks.Instance.AddTrench(kind, new List<(float x, float z)>(points));
        End($"Trench staked out ({TrenchRules.Length(points):0} m) - dig it a metre at a time: Shovel, hold click on the line.");
    }

    static float Flat(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // A hit this near the terrain's surface is the ground (Mike, 2026-12-28: "i can't get a green ghost at all"): dug ground, ground cuts and grass
    // count, a wall or a fence doesn't.
    public const float GroundTolerance = 0.2f;

    public static bool IsGroundHit(float hitY, float terrainY) => Mathf.Abs(hitY - terrainY) <= GroundTolerance;

    // The ground under the crosshair: the nearest hit, looking through the homesteader (and what they hold), that is terrain or at its surface.
    bool Aim(out Vector3 at)
    {
        at = Vector3.zero;
        Camera cam = Camera.main;
        if (cam == null)
            return false;
        var ray = new Ray(cam.transform.position, cam.transform.forward);
        RaycastHit[] hits = Physics.RaycastAll(ray, AimRange, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        Terrain t = Terrain.activeTerrain;
        foreach (RaycastHit hit in hits)
        {
            if (player != null && hit.collider.transform.IsChildOf(player.transform))
                continue;
            float ground = t != null ? t.SampleHeight(hit.point) + t.transform.position.y : hit.point.y;
            if (!(hit.collider is TerrainCollider) && !IsGroundHit(hit.point.y, ground))
                return false;   // something standing in the way
            at = hit.point;
            return true;
        }
        return false;
    }

    // The line along the ground, a point every half metre so it follows the slope.
    void Draw(List<(float x, float z)> along, bool ok)
    {
        if (line == null)
            return;
        Terrain t = Terrain.activeTerrain;
        var drawn = new List<Vector3>();
        for (int i = 0; i < along.Count; i++)
        {
            if (i == 0)
            {
                drawn.Add(OnGround(t, along[0].x, along[0].z));
                continue;
            }
            (float x, float z) a = along[i - 1], b = along[i];
            float length = Mathf.Sqrt((b.x - a.x) * (b.x - a.x) + (b.z - a.z) * (b.z - a.z));
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / 0.5f));
            for (int k = 1; k <= steps; k++)
            {
                float f = (float)k / steps;
                drawn.Add(OnGround(t, Mathf.Lerp(a.x, b.x, f), Mathf.Lerp(a.z, b.z, f)));
            }
        }
        line.positionCount = drawn.Count;
        line.SetPositions(drawn.ToArray());
        line.sharedMaterial = ok ? good : bad;
    }

    static Vector3 OnGround(Terrain t, float x, float z)
    {
        float y = t != null ? t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y : 0f;
        return new Vector3(x, y + Lift, z);
    }
}
