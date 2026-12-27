using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Terrain digging T2: GroundCuts opens holes in the play-time terrain copy for every dug site and cellar, and closes them again when the pile is gone.
// The game types are in the main assembly, which this test assembly cannot see, so they are reached by reflection. A small terrain is made here; the
// World scene is never opened.
public class GroundCutsTests
{
    static Type Find(string name) =>
        AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch (Exception) { return new Type[0]; } })
                 .First(t => t.Name == name);

    static Type Cuts => Find("GroundCuts");
    static Type PileState => Find("WoodPileState");
    static Type Kind => Find("PileKind");

    GameObject terrainObject, host;
    TerrainData source, copy;
    Component cuts;
    FieldInfo dataOf;
    object oldDataOf;

    [SetUp]
    public void SetUp()
    {
        source = new TerrainData { heightmapResolution = 33 };
        source.size = new Vector3(30f, 10f, 30f);
        terrainObject = Terrain.CreateTerrainGameObject(source);
        terrainObject.transform.position = new Vector3(-15f, 0f, -15f);
        host = new GameObject("GroundCutsTests");
        cuts = host.AddComponent(Cuts);
        cuts.GetType().GetField("terrain", BindingFlags.Public | BindingFlags.Instance).SetValue(cuts, terrainObject.GetComponent<Terrain>());
        // The play-time copy, as RuntimeTerrain makes it, without the scene's creek banks and tree prototypes.
        dataOf = Cuts.GetField("DataOf", BindingFlags.Public | BindingFlags.Static);
        oldDataOf = dataOf.GetValue(null);
        Func<Terrain, TerrainData> made = t =>
        {
            if (copy == null)
            {
                copy = UnityEngine.Object.Instantiate(t.terrainData);
                t.terrainData = copy;
            }
            return copy;
        };
        dataOf.SetValue(null, made);
    }

    [TearDown]
    public void TearDown()
    {
        if (dataOf != null)
            dataOf.SetValue(null, oldDataOf);
        UnityEngine.Object.DestroyImmediate(host);
        UnityEngine.Object.DestroyImmediate(terrainObject);
        if (copy != null)
            UnityEngine.Object.DestroyImmediate(copy);
        UnityEngine.Object.DestroyImmediate(source);
        copy = null;
    }

    static object Pile(int id, string kind, Vector3 at, float yaw, float dig)
    {
        object p = Activator.CreateInstance(PileState);
        PileState.GetField("id").SetValue(p, id);
        PileState.GetField("kind").SetValue(p, Enum.Parse(Kind, kind));
        PileState.GetField("position").SetValue(p, at);
        PileState.GetField("yaw").SetValue(p, yaw);
        PileState.GetField("digProgress").SetValue(p, dig);
        return p;
    }

    void Reconcile(params object[] piles)
    {
        IList list = (IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(PileState));
        foreach (object p in piles)
            list.Add(p);
        Cuts.GetMethod("Reconcile", new[] { list.GetType() }).Invoke(cuts, new object[] { list });
    }

    bool Solid(Vector3 world)
    {
        TerrainData d = copy != null ? copy : source;
        int res = d.holesResolution;
        float cell = d.size.x / res;
        int x = Mathf.FloorToInt((world.x + 15f) / cell), z = Mathf.FloorToInt((world.z + 15f) / cell);
        return d.GetHoles(x, z, 1, 1)[0, 0];
    }

    [Test]
    public void OpeningACutMakesHoles()
    {
        Reconcile(Pile(1, "RootCellarSite", Vector3.zero, 0f, 0.3f));
        Assert.That(Solid(new Vector3(0f, 0f, -2.5f)), Is.False, "the room is cut");
        Assert.That(Solid(new Vector3(0f, 0f, 4f)), Is.True, "outside the apron is ground");
        Assert.That(Solid(new Vector3(4f, 0f, 0f)), Is.True);
    }

    [Test]
    public void AnUndugSiteCutsNothing()
    {
        Reconcile(Pile(1, "RootCellarSite", Vector3.zero, 0f, 0f));
        Assert.That(Solid(new Vector3(0f, 0f, -2.5f)), Is.True);
    }

    [Test]
    public void AFinishedCellarKeepsItsCut()
    {
        Reconcile(Pile(1, "RootCellar", Vector3.zero, 0f, 1f));
        Assert.That(Solid(new Vector3(0f, 0f, -2.5f)), Is.False);
    }

    // Sunken pits (2026-12-26): the Saw Pit and Tanning Vat dig too; a Well and a Garden Bed still don't.
    [Test]
    public void TheCellarSawPitAndVatDig()
    {
        MethodInfo shapeOf = Cuts.GetMethod("ShapeOf");
        string Shape(string kind) => (string)shapeOf.Invoke(null, new[] { Enum.Parse(Kind, kind) });
        Assert.That(Shape("RootCellarSite"), Is.EqualTo("root_cellar"));
        Assert.That(Shape("RootCellar"), Is.EqualTo("root_cellar"));
        Assert.That(Shape("SawPitSite"), Is.EqualTo("saw_pit"));
        Assert.That(Shape("SawPit"), Is.EqualTo("saw_pit"));
        Assert.That(Shape("TanningVatSite"), Is.EqualTo("tanning_vat"));
        Assert.That(Shape("TanningVat"), Is.EqualTo("tanning_vat"));
        Assert.That(Shape("WellSite"), Is.EqualTo("well"), "the well's shaft since 2026-12-26");
        Assert.That(Shape("Well"), Is.EqualTo("well"));
        Assert.That(Shape("DrilledWell"), Is.Null);
        Reconcile(Pile(1, "WellSite", Vector3.zero, 0f, 0f), Pile(3, "GardenBed", new Vector3(-8f, 0f, 8f), 0f, 1f));
        Assert.That(Solid(Vector3.zero), Is.True, "a well marked out, not dug yet");
        Assert.That(Solid(new Vector3(-8f, 0f, 8f)), Is.True);
    }

    // The well's shaft (2026-12-26): it goes down to that well's own depth to water, an old well's to 4.5 m.
    static object Well(int id, string kind, Vector3 at, float dig, float depthToWater)
    {
        object p = Pile(id, kind, at, 0f, dig);
        PileState.GetField("depthToWater").SetValue(p, depthToWater);
        return p;
    }

    [Test]
    public void AWellDigsToItsOwnDepth()
    {
        Reconcile(Well(1, "WellSite", Vector3.zero, 0.5f, 6f));
        Assert.That(Solid(Vector3.zero), Is.False);
        Assert.That((float)Cuts.GetMethod("GroundY").Invoke(cuts, new object[] { Vector3.zero }), Is.EqualTo(-3f).Within(0.01f));
    }

    [Test]
    public void ABuiltOldWellOpensAt4Point5()
    {
        object well = Well(1, "Well", Vector3.zero, 0f, 0f);
        PileState.GetField("litres").SetValue(well, 80);
        PileState.GetField("contaminatedHours").SetValue(well, 2f);
        Reconcile(well);
        Assert.That(Solid(Vector3.zero), Is.False);
        Assert.That((float)Cuts.GetMethod("GroundY").Invoke(cuts, new object[] { Vector3.zero }), Is.EqualTo(-4.5f).Within(0.01f));
        Assert.That(Convert.ToSingle(PileState.GetField("litres").GetValue(well)), Is.EqualTo(80f), "its water stays");
        Assert.That(Convert.ToSingle(PileState.GetField("contaminatedHours").GetValue(well)), Is.EqualTo(2f));
    }

    [Test]
    public void TakingDownAWellSiteClosesTheGround()
    {
        object site = Well(5, "WellSite", Vector3.zero, 0.5f, 3f), heap = Pile(6, "DirtHeap", new Vector3(5f, 0f, 0f), 0f, 0f);
        PileState.GetField("jobCount").SetValue(heap, 5);
        Reconcile(site, heap);
        Assert.That(Solid(Vector3.zero), Is.False);
        Reconcile(heap);
        TerrainData d = copy;
        foreach (bool solid in d.GetHoles(0, 0, d.holesResolution, d.holesResolution))
            Assert.That(solid, Is.True);
    }

    [Test]
    public void BuiltPitsAndVatsOpenAtFullDepth()
    {
        object pit = Pile(1, "SawPit", new Vector3(-6f, 0f, 0f), 30f, 0f), vat = Pile(2, "TanningVat", new Vector3(6f, 0f, 6f), 0f, 0f);
        MethodInfo add = PileState.GetMethod("Add"), count = PileState.GetMethod("Count");
        add.Invoke(pit, new object[] { "log", 2, 0 });
        add.Invoke(vat, new object[] { "water", 3, 0 });
        Reconcile(pit, vat);
        MethodInfo ground = Cuts.GetMethod("GroundY");
        Assert.That(Solid(new Vector3(-6f, 0f, 0f)), Is.False, "the saw pit's trench is open");
        Assert.That(Solid(new Vector3(6f, 0f, 6f)), Is.False, "the vat's pit is open");
        Assert.That((float)ground.Invoke(cuts, new object[] { new Vector3(-6f, 0f, 0f) }), Is.EqualTo(-1.8f).Within(0.01f));
        Assert.That((float)ground.Invoke(cuts, new object[] { new Vector3(6f, 0f, 6f) }), Is.EqualTo(-0.8f).Within(0.01f));
        Assert.That((int)count.Invoke(pit, new object[] { "log" }), Is.EqualTo(2), "what was in it stays");
        Assert.That((int)count.Invoke(vat, new object[] { "water" }), Is.EqualTo(3));
    }

    [Test]
    public void AHalfDugSawPitOpensToItsDepth()
    {
        Reconcile(Pile(1, "SawPitSite", Vector3.zero, 0f, 0.5f));
        Assert.That(Solid(Vector3.zero), Is.False);
        Assert.That((float)Cuts.GetMethod("GroundY").Invoke(cuts, new object[] { Vector3.zero }), Is.EqualTo(-0.9f).Within(0.01f));
        Reconcile(Pile(1, "TanningVatSite", Vector3.zero, 0f, 0f));
        Assert.That(Solid(Vector3.zero), Is.True, "marked out, not dug yet");
    }

    [Test]
    public void TakingDownClosesTheGroundAndKeepsTheHeap()
    {
        object site = Pile(5, "SawPitSite", Vector3.zero, 0f, 0.5f), heap = Pile(6, "DirtHeap", new Vector3(5f, 0f, 0f), 0f, 0f);
        PileState.GetField("jobCount").SetValue(heap, 5);
        Reconcile(site, heap);
        Assert.That(Solid(Vector3.zero), Is.False);
        Reconcile(heap);
        TerrainData d = copy;
        foreach (bool solid in d.GetHoles(0, 0, d.holesResolution, d.holesResolution))
            Assert.That(solid, Is.True, "the ground closes over the pit");
        Assert.That((int)PileState.GetField("jobCount").GetValue(heap), Is.EqualTo(5), "the heap is still the site's");
    }

    [Test]
    public void RemovingThePileClosesTheGround()
    {
        Reconcile(Pile(1, "RootCellarSite", Vector3.zero, 0f, 0.3f));
        Reconcile();
        TerrainData d = copy;
        bool[,] all = d.GetHoles(0, 0, d.holesResolution, d.holesResolution);
        foreach (bool solid in all)
            Assert.That(solid, Is.True);
    }

    [Test]
    public void TwoCutsCloseIndependently()
    {
        object a = Pile(1, "RootCellarSite", new Vector3(-6f, 0f, 0f), 0f, 0.3f), b = Pile(2, "RootCellarSite", new Vector3(6f, 0f, 0f), 0f, 0.3f);
        Reconcile(a, b);
        Reconcile(b);
        Assert.That(Solid(new Vector3(-6f, 0f, -2.5f)), Is.True, "a's hole closed");
        Assert.That(Solid(new Vector3(6f, 0f, -2.5f)), Is.False, "b's hole still open");
    }

    [Test]
    public void TheAssetIsNeverTouched()
    {
        Reconcile(Pile(1, "RootCellarSite", Vector3.zero, 0f, 0.3f));
        bool[,] all = source.GetHoles(0, 0, source.holesResolution, source.holesResolution);
        foreach (bool solid in all)
            Assert.That(solid, Is.True);
    }

    [Test]
    public void InsideACutAndItsFloor()
    {
        Reconcile(Pile(1, "RootCellar", Vector3.zero, 0f, 1f));
        MethodInfo inside = Cuts.GetMethod("IsInsideCut"), ground = Cuts.GetMethod("GroundY");
        Assert.That((bool)inside.Invoke(cuts, new object[] { new Vector3(0f, 0f, -2.5f) }), Is.True);
        Assert.That((bool)inside.Invoke(cuts, new object[] { new Vector3(0f, 0f, 4f) }), Is.False);
        Assert.That((float)ground.Invoke(cuts, new object[] { new Vector3(0f, 0f, -2.5f) }), Is.EqualTo(-1.8f).Within(0.01f), "the room floor");
    }

    [Test]
    public void BuriedPointIsLiftedToTheGround()
    {
        MethodInfo lift = Cuts.GetMethod("LiftOut", BindingFlags.Public | BindingFlags.Static);
        Assert.That(((Vector3)lift.Invoke(null, new object[] { new Vector3(0f, 2f, 0f), 5f, false })).y, Is.EqualTo(5.05f).Within(1e-4f));
        Assert.That(((Vector3)lift.Invoke(null, new object[] { new Vector3(0f, 2f, 0f), 5f, true })).y, Is.EqualTo(2f));
        Assert.That(((Vector3)lift.Invoke(null, new object[] { new Vector3(0f, 6f, 0f), 5f, false })).y, Is.EqualTo(6f), "above the ground stays put");
    }
}
