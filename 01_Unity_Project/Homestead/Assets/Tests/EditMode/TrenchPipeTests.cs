using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

// Water pipe in trenches (2026-12-29, docs/superpowers/specs/2026-12-29-water-pipe-trenches-design.md; Mike: "run with it"): a pipe trench staked from the
// Drilled Well (or a fitting with water) to a fitting is dug, then E on a stake lays the PEX and a PEX Fittings Kit, and the water runs once every
// stretch is filled. Earthworks by reflection, its hooks swapped as in TrenchConduitTests.
public class TrenchPipeTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type E => Type.GetType("Earthworks, Assembly-CSharp");
    static Type PM => Type.GetType("PowerManager, Assembly-CSharp");
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));
    const int Well = 7, Sink = 9;

    readonly List<Object> made = new List<Object>();
    readonly List<(FieldInfo f, object v)> statics = new List<(FieldInfo, object)>();
    readonly Dictionary<string, int> parts = new Dictionary<string, int>();
    readonly List<(int source, int target, float metres, int trench)> added = new List<(int, int, float, int)>();
    object oldInstance;
    Component works;
    bool sourceHasWater = true, sinkPiped;
    int changed;

    void Swap(string field, object value)
    {
        FieldInfo f = E.GetField(field, Any);
        Assert.That(f, Is.Not.Null, field);
        statics.Add((f, f.GetValue(null)));
        f.SetValue(null, value);
    }

    static int Get(Dictionary<string, int> d, string id) => d.TryGetValue(id, out int n) ? n : 0;

    [SetUp]
    public void SetUp()
    {
        parts.Clear();
        added.Clear();
        sourceHasWater = true;
        sinkPiped = false;
        changed = 0;
        var data = new TerrainData { heightmapResolution = 33, size = new Vector3(64f, 60f, 64f) };
        var untouched = new TerrainData { heightmapResolution = 33, size = new Vector3(64f, 60f, 64f) };
        made.Add(data); made.Add(untouched);
        var tgo = new GameObject("Test Terrain");
        made.Add(tgo);
        Terrain terrain = tgo.AddComponent<Terrain>();
        terrain.terrainData = data;
        Swap("DataOf", (Func<Terrain, TerrainData>)(t => t.terrainData));
        Swap("OriginalOf", (Func<Terrain, TerrainData>)(t => untouched));
        Swap("MakeSpoil", (Func<Vector3, float, int>)((at, yaw) => 500));
        Swap("SpoilCount", (Func<int, string, int>)((id, item) => 1000));
        Swap("SpoilAdd", (Action<int, string, int>)((id, item, n) => { }));
        Swap("SpoilTake", (Func<int, string, int, int>)((id, item, n) => n));
        Swap("SpoilRetire", (Action<int>)(id => { }));
        Swap("PlayerAt", (Func<Vector3?>)(() => null));
        Swap("MovePlayer", (Action<Vector3>)(to => { }));
        Swap("PartsCount", (Func<string, int>)(item => Get(parts, item)));
        Swap("PartsTake", (Func<string, int, int>)((item, n) => { int had = Get(parts, item), t = Mathf.Min(had, n); parts[item] = had - t; return t; }));
        Swap("BoxOfPile", (Func<int, (bool exists, float cx, float cz, float halfX, float halfZ, float yaw)>)(id => (true, id == Well ? 8f : 22f, 30f, 1f, 1f, 0f)));
        Swap("NameOf", (Func<int, string>)(id => id == Well ? "Drilled Well" : "Outdoor Sink"));
        Swap("PipeSource", (Func<int, bool>)(id => sourceHasWater));
        Swap("PipeRunTo", (Func<int, bool>)(id => sinkPiped));
        Swap("AddPipeRun", (Action<int, int, float, int>)((s, t, m, id) => added.Add((s, t, m, id))));
        Swap("RunsChanged", (Action)(() => changed++));

        var go = new GameObject("Earthworks");
        made.Add(go);
        works = go.AddComponent(E);
        E.GetField("terrain", Any).SetValue(works, terrain);
        PropertyInfo instance = E.GetProperty("Instance", Any);
        oldInstance = instance.GetValue(null);
        instance.SetValue(null, works);
    }

    [TearDown]
    public void TearDown()
    {
        E.GetProperty("Instance", Any).SetValue(null, oldInstance);
        for (int i = statics.Count - 1; i >= 0; i--)
            statics[i].f.SetValue(null, statics[i].v);
        statics.Clear();
        foreach (Object o in made)
            if (o != null)
                Object.DestroyImmediate(o);
        made.Clear();
    }

    // A 10 m pipe trench along x at z = 30 from the well (x 10) to the sink (x 20), staked from the well.
    int Staked(TrenchRules.Kind kind = TrenchRules.Kind.Pipe, bool routed = true)
    {
        var pts = new List<(float x, float z)> { (10f, 30f), (20f, 30f) };
        object t = routed
            ? E.GetMethod("AddRoutedTrench", Any).Invoke(works, new object[] { kind, pts, Well, Sink })
            : E.GetMethod("AddTrench", Any).Invoke(works, new object[] { kind, pts });
        return (int)t.GetType().GetField("id").GetValue(t);
    }

    object Trench(int id) => E.GetMethod("TrenchById", Any).Invoke(works, new object[] { id });
    int Stretches(int id) => ((IList)Trench(id).GetType().GetField("dug").GetValue(Trench(id))).Count;
    void DigAll(int id) { for (int i = 0; i < Stretches(id); i++) E.GetMethod("DigStretch", Any).Invoke(works, new object[] { id, i }); }
    void FillAll(int id)
    {
        for (int i = 0; i < Stretches(id); i++)
        {
            var args = new object[] { id, i, null };
            Assert.That((bool)E.GetMethod("FillStretch", Any).Invoke(works, args), Is.True, $"fill {i}: {args[2]}");
        }
    }
    string Problem(int id) => (string)E.GetMethod("PipeLayProblem", Any).Invoke(works, new object[] { id });
    bool Lay(int id, out string why)
    {
        var args = new object[] { id, null };
        bool ok = (bool)E.GetMethod("LayPipe", Any).Invoke(works, args);
        why = (string)args[1];
        return ok;
    }
    bool Live(int id) => (bool)E.GetMethod("PipeLive", Any).Invoke(works, new object[] { id });

    [Test]
    public void TheParts()
    {
        Assert.That(WaterRules.FittingsKitId, Is.EqualTo("pex_fittings_kit"));
        Assert.That(WaterRules.FittingsKitName, Is.EqualTo("PEX Fittings Kit"));
        Assert.That(WaterRules.FittingsKitCents, Is.EqualTo(2500));
        Assert.That(WaterRules.StubUpMetres, Is.EqualTo(0.5f));
        // 10 m of trench, down 1.0 m and up 0.5 m at each end: 13 m = 42.65 ft -> 43 ft
        Assert.That(WaterRules.PexFeet(10f), Is.EqualTo(43));
        Assert.That(WaterRules.Missing(43, 10, 0), Is.EqualTo("needs 33 ft more PEX Pipe and a PEX Fittings Kit"));
        Assert.That(WaterRules.Missing(43, 50, 0), Is.EqualTo("needs a PEX Fittings Kit"));
        Assert.That(WaterRules.Missing(43, 43, 1), Is.Null);
    }

    [Test]
    public void DugLaidFilledThenTheWaterRuns()
    {
        int id = Staked();
        Assert.That(Problem(id), Is.EqualTo(UtilityRules.TrenchNotDug));
        DigAll(id);
        Assert.That(Problem(id), Is.EqualTo(WaterRules.Missing(43, 0, 0)));
        parts[PoweredRules.PipeId] = 50;
        parts[WaterRules.FittingsKitId] = 2;
        Assert.That(Problem(id), Is.Null);
        Assert.That(Lay(id, out string why), Is.True, why);
        Assert.That(Get(parts, PoweredRules.PipeId), Is.EqualTo(7), "43 ft used");
        Assert.That(Get(parts, WaterRules.FittingsKitId), Is.EqualTo(1));
        Assert.That(added.Count, Is.EqualTo(1));
        Assert.That(added[0].source, Is.EqualTo(Well));
        Assert.That(added[0].target, Is.EqualTo(Sink));
        Assert.That(added[0].metres, Is.EqualTo(10f).Within(0.01f));
        Assert.That(Problem(id), Is.EqualTo(WaterRules.PipeLaid), "laid once");
        Assert.That(Live(id), Is.False, "not until it is filled");
        FillAll(id);
        Assert.That(Live(id), Is.True);
        Assert.That(changed, Is.GreaterThan(0), "the water system hears of it");
        Swap("PipeRunOfTrench", (Func<int, bool>)(t => true));   // its run is in the water system
        E.GetMethod("RemoveTrench", Any).Invoke(works, new object[] { id });
        Assert.That(Trench(id), Is.Not.Null, "a trench carrying pipe is never taken up");
    }

    [Test]
    public void WhatStopsThePipe()
    {
        int id = Staked();
        DigAll(id);
        parts[PoweredRules.PipeId] = 50;
        parts[WaterRules.FittingsKitId] = 1;
        sourceHasWater = false;
        Assert.That(Problem(id), Is.EqualTo(WaterRules.NoWater("Drilled Well")));
        sourceHasWater = true;
        sinkPiped = true;
        Assert.That(Problem(id), Is.EqualTo(WaterRules.AlreadyPiped("Outdoor Sink")));
        int byHand = Staked(TrenchRules.Kind.Pipe, false);
        DigAll(byHand);
        Assert.That(Problem(byHand), Is.EqualTo(WaterRules.NoPipeEnds), "a trench laid out by hand has no fitting to plumb");
        int cable = Staked(TrenchRules.Kind.Cable);
        DigAll(cable);
        Assert.That(Problem(cable), Is.EqualTo(WaterRules.CableTrench), "pipe goes below the frost line, in a pipe trench");
    }

    [Test]
    public void ATeeFlowsOnlyWhileEveryRunBackToTheWellIsLive()
    {
        var s = new PowerState
        {
            pipes = new List<WireRun>
            {
                new WireRun { shedId = Well, targetId = Sink, metres = 10f, trenchId = 1 },
                new WireRun { shedId = Well, targetId = 11, metres = 5f, trenchId = 2 },
                new WireRun { shedId = Well, targetId = 12, metres = 5f, trenchId = 0 },
            },
        };
        bool firstLive = false, secondLive = true;
        Func<int, bool> live = t => t == 1 ? firstLive : t == 2 && secondLive;
        Func<int, int> upstream = t => t == 1 ? Well : t == 2 ? Sink : 0;
        bool Flows(int target) => (bool)PM.GetMethod("PipeFlows", Any).Invoke(null, new object[] { s, target, live, upstream });
        Assert.That(Flows(12), Is.True, "an old straight run counts as buried");
        Assert.That(Flows(Sink), Is.False, "its trench isn't filled");
        Assert.That(Flows(11), Is.False, "the sink it tees off has no water yet");
        firstLive = true;
        Assert.That(Flows(Sink), Is.True);
        Assert.That(Flows(11), Is.True);
        Assert.That(Flows(99), Is.False, "no run at all");
    }

    // Review (2026-12-29): a piped trench whose run is gone (its well or fitting taken down) no longer locks its fitting, and can be taken up.
    [Test]
    public void AnOrphanedPipeTrenchLetsGo()
    {
        int id = Staked();
        DigAll(id);
        parts[PoweredRules.PipeId] = 50;
        parts[WaterRules.FittingsKitId] = 1;
        Assert.That(Lay(id, out string why), Is.True, why);
        Assert.That(E.GetMethod("TrenchStakedTo", Any).Invoke(works, new object[] { Sink }), Is.Null, "a laid pipe trench is no longer 'staked to' its fitting");
        bool hasRun = true;
        Swap("PipeRunOfTrench", (Func<int, bool>)(t => hasRun));
        E.GetMethod("RemoveTrench", Any).Invoke(works, new object[] { id });
        Assert.That(Trench(id), Is.Not.Null, "its run is still there");
        hasRun = false;
        E.GetMethod("RemoveTrench", Any).Invoke(works, new object[] { id });
        Assert.That(Trench(id), Is.Null, "nothing flows through it any more: it can be taken up");
    }

    [Test]
    public void ATeeGoesWithTheFittingItCameFrom()
    {
        var s = new PowerState
        {
            pipes = new List<WireRun>
            {
                new WireRun { shedId = Well, targetId = 11, metres = 5f, trenchId = 2 },   // teed off the sink, whose run is gone
                new WireRun { shedId = Well, targetId = 12, metres = 5f, trenchId = 3 },   // teed off 11
                new WireRun { shedId = Well, targetId = 13, metres = 5f, trenchId = 4 },   // from the well
            },
        };
        Func<int, int> upstream = t => t == 2 ? Sink : t == 3 ? 11 : Well;
        PM.GetMethod("PruneTees", Any).Invoke(null, new object[] { s, upstream });
        Assert.That(s.pipes.ConvertAll(p => p.targetId), Is.EquivalentTo(new[] { 13 }), "the tee and the tee off it both go; they can be plumbed again");
        StringAssert.Contains("PruneTees(state, PipeUpstreamOf)", Source("Scripts/Managers/PowerManager.cs"), "every hour, after the prune");
        StringAssert.Contains("power.IsPiped(p)", Source("Scripts/Player/TrenchStaking.cs"), "a fitting with water already is no target (no loops)");
    }

    [Test]
    public void TheWellAndTheSinkStakeRunsAndThePaintIsGone()
    {
        StringAssert.Contains("TrenchStaking.BeginPipeFrom(", Source("Scripts/World/PoweredUpgrades.cs"), "R at the well and at a sink with water");
        string pm = Source("Scripts/Managers/PowerManager.cs");
        Assert.That(pm, Does.Not.Contain("void DrawTrenches("), "no painted pipe lines");
        Assert.That(pm, Does.Not.Contain("public bool TryPipe("), "no straight click-to-pipe");
        StringAssert.Contains("TrenchRules.Kind.Pipe", Source("Scripts/Player/TrenchStaking.cs"));
    }
}
