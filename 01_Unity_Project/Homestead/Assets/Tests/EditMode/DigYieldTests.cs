using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Terrain digging T5: each Shovel blow on a Root Cellar Site heaps its share of the 60 Dirt and 10 Stone on the site's Dirt Heap, beside the hole.
public class DigYieldTests
{
    static Type Find(string name) =>
        AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch (Exception) { return new Type[0]; } })
                 .First(t => t.Name == name);

    static Vector3 HeapSpot(Vector3 origin, float yaw, Func<Vector3, bool> clear) =>
        (Vector3)Find("WellsAndOuthouses").GetMethod("HeapSpot", new[] { typeof(Vector3), typeof(float), typeof(Func<Vector3, bool>) }).Invoke(null, new object[] { origin, yaw, clear });

    static Vector3 Local(Vector3 world, Vector3 origin, float yaw)
    {
        GroundCutRules.ToLocal(world.x, world.z, origin.x, origin.z, yaw, out float x, out float z);
        return new Vector3(x, 0f, z);
    }

    static bool UnderApron(Vector3 local) => GroundCutRules.ApronRect(GroundCutRules.RootCellarShape).Contains(local.x, local.z);

    [Test]
    public void HeapSpotAvoidsBlockedSides()
    {
        Vector3 origin = new Vector3(5f, 20f, -7f);
        const float yaw = 30f;
        Vector3 first = HeapSpot(origin, yaw, p => true);
        Vector3 second = HeapSpot(origin, yaw, p => (p - first).sqrMagnitude > 0.01f);
        Vector3 third = HeapSpot(origin, yaw, p => (p - first).sqrMagnitude > 0.01f && (p - second).sqrMagnitude > 0.01f);
        Assert.That((second - first).magnitude, Is.GreaterThan(2f), "the other side");
        Assert.That(Local(third, origin, yaw).z, Is.LessThan(RootCellarRules.ApronBackZ), "then behind");
        foreach (Vector3 spot in new[] { first, second, third })
            Assert.That(UnderApron(Local(spot, origin, yaw)), Is.False, "never on the cellar");
        Assert.That(HeapSpot(origin, yaw, p => false), Is.EqualTo(first), "nowhere clear: the first side anyway");
        // As you face the doorway (standing in front of it, looking in), the heap is on your right.
        Assert.That(Local(first, origin, yaw).x, Is.LessThan(0f));
    }

    [Test]
    public void ReloadedSiteYieldsOnlyNewProgress()
    {
        (int d1, int s1) = DirtRules.YieldBetween(0f, 0.5f, 60, 10);
        (int d2, int s2) = DirtRules.YieldBetween(0.5f, 0.6f, 60, 10);
        (int d, int s) = DirtRules.YieldBetween(0f, 0.6f, 60, 10);
        Assert.That(d1 + d2, Is.EqualTo(d));
        Assert.That(s1 + s2, Is.EqualTo(s));
        string axe = File.ReadAllText("Assets/Scripts/Player/AxeTool.cs");
        Assert.That(axe, Does.Contain("float before = state.digProgress;"));
        Assert.That(axe, Does.Contain("rules.AddDigYield(state, before, state.digProgress);"));
    }

    [Test]
    public void OnlyDugSitesMakeAHeap()
    {
        string src = File.ReadAllText("Assets/Scripts/Managers/WellsAndOuthouses.cs");
        int at = src.IndexOf("public void AddDigYield(");
        Assert.That(at, Is.GreaterThan(0));
        Assert.That(src.Substring(at, 400), Does.Contain("(int full, int fullStone) = site != null ? DigYieldOf(site.kind) : (0, 0);"), "the cellar, saw pit and vat sites (sunken pits, 2026-12-26)");
    }

    [Test]
    public void TheFirstBlowOpensTheGround()
    {
        string axe = File.ReadAllText("Assets/Scripts/Player/AxeTool.cs");
        Assert.That(axe, Does.Contain("before <= 0f ||"), "the first blow tells the world the site changed, so its hole opens at once");
    }

    [Test]
    public void TheHeapBelongsToItsSite()
    {
        string src = File.ReadAllText("Assets/Scripts/Managers/WellsAndOuthouses.cs");
        Assert.That(src, Does.Contain("p.kind == PileKind.DirtHeap && p.jobCount == site.id"));
        Assert.That(src, Does.Contain("heap.jobCount = site.id;"));
    }
}
