using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// RockArt.ApplyToScene (docs/superpowers/plans/2026-12-25-rock-art-and-spring-cascade.md, Task 2): the pack art goes onto the stones
// and outcrop boulders already in World.unity without moving, renaming or re-numbering any of them. Built on a throwaway hierarchy.
public class RockArtApplyTests
{
    readonly List<GameObject> made = new List<GameObject>();
    Transform stones, outcrop;

    static Type LooseStone => RockArtReflect.Find("LooseStone");
    static Type RockDeposit => RockArtReflect.Find("RockDeposit");
    static Material Stone => AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Rocks/Stone.mat");
    static Material Bank => AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Rocks/StoneBank.mat");

    [SetUp]
    public void SetUp()
    {
        stones = Make("Stones (test)").transform;
        foreach ((int id, float x) in new[] { (7, -5f), (1003, 5f), (2004, -6f) })
        {
            var go = Make($"Stone {id}");
            go.transform.SetParent(stones);
            go.transform.position = new Vector3(x, 1f, id * 0.01f);
            go.transform.rotation = Quaternion.Euler(10f, id, 0f);
            go.transform.localScale = new Vector3(0.3f, 0.21f, 0.28f);
            go.AddComponent<MeshFilter>().sharedMesh = RockArtLoose(id % 3);
            go.AddComponent<MeshRenderer>().sharedMaterial = Stone;
            var stone = go.AddComponent(LooseStone);
            LooseStone.GetMethod("SetId").Invoke(stone, new object[] { id });
        }
        outcrop = Make("Rock Outcrop (test)").transform;
        outcrop.gameObject.AddComponent(RockDeposit);
        for (int i = 0; i < 8; i++)
        {
            var b = Make($"Boulder {i + 1}");
            b.transform.SetParent(outcrop);
            b.transform.position = new Vector3(i * 1.5f, 0f, 0f);
            b.transform.localScale = Vector3.one * 2f;
            b.AddComponent<MeshFilter>().sharedMesh = RockArtLoose(i % 3);
            b.AddComponent<MeshRenderer>().sharedMaterial = Stone;
            b.AddComponent<MeshCollider>().sharedMesh = RockArtLoose(i % 3);
        }
    }

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in made)
            if (go != null)
                Object.DestroyImmediate(go);
    }

    GameObject Make(string name)
    {
        var go = new GameObject(name);
        made.Add(go);
        return go;
    }

    static Mesh RockArtLoose(int i) => (Mesh)RockArtReflect.Call("LooseMesh", i);

    void Apply(Func<Vector3, bool> nearWater) => RockArtReflect.Call("ApplyToScene", stones, outcrop, nearWater);

    [Test]
    public void ApplyKeepsEveryStonesIdAndTransform()
    {
        var before = stones.Cast<Transform>().Select(t => (t.name, t.position, t.rotation, t.localScale, Id(t))).ToList();
        Apply(p => false);
        var after = stones.Cast<Transform>().Select(t => (t.name, t.position, t.rotation, t.localScale, Id(t))).ToList();
        Assert.That(after, Is.EqualTo(before));
        var loose = new[] { RockArtLoose(0), RockArtLoose(1), RockArtLoose(2) };
        foreach (Transform t in stones)
            Assert.That(loose, Does.Contain(t.GetComponent<MeshFilter>().sharedMesh));
    }

    [Test]
    public void StonesNearWaterGetTheBankMaterial()
    {
        Apply(p => p.x > 0f);
        foreach (Transform t in stones)
            Assert.That(t.GetComponent<MeshRenderer>().sharedMaterial, Is.EqualTo(t.position.x > 0f ? Bank : Stone), t.name);
    }

    [Test]
    public void BouldersCycleThroughTheMixAndColliderUsesTheirMesh()
    {
        Apply(p => false);
        for (int i = 0; i < 8; i++)
        {
            Transform b = outcrop.GetChild(i);
            Assert.That(b.GetComponent<MeshFilter>().sharedMesh, Is.EqualTo(RockArtReflect.Call("BoulderMesh", i % 4)), b.name);
            Assert.That(b.GetComponent<MeshRenderer>().sharedMaterial, Is.EqualTo(RockArtReflect.Call("BoulderMaterial", i % 4)), b.name);
            Assert.That(b.GetComponent<MeshCollider>().sharedMesh, Is.EqualTo(b.GetComponent<MeshFilter>().sharedMesh), "collider matches the shape");
            Assert.That(b.position, Is.EqualTo(new Vector3(i * 1.5f, 0f, 0f)));
        }
        Assert.That(outcrop.GetComponent(RockDeposit), Is.Not.Null, "still mined with the Stone Pick Axe");
    }

    [Test]
    public void ApplyIsIdempotent()
    {
        Apply(p => p.x > 0f);
        int children = stones.childCount + outcrop.childCount;
        var snapshot = Snapshot();
        Apply(p => p.x > 0f);
        Assert.That(stones.childCount + outcrop.childCount, Is.EqualTo(children));
        Assert.That(Snapshot(), Is.EqualTo(snapshot));
    }

    [Test]
    public void PlaceStoneUsesThePackArt()
    {
        MethodInfo rockMesh = RockArtReflect.Find("StonePlacer").GetMethod("RockMesh", BindingFlags.NonPublic | BindingFlags.Static);
        var mesh = (Mesh)rockMesh.Invoke(null, new object[] { "Rock A", 1 });
        Assert.That(mesh, Is.EqualTo(RockArtLoose(0)));
        Assert.That(mesh.vertexCount, Is.EqualTo(RockArtTests.SourceMesh(
            "Assets/NatureManufacture Assets/Forest Environment Dynamic Nature/Rocks/Models/beech_forest_stones_01_5.fbx",
            "beech_forest_stones_01_5_LOD1").vertexCount));
        MethodInfo stoneMaterial = RockArtReflect.Find("StonePlacer").GetMethod("StoneMaterial", BindingFlags.NonPublic | BindingFlags.Static);
        var material = (Material)stoneMaterial.Invoke(null, null);
        Assert.That(material.GetTexture("_BaseColorMap").name, Is.EqualTo("T_beech_forest_stones_01_BC_SM"), "not put back to the Blender rock");
    }

    List<string> Snapshot() =>
        stones.Cast<Transform>().Concat(outcrop.Cast<Transform>())
              .Select(t => t.name + "|" + t.GetComponent<MeshFilter>().sharedMesh.name + "|" + t.GetComponent<MeshRenderer>().sharedMaterial.name).ToList();

    static int Id(Transform t) => (int)LooseStone.GetProperty("Id").GetValue(t.GetComponent(LooseStone));
}
