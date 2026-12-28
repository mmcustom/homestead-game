using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Buried utilities part 1 (2026-12-27): the conduit, sweeps, panels and disconnect at the Trading Post, and the old Buried Cable as Building Wire.
public class UtilityPartsTests
{
    static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp");

    static object Item(string id) => Game("ItemDatabase").GetMethod("Get", new[] { typeof(string) }).Invoke(null, new object[] { id });

    static readonly (string id, long cents)[] Parts =
    {
        (UtilityRules.ConduitId, UtilityRules.ConduitCents),
        (UtilityRules.SweepId, UtilityRules.SweepCents),
        (UtilityRules.PanelId, UtilityRules.PanelCents),
        (UtilityRules.OutdoorPanelId, UtilityRules.OutdoorPanelCents),
        (UtilityRules.DisconnectId, UtilityRules.DisconnectCents),
    };

    [Test]
    public void TheFivePartsExistWithPricesAndWeights()
    {
        foreach ((string id, long cents) in Parts)
        {
            object item = Item(id);
            Assert.That(item, Is.Not.Null, id);
            Assert.That((float)item.GetType().GetField("weightKg", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(item), Is.GreaterThan(0f), id);
            Assert.That(MarketCatalog.Rows.Any(r => r.itemId == id && r.baseCents == cents), Is.True, id + " in the catalog at its price");
            var asset = Resources.Load<ScriptableObject>("Market/MarketData");
            var rows = (Array)asset.GetType().GetField("rows").GetValue(asset);
            Assert.That(rows.Cast<MarketRow>().Any(r => r.itemId == id), Is.True, id + " in the MarketData asset");
            Assert.That(Game("ItemIcons").GetMethod("For", new[] { typeof(string) }).Invoke(null, new object[] { id }), Is.Not.Null, id + " has an icon");
        }
        Assert.That(UtilityRules.ConduitCents, Is.InRange(800L, 1600L), "a 1 in Sch 40 stick, 2026");
        Assert.That(UtilityRules.DisconnectCents, Is.InRange(2500L, 7000L), "a 30 A fused pullout, 2026");
    }

    [Test]
    public void BuriedCableIsNowBuildingWire()
    {
        object wire = Item(PowerRules.CableId);
        Assert.That(wire, Is.Not.Null);
        PropertyInfo name = wire.GetType().GetProperty("DisplayName");
        Assert.That(name.GetValue(wire), Is.EqualTo("Building Wire"));
        Assert.That(PowerRules.CableNeeded(40), Does.Contain("Building Wire"));
    }
}
