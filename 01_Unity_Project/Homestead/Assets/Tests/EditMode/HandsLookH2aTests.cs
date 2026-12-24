using System.IO;
using NUnit.Framework;
using UnityEngine;

// New hands H2a (Mike, 2026-11-30): the player's arms, male or female in three skin tones, chosen at New Game and in the pause menu, saved with the game.
public class HandsLookH2aTests
{
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    [Test]
    public void TheLooksAndTheirArt()
    {
        HandsLook d = HandsLookRules.Default;
        Assert.That(d.arms, Is.EqualTo(ArmsKind.Male));
        Assert.That(d.tone, Is.EqualTo(1));
        Assert.That(HandsLookRules.Clamp(new HandsLook { arms = ArmsKind.Female, tone = 9 }).tone, Is.EqualTo(1), "an out-of-range tone falls back");
        Assert.That(HandsLookRules.SkinMaterial(new HandsLook { arms = ArmsKind.Female, tone = 3 }), Is.EqualTo("hands_arm_female_skin_03"));
        Assert.That(HandsLookRules.IdlePrefab(ArmsKind.Male), Is.EqualTo("hands_player"), "the male arms keep the original swap point");
        Assert.That(HandsLookRules.Describe(new HandsLook { arms = ArmsKind.Female, tone = 2 }), Is.EqualTo("Female, medium skin"));
        foreach (ArmsKind kind in new[] { ArmsKind.Male, ArmsKind.Female })
        {
            Assert.That(Resources.Load<GameObject>("Art/" + HandsLookRules.IdlePrefab(kind)), Is.Not.Null, kind + " relaxed");
            Assert.That(Resources.Load<GameObject>("Art/" + HandsLookRules.GripPrefab(kind)), Is.Not.Null, kind + " gripping");
            for (int tone = 1; tone <= HandsLookRules.Tones; tone++)
                Assert.That(Resources.Load<Material>("Art/" + HandsLookRules.SkinMaterial(new HandsLook { arms = kind, tone = tone })), Is.Not.Null, kind + " tone " + tone);
        }
    }

    [Test]
    public void TheChoiceIsMadeKeptAndShown()
    {
        string game = Source("Scripts/Managers/GameManager.cs");
        StringAssert.Contains("HandsLookManager.Instance.ResetForNewGame()", game);
        string manager = Source("Scripts/Managers/HandsLookManager.cs");
        StringAssert.Contains("ISaveable.SaveKey => \"handslook\"", manager);
        // New Game asks Male or Female now, on Medium skin (2026-12-23); the skin tone is changed in the pause menu.
        StringAssert.Contains("HandsLookManager.PendingNewGame = HomesteaderRules.NewGameLook(chosenArms);", Source("Scripts/UI/MainMenuController.cs"));
        string pause = Source("Scripts/UI/PauseMenuController.cs");
        StringAssert.Contains("BuildArmsButton();", pause);
        StringAssert.Contains("HandsLookManager.Instance.Set(look)", pause);
        string hands = Source("Scripts/Player/PlayerHands.cs");
        StringAssert.Contains("RefreshLook(); // new hands H2a", hands);
        StringAssert.Contains("HandsLookRules.SkinMaterial(shownLook)", hands);
    }
}
