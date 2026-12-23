using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

// The inventory grid and the HUD quick-key bar (Mike, 2026-12-22: "a grid layout for inventory and a quick key menu on the HUD"; keys hold tools,
// food and water; ten squares bottom centre; drag onto them in the inventory).
public class QuickKeyTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");

    // --- Task 1: the rules ---

    [Test]
    public void AKeyHoldsEquippableToolsAndFoodAndWaterOnly()
    {
        Assert.That(HotkeyRules.CanHold(true, false, false), Is.True);
        Assert.That(HotkeyRules.CanHold(true, true, false), Is.False, "Tent, Sleeping Bag, Weather Station");
        Assert.That(HotkeyRules.CanHold(false, false, true), Is.True, "food or water");
        Assert.That(HotkeyRules.CanHold(false, false, false), Is.False, "logs, stone, clothing");
    }

    [Test]
    public void APressEquipsPutsAwayOrUses()
    {
        Assert.That(HotkeyRules.OnPress(false, false, false, false), Is.EqualTo(KeyPress.Empty));
        Assert.That(HotkeyRules.OnPress(true, false, true, false), Is.EqualTo(KeyPress.NotCarried));
        Assert.That(HotkeyRules.OnPress(true, true, true, false), Is.EqualTo(KeyPress.Equip));
        Assert.That(HotkeyRules.OnPress(true, true, true, true), Is.EqualTo(KeyPress.PutAway));
        Assert.That(HotkeyRules.OnPress(true, true, false, false), Is.EqualTo(KeyPress.Consume));
        Assert.That(HotkeyRules.OnPress(true, false, false, false), Is.EqualTo(KeyPress.NotCarried), "the last one eaten: the key stays set"); // Review Focus 1
        Assert.That(HotkeyRules.EmptyFlash("3"), Is.EqualTo("Nothing on key 3."));
        Assert.That(HotkeyRules.NotCarriedFlash("Axe"), Is.EqualTo("Not carrying the Axe."));
    }

    [Test]
    public void ASquareLooksByWhatItHolds()
    {
        Assert.That(HotkeyRules.Look(false, false, false), Is.EqualTo(KeyLook.Empty));
        Assert.That(HotkeyRules.Look(true, false, false), Is.EqualTo(KeyLook.Dim));
        Assert.That(HotkeyRules.Look(true, true, false), Is.EqualTo(KeyLook.Normal));
        Assert.That(HotkeyRules.Look(true, true, true), Is.EqualTo(KeyLook.Equipped));
        Assert.That(HotkeyRules.CountText(1), Is.EqualTo(""));
        Assert.That(HotkeyRules.CountText(0), Is.EqualTo(""));
        Assert.That(HotkeyRules.CountText(12), Is.EqualTo("12"));
    }

    [Test]
    public void TheInventoryUsesTheRules() // Review Focus 2, 3
    {
        string src = SourceText("Scripts/Managers/InventoryManager.cs");
        Assert.That(src, Does.Contain("HotkeyRules.CanHold("));
        Assert.That(src, Does.Contain("HotkeyRules.OnPress("));
        Assert.That(src, Does.Contain("Food.Consume("));
    }

    // --- Task 2: the ten squares ---

    [Test]
    public void TheStripDrawsTenSquaresFromTheRules()
    {
        string src = SourceText("Scripts/UI/QuickKeyStrip.cs");
        Assert.That(src, Does.Contain("InventoryManager.HotkeySlots"));
        Assert.That(src, Does.Contain("HotkeyRules.Look("));
        Assert.That(src, Does.Contain("HotkeyRules.CountText("));
        Assert.That(src, Does.Contain("IDropHandler"));
        Assert.That(src, Does.Contain("HotkeysChanged -="), "unsubscribes");
    }

    // --- Task 3: the HUD bar ---

    [Test]
    public void TheHudBarSitsBottomCentreAndShowsOnlyInPlay()
    {
        string src = SourceText("Scripts/UI/QuickKeyHud.cs");
        Assert.That(src, Does.Contain("RuntimeInitializeOnLoadMethod"));
        Assert.That(src, Does.Contain("QuickKeyStrip.Create("));
        Assert.That(src, Does.Contain("GameState.Playing"));
    }

    // --- Task 4: the grid and the selected-item panel ---

    [Test]
    public void TheGridIsEightWide()
    {
        Assert.That(InventoryGridRules.GridColumns, Is.EqualTo(8));
        Assert.That(InventoryGridRules.Cell(0), Is.EqualTo((0, 0)));
        Assert.That(InventoryGridRules.Cell(9), Is.EqualTo((1, 1)));
    }

    [Test]
    public void EveryRowActionLivesOnInTheSelectedPanel()
    {
        string src = SourceText("Scripts/UI/InventoryScreen.cs");
        foreach (string a in new[] { "\"Drop\"", "\"Split\"", "\"Refill\"", "\"Salt\"", "\"Cancel\"", "QuantityStepper.Create(", "FreshnessOfPack(", "SeedAgeOfPack(", "FoodDetail(" })
            Assert.That(src, Does.Contain(a), a);
        Assert.That(src, Does.Contain("BuildSelectedPanel("));
        Assert.That(src, Does.Contain("QuickKeyStrip.Create("), "the editable strip along the bottom");
        Assert.That(src, Does.Contain("InventoryGridRules.GridColumns"));
        Assert.That(src, Does.Contain("Choose an item"), "a selection that is gone clears the panel"); // Review Focus 5
        Assert.That(src, Does.Not.Contain("CycleHotkey("), "the old Key button is gone");
        Assert.That(SourceText("Scripts/UI/GridItemDrag.cs"), Does.Contain("QuickKeyStrip.Dragging"));
    }
}
