using NUnit.Framework;
using UnityEngine;

// Step ladders: the art (docs/superpowers/specs/2026-12-12-step-ladders-design.md). One prefab per size, Resources/Art/structure_step_ladder_<n>ft,
// built by Homestead > Art > Build Step Ladder Prefabs from the Blender FBX; each is its own height and has an item icon.
public class LadderArtTests
{
    static GameObject Prefab(int feet) => Resources.Load<GameObject>("Art/structure_" + LadderRules.IdFor(feet));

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
    public void EachSizeHasItsPrefab()
    {
        foreach (int feet in LadderRules.SizesFt)
        {
            GameObject prefab = Prefab(feet);
            Assert.That(prefab, Is.Not.Null, feet + " ft: has its prefab");
            Assert.That(prefab.GetComponentInChildren<Collider>(true), Is.Not.Null, feet + " ft: has a collider");
        }
    }

    [Test]
    public void TheLaddersAreTheirHeight()
    {
        foreach (int feet in LadderRules.SizesFt)
        {
            GameObject prefab = Prefab(feet);
            Assert.That(prefab, Is.Not.Null, feet + " ft: has its prefab");
            GameObject go = Object.Instantiate(prefab);
            try
            {
                Bounds b = BoundsOf(go);
                Assert.That(b.size.y, Is.EqualTo(LadderRules.HeightMetres(feet)).Within(0.05f), feet + " ft: as tall as it says");
                Assert.That(b.min.y, Is.EqualTo(0f).Within(0.02f), feet + " ft: stands on its origin");
                Assert.That(b.size.x, Is.LessThanOrEqualTo(LadderRules.FootprintX + 0.01f), feet + " ft: footprint width");
                Assert.That(b.size.z, Is.LessThanOrEqualTo(LadderRules.FootprintZ + 0.01f), feet + " ft: footprint depth");
                // The treads face -Z (the climbing side): the front rails' foot is at FrontZAtFoot.
                Assert.That(b.min.z, Is.EqualTo(LadderRules.FrontZAtFoot).Within(0.06f), feet + " ft: the front foot is on the -Z side");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }

    [Test]
    public void TheItemsHaveIcons()
    {
        foreach (int feet in LadderRules.SizesFt)
            Assert.That(Resources.Load<Sprite>("Icons/item_" + LadderRules.IdFor(feet)), Is.Not.Null, feet + " ft: has an icon");
    }
}
