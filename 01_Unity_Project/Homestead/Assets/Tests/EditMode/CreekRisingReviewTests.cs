using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Creek rising, final review fixes (2026-12-29): I1 the creek ends level with the Bass Hole's pinned join, I2 only the spring's disc stays as the
// spring pool, I3 a dug pond's own water is never the creek, I4 the flood stops where the ground stands higher than the water.
public class CreekRisingReviewTests
{
    [Test]
    public void CreekEndsLevelWithTheBassHoleJoin()
    {
        Assert.AreEqual(0f, CreekRules.RiseAt(100f, 0f, 1f), 1e-4f, "at the Bass Hole's join the creek stands at today's height");
        Assert.AreEqual(0.5f, CreekRules.RiseAt(100f, CreekRules.PondTaper / 2f, 1f), 1e-4f);
        Assert.AreEqual(1f, CreekRules.RiseAt(100f, 30f, 1f), 1e-4f);
        Assert.AreEqual(0f, CreekRules.RiseAt(0f, 30f, 1f), 1e-4f, "and at the spring");
    }

    [Test]
    public void OnlyTheSpringsDiscIsTheSpringPool()
    {
        Assert.IsTrue(CreekRules.IsSpringPool(3.5f));
        Assert.IsFalse(CreekRules.IsSpringPool(4.3f));
        Assert.IsFalse(CreekRules.IsSpringPool(10f), "the creek strip 4-14 m below the spring is the creek, not the pool");
    }

    [Test]
    public void FloodStopsWhereTheGroundStandsHigher()
    {
        // ground below the water out to 3 m, then above it: the water reaches 3 m plus the overlap
        Assert.AreEqual(3f + CreekRules.ReachOverlap, CreekRules.Reach(d => d < 3f ? 9f : 11f, 10f, 1f, 7f), 1e-4f);
        // low ground all the way: the full flood width
        Assert.AreEqual(7f, CreekRules.Reach(d => 9f, 10f, 1f, 7f), 1e-4f);
        // a hollow behind a dry bank stays dry
        Assert.AreEqual(2f + CreekRules.ReachOverlap, CreekRules.Reach(d => d >= 2f && d < 4f ? 11f : 9f, 10f, 1f, 7f), 1e-4f);
        // a high bank right at the calm edge: just the overlap under it
        Assert.AreEqual(1f + CreekRules.ReachOverlap, CreekRules.Reach(d => 11f, 10f, 1f, 7f), 1e-4f);
        // calm: exactly today's width, whatever the ground
        Assert.AreEqual(1f, CreekRules.Reach(d => 11f, 10f, 1f, 1f), 1e-4f);
        Assert.AreEqual(1f, CreekRules.Reach(d => 9f, 10f, 1f, 1f), 1e-4f);
    }

    [Test]
    public void SheetSidesFollowTheirOwnReach()
    {
        var path = new List<(float x, float z)> { (0f, 0f), (0f, 10f) };
        var halfs = new List<float> { 1f, 1f };
        var heights = new List<float> { 0f, 0f };
        var rises = new List<float> { 1f, 1f };
        var reach = new List<(float plus, float minus)> { (2f, 7f), (2f, 7f) };
        var (verts, _) = CreekRules.Sheet(path, halfs, heights, rises, 5, reach);
        float minX = float.MaxValue, maxX = float.MinValue;
        foreach (var v in verts) { minX = Math.Min(minX, v.x); maxX = Math.Max(maxX, v.x); }
        var side = CreekRules.Side(path, 0);
        float plusEnd = side.x > 0f ? maxX : -minX, minusEnd = side.x > 0f ? -minX : maxX;
        Assert.AreEqual(2f, plusEnd, 1e-4f);
        Assert.AreEqual(7f, minusEnd, 1e-4f);
    }

    [Test]
    public void DugPondWaterIsNotTheCreek()
    {
        MethodInfo depth = Type.GetType("CreekCrossing, Assembly-CSharp")?.GetMethod("CreekDepth", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.IsNotNull(depth, "CreekCrossing.CreekDepth(Vector3)");
        var made = new List<GameObject>();
        try
        {
            GameObject Water(Vector3 at, bool dug)
            {
                var go = new GameObject("test water");
                made.Add(go);
                go.layer = LayerMask.NameToLayer("Water");
                go.transform.position = at;
                go.AddComponent<BoxCollider>().size = new Vector3(4f, 0.1f, 4f);
                Type sourceType = Type.GetType("WaterSource, Assembly-CSharp");
                Component w = go.AddComponent(sourceType);
                if (dug)
                    sourceType.GetMethod("ConfigureDug").Invoke(w, new object[] { "Dug pond test", at, 2f });
                return go;
            }
            Water(new Vector3(9000f, 5000f, 9000f), true);
            Water(new Vector3(9100f, 5000f, 9100f), false);
            Physics.SyncTransforms();
            float inDug = (float)depth.Invoke(null, new object[] { new Vector3(9000f, 4999.5f, 9000f) });
            float inCreek = (float)depth.Invoke(null, new object[] { new Vector3(9100f, 4999.5f, 9100f) });
            Assert.AreEqual(0f, inDug, 1e-4f, "a dug pond's own water");
            Assert.Greater(inCreek, 0.4f, "the property's water");
        }
        finally
        {
            foreach (GameObject go in made)
                UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
