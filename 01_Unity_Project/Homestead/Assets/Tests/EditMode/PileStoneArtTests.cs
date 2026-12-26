using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Pile stones and the carried Stone (docs/superpowers/plans/2026-12-25-rock-art-and-spring-cascade.md, Task 5): the Rock Storage ring, the
// stones on it and on a Dirt Heap are the small forest stones (Resources/Art/stone_pile_a, _b, the swap points) instead of grey spheres,
// falling back to the spheres when those prefabs are missing; the Stone item's model is the small forest stone at the old size.
public class PileStoneArtTests
{
    readonly List<Object> made = new List<Object>();
    Func<string, GameObject> savedLoader;
    FieldInfo loaderField;

    static Material Stone => AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Rocks/Stone.mat");

    [SetUp]
    public void SetUp()
    {
        loaderField = RockArtReflect.Find("WoodPile").GetField("LoadArt", BindingFlags.Public | BindingFlags.Static);
        savedLoader = (Func<string, GameObject>)loaderField.GetValue(null);
    }

    [TearDown]
    public void TearDown()
    {
        loaderField.SetValue(null, savedLoader);
        foreach (Object o in made)
            if (o != null)
                Object.DestroyImmediate(o);
    }

    GameObject MakeStone(System.Random random)
    {
        var parent = new GameObject("pile (test)");
        made.Add(parent);
        var pieces = new List<GameObject>();
        RockArtReflect.CallOn("WoodPile", "MakeStone", parent.transform, new Vector3(0.2f, 0.1f, 0f), 0.26f, random, pieces);
        Assert.That(pieces.Count, Is.EqualTo(1), "the stone is tracked as a piece so a rebuild clears it");
        return pieces[0];
    }

    [TestCase("Art/stone_pile_a")]
    [TestCase("Art/stone_pile_b")]
    public void PileStonePrefabsUseTheForestStone(string path)
    {
        var prefab = Resources.Load<GameObject>(path);
        Assert.That(prefab, Is.Not.Null);
        Assert.That(prefab.GetComponentInChildren<MeshRenderer>().sharedMaterial, Is.EqualTo(Stone));
        Assert.That(prefab.GetComponentInChildren<Collider>(), Is.Null, "pile pieces have no colliders of their own");
    }

    [Test]
    public void PileStonesAreTheForestStones()
    {
        GameObject stone = MakeStone(new System.Random(3));
        var mesh = stone.GetComponentInChildren<MeshFilter>().sharedMesh;
        Assert.That(new[] { "Rock A", "Rock B" }, Does.Contain(mesh.name));
        Assert.That(stone.GetComponentInChildren<MeshRenderer>().sharedMaterial, Is.EqualTo(Stone));
        Assert.That(stone.GetComponentInChildren<Collider>(), Is.Null);
    }

    [Test]
    public void PileStonesFallBackToSpheres()
    {
        loaderField.SetValue(null, (Func<string, GameObject>)(p => null));
        GameObject stone = MakeStone(new System.Random(3));
        Assert.That(stone.GetComponent<MeshFilter>().sharedMesh.name, Does.StartWith("Sphere"));
        Assert.That(stone.GetComponent<Collider>(), Is.Null);
    }

    [Test]
    public void ArtAndSpheresDrawTheSameRandomNumbers()
    {
        var withArt = new System.Random(11);
        MakeStone(withArt);
        loaderField.SetValue(null, (Func<string, GameObject>)(p => null));
        var withSpheres = new System.Random(11);
        MakeStone(withSpheres);
        Assert.That(withArt.Next(), Is.EqualTo(withSpheres.Next()), "a pile's layout doesn't shift with or without the art");
    }

    [Test]
    public void TheCarriedStoneIsTheSmallForestStone()
    {
        var item = Resources.Load<GameObject>("Art/item_stone");
        var filter = item.GetComponentInChildren<MeshFilter>();
        Assert.That(filter.sharedMesh.vertexCount, Is.EqualTo(RockArtTests.SourceMesh(
            "Assets/NatureManufacture Assets/Forest Environment Dynamic Nature/Rocks/Models/beech_forest_stones_01_14.fbx",
            "beech_forest_stones_01_14_LOD0").vertexCount));
        Assert.That(filter.sharedMesh.bounds.size.x, Is.EqualTo(0.213f).Within(0.02f), "the old item's size");
        Assert.That(filter.sharedMesh.bounds.min.y, Is.EqualTo(0f).Within(0.005f), "sits on its base like before");
        Assert.That(item.GetComponentInChildren<MeshRenderer>().sharedMaterial, Is.EqualTo(Stone));
    }
}
