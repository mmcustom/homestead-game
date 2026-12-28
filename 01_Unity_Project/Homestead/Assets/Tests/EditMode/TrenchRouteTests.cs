using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

// Auto-routed conduit trenches (2026-12-28, docs/superpowers/specs/2026-12-28-auto-routed-conduit-trench-design.md): Earthworks routes a cable trench
// between two buildings' panels, ends it 1.2 m out from each, lets it run beside another trench near a building they share, and remembers its two
// panels so laying the conduit uses them. Game types by reflection, as TrenchConduitTests.
public class TrenchRouteTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp");
    static Type E => Game("Earthworks");

    const int Shed = 1, Barn = 2;
    // The shed: 4 x 4 at (10, 30). The barn: 6 x 8 at (30, 30), its panel just inside its west wall (x 27).
    static readonly Dictionary<int, (bool exists, float cx, float cz, float halfX, float halfZ, float yaw)> boxes =
        new Dictionary<int, (bool, float, float, float, float, float)>();
    bool barnPanel, barnHasRun;

    readonly List<Object> made = new List<Object>();
    readonly List<(FieldInfo f, object v)> statics = new List<(FieldInfo, object)>();
    object oldInstance;
    Component works;
    Terrain terrain;

    void Swap(string field, object value)
    {
        FieldInfo f = E.GetField(field, Any);
        Assert.That(f, Is.Not.Null, field);
        statics.Add((f, f.GetValue(null)));
        f.SetValue(null, value);
    }

    static int NearOf(Vector3 at, float reach, int id)
    {
        var b = boxes[id];
        return b.exists && UtilityRules.WallDistance(b.cx, b.cz, b.halfX, b.halfZ, b.yaw, at.x, at.z) <= reach ? id : 0;
    }

    [SetUp]
    public void SetUp()
    {
        boxes.Clear();
        boxes[Shed] = (true, 10f, 30f, 2f, 2f, 0f);
        boxes[Barn] = (true, 30f, 30f, 3f, 4f, 0f);
        barnPanel = true;
        barnHasRun = false;
        var data = new TerrainData { heightmapResolution = 33, size = new Vector3(64f, 60f, 64f) };
        var untouched = new TerrainData { heightmapResolution = 33, size = new Vector3(64f, 60f, 64f) };
        made.Add(data); made.Add(untouched);
        var tgo = new GameObject("Test Terrain");
        made.Add(tgo);
        terrain = tgo.AddComponent<Terrain>();
        terrain.terrainData = data;
        Swap("DataOf", (Func<Terrain, TerrainData>)(t => t.terrainData));
        Swap("OriginalOf", (Func<Terrain, TerrainData>)(t => untouched));
        Swap("ShedNear", (Func<Vector3, float, int>)((at, reach) => NearOf(at, reach, Shed)));
        Swap("FedNear", (Func<Vector3, float, int>)((at, reach) => NearOf(at, reach, Barn) != 0 ? (barnPanel ? Barn : -Barn) : 0));
        Swap("HasRunTo", (Func<int, bool>)(id => id == Barn && barnHasRun));
        Swap("CanFeed", (Func<int, bool>)(id => true));
        Swap("NameOf", (Func<int, string>)(id => id == Shed ? "Power Shed" : "Pole Barn"));
        Swap("IsShed", (Func<int, bool>)(id => id == Shed));
        Swap("BoxOfPile", (Func<int, (bool, float, float, float, float, float)>)(id => boxes.TryGetValue(id, out var b) ? b : (false, 0f, 0f, 0f, 0f, 0f)));
        Swap("PanelSpot", (Func<int, (bool, float, float)>)(id => id == Barn && barnPanel ? (true, 27.2f, 30f) : (false, 0f, 0f)));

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

    static List<(float x, float z)> Pts(params float[] xz)
    {
        var list = new List<(float x, float z)>();
        for (int i = 0; i < xz.Length; i += 2)
            list.Add((xz[i], xz[i + 1]));
        return list;
    }

    object AddRouted(List<(float x, float z)> pts, int from, int to) =>
        E.GetMethod("AddRoutedTrench", Any).Invoke(works, new object[] { TrenchRules.Kind.Cable, pts, from, to });

    object AddPlain(List<(float x, float z)> pts) => E.GetMethod("AddTrench", Any).Invoke(works, new object[] { TrenchRules.Kind.Cable, pts });

    static int Field(object t, string name) => (int)t.GetType().GetField(name).GetValue(t);

    bool RunEnds(object t, out int source, out int target)
    {
        var args = new object[] { t, 0, 0 };
        bool ok = (bool)E.GetMethod("RunEnds", Any).Invoke(works, args);
        source = (int)args[1];
        target = (int)args[2];
        return ok;
    }

    List<(float x, float z)> Route(int from, int to, out string why)
    {
        var args = new object[] { from, to, null };
        var p = (List<(float x, float z)>)E.GetMethod("RouteBetween", Any).Invoke(works, args);
        why = (string)args[2];
        return p;
    }

    string RoutedProblem(List<(float x, float z)> p, int from, int to) =>
        (string)E.GetMethod("RoutedLayoutProblem", Any).Invoke(works, new object[] { TrenchRules.Kind.Cable, p, from, to });

    static float Wall(int id, (float x, float z) p)
    {
        var b = boxes[id];
        return UtilityRules.WallDistance(b.cx, b.cz, b.halfX, b.halfZ, b.yaw, p.x, p.z);
    }

    [Test]
    public void RoutedTrenchRecordsItsPanels()
    {
        AddRouted(Pts(13.2f, 30f, 25.8f, 30f), Shed, Barn);
        Type saveable = E.GetInterface("ISaveable");
        string json = JsonUtility.ToJson(saveable.GetMethod("CaptureState").Invoke(works, null));
        var go = new GameObject("Earthworks 2");
        made.Add(go);
        Component fresh = go.AddComponent(E);
        E.GetField("terrain", Any).SetValue(fresh, terrain);
        saveable.GetMethod("RestoreState").Invoke(fresh, new object[] { json });
        object t = ((IList)E.GetProperty("Trenches", Any).GetValue(fresh))[0];
        Assert.That(Field(t, "plannedFrom"), Is.EqualTo(Shed));
        Assert.That(Field(t, "plannedTo"), Is.EqualTo(Barn));
    }

    [Test]
    public void RunEndsUsesTheRecordedPanels()
    {
        object t = AddRouted(Pts(0f, 55f, 10f, 55f), Shed, Barn);   // its ends near neither building
        Assert.That(RunEnds(t, out int source, out int target), Is.True);
        Assert.That(source, Is.EqualTo(Shed));
        Assert.That(target, Is.EqualTo(Barn));
        barnPanel = false;
        Assert.That(RunEnds(t, out _, out target), Is.True);
        Assert.That(target, Is.EqualTo(-Barn), "no panel yet: negative, as by its ends");
    }

    [Test]
    public void RunEndsFallsBackWhenABuildingIsGone()
    {
        object t = AddRouted(Pts(0f, 55f, 10f, 55f), Shed, Barn);
        boxes[Shed] = (false, 0f, 0f, 0f, 0f, 0f);
        Assert.That(RunEnds(t, out _, out _), Is.False, "by its ends, which join nothing");
        object byEnds = AddRouted(Pts(13.2f, 50f, 13.2f, 30f, 25.8f, 30f), Shed, Barn);
        boxes[Shed] = (true, 10f, 30f, 2f, 2f, 0f);
        Assert.That(RunEnds(byEnds, out int s, out int g), Is.True);
        Assert.That((s, g), Is.EqualTo((Shed, Barn)));
    }

    [Test]
    public void ASourceWithoutPowerFeedsNothing()
    {
        object t = AddRouted(Pts(0f, 55f, 10f, 55f), Barn, Shed);   // the barn has no run of its own
        Assert.That(RunEnds(t, out _, out _), Is.False);
    }

    [Test]
    public void RouteBetweenTwoBuildingsIsLayable()
    {
        var p = Route(Shed, Barn, out string why);
        Assert.That(p, Is.Not.Null, why);
        Assert.That(Wall(Shed, p[0]), Is.EqualTo(UtilityRules.TrenchEndOut).Within(0.05f), "starts 1.2 m out from the shed");
        Assert.That(Wall(Barn, p[p.Count - 1]), Is.EqualTo(UtilityRules.TrenchEndOut).Within(0.05f), "ends 1.2 m out from the barn");
        Assert.That(p[p.Count - 1].x, Is.LessThan(27f), "on the barn's west side, by its panel");
        Assert.That(RoutedProblem(p, Shed, Barn), Is.Null);
    }

    [Test]
    public void RouteNeedsTheTargetsPanel()
    {
        barnPanel = false;
        Assert.That(Route(Shed, Barn, out string why), Is.Null);
        Assert.That(why, Is.EqualTo(UtilityRules.NoPanel("Pole Barn")));
    }

    [Test]
    public void RouteGoesAroundABuildingInTheWay()
    {
        boxes[3] = (true, 20f, 30f, 2f, 3f, 0f);   // a building on the straight line between them
        Swap("BuiltAt", (Func<float, float, bool>)((x, z) => UtilityRules.WallDistance(20f, 30f, 2f, 3f, 0f, x, z) < 0.6f));
        var p = Route(Shed, Barn, out string why);
        Assert.That(p, Is.Not.Null, why);
        Assert.That(p.Count, Is.GreaterThan(2));
        for (int i = 1; i < p.Count; i++)
            for (float f = 0f; f <= 1f; f += 0.02f)
                Assert.That(UtilityRules.WallDistance(20f, 30f, 2f, 3f, 0f, Mathf.Lerp(p[i - 1].x, p[i].x, f), Mathf.Lerp(p[i - 1].z, p[i].z, f)),
                            Is.GreaterThanOrEqualTo(0.6f));
    }

    [Test]
    public void RouteGoesBesideAnotherTrenchNearTheSharedBuilding()
    {
        AddPlain(Pts(25.5f, 31.5f, 25.5f, 45f));   // another trench leaving the barn's west wall northward, 1.5 m from where this one ends
        var p = Route(Shed, Barn, out string why);
        Assert.That(p, Is.Not.Null, why);
        Assert.That(RoutedProblem(p, Shed, Barn), Is.Null);
        Assert.That((string)E.GetMethod("TrenchLayoutProblem", Any).Invoke(works, new object[] { TrenchRules.Kind.Cable, p }),
                    Is.EqualTo(TrenchRules.CrossesATrench), "only the routed check waives the keep-apart at the barn");
    }

    // Review I2: a second trench from the shed toward the same side doesn't start on the first one; side by side keeps 0.9 m (two trench widths).
    [Test]
    public void ASecondTrenchFromTheShedStartsBesideTheFirst()
    {
        var first = Route(Shed, Barn, out string why);
        Assert.That(first, Is.Not.Null, why);
        AddRouted(first, Shed, Barn);
        boxes[4] = (true, 42f, 30f, 2f, 2f, 0f);   // behind the barn, so the shed's nearest wall spot is the same
        Swap("PanelSpot", (Func<int, (bool, float, float)>)(id =>
            id == Barn ? (true, 27.2f, 30f) : id == 4 ? (true, 40.2f, 30f) : (false, 0f, 0f)));
        var second = Route(Shed, 4, out why);
        Assert.That(second, Is.Not.Null, why);
        float apart = (float)E.GetMethod("DistanceToTrenchLine", Any).Invoke(works, new object[] { second[0].x, second[0].z, -1 });
        Assert.That(apart, Is.GreaterThanOrEqualTo(0.9f - 1e-3f), "its start is beside the first trench, not on it");
        for (int i = 1; i < second.Count; i++)
            for (float f = 0f; f <= 1f; f += 0.02f)
                Assert.That((float)E.GetMethod("DistanceToTrenchLine", Any).Invoke(works, new object[] {
                    Mathf.Lerp(second[i - 1].x, second[i].x, f), Mathf.Lerp(second[i - 1].z, second[i].z, f), -1 }),
                    Is.GreaterThanOrEqualTo(0.9f - 1e-3f), "and never closer than 0.9 m along the way");
    }

    // Review I3: buildings too close for a trench between them say so.
    [Test]
    public void BuildingsTooCloseSaySo()
    {
        boxes[Barn] = (true, 15.5f, 30f, 3f, 4f, 0f);   // its west wall 0.5 m from the shed's east wall
        Swap("PanelSpot", (Func<int, (bool, float, float)>)(id => id == Barn ? (true, 12.7f, 30f) : (false, 0f, 0f)));
        Assert.That(Route(Shed, Barn, out string why), Is.Null);
        Assert.That(why, Is.EqualTo(E.GetField("TooClose", Any).GetValue(null)));
        StringAssert.Contains("Build tab", why);
    }

    // Review I5: a trench laid out by hand to the building counts as staked too.
    [Test]
    public void AHandLaidTrenchToTheBuildingCountsAsStaked()
    {
        AddPlain(Pts(13.2f, 30f, 25.8f, 30f));
        Assert.That(E.GetMethod("TrenchStakedTo", Any).Invoke(works, new object[] { Barn }), Is.Not.Null);
    }

    [Test]
    public void StakedToFindsAnUnlaidTrench()
    {
        MethodInfo stakedTo = E.GetMethod("TrenchStakedTo", Any);
        Assert.That(stakedTo.Invoke(works, new object[] { Barn }), Is.Null);
        object t = AddRouted(Pts(13.2f, 30f, 25.8f, 30f), Shed, Barn);
        Assert.That(stakedTo.Invoke(works, new object[] { Barn }), Is.SameAs(t));
        t.GetType().GetField("laid").SetValue(t, "conduit");
        Assert.That(stakedTo.Invoke(works, new object[] { Barn }), Is.Null, "once laid it is the run, not a staked trench");
    }
}
