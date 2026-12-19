using NUnit.Framework;
using UnityEngine;

// The Wood Stove's art (docs/superpowers/specs/2026-12-18-wood-stove-design.md): Mike's cast-iron stove (Resources/Art/structure_cabin_stove, drawn by
// any fire with the Stove piece fitted) and, in the modular cabin, its stovepipe (Resources/Art/structure_cabinwoodstove), built by
// Homestead > Art > Build Furniture Prefabs from Art/Blender_Work/cabin_stove. Both share one frame: the stove's footprint centre on the floor.
public class CabinStoveArtTests
{
    static Bounds BoundsOf(GameObject go)
    {
        Bounds b = default;
        bool any = false;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (!any) { b = r.bounds; any = true; }
            else b.Encapsulate(r.bounds);
        }
        Assert.That(any, Is.True, go.name + ": has renderers");
        return b;
    }

    [Test]
    public void TheStoveHasItsPrefabs()
    {
        Assert.That(Resources.Load<GameObject>("Art/structure_cabin_stove"), Is.Not.Null, "the stove");
        Assert.That(Resources.Load<GameObject>("Art/structure_cabinwoodstove"), Is.Not.Null, "its stovepipe");
    }

    [Test]
    public void TheStoveIsItsSize()
    {
        GameObject go = Object.Instantiate(Resources.Load<GameObject>("Art/structure_cabin_stove"));
        try
        {
            Bounds b = BoundsOf(go);
            Assert.That(b.min.y, Is.EqualTo(0f).Within(0.02f), "stands on its origin");
            Assert.That(b.size.x, Is.InRange(0.5f, 0.65f), "width");
            Assert.That(b.size.z, Is.InRange(0.55f, 0.8f), "depth");
            Assert.That(b.size.y, Is.InRange(1.1f, 1.35f), "to the top of its pipe stub");
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void ThePipeClearsTheRoof()
    {
        GameObject go = Object.Instantiate(Resources.Load<GameObject>("Art/structure_cabinwoodstove"));
        try
        {
            Bounds b = BoundsOf(go);
            float roofAboveFloor = StoveRules.RoofTopAt(StoveRules.SpotZ) - StoveRules.FloorHeight;
            Assert.That(b.max.y, Is.GreaterThan(roofAboveFloor + 0.4f), "well above the roof");
            Assert.That(b.min.y, Is.InRange(1.0f, 1.3f), "starts at the stove's pipe stub");
            Assert.That(go.GetComponentsInChildren<Collider>(true), Is.Empty, "nothing to aim at: E, R, F and G go to the fire");
        }
        finally { Object.DestroyImmediate(go); }
    }

    // A pot on the stove sits on its top plate, 0.72 m up on Mike's stove (it was 0.62 on the placeholder).
    [Test]
    public void APotSitsOnTheTopPlate()
    {
        string tripod = System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "Scripts/World/Tripod.cs"));
        StringAssert.Contains("const float StoveTop = 0.72f;", tripod);
    }

    [Test]
    public void ItHasItsBuildIcon()
    {
        Assert.That(Resources.Load<Sprite>("Icons/build_cabinwoodstove"), Is.Not.Null);
        Assert.That(StoveRules.SpotYaw, Is.EqualTo(180f), "the stove's door (its +Z, as the fitted stove has always faced) toward the room");
    }
}
