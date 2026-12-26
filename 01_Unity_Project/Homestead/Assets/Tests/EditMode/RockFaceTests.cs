using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// The South Ridge rock face (docs/superpowers/plans/2026-12-25-rock-art-and-spring-cascade.md, Task 3): the Terrain Demo Rock D ledge set
// into the outcrop's slope, its long side across the slope, facing downhill, a few metres uphill of the boulders, sunk so only part shows.
public class RockFaceTests
{
    readonly List<Object> made = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        foreach (Object o in made)
            if (o != null)
                Object.DestroyImmediate(o);
    }

    static (Vector3 position, Quaternion rotation) Pose(Vector3 site, Vector3 downhill, float groundY, Bounds bounds, float exposed)
    {
        object pose = RockArtReflect.Call("LedgePose", site, downhill, groundY, bounds, exposed);
        var t = pose.GetType();
        return ((Vector3)t.GetField("Item1").GetValue(pose), (Quaternion)t.GetField("Item2").GetValue(pose));
    }

    [Test]
    public void LedgeShowsTheExposedHeightAboveGround()
    {
        var bounds = new Bounds(new Vector3(0f, 1.8f, 0f), new Vector3(11f, 3.6f, 2.3f));
        var (position, _) = Pose(new Vector3(5f, 20f, -7f), Vector3.forward, 10f, bounds, 2.5f);
        Assert.That(position.y + bounds.max.y, Is.EqualTo(12.5f).Within(0.01f));
    }

    // Final review: on a slope the ground under the ledge's downhill edge or ends is lower than at its centre; the ledge must still be
    // buried at least 0.3 m below the lowest ground under it, so its underside never shows.
    [Test]
    public void LedgeStaysBuriedBelowTheLowestGroundUnderIt()
    {
        var bounds = new Bounds(new Vector3(0f, 1.15f, 0f), new Vector3(11f, 2.3f, 3.6f));
        float y = (float)RockArtReflect.Call("LedgeHeight", 10f, 9f, bounds, 2f);
        Assert.That(y + bounds.min.y, Is.LessThanOrEqualTo(9f - 0.3f + 0.001f), "bottom 0.3 m under the lowest ground");
        float flat = (float)RockArtReflect.Call("LedgeHeight", 10f, 10f, bounds, 2f);
        Assert.That(flat + bounds.max.y, Is.EqualTo(12f).Within(0.01f), "on flat ground it shows the exposed height");
    }

    [Test]
    public void LedgeLiesAcrossTheSlopeFacingDownhill()
    {
        var bounds = new Bounds(Vector3.zero, new Vector3(11f, 2.3f, 3.6f));
        var downhill = new Vector3(0.44f, 0f, -0.9f).normalized;
        var site = new Vector3(5f, 20f, -7f);
        var (position, rotation) = Pose(site, downhill, 10f, bounds, 2f);
        Vector3 across = Vector3.Cross(Vector3.up, downhill);
        Assert.That(Mathf.Abs(Vector3.Dot(rotation * Vector3.right, across)), Is.GreaterThan(0.99f), "long side across the slope");
        Assert.That(Vector3.Dot(rotation * Vector3.forward, downhill), Is.GreaterThan(0.99f), "face downhill");
        var flat = new Vector3(position.x - site.x, 0f, position.z - site.z);
        Assert.That(flat.magnitude, Is.EqualTo(3f).Within(0.01f), "3 m from the outcrop's centre");
        Assert.That(Vector3.Dot(flat.normalized, downhill), Is.LessThan(-0.99f), "uphill of it");
    }

    [Test]
    public void PlaceLedgeReplacesTheOldOne()
    {
        var data = new TerrainData { heightmapResolution = 33, size = new Vector3(64f, 20f, 64f) };
        made.Add(data);
        var terrainGo = Terrain.CreateTerrainGameObject(data);
        made.Add(terrainGo);
        terrainGo.transform.position = new Vector3(-32f, 0f, -32f);
        var root = new GameObject("Rock Outcrop (test)");
        made.Add(root);
        root.transform.rotation = Quaternion.LookRotation(Vector3.back);

        RockArtReflect.Call("PlaceLedge", root.transform, terrainGo.GetComponent<Terrain>());
        RockArtReflect.Call("PlaceLedge", root.transform, terrainGo.GetComponent<Terrain>());

        int faces = 0;
        foreach (Transform child in root.transform)
            if (child.name == "Rock Face")
                faces++;
        Assert.That(faces, Is.EqualTo(1));
        Transform face = root.transform.Find("Rock Face");
        Assert.That(face.GetComponent<LODGroup>(), Is.Not.Null, "keeps the pack's LODs");
        Assert.That(face.GetComponentInChildren<MeshCollider>(), Is.Not.Null, "solid to walk into and mine");
        float top = float.MinValue;
        foreach (Renderer r in face.GetComponentsInChildren<Renderer>())
            top = Mathf.Max(top, r.bounds.max.y);
        Assert.That(top, Is.InRange(1.5f, 2.6f), "a couple of metres of rock showing above flat ground at 0");
    }
}
