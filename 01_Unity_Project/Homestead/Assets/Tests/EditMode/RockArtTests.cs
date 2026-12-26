using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// The rock art (Mike, 2026-12-25, docs/superpowers/specs/2026-12-25-rock-art-and-spring-cascade-design.md): StonePlacer's Rock A, B, C
// meshes and Stone.mat carry the NatureManufacture beech forest stones, and the outcrop boulders a mix of those and the Terrain Demo
// rocks, built by Homestead > Art > Build Rock Art (RockArt.BuildAssets). Each mesh is laid flat (its thinnest side down), scaled to
// 1 across and set with its bottom at -0.17, the size the placer has always expected. RockArt is an Editor script in
// Assembly-CSharp-Editor, reached by reflection as AiModelInboxTests reaches its importer.
public class RockArtTests
{
    const string NM = "Assets/NatureManufacture Assets/Forest Environment Dynamic Nature/Rocks/Models/";
    const string TD = "Assets/TerrainDemoScene_HDRP/Prefabs/Rocks/Models/";

    [TestCase("Rock A", NM + "beech_forest_stones_01_5.fbx", "beech_forest_stones_01_5_LOD1")]
    [TestCase("Rock B", NM + "beech_forest_stones_01_14.fbx", "beech_forest_stones_01_14_LOD1")]
    [TestCase("Rock C", NM + "beech_forest_stones_01_1.fbx", "beech_forest_stones_01_1_LOD1")]
    [TestCase("Boulder TD B", TD + "Rock_B_01.fbx", "Rock_B_01_LOD00")]
    [TestCase("Boulder TD C", TD + "Rock_C_01.fbx", "Rock_C_01_LOD00")]
    [TestCase("Boulder NM 1", NM + "beech_forest_stones_01_1.fbx", "beech_forest_stones_01_1_LOD0")]
    [TestCase("Boulder NM 6", NM + "beech_forest_stones_01_6.fbx", "beech_forest_stones_01_6_LOD0")]
    public void EachRockMeshIsNormalised(string name, string fbx, string sourceMesh)
    {
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/Rocks/" + name + ".asset");
        Assert.That(mesh, Is.Not.Null, name);
        Assert.That(mesh.vertexCount, Is.EqualTo(SourceMesh(fbx, sourceMesh).vertexCount), "the pack's mesh, applied");
        Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount), "textured");
        Assert.That(mesh.bounds.size.x, Is.EqualTo(1f).Within(0.01f), "1 across");
        if (name.StartsWith("Rock"))
            Assert.That(mesh.bounds.min.y, Is.EqualTo(-0.17f).Within(0.01f), "bottom where the placer expects it");
        Assert.That(Mathf.Abs(mesh.bounds.center.x), Is.LessThan(0.01f));
        Assert.That(Mathf.Abs(mesh.bounds.center.z), Is.LessThan(0.01f));
        Assert.That(mesh.bounds.size.y, Is.LessThanOrEqualTo(mesh.bounds.size.z + 0.001f), "laid flat: thinnest side down");
    }

    // StonePlacer sinks a boulder 30% of its size and gives it 0.7-1.1 of that height, so its top must stand where the old rocks'
    // did (0.5) or a flat boulder ends up under the ground.
    [TestCase("Boulder TD B")] [TestCase("Boulder TD C")] [TestCase("Boulder NM 1")] [TestCase("Boulder NM 6")]
    public void EachBoulderTopsOutWhereTheOldRocksDid(string name)
    {
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/Rocks/" + name + ".asset");
        Assert.That(mesh.bounds.max.y, Is.EqualTo(0.5f).Within(0.01f));
        Assert.That(mesh.bounds.max.y * 0.7f - 0.3f, Is.GreaterThan(0.04f), "the smallest-height boulder still shows above the ground");
    }

    [Test]
    public void TheStoneMaterialIsTheForestStone()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Rocks/Stone.mat");
        Assert.That(material.GetTexture("_BaseColorMap"), Is.Not.Null);
        Assert.That(material.GetTexture("_BaseColorMap").name, Is.EqualTo("T_beech_forest_stones_01_BC_SM"));
        Assert.That(material.GetTexture("_NormalMap"), Is.Not.Null);
        Assert.That(material.enableInstancing, Is.True, "hundreds of stones share it");
        var bank = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Rocks/StoneBank.mat");
        Assert.That(bank, Is.Not.Null);
        Assert.That(bank.enableInstancing, Is.True);
    }

    [Test]
    public void TheBoulderMixHasFourDifferentRocks()
    {
        Assert.That((int)RockArtReflect.Get("BoulderCount"), Is.EqualTo(4));
        var meshes = new Mesh[4];
        for (int i = 0; i < 4; i++)
        {
            meshes[i] = (Mesh)RockArtReflect.Call("BoulderMesh", i);
            var material = (Material)RockArtReflect.Call("BoulderMaterial", i);
            Assert.That(meshes[i], Is.Not.Null);
            Assert.That(material, Is.Not.Null);
            Assert.That(material.enableInstancing, Is.True);
        }
        Assert.That(meshes.Distinct().Count(), Is.EqualTo(4));
    }

    public static Mesh SourceMesh(string fbx, string name)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(fbx))
            if (o is Mesh m && m.name == name)
                return m;
        Assert.Fail($"{name} not found in {fbx}");
        return null;
    }
}

// Reflection into Assembly-CSharp-Editor / Assembly-CSharp, which the test assembly can't reference directly.
public static class RockArtReflect
{
    public static Type Find(string name) =>
        AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch (Exception) { return new Type[0]; } })
                 .First(t => t.Name == name);

    public static object Call(string method, params object[] args) => CallOn("RockArt", method, args);

    public static object CallOn(string type, string method, params object[] args)
    {
        MethodInfo m = Find(type).GetMethods(BindingFlags.Public | BindingFlags.Static)
                                 .First(x => x.Name == method && x.GetParameters().Length == args.Length);
        return m.Invoke(null, args);
    }

    public static object Get(string property) =>
        Find("RockArt").GetProperty(property, BindingFlags.Public | BindingFlags.Static).GetValue(null);
}
