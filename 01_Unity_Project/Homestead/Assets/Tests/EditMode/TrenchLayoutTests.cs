using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

// Trenches T7: laid out from the Build tab (cable or pipe), kept and saved by Earthworks as a line, refused across anything built or water, taken up
// before it is dug, and the line kept free of free digging. Game types by reflection; TrenchRules (Homestead.Economy) directly.
public class TrenchLayoutTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp");
    static Type E => Game("Earthworks");
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));

    readonly List<Object> made = new List<Object>();
    readonly List<(FieldInfo f, object v)> statics = new List<(FieldInfo, object)>();
    object oldInstance;
    Component works;
    Terrain terrain;

    void Swap(Type t, string field, object value)
    {
        FieldInfo f = t.GetField(field, Any);
        statics.Add((f, f.GetValue(null)));
        f.SetValue(null, value);
    }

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
        works = NewEarthworks();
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

    Component NewEarthworks()
    {
        var go = new GameObject("Earthworks");
        made.Add(go);
        Component c = go.AddComponent(E);
        E.GetField("terrain", Any).SetValue(c, terrain);
        return c;
    }

    static List<(float x, float z)> Pts(params float[] xz)
    {
        var list = new List<(float x, float z)>();
        for (int i = 0; i < xz.Length; i += 2)
            list.Add((xz[i], xz[i + 1]));
        return list;
    }

    static object Add(Component w, TrenchRules.Kind kind, List<(float x, float z)> points) =>
        E.GetMethod("AddTrench", Any).Invoke(w, new object[] { kind, points });

    static int Count(Component w) => ((ICollection)E.GetProperty("Trenches", Any).GetValue(w)).Count;

    static string Problem(Component w, TrenchRules.Kind kind, List<(float x, float z)> points) =>
        (string)E.GetMethod("TrenchLayoutProblem", Any).Invoke(w, new object[] { kind, points });

    // Playtest A (Mike, 2026-12-27): "E does nothing on the trench stake". E says how far along the trench is and what comes next.
    [Test]
    public void TheStakeTellsTheTrenchsStateOnE()
    {
        MethodInfo status = Game("TrenchStake").GetMethod("StatusFor", Any);
        string Say(string kind, float total, float dug, float filled, bool laid) => (string)status.Invoke(null, new object[] { kind, total, dug, filled, laid, false });
        string fresh = Say("cable", 12f, 0f, 0f, false);
        StringAssert.Contains("Cable trench, 12 m", fresh);
        StringAssert.Contains("Shovel", fresh);
        string part = Say("cable", 12f, 4f, 0f, false);
        StringAssert.Contains("4 of 12 m dug", part);
        string dug = Say("pipe", 12f, 12f, 0f, false);
        StringAssert.Contains("all dug", dug);
        StringAssert.Contains("conduit", dug);
        StringAssert.Contains("E on a stake", dug, "says how to lay it");
        string filling = Say("cable", 12f, 12f, 5f, true);
        StringAssert.Contains("5 of 12 m filled", filling);
    }

    // Mike, 2026-12-28: "i can't get a green ghost at all" - the aim only took bare terrain, so dug ground, cuts and the homesteader's own colliders
    // read as "aim at the ground". Any hit on or within 0.2 m of the terrain's surface counts, and the homesteader is looked through.
    [Test]
    public void AimCountsAnythingAtTheGroundsSurface()
    {
        Type layout = Game("TrenchLayout");
        Assert.That((float)layout.GetField("GroundTolerance", Any).GetValue(null), Is.EqualTo(0.2f));
        MethodInfo isGround = layout.GetMethod("IsGroundHit", Any);
        Assert.That(isGround.Invoke(null, new object[] { 10.1f, 10f }), Is.True);
        Assert.That(isGround.Invoke(null, new object[] { 9.85f, 10f }), Is.True, "just below, on dug ground");
        Assert.That(isGround.Invoke(null, new object[] { 10.5f, 10f }), Is.False, "a wall or a fence, above the ground");
        string src = Source("Scripts/Player/TrenchLayout.cs");
        StringAssert.Contains("Physics.RaycastAll(", src);
        StringAssert.Contains("IsGroundHit(", src);
    }

    [Test]
    public void TwoBuildEntries()
    {
        string screen = Source("Scripts/UI/CraftingScreen.cs");
        StringAssert.Contains("\"Trench (cable, 0.6 m)\"", screen);
        StringAssert.Contains("\"Trench (pipe, 1.0 m)\"", screen);
        StringAssert.Contains("TrenchLayout.Begin(", screen);
        StringAssert.Contains("TrenchLayout.Active", Source("Scripts/Player/PlacementMode.cs"), "Esc cancels the layout instead of pausing");
    }

    [Test]
    public void AddTrenchSavesAndRestores()
    {
        Add(works, TrenchRules.Kind.Pipe, Pts(5, 5, 5, 12, 11, 12));
        Assert.That(Count(works), Is.EqualTo(1));
        Type saveable = E.GetInterface("ISaveable");
        string json = JsonUtility.ToJson(saveable.GetMethod("CaptureState").Invoke(works, null));
        Component fresh = NewEarthworks();
        saveable.GetMethod("RestoreState").Invoke(fresh, new object[] { json });
        Assert.That(Count(fresh), Is.EqualTo(1));
        object t = ((IList)E.GetProperty("Trenches", Any).GetValue(fresh))[0];
        Type save = t.GetType();
        Assert.That((int)save.GetField("kind").GetValue(t), Is.EqualTo((int)TrenchRules.Kind.Pipe));
        Assert.That(((IList)save.GetField("xs").GetValue(t)).Count, Is.EqualTo(3));
        Assert.That(((IList)save.GetField("dug").GetValue(t)).Count, Is.EqualTo(TrenchRules.Stretches(Pts(5, 5, 5, 12, 11, 12)).Count), "a dug flag per stretch");
    }

    [Test]
    public void LayoutRejectsAStructureAndAWaterCrossing()
    {
        var built = GameObject.CreatePrimitive(PrimitiveType.Cube);
        made.Add(built);
        built.transform.position = new Vector3(8f, 0f, 10f);
        built.AddComponent(Game("PlacedStructure"));
        Physics.SyncTransforms();
        Assert.That(Problem(works, TrenchRules.Kind.Cable, Pts(4, 10, 12, 10)), Is.EqualTo(TrenchRules.SomethingBuilt));
        Assert.That(Problem(works, TrenchRules.Kind.Cable, Pts(4, 20, 12, 20)), Is.Null, "clear ground");

        int water = LayerMask.NameToLayer("Water");
        Assume.That(water, Is.GreaterThanOrEqualTo(0), "the project has a Water layer");
        var pond = GameObject.CreatePrimitive(PrimitiveType.Cube);
        made.Add(pond);
        pond.layer = water;
        pond.transform.position = new Vector3(20f, 0f, 4f);
        pond.transform.localScale = new Vector3(2f, 0.2f, 2f);
        Physics.SyncTransforms();
        Assert.That(Problem(works, TrenchRules.Kind.Cable, Pts(20, 0, 20, 8)), Is.EqualTo(TrenchRules.NearWater));
    }

    [Test]
    public void ATrenchMayNotCrossAnother()
    {
        Add(works, TrenchRules.Kind.Cable, Pts(10, 2, 10, 14));
        Assert.That(Problem(works, TrenchRules.Kind.Cable, Pts(4, 8, 16, 8)), Is.EqualTo(TrenchRules.CrossesATrench));
    }

    [Test]
    public void RemoveUndugTrench()
    {
        object t = Add(works, TrenchRules.Kind.Cable, Pts(5, 5, 5, 9));
        E.GetMethod("RemoveTrench", Any).Invoke(works, new object[] { (int)t.GetType().GetField("id").GetValue(t) });
        Assert.That(Count(works), Is.EqualTo(0));
    }

    [Test]
    public void TheTrenchLineIsNoPlaceForFreeDigging()
    {
        Add(works, TrenchRules.Kind.Cable, Pts(10, 2, 10, 14));
        MethodInfo why = Game("EarthworksBlockers").GetMethod("Why", Any);
        Assert.That(why.Invoke(null, new object[] { new Vector3(11f, 0f, 8f), terrain }), Is.EqualTo(DirtRules.OnTrenchLine));
        Assert.That(why.Invoke(null, new object[] { new Vector3(14f, 0f, 8f), terrain }), Is.Null);
    }

    [Test]
    public void PileKindAppended()
    {
        string[] names = Enum.GetNames(Game("PileKind"));
        Assert.That(names[names.Length - 1], Is.EqualTo("TrenchSpoil"), "new kinds go on the end, so saves keep their numbers");
    }
}
