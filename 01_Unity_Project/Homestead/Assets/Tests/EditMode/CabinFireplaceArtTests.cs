using NUnit.Framework;
using UnityEngine;

// The stone fireplace's art (Art/Blender_Work/fireplace, docs/superpowers/specs/2026-12-19-stone-fireplace-design.md): two modular prefabs
// in the right side wall's frame (x along the wall, y up from the footing top, +z outside the cabin; the floor's top at y 0.30).
public class CabinFireplaceArtTests
{
    static GameObject Load(string id)
    {
        var go = Resources.Load<GameObject>("Art/Modular/" + id);
        Assert.That(go, Is.Not.Null, id + " in Resources/Art/Modular");
        return go;
    }

    // Every vertex of a prefab, in its root's space.
    static System.Collections.Generic.List<Vector3> Points(GameObject root)
    {
        var list = new System.Collections.Generic.List<Vector3>();
        foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            foreach (Vector3 v in mf.sharedMesh.vertices)
                list.Add(root.transform.InverseTransformPoint(mf.transform.TransformPoint(v)));
        return list;
    }

    static Bounds BoundsOf(System.Collections.Generic.List<Vector3> pts)
    {
        var b = new Bounds(pts[0], Vector3.zero);
        foreach (Vector3 p in pts)
            b.Encapsulate(p);
        return b;
    }

    [Test]
    public void TheHearthIsTheWallWithTheFireboxOutside()
    {
        // The wall and firebox model only: the inside stone surround and mantel (child "Surround", Mike 2026-12-23) stand in the room on purpose.
        GameObject prefab = Load("mod_fireplace_hearth");
        var pts = new System.Collections.Generic.List<Vector3>();
        foreach (MeshFilter mf in prefab.transform.Find("Model").GetComponentsInChildren<MeshFilter>(true))
            foreach (Vector3 v in mf.sharedMesh.vertices)
                pts.Add(prefab.transform.InverseTransformPoint(mf.transform.TransformPoint(v)));
        Bounds b = BoundsOf(pts);
        Assert.That(b.max.y, Is.GreaterThan(2.7f), "the whole wall section's height");
        Assert.That(b.min.y, Is.LessThan(-0.8f), "its stone footing goes down to the ground");
        Assert.That(b.max.z, Is.GreaterThan(0.9f), "the firebox stands outside the wall");
        Assert.That(b.min.z, Is.GreaterThan(-0.45f), "nothing reaches into the room");
        foreach (Vector3 p in pts)
            if (p.y > 0.31f)
                Assert.That(p.z, Is.GreaterThan(-0.25f), "above the floor, nothing stands proud of the wall's inside face");
    }

    [Test]
    public void TheOpeningIsClearAtFloorLevel()
    {
        foreach (Vector3 p in Points(Load("mod_fireplace_hearth")))
            if (Mathf.Abs(p.x) < 0.2f && p.y > 0.4f && p.y < 0.85f && Mathf.Abs(p.z) < 0.12f)
                Assert.Fail($"the opening is blocked at {p}");
    }

    [Test]
    public void TheChimneyClearsTheRidge()
    {
        Bounds b = BoundsOf(Points(Load("mod_fireplace_chimney")));
        Assert.That(b.max.y, Is.GreaterThanOrEqualTo(StoveRules.RidgeTop + 0.5f), "its top stands above the ridge");
        Assert.That(b.min.y, Is.GreaterThan(1.5f), "it starts at the firebox's shoulders");
        Assert.That(b.min.z, Is.GreaterThan(-0.15f), "never inside the room");
    }

    [Test]
    public void TheSmokeComesOutOfItsTop()
    {
        Bounds b = BoundsOf(Points(Load("mod_fireplace_chimney")));
        // The prefab's +z is the cabin's +X here (the right wall); the smoke point is in cabin space.
        Assert.That(FireplaceRules.ChimneyTopY, Is.EqualTo(b.max.y).Within(0.15f));
        Assert.That(FireplaceRules.ChimneyTopX - 3.15f, Is.EqualTo(b.center.z).Within(0.2f));
    }
}
