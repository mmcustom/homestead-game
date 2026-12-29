using NUnit.Framework;
using UnityEngine;

// Light fixtures (2026-12-28, docs/superpowers/specs/2026-12-28-light-fixtures-design.md; Mike: "just because a building has electric to it, doesn't mean
// there are lights in the building"): the parts, what they cost and draw, when each is lit, and where they are sold and booked. LightRules is in
// Homestead.Economy.
public class LightRulesTests
{
    [Test]
    public void ThePartsPricesAndWatts()
    {
        Assert.That(LightRules.ItemOf(LightRules.Kind.Ceiling), Is.EqualTo("light_ceiling"));
        Assert.That(LightRules.ItemOf(LightRules.Kind.Shop), Is.EqualTo("light_shop"));
        Assert.That(LightRules.ItemOf(LightRules.Kind.Outdoor), Is.EqualTo("light_outdoor"));
        Assert.That(LightRules.ItemOf(LightRules.Kind.Switch), Is.EqualTo("light_switch"));
        Assert.That(LightRules.NameOf(LightRules.Kind.Ceiling), Is.EqualTo("Ceiling Light"));
        Assert.That(LightRules.NameOf(LightRules.Kind.Shop), Is.EqualTo("LED Shop Light"));
        Assert.That(LightRules.NameOf(LightRules.Kind.Outdoor), Is.EqualTo("Outdoor Light"));
        Assert.That(LightRules.NameOf(LightRules.Kind.Switch), Is.EqualTo("Single Pole Switch"));
        Assert.That(LightRules.CeilingCents, Is.EqualTo(2500));
        Assert.That(LightRules.ShopCents, Is.EqualTo(4000));
        Assert.That(LightRules.OutdoorCents, Is.EqualTo(3000));
        Assert.That(LightRules.SwitchCents, Is.EqualTo(300));
        Assert.That(LightRules.Watts(LightRules.Kind.Ceiling), Is.EqualTo(15));
        Assert.That(LightRules.Watts(LightRules.Kind.Shop), Is.EqualTo(40));
        Assert.That(LightRules.Watts(LightRules.Kind.Outdoor), Is.EqualTo(15));
        Assert.That(LightRules.Watts(LightRules.Kind.Switch), Is.EqualTo(0));
        Assert.That(LightRules.Overhead(LightRules.Kind.Ceiling) && LightRules.Overhead(LightRules.Kind.Shop), Is.True);
        Assert.That(LightRules.Overhead(LightRules.Kind.Outdoor) || LightRules.Overhead(LightRules.Kind.Switch), Is.False);
    }

    [Test]
    public void WhenEachIsLit()
    {
        Assert.That(LightRules.Lit(LightRules.Kind.Ceiling, true, true, false), Is.True, "on and powered, even at noon");
        Assert.That(LightRules.Lit(LightRules.Kind.Shop, false, true, true), Is.False, "switched off");
        Assert.That(LightRules.Lit(LightRules.Kind.Ceiling, true, false, true), Is.False, "no power");
        Assert.That(LightRules.Lit(LightRules.Kind.Outdoor, true, true, true), Is.True, "outdoor: dusk to dawn while its switch is on");
        Assert.That(LightRules.Lit(LightRules.Kind.Outdoor, false, true, true), Is.False, "its switch off (light switch wiring)");
        Assert.That(LightRules.Lit(LightRules.Kind.Outdoor, true, true, false), Is.False, "not by day");
        Assert.That(LightRules.Lit(LightRules.Kind.Switch, true, true, true), Is.False, "a switch is no light");
    }

    [Test]
    public void SoldAndBookedAsBuildingMaterials()
    {
        // the 3-Way Switch and the two cables since light switch wiring (2026-12-28)
        foreach (string id in new[] { LightRules.CeilingId, LightRules.ShopId, LightRules.OutdoorId, LightRules.SwitchId, LightRules.ThreeWayId, LightWiring.Cable2Id, LightWiring.Cable3Id })
        {
            Assert.That(System.Linq.Enumerable.Any(MarketCatalog.Table.Stock, r => r.itemId == id), Is.True, id + " is stocked");
            Assert.That(LedgerCategories.ForPurchase(id), Is.EqualTo(LedgerCategory.BuyBuildingMaterials), id);
            Assert.That(Resources.Load<ScriptableObject>("Items/Materials/" + id), Is.Not.Null, id + " item asset");
        }
        foreach (string id in new[] { UtilityRules.ConduitId, UtilityRules.SweepId, UtilityRules.PanelId, UtilityRules.OutdoorPanelId, UtilityRules.DisconnectId })
            Assert.That(LedgerCategories.PurchaseIsListed(id), Is.True, id + " (buried utilities) has its purchase category");
    }
}
