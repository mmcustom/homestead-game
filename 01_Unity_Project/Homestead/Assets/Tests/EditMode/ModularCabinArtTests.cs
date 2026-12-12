using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// The modular Small Cabin's art in the game (Art/Blender_Work/mod_log_wall, built by Homestead/Art/Build Modular Cabin Prefabs).
public class ModularCabinArtTests
{
    static Bounds BoundsOf(GameObject prefab)
    {
        GameObject go = Object.Instantiate(prefab);
        try
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs)
                b.Encapsulate(r.bounds);
            return b;
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    [Test]
    public void EveryCabinPieceHasArt()
    {
        foreach (string artId in SmallCabinBlueprint.Default().pieces.Select(p => p.artId).Distinct())
            Assert.That(Resources.Load<GameObject>("Art/Modular/" + artId), Is.Not.Null, artId);
    }

    [Test]
    public void TheArtIsTheRightSizeAndFacesTheRightWay()
    {
        Bounds wall = BoundsOf(Resources.Load<GameObject>("Art/Modular/mod_log_wall"));
        Assert.That(wall.size.x, Is.EqualTo(1.5f).Within(0.05f), "a wall section runs along local X");
        Assert.That(wall.size.y, Is.EqualTo(2.75f).Within(0.1f), "and stands 9 logs tall");
        Assert.That(wall.size.z, Is.LessThan(0.45f), "and is one log thick");

        Bounds door = BoundsOf(Resources.Load<GameObject>("Art/Modular/mod_cabin_door"));
        Assert.That(door.size.x, Is.EqualTo(1.0f).Within(0.03f));
        Assert.That(door.size.y, Is.EqualTo(1.94f).Within(0.03f));
        Assert.That(door.min.x, Is.EqualTo(0f).Within(0.03f), "the leaf runs along +X from its hinge at the origin");

        Bounds roof = BoundsOf(Resources.Load<GameObject>("Art/Modular/mod_roof"));
        Assert.That(roof.min.z, Is.LessThan(-0.4f), "the front slope hangs out past the front wall (local -Z)");
        Assert.That(roof.max.z, Is.GreaterThan(2.3f), "and climbs to the ridge, 2.4 m back");
    }

    [Test]
    public void TheArtCanBeAimedAt()
    {
        foreach (string artId in new[] { "mod_log_wall", "mod_floor", "mod_footing", "mod_roof", "mod_cabin_door" })
            Assert.That(Resources.Load<GameObject>("Art/Modular/" + artId).GetComponentsInChildren<Collider>(true), Is.Not.Empty, artId);
    }

    [Test]
    public void TheWindowsHaveTheirSash()
    {
        foreach (string artId in new[] { "mod_window_wall", "mod_window_wall_side" })
            Assert.That(Resources.Load<GameObject>("Art/Modular/" + artId).transform.Find("Sash"), Is.Not.Null, artId);
    }

    [Test]
    public void TheBlueprintAssetMatchesTheCode()
    {
        BuildingBlueprint asset = Resources.Load<BuildingBlueprint>(SmallCabinBlueprint.ResourcePath);
        Assert.That(asset, Is.Not.Null);
        List<string> ids = SmallCabinBlueprint.Default().pieces.Select(p => p.id).ToList();
        Assert.That(asset.pieces.Select(p => p.id).ToList(), Is.EqualTo(ids));
    }
}
