using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Forest Environment F3: four more wild mushrooms, in mapped patches and scattered through the woods (Mike, 2026-11-30).
public class MushroomsF3Tests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void EachMushroomHasItsSeason()
    {
        // 0 Spring, 1 Summer, 2 Fall, 3 Winter.
        Assert.That(MushroomRules.InSeason(MushroomRules.Kind.Honey, 2, 0.5f), Is.True);
        Assert.That(MushroomRules.InSeason(MushroomRules.Kind.Honey, 1, 0.9f), Is.False);
        Assert.That(MushroomRules.InSeason(MushroomRules.Kind.Beech, 3, 0.2f), Is.True, "beech mushrooms into early Winter");
        Assert.That(MushroomRules.InSeason(MushroomRules.Kind.Beech, 3, 0.6f), Is.False);
        Assert.That(MushroomRules.InSeason(MushroomRules.Kind.Russula, 1, 0.1f), Is.True);
        Assert.That(MushroomRules.InSeason(MushroomRules.Kind.Russula, 2, 0.7f), Is.False, "russulas only into early Fall");
        Assert.That(MushroomRules.InSeason(MushroomRules.Kind.MilkCap, 1, 0.2f), Is.False, "milk caps from late Summer");
        Assert.That(MushroomRules.InSeason(MushroomRules.Kind.MilkCap, 1, 0.6f), Is.True);
        foreach (MushroomRules.Kind k in System.Enum.GetValues(typeof(MushroomRules.Kind)))
            Assert.That(MushroomRules.InSeason(k, 0, 0.5f), Is.False, k + ": none in Spring");
        Assert.That(MushroomRules.WildYield(MushroomRules.Kind.Honey), Is.EqualTo(2));
        Assert.That(MushroomRules.WildYield(MushroomRules.Kind.Russula), Is.EqualTo(1));
    }

    [Test]
    public void TheyCookDryAndSell()
    {
        string cooking = SourceText("Scripts/Survival/Cooking.cs");
        foreach (string id in new[] { "HoneyId", "BeechId", "RussulaId", "MilkCapId" })
            Assert.That(cooking, Does.Contain($"{{ MushroomRules.{id}, MushroomRules.CookedId }}"));
        foreach (string id in MushroomRules.RawIds)
        {
            Assert.That(DryingRules.TryFind(id, out string dried, out _), Is.True, id);
            Assert.That(dried, Is.EqualTo(DryingRules.DriedMushroomsId));
            Assert.That(KnowHowRules.ForItem(id), Is.EqualTo(new[] { KnowHowRules.Mushrooms }));
            Assert.That(KnowHowRules.ItemTip(id).Length, Is.LessThanOrEqualTo(80));
            MarketRow row = MarketCatalog.Rows.First(r => r.itemId == id);
            Assert.That(row.group, Is.EqualTo(MarketGroup.Forage));
            Assert.That(row.kind, Is.EqualTo(MarketKind.Bought));
        }
        Assert.That(MarketCatalog.Rows.Any(r => r.itemId == MushroomRules.CookedId), Is.True);
        Assert.That(KnowHowRules.TryGet(KnowHowRules.Mushrooms, out KnowHowRules.Entry entry), Is.True);
        Assert.That(entry.body, Does.Contain("None of these is safe raw"));
    }

    [Test]
    public void PatchesAndWildFindsAreWired()
    {
        string placer = SourceText("Scripts/Editor/ForagePlacer.cs");
        foreach (string id in new[] { "HoneyId", "BeechId", "RussulaId", "MilkCapId" })
            Assert.That(placer.Split(new[] { $"S(MushroomRules.{id}," }, System.StringSplitOptions.None).Length - 1, Is.EqualTo(2), id + ": two patches");
        Assert.That(SourceText("Scripts/Foraging/ForageSpecies.cs"), Does.Contain("case ForageLook.PackMushroom: return ForageType.Mushrooms;"));
        Assert.That(SourceText("Scripts/Managers/GameManager.cs"), Does.Contain("WildMushroomManager.Instance.ResetMushrooms();"));
        string manager = SourceText("Scripts/Managers/WildMushroomManager.cs");
        Assert.That(manager, Does.Contain("MushroomRules.InSeason(mushroom.MushroomKind, season, progress)"));
        Assert.That(manager, Does.Contain("string ISaveable.SaveKey => \"wildmushrooms\";"));
    }
}
