using System.IO;
using NUnit.Framework;
using UnityEngine;

// Flower boxes under the cabin's windows (docs/superpowers/plans/2026-12-26-cabin-addons.md, Task 4): flowers in spring and summer, faded in
// fall, soil in winter. Looks only.
public class FlowerBoxTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void LookFollowsTheSeason()
    {
        // Seasons in TimeManager's order: Spring, Summer, Fall, Winter.
        Assert.That(FlowerBoxRules.LookFor(0), Is.EqualTo(FlowerBoxLook.Flowers));
        Assert.That(FlowerBoxRules.LookFor(1), Is.EqualTo(FlowerBoxLook.Flowers));
        Assert.That(FlowerBoxRules.LookFor(2), Is.EqualTo(FlowerBoxLook.Faded));
        Assert.That(FlowerBoxRules.LookFor(3), Is.EqualTo(FlowerBoxLook.Soil));
        StringAssert.Contains("FlowerBoxRules.LookFor((int)", SourceText("Scripts/World/FlowerBoxView.cs"), "from the game's season");
        StringAssert.Contains("AddComponent<FlowerBoxView>()", SourceText("Scripts/World/BlueprintSiteView.cs"));
    }

    [Test]
    public void FlowerBoxArtHasThreeLooks()
    {
        foreach (string id in new[] { "mod_window_flowerbox", "mod_window_flowerbox_side" })
        {
            GameObject prefab = Resources.Load<GameObject>("Art/Modular/" + id);
            Assert.That(prefab, Is.Not.Null, id);
            foreach (string look in new[] { "Flowers", "Faded", "Soil" })
                Assert.That(FindDeep(prefab.transform, look), Is.Not.Null, id + ": " + look);
            int tris = 0;
            foreach (MeshFilter mf in prefab.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null)
                    for (int s = 0; s < mf.sharedMesh.subMeshCount; s++)
                        tris += (int)(mf.sharedMesh.GetIndexCount(s) / 3);
            Assert.That(tris, Is.LessThan(10000), id + ": triangles");
        }
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name)
            return t;
        foreach (Transform c in t)
        {
            Transform f = FindDeep(c, name);
            if (f != null)
                return f;
        }
        return null;
    }
}
