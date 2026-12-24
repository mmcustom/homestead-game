using System.IO;
using NUnit.Framework;
using UnityEngine;

// A simpler New Game (docs/superpowers/specs/2026-12-23-new-game-setup-design.md; Mike, 2026-12-23): the homesteader's name and Male or Female on
// the first screen, no parcel list; the name is saved and shown on the slot list and the journal heading.
public class HomesteaderTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    // --- Task 1: the rules ---

    [Test]
    public void ABlankOrEmptiedNameIsHomesteader()
    {
        Assert.That(HomesteaderRules.Clean(null), Is.EqualTo("Homesteader"));
        Assert.That(HomesteaderRules.Clean(""), Is.EqualTo("Homesteader"));
        Assert.That(HomesteaderRules.Clean("   "), Is.EqualTo("Homesteader"));
        Assert.That(HomesteaderRules.Clean("<>"), Is.EqualTo("Homesteader"));
        Assert.That(HomesteaderRules.DefaultName, Is.EqualTo("Homesteader"));
        Assert.That(HomesteaderRules.MaxLength, Is.EqualTo(24));
    }

    [Test]
    public void SpacesAreTidied()
    {
        Assert.That(HomesteaderRules.Clean("  Mike   Mack "), Is.EqualTo("Mike Mack"));
        Assert.That(HomesteaderRules.Clean("A\tB\nC"), Is.EqualTo("A B C"));
    }

    [Test]
    public void RichTextBracketsAreRemoved()
    {
        Assert.That(HomesteaderRules.Clean("<b>Bob</b>"), Is.EqualTo("bBob/b"));
    }

    [Test]
    public void ALongNameIsCutTo24WithNoTrailingSpace()
    {
        string cut = HomesteaderRules.Clean(new string('x', 23) + " yz");
        Assert.That(cut.Length, Is.LessThanOrEqualTo(24));
        Assert.That(cut.EndsWith(" "), Is.False);
        Assert.That(HomesteaderRules.Clean(new string('a', 40)), Is.EqualTo(new string('a', 24)));
    }

    [Test]
    public void TheJournalHeadingIsPossessive()
    {
        Assert.That(HomesteaderRules.JournalTitle("Mike"), Is.EqualTo("Mike's Field Journal"));
        Assert.That(HomesteaderRules.JournalTitle("James"), Is.EqualTo("James' Field Journal"));
        Assert.That(HomesteaderRules.JournalTitle("Homesteader"), Is.EqualTo("Field Journal"));
        Assert.That(HomesteaderRules.JournalTitle(null), Is.EqualTo("Field Journal"));
    }

    [Test]
    public void TheSlotLabelAddsANameOnlyWhenThereIsOne()
    {
        Assert.That(HomesteaderRules.SlotLabel("Slot 3", "Mike"), Is.EqualTo("Slot 3 \u00b7 Mike"));
        Assert.That(HomesteaderRules.SlotLabel("Slot 3", ""), Is.EqualTo("Slot 3"));
        Assert.That(HomesteaderRules.SlotLabel("Slot 3", null), Is.EqualTo("Slot 3"));
        Assert.That(HomesteaderRules.SlotLabel("Slot 3", "Homesteader"), Is.EqualTo("Slot 3"));
    }

    [Test]
    public void ANewGameStartsOnMediumSkin()
    {
        HandsLook look = HomesteaderRules.NewGameLook(ArmsKind.Female);
        Assert.That(look.arms, Is.EqualTo(ArmsKind.Female));
        Assert.That(look.tone, Is.EqualTo(2));
        Assert.That(HomesteaderRules.NewGameLook(ArmsKind.Male).tone, Is.EqualTo(2));
    }

    // --- Task 2: saved with the game, shown on the slot list and the journal ---

    [Test]
    public void TheNameIsSavedInThePlayerFileAndResetForEachGame()
    {
        string manager = SourceText("Scripts/Managers/HomesteaderManager.cs");
        Assert.That(manager, Does.Contain("string ISaveable.SaveFile => \"player\";"));
        Assert.That(manager, Does.Contain("string ISaveable.SaveKey => \"homesteader\";"));
        Assert.That(manager, Does.Contain("HomesteaderRules.Clean("), "a loaded or typed name is always cleaned");
        Assert.That(SourceText("Scripts/Managers/GameManager.cs"), Does.Contain("HomesteaderManager.Instance.ResetForNewGame();"),
                    "reset with the other managers: a new game takes the typed name, a load starts from the default and restores its own");
    }

    [Test]
    public void RestartAfterALossKeepsTheNameAndTheArms()
    {
        string game = SourceText("Scripts/Managers/GameManager.cs");
        int restart = game.IndexOf("public void RestartGame()");
        int start = game.IndexOf("StartNewGame((Difficulty)s.difficulty, null, land);", restart);
        string body = game.Substring(restart, start - restart);
        Assert.That(body, Does.Contain("HomesteaderManager.PendingNewGame = HomesteaderManager.CurrentName;"));
        Assert.That(body, Does.Contain("HandsLookManager.PendingNewGame = HandsLookManager.Look;"));
    }

    [Test]
    public void TheSlotListShowsTheName()
    {
        string save = SourceText("Scripts/Managers/SaveManager.cs");
        Assert.That(save, Does.Contain("homesteader = HomesteaderManager.CurrentName,"));
        Assert.That(save, Does.Contain("info.Homesteader = data.homesteader ?? \"\";"), "an old save has no name");
        Assert.That(SourceText("Scripts/UI/SlotPanel.cs"), Does.Contain("HomesteaderRules.SlotLabel(info.Name, info.Homesteader)"));
    }

    [Test]
    public void TheJournalHeadingUsesTheName()
    {
        Assert.That(SourceText("Scripts/UI/JournalScreen.cs"), Does.Contain("HomesteaderRules.JournalTitle(HomesteaderManager.CurrentName)"));
    }

    // --- Task 3: the New Game screen and the land step ---

    [Test]
    public void TheFirstScreenAsksForANameAndMaleOrFemaleNotTheArmsRow()
    {
        string menu = SourceText("Scripts/UI/MainMenuController.cs");
        Assert.That(menu, Does.Contain("HomesteaderManager.PendingNewGame = HomesteaderRules.Clean("));
        Assert.That(menu, Does.Contain("HandsLookManager.PendingNewGame = HomesteaderRules.NewGameLook("));
        Assert.That(menu, Does.Not.Contain("HandsLookPicker.Build("), "skin tone is changed in the pause menu now");
        Assert.That(menu, Does.Contain("characterLimit = HomesteaderRules.MaxLength"));
        Assert.That(menu, Does.Contain("ShowDifficulty();"), "the Restart after a loss still opens the first screen");
    }

    [Test]
    public void TheLandStepOpensOnTheStarterDealWithNoParcelList()
    {
        string land = SourceText("Scripts/UI/LandPurchasePanel.cs");
        Assert.That(land, Does.Contain("GoTo(HasSavings ? Step.Split : Step.Summary);"), "Pioneer (no savings) opens on the loan summary");
        Assert.That(land, Does.Not.Contain("GoTo(Step.Land);"), "the parcel list is never shown");
        Assert.That(land, Does.Contain("if (step == Step.Summary && HasSavings)\n            GoTo(Step.Split);\n        else\n        {"),
                    "Back from the first step shown returns to the first New Game screen");
    }
}
