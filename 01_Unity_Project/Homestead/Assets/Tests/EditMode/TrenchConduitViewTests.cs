using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Buried utilities T6 (2026-12-27; after Playtest A, Mike): E on a trench stake does the run's next step (lay the conduit and sweeps, then pull the wire),
// or says what stands in the way; the conduit, sweeps and the risers up to the two panels are drawn.
public class TrenchConduitViewTests
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static Type Game(string name) => Type.GetType(name + ", Assembly-CSharp");
    static string Source(string relative) => File.ReadAllText(Path.Combine(Application.dataPath, relative));

    static string Prompt(bool laid, bool wired, string layProblem, string pullProblem) =>
        (string)Game("TrenchStake").GetMethod("PromptFor", Any).Invoke(null, new object[] { TrenchRules.Kind.Cable, laid, wired, layProblem, pullProblem, "Pole Barn" });

    [Test]
    public void TheStakeOffersTheNextStep()
    {
        Assert.That(Prompt(false, false, null, null), Is.EqualTo("Lay conduit and sweeps to the Pole Barn"));
        Assert.That(Prompt(false, false, UtilityRules.TrenchNotDug, null), Is.EqualTo("Trench stake (cable, 0.6 m)"));
        Assert.That(Prompt(true, false, UtilityRules.Laid, null), Is.EqualTo("Pull the wire to the Pole Barn"));
        Assert.That(Prompt(true, false, UtilityRules.Laid, "needs 40 ft more Building Wire"), Is.EqualTo("Trench stake (cable, 0.6 m)"));
        Assert.That(Prompt(true, true, UtilityRules.AlreadyWired, UtilityRules.AlreadyWired), Is.EqualTo("Trench stake (cable, 0.6 m)"));
    }

    [Test]
    public void EOnTheStakeLaysThenPulls()
    {
        string visuals = Source("Scripts/World/TrenchVisuals.cs");
        StringAssert.Contains(".LayConduit(", visuals);
        StringAssert.Contains(".PullWire(", visuals);
    }

    [Test]
    public void TheStatusSaysWhatComesNext()
    {
        MethodInfo status = Game("TrenchStake").GetMethod("StatusFor", Any);
        string Say(float dug, float filled, bool laid, bool wired) =>
            (string)status.Invoke(null, new object[] { "cable", 12f, dug, filled, laid, wired });
        StringAssert.Contains("panel", Say(12f, 0f, false, false), "fit the building's panel before the conduit");
        StringAssert.Contains("pull the wire", Say(12f, 0f, true, false));
        StringAssert.Contains("fill", Say(12f, 0f, true, true));
        StringAssert.Contains("powered", Say(12f, 12f, true, true));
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
