using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

// Free Shovel digging with the Shovel: where it may dig (not under or beside anything built, not by a tree or water), the words that say why not, and
// the Shovel's dig and R heap paths through Earthworks. Game types are reached by reflection; DirtRules (Homestead.Economy) directly.
public class FreeDiggingTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp");
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));
    static string Why(Vector3 at, Terrain t = null) => (string)Game("EarthworksBlockers").GetMethod("Why", Any).Invoke(null, new object[] { at, t });

    readonly List<Object> made = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        foreach (Object o in made)
            if (o != null)
                Object.DestroyImmediate(o);
        made.Clear();
    }

    [Test]
    public void BlockerTextsAreThese()
    {
        Assert.That(DirtRules.TooCloseToTree, Is.EqualTo("too close to the tree"));
        Assert.That(DirtRules.NearWater, Is.EqualTo("too near the water"));
        Assert.That(DirtRules.UnderBuilding, Is.EqualTo("can't dig under something built"));
        Assert.That(DirtRules.AtTheLimitDown, Is.EqualTo("as deep as you can dig here"));
        Assert.That(DirtRules.AtTheLimitUp, Is.EqualTo("as high as you can heap it here"));
        Assert.That(DirtRules.NeedsDirt, Is.EqualTo("needs Dirt: dig some up with the Shovel"));
    }

    GameObject Built(Vector3 at, string component)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.transform.position = at;
        go.AddComponent(Game(component));
        made.Add(go);
        Physics.SyncTransforms();
        return go;
    }

    [Test]
    public void BrushNextToABuildingIsBlocked()
    {
        Built(new Vector3(1.2f, 0f, 0f), "PlacedStructure");   // its edge 0.7 m from the aim, its origin 1.2 m: the brush reaches it
        Assert.That(Why(Vector3.zero), Is.EqualTo(DirtRules.UnderBuilding));
        Assert.That(Why(new Vector3(6f, 0f, 0f)), Is.Null, "well clear of it");
    }

    [Test]
    public void BrushNextToAPileIsBlocked()
    {
        Built(new Vector3(0f, 0f, 1.3f), "WoodPile");
        Assert.That(Why(Vector3.zero), Is.EqualTo(DirtRules.UnderBuilding));
    }

    [Test]
    public void BrushNearATreeIsBlocked()
    {
        var go = new GameObject("Test Terrain");
        made.Add(go);
        var data = new TerrainData { heightmapResolution = 33, size = new Vector3(32f, 60f, 32f) };
        made.Add(data);
        Terrain t = go.AddComponent<Terrain>();
        t.terrainData = data;
        FieldInfo treesOf = Game("EarthworksBlockers").GetField("TreesOf", Any);
        object saved = treesOf.GetValue(null);
        try
        {
            treesOf.SetValue(null, (Func<Terrain, List<Vector3>>)(_ => new List<Vector3> { new Vector3(10f, 0f, 11.9f) }));
            Assert.That(Why(new Vector3(10f, 0f, 10f), t), Is.EqualTo(DirtRules.TooCloseToTree), "1.9 m from the trunk");
            Assert.That(Why(new Vector3(10f, 0f, 9.4f), t), Is.Null, "2.5 m from the trunk");
        }
        finally { treesOf.SetValue(null, saved); }
    }

    [Test]
    public void AChangeThatWouldReachSomethingProtectedIsRefused()
    {
        var terrainGo = new GameObject("Test Terrain");
        made.Add(terrainGo);
        var data = new TerrainData { heightmapResolution = 33, size = new Vector3(32f, 60f, 32f) };
        var untouched = new TerrainData { heightmapResolution = 33, size = new Vector3(32f, 60f, 32f) };
        made.Add(data); made.Add(untouched);
        var flat = new float[33, 33];
        for (int z = 0; z < 33; z++)
            for (int x = 0; x < 33; x++)
                flat[z, x] = 10f / 60f;
        data.SetHeights(0, 0, flat);
        untouched.SetHeights(0, 0, flat);
        Terrain t = terrainGo.AddComponent<Terrain>();
        t.terrainData = data;
        Type e = Game("Earthworks");
        FieldInfo dataOf = e.GetField("DataOf", Any), originalOf = e.GetField("OriginalOf", Any), protectedAt = e.GetField("ProtectedAt", Any);
        object d0 = dataOf.GetValue(null), o0 = originalOf.GetValue(null), p0 = protectedAt.GetValue(null);
        try
        {
            dataOf.SetValue(null, (Func<Terrain, TerrainData>)(x => x.terrainData));
            originalOf.SetValue(null, (Func<Terrain, TerrainData>)(x => untouched));
            // Something built just past the brush: only the slump of a deep hole would reach it.
            protectedAt.SetValue(null, (Func<Vector3, string>)(w => w.x >= 17.5f ? DirtRules.UnderBuilding : null));
            var go = new GameObject("Earthworks");
            made.Add(go);
            Component works = go.AddComponent(e);
            e.GetField("terrain", Any).SetValue(works, t);
            MethodInfo dig = e.GetMethod("TryDig", Any);
            var at = new Vector3(16f, 0f, 16f);
            bool refused = false;
            for (int i = 0; i < 20 && !refused; i++)
                refused = !(bool)dig.Invoke(works, new object[] { at });
            Assert.That(refused, Is.True, "the hole stops before its slump reaches the building");
            Assert.That(e.GetProperty("LastRefusal", Any).GetValue(works), Is.EqualTo(DirtRules.UnderBuilding));
            Assert.That(data.GetHeight(18, 16), Is.EqualTo(10f).Within(1e-3f), "nothing under the building moved");
            Assert.That(data.GetHeight(16, 16), Is.LessThan(10f), "the hole was dug until then");
        }
        finally
        {
            dataOf.SetValue(null, d0); originalOf.SetValue(null, o0); protectedAt.SetValue(null, p0);
        }
    }

    [Test]
    public void DigGroundCallsTryDigBeforeKeepingTheDirt()
    {
        string axe = Source("Scripts/Player/AxeTool.cs");
        int dig = axe.IndexOf("void DigGround(");
        Assert.That(dig, Is.GreaterThan(0));
        string body = axe.Substring(dig, axe.IndexOf("int groundDirtDug;", dig) - dig);
        int tryDig = body.IndexOf("Earthworks.Instance.TryDig(point)");
        Assert.That(tryDig, Is.GreaterThan(0), "the dig lowers the ground");
        Assert.That(tryDig, Is.LessThan(body.IndexOf("KeepDug(inventory, wood, DirtRules.DirtId)")), "before the Dirt is kept (KeepDug heaps any overflow beside the hole, 2026-12-29)");
    }

    [Test]
    public void ShovelRHeapsDirtAndSpendsItOnlyWhenTheGroundRises()
    {
        string axe = Source("Scripts/Player/AxeTool.cs");
        int heap = axe.IndexOf("void HeapGround(");
        Assert.That(heap, Is.GreaterThan(0));
        string body = axe.Substring(heap, 1600);
        StringAssert.Contains("if (!Earthworks.Instance.TryBuild(point))", body);
        Assert.That(body.IndexOf("RemoveFromPlayer(DirtRules.DirtId, 1)"), Is.GreaterThan(body.IndexOf("TryBuild(point)")));
    }
}
