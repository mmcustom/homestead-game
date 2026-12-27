using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

// Mike's play check, 2026-12-27: real soil on dug ground and the Dirt Heap, Dirt showing in the Hand Cart, the well's stones from the rock packs,
// and the pause menu's Arms button gone. The game's types are reached by reflection, as the other EditMode tests do.
public class DirtWellPolishTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp");
    static object Call(string type, string method, params object[] args) => Game(type).GetMethod(method, Any).Invoke(null, args);
    static object Value(string type, string member)
    {
        FieldInfo f = Game(type).GetField(member, Any);
        return f != null ? f.GetValue(null) : Game(type).GetProperty(member, Any).GetValue(null);
    }
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));

    static Material Soil => (Material)Value("DugEarthLook", "Material");
    static Color DugEarth => (Color)Value("GroundSkirt", "DugEarth");

    [Test]
    public void TheSoilMaterialIsThePackSoilLaidTriplanar()
    {
        Material m = Resources.Load<Material>((string)Value("DugEarthLook", "MaterialPath"));
        Assert.That(m, Is.Not.Null, "Resources/Art/mat_dug_earth");
        Assert.That(m.GetTexture("_BaseColorMap").name, Is.EqualTo("T_ground_beech_forest_soil_01_BC_SM"));
        Assert.That(m.IsKeywordEnabled("_MAPPING_TRIPLANAR"), Is.True, "triplanar, so no piece stretches it");
        Assert.That(m.GetFloat("_SmoothnessRemapMax"), Is.LessThanOrEqualTo(0.4f), "dull earth, no wet sheen");
    }

    [Test]
    public void ApplyPutsTheSoilOnAPieceDarkerForAPit()
    {
        var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
        try
        {
            Assert.That((bool)Call("DugEarthLook", "Apply", piece, DugEarth * 0.8f), Is.True);
            var r = piece.GetComponent<MeshRenderer>();
            Assert.That(r.sharedMaterial, Is.EqualTo(Soil));
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            Assert.That(block.GetColor("_BaseColor").r, Is.EqualTo(0.8f).Within(0.02f), "shaded as the pit colour was");
        }
        finally { Object.DestroyImmediate(piece); }
    }

    [Test]
    public void TheHeapIsALumpyMoundStandingOnTheGround()
    {
        int variants = (int)Value("DugEarthLook", "HeapVariants");
        for (int v = 0; v < variants; v++)
        {
            var heap = (Mesh)Call("DugEarthLook", "HeapMesh", v);
            Bounds b = heap.bounds;
            Assert.That(b.min.y, Is.LessThan(0f).And.GreaterThan(-0.1f), "its foot sinks just under the ground");
            Assert.That(b.max.y, Is.InRange(0.85f, 1.35f), "about 1 high at its crown");
            Assert.That(b.size.x, Is.InRange(0.85f, 1.01f), "about 1 across");
            Assert.That(heap.vertexCount, Is.GreaterThan(200), "not a dome of a few faces");
        }
        Assert.That(Call("DugEarthLook", "HeapMesh", 0), Is.Not.SameAs(Call("DugEarthLook", "HeapMesh", 1)), "four different heaps");
    }

    [Test]
    public void TheCartShowsItsDirtAndTheHeapIsNoLongerASphere()
    {
        string pile = Source("Scripts/World/WoodPile.cs");
        Assert.That(pile, Does.Contain("int dirt = state.Count(DirtRules.DirtId);"));
        Assert.That(pile, Does.Contain("EarthHeap(new Vector3(0f, bedY + 0.02f, 0.05f)"));
        Assert.That(pile, Does.Not.Contain("FullHeight * s * 2f"), "the old sphere mound");
    }

    [Test]
    public void StructureStonesAreThePackStones()
    {
        Assert.That(Source("Scripts/World/PlacedStructure.cs"), Does.Contain("WoodPile.MakeStone(parent, position, size, random, pieces ?? new List<GameObject>())"));
        var well = Resources.Load<GameObject>("Art/structure_well");
        Transform ring = null;
        foreach (Transform t in well.GetComponentsInChildren<Transform>(true))
            if (t.name == "Well_Stone")
                ring = t;
        Assert.That(ring, Is.Not.Null);
        Assert.That(ring.GetComponent<MeshFilter>().sharedMesh.name, Is.EqualTo("well_stone_ring"));
        Material pileStone = Resources.Load<GameObject>((string)Value("WoodPile", "PileStoneA")).GetComponentInChildren<MeshRenderer>().sharedMaterial;
        Assert.That(ring.GetComponent<MeshRenderer>().sharedMaterial, Is.EqualTo(pileStone), "the same forest stone as the piles");
    }

    [Test]
    public void ThePauseMenuHasNoArmsButton()
    {
        string pause = Source("Scripts/UI/PauseMenuController.cs");
        Assert.That(pause, Does.Not.Contain("BuildArmsButton"));
        Assert.That(pause, Does.Not.Contain("\"Arms...\""));
    }
}
