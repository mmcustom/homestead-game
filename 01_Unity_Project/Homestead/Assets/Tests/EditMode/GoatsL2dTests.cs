using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Slice L2d: escapes, coyotes and hooves (Mike, 2026-11-29: deer fence holds goats and wattle doesn't; walk up and press E to lead one home; a shed door you
// shut at night; hoof trimming done yourself with the tools, or by the Vet in its own slice).
public class GoatsL2dTests
{
    static string SourceText(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative)).Replace("\r\n", "\n");
    static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);

    [Test]
    public void GoatsHopWattleButNotDeerFenceOrAShutDoor()
    {
        Assert.That(GoatRules.MayEscape(true, false, false, false, false), Is.True, "a wattle pen, the door open");
        Assert.That(GoatRules.MayEscape(true, true, false, false, false), Is.False, "deer fence holds them");
        Assert.That(GoatRules.MayEscape(true, false, true, false, false), Is.False, "shut in");
        Assert.That(GoatRules.MayEscape(false, false, false, false, false), Is.False, "no pen: they stay by the shed");
        Assert.That(GoatRules.MayEscape(true, false, false, true, false), Is.False, "on the Milk Stand");
        Assert.That(GoatRules.MayEscape(true, false, false, false, true), Is.False, "already out");
        Assert.That(GoatRules.EscapeChancePerDay, Is.InRange(0.03f, 0.1f), "now and then");
        Assert.That(GoatRules.ComeHomeHour, Is.GreaterThan(GoatRules.EscapeHour));
    }

    [Test]
    public void ACoyoteIsKeptOutByTheDoorOrDeerFence()
    {
        Assert.That(GoatRules.CoyoteGetsIn(false, false), Is.True);
        Assert.That(GoatRules.CoyoteGetsIn(true, false), Is.False);
        Assert.That(GoatRules.CoyoteGetsIn(false, true), Is.False);
        Assert.That(GoatRules.CoyoteEarliest, Is.GreaterThan(GoatRules.CoyoteRollHour));
        Assert.That(GoatRules.DoorPrompt(false), Does.Contain("coyotes"));
    }

    [Test]
    public void HoovesNeedTrimmingEveryTwoMonthsOrSheGoesLame()
    {
        Assert.That(GoatRules.HoovesDue(59f), Is.False);
        Assert.That(GoatRules.HoovesDue(60f), Is.True);
        Assert.That(GoatRules.Lame(90f), Is.True);
        Assert.That(GoatRules.MayTrim(29f), Is.False);
        Assert.That(GoatRules.MayTrim(30f), Is.True);
        Assert.That(GoatRules.HoofWords(10f), Is.Null);
        float sound = 0f, lame = 0f;
        float u1 = 0f, f1 = 1f, h1 = 0f, u2 = 0f, f2 = 1f, h2 = 0f;
        for (int h = 0; h < 24 * 20; h++)
        {
            GoatRules.MilkHour(50f, 0, true, 1f, ref u1, ref f1, ref h1);
            GoatRules.MilkHour(50f, 0, true, GoatRules.LameMilk, ref u2, ref f2, ref h2);
            if (h % 12 == 11)
            {
                sound += u1; lame += u2; u1 = 0f; u2 = 0f;
            }
        }
        Assert.That(lame / sound, Is.EqualTo(GoatRules.LameMilk).Within(0.02f), "a lame goat gives a third less");
    }

    [Test]
    public void TheTrimmersAreSoldAndKnowHow50()
    {
        Assert.That(MarketCatalog.Rows.Any(r => r.itemId == GoatRules.TrimmersId && r.kind == MarketKind.Stocked), Is.True);
        Assert.That(LedgerCategories.PurchaseIsListed(GoatRules.TrimmersId), Is.True);
        Assert.That(KnowHowRules.ItemTip(GoatRules.TrimmersId), Is.Not.Null.And.Length.LessThanOrEqualTo(80));
        Assert.That(Resources.LoadAll<ScriptableObject>("Items").Any(o => o.name == GoatRules.TrimmersId), Is.True, "item asset");
        Assert.That(KnowHowRules.ForHappening(KnowHowRules.Happening.GoatsGuarded), Is.EqualTo(new[] { KnowHowRules.Herd }));
        Assert.That(KnowHowRules.TryGet(KnowHowRules.Herd, out var entry), Is.True);
        Assert.That(entry.title, Is.EqualTo("Guarding the Herd"));
        string doc = File.ReadAllText(Path.Combine(Application.dataPath, "../../../05_Documentation/Game_Systems/Journal_KnowHow_Text.md")).Replace("\r\n", "\n");
        Assert.That(doc, Does.Contain("## 50. Guarding the Herd"));
        foreach (string para in entry.body.Split(new[] { "\n\n" }, StringSplitOptions.None))
            Assert.That(doc, Does.Contain(para), "word for word in the journal doc");
    }

    [Test]
    public void TheHooksAreInPlace()
    {
        Assert.That(Find("LooseGoat"), Is.Not.Null);
        Assert.That(SourceText("Scripts/Player/MeleeAttack.cs"), Does.Contain("MilkStand.TrimStroke(player)"));
        Assert.That(SourceText("Scripts/World/GardenBeds.cs"), Does.Contain("public static string GoatNibble("));
        string stock = SourceText("Scripts/Managers/LivestockManager.cs");
        Assert.That(stock, Does.Contain("public float hoofDays;"));
        Assert.That(stock, Does.Contain("Coyote(shed, goats, hourOfDay);"));
    }
}
