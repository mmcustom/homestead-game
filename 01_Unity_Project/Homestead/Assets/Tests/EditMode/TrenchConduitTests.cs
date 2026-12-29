using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

// Buried utilities T5 (2026-12-27; amended after Playtest A, Mike): a dug trench from the Power Shed to a building with its panel takes conduit and both
// sweeps first ("all of the conduit and panels should be mounted and connected, including the sweeps before pulling in the wire"), then the wire is pulled,
// and the run is live once it is wired and every stretch is filled. Parts come from the pack, then the barns (the hooks' defaults: WoodManager.Have / Spend).
public class TrenchConduitTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp");
    static Type E => Game("Earthworks");
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));
    const int Shed = 7, Barn = 9;

    readonly List<Object> made = new List<Object>();
    readonly List<(FieldInfo f, object v)> statics = new List<(FieldInfo, object)>();
    object oldInstance;
    Component works;

    readonly Dictionary<string, int> parts = new Dictionary<string, int>();
    readonly Dictionary<int, Dictionary<string, int>> spoils = new Dictionary<int, Dictionary<string, int>>();
    int fed = Barn;          // what FedNear finds by the far end: +id with a panel, -id without one, 0 nothing
    bool barnHasRun;
    readonly List<int> laidEvents = new List<int>(), wiredEvents = new List<int>();
    int nextPile = 100;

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
        // NUnit keeps one fixture object for every test: start each test clean.
        parts.Clear();
        spoils.Clear();
        laidEvents.Clear();
        wiredEvents.Clear();
        fed = Barn;
        barnHasRun = false;
        var data = new TerrainData { heightmapResolution = 33, size = new Vector3(64f, 60f, 64f) };
        var untouched = new TerrainData { heightmapResolution = 33, size = new Vector3(64f, 60f, 64f) };
        made.Add(data); made.Add(untouched);
        var tgo = new GameObject("Test Terrain");
        made.Add(tgo);
        Terrain terrain = tgo.AddComponent<Terrain>();
        terrain.terrainData = data;
        Swap("DataOf", (Func<Terrain, TerrainData>)(t => t.terrainData));
        Swap("OriginalOf", (Func<Terrain, TerrainData>)(t => untouched));
        Swap("MakeSpoil", (Func<Vector3, float, int>)((at, yaw) => { int id = nextPile++; spoils[id] = new Dictionary<string, int>(); return id; }));
        Swap("SpoilCount", (Func<int, string, int>)((id, item) => 1000));
        Swap("SpoilAdd", (Action<int, string, int>)((id, item, n) => { }));
        Swap("SpoilTake", (Func<int, string, int, int>)((id, item, n) => n));
        Swap("SpoilRetire", (Action<int>)(id => { }));
        Swap("PlayerAt", (Func<Vector3?>)(() => null));
        Swap("MovePlayer", (Action<Vector3>)(to => { }));
        Swap("PartsCount", (Func<string, int>)(item => Get(parts, item)));
        Swap("PartsTake", (Func<string, int, int>)((item, n) => { int had = Get(parts, item), t = Mathf.Min(had, n); parts[item] = had - t; return t; }));
        // The shed stands by x = 10, the building by x = 20 (the 10 m trench's two ends).
        Swap("ShedNear", (Func<Vector3, float, int>)((at, reach) => Mathf.Abs(at.x - 10f) < 0.5f ? Shed : 0));
        Swap("FedNear", (Func<Vector3, float, int>)((at, reach) => Mathf.Abs(at.x - 20f) < 0.5f ? fed : 0));
        Swap("HasRunTo", (Func<int, bool>)(id => barnHasRun));
        Swap("TrenchRunTo", (Func<int, bool>)(id => barnHasRun));
        Swap("CanFeed", (Func<int, bool>)(id => true));
        Swap("NameOf", (Func<int, string>)(id => "Pole Barn"));

        var go = new GameObject("Earthworks");
        made.Add(go);
        works = go.AddComponent(E);
        E.GetField("terrain", Any).SetValue(works, terrain);
        PropertyInfo instance = E.GetProperty("Instance", Any);
        oldInstance = instance.GetValue(null);
        instance.SetValue(null, works);
        Listen("RunLaid", laidEvents);
        Listen("WirePulled", wiredEvents);
    }

    void Listen(string name, List<int> into)
    {
        EventInfo ev = E.GetEvent(name, Any);
        Assert.That(ev, Is.Not.Null, name);
        ev.AddEventHandler(works, (Action<int>)(id => into.Add(id)));
    }

    [TearDown]
    public void TearDown()
    {
        E.GetProperty("Instance", Any).SetValue(null, oldInstance);
        for (int i = statics.Count - 1; i >= 0; i--)   // newest first, so a field swapped twice ends on its real value
            statics[i].f.SetValue(null, statics[i].v);
        statics.Clear();
        foreach (Object o in made)
            if (o != null)
                Object.DestroyImmediate(o);
        made.Clear();
    }

    // A 10 m cable trench along x at z = 30, from the shed (x 10) to the barn (x 20), in stretches as TrenchRules splits it.
    int TenMetres()
    {
        var pts = new List<(float x, float z)> { (10f, 30f), (20f, 30f) };
        object t = E.GetMethod("AddTrench", Any).Invoke(works, new object[] { TrenchRules.Kind.Cable, pts });
        return (int)t.GetType().GetField("id").GetValue(t);
    }

    object Trench(int id) => E.GetMethod("TrenchById", Any).Invoke(works, new object[] { id });
    int Stretches(int id) => ((IList)Trench(id).GetType().GetField("dug").GetValue(Trench(id))).Count;
    void DigAll(int id) { for (int i = 0; i < Stretches(id); i++) E.GetMethod("DigStretch", Any).Invoke(works, new object[] { id, i }); }
    void Fill(int id, int from, int to)
    {
        for (int i = from; i < to; i++)
        {
            var args = new object[] { id, i, null };
            Assert.That((bool)E.GetMethod("FillStretch", Any).Invoke(works, args), Is.True, $"fill {i}: {args[2]}");
        }
    }
    string LayProblem(int id) => (string)E.GetMethod("LayProblem", Any).Invoke(works, new object[] { id });
    string PullProblem(int id) => (string)E.GetMethod("PullProblem", Any).Invoke(works, new object[] { id });
    bool Lay(int id, out string why) { var a = new object[] { id, null }; bool ok = (bool)E.GetMethod("LayConduit", Any).Invoke(works, a); why = (string)a[1]; return ok; }
    bool Pull(int id, out string why) { var a = new object[] { id, null }; bool ok = (bool)E.GetMethod("PullWire", Any).Invoke(works, a); why = (string)a[1]; return ok; }
    bool Live(int id) => (bool)E.GetMethod("RunLive", Any).Invoke(works, new object[] { id });
    static UtilityRules.RunParts Need => UtilityRules.PartsFor(10f, TrenchRules.Depth(TrenchRules.Kind.Cable));

    void Stock(int sticks, int sweeps, int wire)
    {
        parts[UtilityRules.ConduitId] = sticks;
        parts[UtilityRules.SweepId] = sweeps;
        parts[UtilityRules.WireId] = wire;
    }

    [Test]
    public void LayingNeedsTheWholeTrenchDug()
    {
        Stock(99, 9, 999);
        int t = TenMetres();
        Assert.That(LayProblem(t), Is.EqualTo(UtilityRules.TrenchNotDug));
        E.GetMethod("DigStretch", Any).Invoke(works, new object[] { t, 0 });
        Assert.That(LayProblem(t), Is.EqualTo(UtilityRules.TrenchNotDug));
        DigAll(t);
        Assert.That(LayProblem(t), Is.Null);
    }

    [Test]
    public void LayingNeedsAShedAndAFedBuilding()
    {
        Stock(99, 9, 999);
        int t = TenMetres();
        DigAll(t);
        fed = 0;
        Assert.That(LayProblem(t), Is.EqualTo(UtilityRules.NoEnds));
        fed = -Barn;
        Assert.That(LayProblem(t), Is.EqualTo(UtilityRules.NoPanel("Pole Barn")), "the panel goes on before the conduit");
        fed = Barn;
        barnHasRun = true;
        Assert.That(LayProblem(t), Is.EqualTo(UtilityRules.AlreadyFed("Pole Barn")));
    }

    // Mike, 2026-12-28: an old straight run (no trench) to the barn doesn't stop its new trench run; only a trench run does.
    [Test]
    public void AStraightRunDoesntCountAsFed()
    {
        int t = TenMetres();
        DigAll(t);
        Swap("HasRunTo", (Func<int, bool>)(id => true));     // it has power by its old straight run
        Swap("TrenchRunTo", (Func<int, bool>)(id => false)); // but no trench run
        Assert.That(LayProblem(t), Is.Not.EqualTo(UtilityRules.AlreadyFed("Pole Barn")));
    }

    [Test]
    public void LayingTakesConduitAndSweepsOnly()
    {
        UtilityRules.RunParts need = Need;
        int t = TenMetres();
        DigAll(t);
        Stock(need.sticks - 1, 2, 0);
        Assert.That(Lay(t, out string why), Is.False);
        StringAssert.Contains("PVC Conduit", why);
        StringAssert.DoesNotContain("Wire", why, "the wire isn't needed to lay the conduit");
        Assert.That(Get(parts, UtilityRules.ConduitId), Is.EqualTo(need.sticks - 1), "nothing taken when short");

        Stock(need.sticks + 3, 5, 500);
        Assert.That(Lay(t, out why), Is.True, why);
        Assert.That(Get(parts, UtilityRules.ConduitId), Is.EqualTo(3));
        Assert.That(Get(parts, UtilityRules.SweepId), Is.EqualTo(3), "two sweeps, one up at each end");
        Assert.That(Get(parts, UtilityRules.WireId), Is.EqualTo(500), "no wire yet");
        object trench = Trench(t);
        Assert.That(trench.GetType().GetField("laid").GetValue(trench), Is.EqualTo("conduit"));
        Assert.That(trench.GetType().GetField("runFrom").GetValue(trench), Is.EqualTo(Shed));
        Assert.That(trench.GetType().GetField("runTo").GetValue(trench), Is.EqualTo(Barn));
        Assert.That(trench.GetType().GetField("wired").GetValue(trench), Is.False);
        Assert.That(laidEvents, Is.EqualTo(new[] { t }));
        Assert.That(LayProblem(t), Is.Not.Null, "laid once");
    }

    [Test]
    public void WireOnlyAfterTheConduit()
    {
        UtilityRules.RunParts need = Need;
        int t = TenMetres();
        DigAll(t);
        Stock(need.sticks, 2, need.wireFeet + 5);
        Assert.That(PullProblem(t), Is.EqualTo(UtilityRules.ConduitFirst));
        Assert.That(Pull(t, out _), Is.False);
        Assert.That(Lay(t, out string why), Is.True, why);
        parts[UtilityRules.WireId] = need.wireFeet - 1;
        Assert.That(PullProblem(t), Does.Contain("Building Wire"));
        parts[UtilityRules.WireId] = need.wireFeet + 5;
        Assert.That(PullProblem(t), Is.Null);
        Assert.That(Pull(t, out why), Is.True, why);
        Assert.That(Get(parts, UtilityRules.WireId), Is.EqualTo(5));
        Assert.That(wiredEvents, Is.EqualTo(new[] { t }));
        Assert.That(PullProblem(t), Is.EqualTo(UtilityRules.AlreadyWired));
    }

    // Review Focus 2: powered only when wired and every stretch filled, across a save part-way through filling.
    [Test]
    public void LiveOnlyWhenWiredAndEveryStretchFilled()
    {
        UtilityRules.RunParts need = Need;
        Stock(need.sticks * 2, 4, need.wireFeet * 2);
        int a = TenMetres();
        DigAll(a);
        Assert.That(Lay(a, out string why), Is.True, why);
        Fill(a, 0, Stretches(a));
        Assert.That(Live(a), Is.False, "filled but no wire");
        Assert.That(Pull(a, out why), Is.True, "the wire may be pulled after filling: " + why);
        Assert.That(Live(a), Is.True);

        E.GetMethod("RemoveTrench", Any).Invoke(works, new object[] { a });
        Assert.That(Trench(a), Is.Not.Null, "a trench with a run is never taken up");
    }

    [Test]
    public void ASaveHalfFilledStaysUnpowered()
    {
        UtilityRules.RunParts need = Need;
        Stock(need.sticks, 2, need.wireFeet);
        int t = TenMetres();
        DigAll(t);
        Assert.That(Lay(t, out string why), Is.True, why);
        Assert.That(Pull(t, out why), Is.True, why);
        int n = Stretches(t);
        Fill(t, 0, n / 2);
        Assert.That(Live(t), Is.False);

        Type saveable = Game("ISaveable");
        string json = JsonUtility.ToJson(saveable.GetMethod("CaptureState").Invoke(works, null));
        saveable.GetMethod("RestoreState").Invoke(works, new object[] { json });
        Assert.That(Live(t), Is.False, "still not live after a load");
        object trench = Trench(t);
        Assert.That(trench.GetType().GetField("wired").GetValue(trench), Is.True, "the wire is kept in the save");
        Fill(t, n / 2, n);
        Assert.That(Live(t), Is.True);
    }

    [Test]
    public void ASettledTrenchWithARunStays()
    {
        UtilityRules.RunParts need = Need;
        Stock(need.sticks, 2, need.wireFeet);
        int t = TenMetres();
        DigAll(t);
        Lay(t, out _);
        Pull(t, out _);
        Fill(t, 0, Stretches(t));
        MethodInfo day = E.GetMethod("AdvanceDay", Any);
        for (int i = 0; i < 30; i++)
            day.Invoke(works, new object[] { false });
        Assert.That(Trench(t), Is.Not.Null);
        Assert.That(Live(t), Is.True);
    }

    // Review Focus 4: several trenches leave the same shed side by side (Mike's photo); away from it the 1.6 m keep-apart still holds.
    [Test]
    public void TrenchesMayShareTheShedEnd()
    {
        Swap("ShedNear", (Func<Vector3, float, int>)((at, reach) => Vector2.Distance(new Vector2(at.x, at.z), new Vector2(10f, 30f)) <= reach ? Shed : 0));
        TenMetres();
        MethodInfo layout = E.GetMethod("TrenchLayoutProblem", Any);
        string Problem(params (float x, float z)[] pts) => (string)layout.Invoke(works, new object[] { TrenchRules.Kind.Cable, new List<(float x, float z)>(pts) });
        Assert.That(Problem((10f, 31f), (10f, 45f)), Is.Null, "starts 1 m from the first, beside the shed");
        Assert.That(Problem((15f, 25f), (15f, 35f)), Is.EqualTo(TrenchRules.CrossesATrench), "crossing 5 m from the shed");
        Assert.That(Problem((14f, 31f), (14f, 45f)), Is.EqualTo(TrenchRules.CrossesATrench), "1 m from the first, away from the shed");
    }

    // Mike (after Playtest A): power may come "from the Power Shed or from a building that already has power" - a cabin's panel feeding the barn's.
    const int Cabin = 5;

    void CabinToBarn(Func<int, bool> hasRun)
    {
        Swap("ShedNear", (Func<Vector3, float, int>)((at, reach) => 0));
        Swap("FedNear", (Func<Vector3, float, int>)((at, reach) => Mathf.Abs(at.x - 10f) < 0.5f ? Cabin : Mathf.Abs(at.x - 20f) < 0.5f ? Barn : 0));
        Swap("HasRunTo", hasRun);
        Swap("TrenchRunTo", hasRun);   // their runs are trench runs here (an old straight run wouldn't count as fed; Mike, 2026-12-28)
    }

    [Test]
    public void ABuildingWithPowerFeedsAnother()
    {
        CabinToBarn(id => id == Cabin);
        UtilityRules.RunParts need = Need;
        Stock(need.sticks, 2, need.wireFeet);
        int t = TenMetres();
        DigAll(t);
        Assert.That(LayProblem(t), Is.Null);
        Assert.That(Lay(t, out string why), Is.True, why);
        object trench = Trench(t);
        Assert.That(trench.GetType().GetField("runFrom").GetValue(trench), Is.EqualTo(Cabin), "the cabin feeds");
        Assert.That(trench.GetType().GetField("runTo").GetValue(trench), Is.EqualTo(Barn), "the barn is fed");
    }

    [Test]
    public void TheFedEndIsTheOneWithoutPower()
    {
        CabinToBarn(id => id == Barn);   // the barn has its run already: it feeds the cabin
        Stock(99, 9, 999);
        int t = TenMetres();
        DigAll(t);
        Assert.That(Lay(t, out string why), Is.True, why);
        object trench = Trench(t);
        Assert.That(trench.GetType().GetField("runFrom").GetValue(trench), Is.EqualTo(Barn));
        Assert.That(trench.GetType().GetField("runTo").GetValue(trench), Is.EqualTo(Cabin));
    }

    [Test]
    public void NeitherBuildingHasPowerYet()
    {
        CabinToBarn(id => false);
        Stock(99, 9, 999);
        int t = TenMetres();
        DigAll(t);
        Assert.That(LayProblem(t), Is.EqualTo(UtilityRules.NoSource));
        CabinToBarn(id => true);
        Assert.That(LayProblem(t), Is.EqualTo(UtilityRules.AlreadyFed("Pole Barn")), "both fed already");
    }

    [Test]
    public void AWellFeedsNothing()
    {
        CabinToBarn(id => id == Cabin);
        Swap("CanFeed", (Func<int, bool>)(id => id != Cabin));   // as if the powered end were the Drilled Well
        Stock(99, 9, 999);
        int t = TenMetres();
        DigAll(t);
        Assert.That(LayProblem(t), Is.EqualTo(UtilityRules.NoSource));
    }

    [Test]
    public void PartsComeFromThePackThenTheBarns()
    {
        string earth = Source("Scripts/World/Earthworks.cs");
        StringAssert.Contains("PartsCount = WoodManager.Have", earth);
        StringAssert.Contains("PartsTake = WoodManager.Spend", earth);
    }
}
