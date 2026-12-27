using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Terrain digging T4 (Mike, 2026-12-24: "when we dig out the dirt, we see it pile up next to our hole... it can be used as another resource", "digging
// should also dig up some rock or stone"). Dirt is a Material; a full Root Cellar dig gives 60 Dirt and 10 Stone onto the Dirt Heap beside it, worked out
// from the dig's progress, so an iron Shovel's fewer blows or a save half way through give the same.
public class DirtRulesTests
{
    static Type Find(string name) =>
        AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch (Exception) { return new Type[0]; } })
                 .First(t => t.Name == name);

    [Test]
    public void AFullDigGivesSixtyDirtAndTenStone()
    {
        Assert.That(DirtRules.DirtUpTo(1f, 60), Is.EqualTo(60));
        Assert.That(DirtRules.StoneUpTo(1f, 10), Is.EqualTo(10));
        Assert.That(DirtRules.DirtUpTo(0f, 60), Is.EqualTo(0));
        Assert.That(DirtRules.DirtUpTo(0.5f, 60), Is.EqualTo(30));
    }

    [Test]
    public void YieldFollowsProgressNotSwings()
    {
        foreach (int steps in new[] { 60, 45, 61, 7 })
        {
            int dirt = 0, stone = 0;
            float before = 0f;
            for (int i = 1; i <= steps; i++)
            {
                float after = i == steps ? 1f : before + 1f / steps;
                (int d, int s) = DirtRules.YieldBetween(before, after, 60, 10);
                dirt += d; stone += s;
                before = after;
            }
            Assert.That(dirt, Is.EqualTo(60), $"{steps} blows");
            Assert.That(stone, Is.EqualTo(10), $"{steps} blows");
        }
        // Uneven swings (work efficiency): still the same in the end.
        float[] marks = { 0f, 0.013f, 0.2f, 0.21f, 0.5f, 0.77f, 0.999f, 1f };
        int dd = 0, ss = 0;
        for (int i = 1; i < marks.Length; i++)
        {
            (int d, int s) = DirtRules.YieldBetween(marks[i - 1], marks[i], 60, 10);
            dd += d; ss += s;
        }
        Assert.That(dd, Is.EqualTo(60));
        Assert.That(ss, Is.EqualTo(10));
    }

    [Test]
    public void TheHeapGrows()
    {
        Assert.That(DirtRules.HeapScale(1, 0), Is.LessThan(DirtRules.HeapScale(30, 5)));
        Assert.That(DirtRules.HeapScale(30, 5), Is.LessThan(DirtRules.HeapScale(60, 10)));
        Assert.That(DirtRules.HeapScale(60, 10), Is.EqualTo(1f).Within(1e-4f));
        Assert.That(DirtRules.HeapScale(1, 0), Is.GreaterThanOrEqualTo(0.3f));
    }

    [Test]
    public void StoneComesOffFirst()
    {
        Assert.That(DirtRules.TakeOrder(2, 10), Does.StartWith("Take the Stone"));
        Assert.That(DirtRules.TakeOrder(0, 10), Is.EqualTo("Take the Dirt (10)"));
        Assert.That(DirtRules.TakeOrder(0, 0), Is.Null);
    }

    [Test]
    public void TheHeapTakesOnlyDirt()
    {
        Type pileType = Find("WoodPileState");
        object pile = Activator.CreateInstance(pileType);
        pileType.GetField("kind").SetValue(pile, Enum.Parse(Find("PileKind"), "DirtHeap"));
        var accepts = pileType.GetMethod("Accepts");
        Assert.That((bool)accepts.Invoke(pile, new object[] { "dirt" }), Is.True);
        Assert.That((bool)accepts.Invoke(pile, new object[] { "stone" }), Is.False, "Stone comes off the heap, it isn't stored on it");
        Assert.That((bool)accepts.Invoke(pile, new object[] { "logs" }), Is.False);
        // Not a store with a take-and-put screen: E takes everything that fits at once, lightest first, so the Stone (5 kg) before the Dirt (10 kg).
        Assert.That(Find("WoodManager").GetMethod("IsStore").Invoke(null, new[] { Enum.Parse(Find("PileKind"), "DirtHeap") }), Is.EqualTo(false));
        Assert.That(CartRules.Carries(DirtRules.DirtId), Is.True, "a Hand Cart carries Dirt like Stone and Clay");
    }

    [Test]
    public void DirtIsSoldNotBoughtBack()
    {
        MarketRow row = MarketCatalog.Rows.First(r => r.itemId == DirtRules.DirtId);
        Assert.That(row.baseCents, Is.EqualTo(DirtRules.DirtCents));
        Assert.That(DirtRules.DirtCents, Is.EqualTo(100));
        Assert.That(row.sellCents, Is.EqualTo(SupplyRules.NotBoughtBack));
    }

    [Test]
    public void DirtIsATenKiloMaterial()
    {
        ScriptableObject item = Resources.Load<ScriptableObject>("Items/Materials/dirt");
        Assert.That(item, Is.Not.Null);
        Type t = item.GetType();
        Assert.That(t.GetProperty("WeightKg").GetValue(item), Is.EqualTo(DirtRules.DirtKg));
        Assert.That(t.GetProperty("DisplayName").GetValue(item), Is.EqualTo("Dirt"));
        Assert.That(DirtRules.DirtId, Is.EqualTo(RootCellarRules.DirtId));
    }

    [Test]
    public void HoldingDirtOpensItsKnowHow()
    {
        Assert.That(KnowHowRules.ForItem(DirtRules.DirtId), Does.Contain(KnowHowRules.DirtTopsoil));
    }

    // Sunken pits (2026-12-26): the Saw Pit and Tanning Vat dig onto a heap of their own too, smaller than the cellar's.
    [Test]
    public void DigYieldFollowsTheSite()
    {
        Type wells = Find("WellsAndOuthouses"), kind = Find("PileKind");
        System.Reflection.MethodInfo of = wells.GetMethod("DigYieldOf", new[] { kind });
        (int, int) Of(string k) => ((int, int))of.Invoke(null, new[] { Enum.Parse(kind, k) });
        Assert.That(Of("RootCellarSite"), Is.EqualTo((60, 10)));
        Assert.That(Of("SawPitSite"), Is.EqualTo((20, 3)));
        Assert.That(Of("TanningVatSite"), Is.EqualTo((10, 2)));
        Assert.That(Of("WellSite"), Is.EqualTo((0, 0)));
        Assert.That(Of("SawPit"), Is.EqualTo((0, 0)), "only a site being dug");
    }

    [Test]
    public void HeapStandsClearOfTheRim()
    {
        System.Reflection.MethodInfo spot = Find("WellsAndOuthouses").GetMethod("HeapSpot", new[] { typeof(Vector3), typeof(float), typeof(string), typeof(Func<Vector3, bool>) });
        var origin = new Vector3(3f, 1f, -4f);
        foreach (string shape in new[] { GroundCutRules.RootCellarShape, GroundCutRules.SawPitShape, GroundCutRules.TanningVatShape, GroundCutRules.WellShape })
            foreach (float yaw in new[] { 0f, 30f, 90f })
            {
                CutRect apron = GroundCutRules.ApronRect(shape);
                Func<Vector3, bool> any = p => true;
                var at = (Vector3)spot.Invoke(null, new object[] { origin, yaw, shape, any });
                GroundCutRules.ToLocal(at.x, at.z, origin.x, origin.z, yaw, out float lx, out float lz);
                Assert.That(apron.Contains(lx, lz), Is.False, $"{shape} yaw {yaw}");
                Assert.That(Mathf.Min(Mathf.Abs(lx - apron.minX), Mathf.Abs(lx - apron.maxX), Mathf.Abs(lz - apron.minZ), Mathf.Abs(lz - apron.maxZ)), Is.GreaterThanOrEqualTo(1.5f), $"{shape}: a full heap's half-width past the rim");
            }
    }

    // The well's shaft (2026-12-26): its earth heaps by how deep it is - Shallow 10 Dirt and 2 Stone, Medium (and an old well) 20 and 4, Deep 30 and 6.
    [Test]
    public void WellDigYieldFollowsItsTier()
    {
        Type wells = Find("WellsAndOuthouses"), kind = Find("PileKind"), pile = Find("WoodPileState");
        System.Reflection.MethodInfo of = wells.GetMethod("DigYieldOf", new[] { pile });
        (int, int) Of(float depth)
        {
            object p = Activator.CreateInstance(pile);
            pile.GetField("kind").SetValue(p, Enum.Parse(kind, "WellSite"));
            pile.GetField("depthToWater").SetValue(p, depth);
            return ((int, int))of.Invoke(null, new[] { p });
        }
        Assert.That(Of(2f), Is.EqualTo((10, 2)));
        Assert.That(Of(4.5f), Is.EqualTo((20, 4)));
        Assert.That(Of(7f), Is.EqualTo((30, 6)));
        Assert.That(Of(0f), Is.EqualTo((20, 4)), "an old well counts as Medium");
        object saw = Activator.CreateInstance(pile);
        pile.GetField("kind").SetValue(saw, Enum.Parse(kind, "SawPitSite"));
        Assert.That(((int, int))of.Invoke(null, new[] { saw }), Is.EqualTo((20, 3)), "any other site as before");
    }
}
