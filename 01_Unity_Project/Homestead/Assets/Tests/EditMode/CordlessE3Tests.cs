using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Slice E3: cordless tools (Mike, 2026-11-28: faster versions of the hand tools - Chainsaw, Impact Driver, Circular Saw, Work Light; one shared 18 V pack that
// any tool takes, swapped and recharged at a Charger in a wired building; Workshop power tools later).
public class CordlessE3Tests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");
    static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);

    [Test]
    public void TheToolsAndPacksAreAtRealPrices()
    {
        Assert.That(CordlessRules.ChainsawCents, Is.EqualTo(25000L));
        Assert.That(CordlessRules.DriverCents, Is.EqualTo(13000L));
        Assert.That(CordlessRules.CircularSawCents, Is.EqualTo(20000L));
        Assert.That(CordlessRules.WorkLightCents, Is.EqualTo(9000L));
        Assert.That(CordlessRules.PackCents, Is.EqualTo(13000L), "an 18 V 5 Ah pack");
        Assert.That(CordlessRules.ChargerCents, Is.EqualTo(9000L));
        foreach (string id in new[] { CordlessRules.ChainsawId, CordlessRules.DriverId, CordlessRules.CircularSawId, CordlessRules.WorkLightId, CordlessRules.PackId, CordlessRules.ChargerId })
        {
            Assert.That(MarketCatalog.Table.Stock.Any(r => r.itemId == id), Is.True, id + " is stocked");
            Assert.That(LedgerCategories.ForPurchase(id), Is.EqualTo(LedgerCategory.BuyTools), id);
        }
        Assert.That(MarketCatalog.Table.Rows.Any(r => r.itemId == CordlessRules.EmptyPackId), Is.False, "an empty pack is not bought or sold");
        foreach (string id in new[] { CordlessRules.ChainsawId, CordlessRules.DriverId, CordlessRules.CircularSawId, CordlessRules.WorkLightId, CordlessRules.PackId, CordlessRules.EmptyPackId, CordlessRules.ChargerId })
        {
            Assert.That(KnowHowRules.ItemTip(id), Is.Not.Null.And.Not.Empty, id);
            Assert.That(KnowHowRules.ItemTip(id).Length, Is.LessThanOrEqualTo(80), id);
        }
    }

    [Test]
    public void OnePackRunsEveryTool()
    {
        Assert.That(CordlessRules.PackWh, Is.EqualTo(90f), "18 V x 5 Ah");
        Assert.That(CordlessRules.PackWh / CordlessRules.ChainsawWhPerBlow, Is.EqualTo(22.5f), "about twenty Chainsaw blows");
        Assert.That(CordlessRules.PackWh / CordlessRules.DriverWhPerBlow, Is.EqualTo(90f));
        Assert.That(CordlessRules.PackWh / CordlessRules.CircularSawWhPerBlow, Is.EqualTo(30f));
        Assert.That(CordlessRules.LightHours(CordlessRules.PackWh), Is.EqualTo(6f), "six hours of light");
        Assert.That(CordlessRules.WhPerBlow(AxeRules.AxeId), Is.EqualTo(0f), "a hand tool takes nothing from a pack");
        Assert.That(CordlessRules.Percent(45f), Is.EqualTo(50f));
        Assert.That(CordlessRules.SwingStamina(CordlessRules.ChainsawId, 4f), Is.EqualTo(2f), "half the effort");
        Assert.That(CordlessRules.SwingStamina(AxeRules.AxeId, 4f), Is.EqualTo(4f));
        Assert.That(CordlessRules.ChargeWhFromWall, Is.EqualTo(90f / 0.85f).Within(0.01f));
    }

    [Test]
    public void TheyAreFasterVersionsOfTheHandTools()
    {
        Assert.That(AxeRules.IsFellingTool(CordlessRules.ChainsawId), Is.True);
        Assert.That(AxeRules.FactorFor(CordlessRules.ChainsawId, 1.5f, 0.65f), Is.EqualTo(0.25f));
        Assert.That(AxeRules.FellBlows(10f, 1f, 0.25f), Is.InRange(2f, 3f), "a broad hardwood in two or three blows, not 10");
        Assert.That(CordlessRules.DriverBuildFactor, Is.EqualTo(2f), "half the Hammer's blows");
        Assert.That(CordlessRules.CutBlows, Is.LessThan(SawPitRules.StrokesPerPair));
        Assert.That(CordlessRules.LogsPerCut, Is.EqualTo(SawPitRules.LogsPerPair));
        Assert.That(CordlessRules.LumberPerCut, Is.EqualTo(SawPitRules.LumberPerPair), "the same Lumber as the Saw Pit, faster");
        string axe = SourceText("Scripts/Player/AxeTool.cs");
        Assert.That(axe, Does.Contain("equipped == WoodManager.HammerId || equipped == CordlessRules.DriverId"));
        Assert.That(axe, Does.Contain("Efficiency * (Equipped == CordlessRules.DriverId ? CordlessRules.DriverBuildFactor : 1f)"));
        Assert.That(axe, Does.Contain("void UpdateCircularSaw()"));
        Assert.That(axe, Does.Contain("CordlessTools.CanDraw(CordlessRules.WhPerBlow(tool))"), "no charge, no blow");
        Assert.That(SourceText("Scripts/Managers/WoodManager.cs"), Does.Contain("EquippedTool.Id == CordlessRules.DriverId"), "the driver counts as the Hammer");
        Assert.That(SourceText("Scripts/Survival/PortableLight.cs"), Does.Contain("CordlessTools.Draw(CordlessRules.WorkLightWatts * hours)"));
    }

    [Test]
    public void TheyAreHeldInTheHands()
    {
        foreach (string id in CordlessRules.ToolIds)
            Assert.That(ToolWork.IsViewTool(id), Is.True, id);
        Assert.That(HeldTools.IsTwoHanded(CordlessRules.ChainsawId), Is.True);
        Assert.That(HeldTools.IsTwoHanded(CordlessRules.CircularSawId), Is.True);
        Assert.That(HeldTools.IsTwoHanded(CordlessRules.DriverId), Is.False);
        Assert.That(ToolWork.KindFor(CordlessRules.ChainsawId, false), Is.EqualTo(WorkKind.Saw));
        Assert.That(ToolWork.KindFor(CordlessRules.DriverId, false), Is.EqualTo(WorkKind.Build));
    }

    [Test]
    public void TheChargerIsAppendedAndSavedPacksLoad()
    {
        string[] names = Enum.GetNames(Find("PileKind"));
        Assert.That(names, Does.Contain("BatteryCharger"));
        Assert.That(SourceText("Scripts/Managers/WoodManager.cs"), Does.Contain("PileKind.SinkFaucet, PileKind.BatteryCharger,"), "on the Build tab");
        Assert.That(SourceText("Scripts/Managers/PowerManager.cs"), Does.Contain("CordlessTools.Hour(WoodManager.Instance);"));
        var save = Find("PortableLightSaveData");
        Assert.That(save.GetField("packWh"), Is.Not.Null, "the pack in the tools is saved with the player");
        object old = JsonUtility.FromJson("{\"torchHoursLeft\":1,\"lanternFuelHours\":2}", save);
        Assert.That((float)save.GetField("packWh").GetValue(old), Is.EqualTo(0f), "an older save loads with no pack in");
    }

    [Test]
    public void TheKnowHowAndTheArt()
    {
        Assert.That(KnowHowRules.Entries.Any(e => e.title == "Cordless Tools and Battery Packs"), Is.True);
        foreach (string id in new[] { "item_chainsaw", "item_impact_driver", "item_circular_saw", "item_work_light", "item_battery_pack", "item_battery_pack_empty",
                                      "item_battery_charger", "structure_batterycharger" })
            Assert.That(Resources.Load<GameObject>("Art/" + id), Is.Not.Null, id);
        var charger = Resources.Load<GameObject>("Art/structure_batterycharger");
        for (int i = 1; i <= CordlessRules.ChargerBays; i++)
            Assert.That(charger.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Pack_" + i), Is.True, "Pack_" + i);
    }
}
