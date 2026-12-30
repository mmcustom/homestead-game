using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Mike's playtest (2026-12-29): "the panels need to actually mount to the structures". A panel went where the aim hit, dropped to chest height, so an aim
// on the eaves, a roof edge, a rounded log or the porch left it hanging off the wall. Now it is seated on the building's nearest wall at chest height.
public class PanelMountingTests
{
    readonly List<GameObject> made = new List<GameObject>();

    [TearDown]
    public void Clear()
    {
        foreach (GameObject go in made)
            if (go != null)
                UnityEngine.Object.DestroyImmediate(go);
        made.Clear();
    }

    GameObject Box(string name, Transform parent, Vector3 centre, Vector3 size)
    {
        var go = new GameObject(name);
        if (parent == null)
            made.Add(go);
        else
            go.transform.SetParent(parent, false);
        go.transform.position = centre;
        go.AddComponent<BoxCollider>().size = size;
        return go;
    }

    // A building 4 m square at (8000, 3000, 8000), walls 0.2 m thick, 3 m high, floor at y 3000.
    Transform Building()
    {
        var b = new GameObject("test building");
        made.Add(b);
        Vector3 c = new Vector3(8000f, 3001.5f, 8000f);
        Box("north", b.transform, c + new Vector3(0f, 0f, 1.9f), new Vector3(4f, 3f, 0.2f));
        Box("south", b.transform, c + new Vector3(0f, 0f, -1.9f), new Vector3(4f, 3f, 0.2f));
        Box("east", b.transform, c + new Vector3(1.9f, 0f, 0f), new Vector3(0.2f, 3f, 4f));
        Box("west", b.transform, c + new Vector3(-1.9f, 0f, 0f), new Vector3(0.2f, 3f, 4f));
        Physics.SyncTransforms();
        return b.transform;
    }

    static readonly Vector2 Centre = new Vector2(8000f, 8000f);

    static bool Seat(Transform building, Vector3 near, UtilityRules.Mount m, float reach, out Vector3 spot, out float yaw)
    {
        MethodInfo seat = Type.GetType("PanelFitting, Assembly-CSharp")?.GetMethod("SeatOnWall", BindingFlags.Static | BindingFlags.Public);
        Assert.IsNotNull(seat, "PanelFitting.SeatOnWall(Transform, Vector2, Vector3, Mount, float, out Vector3, out float)");
        var args = new object[] { building, Centre, near, m, reach, null, null };
        bool ok = (bool)seat.Invoke(null, args);
        spot = ok ? (Vector3)args[5] : Vector3.zero;
        yaw = ok ? (float)args[6] : 0f;
        return ok;
    }

    [Test]
    public void AnOutdoorPanelUnderTheEavesGoesOnTheWallBehindIt()
    {
        Transform b = Building();
        // the aim hit the eave 0.8 m out from the north wall's outside face (z 8002), dropped to chest height
        Assert.IsTrue(Seat(b, new Vector3(8000.5f, 3001.5f, 8002.8f), UtilityRules.Mount.Outdoor, 2f, out Vector3 spot, out float yaw));
        Assert.AreEqual(8002f, spot.z, 0.02f, "on the outside face");
        Assert.AreEqual(8000.5f, spot.x, 0.05f, "where the aim was along the wall");
        Assert.AreEqual(3001.5f, spot.y, 0.001f, "at chest height");
        Assert.AreEqual(0f, Mathf.DeltaAngle(yaw, 0f), 1f, "facing out (north)");
    }

    [Test]
    public void AnIndoorPanelGoesOnTheInsideFace()
    {
        Transform b = Building();
        Assert.IsTrue(Seat(b, new Vector3(8000f, 3001.5f, 8001.2f), UtilityRules.Mount.Indoor, 2f, out Vector3 spot, out float yaw));
        Assert.AreEqual(8001.8f, spot.z, 0.02f, "on the north wall's inside face");
        Assert.AreEqual(180f, Mathf.Abs(Mathf.DeltaAngle(yaw, 0f)), 1f, "facing into the room");
    }

    [Test]
    public void SomethingElseInTheWayIsNotTheWall()
    {
        Transform b = Building();
        Box("fence", null, new Vector3(8000.5f, 3001f, 8002.5f), new Vector3(3f, 1.5f, 0.1f));
        Physics.SyncTransforms();
        Assert.IsTrue(Seat(b, new Vector3(8000.5f, 3001.5f, 8003f), UtilityRules.Mount.Outdoor, 2f, out Vector3 spot, out _));
        Assert.AreEqual(8002f, spot.z, 0.02f, "past the fence, on the building's own wall");
    }

    [Test]
    public void NoWallWithinReachIsRefused()
    {
        Transform b = Building();
        Assert.IsFalse(Seat(b, new Vector3(8000f, 3001.5f, 8006f), UtilityRules.Mount.Outdoor, 2f, out _, out _));
    }
}
