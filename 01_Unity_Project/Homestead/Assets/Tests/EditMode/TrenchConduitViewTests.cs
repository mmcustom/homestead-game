using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Buried utilities T6 (2026-12-27; after Playtest A, Mike): E on a trench stake lays the conduit and sweeps; the wire is pulled at either panel ("we should
// click on the either panel to pull in the wire"); the stakes go once the trench is back-filled; the conduit, sweeps, risers and the shed's main panel
// where the run comes in are drawn, and each panel has its breaker (a switch for now) on E.
public class TrenchConduitViewTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp");
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));

    static string Prompt(bool laid, bool wired, string layProblem) =>
        (string)Game("TrenchStake").GetMethod("PromptFor", Any).Invoke(null, new object[] { TrenchRules.Kind.Cable, laid, wired, layProblem, "Pole Barn" });

    [Test]
    public void TheStakeOffersToLayTheConduit()
    {
        Assert.That(Prompt(false, false, null), Is.EqualTo("Lay conduit and sweeps to the Pole Barn"));
        Assert.That(Prompt(false, false, UtilityRules.TrenchNotDug), Is.EqualTo("Trench stake (cable, 0.6 m)"));
        Assert.That(Prompt(true, false, UtilityRules.Laid), Is.EqualTo("Trench stake (cable, 0.6 m)"), "the wire is pulled at a panel, not the stake");
        // Playtest A (Mike): a dug trench that can't take conduit says why on the stake itself, without pressing E.
        Assert.That(Prompt(false, false, UtilityRules.NoSource), Is.EqualTo("Trench stake (cable, 0.6 m): " + UtilityRules.NoSource));
        Assert.That(Prompt(false, false, UtilityRules.NoPanel("Pole Barn")), Is.EqualTo("Trench stake (cable, 0.6 m): fit a panel at the Pole Barn first"));
    }

    // Playtest A (Mike): a power trench was filled with nothing in it and no word. Filling an empty cable trench now asks first.
    [Test]
    public void FillingAnEmptyPowerTrenchAsksFirst()
    {
        MethodInfo warn = Game("AxeTool").GetMethod("FillNeedsWarning", Any);
        object trench = Activator.CreateInstance(Game("TrenchSave"));
        Type t = trench.GetType();
        t.GetField("dug").SetValue(trench, new List<bool> { true, true });
        t.GetField("filled").SetValue(trench, new List<bool> { false, false });
        Assert.That(warn.Invoke(null, new[] { trench }), Is.True, "a cable trench with nothing laid, none filled yet");
        t.GetField("laid").SetValue(trench, "conduit");
        Assert.That(warn.Invoke(null, new[] { trench }), Is.False, "conduit in it");
        t.GetField("laid").SetValue(trench, "");
        t.GetField("filled").SetValue(trench, new List<bool> { true, false });
        Assert.That(warn.Invoke(null, new[] { trench }), Is.False, "already started filling");
        t.GetField("filled").SetValue(trench, new List<bool> { false, false });
        t.GetField("kind").SetValue(trench, (int)TrenchRules.Kind.Pipe);
        Assert.That(warn.Invoke(null, new[] { trench }), Is.False, "a pipe trench (no water lines yet)");
        StringAssert.Contains("FillNeedsWarning(", Source("Scripts/Player/AxeTool.cs"));
    }

    [Test]
    public void TheStakeLaysAndThePanelsPull()
    {
        string visuals = Source("Scripts/World/TrenchVisuals.cs");
        StringAssert.Contains(".LayConduit(", visuals);
        string stake = visuals.Substring(visuals.IndexOf("public class TrenchStake", StringComparison.Ordinal));
        StringAssert.DoesNotContain(".PullWire(", stake);
        StringAssert.Contains(".PullWire(", Source("Scripts/World/PanelSwitch.cs"));
    }

    // Both panels: the building's (by its id) and the shed's main panel where a run comes in (by the run's trench).
    static string PanelPrompt(string where, bool canPull, bool on) =>
        (string)Game("PanelSwitch").GetMethod("PromptFor", Any).Invoke(null, new object[] { where, "Pole Barn", canPull, on });

    [Test]
    public void EachPanelPullsTheWireThenSwitches()
    {
        Assert.That(PanelPrompt("main", true, false), Is.EqualTo("Pull the wire to the Pole Barn"));
        Assert.That(PanelPrompt("main", false, false), Is.EqualTo("Breaker for the Pole Barn: off - turn on"));
        Assert.That(PanelPrompt("main", false, true), Is.EqualTo("Breaker for the Pole Barn: on - turn off"));
        Assert.That(PanelPrompt("building", true, false), Is.EqualTo("Pull the wire from the Power Shed"));
        Assert.That(PanelPrompt("building", false, false), Is.EqualTo("Pole Barn main breaker: off - turn on"));
        StringAssert.Contains("PanelSwitch", Source("Scripts/World/PanelViews.cs"), "the building's panel takes E");
        StringAssert.Contains("PanelSwitch", Source("Scripts/World/TrenchVisuals.cs"), "the shed's main panel takes E");
    }

    [Test]
    public void StakesGoOnceBackFilled()
    {
        MethodInfo shows = Game("TrenchVisuals").GetMethod("ShowsStakes", Any);
        object trench = Activator.CreateInstance(Game("TrenchSave"));
        Type t = trench.GetType();
        t.GetField("dug").SetValue(trench, new List<bool> { true, true });
        t.GetField("filled").SetValue(trench, new List<bool> { true, false });
        Assert.That(shows.Invoke(null, new[] { trench }), Is.True, "half filled");
        t.GetField("filled").SetValue(trench, new List<bool> { true, true });
        Assert.That(shows.Invoke(null, new[] { trench }), Is.False, "back-filled");
        t.GetField("dug").SetValue(trench, new List<bool> { false, false });
        t.GetField("filled").SetValue(trench, new List<bool> { false, false });
        Assert.That(shows.Invoke(null, new[] { trench }), Is.True, "just laid out");
    }

    [Test]
    public void TheStatusSaysWhatComesNext()
    {
        MethodInfo status = Game("TrenchStake").GetMethod("StatusFor", Any);
        string Say(float dug, float filled, bool laid, bool wired) =>
            (string)status.Invoke(null, new object[] { "cable", 12f, dug, filled, laid, wired });
        StringAssert.Contains("panel", Say(12f, 0f, false, false), "fit the building's panel before the conduit");
        StringAssert.Contains("either panel to pull the wire", Say(12f, 0f, true, false));
        StringAssert.Contains("fill", Say(12f, 0f, true, true));
        StringAssert.Contains("breaker", Say(12f, 0f, true, true));
        StringAssert.Contains("5 of 12 m filled", Say(12f, 5f, true, false));
    }

    [Test]
    public void ConduitSweepsAndRisersAreDrawn()
    {
        string visuals = Source("Scripts/World/TrenchVisuals.cs");
        StringAssert.Contains("\"Art/util_conduit\"", visuals);
        StringAssert.Contains("\"Art/util_sweep90\"", visuals);
        StringAssert.Contains("\"Art/util_strut\"", visuals);
        StringAssert.Contains("DrawRun(", visuals);
    }
}
