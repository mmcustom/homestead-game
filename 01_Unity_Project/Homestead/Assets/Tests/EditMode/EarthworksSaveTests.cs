using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

// Free Shovel digging: the Earthworks manager keeps the height changes on the play-time terrain copy, never the asset, saves them, and puts them back
// on load before anything that rests on the ground settles. A 33-point test terrain stands in for the property; Earthworks is reached by reflection.
public class EarthworksSaveTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp");
    static Type EarthworksType => Game("Earthworks");

    GameObject terrainGo, managerGo;
    Terrain terrain;
    TerrainData copy, original;
    object savedDataOf, savedOriginalOf;

    static TerrainData MakeData()
    {
        var d = new TerrainData { heightmapResolution = 33, size = new Vector3(32f, 60f, 32f) };
        var h = new float[33, 33];
        for (int z = 0; z < 33; z++)
            for (int x = 0; x < 33; x++)
                h[z, x] = 10f / 60f;
        d.SetHeights(0, 0, h);
        return d;
    }

    [SetUp]
    public void SetUp()
    {
        original = MakeData();
        copy = MakeData();
        terrainGo = new GameObject("Test Terrain");
        terrain = terrainGo.AddComponent<Terrain>();
        terrain.terrainData = copy;
        FieldInfo dataOf = EarthworksType.GetField("DataOf", Any), originalOf = EarthworksType.GetField("OriginalOf", Any);
        savedDataOf = dataOf.GetValue(null);
        savedOriginalOf = originalOf.GetValue(null);
        dataOf.SetValue(null, (Func<Terrain, TerrainData>)(t => t.terrainData));
        originalOf.SetValue(null, (Func<Terrain, TerrainData>)(t => original));
    }

    [TearDown]
    public void TearDown()
    {
        EarthworksType.GetField("DataOf", Any).SetValue(null, savedDataOf);
        EarthworksType.GetField("OriginalOf", Any).SetValue(null, savedOriginalOf);
        if (managerGo != null) Object.DestroyImmediate(managerGo);
        Object.DestroyImmediate(terrainGo);
        Object.DestroyImmediate(copy);
        Object.DestroyImmediate(original);
    }

    Component NewEarthworks()
    {
        if (managerGo != null) Object.DestroyImmediate(managerGo);
        managerGo = new GameObject("Earthworks");
        Component e = managerGo.AddComponent(EarthworksType);
        EarthworksType.GetField("terrain", Any).SetValue(e, terrain);
        return e;
    }

    static bool Invoke(Component e, string method, params object[] args) => (bool)EarthworksType.GetMethod(method, Any).Invoke(e, args);

    static string Capture(Component e)
    {
        Type saveable = e.GetType().GetInterface("ISaveable");
        return JsonUtility.ToJson(saveable.GetMethod("CaptureState").Invoke(e, null));
    }

    static void Restore(Component e, string json) => e.GetType().GetInterface("ISaveable").GetMethod("RestoreState").Invoke(e, new object[] { json });

    static float HeightAt(TerrainData d, int x, int z) => d.GetHeight(x, z);

    // World points over height points (16,16), (8,8) and (24,8) of the 1 m test grid.
    static readonly Vector3 A = new Vector3(16f, 10f, 16f), B = new Vector3(8f, 10f, 8f), C = new Vector3(24f, 10f, 8f);

    [Test]
    public void CaptureRestoreRoundTrip()
    {
        Component e = NewEarthworks();
        Assert.That(Invoke(e, "TryDig", A), Is.True);
        Assert.That(Invoke(e, "TryDig", B), Is.True);
        Assert.That(Invoke(e, "TryBuild", C), Is.True);
        Assert.That(HeightAt(copy, 16, 16), Is.EqualTo(9.9f).Within(0.01f));
        float[,] dug = copy.GetHeights(0, 0, 33, 33);
        string json = Capture(e);

        copy.SetHeights(0, 0, original.GetHeights(0, 0, 33, 33)); // a fresh world copy, as a load makes
        Component fresh = NewEarthworks();
        Restore(fresh, json);
        float[,] back = copy.GetHeights(0, 0, 33, 33);
        for (int z = 0; z < 33; z++)
            for (int x = 0; x < 33; x++)
                Assert.That(back[z, x], Is.EqualTo(dug[z, x]).Within(1e-5f), $"({x},{z})");
    }

    [Test]
    public void OldSaveWithoutBlockLeavesGround()
    {
        NewEarthworks();
        Assert.That(HeightAt(copy, 16, 16), Is.EqualTo(10f).Within(0.01f));
    }

    [Test]
    public void RestoredPointLeavesTheSaveAfterItsSoilFades()
    {
        Component e = NewEarthworks();
        Invoke(e, "TryDig", A);
        Invoke(e, "TryBuild", A);
        MethodInfo day = EarthworksType.GetMethod("AdvanceDay", Any);
        for (int i = 0; i < 41; i++)
            day.Invoke(e, new object[] { false });
        StringAssert.Contains("\"points\":[]", Capture(e));
    }

    [Test]
    public void WinterDaysDoNotCount()
    {
        Component e = NewEarthworks();
        Invoke(e, "TryDig", A);
        Invoke(e, "TryBuild", A);
        MethodInfo day = EarthworksType.GetMethod("AdvanceDay", Any);
        for (int i = 0; i < 60; i++)
            day.Invoke(e, new object[] { true });
        StringAssert.DoesNotContain("\"points\":[]", Capture(e));
    }

    [Test]
    public void SourceAssetNeverChanges()
    {
        Component e = NewEarthworks();
        Invoke(e, "TryDig", A);
        Assert.That(HeightAt(original, 16, 16), Is.EqualTo(10f).Within(0.01f));
    }

    [Test]
    public void LoadAppliesHeightsBeforeGroundSettles()
    {
        Component e = NewEarthworks();
        Invoke(e, "TryDig", A);
        string json = Capture(e);
        copy.SetHeights(0, 0, original.GetHeights(0, 0, 33, 33));

        Component fresh = NewEarthworks();
        float seen = -1f;
        EventInfo changed = EarthworksType.GetEvent("GroundChanged");
        changed.AddEventHandler(fresh, (Action<Bounds>)(b => seen = HeightAt(copy, 16, 16)));
        Restore(fresh, json);
        Assert.That(seen, Is.EqualTo(9.9f).Within(0.01f), "what settles on GroundChanged sees the dug ground");
    }
}
