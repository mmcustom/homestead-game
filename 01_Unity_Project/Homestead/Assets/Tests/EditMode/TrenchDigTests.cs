using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

// Trenches T8: dug a metre at a time into a spoil bank, filled back in from the bank then the pack, the player lifted out of a stretch filled under
// them, and the filled ridge settling until the trench is gone. Earthworks' world seams (spoil pile, pack, player) are swapped for fakes.
public class TrenchDigTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp");
    static Type E => Game("Earthworks");
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));
    const string Dirt = "dirt", Stone = "stone";

    readonly List<Object> made = new List<Object>();
    readonly List<(FieldInfo f, object v)> statics = new List<(FieldInfo, object)>();
    object oldInstance;
    Component works;
    Terrain terrain;

    // The fakes: spoil piles by id, the pack, the player.
    readonly Dictionary<int, Dictionary<string, int>> spoils = new Dictionary<int, Dictionary<string, int>>();
    readonly Dictionary<string, int> pack = new Dictionary<string, int>();
    readonly List<int> retired = new List<int>();
    Vector3? playerAt;
    Vector3? movedTo;
    int nextPile = 100;

    void Swap(Type t, string field, object value)
    {
        FieldInfo f = t.GetField(field, Any);
        Assert.That(f, Is.Not.Null, field);
        statics.Add((f, f.GetValue(null)));
        f.SetValue(null, value);
    }

    static int Get(Dictionary<string, int> d, string id) => d.TryGetValue(id, out int n) ? n : 0;

    [SetUp]
    public void SetUp()
    {
        var data = new TerrainData { heightmapResolution = 33, size = new Vector3(32f, 60f, 32f) };
        var untouched = new TerrainData { heightmapResolution = 33, size = new Vector3(32f, 60f, 32f) };
        made.Add(data); made.Add(untouched);
        var tgo = new GameObject("Test Terrain");
        made.Add(tgo);
        terrain = tgo.AddComponent<Terrain>();
        terrain.terrainData = data;
        Swap(E, "DataOf", (Func<Terrain, TerrainData>)(t => t.terrainData));
        Swap(E, "OriginalOf", (Func<Terrain, TerrainData>)(t => untouched));
        Swap(E, "MakeSpoil", (Func<Vector3, float, int>)((at, yaw) => { int id = nextPile++; spoils[id] = new Dictionary<string, int>(); return id; }));
        Swap(E, "SpoilCount", (Func<int, string, int>)((id, item) => spoils.TryGetValue(id, out var s) ? Get(s, item) : 0));
        Swap(E, "SpoilAdd", (Action<int, string, int>)((id, item, n) => spoils[id][item] = Get(spoils[id], item) + n));
        Swap(E, "SpoilTake", (Func<int, string, int, int>)((id, item, n) => { int had = Get(spoils[id], item), t = Mathf.Min(had, n); spoils[id][item] = had - t; return t; }));
        Swap(E, "SpoilRetire", (Action<int>)(id => retired.Add(id)));
        Swap(E, "PackCount", (Func<string, int>)(item => Get(pack, item)));
        Swap(E, "PackTake", (Func<string, int, int>)((item, n) => { int had = Get(pack, item), t = Mathf.Min(had, n); pack[item] = had - t; return t; }));
        Swap(E, "PlayerAt", (Func<Vector3?>)(() => playerAt));
        Swap(E, "MovePlayer", (Action<Vector3>)(to => movedTo = to));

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
        foreach ((FieldInfo f, object v) in statics)
            f.SetValue(null, v);
        statics.Clear();
        foreach (Object o in made)
            if (o != null)
                Object.DestroyImmediate(o);
        made.Clear();
    }

    // A 1 m trench along x at z = 10 (one stretch).
    int OneMetre(TrenchRules.Kind kind, float z = 10f)
    {
        var pts = new List<(float x, float z)> { (10f, z), (11f, z) };
        object t = E.GetMethod("AddTrench", Any).Invoke(works, new object[] { kind, pts });
        return (int)t.GetType().GetField("id").GetValue(t);
    }

    object Trench(int id) => E.GetMethod("TrenchById", Any).Invoke(works, new object[] { id });
    int SpoilId(int id) => (int)Trench(id).GetType().GetField("spoilPileId").GetValue(Trench(id));
    bool Dig(int id, int stretch) => (bool)E.GetMethod("DigStretch", Any).Invoke(works, new object[] { id, stretch });

    bool Fill(int id, int stretch, out string why)
    {
        var args = new object[] { id, stretch, null };
        bool ok = (bool)E.GetMethod("FillStretch", Any).Invoke(works, args);
        why = (string)args[2];
        return ok;
    }

    int TrenchCount => ((ICollection)E.GetProperty("Trenches", Any).GetValue(works)).Count;

    [Test]
    public void CableStretchGivesThreeDirtPipeFive()
    {
        int cable = OneMetre(TrenchRules.Kind.Cable, 8f), pipe = OneMetre(TrenchRules.Kind.Pipe, 20f);
        Assert.That(Dig(cable, 0), Is.True);
        Assert.That(Dig(pipe, 0), Is.True);
        Assert.That(spoils[SpoilId(cable)][Dirt], Is.EqualTo(3));
        Assert.That(spoils[SpoilId(pipe)][Dirt], Is.EqualTo(5));
        Assert.That(Dig(cable, 0), Is.False, "a dug stretch is not dug twice");
        Assert.That(SpoilId(cable), Is.Not.EqualTo(SpoilId(pipe)));
    }

    [Test]
    public void SpoilBankTakesStoneFirstAndAcceptsDirt()
    {
        object pile = Activator.CreateInstance(Game("WoodPileState"));
        pile.GetType().GetField("kind").SetValue(pile, Enum.Parse(Game("PileKind"), "TrenchSpoil"));
        MethodInfo accepts = pile.GetType().GetMethod("Accepts");
        Assert.That(accepts.Invoke(pile, new object[] { Dirt }), Is.EqualTo(true));
        Assert.That(accepts.Invoke(pile, new object[] { Stone }), Is.EqualTo(false));
        Assert.That(Game("WoodManager").GetMethod("IsStore").Invoke(null, new[] { Enum.Parse(Game("PileKind"), "TrenchSpoil") }), Is.EqualTo(false));
        // E takes as a Dirt Heap does (Stone, then Dirt), and the bank is not taken away when emptied while its trench is open.
        StringAssert.Contains("IsEarthHeap", Source("Scripts/World/WoodPile.cs"));
        StringAssert.Contains("PileKind.TrenchSpoil", Source("Scripts/Managers/WoodManager.cs"));
    }

    [Test]
    public void FillUsesBankThenPack()
    {
        int a = OneMetre(TrenchRules.Kind.Cable, 8f);
        Dig(a, 0);
        spoils[SpoilId(a)][Dirt] = 2;
        pack[Dirt] = 1;
        Assert.That(Fill(a, 0, out string why), Is.True, why);
        Assert.That(spoils[SpoilId(a)][Dirt], Is.EqualTo(0));
        Assert.That(pack[Dirt], Is.EqualTo(0));
        Assert.That(Fill(a, 0, out _), Is.False, "a filled stretch is not filled twice");

        int b = OneMetre(TrenchRules.Kind.Cable, 20f);
        Dig(b, 0);
        spoils[SpoilId(b)][Dirt] = 0;
        Assert.That(Fill(b, 0, out why), Is.False);
        Assert.That(why, Is.EqualTo("needs 3 Dirt"));
    }

    [Test]
    public void FillingWhileStandingInItLiftsThePlayerOut()
    {
        int a = OneMetre(TrenchRules.Kind.Pipe, 8f);
        Dig(a, 0);
        playerAt = new Vector3(10.5f, -0.8f, 8f);
        Assert.That(Fill(a, 0, out string why), Is.True, why);
        Assert.That(movedTo.HasValue, Is.True);
        Assert.That(movedTo.Value.y, Is.EqualTo(0.05f).Within(0.02f));

        // Someone standing well away is left where they are.
        int b = OneMetre(TrenchRules.Kind.Pipe, 20f);
        Dig(b, 0);
        movedTo = null;
        playerAt = new Vector3(4f, 0f, 4f);
        Fill(b, 0, out _);
        Assert.That(movedTo.HasValue, Is.False);
    }

    [Test]
    public void RidgeSettlesAndTrenchDisappears()
    {
        int a = OneMetre(TrenchRules.Kind.Cable, 8f);
        int laidOnly = OneMetre(TrenchRules.Kind.Cable, 20f);
        Dig(a, 0);
        int spoil = SpoilId(a);
        Fill(a, 0, out _);
        MethodInfo day = E.GetMethod("AdvanceDay", Any);
        for (int i = 0; i < 19; i++)
            day.Invoke(works, new object[] { false });
        Assert.That(TrenchCount, Is.EqualTo(2), "still settling at 19 days");
        day.Invoke(works, new object[] { false });
        Assert.That(TrenchCount, Is.EqualTo(1), "the settled trench is gone; the one never dug stays staked");
        Assert.That(Trench(laidOnly), Is.Not.Null);
        Assert.That(retired, Is.EquivalentTo(new[] { spoil }));
    }
}
