using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

// Dug ponds (2026-12-29): with a dug pond in the scene there is more than one WaterSource. The property's water is still the one every system means by
// "the water"; dug water is Questionable, holds no fish, and never stops the Shovel from digging beside or in its own pond. Game types by reflection.
public class DugPondWaterTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp");
    static Type WS => Game("WaterSource");

    readonly List<Object> made = new List<Object>();

    Component Water(string name, bool dug, Vector3 at)
    {
        var go = new GameObject(name);
        made.Add(go);
        go.transform.position = at;
        go.layer = LayerMask.NameToLayer("Water");
        var box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(6f, 0.1f, 6f);
        Component w = go.AddComponent(WS);
        if (dug)
            WS.GetMethod("ConfigureDug", Any).Invoke(w, new object[] { "Dug pond 1", at, 3f });
        return w;
    }

    static Component Property => (Component)WS.GetProperty("Property", Any).GetValue(null);

    [TearDown]
    public void TearDown()
    {
        foreach (Object o in made)
            if (o != null)
                Object.DestroyImmediate(o);
        made.Clear();
    }

    [Test]
    public void PropertyIsNeverADugPond()
    {
        Water("Dug", true, new Vector3(100f, 0f, 100f));
        Component property = Water("Property", false, new Vector3(-100f, 0f, -100f));
        Assert.That(Property, Is.SameAs(property));
    }

    [Test]
    public void DugPondIsNotFishWater()
    {
        Component dug = Water("Dug", true, Vector3.zero);
        object fish = Game("FishingManager").GetMethod("WaterAt", Any).Invoke(null, new object[] { dug, Vector3.zero });
        Assert.That(fish.ToString(), Is.EqualTo("None"));
    }

    [Test]
    public void DugPondQualityIsQuestionable()
    {
        Component dug = Water("Dug", true, Vector3.zero);
        object q = WS.GetMethod("QualityAt", Any).Invoke(dug, new object[] { Vector3.zero });
        Assert.That(q.ToString(), Is.EqualTo("Questionable"));
        Assert.That((bool)WS.GetProperty("IsDug", Any).GetValue(dug), Is.True);
    }

    [Test]
    public void DugPondWaterDoesNotBlockDigging()
    {
        MethodInfo within = Game("EarthworksBlockers").GetMethod("WaterWithin", Any);
        Water("Dug", true, new Vector3(50f, 0f, 50f));
        Assert.That((bool)within.Invoke(null, new object[] { new Vector3(50f, 0.5f, 50f), 1f }), Is.False);
        Water("Property", false, new Vector3(-50f, 0f, -50f));
        Assert.That((bool)within.Invoke(null, new object[] { new Vector3(-50f, 0.5f, -50f), 1f }), Is.True);
    }
}
