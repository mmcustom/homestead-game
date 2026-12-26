using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Mike's playtest (2026-12-26): rain should be seen falling past the porch edge and outside the windows while you stay dry under a roof.
// Drops now stop on whatever they hit (roofs, the ground, walls) instead of the whole storm vanishing whenever a roof is overhead.
public class RainUnderCoverTests
{
    static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void DropsStopOnWhatTheyHit()
    {
        var go = new GameObject("PrecipitationTest");
        try
        {
            go.AddComponent(Find("Precipitation"));
            Find("Precipitation").GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(go.GetComponent(Find("Precipitation")), null);
            foreach (string name in new[] { "Rain", "Snow" })
            {
                ParticleSystem ps = go.transform.Find(name).GetComponent<ParticleSystem>();
                ParticleSystem.CollisionModule c = ps.collision;
                Assert.That(c.enabled, Is.True, name);
                Assert.That(c.type, Is.EqualTo(ParticleSystemCollisionType.World), name);
                Assert.That(c.mode, Is.EqualTo(ParticleSystemCollisionMode.Collision3D), name);
                Assert.That(c.lifetimeLoss.constant, Is.EqualTo(1f), name + ": a drop that hits something is gone");
                Assert.That(c.quality, Is.EqualTo(ParticleSystemCollisionQuality.High), name + ": the cached qualities let rain through thin roofs (measured in play)");
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    [Test]
    public void ARoofNoLongerHidesTheWholeStorm()
    {
        string src = SourceText("Scripts/World/Precipitation.cs");
        StringAssert.DoesNotContain("(1f - roof)", src);
        StringAssert.DoesNotContain("OverheadCover.Roofed", src);
        StringAssert.Contains("OverheadCover.CanopyFraction", src, "trees still thin it (their leaves have no colliders)");
    }
}
