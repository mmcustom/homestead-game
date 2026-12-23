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

    // Playtest 2026-12-12: the glass is see-through, and the windows sit at a normal height (sill 0.9 m above the floor, which is 0.3 m up the wall).
    [Test]
    public void TheWindowGlassIsSeeThrough()
    {
        var glass = Resources.Load<Material>("Art/Modular/Materials/mod_window_glass");
        Assert.That(glass, Is.Not.Null);
        Assert.That(glass.GetFloat("_SurfaceType"), Is.EqualTo(1f), "transparent");
        Assert.That(glass.GetColor("_BaseColor").a, Is.LessThan(0.5f));
    }

    [Test]
    public void TheWindowsSitAboveTheFloorAtANormalHeight()
    {
        foreach (string artId in new[] { "mod_window_wall", "mod_window_wall_side" })
        {
            var wall = Object.Instantiate(Resources.Load<GameObject>("Art/Modular/" + artId));
            try
            {
                Bounds sash = default;
                bool first = true;
                foreach (Renderer r in wall.transform.Find("Sash").GetComponentsInChildren<Renderer>())
                {
                    if (first) sash = r.bounds; else sash.Encapsulate(r.bounds);
                    first = false;
                }
                Assert.That(sash.min.y, Is.GreaterThan(1.2f), artId + ": the sash's bottom, over the wall's base");
                Assert.That(sash.max.y, Is.LessThan(2.3f), artId);
            }
            finally
            {
                Object.DestroyImmediate(wall);
            }
        }
    }

    [Test]
    public void TheWindowsHaveTheirSash()
    {
        foreach (string artId in new[] { "mod_window_wall", "mod_window_wall_side" })
            Assert.That(Resources.Load<GameObject>("Art/Modular/" + artId).transform.Find("Sash"), Is.Not.Null, artId);
    }

    // Mike, 2026-12-23: inside, the fireplace has a stone surround, a raised hearth on the floor and a log mantel, part of the Hearth & Firebox piece.
    [Test]
    public void TheFireplaceHasAStoneSurroundAndMantelInsideTheRoom()
    {
        GameObject hearth = Resources.Load<GameObject>("Art/Modular/mod_fireplace_hearth");
        Assert.That(hearth, Is.Not.Null);
        Transform surround = hearth.transform.Find("Surround");
        Assert.That(surround, Is.Not.Null, "the hearth piece carries the inside surround");
        GameObject go = Object.Instantiate(hearth);
        try
        {
            Renderer[] rs = go.transform.Find("Surround").GetComponentsInChildren<Renderer>();
            Assert.That(rs.Length, Is.GreaterThanOrEqualTo(2), "stone and mantel");
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs)
                b.Encapsulate(r.bounds);
            Assert.That(b.max.z, Is.LessThan(0.15f), "it stands on the room's side of the wall (-Z), not out in the firebox");
            Assert.That(b.min.z, Is.LessThan(-0.6f), "the hearth reaches out into the room");
            Assert.That(b.min.y, Is.GreaterThan(0.2f).And.LessThan(0.32f), "it sits on the cabin floor (0.30)");
            Assert.That(b.max.y, Is.GreaterThan(1.3f).And.LessThan(1.6f), "the mantel is at shelf height");
            Assert.That(b.size.x, Is.GreaterThan(1.5f).And.LessThan(2.0f));
            foreach (Renderer r in rs)
                Assert.That(r.GetComponent<MeshCollider>(), Is.Not.Null, r.name + " can be stood on and aimed at");
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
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
