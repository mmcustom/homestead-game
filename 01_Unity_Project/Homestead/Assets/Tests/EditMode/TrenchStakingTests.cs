using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Auto-routed conduit trenches (2026-12-28, docs/superpowers/specs/2026-12-28-auto-routed-conduit-trench-design.md): E on a building's fitted panel
// stakes a trench to it from the Power Shed or a building with power (Q picks the next, nearest first), or says why it can't. Game types by reflection.
public class TrenchStakingTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type S => Type.GetType("TrenchStaking, Assembly-CSharp");
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));

    static List<int> Sources(int target, params (int id, bool isShed, bool hasRun, bool canFeed, float distance)[] candidates)
    {
        Assert.That(S, Is.Not.Null, "TrenchStaking");
        return (List<int>)S.GetMethod("SourcesFor", Any).Invoke(null, new object[] { target, new List<(int, bool, bool, bool, float)>(candidates) });
    }

    static string Blocked(bool hasPanel, bool fed, bool staked, int sources, string name)
    {
        Assert.That(S, Is.Not.Null, "TrenchStaking");
        return (string)S.GetMethod("BlockedReason", Any).Invoke(null, new object[] { hasPanel, fed, staked, sources, name });
    }

    [Test]
    public void SourcesAreShedsAndPoweredBuildingsNearestFirst()
    {
        List<int> s = Sources(5, (1, true, false, true, 40f), (2, false, true, true, 12f), (3, false, false, true, 5f), (5, false, true, true, 0f));
        Assert.That(s, Is.EqualTo(new List<int> { 2, 1 }), "the powered cabin (12 m), then the shed (40 m); not the unpowered one, not itself");
    }

    [Test]
    public void TheWellAndUnpoweredBuildingsAreNotSources()
    {
        List<int> s = Sources(5, (7, false, true, false, 3f), (8, false, false, true, 4f));
        Assert.That(s, Is.Empty, "a well with its run can't feed; an unpowered building has nothing to pass on");
    }

    [Test]
    public void SaysWhyItCantStake()
    {
        Assert.That(Blocked(true, false, false, 2, "Pole Barn"), Is.Null);
        Assert.That(Blocked(false, false, false, 2, "Pole Barn"), Is.EqualTo("fit a panel at the Pole Barn first"));
        Assert.That(Blocked(true, true, false, 2, "Pole Barn"), Is.EqualTo("the Pole Barn has its run already"));
        Assert.That(Blocked(true, false, true, 2, "Pole Barn"), Is.EqualTo("a trench to the Pole Barn is staked already"));
        Assert.That(Blocked(true, false, false, 0, "Pole Barn"), Is.EqualTo("nothing has power to run from yet - the Power Shed or a powered building"));
    }

    [Test]
    public void ThePanelStartsItAndItOwnsTheKeys()
    {
        string sw = Source("Scripts/World/PanelSwitch.cs");
        StringAssert.Contains("TrenchStaking.Begin(", sw);
        StringAssert.Contains("\"Stake a trench to the ", sw);
        StringAssert.Contains("TrenchStaking.Active", Source("Scripts/Player/PlacementMode.cs"), "Esc cancels it instead of pausing");
        string staking = Source("Scripts/Player/TrenchStaking.cs");
        StringAssert.Contains("AddRoutedTrench(", staking);
        StringAssert.Contains("RouteBetween(", staking);
        StringAssert.Contains("Left click: stake it    Q: next source    Esc / Right click: cancel", staking);
    }

    // Review I4: while its trench is staked or being dug, the panel says what comes next, not "Stake a trench".
    [Test]
    public void ThePromptWhileATrenchIsStakedSaysWhatsNext()
    {
        Type sw = Type.GetType("PanelSwitch, Assembly-CSharp");
        MethodInfo prompt = sw.GetMethod("StakedPrompt", Any);
        Assert.That(prompt, Is.Not.Null);
        Assert.That(prompt.Invoke(null, new object[] { "Power Shed" }),
                    Is.EqualTo("Trench staked from the Power Shed - dig it, then lay the conduit (E on a stake)"));
        StringAssert.Contains("TrenchStakedTo(", Source("Scripts/World/PanelSwitch.cs"));
    }

    [Test]
    public void ThePromptOnAPanelWithoutARunOffersToStake()
    {
        Type sw = Type.GetType("PanelSwitch, Assembly-CSharp");
        MethodInfo prompt = sw.GetMethod("StakePrompt", Any);
        Assert.That(prompt, Is.Not.Null);
        Assert.That(prompt.Invoke(null, new object[] { "Pole Barn" }), Is.EqualTo("Stake a trench to the Pole Barn"));
    }
}
