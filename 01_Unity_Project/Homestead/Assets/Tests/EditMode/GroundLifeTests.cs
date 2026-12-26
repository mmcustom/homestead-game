using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Terrain digging, Task 7 (2026-12-24, docs/superpowers/specs/2026-12-24-terrain-digging-design.md): what lives on the ground (tall grass, forage, loose
// stones) is hidden inside an open cut and comes back when it closes; what walks on it (wild animals, free-range birds and goats, rabbits, the cart) keeps
// out of the hole, and a carcass settles on its floor. The game types are in the main assembly, so they are reached by reflection; a small terrain is made
// here, as in GroundCutsTests.
public class GroundLifeTests
{
    static Type Find(string name) =>
        AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch (Exception) { return new Type[0]; } })
                 .First(t => t.Name == name);

    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    static Type Cuts => Find("GroundCuts");

    GameObject terrainObject, host;
    TerrainData source, copy;
    Component cuts;
    FieldInfo dataOf;
    object oldDataOf, oldInstance;
    PropertyInfo instance;
    readonly System.Collections.Generic.List<GameObject> made = new System.Collections.Generic.List<GameObject>();

    [SetUp]
    public void SetUp()
    {
        source = new TerrainData { heightmapResolution = 33 };
        source.size = new Vector3(30f, 10f, 30f);
        terrainObject = Terrain.CreateTerrainGameObject(source);
        terrainObject.transform.position = new Vector3(-15f, 0f, -15f);
        host = new GameObject("GroundLifeTests");
        cuts = host.AddComponent(Cuts);
        Cuts.GetField("terrain", BindingFlags.Public | BindingFlags.Instance).SetValue(cuts, terrainObject.GetComponent<Terrain>());
        dataOf = Cuts.GetField("DataOf", BindingFlags.Public | BindingFlags.Static);
        oldDataOf = dataOf.GetValue(null);
        Func<Terrain, TerrainData> copyOf = t =>
        {
            if (copy == null)
            {
                copy = UnityEngine.Object.Instantiate(t.terrainData);
                t.terrainData = copy;
            }
            return copy;
        };
        dataOf.SetValue(null, copyOf);
        instance = Cuts.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
        oldInstance = instance.GetValue(null);
        instance.SetValue(null, cuts); // Awake doesn't run in edit mode
    }

    [TearDown]
    public void TearDown()
    {
        instance?.SetValue(null, oldInstance);
        if (dataOf != null)
            dataOf.SetValue(null, oldDataOf);
        foreach (GameObject go in made)
            if (go != null)
                UnityEngine.Object.DestroyImmediate(go);
        made.Clear();
        UnityEngine.Object.DestroyImmediate(host);
        UnityEngine.Object.DestroyImmediate(terrainObject);
        if (copy != null)
            UnityEngine.Object.DestroyImmediate(copy);
        UnityEngine.Object.DestroyImmediate(source);
        copy = null;
    }

    static object Cellar(Vector3 at)
    {
        Type state = Find("WoodPileState");
        object p = Activator.CreateInstance(state);
        state.GetField("id").SetValue(p, 7);
        state.GetField("kind").SetValue(p, Enum.Parse(Find("PileKind"), "RootCellar"));
        state.GetField("position").SetValue(p, at);
        state.GetField("yaw").SetValue(p, 0f);
        return p;
    }

    void Reconcile(params object[] piles)
    {
        IList list = (IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(Find("WoodPileState")));
        foreach (object p in piles)
            list.Add(p);
        Cuts.GetMethods().First(m => m.Name == "Reconcile" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == list.GetType())
            .Invoke(cuts, new object[] { list });
    }

    GameObject Grass(Vector3 at, bool active)
    {
        var go = new GameObject("Tall Grass");
        go.transform.position = at;
        go.AddComponent(Find("TallGrass"));
        go.SetActive(active);
        made.Add(go);
        return go;
    }

    [Test]
    public void GrassInACutIsHiddenAndComesBack()
    {
        GameObject inCut = Grass(new Vector3(0f, 0f, -1f), true);      // the cellar's room (local z -2)
        GameObject harvested = Grass(new Vector3(0.3f, 0f, -1.5f), false); // cut by the homesteader before: stays hidden
        GameObject outside = Grass(new Vector3(8f, 0f, 8f), true);
        Reconcile(Cellar(new Vector3(0f, 0f, 1f)));
        Assert.That(inCut.activeSelf, Is.False, "hidden while the cut is open");
        Assert.That(outside.activeSelf, Is.True);
        Reconcile();
        Assert.That(inCut.activeSelf, Is.True, "back when the cut closes");
        Assert.That(harvested.activeSelf, Is.False, "the harvest's own hiding wins");
        Assert.That(outside.activeSelf, Is.True);
    }

    [Test]
    public void FreeRangeBirdsAvoidCuts()
    {
        Reconcile(Cellar(new Vector3(0f, 0f, 1f)));
        MethodInfo open = Find("FreeRangeRoam").GetMethod("OpenGround", BindingFlags.Public | BindingFlags.Static);
        Assert.That((bool)open.Invoke(null, new object[] { new Vector3(0f, 0f, -1f), new Vector3(10f, 0f, 10f), false }), Is.False, "in the room");
        Assert.That((bool)open.Invoke(null, new object[] { new Vector3(0f, 0f, 1.5f), new Vector3(10f, 0f, 10f), false }), Is.False, "on the steps");
        Assert.That((bool)open.Invoke(null, new object[] { new Vector3(9f, 0f, 9f), new Vector3(10f, 0f, 10f), false }), Is.True, "out on the grass");
    }

    [Test]
    public void BlocksIsFalseWithNoCutOpen()
    {
        MethodInfo blocks = Cuts.GetMethod("Blocks", BindingFlags.Public | BindingFlags.Static);
        Assert.That((bool)blocks.Invoke(null, new object[] { new Vector3(0f, 0f, -1f) }), Is.False);
        Reconcile(Cellar(new Vector3(0f, 0f, 1f)));
        Assert.That((bool)blocks.Invoke(null, new object[] { new Vector3(0f, 0f, -1f) }), Is.True);
    }

    [Test]
    public void AnimalsTurnAwayFromCuts()
    {
        string animal = SourceText("Scripts/Wildlife/Animal.cs");
        Assert.That(animal, Does.Contain("GroundCuts.Blocks(next)"), "MoveToward: a step into a cut is not taken");
        Assert.That(animal, Does.Contain("GroundCuts.Blocks(candidate)"), "no wander target in a cut");
        Assert.That(SourceText("Scripts/World/RabbitHerd.cs"), Does.Contain("GroundCuts.Blocks("));
        Assert.That(SourceText("Scripts/World/GoatHerd.cs"), Does.Contain("FreeRangeRoam.OpenGround("), "goats pick their spots through OpenGround");
    }

    [Test]
    public void CartsStopAtCuts()
    {
        Assert.That(SourceText("Scripts/Player/CartHandler.cs"), Does.Contain("GroundCuts.Blocks("));
    }

    [Test]
    public void CarcassesSettleOnTheFloor()
    {
        Assert.That(SourceText("Scripts/Wildlife/Carcass.cs"), Does.Contain("GroundCuts.Instance.GroundY("));
    }
}
