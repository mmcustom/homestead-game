using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Trenches T6: GroundCuts takes cuts from outside the piles (a trench's dug stretches, from Earthworks), opens their hole cells, blocks and covers them
// like a pit's, and gives their floor's height along a sloped end. Reached by reflection, on a small terrain, as GroundCutsTests.
public class GroundCutsTrenchTests
{
    static Type Find(string name) =>
        AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch (Exception) { return new Type[0]; } })
                 .First(t => t.FullName == name);

    static Type Cuts => Find("GroundCuts");
    static Type External => Find("GroundCuts+ExternalCut");
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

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
        host = new GameObject("GroundCutsTrenchTests");
        cuts = host.AddComponent(Cuts);
        Cuts.GetField("terrain", Any).SetValue(cuts, terrainObject.GetComponent<Terrain>());
        dataOf = Cuts.GetField("DataOf", Any);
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
        dataOf.SetValue(null, oldDataOf);
        UnityEngine.Object.DestroyImmediate(host);
        UnityEngine.Object.DestroyImmediate(terrainObject);
        if (copy != null)
            UnityEngine.Object.DestroyImmediate(copy);
        UnityEngine.Object.DestroyImmediate(source);
        copy = null;
    }

    static object Cut(Vector3 origin, Func<float, float> floorY)
    {
        object c = Activator.CreateInstance(External);
        External.GetField("origin").SetValue(c, origin);
        External.GetField("yaw").SetValue(c, 0f);
        External.GetField("dug").SetValue(c, new[] { new CutRect(-0.225f, 0.225f, -0.5f, 0.5f) });
        External.GetField("rects").SetValue(c, new[] { new CutRect(-0.925f, 0.925f, -1.2f, 1.2f) });
        External.GetField("apron").SetValue(c, new CutRect(-1.6f, 1.6f, -1.87f, 1.87f));
        External.GetField("floorY").SetValue(c, floorY);
        return c;
    }

    void Set(string owner, params object[] list)
    {
        var typed = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(External));
        foreach (object c in list)
            typed.Add(c);
        Cuts.GetMethod("SetExternal", Any).Invoke(cuts, new object[] { owner, typed });
        var noPiles = Activator.CreateInstance(typeof(List<>).MakeGenericType(Find("WoodPileState")));
        Cuts.GetMethod("Reconcile", new[] { noPiles.GetType() }).Invoke(cuts, new[] { noPiles });
    }

    int OpenCells
    {
        get
        {
            object cells = Cuts.GetProperty("OpenCells").GetValue(cuts);
            return (int)cells.GetType().GetProperty("Count").GetValue(cells);
        }
    }
    bool Inside(Vector3 at) => (bool)Cuts.GetMethod("IsInsideCut", Any).Invoke(cuts, new object[] { at });
    bool Covered(Vector3 at) => (bool)Cuts.GetMethod("IsCovered", Any).Invoke(cuts, new object[] { at });
    float GroundY(Vector3 at) => (float)Cuts.GetMethod("GroundY", Any).Invoke(cuts, new object[] { at });

    [Test]
    public void ExternalCutOpensItsCells()
    {
        Set("trenches", Cut(Vector3.zero, z => -1f));
        Assert.That(OpenCells, Is.GreaterThan(0));
    }

    [Test]
    public void ExternalCutBlocksAndCovers()
    {
        Set("trenches", Cut(Vector3.zero, z => -1f));
        Assert.That(Inside(Vector3.zero), Is.True, "in the trench");
        Assert.That(Inside(new Vector3(1.2f, 0f, 0f)), Is.False, "beside it");
        Assert.That(Covered(new Vector3(1.2f, 0f, 0f)), Is.True, "on its dirt apron");
        Assert.That(Covered(new Vector3(4f, 0f, 0f)), Is.False);
    }

    [Test]
    public void GroundYFollowsTheRamp()
    {
        Set("trenches", Cut(new Vector3(0f, 2f, 0f), z => -(z + 0.5f)));
        Assert.That(GroundY(new Vector3(0f, 0f, 0.4f)), Is.EqualTo(2f - 0.9f).Within(1e-4f));
        Assert.That(GroundY(new Vector3(0f, 0f, -0.45f)), Is.EqualTo(2f - 0.05f).Within(1e-4f));
    }

    [Test]
    public void ReplacingAnOwnersCutsClosesTheOld()
    {
        Set("trenches", Cut(new Vector3(5f, 0f, 5f), z => -1f));
        Assert.That(OpenCells, Is.GreaterThan(0));
        Set("trenches");
        Assert.That(OpenCells, Is.EqualTo(0));
    }
}
