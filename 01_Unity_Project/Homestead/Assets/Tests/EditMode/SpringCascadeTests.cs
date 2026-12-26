using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// The Spring Hollow cascade (docs/superpowers/plans/2026-12-25-rock-art-and-spring-cascade.md, Task 4): a short face of mossy rocks on the
// spring's upstream side, a trickle off its lip into the pool, the sound of running water, and mossy stones along the first of the creek.
// SpringCascadePlacer is an Editor script, reached by reflection.
public class SpringCascadeTests
{
    readonly List<Object> made = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        foreach (Object o in made)
            if (o != null)
                Object.DestroyImmediate(o);
    }

    static Vector2[] FacePoints(Vector2 spring, Vector2 downstream, int count) =>
        (Vector2[])RockArtReflect.CallOn("SpringCascadePlacer", "FacePoints", spring, downstream, count);

    [Test]
    public void FacePointsAreUpstreamOfTheSpring()
    {
        Vector2[] points = FacePoints(Vector2.zero, Vector2.right, 5);
        Assert.That(points.Length, Is.EqualTo(5));
        foreach (Vector2 p in points)
        {
            Assert.That(p.x, Is.LessThan(0f), "on the far side from the creek");
            Assert.That(p.magnitude, Is.EqualTo(3.5f).Within(0.01f));
        }
    }

    [Test]
    public void FacePointsSpreadAcrossTheHollow()
    {
        Vector2[] points = FacePoints(new Vector2(-15f, 115f), new Vector2(-20f, -23f), 5);
        Vector2 spring = new Vector2(-15f, 115f);
        Assert.That(Vector2.Angle(points[0] - spring, points[4] - spring), Is.EqualTo(100f).Within(1f));
    }

    GameObject Build()
    {
        var data = new TerrainData { heightmapResolution = 33, size = new Vector3(64f, 20f, 64f) };
        made.Add(data);
        var terrainGo = Terrain.CreateTerrainGameObject(data);
        made.Add(terrainGo);
        terrainGo.transform.position = new Vector3(-32f, 0f, -32f);
        var root = (GameObject)RockArtReflect.CallOn("SpringCascadePlacer", "Build",
            terrainGo.GetComponent<Terrain>(), Vector2.zero, Vector2.right, -0.2f);
        made.Add(root);
        return root;
    }

    [Test]
    public void CascadeReplacesTheOldOne()
    {
        Build();
        Build();
        int count = 0;
        foreach (GameObject go in Object.FindObjectsOfType<GameObject>())
            if (go.name == "Spring Cascade")
                count++;
        Assert.That(count, Is.EqualTo(1));
    }

    [Test]
    public void CascadeHasItsRocksSoundAndWater()
    {
        GameObject root = Build();
        Assert.That(root.GetComponent(RockArtReflect.Find("SpringCascade")), Is.Not.Null, "the runtime trickle and swap point");
        var sound = root.GetComponentInChildren<AudioSource>();
        Assert.That(sound, Is.Not.Null);
        Assert.That(sound.clip, Is.Not.Null);
        Assert.That(sound.loop && sound.playOnAwake, Is.True);
        Assert.That(sound.spatialBlend, Is.EqualTo(1f));
        Assert.That(sound.maxDistance, Is.EqualTo(25f).Within(0.01f));
        Transform lip = root.transform.Find("Lip");
        Assert.That(lip, Is.Not.Null);
        Assert.That(lip.position.y, Is.EqualTo(-0.2f + 1.2f).Within(0.15f), "about 1.2 m above the pool");
        Assert.That(root.transform.Find("Face").childCount, Is.EqualTo(5), "five face rocks");
        Assert.That(root.transform.Find("Creek Stones").childCount, Is.EqualTo(6), "six stones along the creek");
        foreach (Transform face in root.transform.Find("Face"))
        {
            float top = float.MinValue;
            foreach (Renderer r in face.GetComponentsInChildren<Renderer>())
                top = Mathf.Max(top, r.bounds.max.y);
            Assert.That(top, Is.GreaterThan(0.6f), face.name + " stands up as a rock face");
        }
    }

    // Playtest 2026-12-26: the Terrain Demo rock in the face came with no collider, so the player walked through it.
    [Test]
    public void EveryFaceRockIsSolid()
    {
        GameObject root = Build();
        foreach (Transform face in root.transform.Find("Face"))
        {
            bool solid = false;
            foreach (Collider c in face.GetComponentsInChildren<Collider>())
                solid |= c.enabled && !c.isTrigger;
            Assert.That(solid, Is.True, face.name + " blocks the player");
        }
    }
}
