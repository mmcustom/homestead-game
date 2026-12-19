using NUnit.Framework;
using UnityEngine;

// Furniture art (docs/superpowers/specs/2026-12-18-furniture-design.md): the three beds as Resources/Art/structure_bed_*, built by
// Homestead > Art > Build Furniture Prefabs from the Blender FBX (Art/Blender_Work/furniture_beds), the Straw Mattress as item art, and their icons.
public class FurnitureArtTests
{
    static readonly string[] Beds = { FurnitureRules.BedRoughId, FurnitureRules.BedMattressId, FurnitureRules.BedStoreId };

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
    public void EachBedHasItsPrefab()
    {
        foreach (string id in Beds)
        {
            GameObject prefab = Resources.Load<GameObject>("Art/structure_" + id);
            Assert.That(prefab, Is.Not.Null, id + ": has its prefab");
            Assert.That(prefab.GetComponentInChildren<Collider>(true), Is.Not.Null, id + ": has a collider");
            foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
                foreach (Material m in r.sharedMaterials)
                    Assert.That(m != null && m.HasProperty("_BaseColorMap") && m.GetTexture("_BaseColorMap") != null, Is.True, id + ": every material is textured");
        }
        Assert.That(Resources.Load<GameObject>("Art/item_" + FurnitureRules.StrawMattressId), Is.Not.Null, "the Straw Mattress's art");
    }

    [Test]
    public void TheBedsAreTheirSize()
    {
        foreach (string id in Beds)
        {
            SetUpRow row = SetUpRules.RowFor(id);
            GameObject go = Object.Instantiate(Resources.Load<GameObject>("Art/structure_" + id));
            try
            {
                Bounds b = BoundsOf(go);
                Assert.That(b.min.y, Is.EqualTo(0f).Within(0.02f), id + ": stands on its origin");
                Assert.That(b.size.x, Is.LessThanOrEqualTo(row.footX + 0.01f), id + ": footprint width");
                Assert.That(b.size.z, Is.LessThanOrEqualTo(row.footZ + 0.01f), id + ": footprint length");
                Assert.That(b.size.z, Is.GreaterThan(row.footZ - 0.1f), id + ": full length");
                Assert.That(b.size.y, Is.LessThanOrEqualTo(row.height + 0.02f), id + ": no taller than its row");
                Assert.That(Mathf.Abs(b.center.x), Is.LessThan(0.05f), id + ": centred across");
                Assert.That(Mathf.Abs(b.center.z), Is.LessThan(0.05f), id + ": centred along");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }

    // Set up, a stool, chair or table stands as its own item art (Resources/Art/item_<id>), which is life-size: it must fit its row.
    [Test]
    public void TheSeatsAndTablesFitTheirRows()
    {
        foreach (string id in new[] { WorkshopRules.StoolId, WorkshopRules.ChairId, WorkshopRules.TableId, WorkshopRules.EndTableId })
        {
            SetUpRow row = SetUpRules.RowFor(id);
            GameObject prefab = Resources.Load<GameObject>("Art/item_" + id);
            Assert.That(prefab, Is.Not.Null, id + ": has its art");
            GameObject go = Object.Instantiate(prefab);
            try
            {
                Bounds b = BoundsOf(go);
                Assert.That(b.min.y, Is.EqualTo(0f).Within(0.02f), id + ": stands on its origin");
                Assert.That(b.size.x, Is.LessThanOrEqualTo(row.footX + 0.01f), id + ": width");
                Assert.That(b.size.z, Is.LessThanOrEqualTo(row.footZ + 0.01f), id + ": depth");
                Assert.That(b.size.y, Is.LessThanOrEqualTo(row.height + 0.02f), id + ": height");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }

    [Test]
    public void EveryPieceHasIcons()
    {
        foreach (string id in new[] { FurnitureRules.BedRoughId, FurnitureRules.BedMattressId, FurnitureRules.BedStoreId, FurnitureRules.StrawMattressId })
            Assert.That(Resources.Load<Sprite>("Icons/item_" + id), Is.Not.Null, id + ": has an item icon");
    }
}
