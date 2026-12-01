using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// New hands H2b (Mike, 2026-11-30): the arms wear what the player wears: the everyday flannel rolled to mid-forearm, the Buckskin Coat's sleeve to the wrist,
// the Fur Mittens over the hands.
public class HandsClothesH2bTests
{
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void WhatShowsForWhatIsWorn()
    {
        Assert.That(HandsClothes.Shown(HandsClothes.Flannel, false, false), Is.True, "the everyday shirt");
        Assert.That(HandsClothes.Shown(HandsClothes.Buckskin, false, false), Is.False);
        Assert.That(HandsClothes.Shown(HandsClothes.Flannel, true, false), Is.False, "the coat goes over it");
        Assert.That(HandsClothes.Shown(HandsClothes.Buckskin, true, false), Is.True);
        Assert.That(HandsClothes.Shown(HandsClothes.Mittens, false, true), Is.True);
        Assert.That(HandsClothes.Shown(HandsClothes.Mittens, true, false), Is.False);
        Assert.That(HandsClothes.IsGarment("fp_male_hand"), Is.False, "the arm itself is not a garment");
    }

    [Test]
    public void EveryArmHasItsGarmentsOnItsOwnBones()
    {
        foreach (string id in new[] { "hands_player", "hands_player_grip", "hands_player_female", "hands_player_female_grip" })
        {
            GameObject prefab = Resources.Load<GameObject>("Art/" + id);
            Assert.That(prefab, Is.Not.Null, id);
            SkinnedMeshRenderer[] all = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (string garment in HandsClothes.All)
            {
                SkinnedMeshRenderer[] worn = all.Where(r => r.name == garment).ToArray();
                Assert.That(worn.Length, Is.EqualTo(2), id + ": " + garment + " on both arms");
                foreach (SkinnedMeshRenderer r in worn)
                {
                    SkinnedMeshRenderer arm = r.transform.parent.GetComponent<SkinnedMeshRenderer>();
                    Assert.That(arm, Is.Not.Null, garment + " sits on its arm");
                    Assert.That(r.bones, Is.EqualTo(arm.bones), garment + " bends with the arm's bones");
                    Assert.That(r.sharedMesh.vertexCount, Is.GreaterThan(100));
                }
            }
        }
        // Playtest: the Viewmodel pass culls with the main camera, whose near plane is beyond the hands; the arms and the phone keep the huge bounds
        // ArtSwap.SetViewLayer gives them (a skinned mesh updating its own bounds lost the rifle's right hand now and then; the phone was never drawn).
        foreach (string id in new[] { "hands_player", "hands_player_grip", "hands_player_female", "hands_player_female_grip" })
            foreach (SkinnedMeshRenderer r in Resources.Load<GameObject>("Art/" + id).GetComponentsInChildren<SkinnedMeshRenderer>(true))
                Assert.That(r.updateWhenOffscreen, Is.False, id + "/" + r.name);
        StringAssert.Contains("ArtSwap.SetViewLayer(phone, PlayerHands.Instance.Layer);", Source("Scripts/UI/PhoneView.cs"));

        string hands = Source("Scripts/Player/PlayerHands.cs");
        StringAssert.Contains("UpdateClothes(InventoryManager.Instance.IsWorn(ClothingRules.CoatId), InventoryManager.Instance.IsWorn(ClothingRules.MittensId))", hands);
        StringAssert.Contains("if (!HandsClothes.IsGarment(r.name))", hands);
    }
}
