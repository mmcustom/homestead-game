using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

// Free Shovel digging, the look: dug ground painted with the forest soil layer (blended over the field's own painting, under the snow and leaves), and
// what lies on the ground (stones, sticks, mushrooms, dropped items, carcasses) following it up or down, tall grass and forage put away on bare soil.
public class EarthworksLookTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp");
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));

    readonly List<Object> made = new List<Object>();
    readonly List<(FieldInfo f, object v)> restore = new List<(FieldInfo, object)>();

    [TearDown]
    public void TearDown()
    {
        foreach ((FieldInfo f, object v) in restore)
            f.SetValue(null, v);
        restore.Clear();
        foreach (Object o in made)
            if (o != null)
                Object.DestroyImmediate(o);
        made.Clear();
    }

    void Swap(Type t, string field, object value)
    {
        FieldInfo f = t.GetField(field, Any);
        restore.Add((f, f.GetValue(null)));
        f.SetValue(null, value);
    }

    [Test]
    public void SoilLayerIsTheForestSoil()
    {
        var layer = Resources.Load<TerrainLayer>("Art/terrain_dug_soil");
        Assert.That(layer, Is.Not.Null, "Resources/Art/terrain_dug_soil");
        Assert.That(layer.diffuseTexture.name, Is.EqualTo("T_ground_beech_forest_soil_01_BC_SM"));
        Assert.That(layer.normalMapTexture.name, Is.EqualTo("T_ground_beech_forest_soil_01_N"));
    }

    [Test]
    public void TheSoilLayerFitsBesideTheBanksAndTheSeasons()
    {
        Assert.That(EarthworksRules.CanAddSoilLayer(5), Is.True, "the property: 3 of its own and the 2 creek-bank layers, then snow and leaves");
        Assert.That(EarthworksRules.CanAddSoilLayer(6), Is.False);
        string runtime = Source("Scripts/World/RuntimeTerrain.cs");
        Assert.That(runtime.IndexOf("EarthworksPaint.AddSoilLayer(owner.copy)"), Is.GreaterThan(runtime.IndexOf("AddComponent<CreekBanks>().Build")),
                    "added after the creek banks, before the seasons take their two");
    }

    [Test]
    public void SoilBlendsOverTheFieldAndSumsToOne()
    {
        float[] field = { 0.7f, 0.2f, 0.1f, 0f };   // grass, dirt, gravel, the soil layer (index 3)
        float[] half = EarthworksRules.BlendSoil(field, 3, 0.5f);
        Assert.That(half[0], Is.EqualTo(0.35f).Within(1e-5f));
        Assert.That(half[3], Is.EqualTo(0.5f).Within(1e-5f));
        float sum = 0f;
        foreach (float w in half) sum += w;
        Assert.That(sum, Is.EqualTo(1f).Within(1e-5f));
        float[] bare = EarthworksRules.BlendSoil(field, 3, 1f);
        Assert.That(bare[3], Is.EqualTo(1f).Within(1e-5f));
        Assert.That(EarthworksRules.BlendSoil(field, 3, 0f), Is.EqualTo(field), "grassed back: the field's own painting");
    }

    [Test]
    public void TheSoilIsInTheSeasonsBasePaintingSoSnowCoversItAndTheThawGivesItBack()
    {
        string seasonal = Source("Scripts/World/SeasonalGround.cs");
        int over = seasonal.IndexOf("public void OverrideBase(");
        Assert.That(over, Is.GreaterThan(0));
        StringAssert.Contains("baseAlphas[", seasonal.Substring(over, 900), "written into the base every repaint starts from");
    }

    // --- Things on the ground follow it ---

    TerrainData data, untouched;
    Terrain terrain;
    Component works, followers;

    void World()
    {
        data = new TerrainData { heightmapResolution = 33, size = new Vector3(32f, 60f, 32f) };
        untouched = new TerrainData { heightmapResolution = 33, size = new Vector3(32f, 60f, 32f) };
        var flat = new float[33, 33];
        for (int z = 0; z < 33; z++)
            for (int x = 0; x < 33; x++)
                flat[z, x] = 10f / 60f;
        data.SetHeights(0, 0, flat);
        untouched.SetHeights(0, 0, flat);
        made.Add(data); made.Add(untouched);
        var tgo = new GameObject("Test Terrain");
        made.Add(tgo);
        terrain = tgo.AddComponent<Terrain>();
        terrain.terrainData = data;
        tgo.AddComponent<TerrainCollider>().terrainData = data;
        Type e = Game("Earthworks");
        Swap(e, "DataOf", (Func<Terrain, TerrainData>)(t => t.terrainData));
        Swap(e, "OriginalOf", (Func<Terrain, TerrainData>)(t => untouched));
        Swap(e, "ProtectedAt", null);
        var go = new GameObject("Earthworks");
        made.Add(go);
        works = go.AddComponent(e);
        e.GetField("terrain", Any).SetValue(works, terrain);
        followers = go.AddComponent(Game("GroundFollowers"));
        Game("GroundFollowers").GetMethod("Follow", Any).Invoke(followers, new object[] { works, terrain });
    }

    GameObject Thing(string component, Vector3 at)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.transform.position = at;
        go.AddComponent(Game(component));
        made.Add(go);
        return go;
    }

    void Dig(Vector3 at, int times = 1)
    {
        MethodInfo dig = Game("Earthworks").GetMethod("TryDig", Any);
        for (int i = 0; i < times; i++)
            dig.Invoke(works, new object[] { at });
    }

    [Test]
    public void StoneFollowsTheGround()
    {
        World();
        GameObject stone = Thing("LooseStone", new Vector3(16f, 10.05f, 16f));
        Dig(new Vector3(16f, 10f, 16f), 4);
        Assert.That(stone.transform.position.y, Is.EqualTo(9.65f).Within(0.01f), "0.4 m down with the ground, still 5 cm above it");
    }

    [Test]
    public void ACarcassFollowsTheGround()
    {
        World();
        GameObject carcass = Thing("Carcass", new Vector3(16f, 10.2f, 16f));
        Dig(new Vector3(16f, 10f, 16f), 2);
        Assert.That(carcass.transform.position.y, Is.EqualTo(10.0f).Within(0.01f));
    }

    [Test]
    public void TallGrassPutAwayOnBareSoilAndBackWhenGrassed()
    {
        World();
        GameObject grass = Thing("TallGrass", new Vector3(16f, 10f, 16f));
        Dig(new Vector3(16f, 10f, 16f));
        Assert.That(grass.activeSelf, Is.False, "no grass clump standing in a fresh hole");
        MethodInfo day = Game("Earthworks").GetMethod("AdvanceDay", Any);
        for (int i = 0; i < 36; i++)
            day.Invoke(works, new object[] { false });
        Assert.That(grass.activeSelf, Is.True, "back once the soil is more grass than bare");
    }
}
