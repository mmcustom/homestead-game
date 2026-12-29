using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Staking a conduit trench from a panel (auto-routed conduit trenches, 2026-12-28, docs/superpowers/specs/2026-12-28-auto-routed-conduit-trench-design.md;
// Mike: "the trench gets laid out automatically once we mount the panels, from panel A to panel B"). E on a building's fitted panel with no run starts
// it: the game routes a cable trench from the nearest power source (the Power Shed, or a building with its own run) to just outside the building's wall
// by its panel (Earthworks.RouteBetween) and draws it on the ground, green with its length and bends, red with the reason. Q tries the next source
// (Claude's call, in place of a list), a left click stakes it (Earthworks.AddRoutedTrench), Esc or a right click cancels. Accept or redo; the line isn't
// edited (Claude's call). Digging, conduit, wire, filling and the breakers go on as before. While it is on, PlacementMode.Active is true.
public class TrenchStaking : MonoBehaviour
{
    const float Lift = 0.06f;
    public const string Keys = "Left click: stake it    Q: next source    Esc / Right click: cancel";
    // From a source (Mike, 2026-12-28: "from panel A to panel B"): R on a powered panel or at the Power Shed; Q picks the building to run to.
    public const string KeysFrom = "Left click: stake it    Q: next building    Esc / Right click: cancel";

    static TrenchStaking instance;

    public static bool Active => instance != null && (instance.staking || Time.frameCount <= instance.endedFrame + 1);

    bool staking, fromSource;
    TrenchRules.Kind kind = TrenchRules.Kind.Cable;   // a pipe trench for a water run (2026-12-29)
    int beganFrame = -10, endedFrame = -10;
    int at;
    List<(int source, int target)> pairs = new List<(int source, int target)>();
    List<(float x, float z)> route;
    string problem;
    LineRenderer line;
    Material good, bad;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    // The buildings that can feed this one, nearest first: Power Sheds, and buildings with their own run that can pass power on (not the well).
    public static List<int> SourcesFor(int targetId, IEnumerable<(int id, bool isShed, bool hasRun, bool canFeed, float distance)> candidates)
    {
        var list = new List<(int id, float distance)>();
        foreach (var c in candidates)
            if (c.id != targetId && (c.isShed || (c.hasRun && c.canFeed)))
                list.Add((c.id, c.distance));
        list.Sort((a, b) => a.distance.CompareTo(b.distance));
        return list.ConvertAll(c => c.id);
    }

    // Why a trench can't be staked to this building now (null when it can).
    public static string BlockedReason(bool hasPanel, bool fedAlready, bool stakedAlready, int sourceCount, string name)
    {
        if (!hasPanel)
            return UtilityRules.NoPanel(name);
        if (fedAlready)
            return UtilityRules.AlreadyFed(name);
        if (stakedAlready)
            return $"a trench to the {name} is staked already";
        if (sourceCount == 0)
            return "nothing has power to run from yet - the Power Shed or a powered building";
        return null;
    }

    static string NameOf(int id) => Earthworks.NameOf != null ? Earthworks.NameOf(id) : "building";

    static List<(int id, bool isShed, bool hasRun, bool canFeed, float distance)> Candidates(int targetId)
    {
        var list = new List<(int, bool, bool, bool, float)>();
        WoodManager wood = WoodManager.Instance;
        PowerManager power = PowerManager.Instance;
        if (wood == null || power == null)
            return list;
        var target = PowerManager.BoxOf(targetId);
        foreach (WoodPileState p in wood.Piles)
        {
            bool shed = p.kind == PileKind.PowerShed;
            if (!shed && !PowerManager.Wireable(p.kind))
                continue;
            var box = PowerManager.BoxOf(p.id);
            float d = Vector2.Distance(new Vector2(box.centre.x, box.centre.z), new Vector2(target.centre.x, target.centre.z));
            list.Add((p.id, shed, PowerManager.HasRunIn(power.State, p.id), Earthworks.CanFeed == null || Earthworks.CanFeed(p.id), d));
        }
        return list;
    }

    // The buildings a source can run to, nearest first: those with their panel fitted, no trench run yet (an old straight run gives way) and no trench
    // staked to them, not the source itself.
    public static List<int> TargetsFor(int sourceId, IEnumerable<(int id, bool hasPanel, bool hasTrenchRun, bool staked, float distance)> candidates)
    {
        var list = new List<(int id, float distance)>();
        foreach (var c in candidates)
            if (c.id != sourceId && c.hasPanel && !c.hasTrenchRun && !c.staked)
                list.Add((c.id, c.distance));
        list.Sort((a, b) => a.distance.CompareTo(b.distance));
        return list.ConvertAll(c => c.id);
    }

    static List<(int id, bool hasPanel, bool hasTrenchRun, bool staked, float distance)> TargetCandidates(int sourceId)
    {
        var list = new List<(int, bool, bool, bool, float)>();
        WoodManager wood = WoodManager.Instance;
        PowerManager power = PowerManager.Instance;
        Earthworks works = Earthworks.Instance;
        if (wood == null || power == null || works == null)
            return list;
        var source = PowerManager.BoxOf(sourceId);
        foreach (WoodPileState p in wood.Piles)
        {
            if (!PowerManager.Wireable(p.kind) && p.kind != PileKind.DrilledWell)
                continue;
            var box = PowerManager.BoxOf(p.id);
            float d = Vector2.Distance(new Vector2(box.centre.x, box.centre.z), new Vector2(source.centre.x, source.centre.z));
            list.Add((p.id, power.PanelOf(p.id) != null, PowerManager.HasTrenchRunIn(power.State, p.id), works.TrenchStakedTo(p.id) != null, d));
        }
        return list;
    }

    // E on a building's panel: a run to it, from the nearest source (Q the next).
    public static void Begin(int targetId)
    {
        Earthworks works = Earthworks.Instance;
        PowerManager power = PowerManager.Instance;
        if (works == null || power == null)
            return;
        string name = NameOf(targetId);
        List<int> found = SourcesFor(targetId, Candidates(targetId));
        string why = BlockedReason(power.PanelOf(targetId) != null, PowerManager.HasTrenchRunIn(power.State, targetId), works.TrenchStakedTo(targetId) != null,
                                   found.Count, name);
        if (why != null)
        {
            ToolStatus.Flash(why, 3f);
            return;
        }
        Start(found.ConvertAll(s => (s, targetId)), false, TrenchRules.Kind.Cable);
    }

    // R on a powered building's panel or at the Power Shed: a run from it, to the nearest building with its panel fitted (Q the next). False when there
    // is no such building (the caller says how to wire one).
    public static bool BeginFrom(int sourceId)
    {
        Earthworks works = Earthworks.Instance;
        PowerManager power = PowerManager.Instance;
        if (works == null || power == null)
            return false;
        bool shed = Earthworks.IsShed != null && Earthworks.IsShed(sourceId);
        if (!shed && !(PowerManager.HasRunIn(power.State, sourceId) && (Earthworks.CanFeed == null || Earthworks.CanFeed(sourceId))))
        {
            ToolStatus.Flash($"the {NameOf(sourceId)} has no power to pass on yet", 3f);
            return true;
        }
        List<int> targets = TargetsFor(sourceId, TargetCandidates(sourceId));
        if (targets.Count == 0)
            return false;
        Start(targets.ConvertAll(t => (sourceId, t)), true, TrenchRules.Kind.Cable);
        return true;
    }

    // Water pipe in trenches (2026-12-29; Mike: "run with it"): R at the Drilled Well (its pump fitted) or at a sink with water stakes a pipe trench to
    // the nearest fitting waiting for water (Q the next). False when none is waiting (the caller says so).
    public static bool BeginPipeFrom(int sourceId)
    {
        Earthworks works = Earthworks.Instance;
        PowerManager power = PowerManager.Instance;
        WoodManager wood = WoodManager.Instance;
        if (works == null || power == null || wood == null)
            return false;
        if (Earthworks.PipeSource != null && !Earthworks.PipeSource(sourceId))
        {
            ToolStatus.Flash(WaterRules.NoWater(NameOf(sourceId)), 3f);
            return true;
        }
        var source = PowerManager.BoxOf(sourceId);
        var found = new List<(int id, float distance)>();
        foreach (WoodPileState p in wood.Piles)
        {
            // a fitting with any water run already is no target (review, 2026-12-29: no loops of tees)
            if (p.id == sourceId || !PowerManager.Pipeable(p.kind) || power.IsPiped(p) || works.TrenchStakedTo(p.id) != null)
                continue;
            var box = PowerManager.BoxOf(p.id);
            float d = Vector2.Distance(new Vector2(box.centre.x, box.centre.z), new Vector2(source.centre.x, source.centre.z));
            if (d <= TrenchRules.MaxLength)
                found.Add((p.id, d));
        }
        if (found.Count == 0)
            return false;
        found.Sort((a, b) => a.distance.CompareTo(b.distance));
        Start(found.ConvertAll(f => (sourceId, f.id)), true, TrenchRules.Kind.Pipe);
        return true;
    }

    static void Start(List<(int source, int target)> pairs, bool fromSource, TrenchRules.Kind kind)
    {
        if (instance == null)
        {
            var go = new GameObject("Trench Staking") { hideFlags = HideFlags.DontSave };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<TrenchStaking>();
        }
        instance.pairs = pairs;
        instance.fromSource = fromSource;
        instance.kind = kind;
        instance.at = 0;
        instance.staking = true;
        instance.beganFrame = Time.frameCount;
        instance.MakeLine();
        instance.Reroute();
    }

    void Reroute()
    {
        route = kind == TrenchRules.Kind.Pipe
            ? Earthworks.Instance.RouteFor(pairs[at].source, pairs[at].target, out problem, kind)
            : Earthworks.Instance.RouteBetween(pairs[at].source, pairs[at].target, out problem);
        Draw();
    }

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

    // The route on the ground, a point every half metre; red and straight between the two buildings when there is none.
    void Draw()
    {
        if (line == null)
            return;
        List<(float x, float z)> along = route;
        if (along == null)
        {
            var a = PowerManager.BoxOf(pairs[at].source);
            var b = PowerManager.BoxOf(pairs[at].target);
            along = new List<(float x, float z)> { (a.centre.x, a.centre.z), (b.centre.x, b.centre.z) };
        }
        Terrain t = Terrain.activeTerrain;
        var drawn = new List<Vector3> { OnGround(t, along[0].x, along[0].z) };
        for (int i = 1; i < along.Count; i++)
        {
            (float x, float z) p = along[i - 1], q = along[i];
            float length = Mathf.Sqrt((q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z));
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / 0.5f));
            for (int k = 1; k <= steps; k++)
            {
                float f = (float)k / steps;
                drawn.Add(OnGround(t, Mathf.Lerp(p.x, q.x, f), Mathf.Lerp(p.z, q.z, f)));
            }
        }
        line.positionCount = drawn.Count;
        line.SetPositions(drawn.ToArray());
        line.sharedMaterial = route != null ? good : bad;
    }

    static Vector3 OnGround(Terrain t, float x, float z)
    {
        float y = t != null ? t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y : 0f;
        return new Vector3(x, y + Lift, z);
    }

    void End(string message)
    {
        staking = false;
        endedFrame = Time.frameCount;
        route = null;
        if (line != null)
            line.enabled = false;
        if (message != null)
            ToolStatus.Flash(message, 3.5f);
    }

    bool StillStaking()
    {
        GameManager game = GameManager.Instance;
        if (game != null && game.State != GameState.Playing)
            return false;
        if (Earthworks.Instance == null || PowerManager.Instance == null)
            return false;
        SurvivalManager survival = SurvivalManager.Instance;
        if (survival != null && survival.IsCollapsed)
            return false;
        SleepManager sleep = SleepManager.Instance;
        return sleep == null || !sleep.IsSleeping;
    }

    void LateUpdate()
    {
        if (!staking)
            return;
        if (!StillStaking())
        {
            End(null);
            return;
        }
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool settled = Time.frameCount > beganFrame + 1;   // the E that began it doesn't also do anything here
        if (settled && ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || (mouse != null && mouse.rightButton.wasPressedThisFrame)))
        {
            End("Cancelled - no trench staked.");
            return;
        }
        if (settled && keyboard != null && keyboard.qKey.wasPressedThisFrame && pairs.Count > 1)
        {
            at = (at + 1) % pairs.Count;
            Reroute();
        }

        string from = NameOf(pairs[at].source), to = NameOf(pairs[at].target);
        int bends = route != null ? Mathf.Max(0, route.Count - 2) : 0;
        string what = kind == TrenchRules.Kind.Pipe ? "Pipe trench (1.0 m)" : "Trench";
        string head = route != null
            ? $"{what} from the {from} to the {to}: {TrenchRules.Length(route):0.0} m, {bends} bend{(bends == 1 ? "" : "s")}"
            : $"{what} from the {from} to the {to} - {problem}";
        ToolStatus.Report(head + "\n" + (kind == TrenchRules.Kind.Pipe ? WaterRules.KeysFrom : fromSource ? KeysFrom : Keys), -1f, true, true);

        if (!settled || mouse == null || !mouse.leftButton.wasPressedThisFrame)
            return;
        if (route == null)
        {
            ToolStatus.Flash(problem, 2.5f);
            return;
        }
        Earthworks.Instance.AddRoutedTrench(kind, new List<(float x, float z)>(route), pairs[at].source, pairs[at].target);
        End($"Trench staked out ({TrenchRules.Length(route):0} m) - dig it a metre at a time: Shovel, hold click on the line.");
    }
}
